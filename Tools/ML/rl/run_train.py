# -*- coding: utf-8 -*-
"""Bộ chạy huấn luyện Bà Peake (ML-Agents PPO, CPU 4 luồng) có dừng mềm theo thời gian,
đo RAM tiến trình môi trường, xuất mô hình ONNX tốt nhất, biểu đồ phần thưởng và train_summary.json.
Được gọi bởi Tools/ML/rl/train_peake.ps1.
"""
import argparse
import ctypes
import glob
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import yaml


def sample_memory_mb(exe_basename: str):
    """Đo RAM tối đa của từng tiến trình môi trường (MB) và RAM trống hệ thống (GB) trên Windows."""
    max_env_mb = 0.0
    free_ram_gb = -1.0
    try:
        # RAM hệ thống trống qua GlobalMemoryStatusEx
        class MEMORYSTATUSEX(ctypes.Structure):
            _fields_ = [
                ("dwLength", ctypes.c_ulong),
                ("dwMemoryLoad", ctypes.c_ulong),
                ("ullTotalPhys", ctypes.c_ulonglong),
                ("ullAvailPhys", ctypes.c_ulonglong),
                ("ullTotalPageFile", ctypes.c_ulonglong),
                ("ullAvailPageFile", ctypes.c_ulonglong),
                ("ullTotalVirtual", ctypes.c_ulonglong),
                ("ullAvailVirtual", ctypes.c_ulonglong),
                ("ullAvailExtendedVirtual", ctypes.c_ulonglong),
            ]
        st = MEMORYSTATUSEX()
        st.dwLength = ctypes.sizeof(MEMORYSTATUSEX)
        if ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(st)):
            free_ram_gb = st.ullAvailPhys / (1024.0 ** 3)
    except Exception:
        pass

    try:
        out = subprocess.check_output(
            ["tasklist", "/FI", f"IMAGENAME eq {exe_basename}", "/FO", "CSV", "/NH"],
            text=True,
            stderr=subprocess.DEVNULL,
        )
        for line in out.splitlines():
            parts = [p.strip('"') for p in line.split('","')]
            if len(parts) >= 5 and parts[0].lower() == exe_basename.lower():
                kb_str = parts[4].replace(",", "").replace(".", "").replace(" K", "").replace("K", "").strip()
                if kb_str.isdigit():
                    mb = int(kb_str) / 1024.0
                    if mb > max_env_mb:
                        max_env_mb = mb
    except Exception:
        pass
    return max_env_mb, free_ram_gb


def parse_tensorboard(run_dir: str):
    from tensorboard.backend.event_processing.event_accumulator import EventAccumulator

    steps, rewards, lengths, lessons = [], [], [], []
    for ev in glob.glob(os.path.join(run_dir, "**", "events.out.tfevents*"), recursive=True):
        acc = EventAccumulator(ev, size_guidance={"scalars": 0})
        acc.Reload()
        tags = acc.Tags().get("scalars", [])
        if "Environment/Cumulative Reward" in tags:
            for s in acc.Scalars("Environment/Cumulative Reward"):
                steps.append(int(s.step))
                rewards.append(float(s.value))
        if "Environment/Episode Length" in tags:
            lengths += [float(s.value) for s in acc.Scalars("Environment/Episode Length")]
        if "Environment/Lesson Number/curriculum_stage" in tags:
            lessons += [float(s.value) for s in acc.Scalars("Environment/Lesson Number/curriculum_stage")]
        elif "Lesson Number/curriculum_stage" in tags:
            lessons += [float(s.value) for s in acc.Scalars("Lesson Number/curriculum_stage")]

    order = sorted(range(len(steps)), key=lambda i: steps[i])
    steps = [steps[i] for i in order]
    rewards = [rewards[i] for i in order]
    return steps, rewards, lengths, lessons


