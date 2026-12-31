using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed class Chamber(Room type)
{
    public readonly Room Type = type;
    public readonly List<int> Tiles = [];
    public readonly List<int> Stations = [];
    public bool Connected;
}

public sealed partial class Mine
{
    public readonly Rules R;
    public readonly Colony S;
    public Cell[] C => S.Grid;
    public readonly Unit[] AtCell = new Unit[Size];
    public readonly bool[] Linked = new bool[Size];
    public readonly Chamber[] Group = new Chamber[Size];
    public readonly List<Chamber> Rooms = [];
    public readonly List<int>[] Stations = Enum.GetValues<Room>().Select(_ => new List<int>()).ToArray();
    public readonly HashSet<int> OccupiedBeds = [];
    public readonly List<int> WorkSites = [], Piles = [];
    public readonly Dictionary<int, int[]> Paths = [];
    public int Revision
    {
        get; private set;
    }
    public bool Debug;
    public int Capacity
    {
        get; private set;
    }
    public int Count(Room room) => Stations[(int)room].Count;
    public int FreeBeds => Count(Room.Dorm) - OccupiedBeds.Count;
    public int MaxWell => R.Puits + S.Seals * Hyrule.SealHp;
    public bool Detection => S.Research >= StudyTicks;
    public bool SlowSeal => S.Research >= 2 * StudyTicks;
    public Stats Data(Unit u) => R.Unités[u.Role];
    public Unit Find(int id) => id > 0 ? S.People.Find(a => a.Id == id) : null;
    public int Value(Cell c) => c.Land == Ground.Ore ? (c.Vein < 0 ? R.Filon : R.FilonRiche).Sum() : 0;
    public bool Alert => S.WaveOn || S.Lanes.Length > 0;
    public bool Full => S.Gold >= Capacity || Count(Room.Treasury) == 0;
    public Action<string> Trace;
    public Wave[] Waves => R.Campaign(S.Realm);
    public Mine(Rules rules, string[] map, Colony state = null, Realm realm = Realm.Valbois, string imprint = null, int seals = 0)
    {
        R = rules;
        S = state ?? new Colony { Realm = realm };
        if (state?.Grid is { Length: LegacySide * LegacySide })
            GrowLegacyMap(map);
        if (state == null)
        {
            if (map.Length != N || map.Any(row => row.Length != N))
                throw new InvalidDataException(Tr("Carte 64 × 64 attendue", "Expected a 64 × 64 map"));
            for (int p = 0; p < Size; p++)
            {
                char ch = map[Y(p)][X(p)];
                C[p] = Cell.FromMap(ch);
                if (ch is 'A' or 'B' or 'C')
                    S.Gates[ch - 'A'] = p;
            }
            S.Gold = R.Départ;
            S.Seals = realm.OnRoute() ? Math.Clamp(seals, 0, Hyrule.Shadow.Length) : 0;
            S.Well = MaxWell;
            if (realm.Dark())
                Reflect(imprint);
            S.NextWave = Waves[0].À * Hz;
            S.NextGuest = R.Arrivée * Hz;
            foreach (int p in new[] { NearWell(-1, -2), NearWell(-6, -1), NearWell(2, 2), NearWell(-3, 1) })
                Spawn(Role.Miner, p);
            S.People[0].Goal = NearWell(1, -2);
            S.People[1].Goal = NearWell(-7, -2);
        }
        if (S.Version != 1 || S.MirrorVeins is not { Length: <= 4 } || S.MirrorVeins.Any(p => !Valid(p)) || (uint)S.Seals > Hyrule.Shadow.Length || !Enum.IsDefined(S.Realm) || C is not { Length: Size } || C.Any(c => c == null) ||
            S.Gates is not { Length: 3 } || S.Gates.Any(p => !Valid(p) || C[p].Land != Ground.Floor) ||
            S.Sound is not { Length: 3 } || S.Wave < 0 || S.Wave > Waves.Length)
            throw new InvalidDataException(Tr("Partie incompatible", "Incompatible save"));
        foreach (var u in S.People)
            AtCell[u.Pos] = u;
        Rebuild();
        if (state == null && realm.Dark() && imprint != null)
            S.MirrorVeins = SurveyMirror();
        // Apply the opening rule to a pre-attack save before painting its first frame.
        HoldFirstWave();
    }
    public Unit Spawn(Role role, int pos)
    {
        if (!Valid(pos) || AtCell[pos] != null || !C[pos].Pass)
            throw new InvalidOperationException(Tr("Sortie occupée", "Exit blocked"));
        var a = new Unit
        {
            Id = S.NextId++,
            Role = role,
            Hp = R.Unités[role].Vie,
            Pos = pos,
            Prev = pos,
            Born = S.Time,
            Due = S.Time + Hz * R.Paie,
            Face = 2,
            Hunger = role >= Role.Scout && role < Role.Foot ? Hz * (R.Repas / 2) : 0
        };
        AtCell[pos] = a;
        S.People.Add(a);
        return a;
    }
    public void Say(string text, int p = -1, bool warning = false, int seconds = 6)
    {
        if (S.Notices.Any(n => n.Text == text && n.Until > S.Time + 2 * Hz))
            return;
        S.Notices.RemoveAll(n => n.Text == text);
        S.Notices.Add(new(text, p, S.Time + seconds * Hz, warning));
        if (S.Notices.Count > 6)
            S.Notices.RemoveAt(0);
        Trace?.Invoke($"{Clock(S.Time)} {text} ({p})");
    }
    public void Emit(Fx k, int p, int dest = -1, int duration = 7, int variant = 0) =>
        S.Events.Add(new(k, p, dest < 0 ? p : dest, S.Time, duration, variant));

