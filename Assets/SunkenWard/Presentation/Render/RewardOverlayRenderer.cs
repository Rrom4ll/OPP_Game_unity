using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Dedicated pixel-UI renderer for <see cref="OverlayMode.REWARD"/>.
    /// Exact port of <c>dungeon.swing.render.RewardOverlayRenderer</c>.
    /// </summary>
    public sealed class RewardOverlayRenderer
    {
        private const int TOP_CLEARANCE = 52;
        private const int BOTTOM_CLEARANCE = 76;

        public void paint(
            ISwGraphics g2,
            int w,
            int h,
            GameController controller,
            SwPoint? hover,
            List<OverlayRenderer.HitRegion> hits)
        {
            Game game = controller.getGame();
            Player player = game.getPlayer();
            RewardOffer offer = game.getActiveRewardOffer();
            RewardUiState uiState = controller.getRewardUiState();
            uiState.syncWithOffer(offer);

            int modalW = Math.Min(980, Math.Max(760, w - 48));
            int modalH = Math.Min(556, Math.Max(460, h - TOP_CLEARANCE - BOTTOM_CLEARANCE - 16));
            int modalX = Math.Max(12, (w - modalW) / 2);
            int modalY = Math.Max(TOP_CLEARANCE, TOP_CLEARANCE + (h - TOP_CLEARANCE - BOTTOM_CLEARANCE - modalH) / 2);
            SwRect modal = new SwRect(modalX, modalY, modalW, modalH);

            SwColor headerAccent = sourceAccentColor(offer != null ? offer.getSource() : RewardSource.LEVEL_UP);
            UiTheme.drawRetroFrame(g2, modal, UiTheme.BG_CARD, headerAccent);

            g2.SetColor(headerAccent);
            g2.FillRect(modal.X + 2, modal.Y + 2, modal.Width - 4, 4);

            string title = offer != null ? offer.getTitle() : "LEVEL UP REWARD";
            g2.SetFont(UiTheme.FONT_PIXEL_TITLE);
            g2.SetColor(offer != null && offer.getSource() != RewardSource.LEVEL_UP ? headerAccent : UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g2, title, modal.X + 24, modal.Y + 38);

            int pendingCount = game.getPendingRewardCount();
            string badgeText = offer != null && offer.getSource() == RewardSource.MASTERY
                ? "LEVEL " + offer.getSourceLevel()
                : pendingCount > 1
                    ? "QUEUE: " + pendingCount + " PENDING"
                    : (offer != null && offer.isImprovedQuality()
                        ? "IMPROVED \u00b7 " + CurseSpec.formatGuaranteeHeadlineStatic(game.getRewardConfig(), game.getRiskConfig())
                        : "CHOOSE 1 OF " + (offer != null ? offer.getCardCount() : 3));
            g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            SwFontMetrics bfm = g2.GetFontMetrics();
            int badgeW = UiTheme.textWidth(bfm, badgeText) + 20;
            SwRect badgeRect = new SwRect(modal.X + modal.Width - badgeW - 22, modal.Y + 14, badgeW, 30);
            SwColor badgeBorder = pendingCount > 1 ? UiTheme.ACCENT_GOLD : headerAccent;
            UiTheme.drawBox(g2, badgeRect, UiTheme.BG_PANE, badgeBorder);
            g2.SetColor(pendingCount > 1 ? UiTheme.ACCENT_GOLD : headerAccent);
            drawCenteredString(g2, badgeText, badgeRect.X, badgeRect.Width, badgeRect.Y + 21);

            if (offer == null)
            {
                g2.SetFont(UiTheme.FONT_PIXEL_BODY);
                g2.SetColor(UiTheme.TEXT_MUTED);
                drawCenteredString(g2, "No pending reward.", modal.X, modal.Width, modal.Y + modal.Height / 2);
                return;
            }

            if (offer.getSource() == RewardSource.MASTERY)
            {
                paintMasteries(g2, modal, controller, hover, hits, offer);
                return;
            }

            bool flipping = uiState.isFlipping();
            bool allFacesVisible = uiState.areAllFacesVisible(offer);
            int selectedIndex = offer.getSelectedIndex();

            int cardCount = offer.getCardCount();
            int outerPad = 26;
            int cardGap = 20;
            int totalGap = cardGap * Math.Max(0, cardCount - 1);
            int cardW = Math.Min(286, (modal.Width - outerPad * 2 - totalGap) / Math.Max(1, cardCount));
            int totalCardsW = cardW * cardCount + totalGap;
            int startX = modal.X + (modal.Width - totalCardsW) / 2;
            int cardY = modal.Y + 84;
            int cardH = modal.Height - 186;

            for (int i = 0; i < cardCount; i++)
            {
                bool faceVisible = uiState.isFaceVisible(offer, i);
                bool isSelected = allFacesVisible && selectedIndex == i;
                int yOffset = isSelected ? -6 : 0;
                SwRect slotRect = new SwRect(startX + i * (cardW + cardGap), cardY + yOffset, cardW, cardH);

                double scaleX = uiState.getHorizontalScale(i);
                int drawW = Math.Max(12, (int)Math.Round(slotRect.Width * scaleX));
                int drawX = slotRect.X + (slotRect.Width - drawW) / 2;
                SwRect drawRect = new SwRect(drawX, slotRect.Y, drawW, slotRect.Height);

                bool hovered = !flipping && slotRect.Contains(hover);
                bool interactive = !flipping && (!offer.isRevealed(i) || allFacesVisible);

                if (!faceVisible)
                {
                    paintNeutralCardBack(g2, drawRect, i, hovered && interactive, flipping && uiState.getFlippingCardIndex() == i);
                }
                else
                {
                    RewardCard card = offer.getRevealedCard(i);
                    if (card != null)
                    {
                        paintRevealedCardFace(
                            g2, drawRect, card, player, i, isSelected, hovered && interactive, allFacesVisible,
                            uiState.getFaceRevealAge(i), uiState.getPulseTime());
                    }
                }

                if (interactive)
                {
                    int cardIndex = i;
                    hits.Add(new OverlayRenderer.HitRegion(slotRect, () => controller.interactRewardCard(cardIndex), null));
                }
            }

            SwRect leave = new SwRect(modal.X + 24, modal.Y + modal.Height - 38, 160, 28);
            UiTheme.drawFlatButton(g2, leave, "[Esc] Close", leave.Contains(hover), false, UiTheme.BORDER_SUBTLE, UiTheme.FONT_PIXEL_SMALL);
            hits.Add(new OverlayRenderer.HitRegion(leave, () => controller.dispatchKey("ESCAPE"), null));

            bool canConfirm = allFacesVisible && selectedIndex >= 0 && offer.getSelectedCard() != null;
            int btnW = Math.Min(340, modal.Width - 80);
            int btnH = 44;
            SwRect confirmBtn = new SwRect(modal.X + (modal.Width - btnW) / 2, modal.Y + modal.Height - 84, btnW, btnH);

            if (canConfirm)
            {
                RewardCard chosen = offer.getSelectedCard();
                SwColor accent = rarityBorderColor(chosen.getRarity());
                UiTheme.drawFlatButton(g2, confirmBtn, "[Enter] Confirm", confirmBtn.Contains(hover), false, accent, UiTheme.FONT_PIXEL_MED);
                hits.Add(new OverlayRenderer.HitRegion(confirmBtn, () => controller.confirmRewardSelection(), null));
            }
            else if (!flipping && !offer.areAllRevealed())
            {
                UiTheme.drawFlatButton(g2, confirmBtn, "[R] Reveal All", confirmBtn.Contains(hover), false, headerAccent, UiTheme.FONT_PIXEL_MED);
                hits.Add(new OverlayRenderer.HitRegion(confirmBtn, () => controller.revealAllRewardCards(), null));
            }
            else
            {
                string disabledLabel = !allFacesVisible ? "Reveal cards" : "Select a card";
                UiTheme.drawBox(g2, confirmBtn, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
                g2.SetFont(UiTheme.FONT_PIXEL_MED);
                g2.SetColor(UiTheme.TEXT_MUTED);
                drawCenteredString(g2, disabledLabel, confirmBtn.X, confirmBtn.Width, confirmBtn.Y + 29);
            }
        }

        private void paintMasteries(ISwGraphics g, SwRect modal, GameController controller, SwPoint? hover,
            List<OverlayRenderer.HitRegion> hits, RewardOffer offer)
        {
            Player player = controller.getGame().getPlayer();
            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            g.SetColor(UiTheme.TEXT_SECONDARY);
            drawCenteredString(g, player.getAdventurerClass().title() + " \u00b7 Choose one permanent rank",
                modal.X, modal.Width, modal.Y + 75);

            int gap = 24;
            int width = Math.Min(350, (modal.Width - 72 - gap) / 2);
            int left = modal.X + (modal.Width - (2 * width + gap)) / 2;
            for (int i = 0; i < offer.getCardCount(); i++)
            {
                RewardCard card = offer.getRevealedCard(i);
                SwRect bounds = new SwRect(left + i * (width + gap), modal.Y + 106, width, modal.Height - 208);
                bool chosen = offer.getSelectedIndex() == i;
                SwColor accent = UiTheme.ACCENT_GOLD;
                UiTheme.drawRetroFrame(g, bounds, chosen ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_PANE,
                    chosen || bounds.Contains(hover) ? accent : UiTheme.BORDER_SUBTLE);
                g.SetFont(UiTheme.FONT_PIXEL_TITLE);
                g.SetColor(accent);
                drawCenteredString(g, card.getTitle(), bounds.X, bounds.Width, bounds.Y + 42);
                g.SetFont(UiTheme.FONT_PIXEL_BODY);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                drawCenteredString(g, "Rank " + card.preview(player).formatTransition(),
                    bounds.X, bounds.Width, bounds.Y + 82);
                int y = bounds.Y + 124;
                foreach (string line in UiTheme.wrapText(card.getDescription(), g.GetFontMetrics(), bounds.Width - 48))
                {
                    drawCenteredString(g, line, bounds.X, bounds.Width, y);
                    y += 23;
                }
                g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g.SetColor(chosen ? accent : UiTheme.TEXT_SECONDARY);
                drawCenteredString(g, "[" + (i + 1) + "] " + (chosen ? "Selected" : "Select"),
                    bounds.X, bounds.Width, bounds.Y + bounds.Height - 22);
                int index = i;
                hits.Add(new OverlayRenderer.HitRegion(bounds, () => controller.interactRewardCard(index), null));
            }

            SwRect pause = new SwRect(modal.X + 24, modal.Y + modal.Height - 50, 132, 30);
            UiTheme.drawFlatButton(g, pause, "[Esc] Pause", pause.Contains(hover), false,
                UiTheme.BORDER_SUBTLE, UiTheme.FONT_PIXEL_SMALL);
            hits.Add(new OverlayRenderer.HitRegion(pause, controller.openPause, null));

            SwRect confirm = new SwRect(modal.X + (modal.Width - 300) / 2, modal.Y + modal.Height - 72, 300, 44);
            if (offer.getSelectedIndex() >= 0)
            {
                UiTheme.drawFlatButton(g, confirm, "[Enter] Learn Mastery", confirm.Contains(hover), false,
                    UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_MED);
                hits.Add(new OverlayRenderer.HitRegion(confirm, () => controller.confirmRewardSelection(), null));
            }
            else
            {
                UiTheme.drawBox(g, confirm, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
                g.SetColor(UiTheme.TEXT_MUTED);
                g.SetFont(UiTheme.FONT_PIXEL_MED);
                drawCenteredString(g, "Select a mastery", confirm.X, confirm.Width, confirm.Y + 28);
            }
        }

        private static void paintNeutralCardBack(ISwGraphics g2, SwRect rect, int index, bool hovered, bool isFlipping)
        {
            SwColor border = hovered || isFlipping ? UiTheme.CARD_BACK_BORDER_HOVER : UiTheme.CARD_BACK_BORDER;
            UiTheme.drawRetroFrame(g2, rect, UiTheme.CARD_BACK_BG, border);

            SwRect? oldClip = g2.GetClip();
            g2.ClipRect(new SwRect(rect.X + 3, rect.Y + 3, Math.Max(0, rect.Width - 6), Math.Max(0, rect.Height - 6)));
            try
            {
                SwRect inner = new SwRect(rect.X + 10, rect.Y + 10, Math.Max(0, rect.Width - 20), Math.Max(0, rect.Height - 20));
                if (inner.Width > 8 && inner.Height > 8)
                {
                    g2.SetColor(UiTheme.CARD_BACK_PATTERN);
                    g2.DrawRect(inner.X, inner.Y, inner.Width - 1, inner.Height - 1);

                    const int step = 20;
                    for (int y = inner.Y + 14; y < inner.Y + inner.Height - 14; y += step)
                    {
                        for (int x = inner.X + 14; x < inner.X + inner.Width - 14; x += step)
                        {
                            g2.FillRect(x, y, 4, 4);
                        }
                    }
                }

                if (rect.Width >= 90)
                {
                    int crestW = Math.Min(84, rect.Width - 30);
                    int crestH = 84;
                    SwRect crest = new SwRect(rect.X + (rect.Width - crestW) / 2, rect.Y + (rect.Height - crestH) / 2 - 14, crestW, crestH);
                    UiTheme.drawBox(g2, crest, UiTheme.BG_PANE, border);
                    g2.SetFont(UiTheme.FONT_PIXEL_HERO);
                    g2.SetColor(hovered ? UiTheme.TEXT_PRIMARY : UiTheme.TEXT_SECONDARY);
                    drawCenteredString(g2, "?", crest.X, crest.Width, crest.Y + 52);

                    SwRect promptBar = new SwRect(rect.X + 18, rect.Y + rect.Height - 46, rect.Width - 36, 30);
                    UiTheme.drawBox(g2, promptBar,
                        hovered ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON,
                        hovered ? UiTheme.CARD_BACK_BORDER_HOVER : UiTheme.BORDER_SUBTLE);
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    g2.SetColor(hovered ? UiTheme.TEXT_PRIMARY : UiTheme.TEXT_SECONDARY);
                    drawCenteredString(g2, "[" + (index + 1) + "] Reveal", promptBar.X, promptBar.Width, promptBar.Y + 21);
                }
            }
            finally
            {
                g2.SetClip(oldClip);
            }
        }

        private void paintRevealedCardFace(
            ISwGraphics g2, SwRect drawRect, RewardCard card, Player player, int index,
            bool selected, bool hovered, bool canSelect, double revealAge, double pulseTime)
        {
            RewardRarity rarity = card.getRarity();
            SwColor rarityColor = rarityBorderColor(rarity);
            SwColor cardFill = rarityBackgroundColor(rarity);

            if (rarity.isLegendary())
            {
                paintLegendaryEffects(g2, drawRect, revealAge, pulseTime);
            }

            if (selected)
            {
                g2.SetColor(rarityColor);
                g2.DrawRect(drawRect.X - 3, drawRect.Y - 3, drawRect.Width + 5, drawRect.Height + 5);
                g2.DrawRect(drawRect.X - 2, drawRect.Y - 2, drawRect.Width + 3, drawRect.Height + 3);
            }
            else if (hovered && canSelect)
            {
                g2.SetColor(UiTheme.withAlpha(rarityColor, 0.65f));
                g2.DrawRect(drawRect.X - 2, drawRect.Y - 2, drawRect.Width + 3, drawRect.Height + 3);
            }

            UiTheme.drawRetroFrame(g2, drawRect, cardFill, rarityColor);

            SwRect? oldClip = g2.GetClip();
            g2.ClipRect(new SwRect(drawRect.X + 2, drawRect.Y + 2, Math.Max(0, drawRect.Width - 4), Math.Max(0, drawRect.Height - 4)));
            try
            {
                int stripeH = rarity.isLegendary() ? 6 : 4;
                g2.SetColor(rarityColor);
                g2.FillRect(drawRect.X + 2, drawRect.Y + 2, Math.Max(0, drawRect.Width - 4), stripeH);

                if (drawRect.Width < 110) return;

                int badgeW = RarityStyle.badgeWidth(g2, rarity);
                RarityStyle.paintBadge(g2, drawRect.X + Math.Max(8, (drawRect.Width - badgeW) / 2),
                    drawRect.Y + 18, 26, drawRect.Width - 16, rarity);
                RarityStyle.paintCardCorners(g2, drawRect, rarity);

                EquipmentRewardCard equipCard = card as EquipmentRewardCard;
                bool equipmentFace = equipCard != null;
                bool accessory = equipCard != null && equipCard.getItemDefinition().accessory().HasValue;

                g2.SetFont(UiTheme.FONT_PIXEL_LARGE);
                g2.SetColor(UiTheme.TEXT_PRIMARY);
                drawCenteredClipped(g2, card.getTitle(), drawRect.X + 12, drawRect.Width - 24,
                    drawRect.Y + (equipmentFace ? (drawRect.Height < 330 ? 66 : 78) : 98));

                if (equipmentFace)
                {
                    int top = drawRect.Height < 330 ? 71 : 89;
                    int bottom = drawRect.Height - (accessory ? 128 : 118);
                    ItemArtPainter.paint(g2, equipCard.getItemDefinition().getId(),
                        new SwRect(drawRect.X + 18, drawRect.Y + top, drawRect.Width - 36, Math.Max(16, bottom - top)));
                }

                g2.SetFont(accessory ? UiTheme.FONT_PIXEL_LARGE : UiTheme.FONT_PIXEL_HERO);
                g2.SetColor(rarityColor);
                string headline = (accessory ? equipCard.getSlot().getLabel() + "   " : "")
                    + card.getHeadlineDeltaForPlayer(player);
                drawCenteredClipped(g2, headline, drawRect.X + 12, drawRect.Width - 24,
                    drawRect.Y + (equipmentFace ? drawRect.Height - (accessory ? 108 : 84) : 138));

                if (equipmentFace)
                {
                    var definition = equipCard.getItemDefinition();
                    string desc = !definition.accessory().HasValue ? definition.getDescription() : card.getDescriptionForPlayer(player);
                    if (!string.IsNullOrWhiteSpace(desc))
                    {
                        g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                        g2.SetColor(UiTheme.TEXT_SECONDARY);
                        int textW = drawRect.Width - 28;
                        var descLines = UiTheme.wrapText(desc.Trim(), g2.GetFontMetrics(), textW);
                        int lineCount = Math.Min(accessory ? 3 : 2, descLines.Count);
                        int descY = drawRect.Y + drawRect.Height - (accessory ? 85 : lineCount > 1 ? 66 : 58);
                        for (int li = 0; li < lineCount; li++)
                        {
                            string line = descLines[li];
                            if (li == lineCount - 1 && descLines.Count > lineCount) line += "..";
                            drawCenteredClipped(g2, line, drawRect.X + 14, textW, descY + li * (accessory ? 16 : 14));
                        }
                    }
                }

                if (card is SkillRewardCard skillCard)
                {
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_PRIMARY);
                    drawCenteredClipped(g2, skillCard.getManaLabel(player),
                        drawRect.X + 14, drawRect.Width - 28, drawRect.Y + 167);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    var lines = UiTheme.wrapText(skillCard.getDescriptionForPlayer(player),
                        g2.GetFontMetrics(), drawRect.Width - 36);
                    int baseline = drawRect.Y + 195;
                    for (int li = 0; li < lines.Count; li++)
                    {
                        if (baseline >= drawRect.Y + drawRect.Height - 47) break;
                        drawCenteredString(g2, lines[li], drawRect.X + 18, drawRect.Width - 36, baseline);
                        baseline += 18;
                    }
                }
                else if (CapacityRewardDefinition.isCapacityCard(card))
                {
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    int baseline = drawRect.Y + 170;
                    foreach (string line in UiTheme.wrapText(card.getDescription(), g2.GetFontMetrics(), drawRect.Width - 36))
                    {
                        if (baseline >= drawRect.Y + drawRect.Height - 47) break;
                        drawCenteredString(g2, line, drawRect.X + 18, drawRect.Width - 36, baseline);
                        baseline += 18;
                    }
                }
                else if (!equipmentFace)
                {
                    RewardPreview preview = card.preview(player);
                    SwRect previewBox = new SwRect(drawRect.X + 14, drawRect.Y + 156, drawRect.Width - 28, 66);
                    UiTheme.drawBox(g2, previewBox, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);

                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    drawCenteredClipped(g2, preview.statLabel, previewBox.X + 6, previewBox.Width - 12, previewBox.Y + 23);

                    g2.SetFont(UiTheme.FONT_PIXEL_MED);
                    g2.SetColor(UiTheme.TEXT_PRIMARY);
                    drawCenteredClipped(g2, preview.formatTransition(), previewBox.X + 6, previewBox.Width - 12, previewBox.Y + 52);

                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_SECONDARY);
                    var lines = UiTheme.wrapText(card.getDescriptionForPlayer(player), g2.GetFontMetrics(), drawRect.Width - 30);
                    int dy = previewBox.Y + previewBox.Height + 24;
                    int maxDescY = drawRect.Y + drawRect.Height - 54;
                    for (int li = 0; li < lines.Count; li++)
                    {
                        if (dy > maxDescY) break;
                        drawCenteredString(g2, lines[li], drawRect.X + 14, drawRect.Width - 28, dy);
                        dy += 20;
                    }
                }

                SwRect footerBar = new SwRect(drawRect.X + 14, drawRect.Y + drawRect.Height - 44, drawRect.Width - 28, 30);
                if (selected)
                {
                    UiTheme.drawBox(g2, footerBar, rarityBadgeFill(rarity), rarityColor);
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    g2.SetColor(rarityColor);
                    drawCenteredString(g2, "SELECTED [" + (index + 1) + "]", footerBar.X, footerBar.Width, footerBar.Y + 21);
                }
                else if (canSelect)
                {
                    UiTheme.drawBox(g2, footerBar,
                        hovered ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON,
                        hovered ? rarityColor : UiTheme.BORDER_SUBTLE);
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                    g2.SetColor(hovered ? UiTheme.TEXT_PRIMARY : UiTheme.TEXT_SECONDARY);
                    drawCenteredString(g2, "[" + (index + 1) + "] Select", footerBar.X, footerBar.Width, footerBar.Y + 21);
                }
                else
                {
                    UiTheme.drawBox(g2, footerBar, UiTheme.BG_CARD, UiTheme.BORDER_SUBTLE);
                    g2.SetFont(UiTheme.FONT_PIXEL_SMALL);
                    g2.SetColor(UiTheme.TEXT_MUTED);
                    drawCenteredString(g2, "Revealed", footerBar.X, footerBar.Width, footerBar.Y + 21);
                }
            }
            finally
            {
                g2.SetClip(oldClip);
            }
        }

        private static void paintLegendaryEffects(ISwGraphics g2, SwRect rect, double revealAge, double pulseTime)
        {
            double pulse = 0.72 + 0.28 * Math.Sin(pulseTime * 5.0);

            for (int ring = 1; ring <= 4; ring++)
            {
                int pad = ring * 3;
                float alpha = (float)((0.42 - ring * 0.08) * pulse);
                if (alpha <= 0.02f) continue;
                g2.SetColor(UiTheme.withAlpha(UiTheme.RARITY_LEGENDARY, alpha));
                g2.DrawRect(rect.X - pad, rect.Y - pad, rect.Width + pad * 2 - 1, rect.Height + pad * 2 - 1);
                g2.DrawRect(rect.X - pad - 1, rect.Y - pad - 1, rect.Width + pad * 2 + 1, rect.Height + pad * 2 + 1);
            }

            g2.SetColor(UiTheme.RARITY_LEGENDARY_BRIGHT);
            const int cs = 6;
            g2.FillRect(rect.X - 2, rect.Y - 2, cs, 2);
            g2.FillRect(rect.X - 2, rect.Y - 2, 2, cs);
            g2.FillRect(rect.X + rect.Width - cs + 2, rect.Y - 2, cs, 2);
            g2.FillRect(rect.X + rect.Width, rect.Y - 2, 2, cs);
            g2.FillRect(rect.X - 2, rect.Y + rect.Height, cs, 2);
            g2.FillRect(rect.X - 2, rect.Y + rect.Height - cs + 2, 2, cs);
            g2.FillRect(rect.X + rect.Width - cs + 2, rect.Y + rect.Height, cs, 2);
            g2.FillRect(rect.X + rect.Width, rect.Y + rect.Height - cs + 2, 2, cs);

            if (revealAge >= 0.0 && revealAge < RewardUiState.LEGENDARY_BURST_DURATION_SECONDS)
            {
                double t = revealAge / RewardUiState.LEGENDARY_BURST_DURATION_SECONDS;
                float burstAlpha = (float)Math.Max(0.0, 1.0 - t);
                int cx = rect.X + rect.Width / 2;
                int cy = rect.Y + rect.Height / 2;
                int expand = (int)Math.Round(6 + t * 24);

                g2.SetColor(UiTheme.withAlpha(UiTheme.RARITY_LEGENDARY_BRIGHT, burstAlpha * 0.9f));
                g2.DrawRect(rect.X - expand, rect.Y - expand, rect.Width + expand * 2 - 1, rect.Height + expand * 2 - 1);

                int[] dx = { -1, 0, 1, 1, 1, 0, -1, -1 };
                int[] dy = { -1, -1, -1, 0, 1, 1, 1, 0 };
                for (int k = 0; k < dx.Length; k++)
                {
                    int sx = cx + dx[k] * (rect.Width / 2 + expand);
                    int sy = cy + dy[k] * (rect.Height / 2 + expand);
                    g2.SetColor(UiTheme.withAlpha(
                        k % 2 == 0 ? UiTheme.RARITY_LEGENDARY_BRIGHT : UiTheme.RARITY_LEGENDARY, burstAlpha));
                    g2.FillRect(sx - 3, sy - 3, 6, 6);
                }
            }
        }

        public static SwColor sourceAccentColor(RewardSource source) => source switch
        {
            RewardSource.EQUIPMENT_CHEST => UiTheme.CHEST_EQUIPMENT_RED,
            RewardSource.STATUS_CHEST => UiTheme.CHEST_STATUS_GREEN,
            RewardSource.SKILL_CHEST => UiTheme.CHEST_SKILL_BLUE,
            _ => UiTheme.ACCENT_GOLD
        };

        public static SwColor rarityBorderColor(RewardRarity rarity) => rarity switch
        {
            RewardRarity.RARE => UiTheme.RARITY_RARE,
            RewardRarity.EPIC => UiTheme.RARITY_EPIC,
            RewardRarity.LEGENDARY => UiTheme.RARITY_LEGENDARY,
            _ => UiTheme.RARITY_NORMAL
        };

        public static SwColor rarityBackgroundColor(RewardRarity rarity) => rarity switch
        {
            RewardRarity.RARE => UiTheme.RARITY_RARE_BG,
            RewardRarity.EPIC => UiTheme.RARITY_EPIC_BG,
            RewardRarity.LEGENDARY => UiTheme.RARITY_LEGENDARY_BG,
            _ => UiTheme.RARITY_NORMAL_BG
        };

        internal static SwColor rarityBadgeFill(RewardRarity rarity) => rarity switch
        {
            RewardRarity.RARE => new SwColor(20, 48, 86),
            RewardRarity.EPIC => new SwColor(56, 24, 88),
            RewardRarity.LEGENDARY => new SwColor(96, 16, 20),
            _ => new SwColor(46, 52, 66)
        };

        private static void drawCenteredString(ISwGraphics g2, string text, int x, int width, int baselineY)
        {
            SwFontMetrics fm = g2.GetFontMetrics();
            int tx = x + (width - UiTheme.textWidth(fm, text)) / 2;
            UiTheme.drawText(g2, text, tx, baselineY);
        }

        private static void drawCenteredClipped(ISwGraphics g2, string text, int x, int maxWidth, int baselineY)
        {
            SwFontMetrics fm = g2.GetFontMetrics();
            if (UiTheme.textWidth(fm, text) <= maxWidth)
            {
                drawCenteredString(g2, text, x, maxWidth, baselineY);
                return;
            }
            drawClippedString(g2, text, x, baselineY, maxWidth);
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