def plot_reward_curve(steps, rewards, out_png: str, title: str):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    plt.figure(figsize=(10, 5))
    if steps:
        plt.plot(steps, rewards, lw=1.2, alpha=0.45, color="#3b82f6", label="Phần thưởng / tập")
        k = max(1, min(15, len(rewards) // 5 if len(rewards) >= 5 else 1))
        sm = [sum(rewards[max(0, i - k + 1):i + 1]) / len(rewards[max(0, i - k + 1):i + 1]) for i in range(len(rewards))]
        plt.plot(steps, sm, lw=2.2, color="#ef4444", label=f"Trung bình trượt (k={k})")
        plt.annotate(
            f"Đầu: {rewards[0]:.3f}",
            xy=(steps[0], rewards[0]),
            xytext=(8, 12),
            textcoords="offset points",
            fontsize=9,
        )
        plt.annotate(
            f"Cuối: {rewards[-1]:.3f}",
            xy=(steps[-1], rewards[-1]),
            xytext=(-70, 12),
            textcoords="offset points",
            fontsize=9,
            fontweight="bold",
        )
    else:
        plt.text(0.5, 0.5, "Chưa có dữ liệu TensorBoard", ha="center", va="center")
    plt.xlabel("Bước huấn luyện (steps)")
    plt.ylabel("Phần thưởng tích luỹ trung bình")
    plt.title(title)
    plt.legend()
    plt.grid(alpha=0.3)
    plt.tight_layout()
    os.makedirs(os.path.dirname(out_png), exist_ok=True)
    plt.savefig(out_png, dpi=130)
    plt.close()


def find_best_onnx(run_dir: str):
    top = sorted(glob.glob(os.path.join(run_dir, "*.onnx")), key=os.path.getmtime)
    anyw = sorted(glob.glob(os.path.join(run_dir, "**", "*.onnx"), recursive=True), key=os.path.getmtime)
    # Ưu tiên mô hình cuối ở gốc run_dir (do ML-Agents xuất khi kết thúc), nếu chưa có lấy checkpoint mới nhất
    if top:
        return top[-1]
    if anyw:
        return anyw[-1]
    return None


def train_with_deadline(threads: int, seconds: float):
    """Dừng giữa hai bước để ML-Agents lưu mô hình và đóng các Player."""
    import torch
    from mlagents.trainers import learn
    from mlagents_envs import environment
    from mlagents_envs.communicator_objects.unity_message_pb2 import UnityMessageProto
    from mlagents_envs.rpc_communicator import RpcCommunicator

    class GracefulRpcCommunicator(RpcCommunicator):
        def close(self):
            if not self.is_open:
                return
            message = UnityMessageProto()
            message.header.status = 400
            connection = self.unity_to_external.parent_conn
            connection.send(message)
            connection.close()
            # Chờ RPC đang xử lý gửi phản hồi kết thúc tới Player.
            self.server.stop(grace=5).wait()
            self.is_open = False

    original_factory = learn.create_environment_factory

    def create_environment_factory(env_path, *args, **kwargs):
        def create_worker(worker_id, side_channels):
            environment.RpcCommunicator = GracefulRpcCommunicator
            worker_path = env_path
            if os.name == "nt":
                # Academy ghi cùng tên file timers cho mọi Player cùng thư mục.
                worker_dir = os.path.join(player_staging, str(worker_id))
                if not os.path.isdir(worker_dir):
                    shutil.copytree(os.path.dirname(env_path), worker_dir)
                worker_path = os.path.join(worker_dir, os.path.basename(env_path))
            return original_factory(worker_path, *args, **kwargs)(worker_id, side_channels)

        return create_worker

    class TimedTrainerController(learn.TrainerController):
        deadline = None

        def _not_done_training(self):
            # ML-Agents gọi lần đầu sau khi khởi tạo môi trường.
            now = time.monotonic()
            if self.deadline is None:
                self.deadline = now + seconds
            if now >= self.deadline:
                print(f"[train_peake] Đã huấn luyện {seconds:g} giây; lưu mô hình và đóng môi trường.", flush=True)
                return False
            return super()._not_done_training()

    torch.set_num_threads(threads)
    learn.TrainerController = TimedTrainerController
    learn.create_environment_factory = create_environment_factory
    with tempfile.TemporaryDirectory(prefix="bw_rl_players_") as player_staging:
        learn.main()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--config", required=True)
    ap.add_argument("--env", required=True)
    ap.add_argument("--run-id", default="peake_ppo")
    ap.add_argument("--results-dir", required=True)
    ap.add_argument("--out-dir", required=True)
    ap.add_argument("--steps", type=int, default=0)
    ap.add_argument("--minutes", type=float, default=600.0)
    ap.add_argument("--resume", action="store_true")
    ap.add_argument("--num-envs", type=int, default=4)
    ap.add_argument("--time-scale", type=int, default=20)
    ap.add_argument("--threads", type=int, default=4)
    args = ap.parse_args()

    os.makedirs(args.results_dir, exist_ok=True)
    os.makedirs(args.out_dir, exist_ok=True)

    # Nếu truyền -Steps > 0 thì ghi đè max_steps vào file yaml tạm
    cfg_path = args.config
    tmp_cfg = None
    if args.steps and args.steps > 0:
        with open(args.config, "r", encoding="utf-8") as f:
            cfg = yaml.safe_load(f)
        cfg["behaviors"]["PeakeAgent"]["max_steps"] = int(args.steps)
        fd, tmp_cfg = tempfile.mkstemp(prefix="peake_ppo_", suffix=".yaml")
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            yaml.safe_dump(cfg, f, sort_keys=False)
        cfg_path = tmp_cfg

    # Giới hạn torch 4 luồng CPU qua biến môi trường + sitecustomize/wrapper
    env = os.environ.copy()
    env["OMP_NUM_THREADS"] = str(args.threads)
    env["MKL_NUM_THREADS"] = str(args.threads)
    env["OPENBLAS_NUM_THREADS"] = str(args.threads)
    env["NUMEXPR_NUM_THREADS"] = str(args.threads)
    env["PYTHONUNBUFFERED"] = "1"
    env["PYTHONUTF8"] = "1"

    duration = max(1.0, args.minutes * 60.0)
    bootstrap = (
        "import runpy, sys; "
        "runner = runpy.run_path(sys.argv.pop(1)); "
        f"runner['train_with_deadline']({args.threads}, {duration!r})"
    )
    cmd = [
        sys.executable,
        "-c",
        bootstrap,
        os.path.abspath(__file__),
        cfg_path,
        f"--env={os.path.abspath(args.env)}",
        f"--run-id={args.run_id}",
        f"--results-dir={args.results_dir}",
        "--no-graphics",
        f"--num-envs={args.num_envs}",
        "--torch-device=cpu",
        f"--time-scale={args.time_scale}",
    ]
    if args.resume:
        cmd.append("--resume")
    else:
        cmd.append("--force")

    log_path = os.path.join(args.results_dir, f"{args.run_id}_console.log")
    print(f"[train_peake] Bắt đầu run_id={args.run_id}, minutes={args.minutes}, num_envs={args.num_envs}, threads={args.threads}")
    print(f"[train_peake] Env: {args.env}")

    exe_name = os.path.basename(args.env)
    max_env_ram_mb = 0.0
    min_free_ram_gb = 999.0

    t0 = time.monotonic()
    # Chừa thời gian khởi tạo và xuất checkpoint; quá hạn là lỗi.
    watchdog_deadline = t0 + duration + 180.0
    creationflags = subprocess.CREATE_NEW_PROCESS_GROUP if os.name == "nt" else 0

    with open(log_path, "w", encoding="utf-8", errors="replace") as log_f:
        proc = subprocess.Popen(cmd, stdout=log_f, stderr=subprocess.STDOUT, env=env, creationflags=creationflags)
        next_sample = t0 + 15.0
        try:
            while proc.poll() is None:
                now = time.monotonic()
                if now >= next_sample:
                    next_sample = now + 30.0
                    env_mb, free_gb = sample_memory_mb(exe_name)
                    if env_mb > max_env_ram_mb:
                        max_env_ram_mb = env_mb
                    if free_gb >= 0 and free_gb < min_free_ram_gb:
                        min_free_ram_gb = free_gb
                    elapsed_m = (now - t0) / 60.0
                    print(
                        f"[train_peake] t={elapsed_m:.1f}/{args.minutes:.1f} min | env_ram_max={max_env_ram_mb:.0f} MB | free_ram_min={min_free_ram_gb:.2f} GB",
                        flush=True,
                    )
                if now >= watchdog_deadline:
                    print("[train_peake] Trainer quá hạn khởi tạo, huấn luyện hoặc đóng môi trường.", flush=True)
                    proc.terminate()
                    try:
                        proc.wait(timeout=15)
                    except subprocess.TimeoutExpired:
                        proc.kill()
                        proc.wait()
                    break
                time.sleep(2.0)
        finally:
            if proc.poll() is None:
                proc.kill()
            if tmp_cfg and os.path.exists(tmp_cfg):
                try:
                    os.remove(tmp_cfg)
                except OSError:
                    pass

    elapsed_sec = time.monotonic() - t0
    run_dir = os.path.join(args.results_dir, args.run_id)
    steps, rewards, lengths, lessons = parse_tensorboard(run_dir)

    onnx_src = find_best_onnx(run_dir)
    onnx_dst = os.path.join(args.out_dir, "BW_PeakePolicy.onnx")
    if onnx_src:
        shutil.copy2(onnx_src, onnx_dst)
        # Lưu thêm bản theo run_id để dễ phân biệt smoke / full
        shutil.copy2(onnx_src, os.path.join(args.out_dir, f"{args.run_id}.onnx"))
        print(f"[train_peake] Đã chép ONNX: {onnx_src} -> {onnx_dst}")
    else:
        print(f"[train_peake] CẢNH BÁO: Không tìm thấy file .onnx trong {run_dir}")

    curve_png = os.path.join(args.out_dir, "reward_curve.png")
    plot_reward_curve(steps, rewards, curve_png, f"Bà Peake PPO ({args.run_id})")

    last_step = steps[-1] if steps else 0
    steps_per_sec = round(last_step / max(1.0, elapsed_sec), 2)
    reward_start = round(rewards[0], 4) if rewards else None
    reward_end = round(rewards[-1], 4) if rewards else None
    reward_max = round(max(rewards), 4) if rewards else None
    stage_reached = int(max(lessons)) if lessons else 0

    summary = {
        "run_id": args.run_id,
        "train_steps": last_step,
        "elapsed_seconds": round(elapsed_sec, 1),
        "elapsed_minutes": round(elapsed_sec / 60.0, 2),
        "steps_per_sec": steps_per_sec,
        "reward_start": reward_start,
        "reward_end": reward_end,
        "reward_max": reward_max,
        "episode_length_end": round(lengths[-1], 2) if lengths else None,
        "curriculum_stage_reached": stage_reached,
        "env_ram_mb_max": round(max_env_ram_mb, 1),
        "free_ram_gb_min": round(min_free_ram_gb, 2) if min_free_ram_gb < 900 else None,
        "num_envs": args.num_envs,
        "threads": args.threads,
        "onnx_source": onnx_src,
        "onnx_output": onnx_dst if onnx_src else None,
        "exit_code": proc.returncode,
    }
    summary_path = os.path.join(args.out_dir, "train_summary.json")
    with open(summary_path, "w", encoding="utf-8") as f:
        json.dump(summary, f, indent=2, ensure_ascii=False)

    print("[train_peake] Tóm tắt:", json.dumps(summary, ensure_ascii=False))
    sys.exit(0 if proc.returncode == 0 and onnx_src else 1)


if __name__ == "__main__":
    main()
