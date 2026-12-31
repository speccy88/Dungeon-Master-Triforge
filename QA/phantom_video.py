"""Capture the Phantom Knight's winning fight, verify it, and cut a silent demo.

Run after verify_game.py, portraits.py and phantom.py, using the same prefix.
The native replay is rendered at the game's 2x setting. An integer 2x crop
and a half-speed replay make the small combat cels visible during the duel.
"""
from argparse import ArgumentParser
from hashlib import sha256
import json
from pathlib import Path
from subprocess import run, check_output
from tempfile import TemporaryDirectory

from campaign import state
from interface import log
from native import ROOT, RUNS, run as game
from phantom import FRAMES, KEYS, MOUSE, captures
from verify_game import verify

RECORD = (*range(216, 397, 3), *range(537, 1261, 3))
OUTPUT = ROOT / "dist/1.3.0/Phantom-Knight-gameplay.mp4"


def capture(prefix, pack):
    verify(pack)
    name = prefix + "_film"
    game(name, pack=pack, title=True, previous=prefix + "_break", extra=["--DM_DIRECT=1"],
         shots=captures(FRAMES, RECORD), keys=KEYS, mouse=MOUSE, timeout=360, keep_frames=RECORD)
    assert "Phantom 24 poses" in log(name) and "0 substitutions." in log(name)
    assert state(name) == state(prefix + "_clash"), "The recorded battle differs from the checked run"


def render(prefix, pack):
    name = prefix + "_film"
    path = RUNS / name
    result = json.loads((RUNS / (prefix + "_phantom.json")).read_text())
    assert result["packageSHA256"] == sha256(pack.read_bytes()).hexdigest()
    assert (path / "profile/Mods" / pack.name).read_bytes() == pack.read_bytes()
    assert state(name) == state(prefix + "_clash")
    assert all(f"hp=0 t={t}" in log(name) for t in result["finishingBlows"].values())
    cards = RUNS / (prefix + "_art1280")
    art = json.loads((cards / "frames.json").read_text())["card20"]
    frames = [cards / f"shot_{art}.png"] * 44

    def clip(start, end, repeat=1):
        for frame in range(start, end + 1, 3):
            assert frame in RECORD
            frames.extend([path / f"shot_{frame}.png"] * repeat)

    # Let the viewer read the power, then watch the in-game arrival.
    clip(216, 276)
    clip(279, 279, 10)
    clip(282, 291)
    clip(291, 291, 10)
    clip(294, 393)
    clip(537, 561)
    clip(564, 564, 22)
    clip(567, 609)
    # Full UI on approach, then a pixel-aligned close-up and back out.
    begin = len(frames)
    clip(612, 783, 2)
    end = len(frames)
    clip(786, 798)
    clip(834, 912)
    clip(945, 1206)
    clip(1209, 1209, 18)
    filters = (
        f"[0:v]split=3[a][b][c];[a]trim=end_frame={begin},setpts=PTS-STARTPTS[first];"
        f"[b]trim=start_frame={begin}:end_frame={end},setpts=PTS-STARTPTS,"
        "crop=640:360:402:128,scale=1280:720:flags=neighbor,setsar=1[close];"
        f"[c]trim=start_frame={end},setpts=PTS-STARTPTS[last];"
        "[first][close][last]concat=n=3:v=1:a=0,format=yuv420p[out]"
    )
    OUTPUT.parent.mkdir(exist_ok=True, parents=True)
    with TemporaryDirectory(dir=OUTPUT.parent) as temp:
        tmp = Path(temp)
        for i, source in enumerate(frames):
            assert source.is_file(), source
            (tmp / f"{i:04}.png").symlink_to(source)
        movie = tmp / OUTPUT.name
        run(["ffmpeg", "-v", "error", "-threads", "2", "-framerate", "20", "-i", tmp / "%04d.png",
             "-filter_complex_threads", "2", "-filter_complex", filters, "-map", "[out]", "-an",
             "-c:v", "libx264", "-preset", "fast", "-threads", "3", "-crf", "16", "-movflags", "+faststart",
             "-metadata", "title=Dungeon Master | Phantom Knight", movie], check=True)
        probe = json.loads(check_output(["ffprobe", "-v", "error", "-count_frames", "-show_streams",
                                         "-of", "json", movie]))
        stream, = probe["streams"]
        assert (stream["width"], stream["height"], stream["codec_name"]) == (1280, 720, "h264")
        assert int(stream["nb_read_frames"]) == len(frames) and stream["pix_fmt"] == "yuv420p"
        assert movie.stat().st_size < 20_000_000
        movie.replace(OUTPUT)
        print(OUTPUT.name, len(frames), "frames,", stream["duration"], "s,", OUTPUT.stat().st_size, "bytes")


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    parser.add_argument("--render-only", action="store_true")
    opt = parser.parse_args()
    if not opt.render_only:
        capture(opt.prefix, opt.pack.resolve())
    render(opt.prefix, opt.pack.resolve())
