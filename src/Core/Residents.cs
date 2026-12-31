using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    public static readonly Role[] Families = [Role.Smith, Role.Mage, Role.Pike, Role.Sentinel, Role.Guard, Role.Giant, Role.Warden, Role.Scout];
    public string Need(Role role)
    {
        if (role == Role.Phantom)
            return Tr("Invocation uniquement", "Summon only");
        Stats need = R.Unités[role];
        if (need.Limite > 0 && S.People.Count(a => a.Role == role && !a.Leaving) >= need.Limite)
            return Tr("Deux éclaireurs maximum", "Two scouts maximum");
        if (need.Lits > FreeBeds)
            return need.Lits == 2 ? Tr("Deux lits requis", "Two beds needed") : Count(Room.Dorm) == 0 ? Tr("Dortoir requis · 2 cases", "Dormitory needed · 2 tiles") : Tr("Aucun lit libre", "No free beds");
        if (need.Dortoir > Count(Room.Dorm))
            return Tr("Six lits requis", "Six beds needed");
        if (need.Nids > Count(Room.Coop))
            return need.Nids == 2 ? Tr("Deux nids requis", "Two nests needed") : Tr("Poulailler requis · 4 cases", "Chicken coop needed · 4 tiles");
        if (need.Cibles > Count(Room.Yard))
            return need.Cibles == 2 ? Tr("Deux cibles requises", "Two targets needed") : Tr("Entraînement requis · 4 cases", "Training yard needed · 4 tiles");
        if (need.Forges > Count(Room.Forge))
            return Tr("Atelier requis · 4 cases", "Workshop needed · 4 tiles");
        if (need.Livres > Count(Room.Archive))
            return Tr("Bibliothèque requise · 4 cases", "Library needed · 4 tiles");
        if (Exit() < 0)
            return Tr("Sortie du puits bloquée", "Well exit blocked");
        return "";
    }
    public Role? NextResident()
    {
        if (S.NoGuests)
            return null;
        if (S.Favoured is { } role && Need(role) == "")
            return role;
        var list = Families.Where(r => Need(r) == "").OrderBy(r => S.People.Count(u => u.Role == r && !u.Leaving));
        return list.Cast<Role?>().FirstOrDefault();
    }
    public void Dismiss(Unit u)
    {
        if (u == null || !u.Resident || u.Leaving)
            return;
        Release(u);
        u.Leaving = true;
        u.Act = Act.Return;
        u.Bed = u.Bed2 = -1;
        Rehouse();
        Say((English ? $"{Data(u).Name} returns to the well" : $"{Data(u).Name} rejoint le puits"), u.Pos);
    }
    void Breeding()
    {
        if (S.Time % 5 == 0)
            Workforce();
        if (S.Time >= S.NextGuest && !S.NoGuests)
        {
            if (NextResident() is { } r && Exit() is var p && p >= 0)
            {
                var u = Spawn(r, p);
                Rehouse();
                u.Act = Act.Emerge;
                u.Wait = S.Time + 16;
                S.NextGuest = S.Time + R.Arrivée * Hz;
                Emit(Fx.Arrival, p, Centre, 17);
                Say((English ? $"New recruit · {Data(u).Name}" : $"Arrivée · {Data(u).Name}"), p);
            }
            else if (Exit() >= 0)
                S.NextGuest = S.Time + R.Arrivée * Hz;
        }
        foreach (int nest in Stations[(int)Room.Coop])
        {
            if (S.Time < S.Nests[nest])
                continue;
            if (S.Birds.Count >= 2 * Count(Room.Coop) || S.Birds.Count(b => b.Home == nest) >= 2)
            {
                // Une couvée ne s'accumule pas pendant une période de surabondance.
                S.Nests[nest] = S.Time + R.Éclosion * Hz;
                continue;
            }
            int pos = Group[nest].Tiles.FirstOrDefault(p => AtCell[p] == null && !S.Birds.Any(b => b.Pos == p), -1);
            if (pos < 0)
                continue;
            S.Birds.Add(new Bird { Id = S.NextId++, Home = nest, Pos = pos, Prev = pos, Moved = S.Time });
            S.Nests[nest] = S.Time + R.Éclosion * Hz;
        }
        foreach (var b in S.Birds)
        {
            if (b.Who != 0 || (S.Time + b.Id) % 18 != 0)
                continue;
            int p = Next(b.Pos, S.Pick(4));
            if (!Valid(p) || C[p].Room != Room.Coop || AtCell[p] != null || S.Birds.Any(o => o.Pos == p))
                continue;
            b.Prev = b.Pos;
            b.Pos = p;
            b.Moved = S.Time;
        }
    }
    public string Condition(Unit u)
    {
        if (u.Role == Role.Phantom)
            return Tr("Invocation   ·   ", "Summon   ·   ") + Clock(PhantomLeft(u) + Hz - 1);
        if (u.Leaving)
            return Tr("Retour au puits", "Returning to the well");
        if (u.Bed < 0 && u.Resident)
            return Tr("Lit manquant ou inaccessible", "No reachable bed");
        if (u.Hunger >= R.Repas * Hz && u.Bird == 0)
        {
            if (S.Birds.Count == 0)
                return Tr("Plus de ration · agrandir le poulailler", "Out of food · expand the coop");
            if (S.Birds.All(b => b.Who != 0))
                return Tr("Toutes les poules sont réservées", "All chickens claimed");
            return Tr("Accès au nid bloqué", "Nest unreachable");
        }
        if (u.Debt > 0)
            return (English ? $"Unpaid wages · {u.Debt} rupees" : $"Paie en retard · {u.Debt} rubis");
        if (u.Tired >= 900)
            return Tr("Fatigue · rejoindre le lit", "Tired · needs sleep");
        if (u.Hp < Data(u).Vie / 3)
            return Tr("Blessure grave", "Badly wounded");
        return Tr("Moral stable", "Steady morale");
    }
    void Needs(Unit u)
    {
        if (u.Leaving || !u.Resident)
            return;
        u.Hunger = Math.Min(u.Hunger + 1, R.Repas * Hz * 2);
        if (u.Act != Act.Sleep)
            u.Tired = Math.Min(u.Tired + 1, 1500);
        if (S.Time >= u.Due)
        {
            u.Debt += R.Salaire;
            u.Due += R.Paie * Hz;
        }
        if (S.Time % Hz != 0)
            return;
        if (u.Debt > 0 && Spend(u.Debt))
        {
            u.Debt = 0;
            u.Mood = Math.Min(100, u.Mood + 8);
        }
        int discontent = (u.Hunger > R.Repas * Hz + 5 * Hz ? 2 : 0) + (u.Debt > 0 ? 1 : 0) + (u.Bed < 0 ? 1 : 0) + (u.Tired > 1200 ? 1 : 0);
        if (S.Time % (3 * Hz) == 0)
            u.Mood = Math.Clamp(u.Mood + (discontent > 0 ? -discontent : 1), 0, 100);
        if (u.Mood < 60 && !u.Warned)
        {
            Say(Data(u).Name + " · " + Condition(u), u.Pos, true);
            u.Warned = true;
        }
        else if (u.Mood > 75)
            u.Warned = false;
        if (!Alert && u.Hp < Data(u).Vie && u.Hunger < R.Repas * Hz)
            u.Hp++;
    }
    bool Eat(Unit u)
    {
        if (u.Hunger < R.Repas * Hz && u.Left == 0 && u.Bird == 0)
            return false;
        Bird prey = u.Bird > 0 ? S.Birds.Find(b => b.Id == u.Bird && b.Who == u.Id) : null;
        if (prey == null)
        {
            if (u.Bird != 0)
                Release(u);
            if ((S.Time + u.Id) % 5 != 0 || S.Birds.Count == 0)
                return false;
            Search(u.Pos, u);
            prey = S.Birds.Where(b => b.Who == 0 && dist[b.Pos] < Infinity).MinBy(b => dist[b.Pos]);
            if (prey == null)
                return false;
            Release(u);
            if (u.Left == 0)
                u.Left = u.Role == Role.Giant ? 2 : 1;
            u.Bird = prey.Id;
            prey.Who = u.Id;
            u.Act = Act.Eat;
        }
        if (!Go(u, prey.Pos))
        {
            Release(u);
            Say(Tr("Accès au nid bloqué", "Nest unreachable"), prey.Pos, true);
            return false;
        }
        if (u.Pos == prey.Pos && CanMove(u) && ++u.Busy >= 24)
        {
            S.Birds.Remove(prey);
            S.Meals++;
            u.Meals++;
            u.Left--;
            Emit(Fx.Feathers, u.Pos, u.Pos, 14);
            if (u.Left == 0)
            {
                u.Hunger = 0;
                u.Mood = Math.Min(100, u.Mood + 12);
            }
            Trace?.Invoke($"repas #{u.Id} poule {prey.Id}");
            Release(u);
        }
        return true;
    }
    bool Sleep(Unit a, bool retreat)
    {
        if (a.Bed < 0)
            return false;
        if (a.Act is not (Act.Sleep or Act.Retreat))
            Release(a);
        a.Act = retreat ? Act.Retreat : Act.Sleep;
        if (a.Pos != a.Bed)
        {
            if (!Go(a, a.Bed))
            {
                Release(a);
                return false;
            }
            return true;
        }
        a.Act = Act.Sleep;
        a.Tired = Math.Max(0, a.Tired - 16);
        a.Hp = Math.Min(Data(a).Vie, a.Hp + 1);
        if (a.Hp >= Data(a).Vie && a.Tired < 40 || retreat && S.WaveOn && a.Hp * 3 >= 2 * Data(a).Vie)
        {
            a.Withdraw = false;
            Release(a);
        }
        return true;
    }
    void Resident(Unit u)
    {
        if (u.Act == Act.Emerge)
        {
            if (u.Wait > S.Time)
                return;
            u.Act = Act.Home;
            u.Goal = u.Bed;
        }
        if (u.Leaving)
        {
            if (Rim(u.Pos))
            {
                AtCell[u.Pos] = null;
                u.Hp = 0;
                Emit(Fx.Arrival, u.Pos);
                return;
            }
            if (CanMove(u))
            {
                Search(u.Pos, u);
                StepTo(u, Best(Ring));
            }
            return;
        }
        Needs(u);
        if (ResolveWindup(u))
            return;
        if (!CanMove(u))
            return;
        if (u.Act == Act.Home)
        {
            if (u.Bed >= 0 && u.Pos != u.Bed && Go(u, u.Bed))
                return;
            Trace?.Invoke($"lit #{u.Id} {u.Pos}");
            Release(u);
        }
        var close = Nearest(u, Math.Max(2, Data(u).Portée));
        if (S.Recall && u.Hp * 4 <= Data(u).Vie)
            u.Withdraw = true;
        if (u.Withdraw && Sleep(u, true))
            return;
        if (close != null && (u.Act != Act.Eat || u.Busy == 0))
        {
            Fight(u, close);
            return;
        }
        if (Eat(u))
            return;
        if (!S.WaveOn && (u.Act == Act.Sleep || u.Tired >= 1000 || u.Hp * 2 < Data(u).Vie) && Sleep(u, false))
            return;
        if (S.WaveOn && Intercept(u))
            return;
        bool assigned = (S.Rally[S.Defence] >= 0 || S.Lanes.Length > 0);
        if (u.Role == Role.Smith && Workshop(u))
            return;
        if (u.Role == Role.Mage && !SlowSeal && WorkAt(u, Room.Archive, Act.Study))
        {
            if (u.Pos == u.Goal)
            {
                S.Research++;
                if (S.Research % StudyTicks == 0)
                {
                    Emit(Fx.Magic, u.Pos, u.Pos, 18);
                    Say(SlowSeal ? Tr("Sceau de lenteur découvert", "Slowing seal unlocked") : Tr("Détection à distance acquise", "Long-range detection unlocked"), u.Pos);
                }
            }
            return;
        }
        if (assigned && (Alert || u.Id % 3 != 0))
        {
            Defend(u);
            return;
        }
        if (u.Xp < 6 && S.Money >= R.Frais && WorkAt(u, Room.Yard, Act.Train))
        {
            if (u.Pos == u.Goal)
            {
                u.Training++;
                if (u.Training % 10 == 1)
                {
                    Emit(Fx.Wood, u.Pos);
                    u.Swing = S.Time + 4;
                }
                if (u.Training >= R.Séance * Hz && Spend(R.Frais))
                {
                    u.Xp++;
                    S.Lessons++;
                    u.Training = 0;
                    Release(u);
                }
            }
            return;
        }
        if (u.Act != Act.Patrol && u.Act != Act.Idle)
            Release(u);
        Idle(u, u.Role == Role.Scout ? S.Gates[u.Id % 3] : u.Bed >= 0 ? u.Bed : Centre, u.Role == Role.Scout ? 12 : 4);
    }
    bool WorkAt(Unit a, Room room, Act what)
    {
        var all = Stations[(int)room];
        if (all.Count == 0)
            return false;
        if (a.Act == what && all.Contains(a.Goal))
            return Go(a, a.Goal);
        Search(a.Pos, a);
        int p = Best(all.Where(q => !S.People.Any(u => u != a && u.Goal == q && u.Act == what)));
        if (p < 0)
            return false;
        Release(a);
        a.Act = what;
        a.Goal = p;
        return StepTo(a, p);
    }
    // L'artisan sert un seul appareil à la fois. Les étais réduisent les prochains
    // dégâts subis par le mur. Seule une caisse de réparation peut restaurer ses points.
    bool Maintain(Unit a)
    {
        bool NeedsWork(int q) => C[q].Job == null && (
            C[q].Device >= Device.Spikes && C[q].Ammo == 0 && C[q].ReadyAt <= S.Time
            || C[q].Device == Device.Wall && !C[q].Braced);
        int target = a.Service;
        if (Count(Room.Forge) == 0 || target >= 0 && !NeedsWork(target))
        {
            if (target >= 0)
                Release(a);
            return false;
        }
        if (target < 0 && (a.Id + S.Time) % 5 != 0)
            return false;
        if (target < 0 && !C.Any(t => t.Device == Device.Wall && !t.Braced || t.Device >= Device.Spikes && t.Ammo == 0))
            return false;
        Search(a.Pos, a);
        if (target < 0)
        {
            int best = Infinity;
            for (int q = 0; q < Size; q++)
            {
                if (!NeedsWork(q) || S.People.Any(u => u.Service == q))
                    continue;
                int dest = C[q].Device == Device.Wall ? Near(q) : q;
                if (dest < 0 || dist[dest] >= best || !Linked[dest])
                    continue;
                best = dist[dest];
                target = q;
            }
            if (target < 0)
                return false;
            Release(a);
            a.Service = target;
            a.Act = Act.Build;
        }
        bool brace = C[target].Device == Device.Wall;
        int where = brace ? Near(target) : target;
        if (where < 0 || !Linked[where] || dist[where] >= Infinity)
        {
            Release(a);
            return false;
        }
        if (a.Pos != where)
            return StepTo(a, where);
        a.Face = Dir(a.Pos, target);
        if (++a.Busy % 9 == 0)
        {
            a.Swing = S.Time + 4;
            Emit(Fx.Sparks, target);
        }
        if (a.Busy >= 25)
        {
            if (brace)
                C[target].Braced = true;
            else
                C[target].Ammo = Charges(C[target].Device);
            Emit(Fx.Sparks, target);
            Release(a);
        }
        return true;
    }
    bool Workshop(Unit a)
    {
        int job = a.Act == Act.Craft ? a.Task : -1;
        if (job < 0)
        {
            job = WorkSites.Where(p => C[p].Job is { Factory: true, Made: false, Owner: 0 }).OrderByDescending(p => C[p].Job.Urgent).FirstOrDefault(-1);
            if (job < 0)
                return Maintain(a);
            if (!WorkAt(a, Room.Forge, Act.Craft))
                return false;
            a.Task = job;
            C[job].Job.Owner = a.Id;
        }
        if (C[job].Job is not { } j || j.Owner != a.Id || !Go(a, a.Goal))
        {
            Release(a);
            return false;
        }
        if (a.Pos == a.Goal)
        {
            if (++j.Work % 9 == 0)
            {
                a.Swing = S.Time + 4;
                Emit(Fx.Sparks, a.Pos);
            }
            if (j.Work >= CraftTicks)
            {
                j.Box = a.Pos;
                S.Manufactured++;
                Trace?.Invoke($"caisse {j.What} pour {job}");
                Release(a);
            }
        }
        return true;
    }
}
