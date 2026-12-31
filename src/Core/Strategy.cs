using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed record Invocation(int Lane, int Target);

public sealed partial class Mine
{
    public const int Radius = 2, Cooldown = 12 * Hz, HasteDuration = 20 * Hz;
    public bool Haste => S.HasteUntil > S.Time;
    public int CooldownLeft => Math.Max(0, S.NextPower - S.Time);
    public static int PowerLane(Tool tool) => tool switch
    {
        Tool.Cinder => 0,
        Tool.Mend => 2,
        Tool.Phantom => PhantomPower,
        _ => -1
    };

    // Predict from the same ranking used by Warn. Already announced fronts never move.
    public int[] Forecast(int count, int[] extra = null) => Enumerable.Range(0, 3)
        .OrderByDescending(OpenGate).ThenByDescending(i => S.Sound[i] + (extra?[i] ?? 0))
        .ThenBy(i => i).Take(count).ToArray();
    public int[] NextFronts(int[] extra = null) => S.Lanes.Length != 0 ? S.Lanes :
        S.Wave >= Waves.Length ? [] : Forecast(Waves[S.Wave].Groupes, extra);
    // Ignore moving occupants so opening a map can't reveal unscouted units.
    // Doors add time. A wall is a last resort only if no walkable route remains.
    readonly (int Revision, int[] Route)[] routes = new (int, int[])[3];
    public IReadOnlyList<int> Approach(int lane)
    {
        if (routes[lane].Revision == Revision && routes[lane].Route != null)
            return routes[lane].Route;
        int start = S.Gates[lane];
        var foot = new Unit { Role = Role.Foot };
        Search(start, foot, staticRoute: true);
        int end = Best(Ring);
        if (!Valid(end))
        {
            Search(start, foot, true, staticRoute: true);
            end = Best(Ring);
        }
        var path = new List<int>();
        for (int p = end; Valid(p); p = parent[p])
            path.Add(p);
        path.Reverse();
        routes[lane] = (Revision, path.ToArray());
        return routes[lane].Route;
    }

    public bool InCircle(int target, int p)
    {
        if (!Valid(target) || !Valid(p) || C[p].Solid)
            return false;
        int dx = X(p) - X(target), dy = Y(p) - Y(target);
        return dx * dx + dy * dy <= Radius * Radius && Visible(target, p);
    }
    public bool Affected(int lane, int target, Unit a) =>
        lane != PhantomPower && a.Alive && a.Act != Act.Emerge && (lane == 1 ? a.Worker :
        InCircle(target, a.Pos) && (lane == 0 ? a.Human && Spotted(a) : !a.Human && a.Hp < Data(a).Vie));

    public OrderCheck Ready(int lane)
    {
        if (S.End != Result.Running || (uint)lane > PhantomPower)
            return new(false, Tr("Indisponible", "Unavailable"));
        if (S.Pending != null)
            return new(false, Tr("Pouvoir en attente", "Power queued"));
        if (lane == PhantomPower)
            return PhantomReady();
        if (CooldownLeft > 0)
            return new(false, Tr("Recharge · ", "Recharging · ") + Clock(CooldownLeft + Hz - 1));
        if (lane == 1 && Haste)
            return new(false, Tr("Hâte active", "Haste active"));
        if (S.Sound[lane] < 1)
            return new(false, Tr("Il faut 1 bruit ", "Needs 1 noise at ") + Lane(lane));
        return new(true, Tr("Prêt", "Ready"));
    }
    public OrderCheck CheckPower(int lane, int p)
    {
        OrderCheck ready = Ready(lane);
        if (!ready.Ok)
            return ready;
        if (lane != 1 && (!Valid(p) || !C[p].Pass || C[p].Solid || !Linked[p]))
            return new(false, Tr("Visez un passage relié au puits", "Target open ground linked to the well"));
        if (lane == PhantomPower)
            return PhantomSite(p);
        int count = S.People.Count(a => Affected(lane, p, a));
        if (count == 0)
            return new(false, lane == 0 ? Tr("Aucun ennemi visible", "No visible enemies") :
                lane == 1 ? Tr("Aucun ouvrier", "No workers") : Tr("Aucun allié blessé", "No wounded allies"));
        return new(true, Tr("Cibles · ", "Targets · ") + count);
    }

    // One pending invocation can be placed during tactical pause. It resolves before
    // the siege chooses a gate on the next tick, including after saving and loading.
    public OrderCheck Invoke(int lane, int p)
    {
        var ok = CheckPower(lane, p);
        if (ok.Ok)
        {
            S.Pending = new(lane, lane == 1 ? Centre : p);
            Trace?.Invoke($"pouvoir {lane} {p} t={S.Time}");
        }
        return ok;
    }
    void ResolvePower()
    {
        if (S.Pending is not { } spell)
            return;
        S.Pending = null;
        int lane = spell.Lane, p = spell.Target;
        OrderCheck check = CheckPower(lane, p);
        if (!check.Ok)
        {
            Say(check.Text, Valid(p) ? p : Centre);
            return;
        }
        if (lane == PhantomPower)
        {
            BindPhantom(p);
            return;
        }
        S.Sound[lane]--;
        S.NextPower = S.Time + Cooldown;
        S.Casts++;
        if (lane == 1)
            S.HasteUntil = S.Time + HasteDuration;
        int total = 0;
        foreach (var a in S.People)
        {
            if (!Affected(lane, p, a))
                continue;
            if (lane == 0)
            {
                int before = a.Hp;
                Hurt(a, 20, p);
                total += before - Math.Max(0, a.Hp);
                if (a.Alive && a.Role != Role.Hero)
                    a.Stun = Math.Max(a.Stun, S.Time + Hz);
            }
            else if (lane == 2)
            {
                int restored = Math.Min(35, Data(a).Vie - a.Hp);
                a.Hp += restored;
                total += restored;
            }
            Emit(Fx.Rune, a.Pos, duration: 10, variant: lane);
        }
        Emit(Fx.Ripple, p, duration: 9, variant: lane);
        Say(lane switch
        {
            0 => Tr($"Braise · {total} dégâts", $"Cinder burst · {total} damage"),
            1 => Tr("Hâte · ouvriers accélérés 20 s", "Quick hands · faster workers for 20s"),
            _ => Tr($"Soin · +{total} PV", $"Mend · +{total} HP")
        }, p);
    }
}
