using System.Text.Json;
using System.Text.Json.Serialization;

namespace ValboisDungeon.Core;

public enum Realm
{
    Valbois, Rift, Woods, Kakariko, Desert, Swamp, Lake, Eastern, Falls, Mountain, Castle,
    Skull, Outcasts, Mire, Floodgate, Ice, Darkness, Omen, Turtle, Pyramid
}
public enum Ground
{
    Floor, Soil, Ore, Stone, Well, Lava, Water
}
public enum Room
{
    None, Treasury, Dorm, Coop, Yard, Forge, Archive
}
public enum Device
{
    None, Wall, Door, Spikes, Turret, Seal
}
public enum Tool
{
    Dig, Treasury, Dorm, Coop, Yard, Forge, Archive, Wall, Door, Spikes, Turret, Seal, Fix, Rally, Inspect, Priority, Cancel, Sell, Claim, Bridge, Cinder, Mend, Phantom
}
public enum Role
{
    Miner, Courier, Scout, Sentinel, Pike, Guard, Smith, Mage, Giant, Warden, Foot, Knight, Bow, Sapper, Flail, Hero, Zelda, Phantom
}
public enum Act
{
    Idle, Walk, Dig, Claim, Build, Collect, Deposit, Flee, Emerge, Home, Eat, Sleep, Train, Craft, Fetch, Deliver, Study, Patrol, Defend, Retreat, Attack, Breach, Windup, Return, Dazed
}
public enum Result
{
    Running, Won, Lost
}
public enum Fx
{
    Dust, Sparks, Feathers, Blow, Arrow, Magic, Shock, Coin, Arrival, Warning, Wood, Fire, Rune, Ripple
}

public sealed class Stats
{
    public string Nom = "", EnglishName = "";
    public string Name => English && EnglishName != "" ? EnglishName : Nom;
    public int Vie, Pas, Dégâts, Délai = 10, Portée = 1, Lits, Limite, Nids, Cibles, Forges, Livres, Dortoir, Trésors, Charges;
}

public sealed class Wave
{
    public int À, Groupes;
    public Role[] Rangs = [];
}

// Effort in simulation ticks at normal work speed, excluding walking and hauling.
public sealed class WorkTimes
{
    public int Terre, Filon, FilonRiche, Sol, Salle, Spécialité, Mur, Pont, Pose;
    public bool Valid => Terre > 0 && Filon > 0 && FilonRiche > 0 && Sol > 0 &&
        Salle > 0 && Spécialité > 0 && Mur > 0 && Pont > 0 && Pose > 0;
}

public sealed class Rules
{
    public int Départ, Puits, Trésor, Portage, Lutin, Secours, Arrivée, Éclosion, Repas, Paie, Salaire,
        Séance, Frais, Recherche, Fabrication, Préavis, Appel, Alerte;
    public int[] Filon, FilonRiche;
    public WorkTimes Travaux;
    public Dictionary<Tool, int> Prix;
    public Dictionary<Room, int> Surfaces;
    public Dictionary<Role, Stats> Unités;
    public Dictionary<Device, Stats> Dispositifs;
    public Wave[] Vagues, VaguesFaille;
    Dictionary<Realm, Wave[]> expeditions;
    public Wave[] Campaign(Realm realm) => realm switch
    {
        Realm.Valbois => Vagues,
        Realm.Rift => VaguesFaille,
        _ => expeditions[realm]
    };
    static bool CampaignValid(Wave[] waves, bool royal = true) =>
        waves is { Length: > 0 } && waves.All(w => w is { Groupes: >= 1 and <= 3, Rangs.Length: > 0 } &&
            w.Rangs.Length >= w.Groupes && w.Rangs.All(r => r is >= Role.Foot and <= Role.Zelda)) &&
        waves.SelectMany(w => w.Rangs).Count(r => r == Role.Hero) == (royal ? 1 : 0) &&
        waves[^1].Rangs.Contains(Role.Hero) == royal &&
        waves.SelectMany(w => w.Rangs).Count(r => r == Role.Zelda) == (royal ? 1 : 0) &&
        waves[^1].Rangs.Contains(Role.Zelda) == royal &&
        waves.Select(w => w.À).SequenceEqual(waves.Select(w => w.À).Distinct().Order());
    public static readonly JsonSerializerOptions Json = new()
    {
        IncludeFields = true,
        IgnoreReadOnlyProperties = true,
        Converters = { new JsonStringEnumConverter() }
    };
    public static Rules Load(string content)
    {
        var data = JsonSerializer.Deserialize<Rules>(File.ReadAllText(Path.Combine(content, "equilibre.json")), Json);
        if (data == null || data.Puits <= 0 || data.Portage < 20 || data.Arrivée <= 0 ||
            data.Travaux?.Valid != true || data.Filon is not { Length: > 0 } || data.FilonRiche is not { Length: > 0 } ||
            !Enum.GetValues<Role>().All(r => data.Unités?.ContainsKey(r) == true) ||
            !CampaignValid(data.Vagues) || !CampaignValid(data.VaguesFaille) || data.Prix.GetValueOrDefault(Tool.Bridge) <= 0 ||
            data.Filon.Concat(data.FilonRiche).Any(v => v is not (1 or 5 or 20)))
            throw new InvalidDataException(Tr("Équilibre incompatible", "Incompatible rules"));
        data.expeditions = JsonSerializer.Deserialize<Dictionary<Realm, Wave[]>>(
            File.ReadAllText(Path.Combine(content, "campaign.json")), Json);
        if (data.expeditions == null || Hyrule.Route.Concat(Hyrule.Shadow).Any(r =>
                !CampaignValid(data.expeditions.GetValueOrDefault(r), r.Royal())))
            throw new InvalidDataException(Tr("Campagne incompatible", "Invalid campaign"));
        return data;
    }
}

