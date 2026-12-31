using ValboisDungeon.Art;
using System.Diagnostics;
partial class Checks
{
    // Ces fichiers originaux ne dépendent d'aucun service du jeu, même hors ligne.
    static void WriteCovers()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        string master = Path.Combine(root, "Package", "icon.png");
        void Convert(params string[] args)
        {
            ProcessStartInfo info = new("magick");
            foreach (string arg in args)
                info.ArgumentList.Add(arg);
            using var task = Process.Start(info);
            task.WaitForExit();
            Assert(task.ExitCode == 0, "Conversion de la couverture");
        }
        Convert(master, "-filter", "Lanczos", "-resize", "72x72", "-strip",
            "PNG32:" + Path.Combine(root, "Content", "medal.png"));
        void Export(string name, Pixel pic, int centre)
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
            Convert(source, "-sample", "400%", "(", master, "-filter", "Lanczos", "-resize", "320x320", ")",
                "-geometry", $"+{4 * centre - 160}+32", "-compose", "Over", "-composite", "-strip", "PNG24:" + dest);
        }
        Export("banner", Insignia.Banner(), 81);
        Export("title", Insignia.Title(), 160);
    }
}
