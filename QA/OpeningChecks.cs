using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
partial class Checks
{
    void OpeningProtection()
    {
        foreach (var realm in Enum.GetValues<Realm>())
        {
            Start(realm);
            int start = s.NextWave;
            Assert(m.Defenders == 0 && m.Protected && !m.Alert);
            Run(259);
            Assert(s.Well == 300 && s.Wave == 0 && s.Lanes.Length == 0 && s.Time > start);
            s.NoGuests = true;
            Opening(true);
            Run(107);
            Assert(s.Well == 300 && s.Wave == 0 && !s.WaveOn && s.Deposited == 80 && m.FreeBeds == 6);
            RoundTrip();
            Assert(m.Protected && s.NoGuests && s.Queue.Count == 0 && !m.Alert);
            s.NoGuests = false;
            Run(120, () => s.People.Count(a => a.Resident) >= Mine.OpeningGuard);
            Assert(m.Defenders == 2 && m.Protected && s.Lanes.Length == 0);
            Run(3, () => s.Lanes.Length > 0);
            Assert(!m.Protected && s.Wave == 0 && s.NextWave - s.Time == m.R.Préavis * Hz);
            int noise = s.Sound.Sum();
            var last = s.People.Last(a => a.Resident);
            m.Dismiss(last);
            m.Step();
            Assert(m.Defenders == 2 && m.Protected && !m.Alert && s.Sound.Sum() == noise);
            RoundTrip();
            Run(65, () => s.Lanes.Length > 0);
            Assert(s.NextWave - s.Time == m.R.Préavis * Hz);
            int scheduled = s.NextWave;
            Run(m.R.Préavis - 1);
            Assert(s.Wave == 0 && !s.WaveOn);
            RoundTrip();
            Run(1);
            Assert(s.Wave == 1 && s.WaveOn && s.NextWave == scheduled + Hz * (m.Waves[1].À - m.Waves[0].À));
            Console.WriteLine($"{realm} · wave 1 at {Clock(s.Time)} · {m.Defenders} ready · {s.Well} HP");
            Assert(!m.Protected);
        }

        Start();
        // An old save one tick before the first rush must get the full grace period.
        s.Time = s.NextWave - 1;
        s.Lanes = [2];
        s.Sound = [0,0,6];
        RoundTrip();
        Assert(!m.Alert && m.Protected && s.NextWave - s.Time > 450);
        Run(120);
        Assert(s.Wave == 0 && s.Sound[2] == 6 && !s.WaveOn);
        Assert(m.CallWave() && s.NextWave == s.Time + 10 * Hz && !m.Protected);
        RoundTrip();
        Run(10);
        Assert(s.WaveOn && s.Wave == 1 && s.Fronts.Single() == 2);
    }

    void Recovery()
    {
        Assert(!m.RecoverMine());
        s.NoGuests = true;
        Do(Tool.Dorm,10,17,12,18);
        Do(Tool.Coop,19,17,20,18);
        Do(Tool.Dig,20,13,21,14);
        Run(239);
        // Construct a legacy first-wave loss without going through CallWave.
        s.Wave = 1;
        s.Fronts = [2];
        s.NextWave = 480 * Hz;
        for (int j = 0; j < 4; j++)
            s.Queue.Add(new(Role.Foot, 2, s.Time + j * 7));
        Run(60, () => s.End == Result.Lost);
        RoundTrip();
        Assert(m.CanRecover && s.Well == 0 && s.HumanLost == 0 && s.Hit == 300);
        int purse = s.Gold, tick = s.Time;
        Assert(m.RecoverMine() && !m.RecoverMine() && s.Well == 300 && s.Hit == 0 && !s.NoGuests);
        Assert(s.Gold == purse && tick == s.Time && m.Count(Room.Dorm) == 3 && m.Count(Room.Coop) == 1);
        Assert(m.Protected && !s.WaveOn && !m.Alert && s.People.Count == 4 && s.Fronts.Length == 0);
        RoundTrip();
        Run(140, () => s.Wave == 1);
        Assert(m.Defenders == 3);
        Run(90, () => !s.WaveOn);
        Assert(s.End == Result.Running && s.HumanLost == 4 && s.Well > 0);
        Report();
    }
}
