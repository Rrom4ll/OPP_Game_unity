using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Core.Skill;
using Cue = SunkenWard.Presentation.Audio.SoundManager.Cue;

namespace SunkenWard.Presentation.Audio
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.audio.ActionSoundPolicy</c>.
    /// Maps a typed <see cref="ActionOutcome"/> to immediate, impact, and completion sound cues.
    /// </summary>
    public static class ActionSoundPolicy
    {
        public static IReadOnlyList<Cue> cuesFor(ActionOutcome o)
        {
            if (o == null)
            {
                return System.Array.Empty<Cue>();
            }
            var cues = new List<Cue>(3);
            if (o.skillActivated)
            {
                cues.Add(skillCue(o.usedSkill));
            }
            else
            {
                switch (o.type)
                {
                    case ActionOutcome.Type.MOVED:
                    case ActionOutcome.Type.FLOOR_DESCENDED:
                        cues.Add(Cue.STEP);
                        break;
                    case ActionOutcome.Type.PROJECTILE:
                        cues.Add(projectileCue(o));
                        break;
                    case ActionOutcome.Type.RELOAD:
                        cues.Add(Cue.RELOAD);
                        break;
                    case ActionOutcome.Type.TURNED_LEFT:
                    case ActionOutcome.Type.TURNED_RIGHT:
                    case ActionOutcome.Type.BUMPED_WALL:
                    case ActionOutcome.Type.DOOR_LOCKED:
                    case ActionOutcome.Type.RISK_PROMPT_OPENED:
                    case ActionOutcome.Type.RISK_DECLINED:
                    case ActionOutcome.Type.REWARD_ACTION:
                    case ActionOutcome.Type.SKILL_ACTION:
                        cues.Add(Cue.UI_CLICK);
                        break;
                    case ActionOutcome.Type.DOOR_UNLOCKED:
                        cues.Add(Cue.DOOR);
                        break;
                    case ActionOutcome.Type.CHEST_OPENED:
                        cues.Add(Cue.CHEST_OPEN);
                        break;
                    case ActionOutcome.Type.COMBAT:
                        if (o.armedStrike) cues.Add(Cue.SWORD);
                        break;
                    case ActionOutcome.Type.INVENTORY_ACTION:
                        addInventoryCues(o, cues);
                        break;
                }
            }
            if (o.tradeAction == ActionOutcome.TradeAction.BUY) cues.Add(Cue.BUY);
            if (o.tradeAction == ActionOutcome.TradeAction.SELL) cues.Add(Cue.SELL);
            if (o.type != ActionOutcome.Type.COMBAT && o.dragonDamageDealt > 0)
            {
                cues.Add(Cue.DRAGON_HURT);
            }
            if (o.type != ActionOutcome.Type.COMBAT && o.afterLevel > o.beforeLevel)
            {
                cues.Add(Cue.LEVEL_UP);
            }
            // Poison/environmental loss with no enemy strike beat. Curse payment is not a hit.
            if (o.afterHp < o.beforeHp && o.totalEnemyDamageTaken == 0 && o.curseHpPaid == 0)
            {
                cues.Add(Cue.PLAYER_HURT);
            }
            return cues;
        }

        private static Cue projectileCue(ActionOutcome o)
        {
            Firearm.Model? model = o.projectileShot.firearm;
            if (model.HasValue)
            {
                return model.Value == Firearm.Model.REVOLVER ? Cue.REVOLVER : Cue.RIFLE;
            }
            return o.projectileShot.family switch
            {
                Ammunition.Family.ARROW => Cue.BOW,
                Ammunition.Family.BOLT => Cue.CROSSBOW,
                _ => Cue.DART
            };
        }

        private static Cue skillCue(Skill skill)
        {
            if (!(skill is TacticalSkill tactical)) return Cue.SURGE;
            return tactical.getEffect() switch
            {
                TacticalSkill.Effect.CLEAVE => Cue.CLEAVE,
                TacticalSkill.Effect.SHOCKWAVE => Cue.CLEAVE,
                TacticalSkill.Effect.SPORE_CLOUD => Cue.CLEAVE,
                TacticalSkill.Effect.BRACE => Cue.BRACE,
                TacticalSkill.Effect.FROST_BIND => Cue.FROST_BIND,
                TacticalSkill.Effect.PINNING_SHOT => Cue.FROST_BIND,
                TacticalSkill.Effect.GRAPPLING_VINE => Cue.FROST_BIND,
                TacticalSkill.Effect.FIRE_BOLT => Cue.FIRE_BOLT,
                TacticalSkill.Effect.LIFE_DRAIN => Cue.LIFE_DRAIN,
                _ => Cue.SURGE
            };
        }

        public static IReadOnlyList<Cue> impactCuesFor(ActionOutcome o)
        {
            if (o == null || o.type != ActionOutcome.Type.COMBAT || o.enemyDamageDealt <= 0)
            {
                return System.Array.Empty<Cue>();
            }
            if (o.enemyIsDragon) return new[] { Cue.DRAGON_HURT };
            return o.dragonDamageDealt > 0 ? new[] { Cue.ENEMY_HIT, Cue.DRAGON_HURT } : new[] { Cue.ENEMY_HIT };
        }

        public static IReadOnlyList<Cue> completionCuesFor(ActionOutcome o)
        {
            return o != null && o.type == ActionOutcome.Type.COMBAT && !o.enemyDefeated && o.afterLevel > o.beforeLevel
                ? new[] { Cue.LEVEL_UP }
                : System.Array.Empty<Cue>();
        }

        private static void addInventoryCues(ActionOutcome o, List<Cue> cues)
        {
            if (o.weaponChanged || o.armorChanged || o.usedItem is Accessory)
            {
                cues.Add(o.unequipped ? Cue.UI_UNEQUIP : Cue.UI_EQUIP);
                return;
            }
            cues.Add(Cue.UI_CLICK);
            if (!o.itemConsumed)
            {
                return;
            }
            if (o.usedItem is Potion || o.usedItem is ManaPotion || o.usedItem is Antidote)
            {
                cues.Add(Cue.POTION);
            }
            else if (o.usedItem is Bomb)
            {
                cues.Add(Cue.SURGE);
                if (o.dragonDamageDealt == 0) cues.Add(Cue.ENEMY_HIT);
            }
        }
    }
}
