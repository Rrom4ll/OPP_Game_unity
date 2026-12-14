using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Menu;
using HitRegion = SunkenWard.Presentation.Render.OverlayRenderer.HitRegion;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Exact port of <c>dungeon.swing.render.CharacterRenderer</c>.</summary>
    internal static class CharacterRenderer
    {
        public static void paint(ISwGraphics g, int width, int height, GameController c, SwPoint? mouse, List<HitRegion> hits)
        {
            int w = Math.Max(928, Math.Min(1064, width - 64));
            int h = Math.Max(550, Math.Min(646, height - 90));
            double scale = Math.Min(1.0, Math.Min((width - 16.0) / w, (height - 58.0) / h));
            if (scale <= 0) return;

            int x = (width - (int)(scale * w)) / 2;
            int y = (height + 40 - (int)(scale * h)) / 2;
            var local = new List<HitRegion>();
            SwPoint hover = mouse.HasValue
                ? new SwPoint((int)((mouse.Value.X - x) / scale), (int)((mouse.Value.Y - y) / scale))
                : new SwPoint(-1, -1);

            g.PushState();
            try
            {
                g.Translate(x, y);
                g.Scale(scale, scale);
                UiTheme.drawRetroFrame(g, new SwRect(0, 0, w, h), UiTheme.BG_CARD, UiTheme.BORDER_STRONG);
                Player p = c.getGame().getPlayer();
                int split = (int)(w * 0.46);
                label(g, "Character", 22, 38, UiTheme.FONT_PIXEL_TITLE, UiTheme.TEXT_PRIMARY);
                if (p.isInventoryLimited())
                {
                    var bag = InventoryPolicy.Category.ACCESSORY;
                    int free = p.getInventoryCapacity(bag) - InventoryPolicy.usedSlots(p, bag);
                    label(g, free == 0 ? "Accessory bag full" : "Accessory bag    " + free + " free", 212, 36,
                        UiTheme.FONT_PIXEL_SMALL, free == 0 ? UiTheme.THORN_WARNING : UiTheme.TEXT_SECONDARY);
                }
                button(g, new SwRect(w - 306, 12, 148, 34), "[I] Inventory", hover, local, c.openInventory);
                button(g, new SwRect(w - 148, 12, 128, 34), "[Esc] Back", hover, local, c.closeOverlay);
                profile(g, p, split, h, c, hover, local);
                options(g, p, split + 10, w - split - 30, h, c, hover, local);
                label(g, "Up/Down  Slot       Left/Right  Item       Enter  Equip / Remove", 22, h - 16,
                    UiTheme.FONT_PIXEL_SMALL, UiTheme.TEXT_SECONDARY);
            }
            finally
            {
                g.PopState();
            }

            for (int i = 0; i < local.Count; i++)
            {
                HitRegion r = local[i];
                SwRect b = r.bounds;
                hits.Add(new HitRegion(new SwRect(x + (int)(scale * b.X), y + (int)(scale * b.Y),
                    (int)(scale * b.Width), (int)(scale * b.Height)), r.onClick, r.onDoubleClick));
            }
        }

        private static void profile(ISwGraphics g, Player p, int w, int h, GameController c, SwPoint mouse, List<HitRegion> hits)
        {
            var hero = p.getAdventurerClass();
            UiTheme.drawBox(g, new SwRect(20, 58, w - 22, h - 100), UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            ClassSelectionScreen.paintPortrait(g, new SwRect(30, 68, 150, 115), hero, ClassSelectionScreen.accentFor(hero));
            label(g, hero.title() + "   Lv " + p.getLevel(), 190, 94, UiTheme.FONT_PIXEL_LARGE, ClassSelectionScreen.accentFor(hero));
            label(g, "HP    " + p.getHp() + " / " + p.getMaxHp(), 190, 122, UiTheme.FONT_PIXEL_BODY, UiTheme.THORN_WARNING);
            label(g, "Mana  " + p.getMana() + " / " + p.getMaxMana(), 190, 146, UiTheme.FONT_PIXEL_BODY, UiTheme.ACCENT_SILVER);
            label(g, "ATK " + p.getAttack() + "     DEF " + p.getDefense(), 190, 171, UiTheme.FONT_PIXEL_SMALL_BOLD, UiTheme.TEXT_PRIMARY);

            var sb = new StringBuilder();
            var masteries = hero.masteries();
            for (int i = 0; i < masteries.Count; i++)
            {
                if (i > 0) sb.Append("    ");
                sb.Append(masteries[i].title()).Append(' ').Append(p.getMasteryRank(masteries[i]));
            }
            fit(g, sb.ToString(), 34, 194, w - 48, UiTheme.ACCENT_CYAN);
            fit(g, hero.strength(), 34, 214, w - 48, UiTheme.TEXT_PRIMARY);
            fit(g, hero.drawback(), 34, 234, w - 48, UiTheme.TEXT_SECONDARY);

            int step = (h - 292) / 6;
            foreach (EquipmentSlot slot in EquipmentSlotExtensions.Values)
            {
                SwRect r = new SwRect(30, 242 + step * slot.ordinal(), w - 42, step - 4);
                bool picked = slot == c.characterSlot();
                Item item = p.equipped(slot);
                UiTheme.drawBox(g, r,
                    picked ? UiTheme.BG_BUTTON_ACTIVE : r.Contains(mouse) ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON,
                    picked ? UiTheme.ACCENT_CYAN : UiTheme.BORDER_SUBTLE);
                int baseline = r.Y + r.Height / 2 + 5;
                label(g, slot.getLabel(), r.X + 10, baseline, UiTheme.FONT_PIXEL_SMALL, picked ? UiTheme.ACCENT_CYAN : UiTheme.TEXT_SECONDARY);
                string status = p.effectProgress(slot, c.getGame().getWorldTurn());
                int right = r.X + r.Width - 8;
                if (!string.IsNullOrEmpty(status))
                {
                    g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    right -= UiTheme.textWidth(g.GetFontMetrics(), status);
                    label(g, status, right, baseline, UiTheme.FONT_PIXEL_SMALL, UiTheme.ACCENT_GOLD);
                }
                fit(g, item == null ? "Empty" : item.getName(), r.X + 108, baseline, right - r.X - 114,
                    item == null ? UiTheme.TEXT_MUTED : RewardOverlayRenderer.rarityBorderColor(item.getRarity()));
                EquipmentSlot captured = slot;
                hits.Add(new HitRegion(r, () => c.selectSlot(captured), null));
            }
        }

        private static void options(ISwGraphics g, Player p, int x, int w, int h, GameController c, SwPoint mouse, List<HitRegion> hits)
        {
            var slot = c.characterSlot();
            var list = c.gearOptions();
            int pos = c.gearIndex();
            Item worn = p.equipped(slot);
            UiTheme.drawBox(g, new SwRect(x, 58, w, h - 100), UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            int left = x + 16;
            label(g, slot.getLabel(), left, 90, UiTheme.FONT_PIXEL_LARGE, UiTheme.TEXT_PRIMARY);
            if (list.Count == 0)
            {
                label(g, "No gear for this slot.", left, 138, UiTheme.FONT_PIXEL_BODY, UiTheme.TEXT_PRIMARY);
                fit(g, "Look in equipment chests or visit a merchant.", left, 166, w - 30, UiTheme.TEXT_SECONDARY);
                return;
            }
            Item item = list[pos];
            bool remove = ReferenceEquals(worn, item);
            int artW = w / 3;
            int rowW = w - artW - 30;
            ItemArtPainter.paint(g, item.getArtId(), new SwRect(x + w - artW - 8, 88, artW, 154));
            int first = Math.Min(Math.Max(0, pos - 1), Math.Max(0, list.Count - 3));
            if (list.Count > 3)
            {
                int right = left + rowW;
                button(g, new SwRect(right - 136, 67, 32, 28), "<", mouse, hits, () => c.selectGear(FloorMod(pos - 1, list.Count)));
                label(g, (pos + 1) + " / " + list.Count, right - 95, 87, UiTheme.FONT_PIXEL_SMALL, UiTheme.TEXT_SECONDARY);
                button(g, new SwRect(right - 32, 67, 32, 28), ">", mouse, hits, () => c.selectGear((pos + 1) % list.Count));
            }
            for (int i = first; i < Math.Min(list.Count, first + 3); i++)
            {
                SwRect r = new SwRect(left, 106 + 46 * (i - first), rowW, 42);
                Item choice = list[i];
                UiTheme.drawBox(g, r,
                    pos == i ? UiTheme.BG_BUTTON_ACTIVE : r.Contains(mouse) ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON,
                    pos == i ? UiTheme.ACCENT_CYAN : UiTheme.BORDER_SUBTLE);
                fit(g, choice.getName(), left + 9, r.Y + 17, rowW - 18, UiTheme.TEXT_PRIMARY);
                string sub = choice.getRarity().getLabel() + (ReferenceEquals(choice, worn) ? "   [Equipped]" : "");
                label(g, sub, left + 9, r.Y + 35, UiTheme.pixelFont(14), RewardOverlayRenderer.rarityBorderColor(choice.getRarity()));
                int index = i;
                hits.Add(new HitRegion(r, () => c.selectGear(index), null));
            }
            int y = 268;
            if (item is Accessory a)
            {
                Accessory old = p.accessory(slot);
                var change = a.preview(p);
                int hp = change.maxHp, mp = change.maxMana;
                string delta = (hp == p.getMaxHp() ? "" : "Max HP  " + p.getMaxHp() + " -> " + hp + "    ")
                    + (mp == p.getMaxMana() ? "" : "Max Mana  " + p.getMaxMana() + " -> " + mp);
                fit(g, string.IsNullOrEmpty(delta) ? "Max HP and Mana unchanged" : (remove ? "If removed    " : "") + delta,
                    left, y, w - 30, UiTheme.ACCENT_GOLD);
                y = effect(g, (remove ? "Wearing   " : "Gain   ") + a.getName() + "   " + a.kind().stat(), a.effect(),
                    left, y + 29, w - 32, UiTheme.ACCENT_CYAN);
                if (!remove && old != null)
                    effect(g, "Lose   " + old.getName(), old.effect(), left, y + 26, w - 32, UiTheme.THORN_WARNING);
                if (!string.IsNullOrEmpty(change.warning))
                    fit(g, change.warning, left, h - 107, w - 32, UiTheme.THORN_WARNING);
            }
            else
            {
                string stat = item is Weapon weapon
                    ? "ATK   " + p.getAttack() + " -> " + (p.getBaseAttack() + (remove ? 0 : weapon.getAttackBonus()))
                    : "DEF   " + p.getDefense() + " -> " + (p.getBaseDefense() + (remove ? 0 : p.effectiveArmorDefense(((Armor)item).getDefenseBonus())));
                if (!remove && item is RangedWeapon ranged)
                {
                    string before = worn is RangedWeapon old ? old.shotDamage() + " -> " : "";
                    stat = "Damage   " + before + ranged.shotDamage() + "     Range   " + ranged.shotRange();
                }
                fit(g, (remove ? "If removed    " : "") + stat, left, y, w - 30, UiTheme.ACCENT_GOLD);
                var def = EquipmentCatalog.findById(item.getArtId());
                y = effect(g, item.getSummary(), def == null ? "" : def.getDescription(), left, y + 30, w - 32, UiTheme.ACCENT_CYAN);
                if (!remove && worn != null)
                    effect(g, "Lose   " + worn.getName(), worn.getSummary(), left, y + 26, w - 32, UiTheme.THORN_WARNING);
            }
            button(g, new SwRect(left, h - 95, w - 32, 39),
                remove ? "[Enter] Remove   (1 turn)" : "[Enter] Equip   (1 turn)", mouse, hits, c.wearSelected);
        }

        private static int effect(ISwGraphics g, string title, string detail, int x, int y, int w, SwColor color)
        {
            fit(g, title, x, y, w, color);
            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            var lines = UiTheme.wrapText(detail, g.GetFontMetrics(), w);
            for (int i = 0; i < lines.Count; i++)
            {
                y += 20;
                label(g, lines[i], x, y, UiTheme.FONT_PIXEL_SMALL, UiTheme.TEXT_PRIMARY);
            }
            return y;
        }

        private static void button(ISwGraphics g, SwRect r, string text, SwPoint mouse, List<HitRegion> hits, Action click)
        {
            UiTheme.drawFlatButton(g, r, text, r.Contains(mouse), false, UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new HitRegion(r, click, null));
        }

        private static void fit(ISwGraphics g, string text, int x, int y, int width, SwColor color)
        {
            int size = 16;
            while (size > 12 && UiTheme.textWidth(g.GetFontMetrics(UiTheme.pixelFont(size)), text) > width) size--;
            label(g, text, x, y, UiTheme.pixelFont(size), color);
        }

        private static void label(ISwGraphics g, string text, int x, int y, SwFont font, SwColor color)
        {
            g.SetColor(color);
            g.SetFont(font);
            UiTheme.drawText(g, text, x, y);
        }

        private static int FloorMod(int x, int y)
        {
            int r = x % y;
            return r < 0 ? r + y : r;
        }
    }
}
