using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    public const int LegacySide = 32, Padding = (N - LegacySide) / 2;
    public static int ExpandCell(int p) => p is >= 0 and < LegacySide * LegacySide
        ? At(p % LegacySide + Padding, p / LegacySide + Padding) : p;

    // Keep all old work in the central square. The former gates become
    // corridors and only unworked bedrock on the old boundary opens out.
    void GrowLegacyMap(string[] map)
    {
        if (S.Realm.OnRoute() || S.Version != 1 || map.Length != N)
            throw new InvalidDataException(Tr("Ancienne carte inconnue", "Unknown legacy map"));
        var larger = new Mine(R, map, realm: S.Realm);
        var small = S.Grid;
        S.Grid = larger.C;
        S.Gates = larger.S.Gates;
        for (int i = 0; i < small.Length; i++)
        {
            var cell = small[i];
            if (cell is null)
                throw new InvalidDataException(Tr("Case manquante", "Missing cell"));
            if (cell.Land == Ground.Stone && (i % LegacySide is 0 or LegacySide - 1 || i / LegacySide is 0 or LegacySide - 1))
                continue;
            if (cell.Job != null)
                cell.Job.Box = ExpandCell(cell.Job.Box);
            C[ExpandCell(i)] = cell;
        }
        foreach (var u in S.People)
        {
            u.Pos = ExpandCell(u.Pos);
            u.Prev = ExpandCell(u.Prev);
            u.Goal = ExpandCell(u.Goal);
            u.Task = ExpandCell(u.Task);
            u.Bed = ExpandCell(u.Bed);
            u.Bed2 = ExpandCell(u.Bed2);
            u.Crate = ExpandCell(u.Crate);
            u.Service = ExpandCell(u.Service);
        }
        foreach (var b in S.Birds)
        {
            b.Pos = ExpandCell(b.Pos);
            b.Prev = ExpandCell(b.Prev);
            b.Home = ExpandCell(b.Home);
        }
        S.Nests = S.Nests.ToDictionary(pair => ExpandCell(pair.Key), pair => pair.Value);
        S.Rally = S.Rally.Select(ExpandCell).ToArray();
        if (S.Pending != null)
            S.Pending = S.Pending with
            {
                Target = ExpandCell(S.Pending.Target)
            };
        S.Notices = S.Notices.Select(n => n with { Pos = ExpandCell(n.Pos) }).ToList();
        S.Events = S.Events.Select(e => e with { Pos = ExpandCell(e.Pos), Target = ExpandCell(e.Target) }).ToList();
    }
}
