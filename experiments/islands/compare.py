"""Benchmark both Release entry points on all coursework instances (Python 3)."""
import argparse
import csv
import json
from pathlib import Path
from statistics import median
import subprocess
from time import perf_counter_ns

TASKS = "12 14 15 16a 16b 17 18 20 21 22 24 25 27 28 30 32 64 60 70 80".split()
SEEDS = range(1701, 1707)
MODES = ("ordinary", "islands")


def run(dll, mode, task, seed):
    start = perf_counter_ns()
    proc = subprocess.run(["dotnet", str(dll), mode, task, str(seed), "--json"], cwd=dll.parent,
                          capture_output=True, check=True, timeout=1800)
    seconds = (perf_counter_ns() - start) / 1e9
    result = json.loads(proc.stdout)
    numbers = list(map(int, (dll.parent / f"task{task}.txt").read_text().split()))
    n, values = numbers[0], numbers[1:]
    permutation = [i - 1 for i in result["Best"]]
    if sorted(permutation) != list(range(n)) or len(values) != 2 * n * n:
        raise ValueError(f"Invalid permutation or input: {mode}, {task}")
    cost = sum(values[i*n+j] * values[n*n+permutation[i]*n+permutation[j]]
               for i in range(n) for j in range(n) if i != j)
    if cost != result["Cost"] or result["Task"] != task or result["Seed"] != seed:
        raise ValueError(f"Incorrect result: {mode}, {task}, {seed}")
    if mode == "islands" and (len(set(result["Pids"])) != 3 or result["Exchanges"] != 19
                             or not 0 <= result["Accepted"] <= result["Sent"]):
        raise ValueError(f"Unexpected migration report: {task}, {seed}")
    return [task, seed, mode, seconds, cost, result["Generations"], result["Population"],
            result["Exchanges"], result["Sent"], result["Accepted"], " ".join(map(str, result["Best"]))]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dll", type=Path)
    parser.add_argument("output", type=Path, help="directory for runs.csv and summary.csv")
    parser.add_argument("--tasks", nargs="+", default=TASKS + ["100", "200", "300", "400", "500"])
    args = parser.parse_args()
    dll = args.dll.resolve(strict=True)
    args.output.mkdir(parents=True, exist_ok=True)
    # Start each measured run as a new process. Warm the OS file cache for both modes.
    for mode in MODES:
        run(dll, mode, args.tasks[0], 42)
    with (args.output / "runs.csv").open("w", newline="", encoding="utf-8") as raw, \
         (args.output / "summary.csv").open("w", newline="", encoding="utf-8") as summary:
        runs, table = csv.writer(raw), csv.writer(summary)
        runs.writerow(["task", "seed", "mode", "seconds", "cost", "generations", "population",
                       "exchanges", "sent", "accepted", "permutation"])
        table.writerow(["task", "ordinary_seconds", "islands_seconds", "time_saved_pct",
                        "ordinary_cost", "islands_cost", "cost_improvement_pct"])
        for task in args.tasks:
            observations = {m: [] for m in MODES}
            for repeat, seed in enumerate(SEEDS):
                for mode in (MODES if repeat % 2 == 0 else reversed(MODES)):
                    row = run(dll, mode, task, seed)
                    runs.writerow(row)
                    observations[mode].append(row)
                raw.flush()
            base, islands = (observations[m] for m in MODES)
            tb, ti = (median(r[3] for r in rows) for rows in (base, islands))
            cb, ci = (median(r[4] for r in rows) for rows in (base, islands))
            table.writerow([task, tb, ti, 100*(tb-ti)/tb, cb, ci, 100*(cb-ci)/cb])
            summary.flush()
            print(f"{task}: {tb:.3f}s -> {ti:.3f}s, {cb:g} -> {ci:g}", flush=True)


if __name__ == "__main__":
    main()
