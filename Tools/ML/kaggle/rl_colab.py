# -*- coding: utf-8 -*-
"""Huấn luyện Bà Peake bằng học tăng cường (ML-Agents, PPO) trên GOOGLE COLAB (CPU).

Cách dùng: tải bw_rl_env.zip lên Google Drive vào MyDrive/Blackwood/; New notebook -> Runtime > Change runtime type >
CPU (bật High-RAM nếu có; RL không dùng GPU/TPU); dán file này vào một ô -> Run -> cho phép Drive; để tab mở.
Kết quả: MyDrive/Blackwood/work/bw_rl_results.zip -> giải nén vào Tools/ML/rl/out/. Bị ngắt: Run lại ô — tự --resume.
(Phần dưới là hướng dẫn gốc cho Kaggle, giữ để tham khảo.)

Cách dùng (xem README_KAGGLE.md):
  1. Tạo Kaggle Dataset từ bw_rl_env.zip (do vòng RL1 tạo ở Temp/Blackwood/kaggle/): gồm bản build Linux headless
     BW_RLArena.x86_64 (+ thư mục _Data), peake_ppo.yaml, requirements.txt.
  2. Notebook mới -> Add Input -> dataset đó. Settings: Accelerator = None (RL chạy CPU), Internet = On.
  3. Dán file này vào một ô code -> Save Version -> "Save & Run All (Commit)" (chạy nền, không cần mở trình duyệt).
  4. Xong (tối đa ~11 giờ): tab Output -> tải bw_rl_results.zip -> giải nén vào Tools/ML/rl/out/ trong dự án.

Lưu ý: CPU của Kaggle có 4 nhân, chậm hơn laptop i7-11800H (8 nhân) — sẽ được ít bước hơn chạy ở nhà.
Muốn chạy tiếp: thêm Output lần trước (có results/peake_ppo/) làm Input; script tự --resume.
"""
# %% 0. Tham số
HOURS = 11.0         # Kaggle cắt phiên sau 12 giờ
NUM_ENVS = None      # None = theo số nhân CPU của máy Colab (tối đa 4)
RUN_ID = "peake_ppo"
TIME_SCALE = 20

# %% 1. Tìm môi trường + cấu hình
import glob, json, os, shutil, signal, subprocess, sys, time, zipfile
# --- Google Colab: dữ liệu và kết quả nằm trên Google Drive ---
from google.colab import drive
drive.mount("/content/drive")
IN = "/content/drive/MyDrive/Blackwood"          # đặt file zip vào thư mục này trên Google Drive
W = IN + "/work"                                 # kết quả + checkpoint lưu thẳng lên Drive (bị ngắt vẫn còn)
LOCAL = "/content"                               # đĩa máy Colab: giải nén dữ liệu/môi trường cho nhanh
os.makedirs(W, exist_ok=True)
print("Google Colab | dữ liệu:", IN, "| kết quả:", W)
NUM_ENVS = NUM_ENVS or max(1, min(4, os.cpu_count() or 1))
print("CPU:", os.cpu_count(), "-> num_envs", NUM_ENVS)
OUT, ENV, RES = W + "/out", LOCAL + "/env", W + "/results"
for d in (OUT, ENV, RES):
    os.makedirs(d, exist_ok=True)

def find(pattern):
    hits = glob.glob(ENV + "/**/" + pattern, recursive=True)
    return hits[0] if hits else None

if find("BW_RLArena.x86_64") is None:
    zips = glob.glob(IN + "/**/bw_rl_env*.zip", recursive=True)
    assert zips, "Không thấy bw_rl_env.zip trong Google Drive MyDrive/Blackwood/ — đã tải lên chưa?"
    with zipfile.ZipFile(zips[0]) as z:
        z.extractall(ENV)
exe_src = find("BW_RLArena.x86_64")
assert exe_src, "Không thấy BW_RLArena.x86_64"
# build đã giải nén ở /content/env (đĩa Colab, chmod được)
build_dir = os.path.dirname(exe_src)
if not build_dir.startswith(ENV):
    shutil.copytree(build_dir, ENV + "/build", dirs_exist_ok=True)
    build_dir = ENV + "/build"
EXE = build_dir + "/BW_RLArena.x86_64"
for f in [EXE] + glob.glob(build_dir + "/*.so") + glob.glob(build_dir + "/**/*.x86_64", recursive=True):
    os.chmod(f, 0o755)
CFG = find("peake_ppo.yaml")
REQ = find("requirements.txt")
assert CFG and REQ, "Thiếu peake_ppo.yaml hoặc requirements.txt trong bw_rl_env.zip"
print("env:", EXE, "\ncfg:", CFG, "\nreq:", open(REQ).read())

# %% 2. Python 3.10 riêng cho mlagents (mlagents chỉ hỗ trợ 3.10; Kaggle có thể là 3.11) — dùng uv
VENV = LOCAL + "/venv310"
PY = VENV + "/bin/python"
if not os.path.exists(PY):
    subprocess.run([sys.executable, "-m", "pip", "install", "-q", "uv"], check=True)
    subprocess.run(["uv", "python", "install", "3.10"], check=True)
    subprocess.run(["uv", "venv", VENV, "-p", "3.10"], check=True)
    subprocess.run(["uv", "pip", "install", "--python", PY, "--index-url", "https://download.pytorch.org/whl/cpu",
                    "--extra-index-url", "https://pypi.org/simple", "torch==2.5.1", "-r", REQ], check=True)  # ghim torch như máy nhà: torch >= 2.9 xuất ONNX cần onnxscript -> ML-Agents đổ vỡ
