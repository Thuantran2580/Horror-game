"""Kiểm tra nhãn, chia tập theo lượt chơi và phòng, rồi đóng gói cho Kaggle."""

import argparse
import csv
import json
import math
import os
import random
import shutil
import zipfile
from collections import Counter, defaultdict
from pathlib import Path

import yaml

NAMES = ("peake", "wisp", "pickup", "hiding_spot", "door")
SPLITS = ("train", "val", "test")
RATIOS = (0.8, 0.1, 0.1)
CONFIG = {
    "train": "images/train",
    "val": "images/val",
    "test": "images/test",
    "names": dict(enumerate(NAMES)),
}


def read_labels(path):
    counts = Counter()
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        try:
            class_id, cx, cy, width, height = line.split()
            class_id = int(class_id)
            cx, cy, width, height = map(float, (cx, cy, width, height))
            if not 0 <= class_id < len(NAMES) or not all(
                math.isfinite(v) for v in (cx, cy, width, height)
            ):
                raise ValueError()
            if not (
                width > 0 and height > 0
                and -1e-6 <= cx - width / 2 <= cx + width / 2 <= 1 + 1e-6
                and -1e-6 <= cy - height / 2 <= cy + height / 2 <= 1 + 1e-6
            ):
                raise ValueError()
        except ValueError as error:
            raise ValueError(f"Nhãn YOLO không hợp lệ ở {path}:{number}: {line}") from error
        counts[NAMES[class_id]] += 1
    return counts


def read_groups(raw):
    groups = defaultdict(list)
    filenames = set()
    with (raw / "meta.csv").open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            name = row["filename"]
            if Path(name).name != name or not name.endswith(".jpg") or name in filenames:
                raise ValueError(f"Tên ảnh không hợp lệ hoặc trùng: {name}")
            filenames.add(name)
            image = raw / "images" / name
            label = raw / "labels" / (image.stem + ".txt")
            if not image.is_file() or not label.is_file():
                raise ValueError(f"Thiếu cặp ảnh và nhãn: {name}")
            labels = read_labels(label)
            if sum(labels.values()) != int(row["label_count"]):
                raise ValueError(f"Số khung không khớp meta.csv: {name}")
            group = row["run_id"], row["room"]
            groups[group].append((image, label, row, labels))
    if len(groups) < len(SPLITS):
        raise ValueError("Cần ít nhất ba nhóm (lượt chơi, phòng).")
    return groups


def group_features(groups):
    features = {}
    for key, examples in groups.items():
        counts = Counter(images=len(examples))
        for _, _, meta, labels in examples:
            counts.update(labels)
            counts.update({"night": int(meta["is_night"]), "background": int(not labels)})
        features[key] = counts
    return features


def split_groups(groups, seed):
    """Chọn phân hoạch nguyên nhóm, ưu tiên đủ lớp và tỷ lệ gần 80/10/10."""
    features = group_features(groups)
    totals = sum(features.values(), Counter())
    keys = sorted(groups)
    rng = random.Random(seed)
    best = None
    best_score = float("inf")
    for _ in range(1800):
        rng.shuffle(keys)
        assignment = {split: [] for split in SPLITS}
        for split, ratio in (("test", 0.1), ("val", 0.1)):
            count = 0
            for key in keys:
                if key in assignment["test"] and split == "val":
                    continue
                assignment[split].append(key)
                count += features[key]["images"]
                if count >= totals["images"] * ratio:
                    break
        held_out = set(assignment["test"]) | set(assignment["val"])
        assignment["train"] = [key for key in keys if key not in held_out]
        if any(not assignment[split] for split in SPLITS):
            continue
        score = 0.0
        for split, ratio in zip(SPLITS, RATIOS):
            observed = sum((features[key] for key in assignment[split]), Counter())
            for name, total in totals.items():
                if not total:
                    continue
                weight = 12 if name == "images" else 1
                score += weight * (observed[name] / total - ratio) ** 2
                if name in NAMES and observed[name] == 0:
                    score += 4.0
        if score < best_score:
            best = assignment
            best_score = score
    if best is None:
        raise ValueError("Không thể tạo ba tập khác rỗng từ các nhóm hiện tại.")
    return best


