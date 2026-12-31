"""Repeat the two short native performance samples after batch testing has ended."""
from argparse import ArgumentParser
from hashlib import sha256
import json
from pathlib import Path

from native import ROOT, RUNS
from verify_game import perf, verify


def measure(prefix, pack):
    verify(pack)
    prior = prefix + "_break"
    check = RUNS / prior / "profile/Mods" / pack.name
    assert check.read_bytes() == pack.read_bytes()
    result = {
        "packageSHA256": sha256(pack.read_bytes()).hexdigest(),
        "idle": perf(prefix + "_idle_alone", pack),
        "siege": perf(prefix + "_siege_alone", pack, prior),
    }
    (RUNS / (prefix + "_timing.json")).write_text(json.dumps(result, indent=2) + "\n")
    print(result)


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    opts = parser.parse_args()
    measure(opts.prefix, opts.pack.resolve())
