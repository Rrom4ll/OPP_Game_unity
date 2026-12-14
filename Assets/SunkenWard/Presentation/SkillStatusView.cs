using SunkenWard.Core.Game;
using SunkenWard.Core.Skill;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation
{
    /// <summary>Read-only skill status helper for the GUI. Exact port of <c>dungeon.swing.SkillStatusView</c>.</summary>
    public static class SkillStatusView
    {
        public enum State
        {
            READY,
            ACTIVE,
            COOLDOWN,
            NO_MANA,
            NO_TARGET,
            UNEQUIPPED,
            BLOCKED
        }

        public readonly struct Status
        {
            public readonly State state;
            public readonly string text;

            public Status(State state, string text)
            {
                this.state = state;
                this.text = text;
            }

            public bool usable() => state == State.READY;
        }

        public static SwColor color(Status status)
        {
            return status.state switch
            {
                State.READY => UiTheme.ACCENT_GREEN,
                State.ACTIVE => UiTheme.ACCENT_CYAN,
                State.COOLDOWN => UiTheme.ACCENT_GOLD,
                State.NO_MANA => UiTheme.ACCENT_RED,
                _ => UiTheme.TEXT_MUTED
            };
        }

        public static int key(Player player, Skill skill)
        {
            if (player == null || skill == null) return 0;
            return player.getEquippedSkillSlot(skill) + 1;
        }

        public static Status status(Game game, Skill skill)
        {
            Player player = game.getPlayer();
            if (key(player, skill) == 0)
            {
                return new Status(State.UNEQUIPPED, "Not equipped");
            }
            if (!player.isAlive() || game.isGameOver())
            {
                return new Status(State.BLOCKED, "Unavailable");
            }

            TacticalSkill tactical = skill as TacticalSkill;
            bool isBrace = tactical != null && tactical.getEffect() == TacticalSkill.Effect.BRACE;
            PendingSkillEffect pending = player.getPendingSkillEffect();
            bool samePending = pending != null && pending.getSkill().getId() == skill.getId();

            if (samePending || (isBrace && player.getBracePower() > 0))
            {
                return new Status(State.ACTIVE, "Active");
            }
            if (pending != null && tactical == null)
            {
                return new Status(State.BLOCKED, "Buff active");
            }

            int cooldown = player.getSkillCooldown(skill, game.getWorldTurn());
            if (cooldown > 0)
            {
                return new Status(State.COOLDOWN, "CD " + cooldown);
            }
            if (player.getMana() < player.getSkillManaCost(skill))
            {
                return new Status(State.NO_MANA, "No mana");
            }
            if (tactical != null && !isBrace && !game.hasTacticalTarget(tactical))
            {
                return new Status(State.NO_TARGET, "No target");
            }
            return new Status(State.READY, "Ready");
        }
    }
}
