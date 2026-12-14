#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS
using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.World;

namespace SunkenWard.Tests
{
    public sealed class CoreTestException : Exception
    {
        public CoreTestException(string message) : base(message) { }
    }

    public static class CoreTestAssert
    {
        private static int _passed;

        public static int ResetCount()
        {
            int prev = _passed;
            _passed = 0;
            return prev;
        }

        public static int PassedCount => _passed;

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new CoreTestException(message + " | expected=" + expected + ", actual=" + actual);
            _passed++;
        }

        public static void True(bool condition, string message)
        {
            if (!condition)
                throw new CoreTestException(message);
            _passed++;
        }

        public static void False(bool condition, string message)
        {
            if (condition)
                throw new CoreTestException(message);
            _passed++;
        }

        public static void NotNull(object value, string message)
        {
            if (value == null)
                throw new CoreTestException(message + " | expected non-null");
            _passed++;
        }

        public static void Null(object value, string message)
        {
            if (value != null)
                throw new CoreTestException(message + " | expected null, got " + value);
            _passed++;
        }

        public static void RunCommands(Game game, params string[] cmds)
        {
            foreach (var c in cmds) game.handleCommand(c);
        }
    }

    public static class CoreTestFixtures
    {
        public static readonly SkillRegistry SURGE = new SkillRegistry(
            new[] { SkillCatalog.SURGE }, Array.Empty<Skill>());

        public static Game SurgeFixture() => SurgeFixture(1L);
        public static Game SurgeFixture(long seed) => SurgeFixture(seed, RewardConfig.DEFAULT);
        public static Game SurgeFixture(long seed, RewardConfig config)
            => Game.createFixedMapFixture(seed, config, SURGE);
        public static Game SurgeFixture(long seed, RewardConfig config, SkillRegistry registry)
            => Game.createFixedMapFixture(seed, config, registry);
        public static Game SurgeFixture(long seed, RewardConfig config, SkillRegistry registry, EnemyAiConfig ai)
            => Game.createFixedMapFixture(seed, config, registry, ai);

        public static void Relocate(Player p, int x, int y, Direction facing)
        {
            p.setPosition(x, y);
            while (p.getDirection() != facing) p.turnRight();
        }
    }
}
#endif