public sealed class Order
{
    public Tool What;
    public int Price, Owner, Work, Direction;
    public bool Urgent;
    // La caisse existe soit à l'atelier ou au sol, soit chez son unique porteur.
    public int Box = -1, Carrier;
    public bool Made => Box >= 0 || Carrier != 0;
    public bool Factory => What is Tool.Door or Tool.Spikes or Tool.Turret or Tool.Seal or Tool.Fix;
}

public sealed record Cell
{
    public static Cell FromMap(char ch) => new()
    {
        Land = ch switch
        {
            '~' => Ground.Soil,
            '#' => Ground.Stone,
            '^' => Ground.Lava,
            '=' => Ground.Water,
            'O' => Ground.Well,
            '1' or '2' or '3' or '+' => Ground.Ore,
            '_' or '$' or '.' or 'A' or 'B' or 'C' => Ground.Floor,
            _ => throw new InvalidDataException(Tr("Symbole inconnu ", "Unknown symbol ") + ch)
        },
        Owned = ch is '$' or '_',
        Room = ch == '$' ? Room.Treasury : Room.None,
        Vein = ch is '1' or '2' or '3' ? ch - '1' : -1
    };

    public Ground Land;
    public bool Owned, Bridge;
    public int Vein = -1;
    public Room Room;
    public Device Device;
    public int Hp, Facing, ReadyAt, Ammo, Risk, Cracks;
    public bool Locked, Seen, Braced;
    public Order Job;
    public List<int> Gems;
    public int Picker, DropTime;
    public bool Hard => Land != Ground.Floor || Device == Device.Wall;
    public bool Pass => !Hard && !Locked;
    public bool Solid => Hard || Device == Device.Door;
}

public sealed class Unit
{
    public int Id, Pos, Prev, Moved, Steps, Face = 2, Hp, Born;
    public Role Role;
    public Act Act;
    public int Task = -1, Goal = -1, Target, Wait, Cool, Busy, Swing, Stun, Slow, Protect, Exposed;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Combo;
    public int Hunger, Tired, Mood = 100, Xp, Due, Debt, Bed = -1, Bed2 = -1, Bird, Meals, Left;
    public int Training, LostTime, RestUntil, LastSeen, LastStrike, PathCost, Alternative, Choice;
    public bool Revived, Leaving, Withdraw, Warned, Passing;
    public List<int> Bag = [];
    public int Crate = -1, Service = -1;
    public bool Champion => Role is Role.Hero or Role.Zelda;
    public bool Human => Role is >= Role.Foot and <= Role.Zelda;
    public bool Worker => Role <= Role.Courier;
    public bool Resident => Role is >= Role.Scout and <= Role.Warden;
    public bool Alive => Hp > 0;
    public int Cargo => Bag.Sum();
}

