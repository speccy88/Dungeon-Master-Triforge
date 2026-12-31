using System.Diagnostics;
using ValboisDungeon.Core;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    // Chronomètre indépendant, utilisé seulement dans les essais --DM_PERF=1.
    // Aucune valeur ne revient à la simulation, au choix des poses ou à la sauvegarde.
    sealed class Metrics
    {
        long previous;
        int count, agents, birds, humans, minimum = int.MaxValue, first, final;
        readonly List<double> interval = [], render = [], step = [], hud = [];
        public void Observe(Mine game, long before, long hudStart)
        {
            if (++count > 90)
            {
                if (count == 91)
                    first = game.S.Time;
                final = game.S.Time;
                interval.Add(Stopwatch.GetElapsedTime(previous, before).TotalMilliseconds);
                render.Add(Stopwatch.GetElapsedTime(before).TotalMilliseconds);
                hud.Add(Stopwatch.GetElapsedTime(hudStart).TotalMilliseconds);
                minimum = Math.Min(minimum, game.S.People.Count);
                agents = Math.Max(agents, game.S.People.Count);
                birds = Math.Max(birds, game.S.Birds.Count);
                humans = Math.Max(humans, game.S.People.Count(a => a.Human));
            }
            previous = before;
        }
        public void Step(double duration)
        {
            if (count > 90)
                step.Add(duration);
        }
        public string Summary()
        {
            if (interval.Count == 0)
                return Tr("DM_PERF · mesure trop courte", "DM_PERF · sample too short");
            static double P95(List<double> a) => a.Count == 0 ? 0 : a.Order().ElementAt((int)((a.Count - 1) * .95));
            return FormattableString.Invariant($"DM_PERF ticks={first}-{final} frames={interval.Count} mean={interval.Average():F3} p95={P95(interval):F3} max={interval.Max():F3} fps={1000 / interval.Average():F2} draw={render.Average():F3} drawP95={P95(render):F3} sim={step.DefaultIfEmpty().Average():F3} simP95={P95(step):F3} minAgents={minimum} maxAgents={agents} humans={humans} birds={birds} hud={hud.Average():F3}");
        }
    }
    Metrics metrics;
}
