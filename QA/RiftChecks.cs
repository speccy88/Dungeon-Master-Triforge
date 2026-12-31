using System.Text.Json;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void Rift()
    {
        m = new(Rules.Load(dir), File.ReadAllLines(Path.Combine(dir, "rift.map")), realm: Realm.Rift);
        if (log)
            m.Trace = Console.WriteLine;
        Assert(s.Realm == Realm.Rift && m.Waves[0].À == 180 && s.NextWave == 1800 && m.Waves[^1].Groupes == 3);
        Assert(Enumerable.Range(0, 3).All(m.OpenGate));
        Assert(Enumerable.Range(0, 3).All(i => m.Approach(i).Count > 1 && m.Approach(i).All(q => c[q].Pass)));
    }
    void RoundTrip()
    {
        var json = JsonSerializer.Serialize(s, Rules.Json);
        m = new(m.R, [], JsonSerializer.Deserialize<Colony>(json, Rules.Json));
        if (log)
            m.Trace = Console.WriteLine;
        Invariants();
    }
    void Crossing()
    {
        Rift();
        int a = Plot(7,17), b = Plot(6,17), rock = Plot(5,17);
        Assert(!m.Check(a, Tool.Dig).Ok && !m.Check(a, Tool.Wall).Ok && !m.Check(rock, Tool.Bridge).Ok);
        Assert(c[a].Land == Ground.Lava && !m.Route(Plot(8,17), a));
        int old = m.Approach(0).Count;
        m.BreakOre(a);
        Assert(c[a].Land == Ground.Lava);
        Do(Tool.Bridge, 6,17,7,17);
        Assert(s.Reserved == 16);
        Do(Tool.Cancel, 7,17);
        Run(8);
        Assert(s.Bridges == 0 && s.Reserved == 8);
        Do(Tool.Bridge, 7,17);
        Run(16, () => s.Bridges == 1);
        RoundTrip();
        Run(16, () => s.Bridges == 2);
        Assert(s.Gold == 104 && s.Spent == 16 && c[a].Bridge && c[b].Owned && m.Linked[b]);
        Assert(!m.Check(b, Tool.Sell).Ok && !m.Check(b, Tool.Coop).Ok);
        Do(Tool.Dig,5,17);
        Run(35, () => c[rock].Owned);
        Assert(m.Approach(0).Count < old && m.Approach(0).Contains(a));
        Do(Tool.Wall,7,17);
        Run(15, () => c[a].Device == Device.Wall);
        Assert(!m.Approach(0).Contains(a));
        Do(Tool.Sell,7,17);
        Assert(c[a].Bridge && c[a].Pass && m.Approach(0).Contains(a));
    }
    void Strategy()
    {
        Assert(m.NextFronts([0,2,0]).Single() == 1 && m.NextFronts().Single() == 0 && s.Sound.Sum() == 0);
        var before = JsonSerializer.Serialize(s, Rules.Json);
        var path = m.Approach(1);
        Assert(path[0] == s.Gates[1] && path.Zip(path.Skip(1)).All(pair => Distance(pair.First, pair.Second) == 1));
        Assert(before == JsonSerializer.Serialize(s, Rules.Json));
        Assert(!m.Invoke(1,Centre).Ok);
        s.Sound = [1,2,1];
        Assert(!m.Invoke(0,Centre).Ok && !m.Invoke(2,Plot(14,14)).Ok);
        Assert(m.Invoke(1,Centre).Ok && s.Sound[1] == 2 && !m.Invoke(1,Centre).Ok);
        RoundTrip();
        m.Step();
        Assert(m.Haste && s.Casts == 1 && s.Sound[1] == 1 && m.NextFronts().Single() == 0);
        Assert(!m.Invoke(1,Centre).Ok);
        var imp = s.People[0];
        imp.Hp -= 22;
        Assert(!m.Invoke(2,imp.Pos).Ok);
        Run(12);
        Assert(m.Haste && !m.Invoke(1,Centre).Ok);
        Assert(m.OrderAt(imp.Pos,Tool.Mend).Ok);
        m.Step();
        Assert(imp.Hp == m.Data(imp).Vie && s.Sound[2] == 0 && s.Casts == 2);
        Run(14);
        Assert(!m.Haste);
        var soldier = m.Spawn(Role.Foot, Plot(14,16));
        var other = m.Spawn(Role.Knight, Plot(14,18));
        var wall = c[Plot(14,17)];
        wall.Device = Device.Wall;
        wall.Hp = 120;
        m.Rebuild();
        Assert(m.CheckPower(0,soldier.Pos).Ok && !m.Affected(0,soldier.Pos,other));
        Assert(m.OrderAt(soldier.Pos,Tool.Cinder).Ok);
        int hp = soldier.Hp, full = other.Hp;
        m.Step();
        Assert(soldier.Hp == hp-20 && other.Hp == full && soldier.Stun == s.Time+Hz && s.Casts == 3 && s.Sound[0]==0);
        Start();
        s.Sound = [1,2,1];
        Assert(m.CallWave() && m.Invoke(1,Centre).Ok);
        m.Step();
        Assert(m.NextFronts().Single()==1 && m.Forecast(1).Single()==0);
        Run(10);
        Assert(s.Wave == 1 && s.Fronts.Single()==1 && s.Sound[1] == 0);
    }
    void Targeting()
    {
        // A paused cast that loses its target before the next tick must cost nothing.
        s.Sound = [1, 1, 1];
        var miner = s.People[0];
        miner.Hp -= 5;
        Assert(m.Invoke(2, miner.Pos).Ok);
        miner.Hp = m.Data(miner).Vie;
        Restore();
        m.Step();
        Assert(s.Pending == null && s.Casts == 0 && s.Sound[2] == 1 && m.CooldownLeft == 0);
        Assert(!m.Invoke(-1, Centre).Ok && !m.Invoke(3, Centre).Ok);
        Assert(!m.Invoke(2, Size).Ok && !m.Invoke(0, -1).Ok);

        // A covered gate must not reveal an unseen soldier, even when targeting its tile.
        var hidden = m.Spawn(Role.Knight, s.Gates[1]);
        Assert(!m.Spotted(hidden) && !m.Affected(0, hidden.Pos, hidden));
        Assert(!m.Invoke(0, hidden.Pos).Ok);
        var hero = m.Spawn(Role.Hero, Plot(14, 16));
        var troop = m.Spawn(Role.Foot, Plot(14, 18));
        var far = m.Spawn(Role.Foot, Plot(14, 19));
        int life = hero.Hp, troopLife = troop.Hp, farLife = far.Hp;
        Assert(m.Invoke(0, hero.Pos).Ok);
        Restore();
        m.Step();
        Assert(s.Casts == 1 && s.Sound[0] == 0 && m.CooldownLeft == Mine.Cooldown);
        Assert(m.Find(hero.Id).Hp == life - 20 && m.Find(hero.Id).Stun == 0);
        Assert(m.Find(troop.Id).Hp == troopLife - 20 && m.Find(troop.Id).Stun == s.Time + Hz);
        Assert(m.Find(far.Id).Hp == farLife);
        Restore();
        m.Step();
        Assert(s.Casts == 1 && m.CooldownLeft == Mine.Cooldown - 1);

        // Quick hands resolves before gate selection at the 45-second cutoff.
        Rift();
        Opening(false);
        AtTime(134);
        s.Sound = [1, 2, 1];
        while (s.Time < 135 * Hz - 1)
            m.Step();
        Assert(s.Lanes.Length == 0 && m.NextFronts().Single() == 1);
        Assert(m.Invoke(1, Centre).Ok);
        Restore();
        m.Step();
        Assert(s.Lanes.Single() == 0 && s.Casts == 1 && m.Haste);
        Restore();
        Run(20);
        Assert(!m.Haste && s.Casts == 1 && s.Lanes.Single() == 0);
    }
    void RiftCampaign()
    {
        Rift();
        Opening(true);
        AtTime(55);
        Do(Tool.Dig,9,20,11,20);
        Do(Tool.Dig,19,20,21,20);
        Do(Tool.Dig,22,13,22,14);
        Do(Tool.Bridge,23,15,24,15);
        Assert(m.Invoke(1,Centre).Ok);
        AtTime(85);
        Do(Tool.Forge,14,18,15,19);
        Do(Tool.Dig,25,14,26,16);
        AtTime(130);
        Do(Tool.Archive,16,18,17,19);
        AtTime(160);
        Do(Tool.Treasury,9,16,10,16);
        Do(Tool.Treasury,9,13,10,13);
        Do(Tool.Dorm,11,15,13,16);
        Do(Tool.Dorm,12,20,13,20);
        Do(Tool.Yard,19,15,20,16);
        Do(Tool.Coop,19,19,22,19);
        AtTime(210);
        Do(Tool.Spikes,16,10);
        Do(Tool.Door,16,11);
        Do(Tool.Turret,16,12);
        Do(Tool.Dig,11,12,12,12);
        Do(Tool.Dig,14,21,16,21);
        AtTime(270);
        Do(Tool.Spikes,24,15);
        Do(Tool.Door,23,15);
        Do(Tool.Turret,22,15,direction:1);
        Do(Tool.Dig,19,12,21,12);
        Do(Tool.Bridge,21,21);
        Do(Tool.Dig,21,22,21,23);
        Do(Tool.Dig,17,23,20,23);
        AtTime(350);
        Do(Tool.Spikes,9,11);
        Do(Tool.Door,10,11);
        Do(Tool.Turret,10,12);
        AtTime(410);
        RoundTrip();
        Run(620);
        Report();
        Assert(s.End == Result.Won && s.HeroDead && s.HumanLost == m.Waves.Sum(w=>w.Rangs.Length) && s.Fronts.Length == 3);
    }
}
