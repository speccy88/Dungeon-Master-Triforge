using System.Diagnostics;
using ValboisDungeon.Art;

partial class Checks
{
    // Export only our own integer-pixel cels. No installed game or game data
    // is involved. The same index function/flip drives rendering in Scene.
    static void PhantomSheet()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        string folder = Path.Combine(root, "dist", "Phantom-Knight");
        Directory.CreateDirectory(folder);
        var frames = PhantomArt.Poses();
        var p = new Pixel(PhantomArt.Width * PhantomArt.Frames, PhantomArt.Height * 4);
        int[] order = [2, 3, 1, 0];
        for (int j = 0; j < order.Length; ++j)
            for (int i = 0; i < PhantomArt.Frames; ++i)
            {
                int baseIndex = PhantomArt.Frame(order[j], 0, false, 0);
                Pixel img = frames[baseIndex + i];
                p.Paste(img, i * img.W, j * img.H, order[j] == 1);
            }
        void Export(string name, params string[] extra)
        {
            var info = new ProcessStartInfo("magick") { RedirectStandardInput = true, UseShellExecute = false };
            foreach (var arg in new[] { "-size", $"{p.W}x{p.H}", "-depth", "8", "rgba:-" }.Concat(extra))
                info.ArgumentList.Add(arg);
            info.ArgumentList.Add("-strip");
            info.ArgumentList.Add("PNG32:" + Path.Combine(folder, name + ".png"));
            using var task = Process.Start(info);
            using (var writer = new BinaryWriter(task.StandardInput.BaseStream))
                foreach (uint px in p.Bits)
                    writer.Write(px);
            task.WaitForExit();
            Assert(task.ExitCode == 0, "Phantom export");
        }
        Export("Phantom-Knight");
        Export("Phantom-Knight-4x", "-background", "#242034", "-alpha", "remove", "-sample", "400%");
    }
}
