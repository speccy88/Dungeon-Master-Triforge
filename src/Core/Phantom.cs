using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    // The fourth power has no gate. Its flames are the first four defeats
    // inflicted in this mine. Earlier saves already count them in HumanLost.
    public const int PhantomPower = 3, PhantomFlames = 4, PhantomCost = 25, PhantomDuration = 30 * Hz;
    public Unit Phantom => S.People.Find(u => u.Role == Role.Phantom && u.Alive);
    public int Flames => S.PhantomCalled ? 0 : Math.Min(S.HumanLost, PhantomFlames);
    public int PhantomLeft(Unit u) => Math.Max(0, u.Born + PhantomDuration - S.Time);

    OrderCheck PhantomReady()
    {
        if (Phantom is { } knight)
            return new(false, Condition(knight));
        if (S.PhantomCalled)
            return new(false, Tr("Invocation épuisée", "Summon spent"));
        if (Flames < PhantomFlames)
            return new(false, Tr($"Ennemis vaincus   {Flames}/{PhantomFlames}", $"Invaders defeated   {Flames}/{PhantomFlames}"));
        if (!S.WaveOn)
            return new(false, Tr("Attendez un assaut", "Wait for an attack"));
        if (S.Money < PhantomCost)
            return new(false, Tr($"Il faut {PhantomCost} rubis libres", $"Need {PhantomCost} free rupees"));
        return new(true, Tr("Prêt à invoquer", "Ready to summon"));
    }

    OrderCheck PhantomSite(int p)
    {
        if (!C[p].Owned || S.Gates.Contains(p))
            return new(false, Tr("Visez votre territoire", "Choose claimed ground"));
        if (AtCell[p] != null || C[p].Job != null || S.Birds.Any(b => b.Pos == p))
            return new(false, Tr("Case occupée", "Tile occupied"));
        return new(true, Tr($"Invoquer pour {PhantomCost} rubis", $"Summon for {PhantomCost} rupees"));
    }

    void BindPhantom(int p)
    {
        // Pending was cleared and the site rechecked on this tick. Neither a
        // cancelled order nor a newly blocked tile consumes the single cast.
        if (!Spend(PhantomCost))
            return;
        var a = Spawn(Role.Phantom, p);
        a.Act = Act.Emerge;
        a.Wait = S.Time + 8;
        S.PhantomCalled = true;
        S.Casts++;
        Emit(Fx.Arrival, p, p, 12);
        Emit(Fx.Ripple, p, p, 11, PhantomPower);
        Say(Tr("Le chevalier fantôme se lève", "The Phantom Knight rises"), p);
    }

    void ExpirePhantom()
    {
        if (!S.PhantomCalled || Phantom is not { } u || PhantomLeft(u) > 0)
            return;
        // Expiration is independent of stuns. This is a departure, not a death.
        Release(u);
        u.Hp = 0;
        AtCell[u.Pos] = null;
        Emit(Fx.Rune, u.Pos, u.Pos, 12, PhantomPower);
        Say(Tr("Le chevalier rejoint les ombres", "The knight returns to shadow"), u.Pos);
    }

    void Hunt(Unit u)
    {
        if (u.Wait > S.Time || !CanMove(u))
            return;
        if (Nearest(u, Data(u).Portée) is { } target)
            Fight(u, target);
        else if (!Intercept(u))
        {
            u.Act = Act.Defend;
            u.Target = 0;
        }
    }

    void Crescent(Unit u)
    {
        u.Combo = 0;
        Emit(Fx.Ripple, u.Pos, u.Pos, 6, PhantomPower);
        foreach (var enemy in S.People)
        {
            if (!enemy.Human || !enemy.Alive || Distance(u.Pos, enemy.Pos) > Radius || !Visible(u.Pos, enemy.Pos))
                continue;
            Hurt(enemy, Power(u), u.Pos, attacker: u);
            Emit(Fx.Rune, enemy.Pos, enemy.Pos, 6, PhantomPower);
        }
    }
}
