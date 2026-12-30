"""Vérifie les refus du lanceur avec des profils synthétiques et un paquet local."""

import sys
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / "scripts"))
import profile as setup


class Installation(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.tf = Path(self.temp.name)
        self.pf = self.tf / "Profiles/dungeon-master-1-1"
        self.package = root / "dist" / setup.PACKAGE
        self.mods = self.pf / "Mods"
        self.game = self.tf / "Triforge"
        self.game.touch()
        for key, value in [("TF", self.tf), ("PROFILE", self.pf), ("ENGINE", self.game)]:
            mock = patch.object(setup, key, value)
            mock.start()
            self.addCleanup(mock.stop)

    def add_game(self, edited=False):
        folder = self.tf / "LauncherData/roms/test"
        folder.mkdir(parents=True, exist_ok=True)
        setup.write_json(folder / "rom.json", dict(edited=edited, label="USA"))
        for ext in ["dat", "tables"]:
            (folder / ("zelda3_assets." + ext)).write_bytes(b"test")
        return folder / "zelda3_assets.dat"

    def fixture(self):
        src = self.add_game()
        self.mods.mkdir(parents=True)
        (self.pf / ".dungeon-master").write_text(setup.ID)
        setup.write_json(self.pf / "profile.json", dict(rom="test"))
        (self.mods / setup.PACKAGE).write_bytes(self.package.read_bytes())
        setup.verify(self.package)
        with zipfile.ZipFile(self.package) as pkg:
            pkg.extractall(self.mods / setup.ID)
        return src

    def test_existing(self):
        self.pf.mkdir(parents=True)
        prior = self.pf / "saves"
        prior.mkdir()
        target = prior / "partie"
        target.write_bytes(b"existant")
        with self.assertRaisesRegex(RuntimeError, "unrelated"):
            setup.install()
        self.assertEqual(target.read_bytes(), b"existant")
        self.assertFalse(self.mods.exists())

    def test_no_asset(self):
        with self.assertRaisesRegex(RuntimeError, "USA"):
            setup.install()
        self.add_game(edited=True)
        with self.assertRaisesRegex(RuntimeError, "USA"):
            setup.install()
        self.assertFalse(self.pf.exists())

    def test_symlink(self):
        self.pf.parent.mkdir(parents=True)
        folder = self.tf / "ailleurs"
        folder.mkdir()
        self.pf.symlink_to(folder, target_is_directory=True)
        with self.assertRaisesRegex(RuntimeError, "unrelated"):
            setup.install()
        self.assertEqual(list(folder.iterdir()), [])

    def test_repeat(self):
        src = self.fixture()
        save = self.pf / "saves"
        save.mkdir()
        (save / "jeu").write_text("colonie")
        self.assertEqual(setup.install(), src)
        self.assertEqual((save / "jeu").read_text(), "colonie")
        self.assertEqual(setup.install(), src)

    def test_another_mod(self):
        self.fixture()
        (self.mods / "Etranger").mkdir()
        with self.assertRaisesRegex(RuntimeError, "Another mod"):
            setup.check(self.pf)

    def test_integrity(self):
        self.fixture()
        (self.mods / setup.ID / "Content/valbois.map").write_text("altération")
        with self.assertRaisesRegex(RuntimeError, "changed"):
            setup.check(self.pf)

    def test_unexpected_data(self):
        strange = self.tf / "autre.tfmod"
        strange.write_bytes(self.package.read_bytes())
        with zipfile.ZipFile(strange, "a") as mod:
            mod.writestr("capture.png", b"test")
        with self.assertRaisesRegex(RuntimeError, "Unexpected"):
            setup.verify(strange)


if __name__ == "__main__":
    unittest.main()
