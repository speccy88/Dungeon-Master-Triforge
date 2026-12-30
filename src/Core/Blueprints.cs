using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public readonly record struct Blueprint(Tool Tool, int From, int To);
public readonly record struct Estimate(int Count, int Price, int Yield, int Queued, string Conflict)
{
    public bool CanPlace => Count > 0 && Conflict == null;
}
public sealed partial class Mine
{
    // The starting plateau has the same four clear areas on either map.
    public static readonly Blueprint[] StartPlans =
    [
        new(Tool.Dig, At(20,13), At(21,14)),
        new(Tool.Dorm, At(10,17), At(13,19)),
        new(Tool.Coop, At(19,17), At(22,18)),
        new(Tool.Yard, At(12,13), At(13,14))
    ];
    public Estimate EstimatePlan(Blueprint plan)
    {
        int count = 0, cost = 0, yield = 0, queued = 0;
        foreach (int p in Box(plan.From, plan.To))
        {
            Cell t = C[p];
            if (t.Job?.What == plan.Tool)
            {
                queued++;
                continue;
            }
            if (plan.Tool == Tool.Dig ? t.Land == Ground.Floor :
                RoomFor(plan.Tool) != Room.None && t.Room == RoomFor(plan.Tool))
                continue;
            var check = Check(p, plan.Tool, cost);
            if (!check.Ok)
                return new(0, 0, 0, queued, check.Text);
            count++;
            cost += check.Price;
            yield += Value(t);
        }
        return new(count, cost, yield, queued, null);
    }
    public bool PlacePlan(Blueprint plan)
    {
        // A click is all-or-nothing for the remaining empty tiles. Never clear a
        // different job, sell a player's work or top up their wallet.
        if (!EstimatePlan(plan).CanPlace)
            return false;
        foreach (int p in Box(plan.From, plan.To))
        {
            var t = C[p];
            if (t.Job == null && (plan.Tool == Tool.Dig ? t.Land == Ground.Ore : t.Room == Room.None))
                OrderAt(p, plan.Tool);
        }
        return true;
    }

    // Project facilities with pending work included. Count whole contiguous
    // groups, so a single tile joining two half rooms can complete a station.
    public (int Stations, int Needed) Layout(Tool tool, List<int> additions)
    {
        Room type = RoomFor(tool);
        if (type == Room.None || additions.Count == 0)
            return (0, 0);
        Span<byte> cells = stackalloc byte[Size];
        Span<int> queue = stackalloc int[Size];
        cells.Clear();
        for (int p = 0; p < Size; p++)
            if (Linked[p] && (C[p].Room == type || C[p].Job?.What == tool))
                cells[p] = 1;
        foreach (int p in additions)
            cells[p] = 2;
        int width = R.Surfaces[type], stations = 0, needed = width;
        foreach (int start in additions)
        {
            if (cells[start] == 0)
                continue;
            int n = 1;
            cells[start] = 0;
            queue[0] = start;
            for (int i = 0; i < n; i++)
                for (int d = 0; d < 4; d++)
                {
                    int q = Next(queue[i], d);
                    if (Valid(q) && cells[q] != 0)
                    {
                        cells[q] = 0;
                        queue[n++] = q;
                    }
                }
            stations += n / width;
            needed = Math.Min(needed, width - n % width);
        }
        return (stations, needed);
    }
}
