"""Huấn luyện YOLOv8n, đánh giá trên test và kiểm tra hai bản ONNX."""

import argparse
import csv
import json
import math
import os
import shutil
from pathlib import Path

import numpy as np
import onnxruntime
import torch
import yaml
from ultralytics import YOLO


def resolve_dataset(data, run_dir):
    cfg = yaml.safe_load(data.read_text(encoding="utf-8"))
    cfg["path"] = str((data.parent / cfg["path"]).resolve())
    for split in ("train", "val", "test"):
        if not any((Path(cfg["path"]) / cfg[split]).glob("*.jpg")):
            raise ValueError(f"Tập {split} không có ảnh JPEG: {cfg['path']}")
    local_data = run_dir / "dataset.yaml"
    local_data.write_text(yaml.safe_dump(cfg, sort_keys=False), encoding="utf-8")
    return local_data, cfg


def model_callbacks(model, epochs, hours, resume_path):
    # Chế độ time tự ước lượng lại số epoch. Giữ -Epochs là trần độc lập.
    def set_limits(trainer):
        trainer.args.time = hours
        trainer.args.epochs = trainer.epochs = epochs

    def cap_epochs(trainer):
        if trainer.epoch + 1 >= epochs:
            trainer.stop = True

    def keep_resume_checkpoint(trainer):
        temp = resume_path.with_suffix(".tmp")
        shutil.copyfile(trainer.last, temp)
        temp.replace(resume_path)

    model.add_callback("on_pretrain_routine_start", set_limits)
    model.add_callback("on_fit_epoch_end", cap_epochs)
    model.add_callback("on_model_save", keep_resume_checkpoint)


def train(args, data, run_dir, device):
    weights = run_dir / "weights"
    resume_path = weights / "resume.pt"
    if args.resume and not resume_path.is_file():
        raise FileNotFoundError(f"Thiếu checkpoint có trạng thái optimizer: {resume_path}")
    if not args.resume and (run_dir / "results.csv").exists():
        raise ValueError(f"Lượt {args.run_name} đã có kết quả. Dùng -Resume hoặc tên lượt khác.")

    model = YOLO(resume_path if args.resume else "yolov8n.pt")
    model_callbacks(model, args.epochs, args.minutes / 60, resume_path)
    model.train(
        resume=args.resume,
        data=str(data),
        imgsz=640,
        epochs=args.epochs,
        time=args.minutes / 60,
        batch=0.6 if device == 0 else 8,
        device=device,
        workers=2,
        cache=False,
        patience=50,
        cos_lr=True,
        project=str(args.runs_dir),
        name=args.run_name,
        exist_ok=True,
        plots=True,
    )
    return YOLO(weights / "best.pt")


def results_for_test(best, args, data, cfg, device):
    test_name = f"{args.run_name}_test"
    box = best.val(
        data=str(data), split="test", imgsz=640, batch=4, device=device, plots=True,
        project=str(args.runs_dir), name=test_name, exist_ok=True,
    ).box
    by_class = {
        name: {"precision": None, "recall": None, "mAP50": None, "mAP50-95": None}
        for name in cfg["names"].values()
    }
    for row, class_id in enumerate(box.ap_class_index):
        by_class[cfg["names"][int(class_id)]] = {
            "precision": float(box.p[row]),
            "recall": float(box.r[row]),
            "mAP50": float(box.ap50[row]),
            "mAP50-95": float(box.ap[row]),
        }
    return {
        "split": "test",
        "precision": float(box.mp),
        "recall": float(box.mr),
        "mAP50": float(box.map50),
        "mAP50-95": float(box.map),
        "per_class": by_class,
    }