    public void Rebuild(int overflowAt = -1)
    {
        Revision++;
        Array.Clear(Group);
        Array.Clear(Linked);
        Rooms.Clear();
        WorkSites.Clear();
        Piles.Clear();
        foreach (var list in Stations)
            list.Clear();
        Queue<int> frontier = new();
        foreach (int p in Ring)
            if (C[p].Pass)
            {
                Linked[p] = true;
                frontier.Enqueue(p);
            }
        while (frontier.TryDequeue(out int p))
            for (int d = 0; d < 4; d++)
            {
                int q = Next(p, d);
                if (Valid(q) && !Linked[q] && C[q].Pass)
                {
                    Linked[q] = true;
                    frontier.Enqueue(q);
                }
            }
        Capacity = 0;
        for (int p = 0; p < Size; p++)
        {
            if (C[p].Job != null)
                WorkSites.Add(p);
            if (C[p].Gems?.Count > 0)
                Piles.Add(p);
            if (C[p].Room == Room.None || Group[p] != null)
                continue;
            var g = new Chamber(C[p].Room);
            Rooms.Add(g);
            Group[p] = g;
            frontier.Enqueue(p);
            while (frontier.TryDequeue(out int q))
            {
                g.Tiles.Add(q);
                g.Connected |= Linked[q];
                for (int d = 0; d < 4; d++)
                {
                    int k = Next(q, d);
                    if (Valid(k) && C[k].Room == g.Type && Group[k] == null)
                    {
                        Group[k] = g;
                        frontier.Enqueue(k);
                    }
                }
            }
            // Une station par lot connexe. Les liens sont reconstruits sans stocker de références dans la partie.
            int width = R.Surfaces[g.Type];
            for (int i = 0; i + width <= g.Tiles.Count; i += width)
                g.Stations.Add(g.Tiles[i]);
            if (g.Connected)
                Stations[(int)g.Type].AddRange(g.Stations);
            if (g.Type == Room.Treasury)
                Capacity += g.Stations.Count * R.Trésor;
        }
        Rehouse();
        var nests = Stations[(int)Room.Coop];
        foreach (var p in S.Nests.Keys.Where(p => !nests.Contains(p)).ToList())
            S.Nests.Remove(p);
        foreach (int p in nests)
            S.Nests.TryAdd(p, S.Time + Hz * R.Éclosion);
        // Une vente ne déplace aucune poule. Si son nid disparaît, elle reste disponible
        // pour un repas. La nouvelle limite ne s'applique qu'aux prochaines éclosions.
        foreach (var b in S.Birds)
            if (Group[b.Pos]?.Type != Room.Coop || !nests.Contains(b.Home) ||
                Group[b.Pos] != Group[b.Home])
            {
                b.Home = Group[b.Pos]?.Type == Room.Coop ?
                    Group[b.Pos].Stations.Where(nests.Contains)
                        .OrderBy(p => S.Birds.Count(other => other != b && other.Home == p))
                        .ThenBy(p => Distance(p, b.Pos)).FirstOrDefault(-1) : -1;
            }
        if (S.Gold > Capacity)
        {
            int excess = S.Gold - Capacity;
            S.Gold = Capacity;
            Spill(Valid(overflowAt) ? overflowAt : Ring.First(p => C[p].Pass), Change(excess));
        }
        foreach (var u in S.People)
        {
            if (u.Worker && u.Task >= 0 && !ReachTask(u))
                Release(u);
            if (u.Resident && u.Act == Act.Craft && (u.Task < 0 || C[u.Task].Job == null ||
                !Stations[(int)Room.Forge].Contains(u.Goal)))
                Release(u);
            if (u.Act == Act.Train && !Stations[(int)Room.Yard].Contains(u.Goal))
                Release(u);
            if (u.Act == Act.Study && !Stations[(int)Room.Archive].Contains(u.Goal))
                Release(u);
            if (u.Bird > 0 && (S.Birds.Find(b => b.Id == u.Bird) is not { } prey || !Route(u.Pos, prey.Pos)))
                Release(u);
        }
        if (Debug)
            Paths.Clear();
    }
    public void Rehouse()
    {
        OccupiedBeds.Clear();
        var slots = Stations[(int)Room.Dorm];
        foreach (var u in S.People.Where(u => u.Resident && !u.Leaving && u.Alive).OrderByDescending(u => R.Unités[u.Role].Lits))
        {
            int n = Data(u).Lits;
            if (slots.Count - OccupiedBeds.Count < n)
            {
                u.Bed = u.Bed2 = -1;
                continue;
            }
            int Get(int old)
            {
                int pick = slots.Contains(old) && !OccupiedBeds.Contains(old) ? old : slots.Where(p => !OccupiedBeds.Contains(p)).MinBy(p => Distance(p, u.Pos));
                OccupiedBeds.Add(pick);
                return pick;
            }
            u.Bed = Get(u.Bed);
            u.Bed2 = n == 2 ? Get(u.Bed2) : -1;
        }
    }
    static List<int> Change(int amount)
    {
        List<int> bag = [];
        foreach (int v in new[] { 20, 5, 1 })
            while (amount >= v)
            {
                amount -= v;
                bag.Add(v);
            }
        return bag;
    }
    public void Spill(int p, IEnumerable<int> bag)
    {
        (C[p].Gems ??= []).AddRange(bag);
        C[p].DropTime = S.Time;
        int i = Piles.BinarySearch(p);
        if (i < 0)
            Piles.Insert(~i, p);
    }
    public void Step()
    {
        if (S.End != Result.Running)
            return;
        S.Time++;
        S.Events.RemoveAll(e => S.Time - e.Born >= e.Life);
        S.Notices.RemoveAll(n => n.Until <= S.Time);
        ExpirePhantom();
        ResolvePower();
        Breeding();
        Siege();
        Devices();
        for (int i = 0; i < S.People.Count; i++)
        {
            Unit a = S.People[i];
            if (!a.Alive || a.Stun > S.Time)
                continue;
            if (a.Worker)
                Worker(a);
            else if (a.Human)
                Invade(a);
            else if (a.Role == Role.Phantom)
                Hunt(a);
            else
                Resident(a);
        }
        if (S.People.RemoveAll(a => !a.Alive) > 0)
            Rehouse();
        if (S.Time % Hz == 0)
        {
            bool full = (Full || Piles.Any(p => C[p].Gems?.All(g => g > Capacity - S.Gold) == true)) && (S.Loose + S.Transit) > 0;
            if (full && !S.Full)
                Say(Tr("Trésorerie pleine", "Treasury full"), Piles.FirstOrDefault(Centre), true, 10);
            S.Full = full;
        }
        if (S.Well <= 0)
            S.End = Result.Lost;
        // A pre-1.2 finale may already be in progress with no Zelda in its queue.
        else if (S.Wave == Waves.Length && !S.WaveOn &&
            (!S.Realm.Royal() || S.HeroDead && (!S.ZeldaArrived || S.ZeldaDead)))
            S.End = Result.Won;
    }
}
