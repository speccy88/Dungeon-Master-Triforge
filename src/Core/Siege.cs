using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    // Three reachable, fully emerged combatants. Workers and departing recruits
    // do not protect the well. Recruitment, construction and pay all keep running.
    public const int OpeningGuard = 3;
    public int Defenders => S.People.Count(a => a.Resident && a.Alive && !a.Leaving &&
        a.Act != Act.Emerge && Linked[a.Pos] && Data(a).Dégâts > 0);
    public bool Protected => S.End == Result.Running && S.Wave == 0 && !S.FirstWaveCalled &&
        Defenders < OpeningGuard;

    void HoldFirstWave()
    {
        if (!Protected)
            return;
        // Leave one complete warning interval after the last protected tick.
        // A recalled warning must not consume noise or leave a phantom frontier.
        S.NextWave = Math.Max(S.NextWave, S.Time + R.Préavis * Hz + 1);
        if (S.Lanes.Length == 0)
            return;
        var gates = S.Lanes.Select(i => S.Gates[i]).ToArray();
        S.Notices.RemoveAll(n => n.Warning && gates.Contains(n.Pos));
        S.Events.RemoveAll(e => e.Kind == Fx.Warning && gates.Contains(e.Pos));
        S.Lanes = [];
        Say(Tr("Puits protégé · renforcez la garde", "Well protected · recruit more defenders"), Centre);
    }

    // Rescue an undefended opening from older versions without rerolling the map.
    // Explicit early calls and later defeats keep the usual consequences.
    public bool CanRecover => S.End == Result.Lost && S.Wave == 1 && !S.FirstWaveCalled &&
        S.HumanLost == 0 && S.FriendlyLost == 0 && S.People.All(a => !a.Resident);

    public bool RecoverMine()
    {
        if (!CanRecover)
            return false;
        foreach (var a in S.People)
        {
            if (a.Human)
                AtCell[a.Pos] = null;
            else if (a.Act == Act.Flee)
                a.RestUntil = S.Time;
        }
        S.People.RemoveAll(a => a.Human);
        S.Queue.Clear();
        S.Lanes = S.Fronts = [];
        S.Events.Clear();
        S.Notices.Clear();
        S.End = Result.Running;
        S.Well = MaxWell;
        S.Hit = S.Wave = 0;
        S.NoGuests = false;
        S.NextGuest = S.Time + Hz;
        S.NextWave = S.Time + R.Préavis * Hz + 1;
        Say(Tr("Puits rétabli · recrutement actif", "Well restored · recruitment open"), Centre);
        return true;
    }

    public bool CallWave()
    {
        if (S.End != Result.Running || S.Wave >= Waves.Length || S.WaveOn)
            return false;
        if (S.Wave == 0)
            S.FirstWaveCalled = true;
        S.NextWave = Math.Min(S.Time + R.Appel * Hz, S.NextWave);
        Warn();
        return true;
    }
    void Warn()
    {
        if (S.Lanes.Length > 0)
            return;
        S.Lanes = Forecast(Waves[S.Wave].Groupes);
        foreach (int g in S.Lanes)
            Emit(Fx.Warning, S.Gates[g], S.Gates[g], 24);
        Say((English ? $"Wave {S.Wave + 1} · " : $"Assaut {S.Wave + 1} · ") + string.Join(" + ", S.Lanes.Select(Lane)), S.Gates[S.Lanes[0]], true, 9);
    }
    void Siege()
    {
        HoldFirstWave();
        if (S.Wave < Waves.Length && S.Time >= S.NextWave - R.Préavis * Hz)
        {
            Warn();
            if (S.Time >= S.NextWave)
            {
                var wave = Waves[S.Wave];
                foreach (int i in S.Lanes)
                    S.Sound[i] /= 2;
                for (int k = 0; k < wave.Rangs.Length; k++)
                    S.Queue.Add(new(wave.Rangs[k], S.Lanes[k % S.Lanes.Length], S.Time + 7 * (k / S.Lanes.Length)));
                S.Wave++;
                S.NextWave = S.Wave >= Waves.Length ? int.MaxValue : S.Time + Hz * (Waves[S.Wave].À - wave.À);
                S.Fronts = S.Lanes;
                S.Lanes = [];
            }
        }
        for (int i = 0; i < S.Queue.Count; i++)
        {
            var entry = S.Queue[i];
            if (entry.At > S.Time)
                continue;
            int p = S.Gates[entry.Lane];
            if (AtCell[p] != null || !C[p].Pass)
                continue;
            if (entry.Role == Role.Hero)
            {
                if (S.HeroArrived)
                    throw new InvalidDataException(Tr("Champion en double", "Duplicate champion"));
                S.HeroArrived = true;
            }
            if (entry.Role == Role.Zelda)
            {
                if (S.ZeldaArrived)
                    throw new InvalidDataException(Tr("Zelda en double", "Duplicate Zelda"));
                S.ZeldaArrived = true;
            }
            var a = Spawn(entry.Role, p);
            S.Queue.RemoveAt(i--);
            Trace?.Invoke($"arrivée {a.Role} #{a.Id} par {entry.Lane} à {S.Time}");
            if (a.Champion || Detection || S.People.Any(u => u.Role == Role.Scout && u.Alive))
                Say($"{Data(a).Name} · {Lane(entry.Lane)}", p, true, 5);
        }
    }
    Unit Nearest(Unit a, int radius, bool line = true)
    {
        Unit best = null;
        int min = int.MaxValue;
        foreach (var b in S.People)
        {
            if (!b.Alive || b.Human == a.Human || b.Act == Act.Emerge || b.Leaving)
                continue;
            int d = Distance(a.Pos, b.Pos);
            if (d > radius || line && !Visible(a.Pos, b.Pos))
                continue;
            int cost = d * 12 + (b.Worker ? 14 : 0) - (a.Target == b.Id ? 5 : 0);
            if (cost < min)
            {
                best = b;
                min = cost;
            }
        }
        return best;
    }
    public void SetRecall()
    {
        S.Recall = !S.Recall;
        foreach (var a in S.People.Where(u => u.Resident))
            a.Withdraw = S.Recall && a.Hp * 3 < Data(a).Vie;
        Say(S.Recall ? Tr("Les blessés se replient", "Wounded guards fall back") : Tr("Tenir la position", "Hold position"), Centre);
    }
    public int RallyFor(Unit a)
    {
        int primary = S.Rally[S.Defence], secondary = S.Rally[1 - S.Defence];
        if (Valid(primary))
            return Valid(secondary) && a.Id % 3 == 0 ? secondary : primary;
        if (Valid(secondary))
            return secondary;
        if (S.Lanes.Length > 0)
            return Muster(S.Lanes[a.Id % S.Lanes.Length]);
        return Centre;
    }
    // Le point de garde par défaut reste en retrait du seuil. Les renforts de la surface
    // peuvent ainsi entrer, même si l'avant-garde tient la galerie.
    readonly (int Rev, int Pos)[] muster = new (int, int)[3];
    int Muster(int lane)
    {
        if (muster[lane].Rev == Revision)
            return muster[lane].Pos;
        int entry = S.Gates[lane];
        Search(entry);
        int end = Best(Ring);
        int p = end;
        for (int i = 0; i < 5 && p >= 0 && parent[p] != entry; i++)
        {
            int next = parent[p];
            if (!Valid(next) || C[next].Device != Device.None)
                break;
            p = next;
        }
        if (p < 0)
            p = Centre;
        muster[lane] = (Revision, p);
        return p;
    }
    public bool Spotted(Unit enemy)
    {
        if (!enemy.Human || Detection || enemy.Champion || Distance(enemy.Pos, Centre) <= 7)
            return true;
        return S.People.Any(u => !u.Human && u.Alive && Distance(u.Pos, enemy.Pos) <= (u.Role == Role.Scout ? 10 : 4));
    }
    // Les combattants se replient sur une cible accessible si la première est derrière un mur.
    bool Intercept(Unit u)
    {
        int flag = RallyFor(u);
        bool ordered = u.Role != Role.Phantom && (Valid(S.Rally[0]) || Valid(S.Rally[1]));
        Search(u.Pos, u);
        int best = Infinity, post = -1;
        Unit enemy = null;
        foreach (var b in S.People)
        {
            if (!b.Human || !b.Alive)
                continue;
            int d = Distance(b.Pos, Centre);
            if (ordered && d > 7 && Distance(b.Pos, flag) > 8)
                continue;
            int q = StrikePoint(u, b, Data(u).Portée);
            if (q < 0)
                continue;
            int value = dist[q] + d * 4 - (b.Id == u.Target ? 17 : 0) - (Rim(b.Pos) ? 115 : 0);
            if (u.Role == Role.Phantom && b.Champion)
                value -= b.Role == Role.Hero ? 200 : 125;
            if (value < best)
            {
                enemy = b;
                best = value;
                post = q;
            }
        }
        if (enemy == null)
        {
            if (ordered)
            {
                Defend(u);
                return true;
            }
            return false;
        }
        if (u.Act != Act.Attack)
            Release(u);
        u.Act = Act.Attack;
        u.Target = enemy.Id;
        StepTo(u, post);
        return true;
    }
    void Defend(Unit a)
    {
        if (a.Act != Act.Defend)
        {
            Release(a);
            a.Act = Act.Defend;
        }
        int loc = RallyFor(a);
        Search(a.Pos, a);
        int p = FreeNear(loc, 5, a);
        if (p < 0 || S.Gates.Contains(p))
            p = FreeNear(Centre, 5, a);
        if (p >= 0 && p != a.Pos)
            StepTo(a, p);
    }
    void Fight(Unit a, Unit b)
    {
        if (a.Act != Act.Attack)
            Release(a);
        a.Act = Act.Attack;
        a.Target = b.Id;
        if (!CanMove(a))
            return;
        int reach = Data(a).Portée, d = Distance(a.Pos, b.Pos);
        if (a.Role == Role.Mage && d <= 1 && a.Cool > S.Time)
        {
            for (int k = 0; k < 4; k++)
            {
                int p = Next(a.Pos, k);
                if (Valid(p) && Linked[p] && AtCell[p] == null && Distance(p, b.Pos) > d && Visible(p, b.Pos))
                {
                    Move(a, p);
                    return;
                }
            }
        }
        if (d <= reach && Visible(a.Pos, b.Pos))
        {
            Attack(a, b);
            return;
        }
        Search(a.Pos, a);
        int goal = StrikePoint(a, b, reach);
        if (goal < 0)
        {
            if (!a.Human)
                Defend(a);
            else
                March(a);
            return;
        }
        StepTo(a, goal);
    }
    int StrikePoint(Unit a, Unit b, int reach)
    {
        int best = -1, cost = Infinity;
        for (int y = Y(b.Pos) - reach; y <= Y(b.Pos) + reach; y++)
            for (int x = X(b.Pos) - reach; x <= X(b.Pos) + reach; x++)
            {
                int p = At(x, y);
                if (!Valid(p) || p == b.Pos || Distance(p, b.Pos) > reach || dist[p] >= cost || C[p].Solid ||
                    !Visible(p, b.Pos))
                    continue;
                if (AtCell[p] is { } occupant && occupant != a &&
                    (a.Role != Role.Phantom || occupant.Human || occupant.Act == Act.Emerge))
                    continue;
                best = p;
                cost = dist[p];
            }
        return best;
    }
    void Invade(Unit a)
    {
        if (ResolveWindup(a) || !CanMove(a))
            return;
        if (a.Role == Role.Sapper)
        {
            for (int d = 0; d < 4; d++)
            {
                int q = Next(a.Pos, d);
                if (Valid(q) && C[q].Device >= Device.Spikes)
                    C[q].Seen = true;
            }
        }
        var b = Nearest(a, Data(a).Portée);
        if (b != null)
        {
            Attack(a, b);
            return;
        }
        if (Rim(a.Pos))
        {
            a.Face = Dir(a.Pos, Centre);
            a.Act = Act.Attack;
            if (a.Cool > S.Time)
                return;
            int amount = Math.Min(S.Well, Data(a).Dégâts);
            S.Well -= amount;
            S.Hit += amount;
            a.Swing = S.Time + 4;
            a.Cool = S.Time + Data(a).Délai;
            Emit(Fx.Blow, Next(a.Pos, a.Face));
            if (S.Time % 30 < 10 || S.Well <= 0)
                Say(Tr("Le puits est attaqué", "The well is under attack"), Centre, true);
            return;
        }
        March(a);
    }
    void March(Unit a)
    {
        a.Act = Act.Walk;
        Search(a.Pos, a);
        int goal = Best(Ring, true);
        if (goal < 0)
            goal = Best(Ring);
        bool breakWall = goal < 0;
        if (breakWall)
        {
            Search(a.Pos, a, true);
            goal = Best(Ring);
        }
        if (goal < 0)
            return;
        if (a.Role == Role.Hero)
        {
            int old = goal;
            a.PathCost = dist[old];
            int routeA = first[old];
            int Score(int end)
            {
                int cost = 0;
                for (int p = end; p != a.Pos; p = parent[p])
                {
                    var t = C[p];
                    cost += 10 + (t.Device == Device.Door ? t.Hp : 0) + (t.Device == Device.Wall ? 200 : 0);
                    cost += Math.Min(120, t.Risk * 3) + (t.Seen ? 55 : 0);
                }
                return cost;
            }
            int baseCost = Score(old);
            Search(a.Pos, a, breakWall, true, routeA);
            goal = Best(Ring);
            int safeCost = goal >= 0 ? Score(goal) : Infinity;
            a.PathCost = baseCost;
            a.Alternative = safeCost;
            if (safeCost >= baseCost)
            {
                Search(a.Pos, a, breakWall);
                goal = old;
                a.Choice = 1;
            }
            else
                a.Choice = 2;
        }
        StepTo(a, goal);
    }
    void Breach(Unit a, int p)
    {
        a.Face = Dir(a.Pos, p);
        a.Act = Act.Breach;
        a.Goal = p;
        if (a.Cool > S.Time)
            return;
        var t = C[p];
        if (t.Cracks == 0)
        {
            Say(Tr("Brèche en préparation", "Breach imminent"), p, true);
            Emit(Fx.Warning, p, p, 12);
        }
        int amount = a.Role == Role.Sapper ? 28 : a.Role == Role.Hero ? 23 : Math.Max(5, Data(a).Dégâts);
        t.Hp -= t.Braced ? amount * 3 / 4 : amount;
        t.Cracks = Math.Clamp(1 + (R.Dispositifs[t.Device].Vie - t.Hp) * 3 / R.Dispositifs[t.Device].Vie, 1, 3);
        a.Cool = S.Time + 10;
        a.Swing = S.Time + 4;
        Emit(Fx.Dust, p, a.Pos);
        if (t.Hp <= 0)
        {
            Cancel(p);
            t.Device = Device.None;
            t.Locked = t.Braced = false;
            t.Cracks = 0;
            t.Hp = 0;
            Rebuild();
            Say(Tr("Rempart détruit", "Barricade destroyed"), p, true);
        }
    }
    void Attack(Unit a, Unit b)
    {
        if (!a.Alive || !b.Alive || a.Worker || Distance(a.Pos, b.Pos) > Data(a).Portée || !Visible(a.Pos, b.Pos))
            return;
        a.Face = Dir(a.Pos, b.Pos);
        a.Target = b.Id;
        a.Act = Act.Attack;
        if (a.Cool > S.Time)
            return;
        if (a.Role == Role.Zelda && S.Time >= a.LastStrike + 8 * Hz)
        {
            // Face is fixed until the strike lands. A marked unit can move out.
            a.Act = Act.Windup;
            a.Wait = S.Time + 16;
            a.LastStrike = S.Time;
            Emit(Fx.Warning, a.Pos, a.Pos, 16);
            return;
        }
        if ((a.Role == Role.Hero || a.Role == Role.Giant) && S.Time >= a.LastStrike + 60)
        {
            a.Act = Act.Windup;
            a.Wait = S.Time + 13;
            a.LastStrike = S.Time;
            Emit(Fx.Warning, a.Pos, a.Pos, 13);
            return;
        }
        bool ranged = Distance(a.Pos, b.Pos) > 1;
        a.Swing = S.Time + 4;
        a.Cool = S.Time + Data(a).Délai;
        if (a.Role == Role.Phantom && ++a.Combo == 3)
        {
            Crescent(a);
            return;
        }
        Emit(ranged ? a.Role == Role.Mage ? Fx.Magic : Fx.Arrow : Fx.Blow, a.Pos, b.Pos, ranged ? 5 : 4);
        int hit = Power(a);
        if (a.Role == Role.Warden)
            b.Slow = S.Time + 17;
        if (a.Role == Role.Bow && b.Role == Role.Warden)
        {
            hit += 7;
            Emit(Fx.Fire, b.Pos, b.Pos, 9);
        }
        Hurt(b, hit, a.Pos, ranged, a);
    }
    int Power(Unit a) => Math.Max(1, Data(a).Dégâts + Math.Min(6, a.Xp) - (a.Mood < 35 ? 4 : 0));
    // The overlay and damage walk exactly the same three cells. Stone, closed
    // doors, lava and the well stop the light. An ally in the line is unharmed.
    public IEnumerable<int> LightBlade(Unit a)
    {
        int p = a.Pos;
        for (int i = 0; i < 3; i++)
        {
            p = Next(p, a.Face);
            if (!Valid(p) || !C[p].Pass || C[p].Solid)
                yield break;
            yield return p;
        }
    }
    bool ResolveWindup(Unit a)
    {
        if (a.Act != Act.Windup)
            return false;
        if (S.Time < a.Wait)
            return true;
        a.Act = Act.Attack;
        a.Wait = 0;
        a.Swing = S.Time + 5;
        a.Cool = S.Time + 19;
        a.Exposed = S.Time + 16;
        if (a.Role == Role.Zelda)
        {
            foreach (int p in LightBlade(a))
            {
                Emit(Fx.Magic, a.Pos, p, 6);
                if (AtCell[p] is { Alive: true, Human: false } victim)
                    Hurt(victim, Power(a) + 6, a.Pos, true, a);
            }
            return true;
        }
        Emit(Fx.Shock, a.Pos, a.Pos, 8);
        foreach (var b in S.People)
        {
            if (b.Alive && a.Human != b.Human && Distance(a.Pos, b.Pos) <= 2 && Visible(a.Pos, b.Pos))
            {
                Hurt(b, Power(a) + 8, a.Pos, false, a);
                b.Stun = S.Time + 8;
            }
        }
        return true;
    }
    public void Hurt(Unit a, int amount, int source, bool missile = false, Unit attacker = null)
    {
        if (!a.Alive || a.Act == Act.Emerge)
            return;
        bool front = a.Face == Dir(a.Pos, source);
        if (a.Role == Role.Sentinel && front)
            amount = Math.Max(1, amount / 2);
        if (a.Role == Role.Phantom && missile && front)
        {
            amount = Math.Max(1, amount / 4);
            Emit(Fx.Sparks, a.Pos);
        }
        if (a.Role == Role.Zelda && a.Exposed > S.Time)
            amount += amount / 2;
        if (a.Role == Role.Hero)
        {
            if (a.Exposed > S.Time)
                amount += amount / 2;
            else if (missile && (a.Protect > S.Time || front && a.Act != Act.Windup && a.Cool <= S.Time))
            {
                a.Protect = S.Time + 5;
                amount = Math.Max(1, amount / 4);
                Emit(Fx.Sparks, a.Pos);
            }
        }
        a.Hp -= amount;
        if (attacker?.Role == Role.Phantom)
            Trace?.Invoke($"Phantom #{attacker.Id} vs {a.Role} #{a.Id} hit={amount} hp={Math.Max(0, a.Hp)} t={S.Time}");
        a.LastSeen = S.Time;
        if (a.Hp > 0)
            return;
        if (a.Role == Role.Guard && !a.Revived && S.People.Any(b => b != a && b.Alive && b.Resident && Distance(b.Pos, a.Pos) <= 2 && Visible(b.Pos, a.Pos)))
        {
            a.Revived = true;
            a.Hp = Data(a).Vie / 2;
            a.Stun = S.Time + 12;
            Emit(Fx.Magic, a.Pos);
            return;
        }
        if (attacker != null && attacker.Resident)
            attacker.Xp++;
        if (a.Cargo > 0)
        {
            Spill(a.Pos, a.Bag);
            a.Bag.Clear();
        }
        Release(a);
        AtCell[a.Pos] = null;
        if (a.Human)
        {
            S.HumanLost++;
            if (S.HumanLost == PhantomFlames && !S.PhantomCalled)
                Say(Tr("Quatre flammes · Chevalier fantôme sous Pouvoirs", "Four flames · Phantom Knight unlocked in Powers"), Centre);
            if (a.Role == Role.Hero)
                S.HeroDead = true;
            if (a.Role == Role.Zelda)
                S.ZeldaDead = true;
        }
        else
            S.FriendlyLost++;
        Emit(Fx.Dust, a.Pos);
        Trace?.Invoke($"perte #{a.Id} {a.Role}");
    }
    public bool InRange(int p, int q)
    {
        var t = C[p];
        if (t.Device < Device.Spikes || Distance(p, q) > R.Dispositifs[t.Device].Portée)
            return false;
        if (t.Device == Device.Turret && (Dir(p, q) != t.Facing || X(p) != X(q) && Y(p) != Y(q)))
            return false;
        return Visible(p, q);
    }
    void Devices()
    {
        if (!S.WaveOn)
            return;
        for (int p = 0; p < Size; p++)
        {
            var t = C[p];
            if (t.Device < Device.Spikes || t.Ammo <= 0 || t.ReadyAt > S.Time)
                continue;
            var b = S.People.Where(a => a.Human && a.Alive && InRange(p, a.Pos)).MinBy(a => Distance(a.Pos, p));
            if (b == null)
                continue;
            var spec = R.Dispositifs[t.Device];
            t.ReadyAt = S.Time + spec.Délai;
            t.Ammo--;
            t.Seen = true;
            C[b.Pos].Risk += spec.Dégâts;
            bool ranged = t.Device == Device.Turret;
            if (t.Device == Device.Seal)
                b.Slow = S.Time + 50;
            Hurt(b, spec.Dégâts, p, ranged);
            Emit(ranged ? Fx.Arrow : Fx.Sparks, p, b.Pos);
        }
    }
}
