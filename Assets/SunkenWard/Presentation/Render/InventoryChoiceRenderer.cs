using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Exact port of <c>dungeon.swing.render.InventoryChoiceRenderer</c>.</summary>
    internal sealed class InventoryChoiceRenderer
    {
        public void paint(ISwGraphics g, int w, int h, GameController c, SwPoint? hover, List<OverlayRenderer.HitRegion> hits)
        {
            InventoryDecision decision = c.getGame().getInventoryDecision();
            if (decision == null) return;
            bool discard = decision.kind == InventoryDecision.Kind.DISCARD;
            int boxW = Math.Min(900, w - 48);
            int boxH = Math.Min(590, h - 140);
            SwRect box = new SwRect((w - boxW) / 2, 64, boxW, boxH);
            UiTheme.drawRetroFrame(g, box, UiTheme.BG_CARD, UiTheme.ACCENT_SILVER);

            g.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, discard ? "Discard permanently?" : "Bag full", box.X + 24, box.Y + 38);
            OverlayRenderer.paintItemName(g, decision.item, new SwRect(box.X + 24, box.Y + 56, box.Width - 48, 32), UiTheme.FONT_PIXEL_LARGE);

            g.SetFont(UiTheme.FONT_PIXEL_BODY);
            g.SetColor(UiTheme.TEXT_SECONDARY);
            string offer = shortStat(decision.item);
            if (decision.item is Accessory a)
            {
                g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                offer = a.getRarity().getLabel() + "    " + a.getSummary() + "    " + a.effect();
            }
            UiTheme.drawText(g, offer, box.X + 24, box.Y + 112);

            int foot = box.Y + box.Height - 60;
            SwRect art = new SwRect(box.X + box.Width - 260, box.Y + 140, 220, Math.Max(30, foot - box.Y - 170));
            ItemArtPainter.paint(g, decision.item.getArtId(), art);

            if (discard)
            {
                g.SetFont(UiTheme.FONT_PIXEL_BODY);
                g.SetColor(UiTheme.ACCENT_RED);
                UiTheme.drawText(g, "This item will be lost.", box.X + 24, box.Y + 130);
            }
            else
            {
                var rows = c.getInventoryReplacementRows();
                SwRect list = new SwRect(box.X + 24, box.Y + 140, box.Width - 304, Math.Max(36, foot - box.Y - 164));
                int selected = Math.Min(c.getInventoryChoiceIndex(), Math.Max(0, rows.Count - 1));
                int visible = Math.Max(1, list.Height / 40);
                int first = Math.Max(0, Math.Min(selected - visible / 2, rows.Count - visible));

                g.PushState();
                g.ClipRect(list);
                try
                {
                    for (int i = first; i < Math.Min(rows.Count, first + visible); i++)
                    {
                        var row = rows[i];
                        int index = i;
                        SwRect target = new SwRect(list.X, list.Y + (i - first) * 40, list.Width - 4, 36);
                        UiTheme.drawBox(g, target, i == selected ? UiTheme.BG_BUTTON_ACTIVE : UiTheme.BG_PANE,
                            i == selected ? UiTheme.ACCENT_CYAN : UiTheme.BORDER_SUBTLE);
                        OverlayRenderer.paintItemName(g, row.item, new SwRect(target.X + 6, target.Y + 4, target.Width - 190, 28), UiTheme.FONT_PIXEL_BODY);
                        g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                        g.SetColor(UiTheme.TEXT_SECONDARY);
                        UiTheme.drawText(g, shortStat(row.item), target.X + target.Width - 176, target.Y + 24);
                        hits.Add(new OverlayRenderer.HitRegion(target, () => c.selectInventoryReplacement(index), null));
                    }
                }
                finally
                {
                    g.PopState();
                }

                if (rows.Count > 0)
                {
                    g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g.SetColor(UiTheme.ACCENT_RED);
                    UiTheme.drawText(g, "The selected item will be discarded.", box.X + 24, foot - 12);
                }
            }

            SwRect cancel = new SwRect(box.X + 24, foot, box.Width / 2 - 36, 38);
            SwRect confirm = new SwRect(box.X + box.Width / 2 + 12, foot, box.Width / 2 - 36, 38);
            UiTheme.drawFlatButton(g, cancel, discard ? "[Esc] Keep" : "[Esc] Don't take", cancel.Contains(hover), false, UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_MED);
            UiTheme.drawFlatButton(g, confirm, discard ? "[Enter] Discard" : "[Enter] Replace", confirm.Contains(hover), false, UiTheme.ACCENT_RED, UiTheme.FONT_PIXEL_MED);
            hits.Add(new OverlayRenderer.HitRegion(cancel, c.declineInventoryChoice, null));
            hits.Add(new OverlayRenderer.HitRegion(confirm, c.confirmInventoryChoice, null));
        }

        private static string shortStat(Item item)
        {
            if (item is Accessory a) return a.getRarity().getLabel() + "   " + a.kind().stat();
            if (item is RangedWeapon gun) return gun.shotDamage() + " damage / shot";
            if (item is Weapon weapon) return "ATK +" + weapon.getAttackBonus();
            if (item is Armor armor) return "DEF +" + armor.getDefenseBonus();
            if (item is Potion potion) return "HP +" + potion.getHealAmount();
            if (item is ManaPotion mp) return "Mana +" + mp.getManaAmount();
            return item is Bomb bomb ? "Damage " + bomb.getDamage() : item.getSummary();
        }
    }
}
