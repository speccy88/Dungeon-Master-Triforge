using ValboisDungeon.Art;
using System.Diagnostics;
partial class Checks
{
    // Ces fichiers originaux ne dépendent d'aucun service du jeu, même hors ligne.
    static void WriteCovers()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        void Export(string name, Pixel pic, int scale)
        {
            string path = Path.Combine(root, ".triforge", "covers");
            Directory.CreateDirectory(path);
            string source = Path.Combine(path, name + ".ppm");
            using (var file = File.Create(source))
            {
                file.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{pic.W} {pic.H}\n255\n"));
                foreach (uint px in pic.Bits)
                    file.Write(new byte[] { (byte)px, (byte)(px >> 8), (byte)(px >> 16) });
            }
            string dest = Path.Combine(root, name == "title" ? ".triforge/covers" : "Package", name + ".png");
            ProcessStartInfo info = new("magick");
            foreach (string arg in new[] { source, "-sample", $"{scale * 100}%", "-strip", "PNG24:" + dest })
                info.ArgumentList.Add(arg);
            using var task = Process.Start(info);
            task.WaitForExit();
            Assert(task.ExitCode == 0, "Conversion de la couverture");
        }
        Export("icon", Insignia.Icon(), 3);
        Export("banner", Insignia.Banner(), 4);
        Export("title", Insignia.Title(), 4);
    }
}
