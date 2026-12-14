using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// View-only mutable presentation state consumed by <see cref="SceneRenderer"/>.
    /// Exact port of <c>dungeon.swing.render.Presentation</c>.
    /// </summary>
    public sealed class PresentationState
    {
        public double cameraX = 3.5, cameraY = 21.5;
        public double cameraAngle = -Math.PI / 2.0; // NORTH; EAST=0, SOUTH=PI/2, WEST=PI
        public double timeSeconds = 0.0;
        public double walkBob = 0.0; // 0..1, visual step progress
        public double swordSwing = -1.0; // -1 idle, 0..1 swing/strike progress
        public double playerHurt = 0.0; // 0..1 intensity

        /// <summary>Active transient enemy visuals keyed by stable Enemy ID (preserving insertion order via ordered list + dict).</summary>
        public readonly Dictionary<string, EnemyVisual> enemyVisuals = new Dictionary<string, EnemyVisual>();
        public EnemyVisual combatEnemy = null;
        public ChestBurstVisual chestBurst = null;
        public DragonBreathVisual dragonBreath = null;
        public ProjectileShot projectile = null;
        public double projectileProgress;
        public double gunKick;
        public string floatingText = null;
        public SwColor floatingColor = SwColor.Red;
        public double floatingAge = 0.0;
        public int floatingWorldX = -1, floatingWorldY = -1;

        public sealed class EnemyVisual
        {
            public readonly string id;
            public double x, y;
            public int hp, maxHp;
            public string name;
            public double opacity = 1.0, recoil = 0.0, lunge = 0.0;
            public bool windingUp;
            public bool alerted;
            public bool guard;
            public bool elite;
            public bool dormant;

            public EnemyVisual(int x, int y, string name, int hp, int maxHp)
                : this(null, x, y, name, hp, maxHp, false, false, false, false, false)
            {
            }

            public EnemyVisual(string id, double x, double y, string name, int hp, int maxHp,
                bool windingUp, bool alerted, bool guard)
                : this(id, x, y, name, hp, maxHp, windingUp, alerted, guard, false, false)
            {
            }

            public EnemyVisual(string id, double x, double y, string name, int hp, int maxHp,
                bool windingUp, bool alerted, bool guard, bool elite)
                : this(id, x, y, name, hp, maxHp, windingUp, alerted, guard, elite, false)
            {
            }

            public EnemyVisual(string id, double x, double y, string name, int hp, int maxHp,
                bool windingUp, bool alerted, bool guard, bool elite, bool dormant)
            {
                this.id = id;
                this.x = x;
                this.y = y;
                this.name = name;
                this.hp = hp;
                this.maxHp = maxHp;
                this.windingUp = windingUp;
                this.alerted = alerted;
                this.guard = guard;
                this.elite = elite;
                this.dormant = dormant;
            }
        }

        public sealed class DragonBreathVisual
        {
            public readonly int originX, originY;
            public readonly int targetX, targetY;
            public double progress = 0.0;

            public DragonBreathVisual(int originX, int originY, int targetX, int targetY)
            {
                this.originX = originX;
                this.originY = originY;
                this.targetX = targetX;
                this.targetY = targetY;
            }
        }

        public sealed class ChestBurstVisual
        {
            public readonly int x;
            public readonly int y;
            public readonly ChestType chestType;
            public double progress = 0.0;

            public ChestBurstVisual(int x, int y, ChestType chestType)
            {
                this.x = x;
                this.y = y;
                this.chestType = chestType;
            }
        }
    }
}