LEARN = VENV + "/bin/mlagents-learn"
subprocess.run([LEARN, "--help"], check=True, stdout=subprocess.DEVNULL)

# %% 3. Huấn luyện (tự resume nếu Input có kết quả lần trước); dừng mềm bằng SIGINT khi hết giờ để ML-Agents tự lưu mô hình
prev = [f"{RES}/{RUN_ID}"] if glob.glob(f"{RES}/{RUN_ID}/*") else []
args = [LEARN, CFG, f"--env={EXE}", f"--run-id={RUN_ID}", f"--results-dir={RES}", "--no-graphics",
        f"--num-envs={NUM_ENVS}", "--torch-device=cpu", f"--time-scale={TIME_SCALE}"]
if prev:
    args.append("--resume")
    print("Resume từ", prev[0])
else:
    args.append("--force")
print(" ".join(args))
t0 = time.time()
log = open(W + "/train_log.txt", "w")
p = subprocess.Popen(args, stdout=log, stderr=subprocess.STDOUT)
try:
    while p.poll() is None and time.time() - t0 < HOURS * 3600:
        time.sleep(60)
        if int(time.time() - t0) % 1800 < 60:   # mỗi 30 phút in vài dòng log cuối
            print(f"[{(time.time() - t0) / 3600:.1f} h]", "".join(open(W + "/train_log.txt").readlines()[-3:]), flush=True)
finally:
    if p.poll() is None:
        print("Hết giờ — gửi SIGINT để ML-Agents lưu mô hình")
        p.send_signal(signal.SIGINT)
        try:
            p.wait(timeout=300)
        except subprocess.TimeoutExpired:
            p.kill()
    log.close()
train_hours = (time.time() - t0) / 3600
print("Mã thoát:", p.returncode, "| giờ:", round(train_hours, 2))
print("".join(open(W + "/train_log.txt").readlines()[-15:]))

# %% 4. Lấy mô hình ONNX tốt nhất/cuối cùng
top = sorted(glob.glob(f"{RES}/{RUN_ID}/*.onnx"), key=os.path.getmtime)
anyw = sorted(glob.glob(f"{RES}/{RUN_ID}/**/*.onnx", recursive=True), key=os.path.getmtime)
onnx = (top or anyw or [None])[-1]
assert onnx, "Không có file .onnx — xem train_log.txt"
shutil.copy(onnx, OUT + "/BW_PeakePolicy.onnx")
print("Mô hình:", onnx)

# %% 5. Đường cong phần thưởng + tóm tắt (đọc TensorBoard)
try:
    from tensorboard.backend.event_processing.event_accumulator import EventAccumulator
except ImportError:
    subprocess.run([sys.executable, "-m", "pip", "install", "-q", "tensorboard"], check=True)
    from tensorboard.backend.event_processing.event_accumulator import EventAccumulator
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

steps, rewards, lengths = [], [], []
for ev in glob.glob(f"{RES}/{RUN_ID}/**/events.out.tfevents*", recursive=True):
    acc = EventAccumulator(ev, size_guidance={"scalars": 0})
    acc.Reload()
    tags = acc.Tags().get("scalars", [])
    if "Environment/Cumulative Reward" in tags:
        for s in acc.Scalars("Environment/Cumulative Reward"):
            steps.append(s.step); rewards.append(s.value)
    if "Environment/Episode Length" in tags:
        lengths += [s.value for s in acc.Scalars("Environment/Episode Length")]
order = sorted(range(len(steps)), key=lambda i: steps[i])
steps = [steps[i] for i in order]; rewards = [rewards[i] for i in order]
if steps:
    plt.figure(figsize=(9, 4.5))
    plt.plot(steps, rewards, lw=1, alpha=0.4, label="phần thưởng / tập")
    k = max(1, len(rewards) // 50)
    sm = [sum(rewards[max(0, i - k):i + 1]) / len(rewards[max(0, i - k):i + 1]) for i in range(len(rewards))]
    plt.plot(steps, sm, lw=2, label="trung bình trượt")
    plt.xlabel("bước huấn luyện"); plt.ylabel("phần thưởng tích luỹ"); plt.title("Bà Peake — PPO (ML-Agents)")
    plt.legend(); plt.grid(alpha=0.3); plt.tight_layout()
    plt.savefig(OUT + "/reward_curve.png", dpi=130)

summary = {"train_steps": steps[-1] if steps else None, "train_hours": round(train_hours, 2),
           "reward_start": rewards[0] if rewards else None, "reward_end": rewards[-1] if rewards else None,
           "reward_max": max(rewards) if rewards else None,
           "episode_length_end": lengths[-1] if lengths else None,
           "hardware": f"Colab CPU x{os.cpu_count()}", "num_envs": NUM_ENVS, "resumed": bool(prev),
           "exit_code": p.returncode}
json.dump(summary, open(OUT + "/train_summary.json", "w"), indent=2)
shutil.copy(W + "/train_log.txt", OUT + "/train_log.txt")
shutil.copy(CFG, OUT + "/peake_ppo.yaml")
print(summary)

# %% 6. Đóng gói -> tab Output: tải bw_rl_results.zip, giải nén vào Tools/ML/rl/out/
shutil.make_archive(W + "/bw_rl_results", "zip", OUT)
shutil.rmtree(VENV, ignore_errors=True)   # bỏ môi trường Python khỏi Output cho nhẹ (results/ giữ lại để resume)
shutil.rmtree(ENV, ignore_errors=True)
print("XONG — kết quả ở Google Drive:", W + "/bw_rl_results.zip")
