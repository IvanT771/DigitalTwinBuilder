#!/usr/bin/env python3
"""Recompute all published benchmark aggregates from raw CSV files.

Only the Python standard library is used so the analysis can run in a clean clone.
"""

from __future__ import annotations

import argparse
import csv
import json
import math
import random
import statistics
from collections import Counter, defaultdict
from pathlib import Path


BOOTSTRAP_SEED = 20260803
BOOTSTRAP_SAMPLES = 2000
MANUAL_FIXED_SETUP_ACTIONS = 25


def read_csv(path: Path) -> list[dict[str, str]]:
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def write_csv(path: Path, rows: list[dict[str, object]], fields: list[str]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def percentile(values: list[float], probability: float) -> float:
    ordered = sorted(values)
    if not ordered:
        return math.nan
    position = (len(ordered) - 1) * probability
    lower = math.floor(position)
    upper = math.ceil(position)
    if lower == upper:
        return ordered[lower]
    return ordered[lower] + (ordered[upper] - ordered[lower]) * (position - lower)


def bootstrap_median_ci(values: list[float], key: str) -> tuple[float, float, float]:
    median = statistics.median(values)
    seed = BOOTSTRAP_SEED
    for character in key:
        seed = ((seed * 16777619) ^ ord(character)) & 0xFFFFFFFF
    rng = random.Random(seed)
    medians = [
        statistics.median(rng.choice(values) for _ in values)
        for _ in range(BOOTSTRAP_SAMPLES)
    ]
    return median, percentile(medians, 0.025), percentile(medians, 0.975)


def choose2(value: int) -> int:
    return value * (value - 1) // 2


def partition_metrics(rows: list[dict[str, str]]) -> tuple[float, float, int, int]:
    truth = Counter(row["truth_type"] for row in rows)
    predicted = Counter(row["predicted_type"] for row in rows)
    cells = Counter((row["truth_type"], row["predicted_type"]) for row in rows)
    true_positive = sum(choose2(value) for value in cells.values())
    predicted_pairs = sum(choose2(value) for value in predicted.values())
    truth_pairs = sum(choose2(value) for value in truth.values())
    false_positive = predicted_pairs - true_positive
    false_negative = truth_pairs - true_positive
    denominator = 2 * true_positive + false_positive + false_negative
    f1 = 1.0 if denominator == 0 else 2 * true_positive / denominator

    total_pairs = choose2(len(rows))
    if total_pairs == 0:
        ari = 1.0
    else:
        expected = predicted_pairs * truth_pairs / total_pairs
        maximum = (predicted_pairs + truth_pairs) / 2
        ari = 1.0 if maximum == expected else (true_positive - expected) / (maximum - expected)
    return f1, ari, len(truth), len(predicted)


def aggregate_analysis(raw_path: Path, assignments_path: Path) -> list[dict[str, object]]:
    raw_groups: dict[tuple[str, str], list[dict[str, str]]] = defaultdict(list)
    for row in read_csv(raw_path):
        raw_groups[(row["scenario"], row["strategy"])].append(row)

    assignment_groups: dict[tuple[str, str], list[dict[str, str]]] = defaultdict(list)
    for row in read_csv(assignments_path):
        assignment_groups[(row["scenario"], row["strategy"])].append(row)

    result: list[dict[str, object]] = []
    for key in sorted(raw_groups):
        scenario, strategy = key
        rows = raw_groups[key]
        durations = [float(row["duration_us"]) for row in rows]
        median, ci_low, ci_high = bootstrap_median_ci(durations, f"{scenario}/{strategy}")
        f1, ari, truth_types, predicted_types = partition_metrics(assignment_groups[key])
        issue_field = "issue_count" if "issue_count" in rows[0] else "issues"
        result.append(
            {
                "scenario": scenario,
                "strategy": strategy,
                "repetitions": len(rows),
                "instances": len(assignment_groups[key]),
                "truth_types": truth_types,
                "predicted_types": predicted_types,
                "pairwise_f1": f"{f1:.8f}",
                "ari": f"{ari:.8f}",
                "median_us": f"{median:.6f}",
                "ci95_low_us": f"{ci_low:.6f}",
                "ci95_high_us": f"{ci_high:.6f}",
                "median_allocated_bytes": f"{statistics.median(float(row['allocated_bytes']) for row in rows):.0f}",
                "issues": max(int(row[issue_field]) for row in rows),
            }
        )
    return result


def aggregate_scaling(raw_path: Path) -> tuple[list[dict[str, object]], dict[str, float]]:
    groups: dict[int, list[dict[str, str]]] = defaultdict(list)
    for row in read_csv(raw_path):
        groups[int(row["instances"])].append(row)
    result: list[dict[str, object]] = []
    points: list[tuple[float, float]] = []
    for instances in sorted(groups):
        rows = groups[instances]
        durations = [float(row["duration_us"]) for row in rows]
        median, ci_low, ci_high = bootstrap_median_ci(durations, f"scaling/{instances}")
        points.append((instances, median))
        result.append(
            {
                "instances": instances,
                "repetitions": len(rows),
                "groups": max(int(row["groups"]) for row in rows),
                "issues": max(int(row["issue_count"]) for row in rows),
                "median_us": f"{median:.6f}",
                "ci95_low_us": f"{ci_low:.6f}",
                "ci95_high_us": f"{ci_high:.6f}",
            }
        )

    mean_x = statistics.mean(point[0] for point in points)
    mean_y = statistics.mean(point[1] for point in points)
    variance_x = sum((x - mean_x) ** 2 for x, _ in points)
    slope = sum((x - mean_x) * (y - mean_y) for x, y in points) / variance_x
    intercept = mean_y - slope * mean_x
    residual = sum((y - (intercept + slope * x)) ** 2 for x, y in points)
    total = sum((y - mean_y) ** 2 for _, y in points)
    r_squared = 1.0 if total == 0 else 1 - residual / total
    return result, {"slope_us_per_instance": slope, "intercept_us": intercept, "r_squared": r_squared}


def aggregate_end_to_end(raw_path: Path) -> dict[str, object]:
    rows = read_csv(raw_path)
    durations = [float(row["duration_ms"]) for row in rows]
    median, ci_low, ci_high = bootstrap_median_ci(durations, "public/end-to-end")
    return {
        "repetitions": len(rows),
        "successes": sum(int(row["success"]) for row in rows),
        "median_ms": median,
        "ci95_low_ms": ci_low,
        "ci95_high_ms": ci_high,
        "instances": int(rows[0]["instances"]),
        "types": int(rows[0]["types"]),
        "nodes": int(rows[0]["nodes"]),
        "edges": int(rows[0]["edges"]),
    }


def aggregate_authoring_effort(raw_path: Path) -> list[dict[str, object]]:
    groups: dict[tuple[int, int, int], list[dict[str, str]]] = defaultdict(list)
    for row in read_csv(raw_path):
        key = (int(row["instances"]), int(row["types"]), int(row["hierarchy_depth"]))
        groups[key].append(row)

    result: list[dict[str, object]] = []
    for instances, types, hierarchy_depth in sorted(groups):
        rows = groups[(instances, types, hierarchy_depth)]
        durations = [float(row["duration_ms"]) for row in rows]
        median, ci_low, ci_high = bootstrap_median_ci(
            durations, f"authoring/{instances}/{types}/{hierarchy_depth}"
        )
        hierarchy_expansions = hierarchy_depth - 1
        manual_actions = (
            MANUAL_FIXED_SETUP_ACTIONS
            + hierarchy_expansions
            + 16 * instances
            + 11 * types
            + (types - 1)
            + 3 * instances
            + (2 * types - 1)
        )
        result.append(
            {
                "scenario": rows[0]["scenario"],
                "instances": instances,
                "types": types,
                "hierarchy_depth": hierarchy_depth,
                "hierarchy_expansions": hierarchy_expansions,
                "repetitions": len(rows),
                "successes": sum(int(row["success"]) for row in rows),
                "markers": int(rows[0]["markers"]),
                "sockets": int(rows[0]["sockets"]),
                "connectable_details": int(rows[0]["connectable_details"]),
                "created_assets": int(rows[0]["created_assets"]),
                "valid_references": int(rows[0]["valid_references"]),
                "median_generation_ms": f"{median:.6f}",
                "ci95_low_ms": f"{ci_low:.6f}",
                "ci95_high_ms": f"{ci_high:.6f}",
                "manual_ui_actions": manual_actions,
                "manual_time_low_s": manual_actions * 2,
                "manual_time_high_s": manual_actions * 5,
                "assisted_ui_actions": 7,
                "assisted_time_low_s": f"{14 + median / 1000:.6f}",
                "assisted_time_high_s": f"{35 + median / 1000:.6f}",
            }
        )
    return result


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--raw", type=Path, default=Path("results/raw"))
    parser.add_argument("--output", type=Path, default=Path("results/derived"))
    arguments = parser.parse_args()
    raw = arguments.raw.resolve()
    output = arguments.output.resolve()

    drone = aggregate_analysis(raw / "drone_analysis_raw.csv", raw / "drone_assignments.csv")
    public = aggregate_analysis(
        raw / "public_synthetic_analysis_raw.csv",
        raw / "public_synthetic_assignments.csv",
    )
    scaling, regression = aggregate_scaling(raw / "drone_scaling_raw.csv")
    end_to_end = aggregate_end_to_end(raw / "public_synthetic_end_to_end_raw.csv")
    authoring_effort = aggregate_authoring_effort(raw / "public_authoring_effort_raw.csv")

    fields = list(drone[0])
    write_csv(output / "drone_analysis_summary.csv", drone, fields)
    write_csv(output / "public_analysis_summary.csv", public, list(public[0]))
    write_csv(output / "drone_scaling_summary.csv", scaling, list(scaling[0]))
    write_csv(
        output / "authoring_effort_summary.csv",
        authoring_effort,
        list(authoring_effort[0]),
    )

    report = {
        "analysis_version": 1,
        "bootstrap_seed": BOOTSTRAP_SEED,
        "bootstrap_samples": BOOTSTRAP_SAMPLES,
        "drone": drone,
        "scaling_regression": regression,
        "public_fixture": public,
        "public_end_to_end": end_to_end,
        "authoring_effort": authoring_effort,
    }
    output.mkdir(parents=True, exist_ok=True)
    (output / "benchmark-summary.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(json.dumps({"output": str(output), "regression": regression, "end_to_end": end_to_end}, indent=2))


if __name__ == "__main__":
    main()
