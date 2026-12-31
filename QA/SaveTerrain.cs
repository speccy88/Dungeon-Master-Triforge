using System.Text.Json;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void SaveTerrain()
    {
        // Match Triforge's IncludeFields defaults as well as the simulator's
        // named enum serializer. Check the *uncompressed* representation too.
        var native = new JsonSerializerOptions { IncludeFields = true };
        string Raw(Cell[] cells) => JsonSerializer.Serialize(cells, native);
        foreach (var realm in Enum.GetValues<Realm>())
        {
            Start(realm);
            foreach (var plan in Mine.StartPlans)
                m.PlacePlan(plan);
            Run(12);
            string expected = Raw(c), json = JsonSerializer.Serialize(s, native);
            Assert(json.Length < expected.Length / 12, "save too large");
            var copy = JsonSerializer.Deserialize<Colony>(json, native);
            Assert(Raw(copy.Grid) == expected);
            Assert(copy.Grid.Distinct(ReferenceEqualityComparer.Instance).Count() == Size);
            Restore();
            var old = JsonSerializer.Deserialize<Colony>("{\"Grid\":" + expected + "}", native);
            Assert(Raw(old.Grid) == expected, "old format");
        }
        // A queued order, a completed defense, abandoned gems and a bridge
        // each require their state even when a tile looks like plain floor.
        c[0].Cracks = 3;
        c[1].Job = new Order { Price = 42, Owner = 8, Work = 11, Direction = 3, Box = 245 };
        c[2].Gems = [20, 5, 5];
        c[2].Picker = 2;
        c[3].Locked = c[3].Braced = c[3].Seen = true;
        c[3].Device = Device.Door;
        c[3].Hp = 86;
        c[4].Bridge = true;
        string frozen = JsonSerializer.Serialize(s, native);
        Assert(Raw(c) == Raw(JsonSerializer.Deserialize<Colony>(frozen, native).Grid));
        try
        {
            JsonSerializer.Deserialize<Colony>(frozen.Replace("***", "..."), native);
            Assert(false, "unreferenced data");
        }
        catch (JsonException) { }

        foreach (var realm in new[] { Realm.Valbois, Realm.Rift })
        {
            Start(realm);
            const int side = Mine.LegacySide;
            int before = Centre;
            int Small(int p) => p < 0 ? p : (Y(p) - Mine.Padding) * side + X(p) - Mine.Padding;
            var sites = Enumerable.Range(0, side * side).Select(Mine.ExpandCell).ToArray();
            var former = sites.Select(p => c[p]).ToArray();
            for (int i = 0; i < former.Length; i++)
                if (i / side is 0 or side - 1 || i % side is 0 or side - 1)
                    former[i] = new Cell { Land = Ground.Stone };
            s.Gates = [side * 10, 12, side * 19 - 1];
            foreach (int gate in s.Gates)
                former[gate] = new Cell();
            s.Grid = former;
            foreach (var unit in s.People)
            {
                unit.Pos = Small(unit.Pos);
                unit.Prev = Small(unit.Prev);
                unit.Goal = Small(unit.Goal);
            }
            var positions = s.People.Select(u => Mine.ExpandCell(u.Pos)).ToArray();
            s.Rally[0] = Small(before);
            s.Pending = new Invocation(0, Small(before));
            var imported = JsonSerializer.Deserialize<Colony>(JsonSerializer.Serialize(s, native), native);
            m = new(m.R, File.ReadAllLines(Path.Combine(dir, realm.FileName())), imported, realm);
            Assert(c.Length == Size && c[Centre].Land == Ground.Well && s.Pending.Target == before && s.Rally[0] == before);
            Assert(s.Gates.All(p => Distance(p, Centre) >= Mid - 1));
            Assert(positions.SequenceEqual(s.People.Select(u => u.Pos)));
            Assert(Mine.ExpandCell(-1) == -1);
            Restore();
        }
    }
}
