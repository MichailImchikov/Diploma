"""Reproduce the five synthetic quadratic assignment instances (Python 3)."""
from math import isqrt
from pathlib import Path
from random import Random


def generate(n, destination):
    rng = Random(52000 + n)
    side = isqrt(n - 1) + 1
    places = [divmod(cell, side) for cell in rng.sample(range(side * side), n)]
    with destination.open("w", encoding="ascii", newline="\n") as out:
        print(n, file=out)
        for i in range(n):
            flows = [0 if i == j else rng.randrange(10) for j in range(n)]
            print(*flows, file=out)
        print(file=out)
        for x, y in places:
            print(*(abs(x - u) + abs(y - v) for u, v in places), file=out)


if __name__ == "__main__":
    directory = Path(__file__).resolve().parent / "instances"
    directory.mkdir(exist_ok=True)
    for size in (100, 200, 300, 400, 500):
        generate(size, directory / f"task{size}.txt")
