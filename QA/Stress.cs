using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
partial class Checks
{
    void Stress()
    {
        int actions = 0, ticks = 0, restored = 0;
        for (int scenario = 0; scenario < 10; scenario++)
        {
            Start();
            var rng = new Random(23001 + scenario);
            Opening(true);
            Run(85);
            Do(Tool.Forge, 14, 18, 15, 19);
            Do(Tool.Dig, 8, 17, 9, 19);
            Run(55);
            Do(Tool.Archive, 16, 18, 17, 19);
            for (int i = 0; i < 3400 && s.End == Result.Running; i++)
            {
                if (i % 7 == 0)
                {
                    int p = Plot(rng.Next(5, 27), rng.Next(8, 24));
                    var t = c[p];
                    int option = rng.Next(100);
                    if (t.Job != null)
                        m.OrderAt(p, option < 30 ? Tool.Priority : Tool.Cancel);
                    else if (t.Room != Room.None || t.Device != Device.None)
                    {
                        if (t.Device == Device.Door && option < 65)
                            m.ToggleDoor(p);
                        else if (t.Room != Room.Treasury || option > 60)
                            m.OrderAt(p, Tool.Sell);
                    }
                    else if (!t.Owned)
                        m.OrderAt(p, Tool.Dig);
                    else
                        m.OrderAt(p, (Tool)rng.Next(1, (int)Tool.Seal + 1), rng.Next(4));
                    actions++;
                }
                if (i % 211 == 18 && s.People.FirstOrDefault(u => u.Worker && u.Cargo > 0) is { } worker)
                    m.Hurt(worker, 500, 0);
                if (i % 139 == 7 && s.People.Count(a => a.Worker) < 4)
                    m.Hire();
                if (i % 432 == 312)
                {
                    if (rng.Next(2) == 0 && s.People.FirstOrDefault(a => a.Resident && !a.Leaving) is { } guest)
                        m.Dismiss(guest);
                    else
                    {
                        s.Defence = rng.Next(2);
                        m.OrderAt(Plot(rng.Next(9, 22), rng.Next(12, 20)), Tool.Rally);
                    }
                }
                m.Step();
                ticks++;
                if (i % 5 == 0)
                    Invariants();
                if (i % 659 == 400)
                {
                    Restore();
                    restored++;
                }
                if (i == 2080)
                    m.CallWave();
            }
        }
        Console.WriteLine($"{actions} commandes · {ticks} pas contrôlés · {restored} restaurations");
    }
    void Stalled()
    {
        // Le bout de la mine est en cul-de-sac. Deux équipes s'y croisent en sens opposé.
        Do(Tool.Dig, 18, 22, 20, 22);
        Run(95);
        Assert(s.Deposited == 70 && s.Loose == 0 && s.Transit == 0 && m.WorkSites.Count == 0);
        Assert(s.Sound[2] == 4);
        Restore();
    }
    void CoopSplit()
    {
        Do(Tool.Coop, 19, 17, 22, 18);
        Run(59);
        Assert(s.Birds.Count == 4);
        int[] cells = s.Birds.Select(b => b.Pos).ToArray();
        Do(Tool.Sell, 20, 17, 20, 18);
        Assert(m.Count(Room.Coop) == 1 && cells.SequenceEqual(s.Birds.Select(b => b.Pos)));
        Run(28);
        Assert(s.Birds.Count == 4);
        Do(Tool.Coop, 20, 17, 20, 18);
        Run(35);
        Assert(m.Count(Room.Coop) == 2 && s.Birds.Count == 4);
        Restore();
    }
    void RingBlocked()
    {
        s.NoGuests = true;
        foreach (int p in Ring)
        {
            var a = m.AtCell[p] ?? m.Spawn(Role.Miner, p);
            a.Stun = 600;
        }
        Assert(m.Hire() && s.Reserved == 40 && s.Money == 80 && s.PendingWorker > 0);
        Assert(!m.Hire() && !m.Spend(81));
        Restore();
        m.Hurt(m.AtCell[Ring[0]], 900, Centre);
        Run(2);
        Assert(s.PendingWorker == 0 && s.Gold == 80 && s.Spent == 40 && s.Reserved == 0);
    }
}
