using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Retro pixel custom renderer for all modal overlays (Inventory, Skills, Minimal Map,
    /// Log, Reward Cards, Boss Intro, Risk Confirm, Pause, Victory, Game Over, Character, Trade, Fusion, InventoryChoice).
    /// Exact port of <c>dungeon.swing.render.OverlayRenderer</c>.
    /// </summary>
    public sealed class OverlayRenderer
    {
        private const int TOP_CLEARANCE = 52;
        private readonly RewardOverlayRenderer _rewardOverlayRenderer = new RewardOverlayRenderer();
        private readonly BossIntroRenderer _bossIntroRenderer = new BossIntroRenderer();
        private readonly InventoryChoiceRenderer _inventoryChoiceRenderer = new InventoryChoiceRenderer();
        private readonly FusionRenderer _fusionRenderer = new FusionRenderer();
        private readonly MerchantRenderer _merchantRenderer = new MerchantRenderer();

        public sealed class HitRegion
        {
            public readonly SwRect bounds;
            public readonly Action onClick;
            public readonly Action onDoubleClick;

            public HitRegion(SwRect bounds, Action onClick, Action onDoubleClick)
            {
                this.bounds = bounds;
                this.onClick = onClick;
                this.onDoubleClick = onDoubleClick;
            }
        }

        public void paintOverlay(
            ISwGraphics g2,
            int width,
            int height,
            GameController controller,
            SwPoint? hoverPoint,
            List<HitRegion> hitRegions)
        {
            OverlayMode mode = controller.getOverlay();
            if (mode == OverlayMode.NONE) return;

            if (mode == OverlayMode.MAP)
            {
                paintMinimalMap(g2, width, height, controller);
                return;
            }

            g2.SetColor(UiTheme.BG_SCRIM);
            g2.FillRect(0, 0, width, height);

            bool equipmentPanel = mode == OverlayMode.REWARD
                || mode == OverlayMode.INVENTORY
                || mode == OverlayMode.INVENTORY_CHOICE
                || mode == OverlayMode.FUSION
                || mode == OverlayMode.TRADE;

            double scale = Math.Min(width / 900.0, (height - TOP_CLEARANCE) / (540.0 - TOP_CLEARANCE));
            if (equipmentPanel && scale > 0.0 && scale < 1.0)
            {
                int offset = (int)Math.Round(TOP_CLEARANCE * (1.0 - scale));
                var local = new List<HitRegion>();
                g2.PushState();
                try
                {
                    g2.Translate(0, offset);
                    g2.Scale(scale, scale);
                    SwPoint? mouse = hoverPoint.HasValue
                        ? new SwPoint((int)(hoverPoint.Value.X / scale), (int)((hoverPoint.Value.Y - offset) / scale))
                        : (SwPoint?)null;
                    paintModal(g2, (int)(width / scale), (int)((height - offset) / scale), controller, mouse, local, mode);
                }
                finally
                {
                    g2.PopState();
                }
                for (int i = 0; i < local.Count; i++)
                {
                    var hit = local[i];
                    var b = hit.bounds;
                    hitRegions.Add(new HitRegion(
                        new SwRect((int)(b.X * scale), offset + (int)(b.Y * scale), (int)(b.Width * scale), (int)(b.Height * scale)),
                        hit.onClick, hit.onDoubleClick));
                }
                return;
            }

            paintModal(g2, width, height, controller, hoverPoint, hitRegions, mode);
        }

        private void paintModal(ISwGraphics g2, int width, int height, GameController controller,
            SwPoint? hoverPoint, List<HitRegion> hitRegions, OverlayMode mode)
        {
            switch (mode)
            {
                case OverlayMode.BOSS_INTRO:
                    _bossIntroRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.RISK_CONFIRM:
                    paintRiskConfirm(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.REWARD:
                    _rewardOverlayRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.SKILLS:
                    paintSkills(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.INVENTORY_CHOICE:
                    _inventoryChoiceRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.FUSION:
                    _fusionRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.TRADE:
                    _merchantRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.CHARACTER:
                    CharacterRenderer.paint(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.INVENTORY:
                    paintInventory(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.JOURNAL:
                    paintLog(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.PAUSE:
                    paintPause(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.VICTORY:
                    paintVictory(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
                case OverlayMode.GAME_OVER:
                    paintGameOver(g2, width, height, controller, hoverPoint, hitRegions);
                    break;
            }
        }

        // ==================== MINIMAL MAP OVERLAY ====================

        private static void paintMinimalMap(ISwGraphics g2, int w, int h, GameController controller)
        {
            g2.SetColor(new SwColor(8, 10, 15));
            g2.FillRect(0, 0, w, h);

            Game game = controller.getGame();
            Player player = game.getPlayer();
            DungeonMap map = game.getMap();

            bool bossArena = map.isBossArena();
            bool dragonArena = map.getDragonArena() != null;
            var boss = map.getBoss();
            bool grove = map.getBiome() == DungeonBiome.ROOTBOUND_GROVE;
            string zone = bossArena ? map.getZoneName(player.getX(), player.getY())
                : map.getBiome().getTitle().ToUpperInvariant();
            string title = "FLOOR " + game.getFloorNumber() + " - " + zone;
            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            SwFontMetrics tfm = g2.GetFontMetrics();
            const int titleY = 50;
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            int titleX = (w - UiTheme.textWidth(tfm, title)) / 2;
            UiTheme.drawText(g2, title, titleX, titleY);

            int topMargin = titleY + 26;
            const int bottomMargin = 32;
            const int sideMargin = 40;
            int availW = Math.Max(200, w - sideMargin * 2);
            int availH = Math.Max(160, h - topMargin - bottomMargin);

            int mapW = Math.Max(1, map.getWidth());
            int mapH = Math.Max(1, map.getHeight());
            int cellSize = Math.Max(4, Math.Min(36, Math.Min(availW / mapW, availH / mapH)));
            int mapPixelW = cellSize * mapW;
            int mapPixelH = cellSize * mapH;
            int originX = (w - mapPixelW) / 2;
            int originY = topMargin + (availH - mapPixelH) / 2;

            g2.SetColor(new SwColor(34, 42, 58));
            g2.DrawRect(originX - 2, originY - 2, mapPixelW + 3, mapPixelH + 3);

            SwColor wallFill = new SwColor(grove ? 0x3F5137 : 0x38445A);
            SwColor wallBevel = new SwColor(grove ? 0x697B50 : 0x4C5C78);
            SwColor floorFill = new SwColor(grove ? 0x20261B : 0x151B26);
            SwColor floorEdge = new SwColor(grove ? 0x313E28 : 0x1C2432);
            SwColor lockedDoorFill = new SwColor(168, 114, 34);
            SwColor lockedDoorBar = new SwColor(240, 196, 78);
            SwColor openDoorJamb = new SwColor(110, 142, 120);
            SwColor stairsStep = new SwColor(164, 146, 86);
            SwColor lavaFill = new SwColor(ScenePalette.LAVA_BG[0]);
            SwColor lavaEdge = new SwColor(ScenePalette.LAVA_CRUST[0]);
            SwColor warningEdge = new SwColor(ScenePalette.FIRE_WARNING_EDGE[0]);
            SwColor dragonMarker = new SwColor(ScenePalette.TORCH_CORE);

            for (int y = 0; y < mapH; y++)
            {
                for (int x = 0; x < mapW; x++)
                {
                    if (!bossArena && !map.isDiscovered(x, y)) continue;

                    int cx = originX + x * cellSize;
                    int cy = originY + y * cellSize;

                    if (map.isPillar(x, y))
                    {
                        int inset = Math.Max(2, cellSize / 5);
                        g2.SetColor(new SwColor(174, 153, 129));
                        g2.DrawRect(cx + inset, cy + inset, cellSize - inset * 2, cellSize - inset * 2);
                        g2.DrawLine(cx + inset, cy + inset, cx + cellSize - inset, cy + cellSize - inset);
                        g2.DrawLine(cx + cellSize - inset, cy + inset, cx + inset, cy + cellSize - inset);
                        continue;
                    }
                    if (map.isWall(x, y))
                    {
                        g2.SetColor(wallFill);
                        g2.FillRect(cx, cy, cellSize, cellSize);
                        g2.SetColor(wallBevel);
                        g2.FillRect(cx, cy, cellSize, 2);
                        if (grove && map.isGroveTrunk(x, y))
                        {
                            int inset = Math.Max(2, cellSize / 4);
                            g2.SetColor(new SwColor(ScenePalette.GROVE_BARK_LIGHT[0]));
                            g2.DrawOval(cx + inset, cy + inset, cellSize - inset * 2, cellSize - inset * 2);
                        }
                        continue;
                    }

                    bool lava = map.isLava(x, y);
                    g2.SetColor(lava ? lavaFill : floorFill);
                    g2.FillRect(cx, cy, cellSize, cellSize);
                    g2.SetColor(lava ? lavaEdge : floorEdge);
                    g2.DrawRect(cx, cy, cellSize - 1, cellSize - 1);

                    if (map.isDragonWarning(x, y))
                    {
                        g2.SetColor(warningEdge);
                        g2.DrawRect(cx + 1, cy + 1, cellSize - 3, cellSize - 3);
                        g2.DrawLine(cx + 2, cy + cellSize - 3, cx + cellSize - 3, cy + 2);
                    }
                    if (boss != null && boss.isAlive() && x == boss.getX() && y == boss.getY())
                    {
                        g2.SetColor(dragonArena ? dragonMarker : UiTheme.ACCENT_AMBER);
                        int inset = Math.Max(2, cellSize / 4);
                        g2.FillOval(cx + inset, cy + inset, cellSize - inset * 2, cellSize - inset * 2);
                    }

                    Door door = map.getDoorAt(x, y);
                    if (door != null)
                    {
                        if (!door.isOpen())
                        {
                            g2.SetColor(lockedDoorFill);
                            g2.FillRect(cx + 1, cy + 1, cellSize - 2, cellSize - 2);
                            g2.SetColor(lockedDoorBar);
                            int barH = Math.Max(2, cellSize / 5);
                            g2.FillRect(cx + 2, cy + (cellSize - barH) / 2, cellSize - 4, barH);
                        }
                        else
                        {
                            int jamb = Math.Max(2, cellSize / 5);
                            g2.SetColor(openDoorJamb);
                            g2.FillRect(cx + 1, cy + 1, jamb, jamb);
                            g2.FillRect(cx + cellSize - jamb - 1, cy + 1, jamb, jamb);
                            g2.FillRect(cx + 1, cy + cellSize - jamb - 1, jamb, jamb);
                            g2.FillRect(cx + cellSize - jamb - 1, cy + cellSize - jamb - 1, jamb, jamb);
                        }
                    }

                    if (map.isFusionTableAt(x, y))
                    {
                        int r = Math.Max(2, cellSize / 4);
                        int centerX = cx + cellSize / 2;
                        int centerY = cy + cellSize / 2;
                        g2.SetColor(UiTheme.ACCENT_CYAN);
                        g2.DrawPolygon(new[] { centerX, centerX + r, centerX, centerX - r },
                            new[] { centerY - r, centerY, centerY + r, centerY }, 4);
                    }
                    if (map.isMerchantAt(x, y))
                    {
                        g2.SetColor(UiTheme.ACCENT_GOLD);
                        int marker = Math.Max(2, cellSize / 2);
                        int mx = cx + (cellSize - marker) / 2;
                        int my = cy + (cellSize - marker) / 2;
                        g2.DrawRect(mx, my, marker, marker);
                        g2.DrawLine(mx, my + marker / 2, mx + marker, my + marker / 2);
                    }

                    if (map.isStairs(x, y))
                    {
                        g2.SetColor(map.isStairsSealed() ? lockedDoorFill : stairsStep);
                        int stepGap = Math.Max(3, cellSize / 4);
                        for (int s = 1; s <= 3; s++)
                        {
                            int sy = cy + s * stepGap - 1;
                            if (sy < cy + cellSize - 2)
                                g2.FillRect(cx + 3, sy, cellSize - 6, Math.Max(2, cellSize / 10));
                        }
                    }

                    if (x == player.getX() && y == player.getY())
                    {
                        paintPlayerMapMarker(g2, cx, cy, cellSize, player.getDirection());
                    }
                    if (map.isTreantWarning(x, y) || (grove && map.isThornWarning(x, y)) || map.isSporeCloud(x, y))
                    {
                        g2.SetColor(map.isTreantWarning(x, y) ? UiTheme.ACCENT_AMBER
                            : map.isThornWarning(x, y) ? UiTheme.THORN_WARNING : UiTheme.ACCENT_GREEN);
                        g2.DrawRect(cx, cy, cellSize - 1, cellSize - 1);
                    }
                    Chest chest = map.getChestAt(x, y);
                    if (chest != null && chest.isRootboundGuarded() && !chest.isClaimed())
                    {
                        g2.SetColor(UiTheme.ACCENT_GREEN);
                        int inset = Math.Max(2, cellSize / 4);
                        g2.DrawRect(cx + inset, cy + inset, cellSize - 2 * inset, cellSize - 2 * inset);
                    }
                }
            }

            if (dragonArena && boss != null && boss.isAlive())
            {
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                SwFontMetrics legendFm = g2.GetFontMetrics();
                const string warningLabel = "Fire breath";
                const string lavaLabel = "Lava";
                const int gap = 26;
                int legendX = (w - UiTheme.textWidth(legendFm, warningLabel)
                    - UiTheme.textWidth(legendFm, lavaLabel) - gap) / 2;
                int legendY = originY + mapPixelH + 26;
                g2.SetColor(warningEdge);
                UiTheme.drawText(g2, warningLabel, legendX, legendY);
                g2.SetColor(lavaEdge);
                UiTheme.drawText(g2, lavaLabel, legendX + UiTheme.textWidth(legendFm, warningLabel) + gap, legendY);
            }
        }

        private static void paintPlayerMapMarker(ISwGraphics g2, int cx, int cy, int cellSize, Direction dir)
        {
            g2.SetColor(new SwColor(18, 76, 94));
            g2.FillRect(cx + 1, cy + 1, cellSize - 2, cellSize - 2);
            g2.SetColor(UiTheme.ACCENT_CYAN);
            g2.DrawRect(cx, cy, cellSize - 1, cellSize - 1);

            int pad = Math.Max(3, cellSize / 4);
            int x0 = cx + pad;
            int x1 = cx + cellSize - 1 - pad;
            int xm = cx + cellSize / 2;
            int y0 = cy + pad;
            int y1 = cy + cellSize - 1 - pad;
            int ym = cy + cellSize / 2;

            int[] px, py;
            switch (dir)
            {
                case Direction.NORTH: px = new[] { xm, x1, x0 }; py = new[] { y0, y1, y1 }; break;
                case Direction.EAST: px = new[] { x1, x0, x0 }; py = new[] { ym, y0, y1 }; break;
                case Direction.SOUTH: px = new[] { xm, x1, x0 }; py = new[] { y1, y0, y0 }; break;
                default: px = new[] { x0, x1, x1 }; py = new[] { ym, y0, y1 }; break;
            }
            g2.SetColor(UiTheme.ACCENT_CYAN);
            g2.FillPolygon(px, py, 3);
        }

        // ==================== INVENTORY OVERLAY ====================

        private void paintInventory(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            int cardW = Math.Min(940, Math.Max(820, w - 56));
            int cardH = Math.Min(600, Math.Max(480, h - 104));
            SwRect card = modalRect(w, h, cardW, cardH);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, UiTheme.BORDER_STRONG);

            Player p = controller.getGame().getPlayer();
            var inv = p.getInventory();
            int selected = controller.getSelectedInventoryIndex();

            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            var adventurer = p.getAdventurerClass();
            bool showClass = adventurer.masteries().Count > 0;
            UiTheme.drawText(g2, showClass ? "Inventory \u00b7 " + adventurer.title() : "Inventory", card.X + 22, card.Y + 38);

            SwRect closeBtn = new SwRect(card.X + card.Width - 144, card.Y + 14, 122, 32);
            UiTheme.drawFlatButton(g2, closeBtn, "[Esc] Back", closeBtn.Contains(hover), false, UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(closeBtn, controller.closeOverlay, null));

            SwRect character = new SwRect(closeBtn.X - 158, closeBtn.Y, 150, closeBtn.Height);
            UiTheme.drawFlatButton(g2, character, "[P] Character", character.Contains(hover), false, UiTheme.ACCENT_CYAN, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(character, controller.openCharacter, null));

            SwRect statStrip = new SwRect(card.X + 20, card.Y + 56, card.Width - 40, showClass ? 98 : 58);
            UiTheme.drawBox(g2, statStrip, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);

            string lineA = "HP " + p.getHp() + "/" + p.getMaxHp()
                + "    Mana " + p.getMana() + "/" + p.getMaxMana()
                + "    LV " + p.getLevel() + "    EXP " + p.getExp() + "/" + p.getExpThreshold()
                + "    ATK " + p.getAttackDisplay() + "    DEF " + p.getDefense();
            string weaponName = p.getEquippedWeapon() != null ? p.getEquippedWeapon().getName() : "None";
            string armorName = p.getEquippedArmor() != null ? p.getEquippedArmor().getName() : "None";
            string lineB = "Weapon: " + weaponName + "    |    Armor: " + armorName;

            g2.SetColor(UiTheme.TEXT_PRIMARY);
            drawClippedString(g2, lineA, statStrip.X + 14, statStrip.Y + 23, statStrip.Width - 28);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            drawClippedString(g2, lineB, statStrip.X + 14, statStrip.Y + 47, statStrip.Width - 28);
            if (showClass)
            {
                var sb = new StringBuilder();
                var masteries = adventurer.masteries();
                for (int i = 0; i < masteries.Count; i++)
                {
                    if (i > 0) sb.Append("   |   ");
                    sb.Append(masteries[i].title()).Append(' ').Append(p.getMasteryRank(masteries[i]));
                }
                g2.SetColor(UiTheme.ACCENT_GOLD);
                drawClippedString(g2, sb.ToString(), statStrip.X + 14, statStrip.Y + 68, statStrip.Width - 28);
                g2.SetColor(UiTheme.TEXT_SECONDARY);
                drawClippedString(g2, adventurer.drawback(), statStrip.X + 14, statStrip.Y + 88, statStrip.Width - 28);
            }

            int bodyY = statStrip.Y + statStrip.Height + 12;
            int bodyH = card.Y + card.Height - bodyY - 62;
            int leftW = (int)((card.Width - 52) * 0.44);
            int rightW = (card.Width - 52) - leftW;
            SwRect leftPane = new SwRect(card.X + 20, bodyY, leftW, bodyH);
            SwRect rightPane = new SwRect(leftPane.X + leftPane.Width + 12, bodyY, rightW, bodyH);

            UiTheme.drawBox(g2, leftPane, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            UiTheme.drawBox(g2, rightPane, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);

            paintInventoryItems(g2, leftPane, controller, hover, hits);

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            UiTheme.drawText(g2, "Details", rightPane.X + 16, rightPane.Y + 24);

            if (inv.Count > 0 && selected >= 0 && selected < inv.Count)
            {
                Item item = inv[selected];
                SwColor accent = itemAccentColor(item);
                if (!(item is KeyItem))
                {
                    int badgeWidth = RarityStyle.badgeWidth(g2, item.getRarity());
                    RarityStyle.paintBadge(g2, rightPane.X + rightPane.Width - 16 - badgeWidth, rightPane.Y + 8,
                        24, badgeWidth, item.getRarity());
                }

                g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
                g2.SetColor(accent);
                paintItemName(g2, item, new SwRect(rightPane.X + 16, rightPane.Y + 38, rightPane.Width - 32, 32), UiTheme.FONT_PIXEL_TITLE);

                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g2.SetColor(UiTheme.TEXT_SECONDARY);
                drawClippedString(g2, itemCategoryLabel(item) + "  |  " + item.getSummary(),
                    rightPane.X + 16, rightPane.Y + 88, rightPane.Width - 32);

                g2.SetColor(UiTheme.BORDER_SUBTLE);
                g2.DrawLine(rightPane.X + 16, rightPane.Y + 100, rightPane.X + rightPane.Width - 16, rightPane.Y + 100);

                int artW = Math.Min(200, Math.Max(90, rightPane.Width / 3));
                SwRect artArea = new SwRect(rightPane.X + rightPane.Width - artW - 12, rightPane.Y + 110,
                    artW, Math.Max(0, rightPane.Height - 180));
                ItemArtPainter.paint(g2, item.getArtId(), artArea);

                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_PRIMARY);
                string effect = controller.describeItemDetails(item);
                if (item is Accessory acc)
                {
                    effect = acc.effect();
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    string warning = acc.preview(p).warning;
                    if (!string.IsNullOrEmpty(warning))
                    {
                        g2.SetColor(UiTheme.THORN_WARNING);
                        drawClippedString(g2, warning, rightPane.X + 16, rightPane.Y + rightPane.Height - 68, rightPane.Width - 32);
                        g2.SetColor(UiTheme.TEXT_PRIMARY);
                    }
                }
                var descLines = UiTheme.wrapText(effect, g2.GetFontMetrics(), Math.Max(80, rightPane.Width - artW - 44));
                int dy = rightPane.Y + 128;
                int maxDescY = rightPane.Y + rightPane.Height - 64;
                for (int li = 0; li < descLines.Count; li++)
                {
                    if (dy > maxDescY) break;
                    UiTheme.drawText(g2, descLines[li], rightPane.X + 16, dy);
                    dy += item is Accessory ? 18 : 24;
                }

                string btnLabel = itemActionLabel(item, p);
                bool hasFusionMatch = controller.hasFusionMatch(item);
                int fusionWidth = hasFusionMatch ? 110 : 0;
                SwRect actionBtn = new SwRect(rightPane.X + 16, rightPane.Y + rightPane.Height - 56,
                    rightPane.Width - 136 - fusionWidth, 42);
                UiTheme.drawFlatButton(g2, actionBtn, btnLabel, actionBtn.Contains(hover), false, accent, UiTheme.FONT_PIXEL_MED);
                hits.Add(new HitRegion(actionBtn, controller.useSelectedInventoryItem, null));
                int nextButtonX = actionBtn.X + actionBtn.Width + 8;
                if (hasFusionMatch)
                {
                    SwRect fuse = new SwRect(nextButtonX, actionBtn.Y, fusionWidth - 8, 42);
                    UiTheme.drawFlatButton(g2, fuse, "[F] Fuse", fuse.Contains(hover), false,
                        UiTheme.ACCENT_CYAN, UiTheme.FONT_PIXEL_SMALL_BOLD);
                    hits.Add(new HitRegion(fuse, controller.openFusionFromInventory, null));
                    nextButtonX += fusionWidth;
                }
                SwRect discard = new SwRect(nextButtonX, actionBtn.Y, 96, 42);
                bool disposable = !(item is KeyItem) && !p.isEquipped(item);
                UiTheme.drawFlatButton(g2, discard, "[X] Discard", discard.Contains(hover), false,
                    disposable ? UiTheme.ACCENT_RED : UiTheme.TEXT_MUTED, UiTheme.FONT_PIXEL_SMALL);
                if (disposable) hits.Add(new HitRegion(discard, controller.discardSelectedInventoryItem, null));
            }
            else
            {
                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_MUTED);
                int dy = rightPane.Y + 60;
                foreach (string line in UiTheme.wrapText("Select an item to view stats.", g2.GetFontMetrics(), rightPane.Width - 32))
                {
                    UiTheme.drawText(g2, line, rightPane.X + 16, dy);
                    dy += 24;
                }
            }

            int feedbackY = card.Y + card.Height - 38;
            string feedback = controller.getLastInventoryFeedback();
            if (!string.IsNullOrEmpty(feedback))
            {
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g2.SetColor(UiTheme.ACCENT_CYAN);
                drawClippedString(g2, feedback, card.X + 20, feedbackY, card.Width - 40);
            }
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_MUTED);
            drawClippedString(g2, "Up/Down Select  |  Enter Use  |  Esc Back",
                card.X + 20, card.Y + card.Height - 14, card.Width - 40);
        }

        private void paintInventoryItems(ISwGraphics g2, SwRect pane, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            Player player = controller.getGame().getPlayer();
            var items = player.getInventory();
            var order = controller.getInventoryDisplayOrder();
            int selected = controller.getSelectedInventoryIndex();
            string[] categories = { "Weapon", "Armor", "Consumable", "Ammunition", "Accessory", "Key" };
            SwColor[] accents =
            {
                UiTheme.ACCENT_SILVER, UiTheme.ACCENT_CYAN, UiTheme.ACCENT_GREEN,
                UiTheme.ACCENT_GOLD, UiTheme.ACCENT_CYAN, UiTheme.ACCENT_GOLD
            };
            var storageCategories = new[]
            {
                InventoryPolicy.Category.WEAPON, InventoryPolicy.Category.ARMOR, InventoryPolicy.Category.CONSUMABLE,
                InventoryPolicy.Category.AMMUNITION, InventoryPolicy.Category.ACCESSORY, InventoryPolicy.Category.KEY
            };
            int[] counts = new int[categories.Length];
            int[] headerTops = new int[categories.Length];
            int[] itemTops = new int[items.Count];
            int[] displayNumbers = new int[items.Count];
            const int rowH = 34;
            int contentHeight = 0;

            for (int category = 0; category < categories.Length; category++)
            {
                for (int oi = 0; oi < order.Count; oi++)
                {
                    if (categories[category] == itemCategoryLabel(items[order[oi]])) counts[category]++;
                }
                headerTops[category] = contentHeight;
                contentHeight += 28;
                int ordinal = 0;
                for (int oi = 0; oi < order.Count; oi++)
                {
                    int index = order[oi];
                    if (categories[category] == itemCategoryLabel(items[index]))
                    {
                        displayNumbers[index] = ++ordinal;
                        itemTops[index] = contentHeight;
                        contentHeight += rowH + 4;
                    }
                }
                if (counts[category] == 0) contentHeight += 24;
                contentHeight += 8;
            }

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            UiTheme.drawText(g2, "Items by type", pane.X + 14, pane.Y + 24);

            SwRect listArea = new SwRect(pane.X + 10, pane.Y + 36, pane.Width - 20, pane.Height - 66);
            int maxScroll = Math.Max(0, contentHeight - listArea.Height);
            int selectedTop = items.Count == 0 ? 0 : itemTops[selected];
            int scroll = Math.Min(maxScroll, Math.Max(0, selectedTop - (listArea.Height - rowH) / 2));

            g2.PushState();
            g2.ClipRect(listArea);
            try
            {
                for (int category = 0; category < categories.Length; category++)
                {
                    int headerY = listArea.Y + headerTops[category] - scroll;
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    g2.SetColor(accents[category]);
                    var storageType = storageCategories[category];
                    string count = (player.isInventoryLimited() || storageType == InventoryPolicy.Category.AMMUNITION)
                        && storageType != InventoryPolicy.Category.KEY
                        ? InventoryPolicy.usedSlots(player, storageType) + "/" + player.getInventoryCapacity(storageType)
                        : counts[category].ToString();
                    UiTheme.drawText(g2, categories[category] + " (" + count + ")", listArea.X + 4, headerY + 18);
                    if (counts[category] == 0)
                    {
                        g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                        g2.SetColor(UiTheme.TEXT_MUTED);
                        UiTheme.drawText(g2, "None", listArea.X + 12, headerY + 46);
                    }
                }

                for (int oi = 0; oi < order.Count; oi++)
                {
                    int index = order[oi];
                    Item item = items[index];
                    SwRect row = new SwRect(listArea.X, listArea.Y + itemTops[index] - scroll, listArea.Width - 12, rowH);
                    SwRect visibleRow = row.Intersection(listArea);
                    if (visibleRow.IsEmpty) continue;
                    bool isSel = index == selected;
                    bool isHov = visibleRow.Contains(hover);
                    SwColor rowBg = isSel ? UiTheme.BG_BUTTON_ACTIVE
                        : (isHov ? UiTheme.BG_BUTTON_HOVER : new SwColor(23, 28, 39));
                    if (item is KeyItem)
                    {
                        UiTheme.drawBox(g2, row, rowBg, isSel ? UiTheme.ACCENT_GOLD : UiTheme.BORDER_SUBTLE);
                    }
                    else
                    {
                        RarityStyle.paintRow(g2, row, item.getRarity(), isSel || isHov,
                            isSel ? UiTheme.TEXT_PRIMARY : UiTheme.BORDER_SUBTLE);
                    }
                    int capturedIndex = index;
                    hits.Add(new HitRegion(visibleRow,
                        () => controller.selectInventoryIndex(capturedIndex),
                        () => controller.useInventorySlot(capturedIndex + 1)));

                    g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                    SwFontMetrics fm = g2.GetFontMetrics();
                    int baseline = row.Y + (row.Height - fm.Height) / 2 + fm.Ascent;
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    UiTheme.drawText(g2, displayNumbers[index] + ".", row.X + 10, baseline);

                    bool equipped = player.isEquipped(item);
                    int nameRight = row.X + row.Width - (equipped ? 39 : 9);
                    if (item is Ammunition ammo)
                    {
                        string count = "\u00d7" + player.ammoCount(ammo.family(), ammo.effect());
                        g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                        g2.SetColor(UiTheme.ACCENT_GOLD);
                        int countWidth = UiTheme.textWidth(g2.GetFontMetrics(), count);
                        UiTheme.drawText(g2, count, nameRight - countWidth, baseline);
                        nameRight -= countWidth + 9;
                    }
                    else if (!(item is KeyItem))
                    {
                        int badgeWidth = RarityStyle.badgeWidth(g2, item.getRarity());
                        int nameWidth = UiTheme.textWidth(g2.GetFontMetrics(UiTheme.FONT_PIXEL_BODY), item.getName());
                        if (nameRight - row.X - badgeWidth < nameWidth + 56) badgeWidth = Math.Min(badgeWidth, 43);
                        RarityStyle.paintBadge(g2, nameRight - badgeWidth, row.Y + 7, 20, badgeWidth, item.getRarity());
                        nameRight -= badgeWidth + 7;
                    }
                    int nameX = row.X + (displayNumbers[index] >= 10 ? 45 : 32);
                    paintItemName(g2, item, new SwRect(nameX, row.Y + 4, nameRight - nameX, 26), UiTheme.FONT_PIXEL_BODY_BOLD);
                    if (equipped)
                    {
                        g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                        g2.SetColor(UiTheme.ACCENT_CYAN);
                        UiTheme.drawText(g2, "[E]", row.X + row.Width
                            - UiTheme.textWidth(g2.GetFontMetrics(), "[E]") - 10, baseline);
                    }
                }
            }
            finally
            {
                g2.PopState();
            }

            if (maxScroll > 0)
            {
                int trackX = listArea.X + listArea.Width - 4;
                int thumbH = Math.Max(24, listArea.Height * listArea.Height / contentHeight);
                int thumbY = listArea.Y + (listArea.Height - thumbH) * scroll / maxScroll;
                g2.SetColor(UiTheme.BORDER_SUBTLE);
                g2.FillRect(trackX, listArea.Y, 3, listArea.Height);
                g2.SetColor(UiTheme.ACCENT_CYAN);
                g2.FillRect(trackX, thumbY, 3, thumbH);
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                g2.SetColor(UiTheme.TEXT_MUTED);
                UiTheme.drawText(g2, "Up/Down / Wheel to scroll", pane.X + 14, pane.Y + pane.Height - 10);
            }
        }

        internal static void paintItemName(ISwGraphics g, Item item, SwRect area, SwFont font)
        {
            if (area.Width <= 4 || area.Height <= 2) return;
            g.PushState();
            try
            {
                g.ClipRect(area);
                SwFont textFont = UiTheme.pixelFont(font.Size);
                g.SetFont(textFont);
                SwFontMetrics fm = g.GetFontMetrics();
                int x = area.X + 2;
                int width = area.Width - 4;
                int baseline = area.Y + (area.Height - fm.Height) / 2 + fm.Ascent;
                string name = item.getName();

                SwColor outline;
                if (item.getRarity() == RewardRarity.NORMAL)
                {
                    outline = new SwColor(0x080B12);
                }
                else
                {
                    SwColor c = RewardOverlayRenderer.rarityBorderColor(item.getRarity());
                    outline = new SwColor(
                        (int)Math.Round(c.R * 0.55f),
                        (int)Math.Round(c.G * 0.55f),
                        (int)Math.Round(c.B * 0.55f));
                }

                g.SetColor(outline);
                drawClippedString(g, name, x - 1, baseline, width);
                drawClippedString(g, name, x + 1, baseline, width);
                drawClippedString(g, name, x, baseline - 1, width);
                drawClippedString(g, name, x, baseline + 1, width);

                g.SetColor(UiTheme.TEXT_PRIMARY);
                drawClippedString(g, name, x, baseline, width);
            }
            finally
            {
                g.PopState();
            }
        }

        private static SwColor itemAccentColor(Item item)
        {
            if (item is KeyItem) return UiTheme.ACCENT_GOLD;
            if (item is ManaPotion) return UiTheme.MANA_WHITE;
            if (item is Potion) return UiTheme.ACCENT_GREEN;
            if (item is Weapon)
                return item.getRarity() != RewardRarity.NORMAL ? RewardOverlayRenderer.rarityBorderColor(item.getRarity()) : UiTheme.ACCENT_SILVER;
            if (item is Armor)
                return item.getRarity() != RewardRarity.NORMAL ? RewardOverlayRenderer.rarityBorderColor(item.getRarity()) : UiTheme.ACCENT_CYAN;
            return UiTheme.TEXT_PRIMARY;
        }

        private static string itemCategoryLabel(Item item)
        {
            if (item is Accessory) return "Accessory";
            if (item is Ammunition) return "Ammunition";
            if (item is Weapon) return "Weapon";
            if (item is Armor) return "Armor";
            if (item is Potion || item is ManaPotion) return "Consumable";
            if (item is KeyItem) return "Key";
            return "Consumable";
        }

        private static string itemActionLabel(Item item, Player p)
        {
            if (item is Accessory) return p.isEquipped(item) ? "Remove (1 turn)" : "Equip (1 turn)";
            if (item is Ammunition ammo) return p.selectedAmmunition(ammo.family()) == ammo.effect() ? "Selected" : "Select Ammo";
            if (item is Weapon) return ReferenceEquals(p.getEquippedWeapon(), item) ? "Unequip" : "Equip";
            if (item is Armor) return ReferenceEquals(p.getEquippedArmor(), item) ? "Unequip" : "Equip";
            if (item is ManaPotion) return p.getMana() >= p.getMaxMana() ? "Mana Full" : "Drink";
            if (item is Potion) return p.getHp() >= p.getMaxHp() ? "HP Full" : "Drink";
            if (item is KeyItem) return "Inspect";
            return "Use";
        }

        // ==================== SKILLS OVERLAY (E) ====================

        private void paintSkills(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            int cardW = Math.Min(1060, w - 48);
            int cardH = Math.Min(664, h - TOP_CLEARANCE - 84);
            SwRect card = new SwRect((w - cardW) / 2, TOP_CLEARANCE + (h - TOP_CLEARANCE - 84 - cardH) / 2, cardW, cardH);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, UiTheme.ACCENT_SILVER);
            Player player = controller.getGame().getPlayer();
            GameAnimator animator = controller.getAnimator();

            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, "Skill", card.X + 28, card.Y + 44);
            SwRect back = new SwRect(card.X + card.Width - 180, card.Y + 16, 152, 32);
            UiTheme.drawFlatButton(g2, back, "[E / Esc] Back", back.Contains(hover), false,
                UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(back, controller.closeOverlay, null));

            SwRect stats = new SwRect(card.X + 28, card.Y + 74, card.Width - 56, 190);
            UiTheme.drawBox(g2, stats, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
            g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            int bonus = animator.getDisplayedPendingAttackBonus(player);
            string attack = player.getAttack() + (bonus > 0 ? " (+" + bonus + ")" : "");
            UiTheme.drawText(g2, "ATK " + attack + "    DEF " + player.getDefense(), stats.X + 20, stats.Y + 32);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            UiTheme.drawText(g2, "WP " + animator.getDisplayedWishdomPoints(player), stats.X + 20, stats.Y + 62);

            int slots = player.getSkillCapacity();
            int slotWidth = (stats.Width - 40 - 8 * (slots - 1)) / Math.Max(1, slots);
            for (int i = 0; i < slots; i++)
            {
                int slot = i;
                Skill skill = player.getEquippedSkill(i);
                SwRect target = new SwRect(stats.X + 20 + i * (slotWidth + 8), stats.Y + 76, slotWidth, 48);
                SwColor color = skill == null ? UiTheme.TEXT_MUTED : SkillStatusView.color(SkillStatusView.status(controller.getGame(), skill));
                UiTheme.drawBox(g2, target, UiTheme.BG_PANE, color);
                g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                g2.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g2, "[" + (i + 1) + "]", target.X + 8, target.Y + 22);
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                drawClippedString(g2, skill == null ? "Empty" : skill.getName(), target.X + 48, target.Y + 20, target.Width - 56);
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                g2.SetColor(color);
                drawClippedString(g2, skill == null ? "" : SkillStatusView.status(controller.getGame(), skill).text,
                    target.X + 48, target.Y + 40, target.Width - 56);
                hits.Add(new HitRegion(target, () => controller.equipSelectedSkill(slot), null));
            }

            const int barGap = 24;
            int barW = (stats.Width - 40 - barGap) / 2;
            paintSkillResourceBar(g2, stats.X + 20, stats.Y + 148, barW, "HP",
                animator.getDisplayedHp(player), animator.getDisplayedMaxHp(player),
                UiTheme.ACCENT_RED, UiTheme.ACCENT_RED_DARK);
            paintSkillResourceBar(g2, stats.X + 20 + barW + barGap, stats.Y + 148, barW, "Mana",
                animator.getDisplayedMana(player), animator.getDisplayedMaxMana(player),
                UiTheme.MANA_WHITE, UiTheme.MANA_TRACK);

            int bodyY = card.Y + 278;
            int paneW = (card.Width - 80) / 2;
            int bodyH = card.Height - 326;
            SwRect left = new SwRect(card.X + 28, bodyY, paneW, bodyH);
            SwRect right = new SwRect(left.X + left.Width + 24, bodyY, paneW, bodyH);
            UiTheme.drawBox(g2, left, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
            UiTheme.drawBox(g2, right, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
            paintSkillList(g2, left, controller, hover, hits);

            Skill selected = controller.getSelectedSkill();
            if (selected == null || !player.canSeeSkill(selected))
            {
                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_MUTED);
                int textY = right.Y + 74;
                foreach (string line in UiTheme.wrapText("Select a skill to view its details.", g2.GetFontMetrics(), right.Width - 40))
                {
                    UiTheme.drawText(g2, line, right.X + 20, textY);
                    textY += 24;
                }
            }
            else
            {
                bool learned = player.hasLearnedSkill(selected);
                SkillProgress progress = player.getSkillProgress(selected);
                int assignedKey = SkillStatusView.key(player, selected);
                string title = (assignedKey > 0 ? "[" + assignedKey + "] " : "")
                    + ((learned && progress != null && progress.getRank() > 1)
                        ? selected.getName() + " (Rank " + progress.getRank() + ")"
                        : selected.getName());
                g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
                g2.SetColor(UiTheme.ACCENT_SILVER);
                drawClippedString(g2, title, right.X + 20, right.Y + 54, right.Width - 40);
                g2.SetColor(UiTheme.BORDER_SUBTLE);
                g2.DrawLine(right.X + 20, right.Y + 66, right.X + right.Width - 20, right.Y + 66);
                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_PRIMARY);
                int textY = right.Y + 94;
                foreach (string line in UiTheme.wrapText(player.getSkillDescription(selected), g2.GetFontMetrics(), right.Width - 40))
                {
                    if (textY > right.Y + right.Height - 104) break;
                    UiTheme.drawText(g2, line, right.X + 20, textY);
                    textY += 24;
                }

                var skillStatus = SkillStatusView.status(controller.getGame(), selected);
                bool threatBlocked = !learned && controller.getGame().isInClosePursuitOrAdjacentThreat();
                bool assignOnlySlot = learned && assignedKey == 0 && slots == 1;
                bool enabled = (learned ? skillStatus.usable() || assignOnlySlot
                    : !threatBlocked && player.getWishdomPoints() >= selected.getWpCost())
                    && !animator.isInputLocked();
                string cost = learned
                    ? player.getSkillManaCost(selected) + " Mana  |  +" + player.getSkillPowerDisplay(selected) + " " + selected.getPowerLabel()
                    : selected.getWpCost() + " WP";
                string action = learned
                    ? (skillStatus.usable() ? "Use [" + assignedKey + "]" : skillStatus.text)
                    : threatBlocked ? "Threat nearby"
                    : player.getWishdomPoints() < selected.getWpCost() ? "Not enough WP" : "Unlock";
                if (learned && assignedKey == 0) action = assignOnlySlot ? "Assign to [1]" : "Press 1\u2013" + slots + " to assign";
                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_SECONDARY);
                UiTheme.drawText(g2, cost, right.X + 20, right.Y + right.Height - 80);
                SwRect button = new SwRect(right.X + 20, right.Y + right.Height - 64, right.Width - 40, 44);
                if (enabled)
                {
                    UiTheme.drawFlatButton(g2, button, action, button.Contains(hover), false,
                        UiTheme.ACCENT_SILVER, UiTheme.FONT_PIXEL_MED);
                    hits.Add(new HitRegion(button, controller.activateSelectedSkill, null));
                }
                else
                {
                    UiTheme.drawBox(g2, button, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
                    g2.SetFont(UiTheme.FONT_PIXEL_MED);
                    g2.SetColor(UiTheme.TEXT_MUTED);
                    drawCenteredString(g2, action, button.X, button.Width, button.Y + 29);
                }
            }

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.ACCENT_CYAN);
            string feedback = controller.getLastSkillFeedback();
            if (!string.IsNullOrEmpty(feedback))
                drawClippedString(g2, feedback, card.X + 28, card.Y + card.Height - 28, card.Width - 56);
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_MUTED);
            drawClippedString(g2, "Up/Down Select  |  " + (slots == 1 ? "1 Assign" : "1\u2013" + slots + " Assign") + "  |  E / Esc Back",
                card.X + 28, card.Y + card.Height - 10, card.Width - 56);
        }

        private void paintSkillList(ISwGraphics g2, SwRect pane, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            Player player = controller.getGame().getPlayer();
            var skills = controller.getSkillDisplayOrder();
            Skill selected = controller.getSelectedSkill();
            int[] tops = new int[skills.Count];
            int[] headers = new int[2];
            int[] counts = new int[2];
            int height = 0;
            int selectedTop = 0;
            for (int group = 0; group < 2; group++)
            {
                headers[group] = height;
                height += 32;
                for (int i = 0; i < skills.Count; i++)
                {
                    Skill skill = skills[i];
                    if (!player.canSeeSkill(skill) || player.hasLearnedSkill(skill) != (group == 0)) continue;
                    counts[group]++;
                    tops[i] = height;
                    if (selected != null && selected.getId() == skill.getId()) selectedTop = height;
                    height += 42;
                }
                if (counts[group] == 0) height += 30;
                height += 20;
            }

            SwRect area = new SwRect(pane.X + 20, pane.Y + 16, pane.Width - 40, pane.Height - 32);
            int maxScroll = Math.Max(0, height - area.Height);
            int scroll = Math.Min(maxScroll, Math.Max(0, selectedTop - (area.Height - 34) / 2));

            g2.PushState();
            g2.ClipRect(area);
            try
            {
                for (int group = 0; group < 2; group++)
                {
                    int y = area.Y + headers[group] - scroll;
                    g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    UiTheme.drawText(g2, group == 0 ? "Learned" : "Offered", area.X, y + 20);
                    if (counts[group] == 0)
                    {
                        g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                        g2.SetColor(UiTheme.TEXT_MUTED);
                        UiTheme.drawText(g2, group == 0 ? "No learned skills." : "None at this level.", area.X, y + 50);
                    }
                }
                for (int i = 0; i < skills.Count; i++)
                {
                    Skill skill = skills[i];
                    if (!player.canSeeSkill(skill)) continue;
                    SwRect row = new SwRect(area.X, area.Y + tops[i] - scroll, area.Width - 8, 34);
                    SwRect visible = row.Intersection(area);
                    if (visible.IsEmpty) continue;
                    bool isSelected = selected != null && selected.getId() == skill.getId();
                    UiTheme.drawBox(g2, row,
                        isSelected ? UiTheme.BG_BUTTON_ACTIVE : visible.Contains(hover) ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON,
                        isSelected ? UiTheme.ACCENT_SILVER : UiTheme.BORDER_SUBTLE);
                    g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                    g2.SetColor(UiTheme.ACCENT_SILVER);
                    SkillProgress prog = player.getSkillProgress(skill);
                    string rankTag = prog != null && prog.getRank() > 1 ? " (R" + prog.getRank() + ")" : "";
                    string label = skill.getName() + rankTag + (!player.hasViewedSkill(skill) ? " [NEW]" : "");
                    int key = SkillStatusView.key(player, skill);
                    drawClippedString(g2, label, row.X + 10, row.Y + 23, row.Width - 20 - (key > 0 ? 44 : 0));
                    if (key > 0)
                    {
                        g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                        g2.SetColor(UiTheme.ACCENT_CYAN);
                        UiTheme.drawText(g2, "[" + key + "]", row.X + row.Width - 40, row.Y + 23);
                    }
                    string skillId = skill.getId();
                    hits.Add(new HitRegion(visible, () => controller.selectSkill(skillId), null));
                }
            }
            finally
            {
                g2.PopState();
            }

            if (maxScroll > 0)
            {
                int thumbH = Math.Max(24, area.Height * area.Height / height);
                g2.SetColor(UiTheme.ACCENT_SILVER);
                g2.FillRect(pane.X + pane.Width - 9, area.Y + (area.Height - thumbH) * scroll / maxScroll, 3, thumbH);
            }
        }

        private static void paintSkillResourceBar(ISwGraphics g2, int x, int labelY, int width, string name,
            int current, int maximum, SwColor fill, SwColor track)
        {
            g2.SetFont(UiTheme.FONT_PIXEL_BODY);
            g2.SetColor(fill);
            UiTheme.drawText(g2, name + " " + current + "/" + maximum, x, labelY);
            SwRect bar = new SwRect(x, labelY + 14, width, 18);
            UiTheme.drawBox(g2, bar, track, UiTheme.BORDER_STRONG);
            double fraction = Math.Max(0.0, Math.Min(1.0, (double)current / Math.Max(1, maximum)));
            int fillWidth = (int)Math.Round((width - 2) * fraction);
            if (fillWidth > 0)
            {
                g2.SetColor(fill);
                g2.FillRect(bar.X + 1, bar.Y + 1, fillWidth, bar.Height - 2);
            }
        }

        // ==================== LOG OVERLAY (F3) ====================

        private void paintLog(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            int cardW = Math.Min(920, Math.Max(780, w - 56));
            int cardH = Math.Min(600, Math.Max(480, h - 104));
            SwRect card = modalRect(w, h, cardW, cardH);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, UiTheme.BORDER_STRONG);

            var entries = controller.getMessageFeed().getJournalEntries();

            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, "Log", card.X + 22, card.Y + 38);

            Game logGame = controller.getGame();
            DungeonMap logMap = logGame.getMap();
            string seedMeta = "Seed: " + logGame.getSeedCode() + "  |  "
                + logMap.getWidth() + "x" + logMap.getHeight() + " (" + logMap.getSizeLabel() + ")";
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            drawClippedString(g2, seedMeta, card.X + 92, card.Y + 36, card.Width - 280);

            SwRect closeBtn = new SwRect(card.X + card.Width - 172, card.Y + 14, 150, 32);
            UiTheme.drawFlatButton(g2, closeBtn, "[F3 / Esc] Back", closeBtn.Contains(hover), false, UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(closeBtn, controller.closeOverlay, null));

            SwRect logPane = new SwRect(card.X + 20, card.Y + 58, card.Width - 40, card.Height - 116);
            UiTheme.drawBox(g2, logPane, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);

            SwRect? oldClip = g2.GetClip();
            g2.ClipRect(new SwRect(logPane.X + 4, logPane.Y + 4, logPane.Width - 8, logPane.Height - 8));

            g2.SetFont(UiTheme.FONT_PIXEL_BODY);
            SwFontMetrics fm = g2.GetFontMetrics();
            const int textLeftOffset = 74;
            int maxTextW = logPane.Width - textLeftOffset - 16;

            if (entries.Count == 0)
            {
                g2.SetColor(UiTheme.TEXT_MUTED);
                UiTheme.drawText(g2, "No messages yet.", logPane.X + 16, logPane.Y + 34);
            }
            else
            {
                int scrollFromBottom = controller.getJournalScrollFromBottom();
                int endIdx = Math.Max(0, entries.Count - 1 - scrollFromBottom);
                int y = logPane.Y + logPane.Height - 12;

                for (int i = endIdx; i >= 0 && y > logPane.Y + 10; i--)
                {
                    MessageFeed.Entry entry = entries[i];
                    var wrapped = UiTheme.wrapText(entry.text, fm, maxTextW);
                    int lineCount = Math.Max(1, wrapped.Count);
                    int blockH = lineCount * 24 + 10;
                    int topY = y - blockH;
                    if (topY < logPane.Y + 4 && i != endIdx) break;

                    g2.SetColor(new SwColor(30, 38, 52));
                    g2.DrawLine(logPane.X + 10, y + 2, logPane.X + logPane.Width - 10, y + 2);

                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_MUTED);
                    string tag = "#" + entry.actionNumber.ToString("D3");
                    UiTheme.drawText(g2, tag, logPane.X + 14, topY + 21);

                    g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                    g2.SetColor(UiTheme.colorForFeedKind(entry.kind));
                    int lineY = topY + 21;
                    for (int li = 0; li < wrapped.Count; li++)
                    {
                        UiTheme.drawText(g2, wrapped[li], logPane.X + textLeftOffset, lineY);
                        lineY += 24;
                    }
                    y = topY - 4;
                }
            }
            g2.SetClip(oldClip);

            int btnY = card.Y + card.Height - 46;
            SwRect olderBtn = new SwRect(card.X + 20, btnY, 96, 32);
            SwRect newerBtn = new SwRect(card.X + 126, btnY, 96, 32);
            UiTheme.drawFlatButton(g2, olderBtn, "Older", olderBtn.Contains(hover), false, null, UiTheme.FONT_PIXEL_SMALL_BOLD);
            UiTheme.drawFlatButton(g2, newerBtn, "Newer", newerBtn.Contains(hover), false, null, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(olderBtn, () => controller.scrollJournal(3), null));
            hits.Add(new HitRegion(newerBtn, () => controller.scrollJournal(-3), null));

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_MUTED);
            drawClippedString(g2, "Up/Down Scroll  |  F3 / Esc Back", card.X + 240, btnY + 22, card.Width - 260);
        }

        // ==================== RISK CONFIRMATION OVERLAY ====================

        private void paintRiskConfirm(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            Game game = controller.getGame();
            Player player = game.getPlayer();
            RiskPrompt prompt = game.getActiveRiskPrompt();

            int modalW = Math.Min(680, Math.Max(600, w - 64));
            int modalH = Math.Min(344, Math.Max(312, h - TOP_CLEARANCE - 140));
            SwRect card = modalRect(w, h, modalW, modalH);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, UiTheme.RISK_CURSE_ACCENT);

            g2.SetColor(UiTheme.RISK_CURSE_ACCENT);
            g2.FillRect(card.X + 2, card.Y + 2, card.Width - 4, 4);

            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(UiTheme.RISK_CURSE_ACCENT);
            UiTheme.drawText(g2, "Cursed Chest", card.X + 24, card.Y + 40);

            if (prompt == null) return;
            CurseSpec curse = prompt.getCurse();
            bool affordable = prompt.canAfford(player);

            int boxY = card.Y + 58;
            int boxH = card.Height - 166;
            const int gap = 16;
            int colW = (card.Width - 48 - gap) / 2;
            SwRect costBox = new SwRect(card.X + 24, boxY, colW, boxH);
            SwRect rewardBox = new SwRect(costBox.X + colW + gap, boxY, colW, boxH);

            UiTheme.drawBox(g2, costBox, UiTheme.RISK_CURSE_BG, affordable ? UiTheme.ACCENT_RED : UiTheme.BORDER_STRONG);
            UiTheme.drawBox(g2, rewardBox, UiTheme.BG_PANE, UiTheme.ACCENT_GOLD);

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.RISK_CURSE_ACCENT);
            UiTheme.drawText(g2, curse.getCostType().getSealName(), costBox.X + 14, costBox.Y + 26);

            g2.SetFont(UiTheme.FONT_PIXEL_HERO);
            g2.SetColor(curse.getCostType() == CurseCostType.HP ? UiTheme.ACCENT_RED : UiTheme.MANA_WHITE);
            drawCenteredString(g2, curse.formatCostLabel(), costBox.X + 8, costBox.Width - 16, costBox.Y + 76);

            g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            drawCenteredString(g2, prompt.getResourcePreview(player), costBox.X + 8, costBox.Width - 16, costBox.Y + 114);

            if (!affordable)
            {
                string req = curse.getCostType() == CurseCostType.HP
                    ? "Requires > " + curse.getCostAmount() + " HP"
                    : "Requires " + curse.getCostAmount() + " Mana";
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g2.SetColor(UiTheme.ACCENT_RED);
                drawCenteredString(g2, req, costBox.X + 10, costBox.Width - 20, costBox.Y + boxH - 18);
            }

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.ACCENT_GOLD);
            UiTheme.drawText(g2, "Improved Reward", rewardBox.X + 14, rewardBox.Y + 26);

            g2.SetFont(UiTheme.FONT_PIXEL_LARGE);
            g2.SetColor(UiTheme.RARITY_RARE);
            drawCenteredString(g2, prompt.getGuaranteeHeadline(), rewardBox.X + 8, rewardBox.Width - 16, rewardBox.Y + 68);

            g2.SetFont(UiTheme.FONT_PIXEL_BODY);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            var gLines = UiTheme.wrapText(prompt.getGuaranteeBody(), g2.GetFontMetrics(), rewardBox.Width - 28);
            int gy = rewardBox.Y + 102;
            for (int li = 0; li < gLines.Count; li++)
            {
                if (gy > rewardBox.Y + rewardBox.Height - 12) break;
                UiTheme.drawText(g2, gLines[li], rewardBox.X + 14, gy);
                gy += 22;
            }

            string feedback = controller.getLastRiskFeedback();
            if (!string.IsNullOrEmpty(feedback))
            {
                g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g2.SetColor(UiTheme.ACCENT_RED);
                drawClippedString(g2, feedback, card.X + 24, card.Y + card.Height - 92, card.Width - 48);
            }

            int btnY = card.Y + card.Height - 80;
            int btnW = (card.Width - 48 - gap) / 2;
            SwRect confirmBtn = new SwRect(card.X + 24, btnY, btnW, 44);
            SwRect declineBtn = new SwRect(confirmBtn.X + btnW + gap, btnY, btnW, 44);

            if (affordable)
            {
                UiTheme.drawFlatButton(g2, confirmBtn, "Pay " + curse.formatCostLabel() + " & Open [Enter]",
                    confirmBtn.Contains(hover), false, UiTheme.RISK_CURSE_ACCENT, UiTheme.FONT_PIXEL_MED);
                hits.Add(new HitRegion(confirmBtn, () => controller.confirmRiskPrompt(), null));
            }
            else
            {
                UiTheme.drawBox(g2, confirmBtn, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
                g2.SetFont(UiTheme.FONT_PIXEL_MED);
                g2.SetColor(UiTheme.TEXT_MUTED);
                drawCenteredString(g2, "Cannot Afford", confirmBtn.X, confirmBtn.Width, confirmBtn.Y + 29);
            }

            UiTheme.drawFlatButton(g2, declineBtn, "Leave [Esc]",
                declineBtn.Contains(hover), false, UiTheme.ACCENT_CYAN, UiTheme.FONT_PIXEL_MED);
            hits.Add(new HitRegion(declineBtn, () => controller.declineRiskPrompt(), null));

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_MUTED);
            drawCenteredString(g2, "Enter / Y Pay & Open  |  Esc / N Leave",
                card.X + 16, card.Width - 32, card.Y + card.Height - 14);
        }

        // ==================== PAUSE OVERLAY ====================

        private void paintPause(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            SwRect card = modalRect(w, h, 420, 410);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, UiTheme.BORDER_STRONG);

            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            drawCenteredString(g2, "Paused", card.X, card.Width, card.Y + 48);

            string[] labels = { "Resume", "Restart", "Quit" };
            SwColor[] accents = { UiTheme.ACCENT_CYAN, UiTheme.ACCENT_GOLD, UiTheme.ACCENT_RED };

            int selected = controller.getPauseSelectionIndex();
            int btnY = card.Y + 82;
            for (int i = 0; i < labels.Length; i++)
            {
                SwRect btn = new SwRect(card.X + 48, btnY + i * 60, card.Width - 96, 44);
                bool hov = btn.Contains(hover);
                bool act = i == selected;
                UiTheme.drawFlatButton(g2, btn, labels[i], hov, act, accents[i], UiTheme.FONT_PIXEL_MED);
                int option = i;
                hits.Add(new HitRegion(btn, () => controller.activatePauseOption(option), null));
            }

            SwRect sound = new SwRect(card.X + 28, card.Y + 264, card.Width - 56, 122);
            paintSoundControls(g2, sound, controller, hover, hits);
        }

        private static void paintSoundControls(ISwGraphics g2, SwRect sound, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            bool muted = controller.isSoundMuted();
            int volume = controller.getSoundVolume();
            int x = sound.X + 14;
            int right = sound.X + sound.Width - 14;
            UiTheme.drawBox(g2, sound, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);

            g2.SetFont(UiTheme.FONT_PIXEL_MED);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, "Sound", x, sound.Y + 34);

            SwRect muteButton = new SwRect(right - 128, sound.Y + 12, 128, 32);
            UiTheme.drawFlatButton(g2, muteButton, muted ? "Unmute [M]" : "Mute [M]",
                muteButton.Contains(hover), false, UiTheme.ACCENT_SILVER, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(muteButton, controller.toggleSoundMuted, null));

            SwRect lower = new SwRect(x, sound.Y + 54, 36, 34);
            SwRect raise = new SwRect(right - 36, lower.Y, 36, lower.Height);
            UiTheme.drawFlatButton(g2, lower, "-", lower.Contains(hover), false, UiTheme.ACCENT_SILVER, UiTheme.FONT_PIXEL_MED);
            UiTheme.drawFlatButton(g2, raise, "+", raise.Contains(hover), false, UiTheme.ACCENT_SILVER, UiTheme.FONT_PIXEL_MED);
            hits.Add(new HitRegion(lower, () => controller.adjustSoundVolume(-10), null));
            hits.Add(new HitRegion(raise, () => controller.adjustSoundVolume(10), null));

            int meterX = lower.X + lower.Width + 12;
            int meterWidth = raise.X - 12 - meterX;
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            drawCenteredString(g2, "Volume " + volume + "%", meterX, meterWidth, sound.Y + 68);
            SwRect meter = new SwRect(meterX, sound.Y + 75, meterWidth, 10);
            UiTheme.drawBox(g2, meter, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
            int fillWidth = (meter.Width - 2) * volume / 100;
            g2.SetColor(muted ? UiTheme.TEXT_MUTED : UiTheme.ACCENT_SILVER);
            g2.FillRect(meter.X + 1, meter.Y + 1, fillWidth, meter.Height - 2);

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            drawCenteredString(g2, "Left / Right adjust volume", x, right - x, sound.Y + 108);
        }

        // ==================== VICTORY / GAME OVER ====================

        private void paintVictory(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            paintEndCard(g2, w, h, controller, hover, hits,
                "FLOOR 1 COMPLETE", "You descend from the Sunken Ward.", UiTheme.ACCENT_GOLD);
        }

        private void paintGameOver(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover, List<HitRegion> hits)
        {
            paintEndCard(g2, w, h, controller, hover, hits,
                "YOU HAVE FALLEN", "Defeated in the Sunken Ward.", UiTheme.ACCENT_RED);
        }

        private void paintEndCard(ISwGraphics g2, int w, int h, GameController controller, SwPoint? hover,
            List<HitRegion> hits, string title, string subtitle, SwColor accent)
        {
            SwRect card = modalRect(w, h, 640, 444);
            UiTheme.drawRetroFrame(g2, card, UiTheme.BG_CARD, accent);

            g2.SetColor(accent);
            g2.FillRect(card.X + 2, card.Y + 2, card.Width - 4, 4);

            g2.SetFont(UiTheme.FONT_PIXEL_HERO);
            g2.SetColor(accent);
            drawCenteredString(g2, title, card.X, card.Width, card.Y + 56);

            g2.SetFont(UiTheme.FONT_PIXEL_BODY);
            g2.SetColor(UiTheme.TEXT_SECONDARY);
            drawCenteredString(g2, subtitle, card.X, card.Width, card.Y + 88);

            Game game = controller.getGame();
            Player p = game.getPlayer();
            DungeonMap m = game.getMap();

            SwRect summary = new SwRect(card.X + 26, card.Y + 108, card.Width - 52, 224);
            UiTheme.drawBox(g2, summary, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);

            var unlocked = game.getUnlockedDoorOrder();
            string doorsList = unlocked.Count == 0 ? "None" : string.Join(", ", unlocked);

            string[] lines =
            {
                $"Seed: {game.getSeedCode()}   Map: {m.getWidth()}x{m.getHeight()} ({m.getSizeLabel()})",
                $"Position: ({p.getX()}, {p.getY()})   Level: {p.getLevel()}   EXP: {p.getExp()}/{p.getExpThreshold()}",
                $"HP: {p.getHp()}/{p.getMaxHp()}   ATK: {p.getAttackDisplay()}   DEF: {p.getDefense()}",
                $"Doors Unlocked ({unlocked.Count}/{m.getDoors().Count}): {doorsList}",
                $"Goblins Defeated: {game.getDefeatedEnemyCoords().Count} / {m.getEnemies().Count}",
                $"Discovered: {m.getDiscoveredCount()}   Turns: {game.getWorldTurn()}   Actions: {game.getCommandCount()}"
            };

            g2.SetFont(UiTheme.FONT_PIXEL_BODY);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            int ly = summary.Y + 32;
            for (int i = 0; i < lines.Length; i++)
            {
                drawClippedString(g2, lines[i], summary.X + 16, ly, summary.Width - 32);
                ly += 32;
            }

            int btnY = card.Y + card.Height - 72;
            int btnW = (card.Width - 68) / 2;
            SwRect restartBtn = new SwRect(card.X + 26, btnY, btnW, 44);
            SwRect quitBtn = new SwRect(card.X + 42 + btnW, btnY, btnW, 44);

            UiTheme.drawFlatButton(g2, restartBtn, "Restart [R]", restartBtn.Contains(hover), false, UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_MED);
            UiTheme.drawFlatButton(g2, quitBtn, "Pause [Esc]", quitBtn.Contains(hover), false, UiTheme.ACCENT_RED, UiTheme.FONT_PIXEL_MED);

            hits.Add(new HitRegion(restartBtn, controller.restartGame, null));
            hits.Add(new HitRegion(quitBtn, controller.openPause, null));
        }

        private static SwRect modalRect(int w, int h, int rw, int rh)
        {
            int clampedW = Math.Min(rw, w - 24);
            int clampedH = Math.Min(rh, h - TOP_CLEARANCE - 16);
            int x = Math.Max(12, (w - clampedW) / 2);
            int y = Math.Max(TOP_CLEARANCE, TOP_CLEARANCE + (h - TOP_CLEARANCE - clampedH) / 2);
            return new SwRect(x, y, clampedW, clampedH);
        }

        private static void drawCenteredString(ISwGraphics g2, string text, int x, int width, int baselineY)
        {
            SwFontMetrics fm = g2.GetFontMetrics();
            int tx = x + (width - UiTheme.textWidth(fm, text)) / 2;
            UiTheme.drawText(g2, text, tx, baselineY);
        }

        private static void drawClippedString(ISwGraphics g2, string text, int x, int y, int maxWidth)
        {
            SwFontMetrics fm = g2.GetFontMetrics();
            if (UiTheme.textWidth(fm, text) <= maxWidth)
            {
                UiTheme.drawText(g2, text, x, y);
                return;
            }
            const string ellipsis = "..";
            int limit = maxWidth - UiTheme.textWidth(fm, ellipsis);
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (UiTheme.textWidth(fm, sb.ToString() + text[i]) > limit) break;
                sb.Append(text[i]);
            }
            UiTheme.drawText(g2, sb.Append(ellipsis).ToString(), x, y);
        }
    }
}
