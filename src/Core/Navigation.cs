using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    const int Infinity = 1 << 25;
    readonly int[] dist = new int[Size], parent = new int[Size], first = new int[Size];
    readonly PriorityQueue<int, int> open = new();
    // Un balayage depuis le demandeur sert à comparer toutes les destinations du chantier.
    // Les obstacles détruisibles ne sont que des coûts de planification pour l'assaillant.
    // StepTo contrôle le prochain pas réel et exige la destruction complète de l'obstacle.
    void Search(int start, Unit actor = null, bool breach = false, bool safe = false, int avoid = -1, bool emptyOnly = false, bool staticRoute = false)
    {
        Array.Fill(dist, Infinity);
        open.Clear();
        dist[start] = 0;
        parent[start] = -1;
        first[start] = start;
        open.Enqueue(start, 0);
        bool human = actor?.Human == true;
        while (open.TryDequeue(out int p, out int priority))
        {
            if (priority / Size != dist[p])
                continue;
            for (int d = 0; d < 4; d++)
            {
                int q = Next(p, d);
                if (!Valid(q))
                    continue;
                var t = C[q];
                if (t.Land != Ground.Floor)
                    continue;
                int cost = 10;
                if (t.Device == Device.Wall || (t.Locked && !human))
                {
                    if (!human || !breach)
                        continue;
                    cost += 90 + t.Hp;
                }
                if (t.Device == Device.Door && human)
                    cost += 25 + t.Hp / (safe ? 1 : 3);
                if (!staticRoute && actor != null && AtCell[q] is { } occ && occ != actor)
                {
                    if (emptyOnly)
                        continue;
                    cost += occ.Human == human ? 14 : 30;
                }
                if (safe)
                    cost += Math.Min(120, t.Risk * 3) + (t.Seen ? 55 : 0);
                if (q == avoid)
                    cost += 400;
                int alt = dist[p] + cost;
                if (alt >= dist[q])
                    continue;
                parent[q] = p;
                dist[q] = alt;
                first[q] = p == start ? q : first[p];
                open.Enqueue(q, alt * Size + q);
            }
        }
    }
    int Best(IEnumerable<int> targets, bool free = false)
    {
        int best = -1, score = Infinity;
        foreach (int p in targets)
            if (Valid(p) && dist[p] < score && (!free || AtCell[p] == null))
            {
                best = p;
                score = dist[p];
            }
        return best;
    }
    int Near(int p)
    {
        int best = -1, score = Infinity;
        for (int d = 0; d < 4; d++)
        {
            int q = Next(p, d);
            if (Valid(q) && dist[q] < score)
            {
                best = q;
                score = dist[q];
            }
        }
        return best;
    }
    int GoalFor(int p, Order j)
    {
        if (j?.What == Tool.Fix && C[p].Land == Ground.Well)
            return Best(Ring);
        if (j?.What is Tool.Dig or Tool.Wall or Tool.Fix or Tool.Bridge)
            return Near(p);
        return dist[p] < Infinity ? p : -1;
    }
    bool ReachTask(Unit a)
    {
        int p = a.Task;
        if (p < 0)
            return true;
        Search(a.Pos, a);
        if (a.Act == Act.Collect)
            return dist[p] < Infinity && C[p].Picker == a.Id;
        if (C[p].Job is not { } job || job.Owner != a.Id)
            return false;
        return (job.Box < 0 || dist[job.Box] < Infinity) && GoalFor(p, job) >= 0;
    }
    public bool Route(int a, int b)
    {
        if (!Valid(a) || !Valid(b) || !C[a].Pass)
            return false;
        Search(a);
        return dist[b] < Infinity;
    }
    public bool OpenGate(int gate) => Linked[S.Gates[gate]];

    // Supercouverture : une flèche ne passe pas entre deux coins en diagonale.
    public bool Visible(int a, int b)
    {
        if (!Valid(a) || !Valid(b))
            return false;
        int x = X(a), y = Y(a), dx = X(b) - x, dy = Y(b) - y, sx = Math.Sign(dx), sy = Math.Sign(dy);
        dx = Math.Abs(dx);
        dy = Math.Abs(dy);
        int ix = 0, iy = 0;
        while (ix < dx || iy < dy)
        {
            int cross = (1 + 2 * ix) * dy - (1 + 2 * iy) * dx;
            if (cross == 0 && (C[At(x + sx, y)].Solid || C[At(x, y + sy)].Solid))
                return false;
            if (cross <= 0)
            {
                x += sx;
                ix++;
            }
            if (cross >= 0)
            {
                y += sy;
                iy++;
            }
            int p = At(x, y);
            if (p != b && C[p].Solid)
                return false;
        }
        return true;
    }
    bool CanMove(Unit a) => S.Time >= a.Moved + a.Steps;
    void Move(Unit a, int p)
    {
        if (Distance(a.Pos, p) != 1 || AtCell[p] != null || !C[p].Pass || (a.Human && C[p].Solid))
            throw new InvalidOperationException(Tr("Déplacement illégal", "Invalid move"));
        AtCell[a.Pos] = null;
        AtCell[p] = a;
        a.Face = Dir(a.Pos, p);
        a.Prev = a.Pos;
        a.Pos = p;
        a.Moved = S.Time;
        a.Steps = (a.Worker && Haste ? (Data(a).Pas + 1) / 2 : Data(a).Pas) + (a.Slow > S.Time ? 4 : 0) + (a.Mood < 25 ? 1 : 0);
        if (S.Realm is Realm.Falls or Realm.Ice && a.Human && C[p].Bridge)
            a.Steps += 4;
        a.LostTime = 0;
        a.Passing = false;
    }
    bool Yield(Unit a, int avoid)
    {
        if (!CanMove(a) || a.Stun > S.Time || a.Act is Act.Emerge or Act.Windup or Act.Dazed)
            return false;
        for (int d = 0; d < 4; d++)
        {
            int p = Next(a.Pos, (d + a.Id) % 4);
            if (Valid(p) && p != avoid && AtCell[p] == null && C[p].Pass && (!a.Human || !C[p].Solid))
            {
                Move(a, p);
                return true;
            }
        }
        return false;
    }
    // Deux alliés qui se croisent dans un couloir étroit font un pas latéral simultané.
    // Les deux cases restent occupées en fin de pas, avec exactement un propriétaire par case.
    bool PassEachOther(Unit a, Unit b)
    {
        if (!CanMove(b) || b.Stun > S.Time || b.Act is Act.Windup or Act.Emerge or Act.Dazed)
            return false;
        if (a.Human && C[a.Pos].Solid)
            return false;
        int x = a.Pos, y = b.Pos;
        if (b.Role == Role.Phantom && b.Act == Act.Attack)
            return false;
        if (a.Role != Role.Phantom && a.LostTime < 12 && (b.Goal < 0 || b.Goal == y || Distance(b.Goal, x) >= Distance(b.Goal, y)))
            return false;
        if (a.Human && b.Goal >= 0 && Distance(b.Goal, x) > Distance(b.Goal, y))
            return false;
        AtCell[y] = null;
        Move(a, y);
        Move(b, x);
        AtCell[y] = a;
        a.Steps = b.Steps = Math.Max(a.Steps, b.Steps);
        a.Passing = b.Passing = true;
        return true;
    }
    void ShowPath(Unit a, int p)
    {
        if (!Debug)
            return;
        if (p < 0 || dist[p] == Infinity)
        {
            Paths.Remove(a.Id);
            return;
        }
        List<int> path = [];
        for (int n = p; n != -1; n = parent[n])
            path.Add(n);
        Paths[a.Id] = path.ToArray();
    }
    bool StepTo(Unit a, int target)
    {
        if (!Valid(target) || dist[target] >= Infinity)
            return false;
        a.Goal = target;
        if (!CanMove(a))
            return true;
        ShowPath(a, target);
        if (a.Pos == target)
            return true;
        int p = first[target];
        if (a.Human && C[p].Solid)
        {
            Breach(a, p);
            return true;
        }
        if (AtCell[p] is { } other)
        {
            if (other.Human != a.Human)
            {
                if (!a.Worker)
                    Attack(a, other);
                return true;
            }
            // Phase past allies in a packed tunnel without stacking units,
            // skipping a wall or displacing a creature in a wind-up.
            if (a.Role == Role.Phantom && PassEachOther(a, other))
            {
                Emit(Fx.Rune, a.Pos, duration: 4, variant: PhantomPower);
                return true;
            }
            a.LostTime++;
            if (a.LostTime >= 3 && a.LostTime % 3 == 0)
            {
                if (PassEachOther(a, other))
                    return true;
                if (Yield(other, a.Pos))
                {
                    Move(a, p);
                    return true;
                }
                if (a.LostTime > 12)
                    Yield(a, other.Pos);
            }
            return true;
        }
        Move(a, p);
        return true;
    }
    bool Go(Unit a, int p)
    {
        if (!Valid(p))
            return false;
        if (a.Pos == p)
            return true;
        if (!CanMove(a))
            return true;
        Search(a.Pos, a);
        return StepTo(a, p);
    }
    int FreeNear(int p, int radius, Unit u, bool linked = true)
    {
        int best = -1, score = Infinity;
        for (int y = Math.Max(0, Y(p) - radius); y <= Math.Min(N - 1, Y(p) + radius); y++)
            for (int x = Math.Max(0, X(p) - radius); x <= Math.Min(N - 1, X(p) + radius); x++)
            {
                int q = At(x, y);
                if (dist[q] >= Infinity || linked && !Linked[q] || AtCell[q] != null && AtCell[q] != u || S.Gates.Contains(q))
                    continue;
                int cost = Distance(p, q) * 80 + dist[q];
                if (cost < score)
                {
                    score = cost;
                    best = q;
                }
            }
        return best;
    }
    void Idle(Unit a, int origin, int radius = 3)
    {
        if (!CanMove(a))
            return;
        if (a.Goal >= 0 && a.Goal != a.Pos && a.LostTime < 5)
        {
            if (Go(a, a.Goal))
                return;
        }
        a.Goal = -1;
        if (a.Wait > S.Time)
            return;
        a.Wait = S.Time + 10 + S.Pick(24);
        for (int i = 0; i < 10; i++)
        {
            int p = At(X(origin) - radius + S.Pick(radius * 2 + 1), Y(origin) - radius + S.Pick(radius * 2 + 1));
            if (Valid(p) && Linked[p] && AtCell[p] == null && !S.Gates.Contains(p))
            {
                a.Goal = p;
                a.Act = Act.Patrol;
                break;
            }
        }
    }
}
