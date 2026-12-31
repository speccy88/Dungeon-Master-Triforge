using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

partial class Checks
{
    // Standalone title treatments for posters, transparent video overlays and small avatars.
    // Read the same 7 × 10 letter grids as the game. The SVGs require no installed fonts.
    static void WriteBrand()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        string dir = Path.Combine(root, "dist", "Dungeon-Master-Logo");
        Directory.CreateDirectory(dir);
        var source = File.ReadAllText(Path.Combine(root, "src/Game/Insignia.cs"));
        var alphabet = Regex.Matches(source, """\['([A-Z])'\]\s*=\s*(\[[01",\s]+\])""")
            .ToDictionary(m => m.Groups[1].Value[0], m => JsonSerializer.Deserialize<string[]>(m.Groups[2].Value));
        var files = new List<string>();
        string Target(string name)
        {
            files.Add(name);
            return Path.Combine(dir, name);
        }
        string master = Path.Combine(root, "Package/icon.png");
        File.Copy(master, Target("Crowned-Well.png"), true);
        File.Copy(Path.Combine(root, "Package/banner.png"), Target("Dungeon-Master-Banner.png"), true);
        string crest = Convert.ToBase64String(File.ReadAllBytes(master));
        void Layout(string name, int width, int height, int emblem, int x, int y, bool stacked)
        {
            var svg = new StringBuilder($"""
                <svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"
                  width="{width * 8}" height="{height * 8}" viewBox="0 0 {width} {height}">
                <title>Dungeon Master</title>
                """);
            if (emblem > 0)
                svg.Append($"<image x='2' y='{(height - emblem) / 2}' width='{emblem}' height='{emblem}' xlink:href='data:image/png;base64,{crest}'/>");
            void Sign(string word, int left, int top)
            {
                var paints = new Dictionary<string, StringBuilder>();
                void Rect(string ink, int u, int v, int w, int h)
                {
                    if (!paints.TryGetValue(ink, out var shapes))
                        paints.Add(ink, shapes = new());
                    shapes.Append($"M{u} {v}h{w}v{h}h-{w}Z");
                }
                for (int k = 0; k < word.Length; k++)
                {
                    if (word[k] == ' ')
                        continue;
                    var cell = alphabet[word[k]];
                    for (int j = 0; j < 10; j++)
                        for (int i = 0; i < 7; i++)
                            if (cell[j][i] == '1')
                            {
                                int u = left + (k * 8 + i) * 3, v = top + j * 3;
                                Rect("100e20", u - 2, v - 2, 7, 12);
                                Rect("84351e", u, v + 3, 3, 5);
                                Rect(j < 3 ? "ffedac" : j < 5 ? "ffc44b" : j < 7 ? "eb8f38" : "ffc759", u, v, 3, 3);
                                if (j == 0 || cell[j - 1][i] == '0')
                                    Rect("fff8df", u, v, 3, 1);
                                if (j == 9 || cell[j + 1][i] == '0')
                                    Rect("c87932", u, v + 2, 3, 1);
                            }
                }
                svg.Append("<g shape-rendering='crispEdges'>");
                foreach (var ink in new[] { "100e20", "84351e", "ffedac", "ffc44b", "eb8f38", "ffc759", "fff8df", "c87932" })
                    svg.Append($"<path fill='#{ink}' d='{paints[ink]}'/>");
                svg.AppendLine("</g>");
            }
            Sign(stacked ? "DUNGEON" : "DUNGEON MASTER", x, y);
            if (stacked)
                Sign("MASTER", x + 12, y + 43);
            string path = Target(name + ".svg");
            File.WriteAllText(path, svg.AppendLine("</svg>").ToString());
            var info = new ProcessStartInfo("rsvg-convert");
            info.ArgumentList.Add(path);
            info.ArgumentList.Add("-o");
            info.ArgumentList.Add(Target(name + ".png"));
            using var render = Process.Start(info);
            render.WaitForExit();
            Assert(render.ExitCode == 0, name);
        }
        Layout("Dungeon-Master-Wordmark", 345, 47, 0, 6, 6, false);
        Layout("Dungeon-Master-Wide", 409, 66, 62, 70, 15, false);
        Layout("Dungeon-Master-Stacked", 277, 104, 100, 106, 13, true);
        string zip = dir + ".zip";
        string stage = zip + "." + Guid.NewGuid().ToString("N");
        using (var output = ZipFile.Open(stage, ZipArchiveMode.Create))
            foreach (string name in files)
                output.CreateEntryFromFile(Path.Combine(dir, name), name);
        File.Move(stage, zip, true);
        Console.WriteLine(zip);
    }
}
