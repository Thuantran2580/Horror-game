# -*- coding: utf-8 -*-
"""Huấn luyện YOLOv8n phát hiện Bà Peake / linh hồn / vật phẩm / chỗ trốn / cửa trên GOOGLE COLAB (GPU).

Cách dùng (xem README_KAGGLE.md, mục Colab):
  1. Tải bw_yolo_dataset.zip (vòng YL1 tạo ở Temp/Blackwood/kaggle/) lên Google Drive vào thư mục MyDrive/Blackwood/.
  2. colab.research.google.com -> New notebook -> Runtime > Change runtime type > L4 GPU / A100 (nếu có), không thì T4 GPU.
     KHÔNG chọn TPU.
  3. Dán toàn bộ file này vào MỘT ô code -> Run -> cho phép truy cập Google Drive. Để tab mở cho tới khi xong.
  4. Xong: Google Drive MyDrive/Blackwood/work/bw_yolo_results.zip -> giải nén vào Tools/ML/yolo/out/ trong dự án.

Bị ngắt giữa chừng: mở lại notebook, Run lại ô — script tự resume từ checkpoint trên Drive.
"""
# %% 0. Tham số
HOURS = 8.0          # trần thời gian huấn luyện (giờ); L4/A100 thường xong sớm hơn nhiều
EPOCHS = 250         # trần số epoch (tham số HOURS dừng sớm hơn nếu hết giờ)
IMGSZ = 640
BATCH = None         # None = tự chọn theo VRAM (T4 16 GB -> 32, L4 24 GB -> 48, A100 40/80 GB -> 64)
SEED = 0

# %% 1. Cài thư viện, kiểm GPU
import subprocess, sys
subprocess.run([sys.executable, "-m", "pip", "install", "-q", "ultralytics>=8.3", "onnx", "onnxslim", "onnxruntime"], check=True)

import glob, json, os, shutil, time, zipfile
import torch, yaml
from ultralytics import YOLO

assert torch.cuda.is_available(), "Không thấy GPU — Runtime > Change runtime type > chọn T4/L4/A100 GPU (không chọn TPU)"
GPU = torch.cuda.get_device_name(0)
print("GPU:", GPU)
# --- Google Colab: dữ liệu và kết quả nằm trên Google Drive ---
from google.colab import drive
drive.mount("/content/drive")
IN = "/content/drive/MyDrive/Blackwood"          # đặt file zip vào thư mục này trên Google Drive
W = IN + "/work"                                 # kết quả + checkpoint lưu thẳng lên Drive (bị ngắt vẫn còn)
LOCAL = "/content"                               # đĩa máy Colab: giải nén dữ liệu/môi trường cho nhanh
os.makedirs(W, exist_ok=True)
print("Google Colab | dữ liệu:", IN, "| kết quả:", W)
OUT = os.path.join(W, "out")
vram = torch.cuda.get_device_properties(0).total_memory / 2**30
if BATCH is None:
    BATCH = 64 if vram >= 38 else 48 if vram >= 22 else 32 if vram >= 14 else 16
print(f"VRAM {vram:.0f} GB -> batch {BATCH}")
os.makedirs(OUT, exist_ok=True)

# %% 2. Tìm dữ liệu: giải nén zip từ Drive vào đĩa Colab (/content/data) để đọc nhanh
def find_yaml():
    hits = [p for p in glob.glob(LOCAL + "/data/**/bw_dataset.yaml", recursive=True)]
    return hits[0] if hits else None

ds_yaml = find_yaml()
if ds_yaml is None:
    zips = glob.glob(IN + "/**/bw_yolo_dataset*.zip", recursive=True)
    assert zips, "Không thấy bw_yolo_dataset.zip trong Google Drive MyDrive/Blackwood/ — đã tải lên chưa?"
    shutil.copy(zips[0], LOCAL + "/bw_yolo_dataset.zip")     # chép về đĩa Colab trước, giải nén nhanh hơn đọc thẳng Drive
    with zipfile.ZipFile(LOCAL + "/bw_yolo_dataset.zip") as z:
        z.extractall(LOCAL + "/data")
    ds_yaml = find_yaml()
assert ds_yaml, "Giải nén xong vẫn không thấy bw_dataset.yaml"

cfg = yaml.safe_load(open(ds_yaml, encoding="utf-8"))
cfg["path"] = os.path.dirname(ds_yaml)          # đường dẫn tuyệt đối tới thư mục dữ liệu
for k in ("train", "val", "test"):
    assert k in cfg, f"bw_dataset.yaml thiếu khoá {k}"
DATA = os.path.join(W, "bw_dataset_kaggle.yaml")
yaml.safe_dump(cfg, open(DATA, "w", encoding="utf-8"), allow_unicode=True)
names = cfg["names"]
print("Lớp:", names)
for k in ("train", "val", "test"):
    n = len(glob.glob(os.path.join(cfg["path"], cfg[k], "*.jpg")) + glob.glob(os.path.join(cfg["path"], cfg[k], "*.png")))
    print(f"  {k}: {n} ảnh")

