using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    void Plans()
    {
        foreach (Realm realm in Enum.GetValues<Realm>())
        {
            if (realm == Realm.Rift)
                Rift();
            else
                Start();
            var plans = Mine.StartPlans;
            Assert(m.EstimatePlan(plans[0]) is { CanPlace: true, Count: 4, Price: 0, Yield: 170 });
            Assert(m.Layout(Tool.Dorm, [At(10,17)]) == (0,1));
            Assert(m.Layout(Tool.Coop, [At(19,17)]) == (0,3));
            Do(Tool.Dorm,10,17);
            Assert(m.EstimatePlan(plans[1]).Price == 44);
            Assert(m.Layout(Tool.Dorm, [At(11,17)]) == (1,2));
            foreach (var plan in plans)
            {
                Assert(m.PlacePlan(plan) && !m.PlacePlan(plan));
                Assert(!m.EstimatePlan(plan).CanPlace);
            }
            Assert(s.Money == 64 && s.Reserved == 116 && m.WorkSites.Count == 28);
            Run(72);
            Assert(s.Extracted == 170 && s.Deposited == 170 && s.Reserved == 0);
            Assert(m.Count(Room.Dorm) == 6 && m.Count(Room.Coop) == 2 && m.Count(Room.Yard) == 1);
            Assert(!plans.Any(m.PlacePlan));
            Invariants();
        }
        Start();
        Do(Tool.Wall,13,19);
        Assert(!m.PlacePlan(Mine.StartPlans[1]) && m.WorkSites.Count == 1 && s.Reserved == 6);
        Do(Tool.Cancel,13,19);
        s.Gold = 46;
        s.Spent = 134;
        Assert(!m.PlacePlan(Mine.StartPlans[1]) && m.WorkSites.Count == 0 && s.Reserved == 0);
        Start();
        Do(Tool.Dorm,10,17);
        Do(Tool.Dorm,12,17);
        Assert(m.Layout(Tool.Dorm,[At(11,17)]) == (1,1));
    }
}
