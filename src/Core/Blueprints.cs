using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

public readonly record struct Blueprint(Tool Tool, int From, int To);
public readonly record struct Estimate(int Count, int Price, int Yield, int Queued, string Conflict)
{
    public bool CanPlace => Count > 0 && Conflict == null;
}
public sealed partial class Mine
{
    // The starting plateau has the same four clear areas on every map.
    public static readonly Blueprint[] StartPlans =
    [
        new(Tool.Dig, NearWell(4, -3), NearWell(5, -2)),
        new(Tool.Dorm, NearWell(-6, 1), NearWell(-3, 3)),
        new(Tool.Coop, NearWell(3, 1), NearWell(6, 2)),
        new(Tool.Yard, NearWell(-4, -3), NearWell(-3, -2))
    ];
    // Each reflection gets one fixed survey, saved with the colony. As seams
    // are mined we keep their coordinates so the plan cannot auto-mine forever.
    int[] SurveyMirror() => Enumerable.Range(0, Size)
        .Where(p => C[p].Land == Ground.Ore && Math.Abs(X(p) - Mid) <= 8 && Math.Abs(Y(p) - Mid) <= 5 &&
            Enumerable.Range(0, 4).Any(d => Valid(Next(p, d)) && Linked[Next(p, d)]))
        .OrderBy(p => Distance(p, Centre)).Take(4).ToArray();
    public IEnumerable<int> PlanSites(Blueprint plan) =>
        plan == StartPlans[0] && S.MirrorVeins.Length > 0 ? S.MirrorVeins : Box(plan.From, plan.To);
    public Estimate EstimatePlan(Blueprint plan)
    {
        int count = 0, cost = 0, yield = 0, queued = 0;
        foreach (int p in PlanSites(plan))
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
        foreach (int p in PlanSites(plan))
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
