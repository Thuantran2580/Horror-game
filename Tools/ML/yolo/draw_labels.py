# -*- coding: utf-8 -*-
"""Vẽ khung nhãn YOLO lên ảnh để kiểm tra chất lượng tự gắn nhãn."""
import argparse
import glob
import os
import random
from PIL import Image, ImageDraw

NAMES = ["peake", "wisp", "pickup", "hiding_spot", "door"]
COLORS = [
    (255, 60, 60),    # 0 peake - đỏ
    (80, 220, 255),   # 1 wisp - xanh lam sáng
    (255, 220, 60),   # 2 pickup - vàng
    (80, 255, 120),   # 3 hiding_spot - xanh lá
    (200, 130, 255),  # 4 door - tím
]


def draw_one(img_path: str, lbl_path: str, out_path: str) -> int:
    with Image.open(img_path) as source:
        img = source.convert("RGB")
    w_img, h_img = img.size
    draw = ImageDraw.Draw(img)
    count = 0
    with open(lbl_path, "r", encoding="utf-8-sig") as f:
        for line in f:
            cls, cx, cy, bw, bh = line.split()
            cls_id = int(cls)
            if not 0 <= cls_id < len(NAMES):
                raise ValueError(f"{lbl_path}: lớp không hợp lệ {cls_id}")
            cx, cy, bw, bh = map(float, (cx, cy, bw, bh))
            x1 = max(0, (cx - bw * 0.5) * w_img)
            y1 = max(0, (cy - bh * 0.5) * h_img)
            x2 = min(w_img - 1, (cx + bw * 0.5) * w_img)
            y2 = min(h_img - 1, (cy + bh * 0.5) * h_img)
            col = COLORS[cls_id]
            draw.rectangle([x1, y1, x2, y2], outline=col, width=2)
            draw.text((x1 + 3, max(0, y1 - 12)), NAMES[cls_id], fill=col, stroke_width=1, stroke_fill="black")
            count += 1
    os.makedirs(os.path.dirname(out_path) or ".", exist_ok=True)
    img.save(out_path)
    return count


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--data-dir", default="Temp/Blackwood/yolo_data")
    ap.add_argument("--out-dir", default="Temp/Blackwood/yl1/check50")
    ap.add_argument("--count", type=int, default=50)
    ap.add_argument("--seed", type=int, default=42)
    args = ap.parse_args()

    imgs = sorted(glob.glob(os.path.join(args.data_dir, "images", "*.jpg")))
    if not imgs:
        raise SystemExit(f"Không thấy ảnh trong {args.data_dir}/images")
    if len(imgs) < args.count:
        raise SystemExit(f"Cần {args.count} ảnh, tìm thấy {len(imgs)}.")
    sample = random.Random(args.seed).sample(imgs, args.count)
    for i, ip in enumerate(sample, 1):
        stem = os.path.splitext(os.path.basename(ip))[0]
        lp = os.path.join(args.data_dir, "labels", stem + ".txt")
        op = os.path.join(args.out_dir, f"chk_{i:02d}_{stem}.png")
        draw_one(ip, lp, op)
    print(f"Đã vẽ {len(sample)} ảnh kiểm tra vào {args.out_dir}")


if __name__ == "__main__":
    main()