# %% 3. Huấn luyện (transfer learning từ trọng số COCO), tự resume nếu có last.pt của lần trước
last = sorted(glob.glob(W + "/runs/bw_yolo/weights/last.pt"))
t0 = time.time()
if last:
    print("Resume từ", last[0])
    model = YOLO(W + "/runs/bw_yolo/weights/last.pt")
    model.train(resume=True)
else:
    model = YOLO("yolov8n.pt")
    model.train(data=DATA, imgsz=IMGSZ, epochs=EPOCHS, time=HOURS, batch=BATCH, device=0,
                patience=50, cos_lr=True, seed=SEED, workers=4, save_period=10,
                project=W + "/runs", name="bw_yolo", exist_ok=True, plots=True)
train_hours = (time.time() - t0) / 3600
RUN = W + "/runs/bw_yolo"
best_pt = RUN + "/weights/best.pt"
assert os.path.exists(best_pt), "Không có best.pt — xem log huấn luyện phía trên"

# %% 4. Đánh giá trên tập TEST (chưa từng dùng khi huấn luyện)
best = YOLO(best_pt)
m = best.val(data=DATA, split="test", imgsz=IMGSZ, batch=BATCH, device=0, plots=True,
             project=W + "/runs", name="bw_test", exist_ok=True)
box = m.box
per_class = {}
idx = list(getattr(box, "ap_class_index", range(len(names))))
for i, ci in enumerate(idx):
    nm = names[int(ci)] if isinstance(names, (list, tuple)) else names[int(ci)]
    per_class[nm] = {"precision": float(box.p[i]), "recall": float(box.r[i]),
                     "mAP50": float(box.ap50[i]), "mAP50-95": float(box.ap[i])}
metrics = {"split": "test", "mAP50": float(box.map50), "mAP50-95": float(box.map),
           "precision": float(box.mp), "recall": float(box.mr), "per_class": per_class}
json.dump(metrics, open(OUT + "/metrics.json", "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print(json.dumps(metrics, ensure_ascii=False, indent=2))

# %% 5. Xuất ONNX (640 cho PC, 320 cho Android) — opset 15 cho Unity Inference Engine
p640 = best.export(format="onnx", imgsz=640, opset=15, simplify=True, dynamic=False)
shutil.copy(p640, OUT + "/BW_YOLO.onnx")
p320 = YOLO(best_pt).export(format="onnx", imgsz=320, opset=15, simplify=True, dynamic=False)
shutil.copy(p320, OUT + "/BW_YOLO_320.onnx")
shutil.copy(best_pt, OUT + "/best.pt")

# Kiểm nhanh file ONNX chạy được bằng onnxruntime
import numpy as np, onnxruntime as ort
for f, s in (("BW_YOLO.onnx", 640), ("BW_YOLO_320.onnx", 320)):
    sess = ort.InferenceSession(OUT + "/" + f, providers=["CPUExecutionProvider"])
    o = sess.run(None, {sess.get_inputs()[0].name: np.zeros((1, 3, s, s), np.float32)})
    print(f, "->", [x.shape for x in o])

# %% 6. Biểu đồ + ảnh dự đoán mẫu
for f in ("results.png", "confusion_matrix.png", "confusion_matrix_normalized.png", "PR_curve.png", "BoxPR_curve.png", "labels.jpg"):
    for src in (RUN + "/" + f, W + "/runs/bw_test/" + f):
        if os.path.exists(src):
            shutil.copy(src, OUT + "/" + ("test_" if "bw_test" in src else "") + f)
test_imgs = sorted(glob.glob(os.path.join(cfg["path"], cfg["test"], "*.jpg")))[::max(1, len(glob.glob(os.path.join(cfg["path"], cfg["test"], "*.jpg"))) // 8)][:8]
best.predict(source=test_imgs, imgsz=IMGSZ, conf=0.25, save=True, project=W + "/runs", name="bw_pred", exist_ok=True)
os.makedirs(OUT + "/pred", exist_ok=True)
for f in glob.glob(W + "/runs/bw_pred/*"):
    shutil.copy(f, OUT + "/pred/")

summary = {"gpu": GPU, "train_hours": round(train_hours, 2), "epochs_done": None, "imgsz": IMGSZ, "batch": BATCH,
           "model": "yolov8n (COCO pretrained)", "ultralytics": __import__("ultralytics").__version__,
           "torch": torch.__version__, "resumed": bool(last)}
try:
    import csv
    rows = list(csv.DictReader(open(RUN + "/results.csv")))
    summary["epochs_done"] = len(rows)
except Exception as e:
    print("results.csv:", e)
json.dump(summary, open(OUT + "/train_summary.json", "w"), indent=2)
print(summary)

# %% 7. Đóng gói kết quả -> tab Output: tải bw_yolo_results.zip, giải nén vào Tools/ML/yolo/out/
shutil.make_archive(W + "/bw_yolo_results", "zip", OUT)
# dữ liệu giải nén ở /content/data tự mất khi tắt phiên Colab
print("XONG — kết quả ở Google Drive:", W + "/bw_yolo_results.zip")
