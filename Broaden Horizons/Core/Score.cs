using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public enum GameResult
    {
        None,
        Victory,
        Defeat
    }

    public readonly record struct ScoreBreakdown(
        int OwnedPlanets,
        int ExploredPlanets,
        int Regions,
        int Improvements,
        int Technologies,
        int Population,
        int Megaprojects)
    {
        public int Total => OwnedPlanets + ExploredPlanets + Regions + Improvements + Technologies + Population + Megaprojects;

        public string Describe() =>
            $"Colonized planets: {OwnedPlanets}\n" +
            $"Explored planets: {ExploredPlanets}\n" +
            $"Explored regions: {Regions}\n" +
            $"Improvements: {Improvements}\n" +
            $"Technologies: {Technologies}\n" +
            $"Population: {Population}\n" +
            $"Megaprojects: {Megaprojects}";

        /// <summary>Scores what the empire has right now, so losing something also loses its points.</summary>
        public static ScoreBreakdown Calculate(Planet[] planets, IEnumerable<Tech> techs, RuntimeState state)
        {
            int owned = 0, explored = 0, regions = 0, improvements = 0, colonists = 0;

            foreach (Planet planet in planets)
            {
                if (planet == null) continue;

                if (planet.StatusFor(state.EmpireId) == PlanetStatus.Explored && planet.OwnerId == Planet.NoOwner)
                    explored += ScoreRules.EXPLORED_PLANET;
                if (planet.StatusFor(state.EmpireId) != PlanetStatus.Owned) continue;

                owned += ScoreRules.OWNED_PLANET;
                colonists += planet.Population;

                for (int region = 0; region <= Constants.MAX_PLANET_DIMENS; region++)
                {
                    if (region > 0 && planet.Habitat[region] >= 0)
                        regions += ScoreRules.EXPLORED_REGION;

                    if (planet.Improvements[region] < 0) continue;
                    improvements += ScoreRules.IMPROVEMENT;
                    if (planet.OccupiedByUnit[region] >= 0)
                        improvements += ScoreRules.STAFFED_IMPROVEMENT;
                }
            }

            int technologies = (techs ?? [])
                .Where(t => t.IsResearched)
                .Sum(t => (int)t.GridPosition.X * ScoreRules.TECH_PER_COLUMN);

            return new ScoreBreakdown(owned, explored, regions, improvements, technologies, colonists / ScoreRules.COLONISTS_PER_POINT,
                MegaprojectManager.Points(state));
        }
    }
}
