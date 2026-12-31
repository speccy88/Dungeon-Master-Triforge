using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    public int WorkNeeded(Tool tool, Cell tile)
    {
        var times = R.Travaux;
        return tool switch
        {
            Tool.Dig when tile.Land == Ground.Ore => tile.Vein < 0 ? times.Filon : times.FilonRiche,
            Tool.Dig when S.Realm == Realm.Desert => (times.Terre + 1) / 2,
            Tool.Dig => times.Terre,
            Tool.Claim => times.Sol,
            Tool.Wall => times.Mur,
            Tool.Bridge => times.Pont,
            Tool.Forge or Tool.Archive => times.Spécialité,
            >= Tool.Door and <= Tool.Fix => times.Pose,
            _ => times.Salle
        };
    }

    public (int Done, int Total) Progress(Cell tile)
    {
        if (tile.Job is not { } job)
            return (0, 0);
        if (!job.Factory)
            return (job.Work, WorkNeeded(job.What, tile));
        // Factory orders keep the smith's progress separate from the imp's last step.
        return !job.Made ? (job.Work, CraftTicks) : (Find(job.Carrier)?.Busy ?? 0, R.Travaux.Pose);
    }

    public bool Hire()
    {
        if (S.PendingWorker > 0 || S.Money < R.Lutin)
            return false;
        S.PendingWorker = R.Lutin;
        TryWorker();
        return true;
    }
    int Exit() => Ring.FirstOrDefault(p => C[p].Pass && AtCell[p] == null && !S.Birds.Any(b => b.Pos == p), -1);
    void TryWorker()
    {
        int p = Exit();
        if (p < 0 || S.PendingWorker <= 0)
            return;
        int cost = S.PendingWorker;
        S.PendingWorker = 0;
        if (!Spend(cost))
        {
            S.PendingWorker = cost;
            return;
        }
        var a = Spawn(Role.Miner, p);
        a.Act = Act.Emerge;
        a.Wait = S.Time + 12;
        Emit(Fx.Arrival, p);
        Say(Tr("Un lutin remonte", "An imp emerges"), p);
    }
    void Workforce()
    {
        if (S.PendingWorker > 0)
            TryWorker();
        if (S.People.Any(a => a.Worker && a.Alive))
        {
            S.Rescue = 0;
            bool fast = Count(Room.Treasury) >= R.Unités[Role.Courier].Trésors;
            if (fast && !S.People.Any(a => a.Role == Role.Courier) && S.People.Count(a => a.Worker) >= 2)
            {
                var a = S.People.Last(a => a.Worker);
                a.Role = Role.Courier;
                a.Hp = Math.Min(Data(a).Vie, a.Hp);
                Say(Tr("Trésorerie agrandie · porteur rapide", "Treasury upgrade · Swift courier"), a.Pos);
            }
        }
        else if (S.Money < R.Lutin && !S.Rescued)
        {
            if (S.Rescue == 0)
                S.Rescue = S.Time + R.Secours * Hz;
            if (S.Time >= S.Rescue && Exit() is var p && p >= 0)
            {
                Spawn(Role.Miner, p);
                S.Rescued = true;
                S.Rescue = 0;
                Say(Tr("Dernier secours du puits", "Last imp to the rescue"), p);
            }
        }
        else
            S.Rescue = 0;
    }
    void Assign(Unit a)
    {
        Search(a.Pos, a);
        int candidate = -1, goal = -1, score = Infinity;
        bool loot = false;
        foreach (int p in WorkSites)
        {
            var j = C[p].Job;
            if (j == null || j.Owner != 0 || j.Factory && !j.Made)
                continue;
            if (j.What is not (Tool.Dig or Tool.Wall or Tool.Fix or Tool.Bridge) && !Linked[p])
                continue;
            int end = GoalFor(p, j);
            if (end < 0)
                continue;
            int g = j.Made ? j.Box : end;
            if (g < 0 || dist[g] >= Infinity)
                continue;
            int value = dist[g] - (j.Urgent ? 3000 : 0) - (j.Made ? 750 : 0) - (j.What == Tool.Claim ? 12 : 0);
            if (value < score)
            {
                score = value;
                candidate = p;
                goal = g;
                loot = false;
            }
        }
        if (!Full && Best(Stations[(int)Room.Treasury]) >= 0)
            foreach (int p in Piles)
            {
                var c = C[p];
                if (c.Picker != 0 || dist[p] >= Infinity || c.Gems == null || !c.Gems.Any(v => S.Gold + v <= Capacity))
                    continue;
                int value = a.Role == Role.Courier ? -1000 - dist[p] : dist[p] - 160;
                if (value < score)
                {
                    score = value;
                    candidate = p;
                    goal = p;
                    loot = true;
                }
            }
        if (candidate < 0)
            return;
        a.Task = candidate;
        a.Goal = goal;
        a.Wait = a.Busy = 0;
        if (loot)
        {
            C[candidate].Picker = a.Id;
            a.Act = Act.Collect;
        }
        else
        {
            var j = C[candidate].Job;
            j.Owner = a.Id;
            a.Act = j.Factory ? Act.Fetch : j.What switch
            {
                Tool.Dig => Act.Dig,
                Tool.Claim => Act.Claim,
                _ => Act.Build
            };
        }
    }
    void Worker(Unit a)
    {
        if (a.Act == Act.Emerge && S.Time < a.Wait)
            return;
        if (a.Act == Act.Emerge)
            Release(a);
        if (!CanMove(a))
            return;
        var threat = Nearest(a, 4);
        if (threat != null || a.Act == Act.Flee && S.Time < a.RestUntil)
        {
            if (a.Act != Act.Flee)
            {
                Release(a);
                a.Act = Act.Flee;
            }
            if (threat != null)
                a.RestUntil = S.Time + 20;
            Search(a.Pos, a);
            int p = BestShelter(a, threat);
            if (p >= 0)
                StepTo(a, p);
            return;
        }
        if (a.Act == Act.Flee)
            Release(a);
        if (a.Bag.Count > 0)
        {
            Deposit(a);
            return;
        }
        if (a.Task < 0 && (WorkSites.Count + Piles.Count) > 0 && (a.Id + S.Time) % 3 == 0)
            Assign(a);
        if (a.Task < 0)
        {
            // Un ouvrier libre reste près des réserves ou effectue une ronde autour de la margelle.
            Idle(a, a.Id % 3 == 2 && Count(Room.Treasury) > 0 ? Stations[(int)Room.Treasury][0] : Centre, a.Id % 3 == 2 ? 2 : 4);
            return;
        }
        int q = a.Task;
        var t = C[q];
        if (a.Act == Act.Collect)
        {
            if (t.Picker != a.Id || (t.Gems?.Count ?? 0) == 0 || !Go(a, q))
            {
                Release(a);
                return;
            }
            if (a.Pos != q || !CanMove(a))
                return;
            t.Gems.Sort();
            for (int i = t.Gems.Count - 1; i >= 0; i--)
            {
                int gem = t.Gems[i];
                if (gem + a.Cargo > R.Portage)
                    continue;
                a.Bag.Add(gem);
                t.Gems.RemoveAt(i);
            }
            if (t.Gems.Count == 0)
            {
                Piles.Remove(q);
                t.Gems = null;
            }
            Trace?.Invoke($"charge #{a.Id} {a.Cargo}");
            Release(a);
            a.Act = Act.Deposit;
            return;
        }
        if (t.Job is not { } j || j.Owner != a.Id)
        {
            Release(a);
            return;
        }
        if (a.Act == Act.Fetch)
        {
            if (j.Box < 0 || !Go(a, j.Box))
            {
                Release(a);
                return;
            }
            if (a.Pos != j.Box || !CanMove(a))
                return;
            a.Crate = q;
            j.Box = -1;
            j.Carrier = a.Id;
            a.Act = Act.Deliver;
        }
        Search(a.Pos, a);
        int end = GoalFor(q, j);
        if (end < 0)
        {
            Release(a);
            return;
        }
        if (a.Pos != end)
        {
            StepTo(a, end);
            return;
        }
        a.Face = Dir(a.Pos, q);
        int time = WorkNeeded(j.What, t);
        int work = Haste ? 2 : 1;
        // Leave completed work on the tile if the crew has to flee or change jobs.
        a.Busy = Math.Min(time, (j.Factory ? a.Busy : j.Work) + work);
        if (!j.Factory)
            j.Work = a.Busy;
        a.Swing = S.Time + 3;
        if (a.Act == Act.Dig)
        {
            t.Cracks = Math.Min(3, a.Busy * 4 / time);
            if ((a.Busy - 1) % 4 < work)
                Emit(Fx.Dust, q, a.Pos);
        }
        else if ((a.Busy - 1) % 4 < work)
            Emit(Fx.Sparks, q);
        if (a.Busy >= time)
            Finish(a);
    }
    void Deposit(Unit a)
    {
        a.Act = Act.Deposit;
        Search(a.Pos, a);
        int p = Best(Stations[(int)Room.Treasury]);
        if (p < 0 || !a.Bag.Any(v => v + S.Gold <= Capacity))
        {
            Spill(a.Pos, a.Bag);
            a.Bag.Clear();
            Release(a);
            if (p < 0)
                Say(Tr("Accès au trésor bloqué", "Treasury unreachable"), a.Pos, true);
            return;
        }
        if (a.Pos != p)
        {
            StepTo(a, p);
            return;
        }
        int amount = 0;
        foreach (int v in a.Bag.OrderDescending().ToArray())
            if (S.Gold + v <= Capacity)
            {
                a.Bag.Remove(v);
                amount += v;
                S.Gold += v;
            }
        if (amount > 0)
        {
            S.Deposited += amount;
            Emit(Fx.Coin, a.Pos, a.Pos, 12, amount);
            Trace?.Invoke($"dépôt #{a.Id} +{amount} total={S.Gold}");
        }
        if (a.Bag.Count != 0)
        {
            Spill(p, a.Bag);
            a.Bag.Clear();
        }
        Release(a);
    }
    int BestShelter(Unit a, Unit threat)
    {
        int best = -1, score = Infinity;
        for (int q = 0; q < Size; q++)
        {
            if (dist[q] >= Infinity || !Linked[q] || AtCell[q] != null && AtCell[q] != a)
                continue;
            int v = dist[q] + Distance(Centre, q) * 4 + (threat == null ? 0 : Math.Max(0, 7 - Distance(threat.Pos, q)) * 85);
            if (v < score)
            {
                best = q;
                score = v;
            }
        }
        return best;
    }
}
