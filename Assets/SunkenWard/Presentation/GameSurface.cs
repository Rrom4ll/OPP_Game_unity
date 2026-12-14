using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Skill;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// Pure C# gameplay surface implementing the exact Layout B of <c>dungeon.swing.GamePanel</c>:
    /// - 44px slim flat top strip (Floor/zone left, facing indicator center, plain pixel links right)
    /// - Large first-person 2.5D ASCII scene viewport via <see cref="SceneRenderer"/>
    /// - Lower-center contextual hint, lower-left 4s toast stack, boss bar, thorn warning
    /// - Optional 38px skill/class-technique strip + 68px flat bottom HP/Mana/EXP/Equipment HUD
    /// - Modal overlays via <see cref="OverlayRenderer"/> with clickable hit regions
    /// </summary>
    public sealed class GameSurface
    {
        public const int PREFERRED_WIDTH = 1280;
        public const int PREFERRED_HEIGHT = 800;
        public const int MIN_WIDTH = 1024;
        public const int MIN_HEIGHT = 720;

        public const int TOP_BAR_HEIGHT = 44;
        public const int BOTTOM_HUD_HEIGHT = 68;

        private readonly GameController _controller;
        private readonly SceneRenderer _sceneRenderer;
        private readonly OverlayRenderer _overlayRenderer;
        private readonly List<OverlayRenderer.HitRegion> _hitRegions = new List<OverlayRenderer.HitRegion>();
        private SwPoint? _hoverPoint;

        public GameSurface() : this(new GameController())
        {
        }

        public GameSurface(GameController controller)
        {
            _controller = controller;
            _sceneRenderer = new SceneRenderer();
            _overlayRenderer = new OverlayRenderer();
        }

        public GameController getController() => _controller;
        public Game getGame() => _controller.getGame();
        public PresentationState getPresentation() => _controller.getPresentation();
        public SceneRenderer getSceneRenderer() => _sceneRenderer;

        public void advanceSimulation(double dtSeconds) => _controller.tick(dtSeconds);
        public void completeAnimations() => _controller.completeAnimations();

        public bool onKeyPressed(string keyId) => _controller.onKeyPressed(keyId);
        public void onKeyReleased(string keyId) => _controller.onKeyReleased(keyId);
        public void clearHeldKeys() => _controller.clearHeldKeys();

        public void onPointerMoved(SwPoint? pt) => _hoverPoint = pt;

        public bool isHoveringInteractive()
        {
            if (!_hoverPoint.HasValue) return false;
            SwPoint pt = _hoverPoint.Value;
            for (int i = _hitRegions.Count - 1; i >= 0; i--)
            {
                if (_hitRegions[i].bounds.Contains(pt)) return true;
            }
            return false;
        }

        public void onMouseClick(SwPoint pt, int clickCount)
        {
            if (_controller.isQuitRequested()) return;
            for (int i = _hitRegions.Count - 1; i >= 0; i--)
            {
                OverlayRenderer.HitRegion region = _hitRegions[i];
                if (region.bounds.Contains(pt))
                {
                    if (clickCount >= 2 && region.onDoubleClick != null)
                        region.onDoubleClick();
                    else
                        region.onClick?.Invoke();
                    return;
                }
            }
        }

        public void onMouseWheel(int wheelRotation)
        {
            if (wheelRotation == 0) return;
            OverlayMode ov = _controller.getOverlay();
            if (ov == OverlayMode.JOURNAL) _controller.scrollJournal(wheelRotation < 0 ? 3 : -3);
            else if (ov == OverlayMode.INVENTORY_CHOICE) _controller.selectInventoryReplacement(_controller.getInventoryChoiceIndex() + (wheelRotation > 0 ? 1 : -1));
            else if (ov == OverlayMode.CHARACTER) _controller.selectGear(_controller.gearIndex() + (wheelRotation > 0 ? 1 : -1));
            else if (ov == OverlayMode.INVENTORY) _controller.moveInventorySelection(wheelRotation > 0 ? 1 : -1);
            else if (ov == OverlayMode.FUSION) _controller.selectFusionRow(_controller.getFusionSelection() + (wheelRotation > 0 ? 1 : -1));
            else if (ov == OverlayMode.TRADE) _controller.selectMerchantRow(_controller.getMerchantSelection() + (wheelRotation > 0 ? 1 : -1));
            else if (ov == OverlayMode.SKILLS) _controller.moveSkillSelection(wheelRotation > 0 ? 1 : -1);
        }

        private int classTechniqueCount()
        {
            return _controller.getGame().getPlayer().getAdventurerClass() switch
            {
                AdventurerClass.VANGUARD => 1,
                AdventurerClass.ARCANIST => 1,
                AdventurerClass.DUELIST => 2,
                _ => 0
            };
        }

        private int skillStripHeight()
        {
            return _controller.getGame().getPlayer().getEquippedSkillIds().Count == 0 && classTechniqueCount() == 0 ? 0 : 38;
        }

        public SwRect computeSceneViewport(int w, int h)
        {
            int sceneH = Math.Max(120, h - TOP_BAR_HEIGHT - BOTTOM_HUD_HEIGHT - skillStripHeight());
            return new SwRect(0, TOP_BAR_HEIGHT, Math.Max(200, w), sceneH);
        }

        public void paint(ISwGraphics g2, int w, int h)
        {
            if (w <= 0 || h <= 0) return;
            g2.PushState();
            try
            {
                _hitRegions.Clear();
                OverlayMode activeOverlay = _controller.getOverlay();

                if (activeOverlay == OverlayMode.MAP)
                {
                    _overlayRenderer.paintOverlay(g2, w, h, _controller, _hoverPoint, _hitRegions);
                    return;
                }

                // 1. Live first-person ASCII scene
                SwRect sceneViewport = computeSceneViewport(w, h);
                g2.SetColor(SwColor.Black);
                g2.FillRect(0, 0, w, h);
                _sceneRenderer.paint(g2, sceneViewport, _controller.getGame(), _controller.getPresentation());

                // 2. Floating scene HUD affordances
                paintToastStack(g2, sceneViewport);
                paintContextHint(g2, sceneViewport);
                paintBossStatus(g2, sceneViewport);
                if (activeOverlay == OverlayMode.NONE) paintThornWarning(g2, sceneViewport);

                // 3. Flat bottom HP/Mana/EXP HUD
                paintBottomHud(g2, w, h);

                // 4. Active modal overlay + top bar
                if (activeOverlay != OverlayMode.NONE)
                {
                    _hitRegions.Clear();
                    _overlayRenderer.paintOverlay(g2, w, h, _controller, _hoverPoint, _hitRegions);
                    bool topLinksActive = activeOverlay != OverlayMode.VICTORY
                        && activeOverlay != OverlayMode.GAME_OVER
                        && activeOverlay != OverlayMode.BOSS_INTRO
                        && activeOverlay != OverlayMode.REWARD
                        && activeOverlay != OverlayMode.TRADE
                        && activeOverlay != OverlayMode.FUSION
                        && activeOverlay != OverlayMode.RISK_CONFIRM;
                    paintTopBar(g2, w, topLinksActive);
                }
                else
                {
                    paintTopBar(g2, w, true);
                }
            }
            finally
            {
                g2.PopState();
            }
        }

        private void paintThornWarning(ISwGraphics g2, SwRect scene)
        {
            Game game = _controller.getGame();
            Player player = game.getPlayer();
            DungeonMap map = game.getMap();
            if (!map.isThornWarning(player.getX(), player.getY())) return;
            const string text = "THORNS  |  STEP OFF THIS TILE";
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            int width = UiTheme.textWidth(g2.GetFontMetrics(), text) + 28;
            int x = scene.X + (scene.Width - width) / 2;
            int y = scene.Y + 12;
            g2.SetColor(new SwColor(38, 17, 26, 240));
            g2.FillRect(x, y, width, 28);
            g2.SetColor(UiTheme.THORN_WARNING);
            g2.DrawRect(x, y, width, 28);
            UiTheme.drawText(g2, text, x + 14, y + 19);
        }

        private void paintBossStatus(ISwGraphics g2, SwRect scene)
        {
            DungeonMap map = _controller.getGame().getMap();
            var boss = map.getBoss();
            if (boss == null || !boss.isAlive()) return;

            var dragonArena = map.getDragonArena();
            var wardenArena = map.getWardenArena();
            var treantArena = map.getTreantArena();
            string status = treantArena != null ? treantArena.getStatus()
                : dragonArena != null ? dragonArena.getStatus(boss)
                : (wardenArena != null && boss.isWindingUp() ? wardenArena.getStatus(boss) : null);
            string effects = boss.statusSuffix(_controller.getGame().getWorldTurn());
            int width = Math.Min(string.IsNullOrEmpty(effects) ? 344 : 490, scene.Width - 16);
            if (width < 180) return;
            int x = scene.X + (scene.Width - width) / 2;
            int y = scene.Y + 10;
            g2.SetColor(new SwColor(15, 17, 24, 238));
            g2.FillRect(x, y, width, status == null ? 38 : 54);
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            SwFontMetrics fm = g2.GetFontMetrics();
            string title = boss.getName().ToUpperInvariant() + "  " + boss.getHp() + "/" + boss.getMaxHp() + effects;
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, title, x + (width - UiTheme.textWidth(fm, title)) / 2, y + 19);
            g2.SetColor(new SwColor(64, 46, 47));
            g2.FillRect(x + 14, y + 26, width - 28, 4);
            bool enraged = (wardenArena != null && wardenArena.isEnraged(boss))
                || (treantArena != null && treantArena.isEnraged(boss));
            g2.SetColor(dragonArena != null || enraged ? new SwColor(246, 84, 68)
                : treantArena != null ? UiTheme.ACCENT_GREEN : new SwColor(213, 153, 91));
            g2.FillRect(x + 14, y + 26, (width - 28) * boss.getHp() / Math.Max(1, boss.getMaxHp()), 4);
            if (status != null)
            {
                g2.SetColor(boss.isWindingUp() ? UiTheme.ACCENT_GOLD : UiTheme.TEXT_SECONDARY);
                UiTheme.drawText(g2, status, x + (width - UiTheme.textWidth(fm, status)) / 2, y + 44);
            }
        }

        // ==================== TOP BAR ====================

        private void paintTopBar(ISwGraphics g2, int w, bool registerHits)
        {
            g2.SetColor(UiTheme.BG_BAR);
            g2.FillRect(0, 0, w, TOP_BAR_HEIGHT);
            g2.SetColor(UiTheme.BORDER_SUBTLE);
            g2.DrawLine(0, TOP_BAR_HEIGHT - 1, w, TOP_BAR_HEIGHT - 1);

            Game game = _controller.getGame();
            Player p = game.getPlayer();
            DungeonMap map = game.getMap();

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            string floorStr = "FLOOR " + game.getFloorNumber();
            SwFontMetrics flFm = g2.GetFontMetrics();
            int topBaseline = (TOP_BAR_HEIGHT - flFm.Height) / 2 + flFm.Ascent;
            g2.SetColor(UiTheme.ACCENT_GOLD);
            UiTheme.drawText(g2, floorStr, 16, topBaseline);

            string zoneName = map.getZoneName(p.getX(), p.getY());
            int zoneX = 16 + UiTheme.textWidth(flFm, floorStr) + 16;

            int linksLeftX = paintTopBarLinks(g2, w, topBaseline, registerHits);
            Direction dir = p.getDirection();
            string curDir = dir.getLabel() + " " + dir.getMarker();
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            SwFontMetrics cfm = g2.GetFontMetrics();
            int textW = UiTheme.textWidth(cfm, curDir);
            int zoneWidth = Math.Max(0, linksLeftX - zoneX - textW - 40);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            if (zoneWidth > 24) drawFittedText(g2, zoneName, zoneX, topBaseline, zoneWidth);
            int leftEdgeEnd = zoneX + Math.Min(UiTheme.textWidth(flFm, zoneName), zoneWidth) + 14;
            int availW = linksLeftX - leftEdgeEnd - 16;
            if (availW < textW + 8)
            {
                curDir = dir.getLabel().Substring(0, 1) + " " + dir.getMarker();
                textW = UiTheme.textWidth(cfm, curDir);
            }
            if (availW >= textW + 8)
            {
                int idealX = (w - textW) / 2;
                int minX = leftEdgeEnd + 8;
                int maxX = linksLeftX - textW - 8;
                int drawX = Math.Max(minX, Math.Min(maxX, idealX));
                g2.SetColor(UiTheme.ACCENT_CYAN);
                UiTheme.drawText(g2, curDir, drawX, topBaseline);
            }
        }

        private int paintTopBarLinks(ISwGraphics g2, int w, int baselineY, bool registerHits)
        {
            string[] labels = w < 920
                ? new[] { "[E]", "[I]", "[P] Gear", "[M]", "[F3]" }
                : w < 1160
                    ? new[] { "[E] Skill", "[I] Bag", "[P] Gear", "[M] Map", "[F3] Log" }
                    : new[] { "[E] Skill", "[I] Inventory", "[P] Character", "[M] Map", "[F3] Log" };
            OverlayMode[] modes =
            {
                OverlayMode.SKILLS, OverlayMode.INVENTORY, OverlayMode.CHARACTER, OverlayMode.MAP, OverlayMode.JOURNAL
            };

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            SwFontMetrics fm = g2.GetFontMetrics();
            OverlayMode current = _controller.getOverlay();

            int linkGap = w < 1150 ? 16 : 22;
            int rightX = w - 16;

            for (int i = labels.Length - 1; i >= 0; i--)
            {
                string label = labels[i];
                int textW = UiTheme.textWidth(fm, label);
                int lx = rightX - textW;
                SwRect hitBox = new SwRect(lx - 6, 3, textW + 12, TOP_BAR_HEIGHT - 6);
                bool active = current == modes[i];
                bool hovered = registerHits && hitBox.Contains(_hoverPoint);

                if (active) g2.SetColor(UiTheme.ACCENT_CYAN);
                else if (hovered) g2.SetColor(SwColor.White);
                else g2.SetColor(UiTheme.TEXT_SECONDARY);
                UiTheme.drawText(g2, label, lx, baselineY);

                if (registerHits)
                {
                    OverlayMode target = modes[i];
                    _hitRegions.Add(new OverlayRenderer.HitRegion(hitBox, () => _controller.toggleOverlay(target), null));
                }
                rightX = lx - linkGap;
            }
            return rightX + linkGap;
        }

        // ==================== FLOATING SCENE HUD ====================

        private void paintContextHint(ISwGraphics g2, SwRect scene)
        {
            GameController.ContextHint hint = _controller.getFrontContextHint();
            if (hint == null) return;

            g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            SwFontMetrics titleFm = g2.GetFontMetrics();
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            SwFontMetrics actFm = g2.GetFontMetrics();

            int contentW = Math.Max(UiTheme.textWidth(titleFm, hint.title), UiTheme.textWidth(actFm, hint.actionText));
            int boxW = Math.Min(scene.Width - 32, Math.Max(240, contentW + 30));
            int boxH = 56;
            int bx = scene.X + (scene.Width - boxW) / 2;
            int by = scene.Y + scene.Height - boxH - 12;
            SwRect box = new SwRect(bx, by, boxW, boxH);

            UiTheme.drawBox(g2, box, UiTheme.BG_PILL, hint.accentColor);

            g2.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            int tx = box.X + (box.Width - UiTheme.textWidth(titleFm, hint.title)) / 2;
            UiTheme.drawText(g2, hint.title, tx, box.Y + 24);

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g2.SetColor(hint.accentColor);
            int ax = box.X + (box.Width - UiTheme.textWidth(actFm, hint.actionText)) / 2;
            UiTheme.drawText(g2, hint.actionText, ax, box.Y + 46);
        }

        private void paintToastStack(ISwGraphics g2, SwRect scene)
        {
            var toasts = _controller.getMessageFeed().getActiveToasts();
            if (toasts.Count == 0) return;

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            SwFontMetrics fm = g2.GetFontMetrics();

            int maxToastW = Math.Min(500, Math.Max(290, scene.Width / 2 - 165));
            int x = scene.X + 12;
            int bottomY = scene.Y + scene.Height - 12;

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                MessageFeed.Entry entry = toasts[i];
                float alpha = entry.getOpacity();
                if (alpha <= 0.02f) continue;

                var lines = UiTheme.wrapText(entry.text, fm, maxToastW - 24);
                if (lines.Count == 0) continue;

                int textW = 0;
                for (int li = 0; li < lines.Count; li++)
                {
                    textW = Math.Max(textW, UiTheme.textWidth(fm, lines[li]));
                }
                int boxW = Math.Min(maxToastW, textW + 24);
                int boxH = lines.Count * 21 + 10;
                int py = bottomY - boxH;
                if (py < scene.Y + 10) break;

                SwColor accent = UiTheme.colorForFeedKind(entry.kind);
                SwRect box = new SwRect(x, py, boxW, boxH);
                UiTheme.drawBox(g2, box, UiTheme.withAlpha(UiTheme.BG_PILL, alpha),
                    UiTheme.withAlpha(UiTheme.BORDER_SUBTLE, alpha));

                g2.SetColor(UiTheme.withAlpha(accent, alpha));
                g2.FillRect(box.X + 1, box.Y + 1, 4, box.Height - 2);

                int ly = box.Y + 20;
                for (int li = 0; li < lines.Count; li++)
                {
                    UiTheme.drawText(g2, lines[li], box.X + 12, ly);
                    ly += 21;
                }
                bottomY = py - 5;
            }
        }

        // ==================== BOTTOM HUD ====================

        private void paintSkillStrip(ISwGraphics g, int w, int top)
        {
            Player p = _controller.getGame().getPlayer();
            var ids = p.getEquippedSkillIds();
            int cells = ids.Count + classTechniqueCount();
            if (cells == 0) return;

            g.SetColor(UiTheme.BG_BAR);
            g.FillRect(0, top, w, 38);
            int cellWidth = Math.Min(248, (w - 24 - 8 * (cells - 1)) / cells);
            int left = (w - (cellWidth + 8) * cells + 8) / 2;
            int column = 0;

            for (int slot = 0; slot < p.getSkillCapacity(); slot++)
            {
                Skill skill = p.getEquippedSkill(slot);
                if (skill == null) continue;
                var status = SkillStatusView.status(_controller.getGame(), skill);
                SwColor color = SkillStatusView.color(status);
                SwRect box = new SwRect(left + column++ * (cellWidth + 8), top + 3, cellWidth, 32);
                UiTheme.drawBox(g, box, UiTheme.BG_PANE, color);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                UiTheme.drawText(g, "[" + (slot + 1) + "]", box.X + 7, box.Y + 22);
                g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                int stateW = UiTheme.textWidth(g.GetFontMetrics(), status.text);
                drawFittedText(g, skill.getName(), box.X + 42, box.Y + 22, box.Width - 54 - stateW);
                g.SetColor(color);
                UiTheme.drawText(g, status.text, box.X + box.Width - stateW - 7, box.Y + 22);
                int hotkey = slot;
                if (_controller.getOverlay() == OverlayMode.NONE && status.usable())
                {
                    _hitRegions.Add(new OverlayRenderer.HitRegion(box, () => _controller.activateSkillSlot(hotkey), null));
                }
            }

            int x = left + column * (cellWidth + 8);
            switch (p.getAdventurerClass())
            {
                case AdventurerClass.VANGUARD:
                    paintClassTechnique(g, new SwRect(x, top + 3, cellWidth, 32), "G", "Shield Bash",
                        p.hasBraceCounter() ? "Aim" : "Brace");
                    break;
                case AdventurerClass.ARCANIST:
                    paintClassTechnique(g, new SwRect(x, top + 3, cellWidth, 32), "G", "Attune",
                        p.usedArcaneFocus() ? "Spent" : p.hasArcaneFocus() ? "Full MP" : p.getArcaneFocusProgress() + "/2");
                    break;
                case AdventurerClass.DUELIST:
                    paintClassTechnique(g, new SwRect(x, top + 3, cellWidth, 32), "Z", "Step Left",
                        p.getMana() < 2 ? "2 Mana" : "Blocked");
                    paintClassTechnique(g, new SwRect(x + cellWidth + 8, top + 3, cellWidth, 32), "C", "Step Right",
                        p.getMana() < 2 ? "2 Mana" : "Blocked");
                    break;
            }
        }

        private void paintClassTechnique(ISwGraphics g, SwRect box, string key, string name, string unavailable)
        {
            bool ready = _controller.getGame().canUseClassTechnique(key);
            SwColor accent = ready ? UiTheme.ACCENT_CYAN : UiTheme.TEXT_MUTED;
            string state = ready ? "Ready" : unavailable;
            UiTheme.drawBox(g, box, UiTheme.BG_PANE, accent);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            int stateWidth = UiTheme.textWidth(g.GetFontMetrics(), state);
            drawFittedText(g, "[" + key + "] " + name, box.X + 7, box.Y + 22, box.Width - stateWidth - 23);
            g.SetColor(accent);
            UiTheme.drawText(g, state, box.X + box.Width - stateWidth - 7, box.Y + 22);
            if (_controller.getOverlay() == OverlayMode.NONE && ready)
            {
                _hitRegions.Add(new OverlayRenderer.HitRegion(box, () => _controller.dispatchKey(key), null));
            }
        }

        private void paintBottomHud(ISwGraphics g2, int w, int h)
        {
            int y0 = h - BOTTOM_HUD_HEIGHT;
            paintSkillStrip(g2, w, y0 - skillStripHeight());
            g2.SetColor(UiTheme.BG_BAR);
            g2.FillRect(0, y0, w, BOTTOM_HUD_HEIGHT);
            g2.SetColor(UiTheme.BORDER_STRONG);
            g2.DrawLine(0, y0, w, y0);

            GameAnimator animator = _controller.getAnimator();
            Player p = _controller.getGame().getPlayer();

            int hp = animator.getDisplayedHp(p);
            int maxHp = Math.Max(1, animator.getDisplayedMaxHp(p));
            int exp = animator.getDisplayedExp(p);
            int expThreshold = Math.Max(1, animator.getDisplayedExpThreshold(p));
            int level = animator.getDisplayedLevel(p);
            int mana = animator.getDisplayedMana(p);
            int maxMana = Math.Max(1, animator.getDisplayedMaxMana(p));

            int padX = 16;
            int gap = 12;
            int usableW = w - padX * 2;
            int contentW = usableW - gap * 3;
            int hpSectionW = (int)(contentW * 0.25);
            int manaSectionW = (int)(contentW * 0.21);
            int expSectionW = (int)(contentW * 0.24);
            int equipSectionW = contentW - hpSectionW - manaSectionW - expSectionW;

            // ---- HP Section ----
            int hpX = padX;
            double dmgFlash = animator.getHpDamageFlash();
            double healFlash = animator.getHpHealFlash();

            g2.SetFont(UiTheme.FONT_PIXEL_LARGE);
            SwFontMetrics hpFm = g2.GetFontMetrics();
            SwColor hpLabelColor = dmgFlash > 0.1
                ? SwColor.White
                : (healFlash > 0.1 ? UiTheme.ACCENT_GREEN : UiTheme.ACCENT_RED);
            g2.SetColor(hpLabelColor);
            UiTheme.drawText(g2, "HP", hpX, y0 + 27);

            string hpNumbers = hp + "/" + maxHp;
            g2.SetColor(hp <= maxHp * 0.3 ? UiTheme.ACCENT_RED : UiTheme.TEXT_PRIMARY);
            int hpNumX = hpX + UiTheme.textWidth(hpFm, "HP") + 10;
            UiTheme.drawText(g2, hpNumbers, hpNumX, y0 + 27);
            int statusX = hpNumX + UiTheme.textWidth(hpFm, hpNumbers) + 10;
            int hpRight = hpX + hpSectionW;
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            SwFontMetrics statusFm = g2.GetFontMetrics();
            if (p.getBurnTurns() > 0)
            {
                string burn = "BURN " + p.getBurnTurns();
                int burnWidth = UiTheme.textWidth(statusFm, burn);
                if (burnWidth <= hpRight - statusX)
                {
                    g2.SetColor(UiTheme.ACCENT_AMBER);
                    UiTheme.drawText(g2, burn, statusX, y0 + 27);
                    statusX += burnWidth + 8;
                }
            }
            string condition = p.getPoisonTurns() > 0 ? "POISON " + p.getPoisonTurns()
                : p.getBracePower() > 0 ? "BRACE " + p.getBracePower() : "";
            int conditionWidth = UiTheme.textWidth(statusFm, condition);
            if (!string.IsNullOrEmpty(condition) && conditionWidth <= hpRight - statusX)
            {
                g2.SetColor(p.getPoisonTurns() > 0 ? UiTheme.ACCENT_GREEN : UiTheme.ACCENT_CYAN);
                UiTheme.drawText(g2, condition, statusX, y0 + 27);
                statusX += conditionWidth + 8;
            }

            string deltaLabel = animator.getHpDeltaLabel();
            if (deltaLabel != null && animator.getHpDeltaOpacity() > 0.02
                && UiTheme.textWidth(statusFm, deltaLabel) <= hpRight - statusX)
            {
                g2.SetColor(UiTheme.withAlpha(animator.getHpDeltaColor(), (float)animator.getHpDeltaOpacity()));
                UiTheme.drawText(g2, deltaLabel, statusX, y0 + 27);
            }

            SwRect hpBar = new SwRect(hpX, y0 + 38, hpSectionW, 18);
            paintFlatBar(g2, hpBar, (double)hp / maxHp, UiTheme.ACCENT_RED_DARK,
                dmgFlash > 0.1 ? new SwColor(255, 118, 118) : (healFlash > 0.1 ? UiTheme.ACCENT_GREEN : UiTheme.ACCENT_RED),
                dmgFlash > 0.1 ? SwColor.White : UiTheme.BORDER_STRONG);

            // ---- Mana Section ----
            int manaX = hpX + hpSectionW + gap;
            g2.SetFont(UiTheme.FONT_PIXEL_LARGE);
            g2.SetColor(UiTheme.MANA_WHITE);
            UiTheme.drawText(g2, "Mana " + mana + "/" + maxMana, manaX, y0 + 27);
            paintFlatBar(g2, new SwRect(manaX, y0 + 38, manaSectionW, 18),
                (double)mana / maxMana, UiTheme.MANA_TRACK, UiTheme.MANA_WHITE, UiTheme.BORDER_STRONG);

            // ---- EXP & Level Section ----
            int expX = manaX + manaSectionW + gap;
            g2.SetFont(UiTheme.FONT_PIXEL_LARGE);
            string lvStr = "LV " + level;
            g2.SetColor(UiTheme.ACCENT_CYAN);
            UiTheme.drawText(g2, lvStr, expX, y0 + 27);

            int expTextX = expX + UiTheme.textWidth(g2.GetFontMetrics(), lvStr) + 12;
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, "EXP " + exp + "/" + expThreshold, expTextX, y0 + 27);

            SwRect expBar = new SwRect(expX, y0 + 38, expSectionW, 18);
            paintFlatBar(g2, expBar, Math.Min(1.0, (double)exp / expThreshold),
                UiTheme.ACCENT_CYAN_DARK, UiTheme.ACCENT_CYAN, UiTheme.BORDER_STRONG);

            // ---- Equipment / ATK / DEF Summary ----
            int eqX = expX + expSectionW + gap;
            SwRect eqBox = new SwRect(eqX, y0 + 8, Math.Max(160, equipSectionW), BOTTOM_HUD_HEIGHT - 16);
            bool eqHover = _controller.getOverlay() == OverlayMode.NONE && eqBox.Contains(_hoverPoint);
            UiTheme.drawBox(g2, eqBox,
                eqHover ? UiTheme.BG_BUTTON : UiTheme.BG_BAR_ALT,
                eqHover ? UiTheme.BORDER_STRONG : UiTheme.BORDER_SUBTLE);
            if (_controller.getOverlay() == OverlayMode.NONE)
            {
                _hitRegions.Add(new OverlayRenderer.HitRegion(eqBox, _controller.openInventory, null));
            }

            Firearm gun = p.getEquippedWeapon() as Firearm;
            if (gun != null && gun.isOpen())
            {
                paintReloadSummary(g2, eqBox, p, gun);
                return;
            }
            string weaponShort = p.getEquippedWeapon() != null ? p.getEquippedWeapon().getName() : "Empty Hands";
            string armorShort = p.getEquippedArmor() != null ? p.getEquippedArmor().getName() : "No Armor";

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g2.SetColor(UiTheme.TEXT_PRIMARY);
            int pendingBonus = animator.getDisplayedPendingAttackBonus(p);
            string attack = p.getAttack() + (pendingBonus > 0 ? " (+" + pendingBonus + ")" : "");
            string line1 = "ATK " + attack + "   DEF " + p.getDefense() + "   Gold " + p.getGold();
            drawFittedText(g2, line1, eqBox.X + 10, eqBox.Y + 21, eqBox.Width - 20);

            if (gun != null)
            {
                paintReadyFirearmSummary(g2, eqBox, p, gun);
                return;
            }
            if (p.getEquippedWeapon() is ArcheryWeapon archery)
            {
                paintArcherySummary(g2, eqBox, p, archery);
                return;
            }

            int copper = p.countKeys("copper");
            int silver = p.countKeys("silver");
            int iron = p.countKeys("iron");
            var keyStr = new StringBuilder();
            if (copper > 0) keyStr.Append("Copper ");
            if (silver > 0) keyStr.Append("Silver ");
            if (iron > 0) keyStr.Append("Iron ");

            g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
            if (keyStr.Length > 0)
            {
                g2.SetColor(UiTheme.ACCENT_GOLD);
                drawFittedText(g2, weaponShort + " | Keys: " + keyStr.ToString().Trim(),
                    eqBox.X + 10, eqBox.Y + 42, eqBox.Width - 20);
            }
            else
            {
                g2.SetColor(UiTheme.TEXT_SECONDARY);
                drawFittedText(g2, weaponShort + " | " + armorShort,
                    eqBox.X + 10, eqBox.Y + 42, eqBox.Width - 20);
            }
        }

        private static void paintArcherySummary(ISwGraphics g, SwRect box, Player player, ArcheryWeapon weapon)
        {
            Ammunition.Family family = weapon.ammoFamily();
            Ammunition.Effect selected = player.selectedAmmunition(family);
            int spare = player.ammoCount(family, selected);
            bool loaded = weapon.loadedCount() > 0;
            string label = weapon.requiresReload() ? weapon.getName() + (loaded ? " 1/1" : "") : "Bow";
            string detail;
            if (loaded) detail = weapon.loadedRounds()[0].label();
            else if (spare > 0) detail = weapon.requiresReload() ? "[R] Load " + selected.label() : selected.label() + " \u00d7" + spare;
            else if (player.hasAmmunition(family)) detail = "[B] Type";
            else detail = weapon.requiresReload() ? "No bolts" : "No arrows";

            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g.SetColor(loaded || spare > 0 ? UiTheme.TEXT_SECONDARY : UiTheme.ACCENT_AMBER);
            drawFittedText(g, label + " \u00b7 " + detail, box.X + 10, box.Y + 42, box.Width - 20);
        }

        private static void paintReadyFirearmSummary(ISwGraphics g, SwRect box, Player player, Firearm gun)
        {
            string detail;
            if (gun.loadedCount() == 0)
            {
                detail = player.hasAmmunition(Ammunition.Family.ROUND) ? "[R] Reload" : "No rounds";
                g.SetColor(UiTheme.ACCENT_AMBER);
            }
            else
            {
                detail = gun.loadedRounds()[0].label();
                g.SetColor(UiTheme.TEXT_SECONDARY);
            }
            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            drawFittedText(g, gun.model().hudLabel() + " " + chamberCount(gun) + " \u00b7 " + detail,
                box.X + 10, box.Y + 42, box.Width - 20);
        }

        private static void paintReloadSummary(ISwGraphics g, SwRect box, Player player, Firearm gun)
        {
            Ammunition.Effect selected = player.selectedAmmunition(Ammunition.Family.ROUND);
            int spare = player.ammoCount(Ammunition.Family.ROUND, selected);
            bool full = gun.loadedCount() == gun.model().capacity();
            bool hasRounds = player.hasAmmunition(Ammunition.Family.ROUND);
            string status = gun.model().chamberLabel() + " " + chamberCount(gun);
            if (!full && spare > 0) status += " \u00b7 " + selected.label() + " \u00d7" + spare;
            else if (!full && !hasRounds) status += " \u00b7 No rounds";

            string controls = !full && hasRounds ? "[R] Load   [C] Close" : "[R/C] Close";

            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g.SetColor(UiTheme.ACCENT_AMBER);
            drawFittedText(g, status, box.X + 10, box.Y + 21, box.Width - 20);
            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g.SetColor(UiTheme.TEXT_SECONDARY);
            drawFittedText(g, controls, box.X + 10, box.Y + 42, box.Width - 20);
        }

        private static string chamberCount(Firearm gun) => gun.loadedCount() + "/" + gun.model().capacity();

        private static void paintFlatBar(ISwGraphics g2, SwRect r, double fraction, SwColor trough, SwColor fill, SwColor border)
        {
            double f = Math.Max(0.0, Math.Min(1.0, fraction));
            g2.SetColor(trough);
            g2.FillRect(r.X, r.Y, r.Width, r.Height);

            int fillW = (int)Math.Round((r.Width - 2) * f);
            if (fillW > 0)
            {
                g2.SetColor(fill);
                g2.FillRect(r.X + 1, r.Y + 1, fillW, r.Height - 2);
            }

            g2.SetColor(border);
            g2.DrawRect(r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        private static void drawFittedText(ISwGraphics g2, string text, int x, int y, int maxWidth)
        {
            SwFontMetrics fm = g2.GetFontMetrics();
            if (UiTheme.textWidth(fm, text) <= maxWidth)
            {
                UiTheme.drawText(g2, text, x, y);
                return;
            }
            const string ell = "..";
            int limit = maxWidth - UiTheme.textWidth(fm, ell);
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (UiTheme.textWidth(fm, sb.ToString() + text[i]) > limit) break;
                sb.Append(text[i]);
            }
            UiTheme.drawText(g2, sb.Append(ell).ToString(), x, y);
        }
    }
}
