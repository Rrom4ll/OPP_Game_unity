using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Game
{
    internal sealed class AccessoryEffects
    {
        private readonly Player owner;
        private int third, spells, lastHit, lastCost, lastMove, moves, guarded, nextHeal;
        private int bell, dodge, anchorUntil, phase;
        private string attacker, previousSpell;
        private Enemy.Enemy previousTarget, fallen;
        private int fire, poison;
        private bool bossWarning;
        private readonly HashSet<string> incomingMarks = new HashSet<string>();

        internal AccessoryEffects(Player player) { owner = player; }

        private int power(Accessory.Kind kind)
        {
            Accessory a = owner.accessory(kind.slot());
            return a != null && a.kind() == kind ? a.power() : 0;
        }

        internal void changed(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.RING:
                    third = bell = 0; attacker = null;
                    break;
                case EquipmentSlot.HANDS:
                    previousTarget = null; previousSpell = null; guarded = 0;
                    break;
                case EquipmentSlot.FEET:
                    dodge = moves = lastMove = anchorUntil = 0; incomingMarks.Clear(); bossWarning = false;
                    break;
                case EquipmentSlot.NECK:
                    spells = 0; fallen = null;
                    break;
            }
        }

        internal void newFloor()
        {
            foreach (EquipmentSlot slot in EquipmentSlotExtensions.Values) changed(slot);
        }

        internal string progress(EquipmentSlot slot, int turn)
        {
            Accessory a = owner.accessory(slot);
            if (a == null) return "";
            return a.kind() switch
            {
                Accessory.Kind.BRIAR => third + "/3",
                Accessory.Kind.ECHO => spells + "/3",
                Accessory.Kind.BELL => bell == turn + 1 ? "Counter" : "",
                Accessory.Kind.CINDER => previousTarget != null && previousTarget.isAlive() && lastHit == turn
                    ? (previousTarget.burnLeft(turn) > 0 ? "Burn +" + a.power() : "Repeat +1")
                    : "",
                Accessory.Kind.PRISM => previousSpell != null && lastHit == turn ? "> " + lastCost + " Mana" : "",
                Accessory.Kind.SLIP => dodge == turn + 1 ? "Dodge +" + a.power() : "",
                Accessory.Kind.OATH => nextHeal > turn + 1 ? "CD " + (nextHeal - turn - 1) : (guarded == turn + 1 ? "Counter" : ""),
                Accessory.Kind.ANCHOR => anchorUntil > turn ? "Guard " + (anchorUntil - turn) : "",
                Accessory.Kind.ROOT => lastMove != turn || moves == 0 ? "" : (moves >= 2 ? "Root ready" : "1/2"),
                Accessory.Kind.VOW => owner.getHp() <= owner.getMaxHp() / 3 ? "Active" : "HP <= " + owner.getMaxHp() / 3,
                _ => ""
            };
        }

        internal void moving(DungeonMap map, int turn)
        {
            moves = lastMove == turn - 1 ? moves + 1 : 1;
            lastMove = turn;
            anchorUntil = 0;
            if (power(Accessory.Kind.SLIP) == 0) return;
            int x = owner.getX(), y = owner.getY();
            bossWarning = map.isChargeWarning(x, y) || map.isDragonWarning(x, y) || map.isTreantWarning(x, y);
            incomingMarks.Clear();
            foreach (var e in map.getEnemies())
            {
                if ((ReferenceEquals(e.getBehavior(), RoleBehavior.MAGE) || ReferenceEquals(e.getBehavior(), RoleBehavior.THORNSPITTER))
                    && e.getWindupProgress() >= 2 && e.getAimedX() == x && e.getAimedY() == y)
                {
                    incomingMarks.Add(e.getId());
                }
            }
        }

        internal void startPhase(int turn) { phase = turn; }

        internal int incoming(int damage, bool blocked)
        {
            if (blocked && power(Accessory.Kind.OATH) > 0) guarded = phase + 1;
            if (phase > 0 && power(Accessory.Kind.ANCHOR) > 0 && lastMove != phase)
            {
                if (anchorUntil >= phase)
                {
                    anchorUntil = 0;
                    return Math.Max(1, damage - power(Accessory.Kind.ANCHOR));
                }
                anchorUntil = phase + 2;
            }
            return damage;
        }

        internal void observe(EnemyTurnEvent e, Action<string> log)
        {
            if (e.damageToPlayer > 0 && power(Accessory.Kind.BELL) > 0)
            {
                bell = phase + 1;
                attacker = e.enemyId;
            }
            if (lastMove != phase || e.hitPlayer() || power(Accessory.Kind.SLIP) == 0 || dodge == phase + 1) return;
            bool avoided = e.kind switch
            {
                EnemyTurnEvent.Kind.WARDEN_BRAKE => bossWarning,
                EnemyTurnEvent.Kind.WARDEN_CRASH => bossWarning,
                EnemyTurnEvent.Kind.WARDEN_PILLAR => bossWarning,
                EnemyTurnEvent.Kind.DRAGON_BREATH => bossWarning,
                EnemyTurnEvent.Kind.TREANT_SWEEP => bossWarning,
                EnemyTurnEvent.Kind.TREANT_SLAM => bossWarning,
                EnemyTurnEvent.Kind.ALERTED => incomingMarks.Contains(e.enemyId),
                _ => false
            };
            if (avoided)
            {
                dodge = phase + 1;
                log("Slipstep  +" + power(Accessory.Kind.SLIP) + " next hit this turn.");
            }
        }

        internal bool firstHit(int turn) => lastHit != turn;

        internal int direct(Enemy.Enemy target, int turn, string spell, int cost, bool melee, Action<string> log)
        {
            if (lastHit == turn) return 0;
            bool consecutive = lastHit == turn - 1;
            int counter = bell == turn && target.getId() == attacker ? power(Accessory.Kind.BELL) : 0;
            int step = dodge == turn ? power(Accessory.Kind.SLIP) : 0;
            int vow = owner.getHp() <= owner.getMaxHp() / 3 ? power(Accessory.Kind.VOW) : 0;
            int grips = 0, prism = 0;
            if (power(Accessory.Kind.CINDER) > 0 && consecutive && ReferenceEquals(previousTarget, target))
            {
                if (target.burnLeft(turn - 1) > 0)
                {
                    target.extinguish();
                    grips = power(Accessory.Kind.CINDER);
                    log("Cinder Grips consumed Burn.");
                }
                else grips = 1;
            }
            if (melee && guarded == turn && nextHeal <= turn && power(Accessory.Kind.OATH) > 0)
            {
                int heal = owner.heal(power(Accessory.Kind.OATH));
                if (heal > 0)
                {
                    nextHeal = turn + 4;
                    log("Oath  +" + heal + " HP");
                }
            }
            if (spell != null)
            {
                if (consecutive && previousSpell != null && spell != previousSpell && cost > lastCost)
                    prism = power(Accessory.Kind.PRISM);
                if (power(Accessory.Kind.ECHO) > 0 && ++spells == 3)
                {
                    spells = 0;
                    int restored = owner.restoreMana(power(Accessory.Kind.ECHO));
                    if (restored > 0) log("Echo  +" + restored + " Mana");
                }
            }
            lastHit = turn;
            previousTarget = target;
            previousSpell = spell;
            lastCost = cost;
            int bonus = counter + step + vow + grips + prism;
            if (bonus == 0) return 0;
            int cap = 4;
            foreach (EquipmentSlot slot in EquipmentSlotExtensions.Values)
            {
                Accessory a = owner.accessory(slot);
                if (a != null) cap = Math.Max(cap, 4 + a.getRarity().ordinal());
            }
            int capped = Math.Min(cap, bonus);
            string source = bonus == counter ? "Bell Ring" : bonus == step ? "Slipstep" : bonus == vow ? "Last Vow"
                : bonus == grips ? "Cinder Grips" : bonus == prism ? "Prism Wraps" : "Gear combo";
            log(source + "  +" + capped + " damage");
            return capped;
        }

        internal void afterHit(Enemy.Enemy target, DungeonMap map, int turn, JavaRandom rng, Action<string> log)
        {
            bool poisonHit = power(Accessory.Kind.BRIAR) > 0 && ++third == 3;
            if (poisonHit) third = 0;
            if (!target.isAlive()) return;
            if (power(Accessory.Kind.EMBER) > 0 && rng.nextInt(100) < power(Accessory.Kind.EMBER))
            {
                target.burn(turn, 2);
                log("Ember  Burn 2 turns");
            }
            if (poisonHit)
            {
                target.poison(turn, power(Accessory.Kind.BRIAR));
                log("Briar  Poison " + power(Accessory.Kind.BRIAR) + " turns");
            }
            if (power(Accessory.Kind.ROOT) > 0 && moves >= 2 && lastMove == turn - 1 && !ReferenceEquals(target, map.getBoss()))
            {
                int p = power(Accessory.Kind.ROOT);
                target.rootUntil(turn + p - 1);
                log("Rootwalk  Rooted " + p + (p == 1 ? " turn" : " turns"));
            }
        }

        internal void defeated(Enemy.Enemy enemy, int turn)
        {
            if (fallen != null || power(Accessory.Kind.ASH) == 0) return;
            fallen = enemy;
            fire = enemy.burnLeft(turn);
            poison = enemy.poisonLeft(turn);
        }

        internal void spread(DungeonMap map, int turn, Action<Enemy.Enemy> onDeath, Action<string> log)
        {
            Enemy.Enemy source = fallen;
            if (source == null) return;
            Enemy.Enemy other = null;
            foreach (var e in map.getEnemies())
            {
                if (e.isAlive() && Math.Abs(e.getX() - source.getX()) + Math.Abs(e.getY() - source.getY()) == 1)
                {
                    if (other == null || string.CompareOrdinal(e.getId(), other.getId()) < 0) other = e;
                }
            }
            if (other != null)
            {
                if (fire > 0) other.burn(turn, fire);
                else if (poison > 0) other.poison(turn, poison);
                else if (other.takeDamage(power(Accessory.Kind.ASH)) > 0 && !other.isAlive()) onDeath(other);
                log("Ash Locket  " + (fire > 0 ? "Burn" : poison > 0 ? "Poison" : "Spark") + " on " + other.getName());
            }
            fallen = null;
        }
    }
}
