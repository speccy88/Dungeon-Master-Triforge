using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
partial class Checks
{
    void Sentinel()
    {
        s.Favoured = Role.Sentinel;
        Do(Tool.Dorm, 10, 17, 13, 18);
        Do(Tool.Coop, 19, 17, 22, 17);
        Run(35, () => s.People.Any(u => u.Role == Role.Sentinel));
        var a = s.People.Single(u => u.Resident);
        Assert(a.Act == Act.Emerge && a.Bed >= 0 && Rim(a.Pos) && s.Time == m.R.Arrivée * Hz);
        Run(3, () => a.Act == Act.Home);
        Run(15, () => a.Pos == a.Bed);
        Assert(a.Bird == 0 && a.Meals == 0);
        s.NoGuests = true;
        Run(55, () => a.Bird > 0);
        int prey = a.Bird;
        Assert(s.Birds.Single(b => b.Id == prey).Who == a.Id);
        Run(12, () => a.Meals == 1);
        Assert(a.Hunger == 0 && !s.Birds.Any(b => b.Id == prey) && s.Meals == 1);
        Run(55, () => a.Act == Act.Sleep && a.Pos == a.Bed);
        Assert(s.Time >= 1000);
        m.Dismiss(a);
        Assert(m.FreeBeds == 4 && a.Leaving);
        Run(25, () => !s.People.Contains(a));
        Assert(s.FriendlyLost == 0);
    }
    void Race()
    {
        Do(Tool.Dorm, 10, 17, 13, 18);
        Do(Tool.Coop, 19, 17, 22, 17);
        s.NoGuests = true;
        Run(32, () => s.Birds.Count == 1);
        var nest = s.Birds[0];
        s.Nests[nest.Home] = s.Time + 400;
        var people = Ring.Where(q => m.AtCell[q] == null).Take(2).Select(p => m.Spawn(Role.Sentinel, p)).ToList();
        m.Rehouse();
        foreach (var u in people)
            u.Hunger = m.R.Repas * Hz;
        Run(2, () => nest.Who != 0);
        Assert(people.Count(a => a.Bird == nest.Id) == 1);
        Restore();
        Run(24);
        Assert(s.Meals == 1 && s.Birds.Count == 0 && s.People.Count(u => u.Meals == 1) == 1 && s.People.Count(u => u.Hunger > 900) == 1);
        Assert(s.People.All(u => u.Bird == 0));
        Do(Tool.Sell, 19, 17);
        Run(40);
        Assert(s.Birds.Count == 0 && s.People.Any(u => u.Mood < 100));
    }
    void BlockedWell()
    {
        Do(Tool.Dorm, 10, 17, 13, 18);
        Run(m.R.Arrivée - 1);
        foreach (int q in Ring)
        {
            var u = m.AtCell[q] ?? m.Spawn(Role.Miner, q);
            u.Stun = 500;
        }
        Run(3);
        Assert(s.NextGuest == m.R.Arrivée * Hz && !s.People.Any(u => u.Resident));
        var a = m.AtCell[Ring[1]];
        m.Hurt(a, 500, Centre);
        m.Step();
        Assert(m.AtCell[Ring[1]] is { Role: Role.Scout, Act: Act.Emerge } && m.FreeBeds == 3);
        Invariants();
    }
    void Specialists()
    {
        Prepare();
        AtTime(450);
        foreach (var role in Enum.GetValues<Role>().Where(r => r <= Role.Warden))
            Assert(s.People.Any(a => a.Role == role), $"famille {role} absente");
        Assert(m.Detection && m.SlowSeal && s.Lessons > 0 && s.Manufactured == 7);
        var giant = s.People.First(u => u.Role == Role.Giant);
        Assert(giant.Bed2 >= 0 && giant.Meals >= 2);
        Assert(s.People.Any(u => u.Role == Role.Mage && u.Meals > 0));
        Assert(m.Count(Room.Treasury) == 8 && m.Count(Room.Yard) == 2 && m.Count(Room.Forge) == 1 && m.Count(Room.Archive) == 1);
        Run(45, () => m.WorkSites.Count == 0);
        Assert(c[Plot(16, 10)].Ammo == 3 && c[Plot(16, 11)].Device == Device.Door && c[Plot(16, 12)].Ammo == 8 && c[Plot(8, 13)].Ammo == 4);
    }
    void Craft()
    {
        Do(Tool.Dorm, 10, 17, 13, 18);
        Assert(!m.Check(Plot(8, 14), Tool.Spikes).Ok);
        Do(Tool.Forge, 14, 18, 15, 19);
        Do(Tool.Dig, 20, 14);
        Run(23);
        Assert(m.Check(Plot(8, 14), Tool.Spikes).Text == "Atelier sans artisan");
        Run(11);
        Assert(s.People.Any(u => u.Role == Role.Smith));
        s.NoGuests = true;
        int p = Plot(8, 14);
        Do(Tool.Spikes, 8, 14);
        Assert(s.Reserved == 18 && c[p].Device == Device.None);
        Run(30, () => c[p].Job is { Box: >= 0 });
        Assert(c[p].Device == Device.None && s.Reserved == 18);
        Run(20, () => s.People.Any(u => u.Crate == p));
        Restore();
        var carrier = s.People.Single(u => u.Crate == p);
        Assert(c[p].Device == Device.None && c[p].Job.Carrier == carrier.Id);
        m.Hurt(carrier, 500, Centre);
        m.Step();
        Assert(c[p].Job.Box == carrier.Pos);
        Run(20, () => c[p].Device == Device.Spikes);
        Assert(s.Manufactured == 1 && c[p].Ammo == 3 && s.Reserved == 0);
        c[p].Ammo = 0;
        Run(25, () => c[p].Ammo == 3);
        Do(Tool.Door, 7, 14);
        Run(30, () => c[Plot(7, 14)].Device == Device.Door);
        Assert(!m.ToggleDoor(Plot(7, 14)), "verrouillage sur le porteur");
        Run(12, () => m.AtCell[Plot(7, 14)] == null);
        Assert(m.ToggleDoor(Plot(7, 14)) && !c[Plot(7, 14)].Pass);
        Assert(m.ToggleDoor(Plot(7, 14)) && c[Plot(7, 14)].Pass);
        s.Well -= 36;
        s.Hit += 36;
        var preview = m.Preview(Plot(15, 15), Plot(17, 17), Tool.Fix).ToArray();
        Assert(preview.Length == 9 && preview.Count(z => z.Check.Ok) == 1 && preview.Sum(z => z.Check.Price) == 4);
        Do(Tool.Fix, 16, 16);
        Assert(!m.OrderAt(Plot(17, 17), Tool.Fix).Ok && s.Reserved == 4);
        Run(20, () => s.Well == 300);
        Assert(s.Spent == 32 + 56 + 18 + 16 + 4 + m.R.Salaire * ((s.Time - s.People.Single(u => u.Resident).Born) / (Hz * m.R.Paie)) && s.Manufactured == 3 && s.Hit == 36);
        Do(Tool.Wall, 6, 14);
        Run(30, () => c[Plot(6, 14)].Braced);
        Assert(c[Plot(6, 14)].Hp == 120 && s.Reserved == 0);
    }
}
