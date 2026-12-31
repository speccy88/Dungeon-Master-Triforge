using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public sealed partial class Mine
{
    // The mirror remembers construction, not units, finances, jobs or timers.
    // It is a string instead of a reference to the live colony so a replay in
    // one world can never change an existing siege in the other.
    const string RoomsInMirror = " tdcwfa"; // treasury, dormitory, coop, yard, forge, archive
    public string Imprint()
    {
        if (!S.Realm.OnRoute() || S.Realm.Dark() || S.End != Result.Won)
            return null;
        return string.Create(Size, C, (marks, grid) =>
        {
            for (int p = 0; p < Size; p++)
            {
                var c = grid[p];
                marks[p] = c.Room != Room.None ? RoomsInMirror[(int)c.Room] :
                    c.Bridge ? '=' : c.Land != Ground.Floor ? ' ' : c.Owned ? '_' : '.';
            }
        });
    }
    public static int ImprintRooms(string marks) =>
        marks?.Count(ch => RoomsInMirror.IndexOf(ch) > 1) ?? 0;

    void Reflect(string marks)
    {
        if (marks != null && marks.Length != Size)
            throw new InvalidDataException(Tr("Empreinte illisible", "Invalid mirror imprint"));
        int value = 0;
        var displaced = new List<(int pos, int lane)>();
        for (int p = 0; p < Size; p++)
        {
            var c = C[p];
            if (S.Realm == Realm.Pyramid && c.Land == Ground.Water)
                c.Land = Ground.Floor;
            if (S.Realm == Realm.Mire && c.Land == Ground.Soil &&
                (Y(p) is 21 or 42 || X(p) is 22 or 43) && (X(p) + Y(p)) % 12 > 1)
                c.Land = Ground.Water;
            if (marks == null || marks[p] == ' ' || c.Land is Ground.Stone or Ground.Well || S.Gates.Contains(p))
                continue;
            char mark = marks[p];
            if (c.Land == Ground.Ore)
                displaced.Add((p, c.Vein));
            c.Bridge = mark == '=' && c.Land is Ground.Lava or Ground.Water;
            c.Land = Ground.Floor;
            c.Vein = -1;
            c.Owned = mark != '.';
            int room = RoomsInMirror.IndexOf(mark);
            c.Room = room > 0 ? (Room)room : Room.None;
            if (c.Room > Room.Treasury)
            {
                S.RestoredTiles++;
                value += Cost((Tool)c.Room);
                if (c.Room == Room.Dorm)
                    S.DormBuilt = true;
            }
            if (c.Bridge)
                S.Bridges++;
        }
        // Keep the player's tunnels open. The veins they excavated reappear
        // on nearby unworked faces, without increasing the map's ore budget.
        foreach (var (pos, lane) in displaced)
        {
            int closest = -1, best = int.MaxValue;
            for (int q = N; q < Size - N; q++)
            {
                if (C[q].Land != Ground.Soil || Distance(q, pos) >= best)
                    continue;
                closest = q;
                best = Distance(q, pos);
            }
            if (closest < 0)
                break;
            C[closest].Land = Ground.Ore;
            C[closest].Vein = lane;
        }
        // The inherited rooms replace part of the starting purse. Protect
        // enough cash for an imp even in an extensively developed reflection.
        S.Spent = Math.Min(value, Math.Max(0, R.Départ - R.Lutin));
        S.Gold -= S.Spent;
    }
}
