namespace ValboisDungeon.Core;

// The ordinal of a Realm is part of the save format. The route, file names
// and display names can change independently of those identifiers.
public static class Hyrule
{
    public static readonly Realm[] Route =
    [
        Realm.Woods, Realm.Kakariko, Realm.Desert, Realm.Swamp, Realm.Lake,
        Realm.Eastern, Realm.Falls, Realm.Mountain, Realm.Castle
    ];
    public static readonly Realm[] Shadow =
    [
        Realm.Skull, Realm.Outcasts, Realm.Mire, Realm.Floodgate, Realm.Ice,
        Realm.Darkness, Realm.Omen, Realm.Turtle, Realm.Pyramid
    ];
    public static bool Dark(this Realm r) => Array.IndexOf(Shadow, r) >= 0;
    public static int Index(this Realm r) => Array.IndexOf(r.Dark() ? Shadow : Route, r);
    public static Realm Light(this Realm r) => r.Dark() ? Route[r.Index()] : r;
    public static Realm Opposite(this Realm r) => r.OnRoute() ? (r.Dark() ? Route : Shadow)[r.Index()] : r;
    public const int SealHp = 5;
    public static bool OnRoute(this Realm r) => r.Index() >= 0;
    public static bool Water(this Realm r) => r is Realm.Swamp or Realm.Lake or Realm.Falls or Realm.Castle
        or Realm.Mire or Realm.Floodgate or Realm.Ice or Realm.Omen;
    public static bool Crossings(this Realm r) => r.Water() || r is Realm.Mountain or Realm.Rift or Realm.Turtle;
    public static bool Royal(this Realm r) => r is Realm.Valbois or Realm.Rift or Realm.Castle or Realm.Pyramid;
    public static string FileName(this Realm r) => r.Light().ToString().ToLowerInvariant() + ".map";
    public static string Key(this Realm r) => r switch
    {
        Realm.Valbois => "colonie",
        Realm.Rift => "faille",
        _ => "hyrule_" + r.ToString().ToLowerInvariant()
    };
    public static string Prefix(this Realm r) => r switch
    {
        Realm.Valbois => "",
        Realm.Rift => "rift_",
        _ => r.Key() + "_"
    };

    // Unlock from the best record, never from the state of a replay.
    public static int Cleared(Func<Realm, int> best)
    {
        int n = 0;
        while (n < Route.Length && best(Route[n]) > 0)
            n++;
        return n;
    }

    public static bool Unlocked(this Realm r, int cleared) =>
        r is Realm.Valbois or Realm.Rift || (r.Index() >= 0 && r.Index() < cleared + (r.Dark() ? 0 : 1));

    public static string Name(this Realm realm) => realm switch
    {
        Realm.Valbois => "Valbois",
        Realm.Rift => Tr("Faille ardente", "Ember Rift"),
        Realm.Woods => Tr("Bois Perdus", "Lost Woods"),
        Realm.Kakariko => Tr("Village Cocorico", "Kakariko Village"),
        Realm.Desert => Tr("Désert du Mystère", "Desert of Mystery"),
        Realm.Swamp => Tr("Grand Marais", "Great Swamp"),
        Realm.Lake => Tr("Lac Hylia", "Lake Hylia"),
        Realm.Eastern => Tr("Palais de l'Est", "Eastern Palace"),
        Realm.Falls => Tr("Chutes Zora", "Zora's Falls"),
        Realm.Mountain => Tr("Montagne de la Mort", "Death Mountain"),
        Realm.Castle => Tr("Château d'Hyrule", "Hyrule Castle"),
        Realm.Skull => Tr("Bois du Crâne", "Skull Woods"),
        Realm.Outcasts => Tr("Village des Damnés", "Village of Outcasts"),
        Realm.Mire => Tr("Marais de la Misère", "Misery Mire"),
        Realm.Floodgate => Tr("Palais des Marais", "Swamp Palace"),
        Realm.Ice => Tr("Palais de Glace", "Ice Palace"),
        Realm.Darkness => Tr("Palais des Ténèbres", "Palace of Darkness"),
        Realm.Omen => Tr("Lac des Mauvais Présages", "Lake of Ill Omen"),
        Realm.Turtle => Tr("Rocher de la Tortue", "Turtle Rock"),
        Realm.Pyramid => Tr("Pyramide du Pouvoir", "Pyramid of Power"),
        _ => throw new ArgumentOutOfRangeException(nameof(realm))
    };

    public static string Trait(this Realm r) => r switch
    {
        Realm.Woods => Tr("Les racines étouffent la moitié du bruit.", "Roots halve the noise from rich veins."),
        Realm.Kakariko => Tr("Une caisse se forge en 7 secondes.", "Village smiths forge a crate in 7 seconds."),
        Realm.Desert => Tr("Le sable se creuse deux fois plus vite.", "Imps dig through sand twice as fast."),
        Realm.Swamp => Tr("Le bois flotté réduit les ponts à 4 rubis.", "Driftwood cuts bridge costs to 4 rupees."),
        Realm.Lake => Tr("Les tourelles ont 12 tirs par charge.", "Lake turrets fire 12 shots per load."),
        Realm.Eastern => Tr("Chaque recherche prend 35 secondes.", "Each library discovery takes 35 seconds."),
        Realm.Falls => Tr("Les rapides ralentissent les ennemis sur les ponts.", "Spray slows invaders on bridges."),
        Realm.Mountain => Tr("L'écho double le bruit des filons riches.", "Echoes double the noise from rich veins."),
        Realm.Castle => Tr("Link et Zelda mènent un assaut sur trois fronts.", "Link and Zelda lead a three-front assault."),
        Realm.Skull => Tr("Les racines mortes ne couvrent plus le bruit.", "Dead roots no longer muffle the mines."),
        Realm.Outcasts => Tr("Les sapeurs visent vos vieilles galeries.", "Sappers march through the old tunnels."),
        Realm.Mire => Tr("Les dunes ont cédé la place aux marais.", "Floodwater has swallowed the old dunes."),
        Realm.Floodgate => Tr("Les ponts coûtent à nouveau 8 rubis.", "Bridges cost 8 rupees again."),
        Realm.Ice => Tr("La glace ralentit les ennemis sur les ponts.", "Ice slows attackers on bridges."),
        Realm.Darkness => Tr("Les chevaliers se déploient sur trois fronts.", "The knights attack on three fronts."),
        Realm.Omen => Tr("L'écho double le bruit des filons riches.", "Rich veins echo twice as loudly."),
        Realm.Turtle => Tr("La chaleur accélère le travail de la forge.", "Volcanic heat speeds up your smiths."),
        Realm.Pyramid => Tr("Le fossé est à sec. Surveillez les trois accès.", "The moat is dry. Cover all three gates."),
        Realm.Rift => Tr("Les deux camps empruntent les ponts.", "Both sides can cross your bridges."),
        _ => Tr("Quatre minutes entre les assauts.", "Four minutes between attacks.")
    };
}

public sealed partial class Mine
{
    public int VeinNoise => S.Realm switch { Realm.Woods => 1, Realm.Mountain or Realm.Omen => 4, _ => 2 };
    public int StudyTicks => (S.Realm == Realm.Eastern ? 35 : R.Recherche) * Grid.Hz;
    public int CraftTicks => (S.Realm is Realm.Kakariko or Realm.Turtle ? 7 : R.Fabrication) * Grid.Hz;
    public int Charges(Device d) => S.Realm == Realm.Lake && d == Device.Turret ? 12 : R.Dispositifs[d].Charges;
}
