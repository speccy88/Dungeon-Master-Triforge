using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void Expansion()
    {
        // Dig south through the old boundary to establish a second treasury.
        // All coordinates in this test are full map coordinates, not Plot().
        Start(Realm.Woods);
        int original = m.Capacity;
        int first = At(34, 38), last = At(34, 52);
        Assert(m.OrderArea(first, last, Tool.Dig).Count == 15);
        Run(75, () => s.Deposited == 30);
        Restore();
        Run(100, () => m.Linked[last] && c[last].Owned);
        Assert(m.OrderArea(At(33, 49), At(33, 52), Tool.Dig).Count == 4);
        Run(60, () => m.WorkSites.Count == 0);
        Assert(m.OrderArea(At(33, 49), At(34, 50), Tool.Treasury).Count == 4);
        Run(45, () => m.Capacity == original + m.R.Trésor * 4);
        Assert(m.OrderArea(At(31, 52), At(32, 52), Tool.Dig).Count == 2);
        int local = 0;
        Run(75, () =>
        {
            foreach (var fx in s.Events)
                if (fx.Kind == Fx.Coin && fx.Born == s.Time && Y(fx.Pos) >= 48)
                    local += fx.Variant;
            return s.Deposited == 70;
        });
        Assert(local == 40 && s.Extracted == s.Deposited && s.Wave == 0);
        Report();
        Restore();
        Assert(c[At(33, 49)].Room == Room.Treasury && m.Linked[At(31, 52)]);
    }

    void Geography()
    {
        var medals = new Dictionary<Realm, int>();
        int Best(Realm realm) => medals.GetValueOrDefault(realm);
        foreach (Realm r in Enum.GetValues<Realm>())
        {
            Start(r);
            Assert(s.Gates.Distinct().Count() == 3 && s.Gates.All(q => Distance(q, Centre) >= Mid - 1));
            Assert(X(s.Gates[0]) == 0 && Y(s.Gates[1]) == 0 && X(s.Gates[2]) == N - 1);
            var paths = Enumerable.Range(0, 3).Select(i => m.Approach(i).ToArray()).ToArray();
            Assert(paths.All(route => route.Length >= 32 && Ring.Contains(route[^1]) && route.All(p => c[p].Pass)));
            Assert(c.Any(t => t.Land == Ground.Water) == r.Water());
            Assert(c.Any(t => t.Land is Ground.Lava or Ground.Water) == r.Crossings());
            var visited = new HashSet<int>(Ring);
            var queue = new Queue<int>(Ring);
            while (queue.TryDequeue(out int pos))
                for (int d = 0; d < 4; d++)
                {
                    int p = Next(pos, d);
                    if (Valid(p) && (c[p].Pass || c[p].Land is Ground.Ore or Ground.Soil) && visited.Add(p))
                        queue.Enqueue(p);
                }
            int diggable = visited.Count(p => c[p].Land == Ground.Soil);
            Console.WriteLine($"{r} · {string.Join("/", paths.Select(path => path.Length - 1))} · {diggable} terrains");
            Assert(diggable > 1400 && visited.Any(p => c[p].Land == Ground.Ore && Distance(p, Centre) > 28));
            if (!r.OnRoute())
                continue;
            Assert(r.Opposite().Opposite() == r);
            Assert(r.Unlocked(Hyrule.Cleared(Best)));
            if (r.Dark())
                continue;
            Assert(!r.Opposite().Unlocked(Hyrule.Cleared(Best)));
            if (r.Index() + 1 < Hyrule.Route.Length)
                Assert(!Hyrule.Route[r.Index() + 1].Unlocked(Hyrule.Cleared(Best)));
            medals[r] = 1;
            Assert(r.Opposite().Unlocked(Hyrule.Cleared(Best)));
        }
        Assert(Hyrule.Cleared(Best) == Hyrule.Route.Length);
    }

    // A standing set of player orders: no spawning, currency edits or manual
    // kills. Try optional expansions only when the site and budget allow it.
    // Optional input list used by QA/worlds.py. Only player commands are
    // exported. The native game constructs and saves its own complete state.
    static bool writeOrders;
    void FieldOrders()
    {
        var commands = new List<object>();
        void Plan(Tool tool, int x, int y, int u, int v, int facing = 0)
        {
            if (m.OrderArea(Plot(x, y), Plot(u, v), tool, facing).Count > 0)
                commands.Add(new
                {
                    at = s.Time,
                    tool = tool.ToString(),
                    x,
                    y,
                    u,
                    v,
                    facing
                });
        }
        void IfPossible(Tool t, int x, int y, int facing = 0) => Plan(t, x, y, x, y, facing);
        foreach (var plan in Mine.StartPlans)
            if ((!s.Realm.Dark() || plan.Tool != Tool.Dig) && m.PlacePlan(plan))
                commands.Add(new
                {
                    at = s.Time,
                    starter = Array.IndexOf(Mine.StartPlans, plan)
                });
        // In the reflection, the old veins have moved outward. Mark visible seams.
        void Survey()
        {
            var seams = Enumerable.Range(0, Size)
                .Where(p => c[p].Land == Ground.Ore && c[p].Job == null &&
                    Enumerable.Range(0, 4).Any(d => Valid(Next(p, d)) && m.Linked[Next(p, d)]))
                .OrderBy(p => Distance(p, Centre)).Take(8).ToList();
            foreach (int p in seams)
                IfPossible(Tool.Dig, X(p) - Mine.Padding, Y(p) - Mine.Padding);
        }
        if (s.Realm.Dark())
            Survey();
        AtTime(55);
        Plan(Tool.Dig, 8, 17, 9, 19);
        Plan(Tool.Dig, 6, 11, 7, 13);
        IfPossible(Tool.Dig, 22, 13);
        IfPossible(Tool.Dig, 11, 12);
        if (s.Realm.Dark())
            Survey();
        AtTime(85);
        Plan(Tool.Forge, 14, 18, 15, 19);
        Plan(Tool.Dig, 19, 10, 20, 11);
        Plan(Tool.Dig, 21, 12, 22, 12);
        AtTime(130);
        Plan(Tool.Archive, 16, 18, 17, 19);
        Plan(Tool.Dorm, 11, 15, 13, 16);
        Plan(Tool.Coop, 19, 19, 22, 19);
        IfPossible(Tool.Dig, 22, 20);
        AtTime(170);
        Plan(Tool.Treasury, 9, 16, 10, 16);
        Plan(Tool.Dorm, 12, 20, 13, 20);
        Plan(Tool.Yard, 19, 15, 20, 16);
        IfPossible(Tool.Spikes, 16, 10);
        IfPossible(Tool.Door, 16, 11);
        IfPossible(Tool.Turret, 16, 12);
        Plan(Tool.Dig, 17, 21, 20, 22);
        Plan(Tool.Bridge, 17, 21, 20, 21);
        AtTime(245);
        Plan(Tool.Dig, 19, 23, 20, 24);
        Plan(Tool.Dig, 23, 21, 24, 22);
        IfPossible(Tool.Spikes, 6, 14);
        IfPossible(Tool.Door, 7, 14);
        IfPossible(Tool.Turret, 8, 14, 3);
        RoundTrip();
        AtTime(300);
        IfPossible(Tool.Seal, 8, 13);
        IfPossible(Tool.Spikes, 22, 15);
        IfPossible(Tool.Turret, 21, 15, 1);
        if (s.Realm is Realm.Castle or Realm.Pyramid or Realm.Turtle)
        {
            Survey();
            AtTime(365);
            IfPossible(Tool.Spikes, 23, 14);
            IfPossible(Tool.Door, 23, 15);
            IfPossible(Tool.Turret, 22, 14, 1);
            IfPossible(Tool.Seal, 8, 15);
            AtTime(400);
            Plan(Tool.Yard, 17, 11, 18, 12);
            IfPossible(Tool.Fix, 16, 16);
        }
        if (s.Realm == Realm.Pyramid)
        {
            // Prepare a second defensive line inside the dried-up moat.
            IfPossible(Tool.Turret, 12, 14, 3);
            IfPossible(Tool.Turret, 19, 14, 1);
            IfPossible(Tool.Spikes, 17, 12);
            IfPossible(Tool.Seal, 15, 12);
            IfPossible(Tool.Spikes, 18, 14);
            IfPossible(Tool.Turret, 16, 13, 0);
        }
        Run(850);
        if (writeOrders)
            Console.WriteLine("PLAY " + System.Text.Json.JsonSerializer.Serialize(new
            {
                site = s.Realm.ToString(),
                id = (int)s.Realm,
                name = s.Realm.Name(),
                index = s.Realm.Index(),
                dark = s.Realm.Dark(),
                key = s.Realm.Key(),
                commands,
                expected = new
                {
                    s.Time,
                    s.Well,
                    s.Hit,
                    s.Extracted,
                    s.Deposited,
                    s.Gold,
                    s.Meals,
                    s.FriendlyLost,
                    s.HumanLost,
                    s.Wave,
                    s.Manufactured
                }
            }));
    }
    // Finish the Light World without any well bonuses. Enter the hardest
    // reflection first, then revisit earlier sites using their old layouts.
    void ReturnJourney()
    {
        var best = new Dictionary<Realm, int>();
        var imprints = new Dictionary<Realm, string>();
        int Best(Realm r) => best.GetValueOrDefault(r);
        foreach (var r in Hyrule.Route.Concat(Hyrule.Shadow.Reverse()))
        {
            Assert(r.Unlocked(Hyrule.Cleared(Best)));
            int seals = Hyrule.Shadow.Count(other => Best(other) > 0);
            string imprint = r.Dark() ? imprints[r.Light()] : null;
            m = new Mine(m.R, File.ReadAllLines(Path.Combine(dir, r.FileName())), realm: r, imprint: imprint, seals: seals);
            Assert(m.MaxWell == m.R.Puits + seals * Hyrule.SealHp);
            Assert(s.RestoredTiles == (r.Dark() ? Mine.ImprintRooms(imprint) : 0));
            FieldOrders();
            Console.Write($"{r} · {seals} sceaux · ");
            Report();
            Assert(s.End == Result.Won);
            best[r] = 1;
            if (!r.Dark())
                imprints[r] = m.Imprint();
        }
        Assert(best.Count == 18 && imprints.Count == 9);
    }
    void Expedition()
    {
        int wins = 0;
        foreach (var r in Hyrule.Route)
        {
            m = new Mine(m.R, File.ReadAllLines(Path.Combine(dir, r.FileName())), realm: r, seals: wins / 2);
            FieldOrders();
            Console.Write($"{r} · ");
            Report();
            if (s.End != Result.Won)
                continue;
            wins++;
            var imprint = m.Imprint();
            var stage = r.Opposite();
            int resources = c.Sum(m.Value) + s.Extracted;
            var reflected = new Mine(m.R, File.ReadAllLines(Path.Combine(dir, stage.FileName())),
                realm: stage, imprint: imprint, seals: r.Index());
            Assert(!ReferenceEquals(s.Grid, reflected.C));
            Assert(reflected.MaxWell == 300 + r.Index() * Hyrule.SealHp);
            Assert(reflected.S.RestoredTiles == Mine.ImprintRooms(imprint));
            Assert(reflected.C.Sum(reflected.Value) == resources && reflected.S.Gold >= m.R.Lutin);
            Assert(c.Select((cell, p) => cell.Room == reflected.C[p].Room).All(equal => equal));
            Assert(!reflected.C.Any(t => t.Job != null || t.Device != Device.None));
            Assert(reflected.S.MirrorVeins.Length > 0);
            Assert(reflected.EstimatePlan(Mine.StartPlans[0]).CanPlace);
            m = reflected;
            Restore();
            FieldOrders();
            Console.Write($"{stage} · ");
            Report();
            if (s.End == Result.Won)
                wins++;
        }
        Console.WriteLine($"Victoires {wins}/18");
        Assert(wins == 18);
    }
}
