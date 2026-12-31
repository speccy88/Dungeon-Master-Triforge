"""Assemble and verify the Phantom Knight art kit from the C# runtime cels.

Run dotnet run --project QA -c Release -- --phantom first.
"""
from hashlib import sha256
import json
from pathlib import Path
from subprocess import check_output, run
from tempfile import TemporaryDirectory
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "dist" / "Phantom-Knight"
SHEET = ART / "Phantom-Knight.png"
LARGE = ART / "Phantom-Knight-4x.png"
PORTRAIT = ROOT / "Content" / "phantom.png"
MOVIE = ART / "Phantom-Knight.gif"
INDEX = ART / "sprite.json"
ARCHIVE = ART.parent / "Dungeon-Master-Phantom-Knight.zip"
ROWS = ["down", "left", "right", "up"]
COLUMNS = ["idle", "breath", "stepA", "stepB", "windup", "strike", "followThrough", "recover"]
# A tick lasts 1/60s. A six-tick walk or strike cel therefore lasts 10 cs.
IDLE = [(0, 70), (1, 70)]
WALK = [(2, 10), (0, 10), (3, 10), (0, 10)]
STRIKE = [(i, 10) for i in range(4, 8)]


def pixels(*args):
    # Discard invisible color differences under fully transparent pixels.
    return check_output(["magick", *args, "-background", "#242034", "-alpha", "remove",
                         "-alpha", "off", "-depth", "8", "rgb:-"])


def export():
    info = check_output(["magick", "identify", "-format", "%wx%h:%[opaque]", SHEET]).decode()
    assert info.lower() == "328x136:false", info
    assert check_output(["magick", "identify", "-format", "%wx%h", LARGE]) == b"1312x544"
    with TemporaryDirectory(dir=ART) as folder:
        tmp = Path(folder)
        run(["magick", SHEET, "-crop", "41x34", "+repage", "-sample", "800%", "-strip",
             tmp / "cel-%02d.png"], check=True)
        cels = sorted(tmp.glob("cel-*.png"))
        assert len(cels) == 32
        rgb = [pixels(p) for p in cels]
        assert len(set(rgb)) == len(cels)
        for i in range(8):
            assert pixels(cels[i + 8], "-flop") == rgb[i + 16]
        reel = []
        for row in (0, 1, 3, 2):
            for col, delay in IDLE + WALK * 2 + STRIKE + [(0, 18)]:
                reel.append((8 * row + col, delay))
        gif = tmp / MOVIE.name
        args = ["magick", "-dispose", "Background", "-loop", "0"]
        for cel, delay in reel:
            args.extend(["-delay", str(delay), cels[cel]])
        run(args + ["-strip", gif], check=True)
        # Decode all four directions, including transparent transitions, to
        # guard against stale sword/tip pixels from the previous frame.
        assert pixels(gif, "-coalesce") == b"".join(rgb[i] for i, _ in reel)
        gif.replace(MOVIE)
        files = {p.name: p for p in (SHEET, LARGE, MOVIE)}
        files["Phantom-Knight-portrait.png"] = PORTRAIT
        data = dict(name="Phantom Knight", nom="Chevalier fantôme", sheet=SHEET.name,
                    cellWidth=41, cellHeight=34, spacing=0, margin=0, origin="top-left",
                    anchorPixels=[20, 34], rows=ROWS, columns=COLUMNS, mirror={"right": "left"},
                    animations={k: [dict(column=col, milliseconds=cs * 10) for col, cs in seq]
                                for k, seq in dict(idle=IDLE, walk=WALK, attack=STRIKE).items()},
                    sha256={name: sha256(file.read_bytes()).hexdigest() for name, file in files.items()})
        INDEX.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n")
        files[INDEX.name] = INDEX
        archive = tmp / ARCHIVE.name
        with ZipFile(archive, "w", compression=ZIP_DEFLATED) as z:
            for name, path in files.items():
                z.write(path, "Phantom-Knight/" + name)
        with ZipFile(archive) as z:
            assert z.testzip() is None and len(z.namelist()) == len(files)
            for name, path in files.items():
                assert z.read("Phantom-Knight/" + name) == path.read_bytes()
        archive.replace(ARCHIVE)
    print(ARCHIVE.name, len(cels), "sprite cels,", len(reel), "verified animation frames,",
          ARCHIVE.stat().st_size, "bytes")


if __name__ == "__main__":
    export()
