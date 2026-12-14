using System;
using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>First-person ASCII poses for held firearms and their loaded chambers. Exact port of <c>FirearmView.java</c>.</summary>
    internal static class FirearmView
    {
        private readonly struct Pose
        {
            public readonly string[] rows;
            public readonly int sight;

            public Pose(string[] rows, int sight)
            {
                this.rows = rows;
                this.sight = sight;
            }
        }

        private static bool _loaded;
        private static Pose REVOLVER_READY;
        private static Pose REVOLVER_AIM;
        private static Pose REVOLVER_OPEN;
        private static Pose RIFLE_READY;
        private static Pose RIFLE_AIM;
        private static Pose RIFLE_OPEN;

        private static readonly SwColor SILHOUETTE = new SwColor(0x111721);
        private static readonly SwColor EMPTY = new SwColor(0x8596A4);
        private static readonly SwColor BRASS = new SwColor(0xF4D080);
        private static readonly SwColor STEEL = new SwColor(0xBCCBDA);
        private static readonly SwColor STEEL_FACE = new SwColor(0x293444);
        private static readonly SwColor CHAMBER = new SwColor(0x080C12);
        private static readonly SwColor WOOD_FACE = new SwColor(0x35241C);
        private static readonly SwColor EDGE = new SwColor(0xECF3F9);
        private static readonly SwColor LEATHER = new SwColor(0xD9A978);
        private static readonly SwColor SHADE = new SwColor(0x8297A8);
        private static readonly SwColor OUTLINE = new SwColor(0xC4CFD8);
        private static readonly SwColor FLASH_CORE = new SwColor(0xFFFAE4);

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            REVOLVER_READY = new Pose(load("revolver-ready"), 7);
            REVOLVER_AIM = new Pose(load("revolver-aim"), 11);
            REVOLVER_OPEN = new Pose(load("revolver-open"), 23);
            RIFLE_READY = new Pose(load("rifle-ready"), 7);
            RIFLE_AIM = new Pose(load("rifle-aim"), 11);
            RIFLE_OPEN = new Pose(load("rifle-open"), 20);
            _loaded = true;
        }

        public static void paint(ISwGraphics g, SwRect viewport, PresentationState pose, Firearm gun)
        {
            EnsureLoaded();
            bool open = gun.isOpen();
            bool shooting = !open && pose.projectile != null && pose.projectile.firearm == gun.model();
            bool aiming = shooting && pose.projectileProgress < 0.71;
            Pose sprite = gun.model() == Firearm.Model.REVOLVER
                ? (open ? REVOLVER_OPEN : aiming ? REVOLVER_AIM : REVOLVER_READY)
                : (open ? RIFLE_OPEN : aiming ? RIFLE_AIM : RIFLE_READY);
            string[] glyphs = sprite.rows;

            g.PushState();
            try
            {
                g.ClipRect(viewport);
                int size = Math.Max(9, Math.Min(20, viewport.Height / 43));
                g.SetFont(new SwFont(SwFontFamily.Monospace, false, size));
                SwFontMetrics fm = g.GetFontMetrics();
                int cell = Math.Max(1, fm.CharWidth('M'));
                int line = Math.Max(1, fm.Height);
                int center = viewport.X + viewport.Width / 2;
                double swing = pose.swordSwing;
                double thrust = swing >= 0.0 && swing <= 1.0 ? Math.Sin(swing * Math.PI) : 0.0;
                int sway = (int)Math.Round((Math.Sin(pose.walkBob * Math.PI * 2.0) - 3.0 * thrust) * cell);
                double settle = aiming ? Math.Max(0.0, Math.Min(1.0, (pose.projectileProgress - 0.35) / 0.36)) : 1.0;
                int side = viewport.Width / (open ? 6 : 11);
                int sightX = center + (int)Math.Round((side + sway) * settle * settle);
                int x = sightX - sprite.sight * cell;
                int lift = aiming ? (int)Math.Round(line * 1.3 * pose.gunKick) : 0;
                int y = viewport.Y + viewport.Height - glyphs.Length * line + fm.Ascent - 3 - lift;

                IReadOnlyList<Ammunition.Effect> loaded = open ? gun.loadedRounds() : Array.Empty<Ammunition.Effect>();
                int chamber = 0;
                for (int row = 0; row < glyphs.Length; row++)
                {
                    string text = glyphs[row];
                    int first = 0;
                    while (first < text.Length && text[first] == ' ') first++;
                    int baseline = y + row * line;
                    g.SetColor(SILHOUETTE);
                    g.FillRect(x + first * cell, baseline - fm.Ascent, (text.Length - first) * cell, line);
                    for (int col = first; col < text.Length; col++)
                    {
                        char glyph = text[col];
                        if (glyph == ' ') continue;
                        int glyphX = x + col * cell;
                        SwColor surface = glyph switch
                        {
                            '#' => STEEL_FACE,
                            '=' => STEEL_FACE,
                            '%' => WOOD_FACE,
                            '?' => CHAMBER,
                            '~' => CHAMBER,
                            _ => SILHOUETTE
                        };
                        if (surface != SILHOUETTE)
                        {
                            g.SetColor(surface);
                            g.FillRect(glyphX, baseline - fm.Ascent, glyph == '~' ? 3 * cell : cell, line);
                        }
                        if (glyph == '~')
                        {
                            g.SetColor(BRASS);
                            g.DrawString(loaded.Count + "/" + gun.model().capacity(), glyphX, baseline);
                            continue;
                        }
                        if (glyph == '?')
                        {
                            if (chamber < loaded.Count)
                            {
                                g.SetColor(roundColor(loaded[chamber]));
                                glyph = '@';
                            }
                            else
                            {
                                g.SetColor(EMPTY);
                                glyph = 'o';
                            }
                            chamber++;
                        }
                        else
                        {
                            g.SetColor(material(glyph));
                        }
                        g.DrawString(glyph.ToString(), glyphX, baseline);
                    }
                }
                if (aiming && pose.projectileProgress < 0.28)
                {
                    drawFlash(g, sightX, y, cell, line, pose.projectile.effect);
                }
            }
            finally
            {
                g.PopState();
            }
        }

        private static void drawFlash(ISwGraphics g, int x, int y, int cell, int line, Ammunition.Effect effect)
        {
            g.SetColor(roundColor(effect));
            g.DrawString("\\|/", x - cell, y - line);
            g.DrawString("-*-", x - cell, y);
            g.SetColor(FLASH_CORE);
            g.DrawString("+", x, y);
        }

        private static SwColor material(char glyph) => glyph switch
        {
            '#' => STEEL,
            '=' => EDGE,
            '%' => LEATHER,
            ':' => SHADE,
            _ => OUTLINE
        };

        private static SwColor roundColor(Ammunition.Effect effect) => effect switch
        {
            Ammunition.Effect.STANDARD => BRASS,
            Ammunition.Effect.PIERCING => new SwColor(0xA8DFFF),
            Ammunition.Effect.SCATTER => new SwColor(0xF5E2BC),
            Ammunition.Effect.FIRE => new SwColor(0xFF9050),
            Ammunition.Effect.POISON => new SwColor(0x9BE182),
            _ => BRASS
        };

        private static string[] load(string id)
        {
            string raw = SwPlatform.LoadTextRequired("art/held/" + id);
            return SwPlatform.SplitLinesStripTrailing(raw);
        }
    }
}