def copy_examples(best, args, cfg, device):
    images = sorted((Path(cfg["path"]) / cfg["test"]).glob("*.jpg"))
    count = min(len(images), 8)
    examples = [str(images[i * len(images) // count]) for i in range(count)]
    pred_name = f"{args.run_name}_pred"
    predictions = best.predict(
        source=examples, imgsz=640, conf=0.25, device=device, save=True,
        project=str(args.runs_dir), name=pred_name, exist_ok=True,
    )
    destination = args.out_dir / "pred"
    destination.mkdir(exist_ok=True)
    for prediction in predictions:
        name = Path(prediction.path).name
        shutil.copyfile(args.runs_dir / pred_name / name, destination / name)


def export_models(best, args):
    validated = []
    args.model_out_dir.mkdir(parents=True, exist_ok=True)
    for size, name in ((640, "BW_YOLO.onnx"), (320, "BW_YOLO_320.onnx")):
        model = YOLO(best.ckpt_path)
        exported = model.export(format="onnx", imgsz=size, opset=15, simplify=True, dynamic=False, device="cpu")
        options = onnxruntime.SessionOptions()
        options.intra_op_num_threads = 2
        session = onnxruntime.InferenceSession(str(exported), options, providers=["CPUExecutionProvider"])
        output = session.run(None, {session.get_inputs()[0].name: np.zeros((1, 3, size, size), dtype=np.float32)})
        if len(output) != 1 or output[0].shape[:2] != (1, 9) or not np.isfinite(output[0]).all():
            raise ValueError(f"ONNX {size} không trả tensor phát hiện của 5 lớp.")
        print(f"YOLO ONNX {size}: {output[0].shape}", flush=True)
        staged = args.model_out_dir / (name + ".part")
        shutil.copyfile(exported, staged)
        validated.append((staged, args.model_out_dir / name))
    for staged, destination in validated:
        staged.replace(destination)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, required=True)
    parser.add_argument("--epochs", type=int, required=True)
    parser.add_argument("--minutes", type=float, required=True)
    parser.add_argument("--run-name", required=True)
    parser.add_argument("--runs-dir", type=Path, required=True)
    parser.add_argument("--out-dir", type=Path, required=True)
    parser.add_argument("--model-out-dir", type=Path)
    parser.add_argument("--resume", action="store_true")
    args = parser.parse_args()
    if args.epochs < 1 or not math.isfinite(args.minutes) or args.minutes <= 0:
        parser.error("Epochs và Minutes phải lớn hơn 0.")
    if args.run_name in (".", "..") or Path(args.run_name).name != args.run_name:
        parser.error("RunName chỉ được là tên thư mục.")

    args.runs_dir = args.runs_dir.resolve()
    args.out_dir = args.out_dir.resolve()
    args.model_out_dir = (args.model_out_dir or args.out_dir).resolve()
    run_dir = args.runs_dir / args.run_name
    run_dir.mkdir(parents=True, exist_ok=True)
    args.out_dir.mkdir(parents=True, exist_ok=True)
    data, cfg = resolve_dataset(args.data.resolve(), run_dir)
    os.chdir(args.runs_dir)  # Trọng số COCO tải mặc định nằm cùng kết quả chạy đã được gitignore.
    cuda = torch.cuda.is_available()
    print(f"CUDA={cuda}", flush=True)
    if cuda:
        print(f"GPU={torch.cuda.get_device_name(0)}", flush=True)
    device = 0 if cuda else "cpu"

    best = train(args, data, run_dir, device)
    with (run_dir / "results.csv").open(encoding="utf-8", newline="") as stream:
        rows = [{key.strip(): value for key, value in row.items()} for row in csv.DictReader(stream)]
    elapsed = [float(row["time"]) for row in rows]
    # Khi resume, lấy thời gian từng đoạn để tránh chênh lệch âm ở chỗ khởi động lại.
    epoch_seconds = [t - elapsed[i - 1] if i and t > elapsed[i - 1] else t for i, t in enumerate(elapsed)]
    sec_per_epoch = sum(epoch_seconds) / len(epoch_seconds)
    print(f"YOLO SMOKE sec_per_epoch={sec_per_epoch:.2f}; epochs={len(rows)}; each={epoch_seconds}", flush=True)

    metrics = results_for_test(best, args, data, cfg, device)
    metrics.update(cuda=cuda, epochs_done=len(rows), epoch_seconds=epoch_seconds, sec_per_epoch=sec_per_epoch)
    (args.out_dir / "metrics.json").write_text(json.dumps(metrics, indent=2) + "\n", encoding="utf-8")
    test_dir = args.runs_dir / f"{args.run_name}_test"
    shutil.copyfile(run_dir / "results.png", args.out_dir / "results.png")
    shutil.copyfile(test_dir / "confusion_matrix.png", args.out_dir / "confusion_matrix.png")
    pr_curve = test_dir / "BoxPR_curve.png"
    if not pr_curve.is_file():
        pr_curve = test_dir / "PR_curve.png"
    shutil.copyfile(pr_curve, args.out_dir / "PR_curve.png")
    copy_examples(best, args, cfg, device)
    export_models(best, args)


if __name__ == "__main__":
    main()

