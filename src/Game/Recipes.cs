using System.Text.Json;
using Triforge.Api;
using ValboisDungeon.Core;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

// Catalogue en mémoire uniquement. Les indices de cadrage désignent des poses du SDK.
// Aucun motif, tableau de couleurs du jeu ou octet de ROM n'est enregistré.
public sealed class Recipes
{
    public readonly Dictionary<string, Pixel> Textures = [];
    public readonly Dictionary<string, Pixel[]> Poses = [];
    public readonly List<string> Missing = [], Sizes = [];
    public Pixel this[string key] => Textures.GetValueOrDefault(key);
    public Pixel Frame(string name, int n)
    {
        var set = Poses[name];
        return set[Math.Abs(n) % set.Length];
    }
    readonly Dictionary<(BodyPose, int), Pixel[]> champion = [];
    public Pixel Champion(int face, bool moving, bool strike, bool spin, int step)
    {
        var pose = spin ? BodyPose.SpinAttacking : strike ? BodyPose.SwingingSword : BodyPose.Walking;
        if (!champion.TryGetValue((pose, face), out var frames))
            return Frame("Hero", 0);
        return frames[moving || strike || spin ? step % frames.Length : 0];
    }
    void ChampionPoses()
    {
        LinkLook look = new()
        {
            ShowsSword = false,
            ShowsShield = false
        };
        Facing[] directions = [Facing.Up, Facing.Right, Facing.Down, Facing.Left];
        foreach (var pose in new[] { BodyPose.Walking, BodyPose.SwingingSword, BodyPose.SpinAttacking })
            for (int d = 0; d < 4; d++)
            {
                List<Pixel> moves = [];
                for (int i = 0; i < PlayerCharacter.StepsOf(pose); i++)
                {
                    var pic = look.Picture(pose, i, directions[d]);
                    if (pic?.Image != null)
                        moves.Add(new Pixel(pic.Image).Actor(24 - pic.OffsetY, 23, 26));
                }
                if (moves.Count > 0)
                    champion[(pose, d)] = moves.ToArray();
            }
        Sizes.Add($"Champion {champion.Count} séries, {champion.Values.Sum(k => k.Length)} poses");
    }
    public Recipes(string path, bool substitute = false)
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(path, "recettes.json")));
        foreach (var pair in file.RootElement.GetProperty("Acteurs").EnumerateObject())
        {
            string key = pair.Name;
            var spec = pair.Value;
            if (spec[0].GetString() == "PhantomKnight")
            {
                Poses[key] = PhantomArt.Poses();
                Sizes.Add($"{key} {Poses[key].Length} poses");
                continue;
            }
            // Hand-drawn guard and Zelda poses are packaged as drawing instructions.
            // They are always available, including in the asset diagnostic.
            if (spec[0].GetString() is "RoyalZelda" or "RoyalLancer" or "RoyalCaptain")
            {
                Poses[key] = RoyalArt.Poses(Enum.Parse<Role>(key));
                continue;
            }
            List<Pixel> set = [];
            try
            {
                if (!substitute)
                {
                    if (spec[0].GetString() == "Standing")
                    {
                        set.Add(new(Game.Graphics.Link.Standing()));
                        ChampionPoses();
                    }
                    else
                    {
                        var src = Game.Sprites[Enum.Parse<SpriteId>(spec[0].GetString())].Pictures;
                        if (src.Exists)
                            for (int i = 3; i < spec.GetArrayLength(); i++)
                            {
                                var f = src.Frame(spec[i].GetInt32(), spec[2].GetInt32(), spec[1].GetInt32());
                                if (f?.Image == null)
                                    continue;
                                var img = new Pixel(f.Image);
                                int feet = f.OriginY + 16;
                                set.Add(key switch
                                {
                                    "Red" or "Blue" => img.Fit(7, 10),
                                    "Giant" => img.Actor(feet + 4, 25, 29),
                                    "Cucco" => img.Actor(feet, 13, 12),
                                    "Guard" => img.Actor(feet + 5, 19, 30),
                                    "Smith" => img.Actor(img.H, 21, 20),
                                    "Bow" => img.Actor(feet, 24, 23),
                                    _ => img.Actor(feet, 20, 27)
                                });
                                var pose = set[^1];
                                if (i == 3)
                                    Sizes.Add($"{key} {pose.W}×{pose.H} +{pose.Overhang}");
                            }
                    }
                }
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or InvalidDataException) { Missing.Add(key + " · " + e.Message); }
            if (set.Count == 0)
            {
                Missing.Add(key);
                set.Add(StandIn(key));
            }
            Poses[key] = set.ToArray();
        }
        // GreenRupee est engendré par un autre sprite. Sa pose isolée est absente de Pictures.
        Poses["Green"] = [Poses["Blue"][0].Repaint(c => Pack(Red(c), Blue(c), Green(c)))];
        foreach (var pair in file.RootElement.GetProperty("Sols").EnumerateObject())
        {
            string key = pair.Name;
            var spec = pair.Value;
            try
            {
                if (!substitute)
                {
                    var look = Enum.Parse<RoomId>(spec[0].GetString());
                    var def = new RoomDefinition { Floor1 = spec[1].GetInt32(), Floor2 = 14, Layout = RoomLayout.OneRoom };
                    def.CopyLookFrom(Game.World.Rooms[look].Definition);
                    var drawn = Game.Graphics.RoomDrawing(def);
                    var img = new Pixel(drawn.Picture(20, 20, 4, 4));
                    Textures[key] = key switch
                    {
                        "Claimed" => img.Repaint(c => Add(c, 10, 12, 15)),
                        "Earth" => img.Repaint(c => Add(c, 1, -3, 2)),
                        "Dorm" => img.Repaint(c => Add(c, 24, 3, 13)),
                        "Treasury" => img.Repaint(c => Add(c, 15, 3, -6)),
                        "Archive" => img.Repaint(c => Add(c, 15, 7, 31)),
                        _ => img
                    };
                    if (key == "Passage")
                        Textures["Lamp"] = new(drawn.Lamp(true));
                }
            }
            catch (ArgumentException e) { Missing.Add(key + " · " + e.Message); }
            if (!Textures.ContainsKey(key))
            {
                Missing.Add(key);
                Pixel tile = new(32, 32);
                uint baseColor = RGB(key switch
                {
                    "Earth" => 0x825239,
                    "Stone" => 0x292840,
                    "Claimed" => 0x666272,
                    "Passage" => 0x514238,
                    "Treasury" => 0x9c783e,
                    "Coop" => 0x99643d,
                    "Archive" => 0x573977,
                    "Dorm" => 0x823e4c,
                    _ => 0x536075
                });
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                        tile.Dot(x, y, Tint(baseColor, (x % 16 == 0 || y % 16 == 0 ? 185 : 225) + Noise(x, y) % 41));
                Textures[key] = tile;
            }
        }
        foreach (var pair in file.RootElement.GetProperty("Objets").EnumerateObject())
        {
            string key = pair.Name;
            var spec = pair.Value;
            try
            {
                if (!substitute)
                {
                    var look = Enum.Parse<RoomId>(spec[0].GetString());
                    string id = spec[2].GetString();
                    var pic = spec[1].GetString() switch
                    {
                        "Single" => Game.Graphics.Object(look, Enum.Parse<RoomSingleObject>(id)),
                        "Special" => Game.Graphics.Object(look, Enum.Parse<RoomSpecialObject>(id)),
                        _ => Game.Graphics.Object(look, Enum.Parse<RoomObjectId>(id))
                    };
                    if (pic.Image != null)
                        Textures[key] = new Pixel(pic.Image);
                }
            }
            catch (ArgumentException e) { Missing.Add(key + " · " + e.Message); }
            if (!Textures.ContainsKey(key))
            {
                Missing.Add(key);
                continue;
            }
            var im = Textures[key];
            Textures[key] = key switch
            {
                "Steps" => im.Repaint(c => Mix(c, RGB(0x777583), 95)),
                "Pillar" => im.Fit(12, 24),
                "Open" => im.Fit(20, 16),
                "Chest" => im.Fit(15, 16),
                "Plinth" => im.Fit(18, 13),
                "Idol" => im.Fit(16, 23),
                "Spike" => im.Fit(15, 15),
                _ => im.Fit(16, 16)
            };
        }
    }
    static Pixel StandIn(string key)
    {
        var p = new Pixel(16, 18);
        uint body = RGB(key == "Cucco" ? 0xffecd5 : key == "Hero" ? 0xff596a : 0x56c3ae);
        if (Enum.TryParse<Role>(key, out var role) && role is >= Role.Foot and <= Role.Zelda)
            body = RGB(role == Role.Hero ? 0xffc052 : 0xda5962);
        if (key is "Blue" or "Red")
        {
            p.Oval(8, 9, 4, 6, RGB(key == "Blue" ? 0x3198ff : 0xff364d));
            return p.Fit(8, 9);
        }
        p.Oval(8, 10, 7, 7, RGB(0x1f152a));
        p.Oval(8, 9, 6, 6, body);
        p.Rect(4, 8, 9, 4, RGB(0x241836));
        p.Rect(6, 9, 2, 2, RGB(0xfffaae));
        p.Rect(10, 9, 2, 2, RGB(0xfffaae));
        p.Line(2, 0, 4, 5, body);
        p.Line(14, 0, 12, 5, body);
        if (key == "Hero")
        {
            p.Rect(3, 3, 11, 3, RGB(0xffaf30));
            p.Rect(7, 0, 3, 4, RGB(0xfff8d0));
        }
        return p;
    }
}