def prepare(raw, dataset, yaml_out, stats_out, zip_out, seed):
    groups = read_groups(raw)
    assignments = split_groups(groups, seed)
    dataset.mkdir(parents=True, exist_ok=True)
    if any(dataset.iterdir()):
        raise ValueError(f"Dùng thư mục tập dữ liệu trống: {dataset}")
    stats = {
        "split_method": "grouped_by_run_id_and_room",
        "groups_total": len(groups),
        "splits": {},
        "background_images": {},
        "boxes_per_split": {},
        "images_per_class": {},
        "groups": {},
    }
    box_totals = Counter()
    image_totals = Counter()
    zip_out.parent.mkdir(parents=True, exist_ok=True)
    zip_temp = zip_out.with_suffix(".part")
    with zipfile.ZipFile(zip_temp, "w") as package:
        package.writestr("bw_dataset.yaml", yaml.safe_dump({"path": ".", **CONFIG}, sort_keys=False))
        for split, keys in assignments.items():
            boxes = Counter()
            positives = Counter()
            image_count = backgrounds = 0
            for kind in ("images", "labels"):
                (dataset / kind / split).mkdir(parents=True)
            for key in keys:
                for image, label, _, labels in groups[key]:
                    for kind, source in (("images", image), ("labels", label)):
                        relative = Path(kind) / split / source.name
                        shutil.copyfile(source, dataset / relative)
                        storage = zipfile.ZIP_STORED if kind == "images" else zipfile.ZIP_DEFLATED
                        package.write(source, relative.as_posix(), compress_type=storage)
                    image_count += 1
                    backgrounds += not labels
                    boxes.update(labels)
                    positives.update(labels.keys())
            stats["splits"][split] = image_count
            stats["background_images"][split] = backgrounds
            stats["boxes_per_split"][split] = {name: boxes[name] for name in NAMES}
            stats["images_per_class"][split] = {name: positives[name] for name in NAMES}
            stats["groups"][split] = [list(key) for key in sorted(keys)]
            box_totals.update(boxes)
            image_totals.update(positives)
    zip_temp.replace(zip_out)

    stats["total_images"] = sum(stats["splits"].values())
    stats["total_boxes_per_class"] = {name: box_totals[name] for name in NAMES}
    stats["total_images_per_class"] = {name: image_totals[name] for name in NAMES}
    yaml_out.parent.mkdir(parents=True, exist_ok=True)
    local_path = Path(os.path.relpath(dataset.resolve(), yaml_out.resolve().parent)).as_posix()
    yaml_out.write_text(yaml.safe_dump({"path": local_path, **CONFIG}, sort_keys=False), encoding="utf-8")
    stats_out.parent.mkdir(parents=True, exist_ok=True)
    stats_out.write_text(json.dumps(stats, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"YOLO DATA images={stats['total_images']} splits={stats['splits']} boxes={stats['total_boxes_per_class']}")
    print(f"KAGGLE PACKAGE {zip_out.name} size={zip_out.stat().st_size} bytes")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--raw-dir", type=Path, default=Path("Temp/Blackwood/yolo_data"))
    parser.add_argument("--dataset-dir", type=Path, default=Path("Temp/Blackwood/yolo_dataset"))
    parser.add_argument("--yaml-out", type=Path, default=Path("Tools/ML/yolo/bw_dataset.yaml"))
    parser.add_argument("--stats-out", type=Path, default=Path("Tools/ML/yolo/out/dataset_stats.json"))
    parser.add_argument("--zip-out", type=Path, default=Path("Temp/Blackwood/kaggle/bw_yolo_dataset.zip"))
    parser.add_argument("--seed", type=int, default=20261203)
    args = parser.parse_args()
    prepare(args.raw_dir, args.dataset_dir, args.yaml_out, args.stats_out, args.zip_out, args.seed)


if __name__ == "__main__":
    main()

