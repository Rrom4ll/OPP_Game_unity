using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Trade;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Exact port of <c>dungeon.swing.render.MerchantRenderer</c>.</summary>
    internal sealed class MerchantRenderer
    {
        public void paint(ISwGraphics g, int width, int height, GameController controller, SwPoint? hover,
            List<OverlayRenderer.HitRegion> hits)
        {
            Merchant merchant = controller.getGame().getMap().getMerchant();
            if (merchant == null) return;

            Player player = controller.getGame().getPlayer();
            bool selling = controller.isMerchantSelling();
            var indices = controller.getMerchantItemIndices();
            int selected = controller.getMerchantSelection();
            int w = Math.Min(940, width - 48);
            int h = Math.Min(582, height - 104);
            if (w < 360 || h < 294) return;
            SwRect card = new SwRect((width - w) / 2, (height - h) / 2, w, h);
            UiTheme.drawRetroFrame(g, card, UiTheme.BG_CARD, UiTheme.ACCENT_GOLD);

            g.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, "Wandering Merchant", card.X + 24, card.Y + 39);
            button(g, new SwRect(card.X + w - 146, card.Y + 17, 122, 32),
                "[Esc] Leave", hover, false, controller.closeOverlay, hits);
            g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
            g.SetColor(UiTheme.ACCENT_GOLD);
            UiTheme.drawText(g, player.getGold() + " Gold", card.X + 24, card.Y + 75);

            int tabs = card.Y + 96;
            button(g, new SwRect(card.X + 24, tabs, 112, 34), "Buy",
                hover, !selling, () => controller.showMerchantTab(false), hits);
            button(g, new SwRect(card.X + 144, tabs, 112, 34), "Sell",
                hover, selling, () => controller.showMerchantTab(true), hits);

            int listWidth = (w - 62) / 2;
            SwRect list = new SwRect(card.X + 24, tabs + 46, listWidth, h - 207);
            SwRect details = new SwRect(list.X + list.Width + 14, list.Y, listWidth, list.Height);
            UiTheme.drawBox(g, list, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            UiTheme.drawBox(g, details, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);

            if (indices.Count == 0)
            {
                g.SetFont(UiTheme.FONT_PIXEL_BODY);
                g.SetColor(UiTheme.TEXT_MUTED);
                UiTheme.drawText(g, "No unequipped items to sell.", list.X + 14, list.Y + 28);
            }
            else
            {
                int rowHeight = 39;
                int visible = Math.Max(1, (list.Height - 12) / rowHeight);
                int first = Math.Max(0, Math.Min(selected - visible / 2, indices.Count - visible));
                for (int i = first; i < Math.Min(indices.Count, first + visible); i++)
                {
                    int index = indices[i];
                    Item item = selling ? player.getInventory()[index] : merchant.getOffers()[index].item;
                    bool sold = !selling && merchant.isSold(index);
                    int quantity = selling ? 1 : merchant.getOffers()[index].quantity;
                    string price = (quantity > 1 ? "\u00d7" + quantity + "  " : "")
                        + (sold ? "Sold" : (selling ? Merchant.sellPrice(item) : merchant.getOffers()[index].price) + " G");
                    SwRect row = new SwRect(list.X + 7, list.Y + 7 + (i - first) * rowHeight, list.Width - 14, rowHeight - 4);
                    RarityStyle.paintRow(g, row, item.getRarity(), i == selected, UiTheme.ACCENT_GOLD);
                    g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    int priceWidth = UiTheme.textWidth(g.GetFontMetrics(), price);
                    g.SetColor(sold ? UiTheme.TEXT_MUTED : UiTheme.ACCENT_GOLD);
                    UiTheme.drawText(g, price, row.X + row.Width - priceWidth - 9, row.Y + 23);
                    int nameWidth = row.Width - priceWidth - 29;
                    OverlayRenderer.paintItemName(g, item,
                        new SwRect(row.X + 9, row.Y, nameWidth, 19), UiTheme.FONT_PIXEL_BODY);
                    RarityStyle.paintBadge(g, row.X + 10, row.Y + 18, 15, nameWidth, item.getRarity());
                    int selection = i;
                    hits.Add(new OverlayRenderer.HitRegion(row, () => controller.selectMerchantRow(selection), null));
                }

                int selIdx = indices[selected];
                Item selItem = selling ? player.getInventory()[selIdx] : merchant.getOffers()[selIdx].item;
                bool selSold = !selling && merchant.isSold(selIdx);
                int selPrice = selling ? Merchant.sellPrice(selItem) : merchant.getOffers()[selIdx].price;
                OverlayRenderer.paintItemName(g, selItem,
                    new SwRect(details.X + 14, details.Y + 10, details.Width - 28, 30), UiTheme.FONT_PIXEL_LARGE);
                RarityStyle.paintBadge(g, details.X + 14, details.Y + 43, 22, details.Width - 28, selItem.getRarity());
                g.SetFont(UiTheme.FONT_PIXEL_BODY);
                g.SetColor(UiTheme.TEXT_SECONDARY);
                int baseline = details.Y + 81;
                int selQty = selling ? 1 : merchant.getOffers()[selIdx].quantity;
                string summary = (selQty > 1 ? "Bundle of " + selQty + "  |  " : "") + selItem.getSummary();
                if (selItem is Accessory a)
                {
                    UiTheme.drawText(g, summary, details.X + 14, baseline);
                    baseline += 22;
                    summary = a.effect();
                    g.SetColor(UiTheme.TEXT_PRIMARY);
                }
                foreach (string line in UiTheme.wrapText(summary, g.GetFontMetrics(), details.Width - 28))
                {
                    UiTheme.drawText(g, line, details.X + 14, baseline);
                    baseline += 21;
                }
                int artTop = baseline + 8;
                int artHeight = details.Y + details.Height - 60 - artTop;
                if (artHeight >= 40)
                {
                    ItemArtPainter.paint(g, selItem.getArtId(),
                        new SwRect(details.X + 18, artTop, details.Width - 36, artHeight));
                }
                SwRect trade = new SwRect(details.X + 14, details.Y + details.Height - 46, details.Width - 28, 34);
                if (selSold)
                {
                    UiTheme.drawFlatButton(g, trade, "Sold", false, false, UiTheme.BORDER_SUBTLE, UiTheme.FONT_PIXEL_SMALL_BOLD);
                }
                else
                {
                    button(g, trade, "[Enter] " + (selling ? "Sell" : "Buy") + " for " + selPrice + " Gold",
                        hover, false, controller.tradeSelectedMerchantRow, hits);
                }
            }

            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g.SetColor(UiTheme.ACCENT_GOLD);
            UiTheme.drawText(g, controller.getLastMerchantFeedback(), card.X + 24, card.Y + h - 31);
            g.SetFont(UiTheme.FONT_PIXEL_SMALL);
            g.SetColor(UiTheme.TEXT_MUTED);
            UiTheme.drawText(g, "Left/Right Buy or Sell  |  Up/Down Select", card.X + 24, card.Y + h - 13);
        }

        private static void button(ISwGraphics g, SwRect bounds, string label, SwPoint? hover, bool active,
            Action clicked, List<OverlayRenderer.HitRegion> hits)
        {
            UiTheme.drawFlatButton(g, bounds, label, bounds.Contains(hover), active,
                UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_SMALL_BOLD);
            hits.Add(new OverlayRenderer.HitRegion(bounds, clicked, null));
        }
    }
}
