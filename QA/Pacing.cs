using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void Tempo()
    {
        foreach (bool rift in new[] { false, true })
        {
            if (rift)
                Rift();
            foreach (var plan in Mine.StartPlans)
                Assert(m.PlacePlan(plan));
            Assert(s.Money == 4 && s.Reserved == 116, "budget de départ");
            Run(40, () => s.Deposited > 0);
            int first = s.Time;
            Assert(first >= 24 * Hz && first <= 36 * Hz, "première livraison");
            AtTime(40);
            int liquid = s.Money;
            Assert(liquid > 4 && liquid < 4 * m.Cost(Tool.Forge), "atelier prématuré");
            Assert(s.Extracted < 80 && s.Deposited <= s.Extracted && s.Reserved == 0);
            Run(55, () => s.Deposited == 80);
            int last = s.Time;
            Assert(last >= 60 * Hz && last <= 90 * Hz && s.Transit + s.Loose == 0);
            int workshop = 4 * m.Cost(Tool.Forge), library = 4 * m.Cost(Tool.Archive);
            Assert(s.Money >= Math.Max(workshop, library) && s.Money < workshop + library,
                "les quatre premiers filons doivent financer un seul poste spécialisé");
            Run(40, () => m.Defenders >= 3);
            Assert(s.Time >= 80 * Hz && s.Time <= 110 * Hz && s.NextWave - s.Time >= 45 * Hz);
            Assert(s.Well == m.R.Puits);
            Console.WriteLine($"{s.Realm} · {liquid} libres à 40 s · dépôts {first / 10.0:F1}–{last / 10.0:F1} s · 3 gardes à {s.Time / 10.0:F1} s");
        }
    }

    void Quotes()
    {
        void Denied(int a, int b, Tool tool, int sites, int shortfall)
        {
            string snapshot = Snapshot();
            var quote = m.Quote(a, b, tool);
            Assert(quote.Tiles == sites && quote.Balance == -shortfall && quote.Shortage != null);
            Assert(m.Preview(b, a, tool).All(t => !t.Check.Ok), "aperçu trop optimiste");
            Assert(m.OrderArea(a, b, tool) == (0, quote.Shortage) && Snapshot() == snapshot,
                "engagement partiel malgré un devis trop élevé");
        }
        int a = Plot(14, 18), b = Plot(15, 19);
        Do(Tool.Dorm, 10, 17, 13, 19);
        Do(Tool.Coop, 19, 17, 22, 18);
        Assert(s.Money == 32);
        Denied(a, b, Tool.Forge, 4, 24);
        Do(Tool.Cancel, 19, 17, 22, 18);
        Do(Tool.Dorm, 14, 18);
        var quote = m.Quote(a, b, Tool.Forge);
        Assert(quote.Tiles == 3 && quote.Balance == 26 && quote.Shortage == null);
        Assert(m.Preview(b, a, Tool.Forge).Count(t => t.Check.Ok) == 3);
        Assert(m.OrderArea(b, a, Tool.Forge).Count == 3 && s.Money == quote.Balance);
        Assert(c[a].Job.What == Tool.Dorm && m.OrderArea(b, a, Tool.Cancel).Count == 4);
        Assert(m.OrderArea(Plot(10, 17), Plot(13, 19), Tool.Cancel).Count == 12 && s.Reserved == 0);
        Opening(false);
        Assert(m.OrderArea(a, a, Tool.Dorm).Count == 1 && s.Money == 0);
        Restore();
        Rift();
        Opening(false);
        Denied(Plot(6, 17), Plot(7, 17), Tool.Bridge, 2, 12);
    }

    void Relays()
    {
        foreach (var tool in new[] { Tool.Dig, Tool.Dorm })
        {
            Start();
            int site = tool == Tool.Dig ? Plot(20, 14) : Plot(10, 17);
            Assert(m.OrderAt(site, tool).Ok);
            int ticks = m.WorkNeeded(tool, c[site]);
            Run(20, () => m.Progress(c[site]).Done >= ticks / 2);
            var halfway = m.Progress(c[site]);
            Assert(halfway == (ticks / 2, ticks));
            m.Release(m.Find(c[site].Job.Owner));
            Restore();
            Assert(m.Progress(c[site]) == halfway && c[site].Job.Owner == 0);
            s.HasteUntil = s.Time + Mine.HasteDuration;
            Run(8, () => m.Progress(c[site]).Done > halfway.Done);
            Assert(m.Progress(c[site]).Done == halfway.Done + 2, "relève accélérée");
            Run(8, () => c[site].Job?.What != tool);
            if (tool == Tool.Dig)
                Assert(s.Extracted == 30 && s.Deposited == 0 && s.Transit + s.Loose == 30);
            else
                Assert(c[site].Room == Room.Dorm && s.Spent == 4 && s.Reserved == 0);
        }
    }

    void Dial()
    {
        for (int p = 0; p < Size; p++)
        {
            var (x, y) = Compass.Project(p);
            Assert(Compass.Cell(x, y) == p, $"minicarte ({X(p)},{Y(p)})");
        }
        Assert(Compass.Cell(0, 0) == -1 && Compass.Cell(Compass.Center, Compass.Center) == Centre);
    }
}
