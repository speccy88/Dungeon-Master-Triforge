"""Collect the tested package's anonymous, reproducible gameplay results."""

from argparse import ArgumentParser
from hashlib import sha256
import json
from pathlib import Path
import re
from subprocess import check_output

from interface import inputs, log
from native import ROOT, RUNS
from verify_game import assert_colony, verify


def simulation(text):
    passed = set(re.findall(r"^OK (\w+) ·", text, re.M))
    tests = set(re.findall(r'\{"(\w+)",o\.', (ROOT / "QA/Checks.cs").read_text()))
    assert tests and passed == tests, tests ^ passed
    boards = re.findall(r"^(\w+) · (\d+)/(\d+)/(\d+) · (\d+) terrains", text, re.M)
    assert len(boards) == len(set(row[0] for row in boards)) == 20
    variants = re.findall(r"^Décalage (\d+) pas · .*? (\w+) puits=", text, re.M)
    assert len(variants) == 12 and all(result == "Won" for _, result in variants)
    direct = re.findall(r"^(\w+) · (\d+) sceaux · [0-9:]+ Won puits=(\d+)", text, re.M)
    assert len(direct) == 18 and all(int(row[1]) == 0 for row in direct[:10])
    stress = re.search(r"(\d+) commandes · (\d+) pas contrôlés · (\d+) restaurations", text)
    return dict(tests=len(passed), winningTimingVariants=len(variants), timingVariants=len(variants),
                stressOrders=int(stress[1]), stressTicks=int(stress[2]), stressRestores=int(stress[3]),
                lightFirst=[dict(site=k, seals=int(seals), remainingHP=int(hp)) for k, seals, hp in direct],
                boards={k: dict(initialRouteSteps=list(map(int, (a, b, c))), earthTiles=int(tiles))
                        for k, a, b, c, tiles in boards})


def collect(prefix, live, pack, sim):
    manifest = verify(pack)
    digest = sha256(pack.read_bytes()).hexdigest()

    def report(path):
        data = json.loads((RUNS / path).read_text())
        assert data.pop("packageSHA256") == digest, path
        return data

    def play(suffix):
        name = prefix + "_" + suffix
        archives = list((RUNS / name / "profile/Mods").glob("*.tfmod"))
        assert len(archives) == 1 and sha256(archives[0].read_bytes()).hexdigest() == digest
        assert "0 substitutions." in log(name)
        return inputs(name)

    check = report(prefix + "_results.json")
    assert check.pop("version") == manifest["version"]
    assert all(check[k] for k in ("replay", "stateSlot", "corners", "mouse", "pad", "gallery", "escape", "resumeFinal"))
    navigation = report(prefix + "_navigation.json")
    assert {"navigation", "expansion"} <= navigation.keys()
    worlds = report(prefix + "_worlds.json")
    campaign = worlds["levels"]
    assert len(campaign) == 18
    final = play("18")
    best = {k.removesuffix("_best") for k in final if k.startswith("hyrule_") and k.endswith("_best") and final[k]}
    assert len(best) == 18
    for i, level in enumerate(campaign, 1):
        after = play(f"{i:02}")
        # Each step adds exactly one victory, and all finished colonies survive.
        won = {k for k in best if after.get(k + "_best")}
        assert len(won) == i and all(after[k] == final[k] and after[k]["End"] == 1 for k in won)
        assert level["seals"] == (i - 1) // 2 and bool(level["restored"]) == (i % 2 == 0)
    replay = play("replay")["hyrule_pyramid"]
    assert replay["Well"] == worlds["replay"]["newWell"] == 345 and replay["Seals"] == 9
    rift = play("rift")["faille"]
    assert_colony(rift)
    assert rift["End"] == 1 and rift["HeroDead"] and rift["ZeldaDead"]
    assert play("rift_valbois")["faille"] == rift and play("rift_restart")["faille"]["End"] == 0
    assert play("lang")["language"] == "fr" and play("lang_en")["language"] == "en"
    portraits = report(prefix + "_portraits.json")["displays"]
    conditions = {(item["resolution"], item["aspect"], item["language"]) for item in portraits}
    assert len(portraits) == 6 and conditions == {
        ("1280x720", "auto", "en"), ("960x540", "auto", "fr"), ("1440x900", "auto", "en"),
        ("1680x720", "auto", "en"), ("1680x720", "16:9", "en"), ("1440x900", "16:9", "fr")
    }
    assert sum(item["imageChecks"] for item in portraits) == 280
    for item in portraits:
        assert item["worstMeanChannelError"] < 11
        play("art" + item["resolution"].split("x")[0] + ("fixed" if item["aspect"] == "16:9" else ""))
    phantom = report(prefix + "_phantom.json")
    assert phantom["activeSaveIdentical"] and phantom["chargeRestored"]
    assert not play("cancel")["colonie"]["PhantomCalled"]
    duel = play("clash")["colonie"]
    assert_colony(duel)
    assert duel == play("continue")["colonie"] and duel["End"] == 1
    saved, = [u for u in play("cast")["colonie"]["People"] if u["Role"] == 17]
    final_knight, = [u for u in duel["People"] if u["Role"] == 17]
    assert saved["Combo"] == phantom["midCombo"] and saved["Born"] == final_knight["Born"] == phantom["born"]
    assert duel["Well"] == phantom["well"] == 300 and final_knight["Hp"] == phantom["hp"] > 0
    assert set(phantom["finishingBlows"]) == {"Hero", "Zelda"} and duel["HumanLost"] == 31
    continuous = report(Path(live) / "long.json")
    assert continuous["identical"] and int(continuous["frames"]) > 28000
    assert inputs(live)["colonie"] == play("win")["colonie"]
    concurrent = dict(idle=check.pop("idle"), siege=check.pop("siege"))
    isolated = report(prefix + "_timing.json")
    for sample in ("idle", "siege"):
        play(sample + "_alone")
        assert int(isolated[sample]["frames"]) > 700
    perf = dict(**isolated, continuous=continuous, simultaneousCampaign=concurrent)
    runtime = dict(Triforge=re.search(r"\[START\] Triforge ([\d.]+)", log(prefix + "_win"))[1],
                   api=manifest["api"], sdk=check_output(["dotnet", "--version"], text=True).strip(),
                   arch=check_output(["sysctl", "-n", "machdep.cpu.brand_string"], text=True).strip())
    return dict(version=manifest["version"], packageSHA256=digest, gameTicksPerSecond=10, runtime=runtime,
                simulation=simulation(sim.read_text()), navigation=navigation, Valbois=check,
                EmberRift={k: rift[k] for k in (*check["victory"], "Bridges", "Casts", "Fronts")},
                campaign=campaign, replay=worlds["replay"], sealsEarned=replay["Seals"],
                portraits=portraits, phantom=phantom, performance=perf)


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("prefix", help="Common prefix of verify_game, realms, navigation and worlds")
    parser.add_argument("live", help="Name of the continuous long_play run")
    parser.add_argument("pack", type=Path)
    parser.add_argument("simulation_log", type=Path)
    args = parser.parse_args()
    print(json.dumps(collect(args.prefix, args.live, args.pack, args.simulation_log), indent=2, ensure_ascii=False))
