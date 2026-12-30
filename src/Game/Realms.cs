using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    bool TimeStopped => paused || exhibit || StrategyOpen;
    int Stars => S.End != Result.Won ? 0 : 1 + (S.Hit == 0 ? 1 : 0) + (S.FriendlyLost == 0 ? 1 : 0);
    string WellName => S.Realm == Realm.Valbois ? Tr("Puits de Valbois", "Well of Valbois") : Tr("Puits de la Faille", "Ember Well");
    static string RealmName(Realm realm) => realm == Realm.Rift ? Tr("Faille ardente", "Ember Rift") : "Valbois";
    readonly uint[][] atlas = new uint[2][];
    uint[] TerrainMap(Realm realm)
    {
        int i = (int)realm;
        return atlas[i] ??= maps[i].SelectMany(row => row).Select(ch => RGB(ch switch
        {
            'A' => 0xff8952, 'B' => 0x68cafa, 'C' => 0xc49bff, 'O' => 0x60fbd6,
            '^' => 0xe14b28, '#' => 0x171525, '~' => 0x372737,
            '1' or '2' or '3' => 0xffbb45, '+' => 0xb07649, '$' => 0xfad790,
            '_' => 0x958592, _ => 0x886955
        })).ToArray();
    }
    void SwitchTo(Realm realm)
    {
        if (realm == S.Realm)
        {
            Back();
            return;
        }
        Save();
        Open(false, realm);
        Save();
    }
    void RealmsPanel(Brush g, float x, float y)
    {
        g.Text(Tr("Chaque mine garde sa colonie. Seule la mine active avance.", "Each mine has its own save. Only the active colony advances."), x + 438, y + 74, 815, 19, Jade, true);
        for (int i = 0; i < 2; i++)
        {
            Realm realm = (Realm)i;
            var data = context.FileData;
            string prefix = Prefix(realm);
            int[] status = data.Get<int[]>(prefix + "status");
            bool current = realm == S.Realm, exists = current || data.Has(ColonyKey(realm));
            bool first = i == 0;
            float cx = x + 227 + i * 422;
            g.Fill(cx - 203, y + 112, 406, 401, PanelLight);
            g.Frame(cx - 203, y + 112, 406, 401, current ? Jade : Edge);
            g.Text(RealmName(realm), cx, y + 119, 375, 27, first ? Gold : Red, true, true);
            g.Text(first ? Tr("Fondation  ·  4 min entre les assauts", "Foundations  ·  4 min between waves")
                : Tr("Défi  ·  3 min entre les assauts", "Challenge  ·  3 min between waves"), cx, y + 159, 380, 17, Cream, true);
            var region = g.R(cx - 92, y + 189, 184, 184);
            int side = Math.Max(32, 32 * (region.Width / N));
            region = new(region.Center.X - side / 2, region.Center.Y - side / 2, side, side);
            g.P.Pixels(N, N, TerrainMap(realm), region);
            g.P.Frame(region, Edge, 1);
            int record = Math.Max(current ? Stars : 0, data.Get(prefix + "best", 0));
            for (int k = 0; k < 3; k++)
                g.Jewel(cx + 131, y + 254 + 27 * k, k < record ? Gold : Edge, 7);
            g.Text(first ? Tr("Creusez et défendez le puits de Valbois.", "Build a colony and protect the well.")
                : Tr("Franchissez la lave. Les deux camps passent.", "Bridge the lava. Both sides can cross."), cx, y + 376, 384, 17, Cream, true);
            string summary = status is not { Length: 4 } ? Tr("Nouvelle colonie", "New colony") :
                (Result)status[3] == Result.Won ? Tr("Victoire", "Victory") :
                (Result)status[3] == Result.Lost ? Tr("Défaite", "Defeat") :
                Clock(status[0]) + Tr("   ·   Puits ", "   ·   Well ") + status[1] + Tr("   ·   Assauts ", "   ·   Waves ") + status[2] + "/4";
            if (current)
                summary = Tr("Mine active", "Active mine") + "   ·   " + Clock(S.Time);
            g.Text(summary, cx, y + 406, 365, 17, current ? Jade : Soft, true);
            g.Button(cx - 162, y + 445, 324, 47, current ? Tr("Revenir", "Return") :
                exists ? Tr("Reprendre la partie", "Resume colony") : Tr("Fonder une colonie", "Start a colony"), () => SwitchTo(realm), current);
        }
        g.Text(Tr("Meilleur score  ·  Victoire  +  Puits sans dégâts  +  Aucune perte", "Best run  ·  Win  +  No well damage  +  No colony losses"), x + 438, y + 528, 817, 17, Gold, true);
    }
}
