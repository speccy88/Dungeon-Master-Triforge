"""Crée les deux archives par sélection explicite, sans parcourir les profils ni les fichiers privés."""

import argparse
import hashlib
import subprocess
import sys
import zipfile
from pathlib import Path
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
from profile import PACKAGE, VERSION, verify

DIST = ROOT / "dist"
APP = DIST / VERSION / "Dungeon Master.app"
PLAYER = DIST / f"Dungeon-Master-macOS-{VERSION}.zip"
SOURCE = DIST / f"Dungeon-Master-sources-{VERSION}.zip"


def check(ok, message):
    if not ok:
        raise RuntimeError(message)


def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def bundle(destination, entries):
    with TemporaryDirectory(dir=ROOT / ".triforge") as stage:
        output = Path(stage) / destination.name
        with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
            for source, name in sorted(entries, key=lambda item: item[1]):
                check(source.is_file() and not source.is_symlink(), str(source))
                check(".." not in Path(name).parts and not name.startswith("/"), name)
                check(
                    all(
                        item not in name.lower()
                        for item in (
                            ".triforge/",
                            "shot_",
                            "assets.dat",
                            ".sfc",
                            ".smc",
                            ".sav",
                            ".tables",
                            ".log",
                            "__pycache__",
                            "/profiles/",
                        )
                    ),
                    name,
                )
                for marker in (str(Path.home()), str(ROOT), str(ROOT.parent)):
                    check(marker.encode() not in source.read_bytes(), "Chemin personnel dans " + name)
                archive.write(source, name)
        with zipfile.ZipFile(output) as archive:
            check(
                archive.testzip() is None and len(archive.namelist()) == len(set(archive.namelist())),
                str(output),
            )
            for f, name in entries:
                check(f.read_bytes() == archive.read(name), name)
        output.replace(destination)
    print(len(entries), "fichiers", destination.name, sha(destination))


def player():
    verify(DIST / PACKAGE)
    files = [
        "Contents/Info.plist",
        "Contents/MacOS/DungeonMaster",
        "Contents/Resources/DungeonMaster.icns",
        "Contents/Resources/dist/" + PACKAGE,
        "Contents/Resources/scripts/profile.py",
        "Contents/Resources/scripts/settings.json",
        "Contents/_CodeSignature/CodeResources",
    ]
    check(
        sha(DIST / PACKAGE) == sha(APP / "Contents/Resources/dist" / PACKAGE),
        "Paquet du lanceur différent",
    )
    for file in ("profile.py", "settings.json"):
        check(
            sha(ROOT / "scripts" / file) == sha(APP / "Contents/Resources/scripts" / file),
            "Lanceur à reconstruire",
        )
    subprocess.run(["codesign", "--verify", "--strict", str(APP)], check=True)
    entries = [(APP / f, "Dungeon Master/Dungeon Master.app/" + f) for f in files]
    for lang in ("EN", "FR"):
        name = "Dungeon-Master-Guide-" + lang + ".pdf"
        entries.append((ROOT / "output/pdf" / name, "Dungeon Master/" + name))
    entries.append((ROOT / "docs/Installation.txt", "Dungeon Master/Installation.txt"))
    trial = DIST / VERSION
    command = "Try Phantom Knight.command"
    if (trial / command).is_file():
        for filename in (command, "Practice/phantom_trial.py"):
            script = trial / filename
            check(sha(script) == sha(ROOT / "scripts" / script.name), "Rebuild the practice launcher")
            entries.append((script, "Dungeon Master/" + filename))
        entries.append((trial / "Practice/Valbois.json", "Dungeon Master/Practice/Valbois.json"))
    bundle(PLAYER, entries)


def sources():
    files = [
        ".editorconfig",
        ".gitignore",
        "ValboisDungeon.csproj",
        "ValboisDungeonMod.cs",
        "Triforge.Mod.targets",
        "Triforge.Shaders.targets",
        "Triforge.Setup.sh",
        "Triforge.Setup.ps1",
        "Triforge.Setup.png",
        "Shaders/Triforge.fxh",
        "Play-Dungeon-Master.command",
        "README.md",
        "README.fr.md",
        "TESTS.md",
        "Properties/PublishProfiles/Triforge.pubxml",
        "Package/README.md",
        "Package/banner.png",
        "Package/icon.png",
        "Package/package.json",
        "Content/campaign.json",
        "Content/medal.png",
        "Content/light.png",
        "Content/shadow.png",
        "Content/creatures.png",
        "Content/surface.png",
        "Content/phantom.png",
        "docs/Landscape-art.md",
        "docs/Guide-preview-EN.jpg",
        "docs/Guide-preview-FR.jpg",
        "Content/recettes.json",
        "Content/equilibre.json",
        "docs/Opening.svg",
        "docs/Ouverture.svg",
        "docs/Installation.txt",
        "docs/Essais.json",
        "scripts/Info.plist",
        "scripts/Launcher.swift",
        "scripts/mac_app.sh",
        "scripts/Try Phantom Knight.command",
        "scripts/phantom_trial.py",
        "scripts/profile.py",
        "scripts/settings.json",
        "QA/Checks.csproj",
    ]
    for pattern in ["Content/*.map", "src/Core/*.cs", "src/Game/*.cs", "QA/*.cs", "QA/*.py",
                    "docs/guide/*.png", "docs/guide/*.jpg"]:
        files.extend(str(f.relative_to(ROOT)) for f in ROOT.glob(pattern))
    bundle(SOURCE, [(ROOT / name, "ValboisDungeon/" + name) for name in files])


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--only", choices=["mac", "source"])
    options = ap.parse_args()
    DIST.mkdir(exist_ok=True)
    (ROOT / ".triforge").mkdir(exist_ok=True)
    if options.only != "source":
        player()
    if options.only != "mac":
        sources()
    if not options.only:
        with (DIST / f"SHA256SUMS-{VERSION}.txt").open("w") as sums:
            # Keep the guides used by earlier checksums intact when packaging a new version.
            exports = [DIST / PACKAGE, PLAYER, SOURCE]
            for lang in ("EN", "FR"):
                name = f"Dungeon-Master-Guide-{lang}.pdf"
                guide = DIST / VERSION / name
                guide.write_bytes((ROOT / "output/pdf" / name).read_bytes())
                exports.append(guide)
            exports.extend(kit for kit in (DIST / "Dungeon-Master-Portraits.zip",
                           DIST / "Dungeon-Master-Logo.zip", DIST / "Dungeon-Master-Phantom-Knight.zip",
                           DIST / VERSION / "Phantom-Knight-gameplay.mp4") if kit.is_file())
            for file in exports:
                print(sha(file), file.relative_to(DIST).as_posix(), sep="  ", file=sums)
