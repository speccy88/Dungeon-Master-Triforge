using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;
partial class Checks
{
    void RoyalChampions()
    {
        foreach (Role r in new[] {Role.Zelda, Role.Knight, Role.Sapper})
        {
            var poses = RoyalArt.Poses(r);
            Assert(poses.Length == 8 && poses.All(p => p.Bits.Count(c => c != 0) > 120));
            Assert(!poses[0].Bits.SequenceEqual(poses[4].Bits));
        }
        foreach (Realm realm in Enum.GetValues<Realm>().Where(r => r.Royal()))
        {
            Start(realm);
            s.Wave = m.Waves.Length - 1;
            Assert(m.CallWave());
            Run(16, () => s.ZeldaArrived && s.HeroArrived);
            Assert(s.People.Count(a => a.Champion) == 2 && !s.ZeldaDead);
            RoundTrip();
            for (int j = 0; j < 140; j++)
            {
                foreach (var a in s.People.Where(a => a.Human && a.Role != Role.Zelda))
                    m.Hurt(a, 999, Centre);
                m.Step();
                if (s.Queue.Count == 0 && s.People.Count(a => a.Human) == 1)
                    break;
            }
            Assert(s.End == Result.Running && s.HeroDead && s.ZeldaArrived && !s.ZeldaDead);
            m.Hurt(s.People.Single(a => a.Role == Role.Zelda), 999, Centre);
            m.Step();
            Assert(s.End == Result.Won && s.ZeldaDead);
        }
        Start();
        s.Time = 104;
        int origin = Plot(4, 14);
        var zelda = m.Spawn(Role.Zelda, origin);
        var front = m.Spawn(Role.Pike, Plot(5,14));
        var middle = m.Spawn(Role.Pike, Plot(6,14));
        var behind = m.Spawn(Role.Pike, Plot(7,14));
        foreach (var u in s.People.Where(a => !a.Human))
            u.Stun = s.Time + 120;
        m.Step();
        Assert(zelda.Act == Act.Windup && zelda.Wait == s.Time + 16);
        Assert(m.LightBlade(zelda).SequenceEqual(new[]{front.Pos,middle.Pos,behind.Pos}));
        RoundTrip();
        zelda = m.Find(zelda.Id);
        // A barrier built during the wind-up changes both the warning and the hit.
        c[middle.Pos].Device = Device.Door;
        c[middle.Pos].Hp = 140;
        Assert(m.LightBlade(zelda).SequenceEqual(new[]{front.Pos}));
        for (int i = 0; i < 15; i++)m.Step();
        Assert(m.Find(front.Id).Hp == front.Hp);
        m.Step();
        Assert(m.Find(front.Id).Hp == front.Hp - 18 && m.Find(behind.Id).Hp == behind.Hp);
        Assert(zelda.Exposed > s.Time);
        int hp = zelda.Hp;
        m.Hurt(zelda, 20, front.Pos);
        Assert(zelda.Hp == hp - 30);
        Start();
        // A legacy pre-Zelda finale is still winnable.
        s.Wave = 4;
        s.HeroDead = s.HeroArrived = true;
        RoundTrip();
        m.Step();
        Assert(s.End == Result.Won && !s.ZeldaArrived);
    }
}
