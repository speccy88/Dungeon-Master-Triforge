"""Partie entière rendue en continu. Utilise une copie du mod installé, jamais ses sauvegardes."""

import argparse
import hashlib
import json
import re
import sys
from native import ROOT, run
from campaign import Play, state
from interface import log

sys.path.insert(0, str(ROOT / "scripts"))
from profile import ENGINE, PROFILE, PACKAGE, check


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("name")
    ap.add_argument("--compare", help="Nom local de la victoire obtenue par verify_game.py.")
    args = ap.parse_args()
    p = Play()
    p.campaign()
    source = check(PROFILE)
    # Le moteur écrit une seule image de contrôle après la partie.
    last = p.start + 1100 * 30
    out = run(
        args.name,
        shots=str(last),
        keys=";".join(p.keys),
        mouse=";".join(p.mouse),
        mods=PROFILE / "Mods",
        title=True,
        opening="valbois",
        live=True,
        timeout=920,
        engine=ENGINE,
        source=source,
        extra=["--DM_DIRECT=1", "--DM_PERF=1"],
        virtual_audio=True,
    )
    trace = log(args.name)
    line = next(s for s in trace.splitlines() if "DM_PERF ticks=" in s)
    measurements = dict(re.findall(r"(\w+)=([0-9.-]+)", line))
    process = json.loads((out / "process.json").read_text())
    data = process["cpu_rssKiB"]
    s = state(args.name)
    measurements.update(
        packageSHA256=hashlib.sha256((PROFILE / "Mods" / PACKAGE).read_bytes()).hexdigest(),
        peakMiB=round(max(x[2] for x in data) / 1024, 1),
        lastMiB=round(data[-1][2] / 1024, 1),
        sampleCount=len(data),
        seconds=round(process["seconds"], 2),
        peakByMinuteMiB=[
            round(max(d[2] for d in data if lo <= d[0] < lo + 60) / 1024, 1)
            for lo in range(0, int(data[-1][0]) + 1, 60)
        ],
        result={
            k: s[k]
            for k in (
                "End",
                "Time",
                "Well",
                "Gold",
                "FriendlyLost",
                "HumanLost",
                "Meals",
                "Manufactured",
                "Deposited",
            )
        },
        identical=s == state(args.compare) if args.compare else None,
    )
    print(json.dumps(measurements, indent=2))
    (out / "long.json").write_text(json.dumps(measurements, indent=2) + "\n")
    assert "0 substitutions." in trace
    assert trace.count("arrivée Hero #") == trace.count("arrivée Zelda #") == 1 and trace.count("arrivée ") == 31
    assert s["End"] == 1 and s["HeroDead"] and s["ZeldaDead"] and s["HumanLost"] == 31
    assert s["Extracted"] == s["Deposited"] == 600 and s["Manufactured"] == 7
    assert int(measurements["frames"]) > 28000


if __name__ == "__main__":
    main()
