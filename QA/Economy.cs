using System.Text.Json;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

partial class Checks
{
    string Snapshot() => JsonSerializer.Serialize(s, Rules.Json);
    Mine Clone()
    {
        return new Mine(m.R, [], JsonSerializer.Deserialize<Colony>(Snapshot(), Rules.Json));
    }
    void Restore()
    {
        string first = Snapshot();
        m = Clone();
        if (log)
            m.Trace = Console.WriteLine;
        Invariants();
        Assert(Snapshot() == first, "état modifié lors de la reprise");
    }
    void Rectangle()
    {
        Do(Tool.Dig, 11, 6, 13, 8);
        Do(Tool.Cancel, 11, 6, 12, 7);
        Do(Tool.Priority, 13, 8);
        Assert(m.WorkSites.Count == 5 && c[Plot(13, 8)].Job.Urgent);
        Do(Tool.Dorm, 10, 17, 13, 19);
        Assert(!m.OrderAt(Plot(10, 17), Tool.Dorm).Ok && s.Reserved == 48);
        Do(Tool.Cancel, 11, 17, 12, 17);
        Assert(s.Reserved == 40);
        Run(55);
        Assert(s.Spent == 40 && s.Reserved == 0 && s.Gold == 80);
        Assert(Box(Plot(11, 8), Plot(13, 8)).All(p => c[p].Owned));
        Assert(Box(Plot(11, 6), Plot(12, 7)).All(p => c[p].Land == Ground.Soil));
        Do(Tool.Dig, 20, 14);
        Assert(!m.OrderAt(Plot(20, 14), Tool.Dig).Ok);
        Run(40);
        Assert(s.Extracted == 30 && s.Deposited == 30 && s.Transit == 0 && s.Loose == 0);
    }
    void Sales()
    {
        int a = Plot(9, 14), b = Plot(10, 15);
        Opening(false);
        Assert(m.Preview(a, b, Tool.Sell).Count(x => x.Check.Ok) == 2);
        Assert(m.Capacity == 400 && s.Reserved == 116);
        Do(Tool.Cancel, 10, 17, 13, 19);
        var preview = m.Preview(a, b, Tool.Sell).ToArray();
        Assert(preview.Count(x => x.Check.Ok) == 3 && preview.Sum(x => x.Check.Price) == -6);
        foreach (var (p, chk) in preview)
            Assert(m.OrderAt(p, Tool.Sell) == chk);
        Assert(m.Capacity == 100 && s.Loose == 26 && s.Gold == 100 && s.Reserved == 68);
        Assert(m.Check(b, Tool.Sell).Text == "Conservez un dépôt");
        Restore();
        Do(Tool.Treasury, 10, 14);
        Run(40);
        Assert(m.Capacity == 200 && s.Loose == 0 && s.Transit == 0);
        Do(Tool.Sell, 10, 15);
        Assert(m.Capacity == 100);
        Invariants();
    }
    void FullStorage()
    {
        m.R.Départ = s.Gold = 380;
        Do(Tool.Dig, 20, 14);
        Run(40, () => s.Transit == 25);
        Assert(s.Extracted == 30 && s.Loose == 5 && s.Deposited == 0 && s.Gold == 380);
        Restore();
        var dead = s.People.Single(a => a.Cargo > 0);
        m.Hurt(dead, 500, Centre);
        m.Step();
        Assert(s.Transit == 0 && s.Loose == 30 && s.FriendlyLost == 1);
        for (int k = 0; k < 400; k++)
        {
            m.Step();
            Invariants();
            Assert(s.Deposited + s.Loose + s.Transit == 30, "valeur du gisement après décès");
        }
        Assert(s.Full && s.Deposited == 20 && s.Gold == 400 && s.Loose + s.Transit == 10);
        Restore();
        m.R.Prix[Tool.Treasury] = 0;
        Do(Tool.Treasury, 9, 16);
        Run(35);
        Assert(m.Capacity == 500 && s.Deposited == 30 && s.Gold == 410 && !s.Full);
        Do(Tool.Sell, 9, 16);
        Assert(s.Gold == 400 && s.Loose == 10);
        Do(Tool.Treasury, 9, 16);
        Run(20);
        Assert(s.Gold == 410 && s.Loose == 0);
    }
    void Rooms()
    {
        Do(Tool.Dorm, 10, 17, 14, 18);
        Run(23);
        Assert(m.Count(Room.Dorm) == 5);
        foreach (int q in new[] { Plot(11, 14), Plot(13, 14), Plot(18, 16), Plot(19, 16) })
        {
            int p = m.AtCell[q] == null ? q : Ring.First(r => m.AtCell[r] == null);
            m.Spawn(Role.Sentinel, p);
        }
        m.Rehouse();
        s.NoGuests = true;
        Do(Tool.Sell, 12, 17, 12, 18);
        Invariants();
        Assert(m.Rooms.Count(r => r.Type == Room.Dorm) == 2 && m.FreeBeds == 0 && m.Count(Room.Dorm) == 4);
        Assert(s.People.Where(a => a.Resident).All(u => m.Linked[u.Bed] && m.Stations[(int)Room.Dorm].Contains(u.Bed)));
        Do(Tool.Sell, 10, 17);
        Assert(m.Count(Room.Dorm) == 3 && s.People.Count(u => u.Resident && u.Bed < 0) == 1);
        Do(Tool.Dorm, 10, 17);
        Do(Tool.Dorm, 12, 17, 12, 18);
        Run(25);
        Assert(m.Count(Room.Dorm) == 5 && m.FreeBeds == 1 && m.Rooms.Count(r => r.Type == Room.Dorm) == 1);
        Restore();
    }
    void Access()
    {
        // La galerie d'entrée au nord se termine par une case étroite.
        int a = Plot(21, 1), b = Plot(21, 2), side = Plot(20, 1);
        Assert(m.Route(NearWell(0, -2), a));
        Do(Tool.Dig, 21, 1);
        Run(1, () => c[a].Job.Owner != 0);
        int worker = c[a].Job.Owner;
        c[b].Device = Device.Wall;
        c[b].Hp = 120;
        m.Rebuild();
        Assert(c[a].Job.Owner == 0 && m.Find(worker).Task < 0 && !m.Linked[a]);
        Run(6);
        Assert(!c[a].Owned);
        Do(Tool.Dig, 20, 1);
        Run(55);
        Assert(c[side].Owned && c[a].Owned && m.Linked[a] && m.OpenGate(1));
    }
    void Relief()
    {
        Assert(m.Hire() && s.Gold == 80 && s.People.Count == 5);
        Run(2);
        Assert(m.Spend(80));
        foreach (var u in s.People)
            m.Hurt(u, 500, Centre);
        Run(30);
        Assert(s.People.Count == 0);
        Run(1);
        Assert(s.People.Single().Worker && s.Rescued);
        m.Hurt(s.People.Single(), 500, Centre);
        Run(36);
        Assert(s.People.Count == 0);
    }
}
