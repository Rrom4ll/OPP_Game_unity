namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Sprite selection and variant palette mapping from <c>dungeon.swing.render.RoleAsciiArt</c>,
    /// kept in a separate file so Codex-owned <see cref="RoleAsciiArt"/> remains untouched.
    /// </summary>
    internal static class RoleAsciiArtSelector
    {
        public static AsciiArt.Sprite select(string name, AsciiArt.Sprite fallback)
        {
            if (name == null) return fallback;
            if (name == "Hollow Treant") return RoleAsciiArt.HOLLOW_TREANT;
            if (name == "Bramble Hound") return RoleAsciiArt.BRAMBLE_HOUND;
            if (name.Contains("Bark Sentinel") || name == "Bark Gatekeeper") return RoleAsciiArt.BARK_SENTINEL;
            if (name.EndsWith("Thornspitter")) return RoleAsciiArt.THORNSPITTER;
            if (name.Contains("Archer")) return RoleAsciiArt.ARCHER;
            if (name.Contains("Mage")) return RoleAsciiArt.MAGE;
            if (name.Contains("Brute")) return RoleAsciiArt.BRUTE;
            if (name.Contains("Warden")) return RoleAsciiArt.WARDEN;
            if (name == "Dragon") return RoleAsciiArt.DRAGON;
            if (name.Contains("Crawler")) return RoleAsciiArt.VENOM;
            return fallback;
        }

        public static string variant(string name, bool elite)
        {
            if (name == "Dragon") return "dragon";
            if (name == "Gate Warden") return "warden";
            if (name != null && name.Contains("Archer") && !elite) return "goblin_archer";
            if (name == "Hollow Treant") return "bark_sentinel";
            if (name == "Bramble Hound") return "bramble_hound";
            if (name != null && (name.Contains("Bark Sentinel") || name == "Bark Gatekeeper")) return "bark_sentinel";
            if (name != null && name.EndsWith("Thornspitter")) return "thornspitter";
            return name != null && name.Contains("Mage") ? "mage"
                : name != null && name.Contains("Crawler") ? "venom"
                : elite ? "goblin_elite" : "goblin";
        }
    }
}
