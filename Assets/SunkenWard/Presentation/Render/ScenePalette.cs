using System;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.render.ScenePalette</c>.
    /// </summary>
    internal static class ScenePalette
    {
        public const int BG_RGB = 0x07080C;
        public static readonly SwColor BG_COLOR = new SwColor(BG_RGB);

        // Semantic UI/effect colors
        public static readonly SwColor HP_RED = new SwColor(0xE2, 0x42, 0x46);
        public static readonly SwColor HP_TRACK = new SwColor(0x28, 0x13, 0x18);
        public static readonly SwColor HP_BORDER = new SwColor(0x7C, 0x67, 0x6B);
        public static readonly SwColor WINDUP_BORDER = new SwColor(0xFF, 0x7A, 0x36);
        public static readonly SwColor WINDUP_BADGE_BG = new SwColor(0x46, 0x16, 0x10, 232);
        public static readonly SwColor WINDUP_TEXT = new SwColor(0xFF, 0xD0, 0x68);
        public static readonly SwColor GUARD_TEXT = new SwColor(0xB8, 0xCE, 0xE8);
        public static readonly SwColor ELITE_BORDER = new SwColor(0xF8, 0xC6, 0x4A);
        public static readonly SwColor ELITE_TEXT = new SwColor(0xFF, 0xD8, 0x6E);
        public static readonly SwColor LABEL_BG = new SwColor(10, 11, 17, 212);
        public static readonly SwColor LABEL_TEXT = new SwColor(0xF2, 0xEC, 0xE1);
        public static readonly SwColor LABEL_SUBTEXT = new SwColor(0xCC, 0xC4, 0xB8);
        public static readonly SwColor HURT_VIGNETTE = new SwColor(0xC8, 0x22, 0x28);

        public const int DEPTH_LEVELS = 16;

        public static readonly int[] WALL_NS_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_NS_FACE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_NS_DIM = new int[DEPTH_LEVELS];

        public static readonly int[] WALL_EW_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_EW_FACE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_EW_DIM = new int[DEPTH_LEVELS];

        public static readonly int[] WALL_CORNER = new int[DEPTH_LEVELS];

        public static readonly int[] WALL_TORCH_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_TORCH_FACE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_TORCH_DIM = new int[DEPTH_LEVELS];

        public static readonly int[] GROVE_BARK = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_BARK_LIGHT = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_LEAF = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_LEAF_LIGHT = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_GROUND = new int[DEPTH_LEVELS];

        public static readonly int[] WALL_NS_PLANE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_EW_PLANE = new int[DEPTH_LEVELS];
        public static readonly int[] WALL_TORCH_PLANE = new int[DEPTH_LEVELS];
        public static readonly int[] FLOOR_PLANE = new int[DEPTH_LEVELS];
        public static readonly int[] FLOOR_JOINT = new int[DEPTH_LEVELS];
        public static readonly int[] CEIL_PLANE = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_CANOPY = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_WALL = new int[DEPTH_LEVELS];
        public static readonly int[] GROVE_WOOD = new int[DEPTH_LEVELS];

        public static readonly int[] FLOOR_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] FLOOR_FILL = new int[DEPTH_LEVELS];
        public static readonly int[] LAVA_BG = new int[DEPTH_LEVELS];
        public static readonly int[] LAVA_CRUST = new int[DEPTH_LEVELS];
        public static readonly int[] LAVA_RIFT = new int[DEPTH_LEVELS];
        public static readonly int[] FIRE_WARNING_BG = new int[DEPTH_LEVELS];
        public static readonly int[] FIRE_WARNING_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] CEIL_EDGE = new int[DEPTH_LEVELS];
        public static readonly int[] CEIL_FILL = new int[DEPTH_LEVELS];

        public static readonly int[] DOOR_FRAME = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_COPPER_WOOD = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_COPPER_TRIM = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_COPPER_LOCK = new int[DEPTH_LEVELS];

        public static readonly int[] DOOR_SILVER_WOOD = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_SILVER_TRIM = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_SILVER_LOCK = new int[DEPTH_LEVELS];

        public static readonly int[] DOOR_IRON_WOOD = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_IRON_TRIM = new int[DEPTH_LEVELS];
        public static readonly int[] DOOR_IRON_LOCK = new int[DEPTH_LEVELS];

        public const int TORCH_CORE = 0xFFF4B8;
        public const int TORCH_MID = 0xFAA83E;
        public const int TORCH_OUTER = 0xD46228;
        public const int TORCH_IRON = 0x76727C;

        static ScenePalette()
        {
            int fogR = 20, fogG = 24, fogB = 40;
            int darkR = 11, darkG = 13, darkB = 22;

            for (int i = 0; i < DEPTH_LEVELS; i++)
            {
                double t = i / (double)(DEPTH_LEVELS - 1);
                double coolT = Math.Pow(t, 0.72);
                double fadeT = Math.Pow(t, 1.12);

                WALL_NS_EDGE[i] = blendDepth(204, 194, 178, 86, 94, 124, darkR, darkG, darkB, coolT, fadeT);
                WALL_NS_FACE[i] = blendDepth(152, 144, 134, 62, 68, 94, darkR, darkG, darkB, coolT, fadeT);
                WALL_NS_DIM[i] = blendDepth(104, 99, 96, 42, 47, 68, darkR, darkG, darkB, coolT, fadeT);

                WALL_EW_EDGE[i] = blendDepth(164, 158, 152, 68, 75, 102, darkR, darkG, darkB, coolT, fadeT);
                WALL_EW_FACE[i] = blendDepth(118, 114, 112, 48, 54, 78, darkR, darkG, darkB, coolT, fadeT);
                WALL_EW_DIM[i] = blendDepth(78, 76, 82, 32, 36, 54, darkR, darkG, darkB, coolT, fadeT);

                WALL_CORNER[i] = blendDepth(224, 214, 198, 98, 108, 140, fogR, fogG, fogB, coolT, fadeT);

                WALL_TORCH_EDGE[i] = blendDepth(244, 194, 124, 128, 92, 72, darkR, darkG, darkB, coolT, fadeT);
                WALL_TORCH_FACE[i] = blendDepth(194, 142, 88, 90, 66, 58, darkR, darkG, darkB, coolT, fadeT);
                WALL_TORCH_DIM[i] = blendDepth(132, 94, 64, 58, 44, 46, darkR, darkG, darkB, coolT, fadeT);

                WALL_NS_PLANE[i] = lerpRgb(0x302B2C, BG_RGB, fadeT);
                WALL_EW_PLANE[i] = lerpRgb(0x232831, BG_RGB, fadeT);
                WALL_TORCH_PLANE[i] = lerpRgb(0x402C22, BG_RGB, fadeT);
                FLOOR_PLANE[i] = lerpRgb(0x272B34, BG_RGB, fadeT);
                FLOOR_JOINT[i] = lerpRgb(0x161921, BG_RGB, fadeT);
                CEIL_PLANE[i] = lerpRgb(0x11141E, BG_RGB, fadeT);
                GROVE_CANOPY[i] = lerpRgb(0x131D17, BG_RGB, fadeT);
                GROVE_WALL[i] = lerpRgb(0x21291D, BG_RGB, fadeT);
                GROVE_WOOD[i] = lerpRgb(0x392A20, BG_RGB, fadeT);

                GROVE_BARK[i] = lerpRgb(0x79553B, 0x1B2624, fadeT);
                GROVE_BARK_LIGHT[i] = lerpRgb(0xB58757, 0x373F31, fadeT);
                GROVE_LEAF[i] = lerpRgb(0x42693D, 0x102525, fadeT);
                GROVE_LEAF_LIGHT[i] = lerpRgb(0x83A655, 0x20473F, fadeT);
                GROVE_GROUND[i] = lerpRgb(0x24241A, BG_RGB, fadeT);

                FLOOR_EDGE[i] = blendDepth(116, 110, 104, 48, 53, 76, darkR, darkG, darkB, coolT, fadeT);
                FLOOR_FILL[i] = blendDepth(74, 71, 74, 30, 34, 50, darkR, darkG, darkB, coolT, fadeT);
                LAVA_BG[i] = lerpRgb(0x541217, 0x260C13, fadeT);
                LAVA_CRUST[i] = lerpRgb(0xC43F36, 0x70202C, fadeT);
                LAVA_RIFT[i] = lerpRgb(0xFF875F, 0xB73837, fadeT);
                FIRE_WARNING_BG[i] = lerpRgb(0x3D2812, 0x1F1410, fadeT);
                FIRE_WARNING_EDGE[i] = lerpRgb(0xFFD271, 0xAB7542, fadeT);

                CEIL_EDGE[i] = blendDepth(92, 90, 100, 38, 43, 64, darkR, darkG, darkB, coolT, fadeT);
                CEIL_FILL[i] = blendDepth(54, 54, 66, 22, 26, 42, darkR, darkG, darkB, coolT, fadeT);

                DOOR_FRAME[i] = blendDepth(192, 182, 168, 78, 86, 112, fogR, fogG, fogB, coolT, fadeT);

                DOOR_COPPER_WOOD[i] = blendDepth(148, 96, 62, 58, 44, 48, darkR, darkG, darkB, coolT, fadeT);
                DOOR_COPPER_TRIM[i] = blendDepth(228, 148, 82, 108, 72, 58, darkR, darkG, darkB, coolT, fadeT);
                DOOR_COPPER_LOCK[i] = blendDepth(255, 210, 114, 142, 112, 76, fogR, fogG, fogB, coolT, fadeT);

                DOOR_SILVER_WOOD[i] = blendDepth(104, 112, 128, 46, 52, 72, darkR, darkG, darkB, coolT, fadeT);
                DOOR_SILVER_TRIM[i] = blendDepth(210, 224, 240, 92, 106, 132, darkR, darkG, darkB, coolT, fadeT);
                DOOR_SILVER_LOCK[i] = blendDepth(242, 250, 255, 128, 150, 174, fogR, fogG, fogB, coolT, fadeT);

                DOOR_IRON_WOOD[i] = blendDepth(92, 92, 100, 40, 44, 60, darkR, darkG, darkB, coolT, fadeT);
                DOOR_IRON_TRIM[i] = blendDepth(172, 180, 194, 74, 82, 102, darkR, darkG, darkB, coolT, fadeT);
                DOOR_IRON_LOCK[i] = blendDepth(244, 206, 118, 124, 104, 74, fogR, fogG, fogB, coolT, fadeT);
            }
        }

        public static int depthIndex(double dist, double maxDist)
        {
            if (dist <= 0.45) return 0;
            double norm = (dist - 0.45) / (maxDist - 0.45);
            if (norm >= 1.0) return DEPTH_LEVELS - 1;
            return Math.Min(DEPTH_LEVELS - 1, Math.Max(0, (int)(norm * (DEPTH_LEVELS - 1) + 0.5)));
        }

        public static int spriteColor(char mask, string variant, double dist, double hitFlash, double opacity, double shimmer)
        {
            return shadeSprite(spriteMaterial(mask, variant), mask, dist, hitFlash, opacity, shimmer, false);
        }

        private static int spriteMaterial(char mask, string variant)
        {
            int @base;
            if (variant.StartsWith("item:", StringComparison.Ordinal))
            {
                string id = variant.Substring(5);
                @base = swordBaseColor(mask);
                if (mask == 'K') @base = 0x090B10;
                else if (id.StartsWith("charm_", StringComparison.Ordinal) && (mask == 'H' || mask == 'L'))
                {
                    @base = id switch
                    {
                        "charm_ember" => 0xFF8950,
                        "charm_cinder" => 0xFF8950,
                        "charm_ash" => 0xFF8950,
                        "charm_briar" => 0x87DA8B,
                        "charm_root" => 0x87DA8B,
                        "charm_echo" => 0xCEA2FF,
                        "charm_prism" => 0xCEA2FF,
                        "charm_vow" => 0xFF6875,
                        "charm_anchor" => 0x78E3F1,
                        "charm_slip" => 0x78E3F1,
                        _ => 0xFFD978
                    };
                }
                else if (mask == 'W') @base = 0xBB8559;
                else if (id == "equip_cloth") @base = mask == 'G' ? 0xDAB76D : 0xB79DD0;
                else if (id == "equip_leather_armor") @base = mask == 'G' ? 0xDDB26C : mask == 'O' ? 0xDBB38A : 0xA8784E;
                else if (id == "equip_staff") @base = mask == 'H' ? 0xB6F1FF : mask == 'G' ? 0xE8B85C : 0xA27EC8;
                else if (id.StartsWith("key_", StringComparison.Ordinal))
                {
                    @base = keyBaseColor(mask,
                        id.EndsWith("copper") ? 0xE6984C : id.EndsWith("silver") ? 0xD0E2F4 : 0xAEBACE,
                        id.EndsWith("iron") ? 0xD9B873 : 0xF7E3B2, 0x778599);
                }
                else if (mask == 'R') @base = id == "potion_healing" ? 0xEF5261 : id == "antidote" ? 0x77D98C : 0x6CBDF4;
                else if (id == "bomb") @base = mask == 'H' ? 0xFFD479 : mask == 'G' ? 0xB7976B : 0x9CA9BC;
            }
            else
            {
                @base = variant switch
                {
                    "goblin" => goblinBaseColor(mask),
                    "goblin_archer" => mask == 'W' ? 0xE4A568 : goblinBaseColor(mask),
                    "goblin_elite" => goblinEliteBaseColor(mask),
                    "mage" => mask == 'K' ? 0x0A0D13 : mask == 'E' ? 0xF6C5FF : mask == 'M' ? 0xBC96DA : mask == 'S' ? 0x56416D : 0xAF86CC,
                    "venom" => mask == 'K' ? 0x0A0D13 : mask == 'E' ? 0xF6E273 : mask == 'S' ? 0x425C32 : 0xA2BC69,
                    "bramble_hound" => mask == 'K' ? BG_RGB : mask == 'E' ? 0xFFD090 : mask == 'M' ? 0xA48764 : mask == 'S' ? 0x856F49 : 0xD0AE78,
                    "bark_sentinel" => mask == 'K' ? BG_RGB : mask == 'E' ? 0xAAF9CC : mask == 'M' ? 0xA27551 : mask == 'S' ? 0x715F3D : 0x8DAE72,
                    "thornspitter" => mask == 'K' ? BG_RGB : mask == 'E' ? 0xF4BBC3 : mask == 'M' ? 0x83BC75 : mask == 'S' ? 0x566139 : 0xDA8BA7,
                    "warden" => mask switch { 'E' => 0xFFBE75, 'M' => 0xB7BDCC, 'S' => 0x7F8599, _ => 0xE5D8C2 },
                    "dragon" => dragonBaseColor(mask),
                    "key_copper" => keyBaseColor(mask, 0xE6984C, 0xFFD98A, 0x995B2B),
                    "key_silver" => keyBaseColor(mask, 0xD0E2F4, 0xF7FBFF, 0x7A8EA8),
                    "key_iron" => keyBaseColor(mask, 0xAEBACE, 0xF7D174, 0x646E80),
                    "potion" => potionBaseColor(mask),
                    "mana_potion" => mask == 'R' ? 0xF3F6FF : mask == 'S' ? 0x8B9CAF : mask == 'G' ? 0xFFFFFF : potionBaseColor(mask),
                    "armor" => armorBaseColor(mask),
                    "sword_item" => swordBaseColor(mask),
                    "fusion" => mask == 'G' ? 0x5AE5DB : mask == 'E' ? 0xD5FEFF : 0x8295AD,
                    "merchant" => mask == 'G' ? 0xF2BF65 : mask == 'E' ? 0xE8F2FF : 0xA19AB1,
                    "stairs" => stairsBaseColor(mask),
                    "chest_closed" => chestClosedBaseColor(mask),
                    "chest_cursed_closed" => chestCursedClosedBaseColor(mask),
                    "chest_elite_closed" => chestEliteClosedBaseColor(mask),
                    "chest_rootbound_closed" => mask == 'K' ? BG_RGB : lerpRgb(chestEliteClosedBaseColor(mask), 0x86D098, 0.40),
                    "chest_empty" => chestEmptyBaseColor(mask),
                    "chest_burst_red" => chestBurstBaseColor(mask, 0xFF4848, 0xFFA080),
                    "chest_burst_green" => chestBurstBaseColor(mask, 0x48E27A, 0xAEFFBE),
                    "chest_burst_blue" => chestBurstBaseColor(mask, 0x52B4FF, 0xBCE4FF),
                    "weapon_fg" => swordBaseColor(mask),
                    "unarmed_fg" => unarmedBaseColor(mask),
                    _ => 0xD4CFC6
                };
            }
            return @base;
        }

        public static int enemyColor(char mask, string variant, double distance, double flash, double shimmer)
        {
            int color = spriteMaterial(mask, variant);
            return shadeSprite(color, mask, distance, flash, 1.0, shimmer, true);
        }

        public static int enemySurface(char mask, string variant, double distance)
        {
            int material = spriteMaterial(mask, variant);
            double light = mask switch
            {
                'K' => 0.0,
                'E' => 0.0,
                'H' => 0.0,
                'O' => 0.20,
                'T' => 0.20,
                'M' => 0.33,
                'G' => 0.33,
                _ => 0.26
            };
            int surface = lerpRgb(0x10141D, material, light);
            double fog = Math.Max(0.0, Math.Min(0.65, (distance - 0.4) / 12.0));
            return quantizeRgb(lerpRgb(surface, BG_RGB, fog));
        }

        private static int shadeSprite(int @base, char mask, double dist, double hitFlash,
            double opacity, double shimmer, bool enemy)
        {
            if (shimmer > 0.0 && (mask == 'H' || mask == 'G'))
                @base = lerpRgb(@base, 0xFFF9DC, shimmer * 0.45);
            if (dist > 0.4)
            {
                double t = Math.Min(1.0, (dist - 0.4) / 8.8);
                double fogWeight = mask == 'E' || mask == 'H' ? 0.35 : enemy ? 0.42 : 0.65;
                @base = lerpRgb(@base, 0x161B2B, t * fogWeight);
            }
            if (hitFlash > 0.01)
            {
                int flashTarget = (mask == 'O' || mask == 'H' || mask == 'T') ? 0xFFF2EE : 0xF04A4A;
                @base = lerpRgb(@base, flashTarget, Math.Min(0.82, hitFlash));
            }
            if (opacity < 0.999)
                @base = lerpRgb(BG_RGB, @base, Math.Max(0.0, Math.Min(1.0, opacity)));
            return quantizeRgb(@base);
        }

        private static int goblinBaseColor(char mask) => mask switch
        {
            'O' => 0xDCD8C4, 'B' => 0x95AD86, 'S' => 0x63765C, 'L' => 0x9E7856,
            'E' => 0xFFB268, 'T' => 0xF0E9D6, 'M' => 0xCED8E4, 'H' => 0xFFF2C8,
            'W' => 0xA8784C, 'G' => 0xE8B454, _ => 0x98A88D
        };

        private static int goblinEliteBaseColor(char mask) => mask switch
        {
            'O' => 0xF0DFB8, 'B' => 0xA88A6A, 'S' => 0x6E4C3E, 'L' => 0x8E3430,
            'E' => 0xFFD43B, 'T' => 0xF7EFE0, 'M' => 0xE4D8C0, 'H' => 0xFFF8D8,
            'W' => 0x7A4834, 'G' => 0xFFCC44, _ => 0xA88A6A
        };

        private static int dragonBaseColor(char mask) => mask switch
        {
            'E' => 0xFFEFA1, 'M' => 0xEB7063, 'S' => 0xAD505A, _ => 0xFFC3A7
        };

        private static int keyBaseColor(char mask, int mainCol, int glintCol, int shadeCol) => mask switch
        {
            'H' => glintCol, 'G' => mainCol, 'O' => lerpRgb(mainCol, glintCol, 0.50), 'S' => shadeCol, _ => mainCol
        };

        private static int potionBaseColor(char mask) => mask switch
        {
            'W' => 0xBD8754, 'O' => 0xC6D4E4, 'H' => 0xF7FBFF, 'R' => 0xF0444C,
            'S' => 0xA42430, 'G' => 0xFF9882, _ => 0xC6D4E4
        };

        private static int armorBaseColor(char mask) => mask switch
        {
            'O' => 0xD8AE82, 'B' => 0xA8784E, 'S' => 0x6E4C32, 'M' => 0xC0CCD8,
            'H' => 0xF2DFC0, 'G' => 0xE8BA62, _ => 0xA8784E
        };

        private static int swordBaseColor(char mask) => mask switch
        {
            'H' => 0xF8FAFE, 'M' => 0xCCD8E6, 'S' => 0x8290A6, 'G' => 0xE8B85C,
            'O' => 0xE6ECF4, 'W' => 0x9A6842, 'C' => 0xBFE0FF, _ => 0xCCD8E6
        };

        private static int unarmedBaseColor(char mask) => mask switch
        {
            'O' => 0xEAD0B2, 'B' => 0xC49A74, 'S' => 0x84644B, 'H' => 0xFFF0B8,
            'G' => 0xF8AE5E, _ => 0xD0A884
        };

        private static int stairsBaseColor(char mask) => mask switch
        {
            'O' => 0xC8C2B8, 'B' => 0x8E8C96, 'S' => 0x565A6E, 'C' => 0x70D4EA,
            'H' => 0xC4F4FF, 'G' => 0xF0B25A, _ => 0x8E8C96
        };

        private static int chestClosedBaseColor(char mask) => mask switch
        {
            'O' => 0xD2BC9E, 'W' => 0x9C6B42, 'S' => 0x6E492B, 'M' => 0x9CA8BA,
            'G' => 0xD8AE58, 'H' => 0xF4DF9E, _ => 0x9C6B42
        };

        private static int chestCursedClosedBaseColor(char mask) => mask switch
        {
            'O' => 0xD8A25A, 'W' => 0x5A3C32, 'S' => 0x3A2420, 'M' => 0x7E7884,
            'G' => 0xF2A838, 'H' => 0xFFE298, _ => 0x5A3C32
        };

        private static int chestEliteClosedBaseColor(char mask) => mask switch
        {
            'O' => 0xE8C87A, 'W' => 0x765038, 'S' => 0x4E3222, 'M' => 0xB8AE9A,
            'G' => 0xF8CA4A, 'H' => 0xFFF2BE, _ => 0x765038
        };

        private static int chestEmptyBaseColor(char mask) => mask switch
        {
            'O' => 0x888078, 'W' => 0x6A5442, 'S' => 0x4A3A2E, 'M' => 0x6A7280, _ => 0x5A4C40
        };

        private static int chestBurstBaseColor(char mask, int burstCol, int hotCol) => mask switch
        {
            'O' => lerpRgb(0xD2BC9E, hotCol, 0.55),
            'W' => lerpRgb(0x9C6B42, burstCol, 0.25),
            'S' => lerpRgb(0x6E492B, burstCol, 0.18),
            'M' => lerpRgb(0xB8C4D6, hotCol, 0.45),
            _ => burstCol
        };

        private static int blendDepth(int nearR, int nearG, int nearB,
            int midR, int midG, int midB,
            int farR, int farG, int farB,
            double coolT, double fadeT)
        {
            double r1 = nearR + (midR - nearR) * coolT;
            double g1 = nearG + (midG - nearG) * coolT;
            double b1 = nearB + (midB - nearB) * coolT;
            int r = clampByte(r1 + (farR - r1) * fadeT);
            int g = clampByte(g1 + (farG - g1) * fadeT);
            int b = clampByte(b1 + (farB - b1) * fadeT);
            return (r << 16) | (g << 8) | b;
        }

        public static int lerpRgb(int c1, int c2, double t)
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, t));
            int r1 = (c1 >> 16) & 0xFF, g1 = (c1 >> 8) & 0xFF, b1 = c1 & 0xFF;
            int r2 = (c2 >> 16) & 0xFF, g2 = (c2 >> 8) & 0xFF, b2 = c2 & 0xFF;
            int r = clampByte(r1 + (r2 - r1) * clamped);
            int g = clampByte(g1 + (g2 - g1) * clamped);
            int b = clampByte(b1 + (b2 - b1) * clamped);
            return (r << 16) | (g << 8) | b;
        }

        private static int quantizeRgb(int rgb)
        {
            int r = (rgb >> 16) & 0xFC;
            int g = (rgb >> 8) & 0xFC;
            int b = rgb & 0xFC;
            return (r << 16) | (g << 8) | b;
        }

        private static int clampByte(double v)
        {
            int iv = (int)Math.Round(v);
            return iv < 0 ? 0 : Math.Min(255, iv);
        }
    }
}
