# -*- coding: utf-8 -*-
"""Huấn luyện YOLOv8n phát hiện Bà Peake / linh hồn / vật phẩm / chỗ trốn / cửa trên Kaggle (GPU).

Cách dùng (xem README_KAGGLE.md):
  1. Tạo Kaggle Dataset từ file bw_yolo_dataset.zip (do vòng YL1 tạo ở Temp/Blackwood/kaggle/).
  2. Notebook mới -> Add Input -> chọn dataset đó. Settings: Accelerator = GPU T4 x2 (hoặc P100), Internet = On.
  3. Dán toàn bộ file này vào MỘT ô code (hoặc tách theo các dấu "# %%"), rồi Save Version -> "Save & Run All (Commit)".
  4. Xong (tối đa ~9 giờ): tab Output -> tải bw_yolo_results.zip -> giải nén vào Tools/ML/yolo/out/ trong dự án.

Muốn chạy tiếp từ lần trước: thêm Output của lần trước (có runs/bw_yolo/weights/last.pt) làm Input; script tự resume.
"""
# %% 0. Tham số
HOURS = 8.5          # Kaggle cắt phiên GPU sau 12 giờ; để dư thời gian đánh giá + xuất file
EPOCHS = 250         # trần số epoch (tham số HOURS dừng sớm hơn nếu hết giờ)
IMGSZ = 640
BATCH = 32           # T4/P100 16 GB đủ cho yolov8n 640; nếu báo hết bộ nhớ thì hạ 16
SEED = 0

# %% 1. Cài thư viện, kiểm GPU
import subprocess, sys
subprocess.run([sys.executable, "-m", "pip", "install", "-q", "ultralytics>=8.3", "onnx", "onnxslim", "onnxruntime"], check=True)

import glob, json, os, shutil, time, zipfile
import torch, yaml
from ultralytics import YOLO

assert torch.cuda.is_available(), "Không thấy GPU — vào Settings > Accelerator chọn GPU T4 x2 hoặc P100"
GPU = torch.cuda.get_device_name(0)
print("GPU:", GPU)
W = "/kaggle/working"
OUT = os.path.join(W, "out")
os.makedirs(OUT, exist_ok=True)

# %% 2. Tìm dữ liệu (Kaggle thường tự giải nén zip khi tạo dataset; nếu chưa thì giải nén vào /kaggle/working/data)
def find_yaml():
    hits = [p for p in glob.glob("/kaggle/input/**/bw_dataset.yaml", recursive=True)
            + glob.glob(W + "/data/**/bw_dataset.yaml", recursive=True)]
    return hits[0] if hits else None

ds_yaml = find_yaml()
if ds_yaml is None:
    zips = glob.glob("/kaggle/input/**/bw_yolo_dataset*.zip", recursive=True)
    assert zips, "Không thấy bw_dataset.yaml hay bw_yolo_dataset.zip trong /kaggle/input — đã Add Input chưa?"
    with zipfile.ZipFile(zips[0]) as z:
        z.extractall(W + "/data")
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
last = sorted(glob.glob("/kaggle/input/**/bw_yolo/weights/last.pt", recursive=True))
t0 = time.time()
if last:
    print("Resume từ", last[0])
    os.makedirs(W + "/runs/bw_yolo/weights", exist_ok=True)
    shutil.copy(last[0], W + "/runs/bw_yolo/weights/last.pt")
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
shutil.rmtree(W + "/data", ignore_errors=True)   # bỏ dữ liệu đã giải nén khỏi Output (runs/ giữ lại để resume)
print("XONG — tải /kaggle/working/bw_yolo_results.zip ở tab Output")
