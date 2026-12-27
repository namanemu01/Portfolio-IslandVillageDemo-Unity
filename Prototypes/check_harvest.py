"""Validate A3.1 fixture expectations only. No Unity or game code is invoked."""
import csv
import json
from pathlib import Path


def check(rows):
    initial = {"T9": 6, "T7": 0}
    case = None
    for line, (tree, event, job, wood, cuts, blocked, active) in enumerate(rows, 2):
        if event == "start":
            case = tree
            state = dict(wood=initial.pop(tree), cuts=0, active="-")
        elif tree != case:
            raise ValueError(f"line {line}: missing start")
        elif event == "reload":
            state = json.loads(json.dumps(state))
        elif event == "send":
            if state["active"] == "-" and state["cuts"] < 5:
                state["active"] = job
        elif event in ("blocked", "finish"):
            if job != "-" and job == state["active"]:
                state["active"] = "-"
                if event == "finish":
                    state["wood"] += 3
                    state["cuts"] += 1
        else:
            raise ValueError(f"line {line}: unknown event {event}")
        actual = state["wood"], state["cuts"], int(state["cuts"] < 5), state["active"]
        expected = int(wood), int(cuts), int(blocked), active
        if actual != expected:
            raise ValueError(f"line {line} {tree} {event}: {actual} != {expected}")
    if initial:
        raise ValueError(f"missing cases: {initial}")


if __name__ == "__main__":
    with Path(__file__).with_name("harvest.csv").open(newline="") as source:
        rows = list(csv.reader(source))[1:]
    check(rows)
    print(f"PASS {len(rows)} fixture rows (reference model only)")
