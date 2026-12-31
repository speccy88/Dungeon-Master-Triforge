using ValboisDungeon.Art;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void PhantomPact()
    {
        const int summon = Mine.PhantomPower;
        int p = NearWell(0, 2);
        int original = s.Gold;
        Assert(Mine.PowerLane(Tool.Phantom) == summon && !Mine.Families.Contains(Role.Phantom));
        Assert(m.Need(Role.Phantom) != "" && !m.Ready(summon).Ok);
        s.HumanLost = 4;
        Assert(!m.Ready(summon).Ok, "Between waves");
        s.HumanLost = 3;
        s.Wave = 1;
        var enemy = m.Spawn(Role.Foot, s.Gates[0]);
        enemy.Stun = 500;
        Assert(!m.Ready(summon).Ok, "Four invaders required");
        s.HumanLost++;
        s.NextPower = 120;
        Assert(m.Ready(summon).Ok && m.Flames == 4, "Gate cooldown must not lock a summon");
        int unclaimed = Enumerable.Range(0, Size).First(q => m.Linked[q] && !c[q].Owned && !s.Gates.Contains(q));
        foreach (int bad in new[] { -1, Centre, unclaimed, s.Gates[1], s.People[0].Pos })
            Assert(!m.Invoke(summon, bad).Ok, "bad site");
        Assert(m.OrderAt(p, Tool.Phantom).Ok && s.Money == original - Mine.PhantomCost &&
            s.Gold == original && !s.PhantomCalled && !m.Invoke(summon, p).Ok);
        s.Pending = null;
        Assert(s.Money == original && m.Invoke(summon, p).Ok);
        m.Spawn(Role.Miner, p);
        m.Step();
        Assert(!s.PhantomCalled && s.Reserved == 0 && s.Gold == original && m.Phantom == null, "site revalidation");
        p = NearWell(1, 2);
        Assert(m.OrderAt(p, Tool.Phantom).Ok);
        RoundTrip();
        Assert(s.Pending == new Invocation(summon, p) && s.Reserved == Mine.PhantomCost);
        m.Step();
        var knight = m.Phantom;
        Assert(knight != null && knight.Pos == p && !knight.Human && !knight.Worker && !knight.Resident && !knight.Champion);
        Assert(knight.Hp == m.Data(knight).Vie && s.Money == original - Mine.PhantomCost &&
            s.Gold == s.Money && s.Spent == Mine.PhantomCost && s.PhantomCalled && s.Casts == 1 &&
            s.Sound.All(n => n == 0) && s.NextPower == 120 && m.Defenders == 0 && m.Flames == 0);
        Assert(!m.Invoke(summon, NearWell(-1, 2)).Ok);
        m.Dismiss(knight);
        Assert(!knight.Leaving && knight.Bed == -1);
        knight.Stun = 500;
        for (int i = 0; i < Mine.PhantomDuration - 1; i++)
            m.Step();
        RoundTrip();
        Assert(m.Phantom != null && m.PhantomLeft(m.Phantom) == 1);
        m.Step();
        Assert(m.Phantom == null && m.AtCell[p] == null && s.FriendlyLost == 0 && s.Gold == original - Mine.PhantomCost);
        RoundTrip();
        Assert(!m.Ready(summon).Ok && m.Phantom == null && s.People.All(u => u.Role != Role.Phantom));
        Start();
        Assert(!s.PhantomCalled && m.Flames == 0);
        s.HumanLost = 4;
        m.Spawn(Role.Foot, s.Gates[1]);
        Assert(m.Spend(s.Gold - Mine.PhantomCost + 1) && !m.Ready(summon).Ok, "Rupees required");
    }

    void PhantomCombat()
    {
        s.Wave = 1;
        s.HumanLost = 4;
        int origin = NearWell(0, 2), right = NearWell(1, 2), left = NearWell(-1, 2);
        var first = m.Spawn(Role.Knight, right);
        var second = m.Spawn(Role.Knight, left);
        var ally = m.Spawn(Role.Miner, NearWell(0, 3));
        var hidden = m.Spawn(Role.Bow, NearWell(-1, 3));
        var wall = NearWell(-1, 2);
        foreach (var a in new[]{first, second, ally, hidden})
            a.Stun = 500;
        Assert(m.Invoke(Mine.PhantomPower, origin).Ok);
        Run(4, () => m.Phantom?.Combo == 2);
        Assert(first.Hp == 40 && second.Hp == 92 && ally.Hp == 36 && hidden.Hp == 42);
        RoundTrip();
        var knight = m.Phantom;
        Assert(knight.Combo == 2 && knight.Face == 1);
        m.Hurt(knight, 20, right, true);
        Assert(knight.Hp == 255);
        m.Hurt(knight, 20, left, true);
        Assert(knight.Hp == 235);
        // A side gate blocks the diagonal. Neither the sheltered archer
        // nor a worker next to the knight may be hit by a sweep.
        m.AtCell[wall] = null;
        second = m.Find(second.Id);
        second.Pos = second.Prev = NearWell(1, 3);
        m.AtCell[second.Pos] = second;
        c[wall].Device = Device.Wall;
        c[wall].Hp = 120;
        m.Rebuild();
        Run(2, () => m.Phantom.Combo == 0);
        Assert(m.Find(first.Id).Hp == 14 && m.Find(second.Id).Hp == 66 && m.Find(ally.Id).Hp == 36 &&
            m.Find(hidden.Id).Hp == 42 && s.Events.Any(e => e.Kind == Fx.Ripple && e.Variant == Mine.PhantomPower));
        m.Hurt(knight, 999, right);
        m.Step();
        Assert(s.FriendlyLost == 1 && m.Phantom == null && !m.Ready(Mine.PhantomPower).Ok);
        RoundTrip();
        Assert(!m.Ready(Mine.PhantomPower).Ok);
    }

    void PhantomDuel()
    {
        // One tile wide, an allied file in the way, rally orders elsewhere.
        int start = NearWell(-3, 3), end = NearWell(3, 3);
        s.Wave = 1;
        s.HumanLost = 4;
        for (int dx = -3; dx <= 3; dx++)
        {
            int p = NearWell(dx, 3);
            c[p] = Cell.FromMap('_');
            if (dx != -3)
                c[p - N] = Cell.FromMap('#');
            c[p + N] = Cell.FromMap('#');
        }
        var imp = s.People[2];
        m.AtCell[imp.Pos] = null;
        imp.Pos = imp.Prev = NearWell(2, 0);
        m.AtCell[imp.Pos] = imp;
        m.Rebuild();
        s.Rally[0] = NearWell(-5, -3);
        for (int dx = -2; dx <= 2; dx++)
            m.Spawn(Role.Sentinel, NearWell(dx, 3));
        var hero = m.Spawn(Role.Hero, end);
        hero.Stun = 100;
        Assert(m.Invoke(Mine.PhantomPower, start).Ok);
        Run(9, () => m.Phantom?.Combo == 1);
        Assert(m.Phantom.Target == hero.Id && Distance(hero.Pos, m.Phantom.Pos) == 1);
        RoundTrip();
        Assert(m.Phantom.Act == Act.Attack && m.Phantom.Combo == 1);
    }

    void PhantomSprites()
    {
        var poses = PhantomArt.Poses();
        Assert(poses.Length == 24 && poses.All(p => p.Bits.Count(c => c != 0) > 310));
        Assert(poses.SelectMany(p => p.Bits).Distinct().Count() <= 16);
        Assert(poses.All(p => p.W == PhantomArt.Width && p.H == PhantomArt.Height));
        for (int a = 0; a < poses.Length; a++)
            for (int b = 0; b < a; b++)
                Assert(!poses[a].Bits.SequenceEqual(poses[b].Bits), $"identical poses {a} {b}");
        for (int face = 0; face < 4; face++)
        {
            int idle = PhantomArt.Frame(face, 0, false, 0);
            Assert(PhantomArt.Frame(face, 42, false, 0) == idle + 1);
            Assert(PhantomArt.Frame(face, 0, true, 0) == idle + 2);
            Assert(PhantomArt.Frame(face, 12, true, 0) == idle + 3);
            for (int i = 0; i < 4; i++)
                Assert(PhantomArt.Frame(face, 0, false, 24 - i * 6) == idle + 4 + i);
        }
    }
}
