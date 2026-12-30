using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    public readonly record struct OrderCheck(bool Ok, string Text, int Price = 0);
    public static Room RoomFor(Tool tool) => tool is >= Tool.Treasury and <= Tool.Archive ? (Room)tool : Room.None;
    public static Device DeviceFor(Tool tool) => tool is >= Tool.Wall and <= Tool.Seal ? (Device)((int)tool - (int)Tool.Wall + 1) : Device.None;
    public int Cost(Tool tool) => R.Prix.GetValueOrDefault(tool);

    // Estimer le rectangle dans l'ordre de validation, sans modifier le monde.
    // Le dessin des hachures et le total affiché utilisent le même calcul.
    public IEnumerable<(int Position, OrderCheck Check)> Preview(int from, int to, Tool what)
    {
        int planned = 0, sold = 0;
        bool well = false;
        foreach (int p in Box(what is Tool.Inspect or Tool.Rally ? to : from, to))
        {
            var check = Check(p, what, planned, sold, well);
            if (check.Ok)
            {
                planned += check.Price;
                if (what == Tool.Sell && C[p].Room == Room.Treasury)
                    sold++;
                if (what == Tool.Fix && C[p].Land == Ground.Well)
                    well = true;
            }
            yield return (p, check);
        }
    }
    public OrderCheck Check(int p, Tool what, int planned = 0, int sold = 0, bool well = false)
    {
        OrderCheck No(string reason) => new(false, reason);
        if (!Valid(p) || S.End != Result.Running)
            return No("Hors de la mine");
        Cell t = C[p];
        if (what == Tool.Inspect)
            return new(true, "Examiner");
        if (what == Tool.Rally)
            return Linked[p] ? new(true, "Rallier la garde") : No("Accès bloqué");
        if (what == Tool.Priority)
            return t.Job != null ? new(true, t.Job.Urgent ? "Priorité normale" : "Travail urgent") : No("Aucun chantier");
        if (what == Tool.Cancel)
            return t.Job != null ? new(true, "Annuler le chantier") : No("Aucun chantier");
        if (t.Job != null)
            return No("Travail déjà prévu");
        if (what == Tool.Sell)
        {
            if (t.Room == Room.None && t.Device == Device.None)
                return No("Rien à vendre");
            if (t.Room == Room.Treasury)
            {
                int next = Capacity - (sold + 1) * R.Trésor;
                if (next <= 0)
                    return No("Conservez un dépôt");
                if (next < S.Reserved)
                    return No("Fonds déjà engagés");
            }
            return new(true, "Vendre", -Cost(t.Room != Room.None ? (Tool)t.Room : (Tool)((int)t.Device + (int)Tool.Wall - 1)) / 2);
        }
        if (what == Tool.Fix)
        {
            if (t.Land == Ground.Well)
            {
                if (S.Well >= R.Puits)
                    return No("Puits intact");
                if (well || WorkSites.Any(q => C[q].Land == Ground.Well))
                    return No("Réparation du puits prévue");
            }
            else if (t.Device == Device.None || t.Hp >= R.Dispositifs[t.Device].Vie)
                return No("Aucune réparation");
        }
        else
        {
            if (t.Land == Ground.Stone)
                return No("Roc indestructible");
            if (t.Land == Ground.Well)
                return No("Puits des profondeurs");
            if (what == Tool.Dig)
            {
                if (t.Land == Ground.Floor)
                    return !t.Owned && t.Pass ? new(true, "Revendiquer") : No("Déjà dégagé");
                return new(true, t.Land == Ground.Soil ? "Terre meuble" : $"+{Value(t)} rubis" + (t.Vein < 0 ? " · sans bruit" : $"  /  +2 {Lane(t.Vein)}"));
            }
            if (t.Land != Ground.Floor)
                return No("Creuser d'abord");
            if (what == Tool.Claim)
                return !t.Owned ? new(true, "Revendiquer") : No("Déjà revendiqué");
            if (!t.Owned)
                return No("Revendiquer avec la pioche");
            if (!Linked[p])
                return No("Accès au puits bloqué");
            if (S.Gates.Contains(p))
                return No("Entrée de la surface");
            if (t.Room != Room.None || t.Device != Device.None)
                return No("Emplacement occupé");
            if (what == Tool.Wall && Math.Max(Math.Abs(X(p) - 16), Math.Abs(Y(p) - 16)) == 2)
                return No("Anneau du puits");
            if (what == Tool.Wall && (t.Gems?.Count > 0 || WorkSites.Any(q => C[q].Job?.Box == p) || S.Birds.Any(b => b.Pos == p)))
                return No("Objets au sol");
        }
        if (what is >= Tool.Door and <= Tool.Fix)
        {
            if (Count(Room.Forge) == 0)
                return No("Atelier requis · 4 cases");
            if (!S.People.Any(u => u.Role == Role.Smith && !u.Leaving))
                return No("Atelier sans artisan");
            if (what == Tool.Seal && !SlowSeal)
                return No("Sceau non découvert");
        }
        int price = Cost(what);
        if (S.Money - planned < price)
            return No("Rubis insuffisants");
        return new(true, "Planifier", price);
    }
    public OrderCheck OrderAt(int p, Tool what, int facing = 0)
    {
        var chk = Check(p, what);
        if (!chk.Ok)
            return chk;
        Cell t = C[p];
        switch (what)
        {
            case Tool.Inspect:
                break;
            case Tool.Rally:
                S.Rally[S.Defence] = S.Rally[S.Defence] == p ? -1 : p;
                Emit(Fx.Warning, p);
                break;
            case Tool.Priority:
                t.Job.Urgent = !t.Job.Urgent;
                if (t.Job.Urgent && t.Job.Owner == 0)
                {
                    var other = S.People.Where(a => a.Worker && a.Task >= 0 && a.Cargo == 0 && a.Crate < 0 &&
                        C[a.Task].Job is { Urgent: false } && a.Act != Act.Build).MinBy(a => Distance(a.Pos, p));
                    if (other != null)
                        Release(other);
                }
                break;
            case Tool.Cancel:
                Cancel(p);
                break;
            case Tool.Sell:
                t.Room = Room.None;
                t.Device = Device.None;
                t.Hp = t.Ammo = t.ReadyAt = t.Cracks = 0;
                t.Locked = t.Seen = t.Braced = false;
                S.Gold -= chk.Price;
                S.Refunded -= chk.Price;
                Rebuild(p);
                break;
            default:
                if (what == Tool.Dig && t.Land == Ground.Floor)
                    what = Tool.Claim;
                t.Job = new Order { What = what, Price = chk.Price, Direction = facing };
                if (what == Tool.Dig && t.Land == Ground.Ore)
                    S.Marked = true;
                WorkSites.Insert(~WorkSites.BinarySearch(p), p);
                break;
        }
        Trace?.Invoke($"ordre {what} {X(p)},{Y(p)} {chk.Price}");
        return chk;
    }
    public void Cancel(int p)
    {
        if (C[p].Job is not { } j)
            return;
        if (Find(j.Owner) is { } a)
        {
            a.Crate = -1;
            Release(a);
        }
        C[p].Job = null;
        C[p].Cracks = 0;
        WorkSites.Remove(p);
    }
    public bool ToggleDoor(int p)
    {
        if (!Valid(p) || C[p].Device != Device.Door)
            return false;
        if (!C[p].Locked && (AtCell[p] != null || S.Birds.Any(b => b.Pos == p)))
        {
            Say("Seuil occupé", p, true);
            return false;
        }
        if (!C[p].Locked && Math.Max(Math.Abs(X(p) - 16), Math.Abs(Y(p) - 16)) == 2)
        {
            Say("Anneau du puits · passage requis", p, true);
            return false;
        }
        C[p].Locked = !C[p].Locked;
        Rebuild();
        Say(C[p].Locked ? "Porte verrouillée" : "Porte ouverte aux habitants", p);
        return true;
    }
    public bool Spend(int price)
    {
        if (price > S.Money)
            return false;
        S.Gold -= price;
        S.Spent += price;
        return true;
    }
    public void Release(Unit a)
    {
        if (Valid(a.Task))
        {
            Cell t = C[a.Task];
            if (t.Picker == a.Id)
                t.Picker = 0;
            if (t.Job?.Owner == a.Id)
                t.Job.Owner = 0;
        }
        if (a.Crate >= 0 && C[a.Crate].Job is { } j)
        {
            j.Carrier = 0;
            j.Owner = 0;
            j.Box = a.Pos;
        }
        if (a.Bird != 0 && S.Birds.Find(b => b.Id == a.Bird) is { } bird)
            bird.Who = 0;
        a.Task = a.Goal = a.Crate = a.Service = -1;
        a.Wait = a.Bird = a.Target = a.Busy = 0;
        a.Act = Act.Idle;
        Paths.Remove(a.Id);
    }
    public void BreakOre(int p)
    {
        var t = C[p];
        if (t.Land == Ground.Ore)
        {
            int v = Value(t);
            S.Extracted += v;
            S.Mined = true;
            Spill(p, t.Vein < 0 ? R.Filon : R.FilonRiche);
            if (t.Vein >= 0)
                S.Sound[t.Vein] += 2;
            Say($"+{v} au sol" + (t.Vein >= 0 ? $" · {Lane(t.Vein)} +2" : ""), p);
        }
        t.Land = Ground.Floor;
        t.Owned = false;
        t.Vein = -1;
        t.Cracks = 0;
    }
    void Finish(Unit a)
    {
        int p = a.Task;
        var t = C[p];
        if (t.Job is not { } j || j.Owner != a.Id)
        {
            Release(a);
            return;
        }
        if (j.What == Tool.Dig)
        {
            BreakOre(p);
            t.Job = new Order { What = Tool.Claim, Urgent = j.Urgent };
            Release(a);
            Rebuild();
            return;
        }
        if (j.What == Tool.Wall && (AtCell[p] != null || t.Gems?.Count > 0 || S.Birds.Any(b => b.Pos == p) || WorkSites.Any(q => C[q].Job?.Box == p)))
        {
            if (AtCell[p] is { } other && !other.Human)
                Yield(other, a.Pos);
            return;
        }
        if (j.Factory && a.Crate != p)
            throw new InvalidOperationException("Livraison sans caisse");
        if (j.What == Tool.Claim)
            t.Owned = true;
        else if (j.What == Tool.Fix)
        {
            if (t.Land == Ground.Well)
                S.Well = Math.Min(R.Puits, S.Well + 40);
            else if (t.Device != Device.None)
            {
                t.Hp = R.Dispositifs[t.Device].Vie;
                t.Cracks = 0;
            }
        }
        else if (RoomFor(j.What) is var room && room != Room.None)
        {
            t.Room = room;
            if (room == Room.Dorm)
                S.DormBuilt = true;
        }
        else if (DeviceFor(j.What) is var dev && dev != Device.None)
        {
            t.Device = dev;
            t.Facing = j.Direction;
            t.Hp = R.Dispositifs[dev].Vie;
            t.Ammo = R.Dispositifs[dev].Charges;
            t.ReadyAt = S.Time + 5;
            t.Seen = false;
        }
        t.Job = null;
        S.Gold -= j.Price;
        S.Spent += j.Price;
        a.Crate = -1;
        Release(a);
        Rebuild();
        Emit(Fx.Sparks, p);
    }
}