public sealed class Bird
{
    public int Id, Pos, Home, Who, Prev, Moved;
}
public sealed record WaveEntry(Role Role, int Lane, int At);
public sealed record Pulse(Fx Kind, int Pos, int Target, int Born, int Life, int Variant);
public sealed record Notice(string Text, int Pos, int Until, bool Warning);
public sealed class Colony
{
    public Realm Realm;
    public int Seals, RestoredTiles;
    public int[] MirrorVeins = [];
    public int Bridges, NextPower, HasteUntil, Casts;
    public Invocation Pending;
    public int[] Fronts = [];
    public int Version = 1, Time, Well, Gold, Extracted, Deposited, Spent, Refunded, Hit, FriendlyLost, HumanLost;
    [JsonConverter(typeof(SavedTerrain))]
    public Cell[] Grid = new Cell[global::ValboisDungeon.Core.Grid.Size];
    public int[] Gates = [-1, -1, -1], Sound = new int[3], Rally = [-1, -1];
    public int Defence, NextId = 1, NextGuest, Rescue, Wave, NextWave, PendingWorker, Meals, Research, Lessons, Manufactured;
    public int[] Lanes = [];
    // Absent in older saves. An unattended colony always gets the safer default.
    public bool FirstWaveCalled, PhantomCalled;
    public bool ZeldaArrived, ZeldaDead;
    public bool HeroDead, HeroArrived, NoGuests, Recall = true, Rescued, Marked, DormBuilt, Mined, Full;
    public Role? Favoured;
    public Result End;
    public List<WaveEntry> Queue = [];
    public List<Unit> People = [];
    public List<Bird> Birds = [];
    public Dictionary<int, int> Nests = [];
    public List<Pulse> Events = [];
    public List<Notice> Notices = [];
    public uint Seed = 3478912;
    public int Reserved => PendingWorker + Grid.Sum(t => t.Job?.Price ?? 0) +
        (Pending?.Lane == Mine.PhantomPower ? Mine.PhantomCost : 0);
    public int Money => Gold - Reserved;
    public int Loose => Grid.Sum(t => t.Gems?.Sum() ?? 0);
    public int Transit => People.Sum(a => a.Cargo);
    public bool WaveOn => Queue.Count > 0 || People.Any(a => a.Human);
    public bool Tutorial => !Marked || !Mined || Deposited == 0 || !DormBuilt;
    public int Pick(int max)
    {
        // xorshift32. La graine appartient à la sauvegarde. Aucun tirage dans le dessin.
        Seed ^= Seed << 13;
        Seed ^= Seed >> 17;
        Seed ^= Seed << 5;
        return (int)(Seed % (uint)Math.Max(1, max));
    }
}

public static class Grid
{
    public const int N = 64, Size = N * N, Mid = N / 2, Centre = Mid * N + Mid, Pixels = N * 16, Hz = 10;
    public static int NearWell(int dx, int dy) => At(Mid + dx, Mid + dy);
    public static int X(int p) => p % N;
    public static int Y(int p) => p / N;
    public static bool Valid(int p) => (uint)p < Size;
    public static int At(int x, int y) => (uint)x < N && (uint)y < N ? y * N + x : -1;
    public static int Distance(int a, int b) => Math.Abs(X(a) - X(b)) + Math.Abs(Y(a) - Y(b));
    public static int Next(int p, int d) => d switch { 0 => p >= N ? p - N : -1, 1 => X(p) < N - 1 ? p + 1 : -1, 2 => p < Size - N ? p + N : -1, _ => X(p) > 0 ? p - 1 : -1 };
    public static int Dir(int p, int q)
    {
        int dx = X(q) - X(p), dy = Y(q) - Y(p);
        return Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? 3 : 1) : (dy < 0 ? 0 : 2);
    }
    public static bool Rim(int p) => Distance(p, Centre) <= 3 && (Math.Abs(X(p) - Mid) == 2 || Math.Abs(Y(p) - Mid) == 2);
    public static readonly int[] Ring = [NearWell(0, -2),NearWell(-1, -2),NearWell(1, -2),NearWell(-2, -1),NearWell(2, -1),NearWell(-2, 0),
        NearWell(2, 0),NearWell(-2, 1),NearWell(2, 1),NearWell(-1, 2),NearWell(1, 2),NearWell(0, 2)];
    public static IEnumerable<int> Box(int from, int to)
    {
        if (!Valid(from) || !Valid(to))
            yield break;
        for (int y = Math.Min(Y(from), Y(to)); y <= Math.Max(Y(from), Y(to)); y++)
            for (int x = Math.Min(X(from), X(to)); x <= Math.Max(X(from), X(to)); x++)
                yield return At(x, y);
    }
    public static string Lane(int i) => i switch { 0 => Tr("A · Ouest", "A · West"), 1 => Tr("B · Nord", "B · North"), 2 => Tr("C · Est", "C · East"), _ => "?" };
    public static string Clock(int tick) => $"{Math.Max(0, tick) / 600:00}:{Math.Max(0, tick) / 10 % 60:00}";
    public static string Direction(int d) => d switch { 0 => Tr("Nord", "North"), 1 => Tr("Est", "East"), 2 => Tr("Sud", "South"), _ => Tr("Ouest", "West") };
}
