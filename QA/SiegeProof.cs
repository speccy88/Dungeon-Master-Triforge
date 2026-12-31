using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
partial class Checks
{
    void Sound()
    {
        // Populate the colony for the ordinary timed siege, with no extra mining.
        Opening(false);
        Assert(m.Forecast(3).SequenceEqual(new[] { 0, 1, 2 }));
        Do(Tool.Dig, 20, 14);
        Run(38);
        Assert(s.Sound.SequenceEqual(new[] { 0, 2, 0 }) && m.Forecast(1)[0] == 1);
        Do(Tool.Dig, 9, 17, 9, 19);
        AtTime(170);
        Do(Tool.Dig, 20, 13, 22, 13);
        AtTime(194);
        Assert(s.Sound.SequenceEqual(new[] { 4, 2, 0 }) && m.Forecast(1)[0] == 0);
        Assert(s.Lanes.Length == 0);
        AtTime(195);
        Assert(s.Lanes.Single() == 0 && s.NextWave - s.Time == 450);
        Run(44);
        Assert(s.Sound[1] == 6 && m.Forecast(1)[0] == 1 && s.Lanes.Single() == 0);
        AtTime(240);
        Assert(s.Wave == 1 && s.Sound[0] == 2 && s.Sound[1] == 6 && s.Queue.Count == 3 && s.Queue.All(e => e.Lane == 0));
        Assert(!m.CallWave() && s.People.Any(a => a.Human));
    }
    void Barricades()
    {
        int[] blocks = [Next(s.Gates[0], 1), Next(s.Gates[1], 2), Next(s.Gates[2], 3)];
        for (int i = 0; i < 3; i++)
        {
            Assert(m.OpenGate(i));
            var t = c[blocks[i]];
            t.Owned = true;
            t.Device = Device.Wall;
            t.Hp = m.R.Dispositifs[Device.Wall].Vie;
            m.Rebuild();
            Assert(!m.OpenGate(i));
        }
        s.Wave = 1;
        Assert(m.CallWave() && s.Time == 0 && s.Money == 120 && s.Lanes.Single() == 0 && s.NextWave == 100);
        Run(9);
        Assert(!s.WaveOn);
        AtTime(10);
        int wall = blocks[0];
        var sapper = s.People.Single(u => u.Human);
        Assert(sapper.Role == Role.Sapper && sapper.Act == Act.Breach && sapper.Pos == s.Gates[0] && c[wall].Hp == 92);
        Run(3);
        Assert(sapper.Pos == s.Gates[0] && c[wall].Device == Device.Wall && c[wall].Hp > 0 && s.Queue.Count == 7);
        Run(3);
        Assert(m.OpenGate(0) && c[wall].Device == Device.None && sapper.Pos != s.Gates[0]);
        Run(140);
        Assert(s.End == Result.Lost && s.Hit == m.R.Puits);
    }
    void Ranged()
    {
        int a = Plot(4, 14), b = Plot(6, 14), mid = Plot(5, 14);
        Assert(m.Visible(a, b));
        c[mid].Device = Device.Wall;
        c[mid].Hp = 120;
        m.Rebuild();
        Assert(!m.Visible(a, b) && !m.Visible(b, a) && !m.Visible(Plot(4, 13), mid + 1));
        var archer = m.Spawn(Role.Bow, a);
        var guard = m.Spawn(Role.Sentinel, b);
        guard.Stun = 100;
        m.Step();
        Assert(guard.Hp == m.Data(guard).Vie);
        c[mid].Device = Device.None;
        m.Rebuild();
        m.AtCell[archer.Pos] = null;
        archer.Pos = archer.Prev = a;
        m.AtCell[a] = archer;
        archer.Moved = 0;
        archer.Steps = 0;
        Assert(m.Visible(archer.Pos, guard.Pos));
        guard.Face = 3;
        m.Step();
        Assert(guard.Hp == m.Data(guard).Vie - 4);
        var z = m.Spawn(Role.Guard, Plot(7, 14));
        m.Hurt(z, 999, Centre);
        Assert(z.Revived && z.Hp == m.Data(z).Vie / 2);
        m.Hurt(z, 999, Centre);
        Assert(!z.Alive);
        m.Step();
        Invariants();
    }
    void LastWave()
    {
        s.Wave = 3;
        m.CallWave();
        Run(10);
        Assert(s.Wave == 4 && s.Queue.Count == 8 && s.HeroArrived);
        var hero = s.People.Single(u => u.Role == Role.Hero);
        Assert(hero.Human && !hero.Resident && hero.PathCost > 0 && hero.Choice > 0);
        hero.Face = 1;
        m.Hurt(hero, 20, Next(hero.Pos, 1), true);
        Assert(hero.Protect > s.Time && hero.Hp == m.Data(hero).Vie - 5);
        m.Hurt(hero, 999, Centre);
        m.Step();
        Assert(s.HeroDead && s.End == Result.Running && s.Queue.Count > 0);
        Restore();
        for (int k = 0; k < 150 && s.End == Result.Running; k++)
        {
            foreach (var u in s.People.Where(u => u.Human))
                m.Hurt(u, 999, Centre);
            m.Step();
            if (s.Queue.Count > 0)
                Assert(s.End == Result.Running);
        }
        Assert(s.End == Result.Won && s.ZeldaDead && s.ZeldaArrived && s.HumanLost == 9);
        string frozen = Snapshot();
        m.Step();
        Assert(frozen == Snapshot());
    }
    void Tactics()
    {
        // Le tracé direct vaut quatre pas. Un détour latéral d'un pas évite les pointes.
        foreach (bool known in new[] { false, true })
        {
            Start();
            s.Time = 100;
            foreach (var u in s.People)
                u.Stun = 200;
            c[Plot(15, 10)].Land = c[Plot(17, 10)].Land = Ground.Floor;
            int spike = Plot(16, 11);
            c[spike].Device = Device.Spikes;
            c[spike].Hp = m.R.Dispositifs[Device.Spikes].Vie;
            c[spike].Seen = known;
            m.Rebuild();
            var h = m.Spawn(Role.Hero, Plot(16, 10));
            m.Step();
            Assert(h.Choice == (known ? 2 : 1) && (h.Pos == spike) != known,
                $"piège connu={known} choix={h.Choice} position={X(h.Pos)},{Y(h.Pos)} coût={h.PathCost}/{h.Alternative}");
            Assert((h.PathCost > h.Alternative) == known);
        }
        Start();
        s.Time = 100;
        var hero = m.Spawn(Role.Hero, Plot(16, 11));
        var one = m.Spawn(Role.Sentinel, Plot(16, 12));
        var two = m.Spawn(Role.Pike, Plot(15, 11));
        one.Stun = two.Stun = 180;
        m.Step();
        Assert(hero.Act == Act.Windup && hero.Wait == s.Time + 13);
        for (int i = 0; i < 12; i++)
            m.Step();
        Assert(one.Hp == m.Data(one).Vie && two.Hp == m.Data(two).Vie);
        m.Step();
        Assert(one.Hp < m.Data(one).Vie && two.Hp < m.Data(two).Vie && hero.Exposed == s.Time + 16);
        int hp = hero.Hp;
        m.Hurt(hero, 20, one.Pos, true);
        Assert(hero.Hp == hp - 30);
        Invariants();
    }
    void Replay()
    {
        Prepare();
        AtTime(961);
        Assert(s.HeroArrived && !s.HeroDead && s.Queue.Count > 0);
        Restore();
        var clone = Clone();
        for (int i = 0; i < 1500 && s.End == Result.Running; i++)
        {
            m.Step();
            clone.Step();
            Invariants();
            if (i % 43 == 0)
                Restore();
        }
        Assert(s.End == Result.Won && s.HumanLost == 31);
        Assert(Snapshot() == System.Text.Json.JsonSerializer.Serialize(clone.S, Rules.Json), "divergence après reprise");
    }
    void Projection()
    {
        foreach (var (w, h) in new (int, int)[] { (1280, 720), (1440, 900), (1920, 1080), (2560, 1440), (1024, 768) })
            foreach (int p in new[] { 0, N - 1, Size - N, Size - 1, Centre })
            {
                var v = new View();
                v.Resize(w, h);
                v.Center(p);
                int initial = v.Zoom;
                foreach (int delta in new[] { 0, 1, -2, 1 })
                {
                    int x = v.ScreenX(p), y = v.ScreenY(p);
                    v.Change(delta, x, y);
                    int nextX = v.ScreenX(p), nextY = v.ScreenY(p);
                    Assert(v.CellAt(nextX, nextY) == p && nextX >= 0 && nextX < w && nextY > h * .09f && nextY < h * .87f, $"projection {p} {w} {v.Zoom} -> {nextX},{nextY}");
                    Assert(nextX > w * .19f && nextX < w * .82f, "masque carte ou objectifs");
                    Assert(v.CellAt(nextX - 8 * v.Zoom, nextY - 8 * v.Zoom) == p && v.CellAt(nextX + 8 * v.Zoom - 1, nextY + 8 * v.Zoom - 1) == p);
                    if (p == Centre)
                        Assert(v.CellAt(x, y) == Centre);
                    Assert(v.CellAt(-1, y) == -1 && v.CellAt(w, y) == -1);
                }
                Assert(initial == v.Zoom);
                v.Change(-100, w / 2, h / 2);
                Assert(v.Zoom == v.Overview);
                v.Center(p);
                Assert(v.CellAt(v.ScreenX(p), v.ScreenY(p)) == p && v.ScreenY(p) < h * .8f);
                Assert(v.WorldWidth >= Math.Min(Pixels, w) && v.WorldHeight >= Math.Min(Pixels, h));
            }
    }
}
