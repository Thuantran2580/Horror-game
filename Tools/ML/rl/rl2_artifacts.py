"""Chuẩn bị model Unity và vẽ kết quả đánh giá ghép cặp của RL2."""

import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Tools/ML/rl/out"
MODEL = ROOT / "Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx"


def prepare_model():
    import onnx
    from onnx import TensorProto, helper

    model = onnx.load(OUT / MODEL.name)
    greedy = next(node for node in model.graph.node
                  if node.op_type == "ArgMax" and "ArgMax" in node.name)
    probabilities = greedy.input[0]
    output_name = "action_probabilities"
    model.graph.node.append(
        helper.make_node("Identity", [probabilities], [output_name], name="ExportActionProbabilities")
    )
    model.graph.output.append(
        helper.make_tensor_value_info(output_name, TensorProto.FLOAT, ["batch", 35])
    )
    onnx.checker.check_model(model)
    MODEL.parent.mkdir(exist_ok=True)
    onnx.save(model, MODEL)


def plot_results():
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    data = json.loads((OUT / "eval.json").read_text(encoding="utf-8"))
    policies = {"fsm": "FSM", "rl": "PPO + LSTM", "random": "Ngẫu nhiên"}
    personalities = ["Explorer", "Hider", "Sprinter", "Flashlighter", "all"]
    episodes = data["episodes"]
    paired = []
    for policy in policies:
        cases = [(row["personality"], row["seed"]) for row in episodes if row["policy"] == policy]
        if len(cases) != 200 or len(set(cases)) != 200:
            raise ValueError(f"{policy}: cần đủ 200 tập với seed riêng")
        if any(sum(name == personality for name, _ in cases) != 50 for personality in personalities[:-1]):
            raise ValueError(f"{policy}: cần đúng 50 tập mỗi tính cách")
        paired.append(set(cases))
    if paired[0] != paired[1] or paired[0] != paired[2]:
        raise ValueError("Các chính sách phải dùng cùng nhóm seed")

    lookup = {(row["policy"], row["personality"]): row for row in data["summary"]}
    fig, axes = plt.subplots(3, 1, figsize=(12, 9), layout="constrained", sharex=True)
    metrics = [
        ("catchRate", "Tỉ lệ bắt (%)", 100),
        ("meanCatchSeconds", "Thời gian khi bắt (s)", 1),
        ("blinds", "Số lần bị chói", 1),
    ]
    for axis, (field, label, factor) in zip(axes, metrics):
        for index, (policy, policy_label) in enumerate(policies.items()):
            values = [lookup[policy, personality][field] * factor for personality in personalities]
            locations = [i + (index - 1) * 0.24 for i in range(len(values))]
            axis.bar(locations, [max(0, value) for value in values], 0.23, label=policy_label)
            for location, value in zip(locations, values):
                if value < 0:
                    axis.annotate("–", (location, 0), ha="center", va="bottom")
        axis.set_ylabel(label)
        axis.grid(axis="y", alpha=0.25)
        axis.set_axisbelow(True)
    axes[0].set_ylim(0, 105)
    axes[0].legend(ncols=3)
    axes[-1].set_xticks(range(5), personalities[:-1] + ["Tổng"])
    fig.suptitle("Bà Peake — 200 tập ghép cặp cho mỗi chính sách")
    fig.savefig(OUT / "eval_bars.png", dpi=160)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["model", "plot"])
    if parser.parse_args().action == "model":
        prepare_model()
    else:
        plot_results()
