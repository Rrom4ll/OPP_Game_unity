using System;
using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Exact port of <c>dungeon.swing.render.FusionRenderer</c>.</summary>
    internal sealed class FusionRenderer
    {
        public void paint(ISwGraphics g, int width, int height, GameController controller, SwPoint? hover,
            List<OverlayRenderer.HitRegion> hits)
        {
            int w = Math.Min(930, width - 48);
            int h = Math.Min(560, height - 104);
            if (w < 400 || h < 325) return;
            SwRect card = new SwRect((width - w) / 2, (height - h) / 2, w, h);
            UiTheme.drawRetroFrame(g, card, UiTheme.BG_CARD, UiTheme.ACCENT_CYAN);
            g.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, "Fusion Table", card.X + 22, card.Y + 40);
            button(g, new SwRect(card.X + w - 146, card.Y + 18, 124, 33), "[Esc] Leave", hover,
                controller.closeOverlay, hits);
            g.SetFont(UiTheme.FONT_PIXEL_BODY);
            g.SetColor(UiTheme.TEXT_SECONDARY);
            UiTheme.drawText(g, "Combine two of the same item and rarity.", card.X + 22, card.Y + 73);

            var player = controller.getGame().getPlayer();
            var inventory = player.getInventory();
            var rows = controller.getFusionItemIndices();
            int selected = controller.getFusionSelection();
            Item first = controller.getFusionFirst();
            Item preview = controller.getFusionPreview();

            int paneWidth = (w - 58) / 2;
            SwRect list = new SwRect(card.X + 22, card.Y + 96, paneWidth, h - 190);
            SwRect result = new SwRect(list.X + list.Width + 14, list.Y, paneWidth, list.Height);
            UiTheme.drawBox(g, list, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            if (preview == null)
            {
                UiTheme.drawBox(g, result, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            }
            else
            {
                var rarity = preview.getRarity();
                UiTheme.drawRetroFrame(g, result, RewardOverlayRenderer.rarityBackgroundColor(rarity),
                    RewardOverlayRenderer.rarityBorderColor(rarity));
                RarityStyle.paintCardCorners(g, result, rarity);
            }
            g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, first == null ? "Choose first item" : "Choose matching item", list.X + 13, list.Y + 26);

            if (rows.Count == 0)
            {
                g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                g.SetColor(UiTheme.TEXT_MUTED);
                int y = list.Y + 55;
                foreach (string line in UiTheme.wrapText("Bring two of the same item and rarity below Legendary.",
                    g.GetFontMetrics(), list.Width - 26))
                {
                    UiTheme.drawText(g, line, list.X + 13, y);
                    y += 18;
                }
            }
            else
            {
                int rowHeight = 44;
                int visible = Math.Max(1, (list.Height - 47) / rowHeight);
                int start = Math.Max(0, Math.Min(selected - visible / 2, rows.Count - visible));
                for (int i = start; i < Math.Min(rows.Count, start + visible); i++)
                {
                    SwRect row = new SwRect(list.X + 8, list.Y + 35 + (i - start) * rowHeight,
                        list.Width - 16, rowHeight - 4);
                    Item item = inventory[rows[i]];
                    RarityStyle.paintRow(g, row, item.getRarity(), i == selected, UiTheme.ACCENT_CYAN);
                    bool equipped = player.isEquipped(item);
                    if (equipped)
                    {
                        g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                        g.SetColor(UiTheme.ACCENT_CYAN);
                        UiTheme.drawText(g, "[E]", row.X + row.Width - 33, row.Y + 16);
                    }
                    OverlayRenderer.paintItemName(g, item,
                        new SwRect(row.X + 8, row.Y + 2, row.Width - (equipped ? 49 : 16), 20),
                        UiTheme.FONT_PIXEL_BODY);
                    int badgeWidth = RarityStyle.badgeWidth(g, item.getRarity());
                    RarityStyle.paintBadge(g, row.X + 9, row.Y + 20, 17, row.Width - 18, item.getRarity());
                    g.SetColor(UiTheme.TEXT_SECONDARY);
                    UiTheme.drawText(g, itemLevel(item), row.X + 18 + badgeWidth, row.Y + 34);
                    int index = i;
                    hits.Add(new OverlayRenderer.HitRegion(row, () => controller.selectFusionRow(index), null));
                }
            }

            g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, "Result", result.X + 14, result.Y + 26);
            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            if (first == null)
            {
                g.SetColor(UiTheme.TEXT_MUTED);
                UiTheme.drawText(g, "Select a pair to preview its result.", result.X + 14, result.Y + 56);
            }
            else
            {
                g.SetColor(UiTheme.TEXT_SECONDARY);
                UiTheme.drawText(g, "First: " + first.getName(), result.X + 14, result.Y + 51);
                if (preview != null)
                {
                    OverlayRenderer.paintItemName(g, preview,
                        new SwRect(result.X + 14, result.Y + 65, result.Width - 28, 29), UiTheme.FONT_PIXEL_LARGE);
                    int inputWidth = RarityStyle.badgeWidth(g, first.getRarity());
                    RarityStyle.paintBadge(g, result.X + 14, result.Y + 95, 23, result.Width - 28, first.getRarity());
                    int outputX = result.X + 44 + inputWidth;
                    g.SetColor(UiTheme.TEXT_SECONDARY);
                    UiTheme.drawText(g, ">", outputX - 19, result.Y + 112);
                    RarityStyle.paintBadge(g, outputX, result.Y + 95, 23,
                        result.X + result.Width - outputX - 14, preview.getRarity());
                    g.SetFont(UiTheme.FONT_PIXEL_BODY);
                    g.SetColor(UiTheme.TEXT_SECONDARY);
                    int y = result.Y + 134;
                    string summary = preview.getSummary();
                    if (preview is Accessory a)
                    {
                        g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                        summary = a.effect();
                    }
                    string rarityPrefix = preview.getRarity().getLabel() + " | ";
                    if (summary.StartsWith(rarityPrefix, StringComparison.Ordinal)) summary = summary.Substring(rarityPrefix.Length);
                    foreach (string line in UiTheme.wrapText(summary, g.GetFontMetrics(), result.Width - 28))
                    {
                        UiTheme.drawText(g, line, result.X + 14, y);
                        y += 20;
                    }
                    Item second = controller.getSelectedFusionPartner();
                    if (player.isEquipped(first) || player.isEquipped(second))
                    {
                        g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                        g.SetColor(UiTheme.ACCENT_GOLD);
                        UiTheme.drawText(g, "Result is equipped automatically.", result.X + 14, y);
                        y += 20;
                    }
                    int artHeight = result.Y + result.Height - y - 9;
                    if (artHeight > 34)
                    {
                        ItemArtPainter.paint(g, preview.getArtId(),
                            new SwRect(result.X + 22, y, result.Width - 44, artHeight));
                    }
                }
            }

            int foot = list.Y + list.Height + 12;
            if (first != null)
            {
                button(g, new SwRect(list.X, foot, list.Width, 34),
                    "[Left] Change first item", hover, controller.clearFusionFirst, hits);
            }
            if (rows.Count > 0)
            {
                button(g, new SwRect(result.X, foot, result.Width, 34),
                    first == null ? "[Enter] Select first" : "[Enter] Fuse 2 into 1", hover,
                    controller.confirmFusionSelection, hits);
            }
            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g.SetColor(UiTheme.ACCENT_CYAN);
            UiTheme.drawText(g, controller.getLastFusionFeedback(), card.X + 22, card.Y + h - 18);
        }

        private static string itemLevel(Item item)
        {
            if (item is Weapon weapon) return "iLv " + weapon.getItemLevel();
            if (item is Armor armor) return "iLv " + armor.getItemLevel();
            return "";
        }

        private static void button(ISwGraphics g, SwRect bounds, string label, SwPoint? hover, Action action,
            List<OverlayRenderer.HitRegion> hits)
        {
            UiTheme.drawFlatButton(g, bounds, label, bounds.Contains(hover), false,
                UiTheme.ACCENT_CYAN, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new OverlayRenderer.HitRegion(bounds, action, null));
        }
    }
}
