using System.Diagnostics;
using System.Text.Json;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    readonly string dir = Path.Combine(AppContext.BaseDirectory, "Content");
    Mine m;
    Colony s => m.S;
    Cell[] c => m.C;
    static bool log;
    int max;
    void Start(Realm realm = Realm.Valbois)
    {
        m = new(Rules.Load(dir), File.ReadAllLines(Path.Combine(dir, realm.FileName())), realm: realm);
        if (log)
            m.Trace = Console.WriteLine;
        max = 4;
    }
    static void Assert(bool ok, string error = "assertion")
    {
        if (!ok)
            throw new Exception(error);
    }
    // Scenario coordinates refer to the original central 32-tile blueprint.
    static int Plot(int x, int y) => NearWell(x - 16, y - 16);
    void Do(Tool tool, int x, int y, int x2 = -1, int y2 = -1, int direction = 0)
    {
        foreach (int p in Box(Plot(x, y), x2 < 0 ? Plot(x, y) : Plot(x2, y2)))
        {
            var check = m.OrderAt(p, tool, direction);
            Assert(check.Ok, $"{tool} ({X(p)},{Y(p)}) · {check.Text}");
        }
    }
    void Invariants()
    {
        Assert(s.Money >= 0 && s.Gold <= m.Capacity, "trésorerie");
        Assert(m.R.Départ + s.Extracted + s.Refunded == s.Transit + s.Loose + s.Spent + s.Gold, "conservation");
        HashSet<int> positions = [], ids = [], beds = [];
        foreach (var a in s.People)
        {
            Assert(ids.Add(a.Id) && positions.Add(a.Pos) && a.Alive && m.AtCell[a.Pos] == a && c[a.Pos].Pass, "occupation");
            Assert(a.Cargo <= m.R.Portage, "sac trop lourd");
            if (a.Bed >= 0)
                Assert(beds.Add(a.Bed), "lit double");
            if (a.Bed2 >= 0)
                Assert(beds.Add(a.Bed2), "grand lit double");
            if (a.Bird > 0)
                Assert(s.Birds.Single(b => b.Id == a.Bird).Who == a.Id, "réservation poule");
        }
        foreach (var b in s.Birds)
        {
            Assert(ids.Add(b.Id) && s.Birds.Count(j => j.Pos == b.Pos) == 1 && c[b.Pos].Pass, "poule dupliquée ou bloquée");
            Assert(b.Who == 0 || m.Find(b.Who)?.Bird == b.Id, "réservation de poule orpheline");
        }
        Assert(m.OccupiedBeds.SetEquals(beds) && m.FreeBeds >= 0, "index des lits");
        Assert(m.WorkSites.SequenceEqual(Enumerable.Range(0, Size).Where(q => c[q].Job != null)), "index des chantiers");
        Assert(m.Piles.SequenceEqual(Enumerable.Range(0, Size).Where(q => c[q].Gems?.Count > 0)), "index des rubis");
        foreach (int p in m.WorkSites)
        {
            var j = c[p].Job;
            Assert(j != null, "chantier disparu");
            if (j.Owner > 0)
                Assert(m.Find(j.Owner)?.Task == p, "réservation du chantier");
            if (j.Carrier > 0)
                Assert(m.Find(j.Carrier)?.Crate == p && j.Box < 0, "double caisse");
        }
        foreach (int p in m.Piles)
        {
            var t = c[p];
            Assert(t.Gems?.Count > 0, "pile vide");
            if (t.Picker > 0)
                Assert(m.Find(t.Picker)?.Task == p, "réservation des rubis");
        }
        Assert(s.People.Count(a => a.Role == Role.Hero) <= 1, "deux champions");
        max = Math.Max(max, s.People.Count);
    }
    void Run(int seconds, Func<bool> until = null)
    {
        for (int k = 0; k < seconds * Hz && s.End == Result.Running; k++)
        {
            if (until?.Invoke() == true)
                return;
            m.Step();
            if (k % 10 == 0)
                Invariants();
        }
        Invariants();
        if (until != null && !until())
            throw new Exception($"délai dépassé à {Clock(s.Time)}");
    }
    void Opening(bool ore)
    {
        Do(Tool.Dorm, 10, 17, 13, 19);
        Do(Tool.Coop, 19, 17, 22, 18);
        Do(Tool.Yard, 12, 13, 13, 14);
        Assert(s.Reserved == 116 && s.Money == 4);
        if (ore)
            Do(Tool.Dig, 20, 13, 21, 14);
    }
    void Report()
    {
        Console.WriteLine($"{Clock(s.Time)} {s.End} puits={s.Well} pertes={s.FriendlyLost}/{s.HumanLost} or={s.Gold} extraits={s.Extracted} dépôts={s.Deposited} lit={m.Count(Room.Dorm)} nids={m.Count(Room.Coop)} poules={s.Birds.Count} repas={s.Meals} travaux={m.WorkSites.Count} max={max}");
        if (log)
            foreach (var a in s.People)
                Console.WriteLine($"#{a.Id} {a.Role} {a.Act} {X(a.Pos)},{Y(a.Pos)} -> {a.Goal} vie={a.Hp} moral={a.Mood} xp={a.Xp} faim={a.Hunger}");
    }
    void First()
    {
        Opening(true);
        Run(105);
        Report();
        Assert(!s.Tutorial && s.Deposited > 0 && s.Meals > 0 && m.Count(Room.Dorm) == 6 && m.Count(Room.Coop) == 2 && m.Count(Room.Yard) == 1);
        m.CallWave();
        Run(80);
        Report();
        Assert(s.End == Result.Running && s.HumanLost == 4 && s.Well > 0);
    }
    void Auto()
    {
        Opening(true);
        Run(1100);
        Report();
    }
    void Loss()
    {
        Assert(m.CallWave() && s.FirstWaveCalled && !m.Protected);
        Restore();
        Run(500);
        Report();
        Assert(s.End == Result.Lost && !m.CanRecover);
    }
    static void Main(string[] args)
    {
        if (args.Contains("--phantom"))
        {
            PhantomSheet();
            return;
        }
        if (args.Contains("--brand"))
        {
            WriteBrand();
            return;
        }
        if (args.Contains("--covers"))
        {
            WriteCovers();
            return;
        }
        writeOrders = args.Contains("--orders");
        if (writeOrders)
            Locale.English = true;
        log = args.Contains("--log");
        var o = new Checks();
        var tests = new Dictionary<string, Action>{{"protection",o.OpeningProtection},{"reconstruction",o.Recovery},{"zelda",o.RoyalChampions},{"pacte",o.PhantomPact},{"balayage",o.PhantomCombat},{"duel",o.PhantomDuel},{"armure",o.PhantomSprites},{"premier",o.First},{"simple",o.Auto},{"siège",o.Campaign},{"défaite",o.Loss},
            {"terrain",o.SaveTerrain},{"géographie",o.Geography},{"expansion",o.Expansion},{"hyrule",o.Expedition},{"retour",o.ReturnJourney},{"rythme",o.Tempo},{"devis",o.Quotes},{"relève",o.Relays},{"boussole",o.Dial},
            {"rectangle",o.Rectangle},{"trésor",o.FullStorage},{"salles",o.Rooms},{"accès",o.Access},{"secours",o.Relief},
            {"sentinelle",o.Sentinel},{"repas",o.Race},{"sortie",o.BlockedWell},{"métiers",o.Specialists},{"caisses",o.Craft},
            {"bruit",o.Sound},{"brèche",o.Barricades},{"tir",o.Ranged},{"champion",o.LastWave},{"reprise",o.Replay},{"caméra",o.Projection},{"variantes",o.Variants},
            {"croisement",o.Stalled},{"nids",o.CoopSplit},{"réservation",o.RingBlocked},{"vente",o.Sales},{"tactique",o.Tactics},{"plans",o.Plans},{"pont",o.Crossing},{"pouvoirs",o.Strategy},{"ciblage",o.Targeting},{"faille",o.RiftCampaign},{"stress",o.Stress}};
        foreach (var (key, test) in tests)
        {
            if ((key is "variantes" or "stress" or "hyrule" or "retour" || args.Any(a => !a.StartsWith("--"))) && !args.Contains(key))
                continue;
            o.Start();
            var time = Stopwatch.StartNew();
            try
            {
                test();
                Console.WriteLine($"OK {key} · {time.Elapsed.TotalMilliseconds:F1} ms");
            }
            catch { o.Report(); throw; }
        }
    }
}
