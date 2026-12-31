using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    public readonly record struct OrderCheck(bool Ok, string Text, int Price = 0);
    public static Room RoomFor(Tool tool) => tool is >= Tool.Treasury and <= Tool.Archive ? (Room)tool : Room.None;
    public static Device DeviceFor(Tool tool) => tool is >= Tool.Wall and <= Tool.Seal ? (Device)((int)tool - (int)Tool.Wall + 1) : Device.None;
    public int Cost(Tool tool) => S.Realm == Realm.Swamp && tool == Tool.Bridge ? 4 : R.Prix.GetValueOrDefault(tool);

    public readonly record struct BuildQuote(int Tiles, int Price, int Available)
    {
        public int Balance => Available - Price;
        public string Shortage => Balance >= 0 ? null : English
            ? $"Need {-Balance} more rupees" : $"Il manque {-Balance} rubis";
    }
    // Count the valid sites before reserving any money. The cost of a drag
    // excludes occupied and disconnected tiles, just like the placement preview.
    public BuildQuote Quote(int from, int to, Tool what)
    {
        if (RoomFor(what) == Room.None && what != Tool.Bridge)
            return default;
        int tiles = 0;
        foreach (int p in Box(from, to))
            if (Site(p, what).Ok)
                tiles++;
        return new(tiles, tiles * Cost(what), S.Money);
    }
    public (int Count, string Reason) OrderArea(int from, int to, Tool what, int facing = 0)
    {
        var quote = Quote(from,to,what);
        if (quote.Balance < 0)
            return (0,quote.Shortage);
        int count = 0;
        string reason = null;
        foreach (int p in Box(what is Tool.Rally or Tool.Cinder or Tool.Mend or Tool.Phantom ? to : from, to))
        {
            var check = OrderAt(p,what,facing);
            if (check.Ok)
                count++;
            else
                reason ??= check.Text;
        }
        return (count,reason);
    }

    // Estimer le rectangle dans l'ordre de validation, sans modifier le monde.
    // Le dessin des hachures et le total affiché utilisent le même calcul.
    public IEnumerable<(int Position, OrderCheck Check)> Preview(int from, int to, Tool what)
    {
        string shortage = Quote(from,to,what).Shortage;
        int available = Cost(what) > 0 ? S.Money : 0, sold = 0;
        bool well = false;
        foreach (int p in Box(what is Tool.Inspect or Tool.Rally or Tool.Cinder or Tool.Mend or Tool.Phantom ? to : from, to))
        {
            var check = Site(p, what, sold, well);
            if (check.Ok && shortage != null)
                check = new(false, shortage);
            else if (check.Ok && check.Price > available)
                check = Insufficient();
            if (check.Ok)
            {
                available -= check.Price;
                if (what == Tool.Sell && C[p].Room == Room.Treasury)
                    sold++;
                if (what == Tool.Fix && C[p].Land == Ground.Well)
                    well = true;
            }
            yield return (p, check);
        }
    }
    static OrderCheck Insufficient() => new(false, Tr("Rubis insuffisants", "Not enough rupees"));
    public OrderCheck Check(int p, Tool what, int planned = 0, int sold = 0, bool well = false)
    {
        var check = Site(p,what,sold,well);
        return check.Ok && check.Price > 0 && check.Price > S.Money - planned ? Insufficient() : check;
    }
    OrderCheck Site(int p, Tool what, int sold = 0, bool well = false)
    {
        OrderCheck No(string reason) => new(false, reason);
        if (!Valid(p) || S.End != Result.Running)
            return No(Tr("Hors de la mine", "Outside the dungeon"));
        if (PowerLane(what) >= 0)
            return CheckPower(PowerLane(what), p);
        Cell t = C[p];
        if (what == Tool.Inspect)
            return new(true, Tr("Examiner", "Inspect"));
        if (what == Tool.Rally)
            return Linked[p] ? new(true, Tr("Rallier la garde", "Rally the guards")) : No(Tr("Accès bloqué", "Path blocked"));
        if (what == Tool.Priority)
            return t.Job != null ? new(true, t.Job.Urgent ? Tr("Priorité normale", "Normal priority") : Tr("Travail urgent", "Urgent job")) : No(Tr("Aucun chantier", "No active job"));
        if (what == Tool.Cancel)
            return t.Job != null ? new(true, Tr("Annuler le chantier", "Cancel job")) : No(Tr("Aucun chantier", "No active job"));
        if (t.Job != null)
            return No(Tr("Travail déjà prévu", "Already planned"));
        if (what == Tool.Bridge)
        {
            if (t.Land is not (Ground.Lava or Ground.Water))
                return No(S.Realm.Water() ? Tr("Un pont enjambe l'eau", "Build a bridge over water") : Tr("Un pont enjambe la lave", "Build a bridge over lava"));
            return new(true, Tr("Passage permanent · deux sens", "Permanent two-way crossing"), Cost(Tool.Bridge));
        }
        if (t.Land == Ground.Water)
            return No(Tr("Eau · construire un pont [8]", "Water · build a bridge [8]"));
        if (t.Land == Ground.Lava)
            return No(Tr("Lave · construire un pont [8]", "Lava · build a bridge [8]"));
        if (t.Bridge && RoomFor(what) != Room.None)
            return No(Tr("Pont trop étroit pour une salle", "Too narrow for a room"));
        if (what == Tool.Sell)
        {
            if (t.Room == Room.None && t.Device == Device.None)
                return No(Tr("Rien à vendre", "Nothing to sell"));
            if (t.Room == Room.Treasury)
            {
                int next = Capacity - (sold + 1) * R.Trésor;
                if (next <= 0)
                    return No(Tr("Conservez un dépôt", "Keep one vault tile"));
                if (next < S.Reserved)
                    return No(Tr("Fonds déjà engagés", "Funds already reserved"));
            }
            return new(true, Tr("Vendre", "Sell"), -Cost(t.Room != Room.None ? (Tool)t.Room : (Tool)((int)t.Device + (int)Tool.Wall - 1)) / 2);
        }
        if (what == Tool.Fix)
        {
            if (t.Land == Ground.Well)
            {
                if (S.Well >= MaxWell)
                    return No(Tr("Puits intact", "Well intact"));
                if (well || WorkSites.Any(q => C[q].Land == Ground.Well))
                    return No(Tr("Réparation du puits prévue", "Well repair scheduled"));
            }
            else if (t.Device == Device.None || t.Hp >= R.Dispositifs[t.Device].Vie)
                return No(Tr("Aucune réparation", "No repairs needed"));
        }
        else
        {
            if (t.Land == Ground.Stone)
                return No(Tr("Roc indestructible", "Solid bedrock"));
            if (t.Land == Ground.Well)
                return No(Tr("Puits des profondeurs", "The Deep Well"));
            if (what == Tool.Dig)
            {
                if (t.Land == Ground.Floor)
                    return !t.Owned && t.Pass ? new(true, Tr("Revendiquer", "Claim")) : No(Tr("Déjà dégagé", "Already cleared"));
                return new(true, t.Land == Ground.Soil ? S.Realm == Realm.Desert ? Tr("Sable", "Sand") : Tr("Terre meuble", "Soft earth") : (English ? $"+{Value(t)} rupees" : $"+{Value(t)} rubis") + (t.Vein < 0 ? Tr(" · sans bruit", " · silent") : $"  /  +{VeinNoise} {Lane(t.Vein)}"));
            }
            if (t.Land != Ground.Floor)
                return No(Tr("Creuser d'abord", "Dig here first"));
            if (what == Tool.Claim)
                return !t.Owned ? new(true, Tr("Revendiquer", "Claim")) : No(Tr("Déjà revendiqué", "Already claimed"));
            if (!t.Owned)
                return No(Tr("Revendiquer avec la pioche", "Claim with the pickaxe"));
            if (!Linked[p])
                return No(Tr("Accès au puits bloqué", "Path to well blocked"));
            if (S.Gates.Contains(p))
                return No(Tr("Entrée de la surface", "Surface entrance"));
            if (t.Room != Room.None || t.Device != Device.None)
                return No(Tr("Emplacement occupé", "Tile occupied"));
            if (what == Tool.Wall && Math.Max(Math.Abs(X(p) - Mid), Math.Abs(Y(p) - Mid)) == 2)
                return No(Tr("Anneau du puits", "Well perimeter"));
            if (what == Tool.Wall && (t.Gems?.Count > 0 || WorkSites.Any(q => C[q].Job?.Box == p) || S.Birds.Any(b => b.Pos == p)))
                return No(Tr("Objets au sol", "Items on the ground"));
        }
        if (what is >= Tool.Door and <= Tool.Fix)
        {
            if (Count(Room.Forge) == 0)
                return No(Tr("Atelier requis · 4 cases", "Workshop needed · 4 tiles"));
            if (!S.People.Any(u => u.Role == Role.Smith && !u.Leaving))
                return No(Tr("Atelier sans artisan", "No smith in the workshop"));
            if (what == Tool.Seal && !SlowSeal)
                return No(Tr("Sceau non découvert", "Research the seal first"));
        }
        return new(true, Tr("Planifier", "Plan"), Cost(what));
    }
    public OrderCheck OrderAt(int p, Tool what, int facing = 0)
    {
        if (PowerLane(what) >= 0)
            return Invoke(PowerLane(what), p);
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
            Say(Tr("Seuil occupé", "Doorway occupied"), p, true);
            return false;
        }
        if (!C[p].Locked && Math.Max(Math.Abs(X(p) - Mid), Math.Abs(Y(p) - Mid)) == 2)
        {
            Say(Tr("Anneau du puits · passage requis", "Keep the well perimeter clear"), p, true);
            return false;
        }
        C[p].Locked = !C[p].Locked;
        Rebuild();
        Say(C[p].Locked ? Tr("Porte verrouillée", "Door locked") : Tr("Porte ouverte aux habitants", "Allies can pass"), p);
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
        if (t.Land is not (Ground.Ore or Ground.Soil))
            return;
        if (t.Land == Ground.Ore)
        {
            int v = Value(t);
            S.Extracted += v;
            S.Mined = true;
            Spill(p, t.Vein < 0 ? R.Filon : R.FilonRiche);
            if (t.Vein >= 0)
                S.Sound[t.Vein] += VeinNoise;
            Say((English ? $"+{v} rupees mined" : $"+{v} au sol") + (t.Vein >= 0 ? $" · {Lane(t.Vein)} +{VeinNoise}" : ""), p);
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
            throw new InvalidOperationException(Tr("Livraison sans caisse", "Missing delivery crate"));
        if (j.What == Tool.Claim)
            t.Owned = true;
        else if (j.What == Tool.Bridge)
        {
            t.Land = Ground.Floor;
            t.Owned = t.Bridge = true;
            S.Bridges++;
            Emit(Fx.Sparks, p);
            Say(Tr("Pont ouvert aux deux camps", "Bridge open to both sides"), p);
        }
        else if (j.What == Tool.Fix)
        {
            if (t.Land == Ground.Well)
                S.Well = Math.Min(MaxWell, S.Well + 40);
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
            t.Ammo = Charges(dev);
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
