using System;
using SunkenWard.Core.Game;
using SunkenWard.Core.Review;
using SunkenWard.Core.World;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>
    /// Parses Sunken Ward launch arguments (<c>--seed</c>, <c>--scenario</c>, <c>--fixed-map</c>,
    /// <c>--map-size</c>) mirroring <c>SwingMain.createGameFromArgs</c>, while safely ignoring
    /// unrelated Unity Player / Editor command-line arguments.
    /// </summary>
    public static class LaunchArgsParser
    {
        /// <summary>
        /// Returns a configured <see cref="Game"/> if any Sunken Ward game-launch flag was supplied;
        /// returns <c>null</c> to start normally at the Main Menu.
        /// </summary>
        public static Game TryCreateGameFromArgs(string[] args, bool strictUnknownFlags = false)
        {
            if (args == null || args.Length == 0) return null;

            bool anyGameFlag = false;
            bool fixedMap = false;
            long? explicitSeed = null;
            DungeonSizePreset? forcedMapSize = null;
            string scenarioId = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg)) continue;

                if (arg == "--seed")
                {
                    if (i + 1 >= args.Length)
                    {
                        if (strictUnknownFlags) throw new ArgumentException("Missing value for --seed");
                        break;
                    }
                    explicitSeed = SeedCode.parse(args[++i]);
                    anyGameFlag = true;
                }
                else if (arg.StartsWith("--seed=", StringComparison.Ordinal))
                {
                    explicitSeed = SeedCode.parse(arg.Substring("--seed=".Length));
                    anyGameFlag = true;
                }
                else if (arg == "--scenario")
                {
                    if (i + 1 >= args.Length)
                    {
                        if (strictUnknownFlags) throw new ArgumentException("Missing value for --scenario");
                        break;
                    }
                    scenarioId = args[++i];
                    anyGameFlag = true;
                }
                else if (arg.StartsWith("--scenario=", StringComparison.Ordinal))
                {
                    scenarioId = arg.Substring("--scenario=".Length);
                    anyGameFlag = true;
                }
                else if (arg == "--fixed-map")
                {
                    fixedMap = true;
                    anyGameFlag = true;
                }
                else if (arg == "--map-size")
                {
                    if (i + 1 >= args.Length)
                    {
                        if (strictUnknownFlags) throw new ArgumentException("Missing value for --map-size");
                        break;
                    }
                    forcedMapSize = DungeonSizePresetExtensions.parse(args[++i]);
                    anyGameFlag = true;
                }
                else if (arg.StartsWith("--map-size=", StringComparison.Ordinal))
                {
                    forcedMapSize = DungeonSizePresetExtensions.parse(arg.Substring("--map-size=".Length));
                    anyGameFlag = true;
                }
                else if (arg == "--list-scenarios" || arg == "--help" || arg == "-h")
                {
                    if (strictUnknownFlags) return null;
                }
                else if (strictUnknownFlags)
                {
                    throw new ArgumentException("Unknown argument: " + arg);
                }
            }

            if (!anyGameFlag) return null;

            if (scenarioId != null)
            {
                return ReviewScenarios.createScenario(scenarioId, explicitSeed);
            }
            if (fixedMap)
            {
                return explicitSeed.HasValue
                    ? Game.createFixedMapFixture(explicitSeed.Value)
                    : Game.createFixedMapFixture();
            }
            DungeonGenerationConfig genConfig = forcedMapSize.HasValue
                ? DungeonGenerationConfig.forSizePreset(forcedMapSize.Value)
                : DungeonGenerationConfig.DEFAULT;
            if (explicitSeed.HasValue)
            {
                return Game.createSeededRun(explicitSeed.Value, genConfig, true);
            }
            return Game.createRandomRun(genConfig);
        }
    }
}
