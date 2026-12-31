"""Export the game's twenty-one individual portraits with no UI or resampling."""
from hashlib import sha256
import json
from pathlib import Path
from struct import unpack
from subprocess import run
from tempfile import TemporaryDirectory
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
COLONY = ROOT / "Content/creatures.png"
SURFACE = ROOT / "Content/surface.png"
PHANTOM = ROOT / "Content/phantom.png"
NAMES = ("Imp-Pick", "Imp-Lamp", "Imp-Rupee", "Courier", "Scout", "Sentinel",
         "Spearman", "Crypt-Guard", "Smith", "Arcanist", "Giant", "Warden",
         "Footman", "Knight", "Archer", "Sapper", "Flail-Guard", "Link", "Zelda", "Hen", "Phantom-Knight")
ROLES = ("Miner", "Miner", "Miner", "Courier", "Scout", "Sentinel", "Pike", "Guard",
         "Smith", "Mage", "Giant", "Warden", "Foot", "Knight", "Bow", "Sapper",
         "Flail", "Hero", "Zelda", "Coop", "Phantom")
ARCHIVE = ROOT / "dist/Dungeon-Master-Portraits.zip"


def dimensions(path):
    with path.open("rb") as stream:
        header = stream.read(24)
    assert header[:8] == b"\x89PNG\r\n\x1a\n" and header[12:16] == b"IHDR"
    return unpack(">II", header[16:])


def cell(i):
    if ROLES[i] == "Phantom":
        width, height = dimensions(PHANTOM)
        assert width == height and width >= 352
        return PHANTOM, 0, 0, width
    # Work from the two edges independently to handle odd sheet dimensions.
    source, rows, ordinal = (COLONY, 3, i) if i < 12 else (SURFACE, 2, i - 12)
    width, height = dimensions(source)
    r, c = divmod(ordinal, 4)
    x, y = width * c // 4 + 5, height * r // rows + 5
    side = min(width * (c + 1) // 4 - 5 - x, height * (r + 1) // rows - 5 - y)
    assert side >= 352 and x + side < width and y + side < height
    return source, x, y, side


def export(folder, print_size=None):
    for i, name in enumerate(NAMES):
        sheet, x, y, side = cell(i)
        path = folder / (f"{i+1:02d}-{name}" + (".jpg" if print_size else ".png"))
        if sheet == PHANTOM and not print_size:
            path.write_bytes(sheet.read_bytes())
            yield path
            continue
        scale = ["-filter", "Lanczos", "-resize", f"{print_size}x{print_size}"] if print_size else []
        dest = ["-sampling-factor", "4:4:4", "-quality", "94", path] if print_size else ["PNG24:" + str(path)]
        run(["magick", sheet, "-crop", f"{side}x{side}+{x}+{y}", "+repage", *scale,
             "-strip", "-depth", "8", *dest], check=True)
        if not print_size:
            assert dimensions(path) == (side, side)
        yield path


def archive():
    data = json.loads((ROOT / "Content/equilibre.json").read_bytes())["Unités"]
    assert set(data) == set(ROLES) - {'Coop'}
    ARCHIVE.parent.mkdir(exist_ok=True)
    with TemporaryDirectory(dir=ARCHIVE.parent) as tmp:
        work = Path(tmp)
        entries = []
        file = work / ARCHIVE.name
        with ZipFile(file, "w", compression=ZIP_DEFLATED) as z:
            for i, art in enumerate(export(work)):
                path = "Dungeon-Master-Portraits/" + art.name
                role = ROLES[i]
                names = data.get(role, dict(Nom="Poule", EnglishName="Hen"))
                entries.append(dict(file=art.name, name=names["EnglishName"], nom=names["Nom"],
                                    role=role, pixels=dimensions(art)[0], sha256=sha256(art.read_bytes()).hexdigest()))
                z.write(art, path)
            z.writestr("Dungeon-Master-Portraits/index.json", json.dumps(entries, ensure_ascii=False, indent=2))
        with ZipFile(file) as z:
            assert z.testzip() is None and len(z.namelist()) == len(NAMES) + 1
            assert len(set(a["sha256"] for a in entries)) == len(NAMES)
            for a in entries:
                assert sha256(z.read("Dungeon-Master-Portraits/" + a["file"])).hexdigest() == a["sha256"]
        file.replace(ARCHIVE)
    print(ARCHIVE.name, len(entries), "unique portraits", ARCHIVE.stat().st_size, "bytes")


if __name__ == "__main__":
    archive()
