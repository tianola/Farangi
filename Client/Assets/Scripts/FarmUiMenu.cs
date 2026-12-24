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
    // The title card: connect, retry, new game and quit.
    public sealed partial class FarmUi
    {
        private void ShowFailure(ConnectionPhase phase, string status)
        {
            cardTitle.text = FailureNotice.Title(phase);
            cardDetail.text = string.IsNullOrEmpty(status) ? FailureNotice.Detail(phase) : status;
            var retry = FailureNotice.CanRetry(phase);
            connectButton.gameObject.SetActive(retry);
            connectLabel.text = phase == ConnectionPhase.Idle ? menuPrimary ?? "Connect" : "Retry";
            if (phase == ConnectionPhase.Idle) cardTitle.text = MenuText.Title;
        }

        public void SetMenu(string summary, string primaryLabel, string newGame, bool idle)
        {
            if (menuSummary == null) return;
            if (menuSummary.text != summary) menuSummary.text = summary;
            menuPrimary = primaryLabel;
            if (idle && connectLabel.text != primaryLabel) connectLabel.text = primaryLabel;
            var showNew = idle && !string.IsNullOrEmpty(newGame);
            if (newGameButton.gameObject.activeSelf != showNew) newGameButton.gameObject.SetActive(showNew);
            if (showNew && newGameLabel.text != newGame) newGameLabel.text = newGame;
            // Without a farm to restart, Quit takes the middle of the row instead of hanging right.
            ((RectTransform)quitButton.transform).anchoredPosition = new Vector2(showNew ? 122 : 0, -180);
        }

        private void Overlay(Transform root, string defaultName, string defaultUrl)
        {
            overlay = Stretch("Connect overlay", root).gameObject;
            var dim = overlay.AddComponent<Image>(); dim.color = Dim;
            var card = Pill("Card", overlay.transform, new Vector2(.5f, .5f), new Vector2(560, 600), Vector2.zero, Panel);
            cardTitle = Text(card, MenuText.Title, 36, Ink, new Vector2(0, 256));
            cardTitle.fontStyle = FontStyle.Bold;
            cardDetail = Text(card, "Farm, craft, trade and explore.", 18, new Color(.38f, .32f, .23f), new Vector2(0, 208));
            ((RectTransform)cardDetail.transform).sizeDelta = new Vector2(500, 54);
            // The save line gets its own inset, so it reads as the state of the farm and never
            // runs into the tagline or the failure message above it.
            var summaryPlate = Pill("Save summary", card.transform, new Vector2(.5f, .5f), new Vector2(480, 70), new Vector2(0, 136), PanelSoft);
            summaryPlate.GetComponent<Image>().sprite = page;
            menuSummary = Text(summaryPlate, MenuText.Summary(null), 16, Ink);
            ((RectTransform)menuSummary.transform).sizeDelta = new Vector2(450, 62);
            FieldLabel(card, "Farmer name", new Vector2(0, 82));
            nameField = Field("Farmer name", card.transform, defaultName, new Vector2(0, 48));
            FieldLabel(card, "Valley server", new Vector2(0, 8));
            urlField = Field("Server URL", card.transform, defaultUrl, new Vector2(0, -26));
            connectButton = Button("Connect", card.transform, new Vector2(.5f, .5f), new Vector2(280, 68), new Vector2(0, -112), Moss, 26, out connectLabel, out _);
            newGameButton = Button("New game", card.transform, new Vector2(.5f, .5f), new Vector2(230, 50), new Vector2(-122, -212), Apricot, 18, out newGameLabel, out _);
            newGameButton.onClick.AddListener(() => NewGameRequested?.Invoke());
            newGameButton.gameObject.SetActive(false);
            quitButton = Button("Quit", card.transform, new Vector2(.5f, .5f), new Vector2(230, 50), new Vector2(122, -212), PanelSoft, 18, out _, out _);
            quitButton.onClick.AddListener(() => QuitRequested?.Invoke());
        }
    }
}
