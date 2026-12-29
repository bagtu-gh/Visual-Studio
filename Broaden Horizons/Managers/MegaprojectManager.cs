using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    /// <summary>One empire wide project at a time, paid in instalments from the surplus of every owned planet.</summary>
    public static class MegaprojectManager
    {
        public static bool IsUnlocked(IReadOnlyList<Tech> techs, int index) =>
            techs[MegaprojectRules.All[index].RequiredTech].IsResearched;

        public static int PercentDone(RuntimeState state, int index)
        {
            if (state.ProjectDone[index]) return 100;

            Megaproject project = MegaprojectRules.All[index];
            long paid = state.ProjectPaid[index].Sum();
            return (int)Math.Min(99, paid * 100 / (project.Food + project.Materials + project.Energy));
        }

        public static int Points(RuntimeState state) =>
            Enumerable.Range(0, MegaprojectRules.All.Count)
                .Where(i => state.ProjectDone[i])
                .Sum(i => MegaprojectRules.All[i].Points);

        /// <summary>
        /// What each owned planet would give to a project with the stores returned by <paramref name="stores"/>.
        /// The screens use it for their estimates and the end of turn uses it to take the resources.
        /// </summary>
        public static List<Contribution> Plan(Planet[] planets, RuntimeState state, int index,
            Func<Planet, (int Food, int Materials, int Energy)> stores)
        {
            Megaproject project = MegaprojectRules.All[index];
            int[] paid = state.ProjectPaid[index];
            var owned = planets.Where(p => p.StatusFor(state.EmpireId) == PlanetStatus.Owned).Select(p => (Planet: p, Stores: stores(p))).ToList();

            var food = Share(owned.Select(o => (o.Planet, o.Stores.Food - MegaprojectRules.KEEP_FOOD)),
                Instalment(project.Food, paid[0], project.MinTurns));
            var materials = Share(owned.Select(o => (o.Planet, o.Stores.Materials - MegaprojectRules.KEEP_MATERIALS)),
                Instalment(project.Materials, paid[1], project.MinTurns));
            var energy = Share(owned.Select(o => (o.Planet, o.Stores.Energy - MegaprojectRules.KEEP_ENERGY)),
                Instalment(project.Energy, paid[2], project.MinTurns));

            return owned
                .Select(o => new Contribution(o.Planet, food.GetValueOrDefault(o.Planet),
                    materials.GetValueOrDefault(o.Planet), energy.GetValueOrDefault(o.Planet)))
                .Where(c => c.Food + c.Materials + c.Energy > 0)
                .ToList();
        }

        /// <summary>Most that a project takes of a resource in one turn.</summary>
        public static int Instalment(int cost, int paid, int minTurns) =>
            Math.Max(0, Math.Min((cost + minTurns - 1) / minTurns, cost - paid));

        // Splits an instalment among the planets, taking from the ones with most to spare first
        private static Dictionary<Planet, int> Share(IEnumerable<(Planet Planet, int Spare)> planets, int wanted)
        {
            var shares = new Dictionary<Planet, int>();
            foreach (var (planet, spare) in planets.OrderByDescending(p => p.Spare))
            {
                int amount = Math.Min(wanted, Math.Max(0, spare));
                if (amount == 0) break;

                shares[planet] = amount;
                wanted -= amount;
            }
            return shares;
        }

        /// <summary>Takes this turn's instalment of the active project from the planets.</summary>
        public static void ProcessTurn(GameSession session, List<string> summary)
        {
            RuntimeState state = session.State;
            int index = state.ActiveProject;
            if (index < 0 || index >= MegaprojectRules.All.Count || state.ProjectDone[index]) return;

            Megaproject project = MegaprojectRules.All[index];
            var plan = Plan(session.World.Planets, state, index, p => (p.Food, p.Mat, p.Energy));

            foreach (Contribution c in plan)
            {
                c.Planet.Food -= c.Food;
                c.Planet.Mat -= c.Materials;
                c.Planet.Energy -= c.Energy;
            }

            int[] paid = state.ProjectPaid[index];
            int food = plan.Sum(c => c.Food), materials = plan.Sum(c => c.Materials), energy = plan.Sum(c => c.Energy);
            paid[0] += food;
            paid[1] += materials;
            paid[2] += energy;

            if (paid[0] >= project.Food && paid[1] >= project.Materials && paid[2] >= project.Energy)
            {
                state.ProjectDone[index] = true;
                state.ActiveProject = -1;
                summary.Add($"Megaproject completed: {project.Name}! +{project.Points} points.");
            }
            else if (plan.Count == 0)
            {
                summary.Add($"{project.Name} is waiting: no planet has resources to spare.");
            }
            else
            {
                summary.Add($"{project.Name} ({PercentDone(state, index)}%): took {food} Food, {materials} Materials, {energy} Energy\n" +
                            $"from {string.Join(", ", plan.Select(c => c.Planet.Name))}.");
            }
        }
    }

    public readonly record struct Contribution(Planet Planet, int Food, int Materials, int Energy);
}
