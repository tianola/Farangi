using System;
using System.Collections.Generic;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StorybookFarm.Client
{
    // Chests and barter: what the two item panels show and which command a press raises.
    public sealed partial class FarmUi
    {
        private void Transfer(string action, string item)
        {
            if (string.IsNullOrEmpty(item) || string.IsNullOrEmpty(containerId)) return;
            if (ContainerRequested != null) ContainerRequested(action, containerId, item);
        }

        public void ShowContainer(ContainerSnapshot box)
        {
            if (box == null) return;
            containerId = box.id;
            craftPanel.SetActive(false); shopPanel.SetActive(false); bagPanel.SetActive(false); CloseDialogue();
            ToggleMap(false); CloseTrade();
            containerPanel.SetActive(true);
            storePage = 0;
            containerSignature = "!";
        }

        public void HideContainer()
        {
            if (containerPanel != null) containerPanel.SetActive(false);
        }

        public void ShowTrade(string partner, PlayerSnapshot me, PlayerSnapshot them)
        {
            if (tradePanel == null || string.IsNullOrEmpty(partner)) return;
            tradePartner = partner;
            tradeGiveItem = ""; tradeWantItem = ""; tradeSignature = "!";
            craftPanel.SetActive(false); shopPanel.SetActive(false); bagPanel.SetActive(false);
            ToggleMap(false); HideContainer(); CloseDialogue();
            tradeTitle.text = "Trade with " + partner;
            FillTrade(tradeMineButtons, tradeMineLabels, tradeMineItems, tradeMineNames, me?.items);
            FillTrade(tradeTheirsButtons, tradeTheirsLabels, tradeTheirsItems, tradeTheirsNames, them?.items);
            RefreshTradeLabels();
            tradePanel.SetActive(true);
        }

        public void CloseTrade()
        {
            if (tradePanel != null) tradePanel.SetActive(false);
            tradePartner = ""; tradeGiveItem = ""; tradeWantItem = "";
        }

        // The composer follows the snapshot: counts and partner items update while the card is open.
        public void RefreshTrade(FarmSnapshot farm, PlayerSnapshot local)
        {
            if ((previewHold && !previewCall) || !TradeOpen || farm?.players == null || local == null) return;
            PlayerSnapshot partner = null;
            foreach (var player in farm.players) if (player.name == tradePartner) { partner = player; break; }
            if (partner == null) { CloseTrade(); return; }
            var signature = tradePartner + "|" + tradeGiveItem + "|" + tradeWantItem;
            if (local.items != null) foreach (var slot in local.items) signature += "|" + slot.item + "x" + slot.count;
            if (partner.items != null) foreach (var slot in partner.items) signature += "|" + slot.item + "x" + slot.count;
            if (signature == tradeSignature) return;
            tradeSignature = signature;
            FillTrade(tradeMineButtons, tradeMineLabels, tradeMineItems, tradeMineNames, local.items);
            FillTrade(tradeTheirsButtons, tradeTheirsLabels, tradeTheirsItems, tradeTheirsNames, partner.items);
            RefreshTradeLabels();
        }

        public void SetIncomingTrade(TradeSnapshot offer)
        {
            if (tradeBanner == null) return;
            if (offer == null || string.IsNullOrEmpty(offer.from))
            {
                incomingFrom = "";
                if (tradeBanner.activeSelf) tradeBanner.SetActive(false);
                return;
            }
            incomingFrom = offer.from;
            if (!tradeBanner.activeSelf) tradeBanner.SetActive(true);
            tradeBannerText.text = offer.wantCount == 0
                ? offer.from + " offers " + offer.giveCount + " " + offer.giveName + " (gift)  ·  " + offer.secondsLeft + "s"
                : offer.from + " offers " + offer.giveCount + " " + offer.giveName + " for " + offer.wantCount +
                  " " + offer.wantName + "  ·  " + offer.secondsLeft + "s";
        }

        private void SelectTradeItem(bool mine, int index)
        {
            if (mine) tradeGiveItem = tradeMineItems[index];
            else tradeWantItem = tradeTheirsItems[index];
            tradeSignature = "!";
            RefreshTradeLabels();
        }

        private void RefreshTradeLabels()
        {
            tradeGiveLabel.text = "You give: " + (string.IsNullOrEmpty(tradeGiveItem)
                ? "—" : NameOf(tradeGiveItem, tradeMineItems, tradeMineNames));
            tradeWantLabel.text = "You get: " + (string.IsNullOrEmpty(tradeWantItem)
                ? "— (gift)" : NameOf(tradeWantItem, tradeTheirsItems, tradeTheirsNames));
        }

        private static string NameOf(string item, string[] items, string[] names)
        {
            for (int i = 0; i < items.Length; i++) if (items[i] == item) return names[i];
            return item;
        }

        private static void FillTrade(Button[] buttons, Text[] labels, string[] items, string[] names, ItemSlot[] slots)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var slot = slots != null && i < slots.Length ? slots[i] : null;
                items[i] = slot?.item ?? "";
                names[i] = slot?.name ?? "";
                buttons[i].gameObject.SetActive(slot != null);
                if (slot != null) labels[i].text = slot.name + "  x" + slot.count;
            }
        }

        private void SendTradeOffer()
        {
            if (string.IsNullOrEmpty(tradePartner)) return;
            TradeOfferRaised?.Invoke(tradePartner, tradeGiveItem ?? "", tradeWantItem ?? "");
        }

        private void RespondToTrade(bool accept) => TradeRespondRaised?.Invoke(incomingFrom, accept);

        public void RefreshContainer(FarmSnapshot farm, PlayerSnapshot local)
        {
            if (previewHold && !previewCall) return;
            if (!ContainerOpen || farm?.containers == null) return;
            ContainerSnapshot box = null;
            foreach (var entry in farm.containers)
                if (entry.id == containerId) { box = entry; break; }
            if (box == null) { HideContainer(); return; }

            var signature = box.id + "|" + box.weight + "|" + storePage;
            if (box.items != null)
                foreach (var slot in box.items) signature += "|" + slot.item + "x" + slot.count;
            if (local?.items != null)
                foreach (var slot in local.items) signature += "|" + slot.item + "x" + slot.count;
            if (signature == containerSignature) return;
            containerSignature = signature;

            containerTitle.text = box.label;
            containerLeft.text = "Stored  " + Mathf.RoundToInt(box.weight) + "/" +
                                 Mathf.RoundToInt(box.capacityKg) + " kg";
            containerRight.text = local == null ? "Pack" :
                "Pack  " + Mathf.RoundToInt(local.weight) + "/" + Mathf.RoundToInt(local.capacity) + " kg";
            for (int i = 0; i < 5; i++)
            {
                var stored = box.items != null && i < box.items.Length ? box.items[i] : null;
                takeButtons[i].gameObject.SetActive(stored != null);
                takeItems[i] = stored == null ? null : stored.item;
                if (stored != null) takeLabels[i].text = "Take " + stored.name + " x" + stored.count;

                var carriedIndex = storePage * 5 + i;
                var carried = local != null && local.items != null && carriedIndex < local.items.Length
                    ? local.items[carriedIndex] : null;
                storeButtons[i].gameObject.SetActive(carried != null);
                storeItems[i] = carried == null ? null : carried.item;
                if (carried != null) storeLabels[i].text = "Store " + carried.name + " x" + carried.count;
            }
        }
    }
}
