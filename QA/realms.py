"""End-to-end controls for both mines. All input goes through Triforge's test drivers."""

import argparse
import json
from pathlib import Path
from campaign import Play
from interface import inputs, log
from native import ROOT, RUNS, run
from verify_game import assert_colony


def journey(label, pack):
    p = Play()
    p.snapshot(-10)
    p.key("9")
    p.click(1113, 653, show=True)
    p.f += 12
    p.plan(0)
    p.key("T")
    p.click(846, 598, show=True)
    for row in (194, 287, 373, 461, 461):
        p.click(993, row, show=True)
    p.click(1090, 64, show=True)
    p.resume(0)
    p.shots.update(p.start + s * 30 for s in (5, 12, 20, 36))
    p.plan(55)
    p.key("1")
    p.grid(9, 20, 11, 20)
    p.grid(19, 20, 21, 20)
    p.grid(22, 13, 22, 14)
    p.key("8")
    p.grid(23, 15, 24, 15, True)
    p.key("0")
    p.click(1004, 400, show=True)
    p.resume(55)
    p.shots.update(p.start + s * 30 for s in (56, 62, 73))
    p.plan(85)
    p.key("6")
    p.grid(14, 18, 15, 19)
    p.wheel(-1)
    p.key("1")
    p.grid(25, 14, 26, 16, True)
    p.resume(85)
    p.plan(130)
    p.key("7")
    p.grid(16, 18, 17, 19)
    p.resume(130)
    p.plan(160)
    p.key("2")
    p.grid(9, 16, 10, 16)
    p.grid(9, 13, 10, 13)
    p.key("3")
    p.grid(11, 15, 13, 16)
    p.grid(12, 20, 13, 20)
    p.key("5")
    p.grid(19, 15, 20, 16)
    p.key("4")
    p.grid(19, 19, 22, 19)
    p.resume(160)
    p.shots.update(p.start + s * 30 for s in (171, 180, 188, 205))
    p.plan(210)
    p.device(2, 16, 10)
    p.device(1, 16, 11)
    p.device(3, 16, 12)
    p.key("1")
    p.grid(11, 12, 12, 12)
    p.grid(14, 21, 16, 21)
    p.resume(210)
    p.plan(270)
    p.device(2, 24, 15)
    p.device(1, 23, 15)
    p.key("1")
    p.grid(19, 12, 21, 12)
    p.key("8")
    p.grid(21, 21)
    p.wheel(-1)
    p.key("1")
    p.grid(21, 22, 21, 23)
    p.grid(17, 23, 20, 23)
    p.wheel(1)
    p.key("Home")
    p.resume(270)
    # The second batch of crates must wait for the last delivery.
    p.plan(312)
    p.key("O")
    p.device(3, 22, 15)
    for _ in range(3):
        p.key("O")
    p.resume(312)
    p.plan(350)
    p.device(2, 9, 11)
    p.device(1, 10, 11)
    p.device(3, 10, 12)
    p.resume(350)
    p.shots.update(p.start + s * 30 for s in (
        360, 373, 495, 540, 555, 675, 685,
        720, 724, 730, 736, 740, 746, 750, 760, 780, 805, 850, 880))
    p.play(label, pack=pack)
    both = inputs(label)
    assert both["realm"] == 1
    original, s = both["colonie"], both["faille"]
    assert_colony(s)
    assert_colony(original)
    assert original["Time"] < 20 and original["Gold"] == 120
    trace = log(label)
    print("Rift", {k: s[k] for k in (
        "Time", "End", "Bridges", "Casts", "Hit", "Well", "HumanLost", "FriendlyLost",
        "Extracted", "Deposited", "Manufactured", "Fronts")}, flush=True)
    assert "0 substitutions." in trace and trace.count("arrivée Hero #") == trace.count("arrivée Zelda #") == 1
    assert trace.count("ordre Dorm ") == 20 and trace.count("ordre Yard ") == 8
    assert s["Bridges"] == 3 and s["Casts"] == 1 and len(s["Fronts"]) == 3
    assert s["End"] == 1 and s["HeroDead"] and s["ZeldaDead"] and s["HumanLost"] == 37 and s["Well"] > 0
    assert s["Manufactured"] == 9 and s["Deposited"] == s["Extracted"] == 620
    assert both["rift_best"] >= 1
    return s


def resume(label, pack):
    saved = inputs(label)["faille"]
    target = label + "_valbois"
    run(target, pack=pack, previous=label, title=True, extra=["--DM_DIRECT=1"],
        shots="120;163;217;242;258;269;282;301;331;371;480;542;900",
        mouse="235:787,538;255-261:787,538:L;300:923,653;328-336:923,653:L")
    checks = inputs(target)
    assert checks["realm"] == 0 and checks["faille"] == saved and checks["colonie"]["Time"] > 50
    assert checks["rift_best"] == inputs(label)["rift_best"]
    # Switch back to the finished challenge and replay it. The other mine survives.
    name = label + "_restart"
    run(name, pack=pack, previous=target, title=True, extra=["--DM_DIRECT=1"],
        shots="121;183;214;221;237;257;272;292;322;343;377;450;760",
        mouse="240:1113,653;254-260:1113,653:L;310:516,536;338-348:516,536:L", keys="210-222:9")
    after = inputs(name)
    assert after["realm"] == 1 and after["faille"]["End"] == 0
    assert after["faille"]["Time"] < 100 and after["faille"]["Gold"] == 120
    assert after["rift_best"] == checks["rift_best"] and after["colonie"]["Time"] >= checks["colonie"]["Time"]
    print("Passed map switch, reload, replay and independent records")


def languages(label, pack):
    run(label, pack=pack, opening="valbois", title=True, extra=["--DM_DIRECT=1"],
        shots="145;220;248;275;320;339;352;390;432;501;560;711;870;1450;2910;5150",
        mouse="242:1206,597;266-276:1206,597:L;328:846,598;348-355:846,598:L;"
        "379:1002,185;393-398:1002,185:L;411:1093,65;427-434:1093,65:L")
    fr = inputs(label)
    assert fr["language"] == "fr" and fr["colonie"]["Extracted"] == 80
    back = label + "_en"
    run(back, pack=pack, previous=label, keep_settings=True, title=True, extra=["--DM_DIRECT=1"],
        shots="123;180;204;228;234;256;276;283;312;359;400;433;476;530;780;1510",
        keys="226-236:H;356-366:H", mouse="246:846,101;274-283:846,101:L")
    en = inputs(back)
    assert en["language"] == "en" and "language en" in log(back)
    assert en["colonie"]["Deposited"] == 80
    print("Passed English, French, saved language preference and English return")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    parser.add_argument("--only", choices=("journey", "resume", "languages"))
    args = parser.parse_args()
    pack = args.pack.resolve()
    name = args.prefix + "_rift"
    if not args.only or args.only == "journey":
        journey(name, pack)
    if not args.only or args.only == "resume":
        resume(name, pack)
    if not args.only or args.only == "languages":
        languages(args.prefix + "_lang", pack)


if __name__ == "__main__":
    main()
