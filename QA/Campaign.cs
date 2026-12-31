using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void AtTime(int seconds)
    {
        Run(seconds - s.Time / Hz, () => s.Time >= seconds * Hz);
        if (log)
            Report();
    }
    void Prepare()
    {
        Opening(true);
        AtTime(55);
        Do(Tool.Dig, 8, 17, 9, 19);
        Do(Tool.Dig, 6, 11, 7, 13);
        Do(Tool.Dig, 22, 13);
        Do(Tool.Dig, 11, 12);
        AtTime(85);
        Do(Tool.Forge, 14, 18, 15, 19);
        AtTime(135);
        Do(Tool.Archive, 16, 18, 17, 19);
        AtTime(170);
        Do(Tool.Dig, 22, 20);
        Do(Tool.Treasury, 9, 16, 10, 16);
        Do(Tool.Treasury, 9, 13);
        Do(Tool.Treasury, 8, 14);
        Do(Tool.Dorm, 11, 15, 13, 16);
        Do(Tool.Dorm, 12, 20, 13, 20);
        Do(Tool.Yard, 19, 15, 20, 16);
        Do(Tool.Coop, 19, 19, 22, 19);
        AtTime(205);
        Do(Tool.Spikes, 6, 14);
        Do(Tool.Door, 7, 14);
        Do(Tool.Turret, 8, 15, direction: 0);
        Do(Tool.Dig, 18, 22, 20, 22);
        Do(Tool.Dig, 19, 10, 20, 11);
        Do(Tool.Dig, 21, 12, 22, 12);
        AtTime(315);
        Do(Tool.Spikes, 16, 10);
        Do(Tool.Door, 16, 11);
        Do(Tool.Turret, 16, 12, direction: 0);
        Do(Tool.Dig, 19, 23, 20, 24);
        Do(Tool.Dig, 23, 21, 24, 22);
        AtTime(390);
        Do(Tool.Seal, 8, 13);
    }
    void Variants()
    {
        int won = 0;
        foreach (int delay in new[] { 0, 1, 4, 5, 6, 9, 13, 17, 20, 23, 30, 38 })
        {
            Start();
            for (int i = 0; i < delay; i++)
                m.Step();
            Prepare();
            Run(920);
            Console.Write($"Décalage {delay} pas · ");
            Report();
            if (s.End == Result.Won)
                won++;
            Assert(s.End != Result.Running && s.Reserved == 0 && s.Transit + s.Loose + s.Deposited == s.Extracted);
        }
        Console.WriteLine($"Victoires {won}/12");
    }
    void Campaign()
    {
        Prepare();
        Run(900);
        Report();
        Assert(s.End == Result.Won && s.HeroArrived && s.HeroDead && s.HumanLost == m.R.Vagues.Sum(w => w.Rangs.Length));
    }
}
