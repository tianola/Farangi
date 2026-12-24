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
    // Screen-space UGUI built entirely at runtime: survival HUD, context actions, quick actions,
    // crafting and shop panels, touch joystick and the connect/retry overlay.
    // All per-frame mutation goes through cached setters; text is only re-assigned when it changes.
    public sealed partial class FarmUi
    {
        public readonly PointerStick Stick = new PointerStick();
        public event Action<string, string> ConnectRequested;
        public event Action LeaveRequested;
        public event Action MuteRequested;
        public event Action<FocusAction> ContextRequested;
        public event Action<string, float> CraftRequested;
        public event Action<string> BuyRequested;
        public event Action<string> MarketRequested;
        public event Action<string> QuickRequested;
        public event Action FarmBuildModeRequested;

        private Canvas canvas; private RectTransform safeRoot;
        private readonly ModalNavigation modalNavigation = new ModalNavigation();
        private Font font; private Sprite pill, circle, page, chip, flat, hud;
        private Text inventoryText, targetText, statusText, connText, actLabel, zoneText, modeText;
        private Text clockText;
        private Text goalText;
        private GameObject goalPlate;
        private string lastGoal = "!";
        private Text feedbackText;
        private float feedbackUntil;
        private Image actImage, connImage;
        private Button actButton, leaveButton, connectButton, journalButton;
        private Button farmBuildButton;
        private Text soundLabel;
        private GameObject overlay, joystickPad, targetPlate;
        private InputField nameField, urlField; private Text cardTitle, cardDetail, connectLabel;
        // Title menu (MainMenu drives it): a line about the save, New game and Quit beside the
        // join button, which reads Continue once the valley has a farm.
        private Text menuSummary, newGameLabel;
        private Button newGameButton, quitButton;
        private string menuPrimary;
        public event Action NewGameRequested;
        public event Action QuitRequested;
        public string MenuName => nameField != null ? nameField.text : "Farmer";
        public string MenuUrl => urlField != null ? urlField.text : "";
        private Rect lastSafe = new Rect(-1, -1, -1, -1);
        private string lastInventory = "!", lastTarget = "!", lastStatus = "!", lastConn = "!";
        private string lastZone = "!", lastMode = "!", lastClock = "!";
        private bool cinematic;
        private ConnectionPhase lastPhase = ConnectionPhase.Idle;
        private bool lastActOn; private string lastActText = "!";

        private readonly Image[] survivalFills = new Image[5];
        private readonly Text[] survivalLabels = new Text[5];
        private readonly Button[] contextButtons = new Button[4];
        private readonly Text[] contextLabels = new Text[4];
        private readonly FocusAction[] contextActions = new FocusAction[4];
        private readonly Button[] quickButtons = new Button[4];
        private readonly Text[] quickLabels = new Text[4];
        private int quickMounted;

        private GameObject craftPanel, shopPanel, bagPanel;
        private GameObject shopCard;
        private Text shopTitle;
        private GameObject marketActions;
        private readonly List<GameObject> shopEntries = new List<GameObject>();
        private int contentVersion = -1;
        private readonly Button[] recipeButtons = new Button[8];
        private readonly Text[] recipeLabels = new Text[8];
        private Text recipeDetail, precisionLabel;
        private Image markerFill;
        private RectTransform markerRect;
        private int recipePage;
        private string selectedRecipe = "axe";
        private float marker = .1f; private float markerDirection = 1f;

        private GameObject npcPanel;
        private Text npcNameText, npcRoleText, npcGreetingText, npcQuestTitleText;
        private Text npcQuestSummaryText, npcProgressText, npcRewardText, npcStatusText;
        private Button npcAcceptButton, npcTurnInButton;
        private string npcQuestId = "";
        public event Action<string, string> QuestRequested;
        // (store|takeItem, containerId, item)
        public event Action<string, string, string> ContainerRequested;

        // Social layer: a composer for the partner in reach and a banner for offers sent to you.
        private GameObject tradePanel, tradeBanner;
        private Text tradeTitle, tradeGiveLabel, tradeWantLabel, tradeBannerText;
        private readonly Button[] tradeMineButtons = new Button[4];
        private readonly Text[] tradeMineLabels = new Text[4];
        private readonly Button[] tradeTheirsButtons = new Button[4];
        private readonly Text[] tradeTheirsLabels = new Text[4];
        private readonly string[] tradeMineItems = new string[4];
        private readonly string[] tradeTheirsItems = new string[4];
        private readonly string[] tradeMineNames = new string[4];
        private readonly string[] tradeTheirsNames = new string[4];
        private string tradePartner = "", tradeGiveItem = "", tradeWantItem = "", incomingFrom = "";
        private string tradeSignature = "!";
        public event Action<string, string, string> TradeOfferRaised;
        public event Action<string, bool> TradeRespondRaised;
        public bool TradeOpen => tradePanel != null && tradePanel.activeSelf;

        private GameObject containerPanel;
        private Text containerTitle, containerLeft, containerRight;
        private readonly Button[] takeButtons = new Button[5];
        private readonly Text[] takeLabels = new Text[5];
        private readonly Button[] storeButtons = new Button[5];
        private readonly Text[] storeLabels = new Text[5];
        private readonly string[] takeItems = new string[5];
        private readonly string[] storeItems = new string[5];
        private string containerId = "";
        private string containerSignature = "!";
        private int storePage;

        private GameObject mapPanel;
        private RectTransform mapSurface, mapPlayerMarker;
        private Transform mapArt;
        private int mapSeed = 20261023;
        private Vector2 playerPosition;

        // Field-journal palette: parchment pages, ink, and the same four accents the world uses.
        private static readonly Color Ink = new Color(.20f, .15f, .10f, 1f);
        private static readonly Color Panel = new Color(.97f, .92f, .80f, .95f);
        // The play HUD is a dark, see-through plate with light text so the valley stays visible behind it.
        private static readonly Color HudPlate = new Color(.09f, .07f, .05f, .76f);
        private static readonly Color HudInk = new Color(1f, .96f, .86f, 1f);
        private static readonly Color PanelSoft = new Color(.91f, .84f, .68f, .96f);
        private static readonly Color Cream = new Color(1f, .99f, .94f, 1f);
        private static readonly Color Wood = new Color(.42f, .30f, .19f, .60f);
        private static readonly Color Moss = new Color(.30f, .44f, .24f, 1f);
        private static readonly Color Terracotta = new Color(.72f, .34f, .24f, 1f);
        private static readonly Color Apricot = new Color(.96f, .70f, .34f, 1f);
        private static readonly Color Grey = new Color(.78f, .74f, .66f, 1f);
        private static readonly Color Dim = new Color(.16f, .11f, .07f, .74f);
        private static readonly Color Sky = new Color(.30f, .50f, .58f, 1f);

        public bool IsTyping => (nameField != null && nameField.isFocused) || (urlField != null && urlField.isFocused);
        public event Action OverlayWantsRelaunch;
        public bool CurrentFocusIsSafeRoot { get; private set; }
        public void HideOverlayAndStartPlaying()
        {
            if (overlay != null) overlay.SetActive(false);
            CurrentFocusIsSafeRoot = (uiRootFocused() == safeRoot);
            if (safeRoot != null) safeRoot.gameObject.SetActive(!cinematic);
        }
        public void WantOverlayRelaunch()
        {
            OverlayWantsRelaunch?.Invoke();
        }
        private RectTransform uiRootFocused()
        {
            var current = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            while (current != null)
            {
                var parent = current.transform.parent as RectTransform;
                if (parent == safeRoot) return safeRoot;
                current = parent?.GetComponentInParent<RectTransform>()?.gameObject;
            }
            return null;
        }
        public Vector2 TouchAxes => InputGate.DeadZone(Stick.Axes, InputGate.StickDeadZone);
        public float Precision => 1f - Mathf.Abs(marker - .5f) * 2f;
        public bool PanelsOpen => TradeOpen ||
            (craftPanel != null && craftPanel.activeSelf) ||
            (shopPanel != null && shopPanel.activeSelf) ||
            (bagPanel != null && bagPanel.activeSelf) || DialogueOpen || ContainerOpen || PropertyOpen ||
            (mapPanel != null && mapPanel.activeSelf);

        public bool DialogueOpen => npcPanel != null && npcPanel.activeSelf;
        public bool ContainerOpen => containerPanel != null && containerPanel.activeSelf;

        public void Build(string defaultName, string defaultUrl, int worldSeed = 20261023)
        {
            mapSeed = worldSeed;
            Current = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            pill = UiArt.Plaque(); circle = UiArt.PixelCircle(); page = UiArt.Card(); chip = UiArt.Chip(); flat = UiArt.Pill(); hud = UiArt.Hud();
            var go = new GameObject("Valley HUD");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            go.AddComponent<GraphicRaycaster>();
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;

            safeRoot = Stretch("Safe Root", go.transform);
            BuildHud(safeRoot);
            Bag(safeRoot);
            Panels(safeRoot);
            BuildPropertyPanel(safeRoot);
            Dialogue(safeRoot);
            Containers(safeRoot);
            Trade(safeRoot);
            WorldMap(safeRoot);
            Overlay(go.transform, defaultName, defaultUrl);
        }

        private void Bag(Transform parent)
        {
            // The bag panel is toggled with I; the compact line in the HUD is always visible.
            bagPanel = Stretch("Bag overlay", safeRoot).gameObject;
            var dim = bagPanel.AddComponent<Image>(); dim.color = Dim;
            var card = Pill("Field journal", bagPanel.transform, new Vector2(.5f, .5f), new Vector2(780, 540), Vector2.zero,
                new Color(.96f, .92f, .80f, 1f));
            Text(card, "FIELD JOURNAL", 30, Ink, new Vector2(0, 232)).fontStyle = FontStyle.Bold;
            journalHeader = Text(card, "", 16, new Color(.38f, .32f, .23f), new Vector2(0, 202));
            var tabNames = new[] { "Pack", "Skills", "Quests" };
            for (int i = 0; i < 3; i++)
            {
                var tab = i;
                journalTabs[i] = Button(tabNames[i], card.transform, new Vector2(.5f, .5f), new Vector2(150, 38),
                    new Vector2((i - 1) * 160, 166), PanelSoft, 18, out _, out _);
                journalTabs[i].onClick.AddListener(() => ShowJournalTab(tab));
            }
            var viewport = new GameObject("Journal pages").AddComponent<RectTransform>();
            viewport.SetParent(card.transform, false);
            viewport.anchorMin = viewport.anchorMax = new Vector2(.5f, .5f);
            viewport.anchoredPosition = new Vector2(0, -36);
            viewport.sizeDelta = new Vector2(700, 320);
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = Text(viewport.gameObject, "", 18, Ink);
            var listRect = (RectTransform)list.transform;
            listRect.anchorMin = new Vector2(0, 1); listRect.anchorMax = new Vector2(1, 1);
            listRect.pivot = new Vector2(0, 1); listRect.anchoredPosition = Vector2.zero;
            listRect.sizeDelta = new Vector2(-12, 320);
            list.alignment = TextAnchor.UpperLeft;
            list.verticalOverflow = VerticalWrapMode.Overflow;
            var fitter = list.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = listRect;
            scroll.horizontal = false; scroll.vertical = true; scroll.inertia = true; scroll.scrollSensitivity = 28;
            bagList = list;
            var hint = Text(card, "J  Open or close\nEsc  Close", 14, new Color(.38f, .32f, .23f), new Vector2(-270, -226));
            ((RectTransform)hint.transform).sizeDelta = new Vector2(200, 44);
            hint.alignment = TextAnchor.MiddleLeft;
            Button("Close", card.transform, new Vector2(.5f, 0f), new Vector2(160, 46), new Vector2(0, 26), Terracotta, 20, out _, out _)
                .onClick.AddListener(() => ToggleBag(false));
            ShowJournalTab(0);
            bagPanel.SetActive(false);
        }

        private Text bagList, journalHeader;
        private int journalTab;
        private readonly string[] journalPages = { "", "", "" };
        private readonly Button[] journalTabs = new Button[3];

        private void ShowJournalTab(int index)
        {
            journalTab = Mathf.Clamp(index, 0, journalPages.Length - 1);
            for (int i = 0; i < journalTabs.Length; i++)
                if (journalTabs[i] != null) Recolor(journalTabs[i].GetComponent<Image>(), i == journalTab ? Apricot : PanelSoft);
            if (bagList != null && bagList.text != journalPages[journalTab]) bagList.text = journalPages[journalTab];
        }

        public void ShowNpc(NpcSnapshot npc, PlayerSnapshot local)
        {
            if (npc == null) { return; }
            npcQuestId = npc.questId ?? "";
            npcNameText.text = npc.name;
            npcRoleText.text = npc.role + "  ·  " + npc.activity + "  ·  " + npc.place;
            npcGreetingText.text = "\u201c" + npc.greeting + "\u201d";

            QuestSnapshot quest = null;
            if (local?.quests != null)
                foreach (var entry in local.quests)
                    if (entry.id == npc.questId) { quest = entry; break; }

            var hasQuest = npc.hasQuest && !string.IsNullOrEmpty(npc.questId);
            var completed = quest != null && quest.status == "completed";
            var active = quest != null && quest.status == "active";
            var ready = active && quest.ready;
            var prerequisiteMet = string.IsNullOrEmpty(npc.prerequisiteId);
            if (!prerequisiteMet && local?.quests != null)
                foreach (var entry in local.quests)
                    if (entry.id == npc.prerequisiteId && entry.status == "completed")
                    {
                        prerequisiteMet = true; break;
                    }

            npcQuestTitleText.text = hasQuest ? npc.questTitle : "No task right now";
            npcQuestSummaryText.text = hasQuest
                ? npc.questSummary
                : "Come back after the next harvest and we will talk.";
            if (!hasQuest)
            {
                npcProgressText.text = "";
                npcRewardText.text = "";
                npcStatusText.text = "";
            }
            else if (completed)
            {
                npcProgressText.text = "Completed";
                npcRewardText.text = "Reward: " + npc.questReward;
                npcStatusText.text = "Nothing more to do here.";
            }
            else if (active)
            {
                npcProgressText.text = "Progress: " + quest.progress;
                npcRewardText.text = "Reward: " + npc.questReward;
                npcStatusText.text = ready ? "Ready to hand in." : "Objective: " + npc.questObjective;
            }
            else if (!prerequisiteMet)
            {
                npcProgressText.text = "Locked";
                npcRewardText.text = "Reward: " + npc.questReward;
                npcStatusText.text = "Finish '" + npc.prerequisiteTitle + "' first.";
            }
            else
            {
                npcProgressText.text = "Objective: " + npc.questObjective;
                npcRewardText.text = "Reward: " + npc.questReward;
                npcStatusText.text = "Not started.";
            }

            npcAcceptButton.gameObject.SetActive(hasQuest && !active && !completed && prerequisiteMet);
            npcTurnInButton.gameObject.SetActive(ready);
            craftPanel.SetActive(false);
            shopPanel.SetActive(false);
            bagPanel.SetActive(false);
            ToggleMap(false); HideContainer(); CloseTrade();
            npcPanel.SetActive(true);
        }

        public void HideNpc()
        {
            CloseDialogue();
        }

        private void ChooseQuest(string action)
        {
            var questId = npcQuestId;
            CloseDialogue();
            if (string.IsNullOrEmpty(questId)) return;
            if (QuestRequested != null) QuestRequested(action, questId);
        }

        public void ToggleCraft(bool? open = null)
        {
            var next = open ?? !craftPanel.activeSelf;
            craftPanel.SetActive(next);
            if (next) { RefreshRecipes(); shopPanel.SetActive(false); bagPanel.SetActive(false); ToggleMap(false); CloseTrade(); HideContainer(); CloseDialogue(); }
        }

        public void ToggleShop(bool? open = null)
        {
            var next = open ?? !shopPanel.activeSelf;
            shopPanel.SetActive(next);
            if (next)
            {
                shopTitle.text = "General store";
                marketActions.SetActive(false);
                BuildShopEntries();
                craftPanel.SetActive(false); bagPanel.SetActive(false); ToggleMap(false); CloseTrade(); HideContainer(); CloseDialogue();
            }
        }

        public void ToggleMarket(bool? open = null)
        {
            var next = open ?? !shopPanel.activeSelf;
            shopPanel.SetActive(next);
            if (next)
            {
                shopTitle.text = "Market stall";
                marketActions.SetActive(true);
                BuildShopEntries();
                craftPanel.SetActive(false); bagPanel.SetActive(false); ToggleMap(false); CloseTrade(); HideContainer(); CloseDialogue();
            }
        }

        public void ShowFeedback(string message, bool success, string detail = "")
        {
            if (feedbackText == null) return;
            feedbackText.text = (success ? "✓  " : "!  ") + (message ?? "Action complete.") +
                (string.IsNullOrEmpty(detail) ? "" : "  ·  " + detail);
            feedbackText.color = success ? Ink : Terracotta;
            feedbackText.transform.parent.gameObject.SetActive(true);
            feedbackUntil = Time.unscaledTime + 2.4f;
            feedbackText.transform.parent.localScale = Vector3.one * .88f;
        }

        public void ToggleBag(bool? open = null)
        {
            var next = open ?? !bagPanel.activeSelf;
            bagPanel.SetActive(next);
            if (next) { craftPanel.SetActive(false); shopPanel.SetActive(false); ToggleMap(false); CloseTrade(); HideContainer(); CloseDialogue(); }
        }

        private void CloseDialogue()
        {
            if (npcPanel != null) npcPanel.SetActive(false);
        }

        private RecipeView[] PageRecipes()
        {
            var all = ClientContent.Recipes;
            var page = new RecipeView[8];
            for (int i = 0; i < 8; i++)
            {
                var index = recipePage * 8 + i;
                page[i] = index < all.Length ? all[index] : null;
            }
            return page;
        }

        // Mods can grow the recipe book past three screens, so the page count is data too.
        private int RecipePageCount() => Math.Max(1, (ClientContent.Recipes.Length + 7) / 8);

        private void RefreshRecipes()
        {
            var page = PageRecipes();
            for (int i = 0; i < 8; i++)
            {
                var recipe = page[i];
                if (recipe == null) { recipeButtons[i].gameObject.SetActive(false); continue; }
                recipeButtons[i].gameObject.SetActive(true);
                recipeLabels[i].text = recipe.name;
                var id = recipe.id;
                var selected = id == selectedRecipe;
                recipeButtons[i].GetComponent<Image>().color = selected ? new Color(1f, .88f, .62f, 1f)
                    : Cream;
            }
        }

        private void SelectRecipe(int index)
        {
            var recipe = PageRecipes()[index];
            if (recipe == null) return;
            selectedRecipe = recipe.id;
            recipeDetail.text = recipe.name + "  ·  " + recipe.cost + "  ·  " + recipe.station;
            RefreshRecipes();
        }

        public void OpenCraft()
        {
            recipePage = 0;
            ToggleCraft(true);
            SelectRecipe(0);
        }

        // ---- per-frame refresh ----

        public void SetMuteState(bool muted)
        {
            if (soundLabel != null) soundLabel.text = muted ? "Sound off" : "Sound on";
        }

        public void SetZone(string zone, string character, string mode)
        {
            Set(ref lastZone, zoneText, string.IsNullOrEmpty(character) ? zone : zone + "  ·  " + character);
            Set(ref lastMode, modeText, mode ?? "");
            ShowIf(modePlate, !string.IsNullOrEmpty(lastMode));
        }

        public void SetFarmMode(bool on)
        {
            // Biome/farm context hook retained for the bootstrap. Build placement is separate.
        }

        public void SetBuildMode(bool on)
        {
            if (toolBuildImage != null) Recolor(toolBuildImage, on ? Apricot : HudPlate);
            Set(ref lastMode, modeText, on ? "BUILD MODE  ·  choose land and press E to place a garden bed" : "");
            ShowIf(modePlate, !string.IsNullOrEmpty(lastMode));
        }

        public void SetCinematic(bool on)
        {
            cinematic = on;
            var wantOverlay = !on && lastPhase != ConnectionPhase.Connected;
            if (wantOverlay && overlay != null && !overlay.activeSelf) { overlay.SetActive(true); safeRoot?.gameObject.SetActive(false); }
            else if (!wantOverlay && overlay != null && overlay.activeSelf) { overlay.SetActive(false); safeRoot?.gameObject.SetActive(true); }
        }

        public void Tick(FarmSnapshot farm, string targetLine, string statusLine)
        {
            // A content payload arriving mid-session swaps the lists underneath the panels, so an
            // open shelf or recipe book is redrawn instead of showing the previous packs.
            if (contentVersion != ClientContent.Version)
            {
                contentVersion = ClientContent.Version;
                if (shopPanel != null && shopPanel.activeSelf) BuildShopEntries();
                if (craftPanel != null && craftPanel.activeSelf) RefreshRecipes();
            }
            ApplySafeArea();
            if (shopPurse != null && shopPanel != null && shopPanel.activeSelf && walletTexts[0] != null) shopPurse.text = "Coins " + walletTexts[0].text;
            var modal = ActiveModal();
            modalNavigation.Update(modal == null ? null : modal.transform,
                EventSystem.current, Gamepad.current != null);
            if (feedbackText != null && feedbackText.transform.parent.gameObject.activeSelf)
            {
                var left = Mathf.Max(0f, feedbackUntil - Time.unscaledTime);
                feedbackText.transform.parent.localScale = Vector3.one * Mathf.Lerp(1f, .94f, Mathf.Clamp01((2.4f - left) * 2f));
                if (left <= 0f) feedbackText.transform.parent.gameObject.SetActive(false);
            }
            Marker(Time.deltaTime);
            RestoreSafeRootWhenOverlayIsDown();
            Set(ref lastTarget, targetText, targetLine);
            ShowIf(targetPlate, !string.IsNullOrEmpty(targetLine) && targetLine != "No target");
            Set(ref lastStatus, statusText, statusLine ?? "");
            ShowIf(statusPlate, !string.IsNullOrEmpty(statusLine));
        }

        private GameObject ActiveModal()
        {
            if (overlay != null && overlay.activeInHierarchy) return overlay;
            if (mapPanel != null && mapPanel.activeInHierarchy) return mapPanel;
            if (tradePanel != null && tradePanel.activeInHierarchy) return tradePanel;
            if (containerPanel != null && containerPanel.activeInHierarchy) return containerPanel;
            if (propertyPanel != null && propertyPanel.activeInHierarchy) return propertyPanel;
            if (npcPanel != null && npcPanel.activeInHierarchy) return npcPanel;
            if (bagPanel != null && bagPanel.activeInHierarchy) return bagPanel;
            if (shopPanel != null && shopPanel.activeInHierarchy) return shopPanel;
            if (craftPanel != null && craftPanel.activeInHierarchy) return craftPanel;
            return null;
        }

        private void RestoreSafeRootWhenOverlayIsDown()
        {
            if (CurrentFocusIsSafeRoot)
            {
                var showingOverlay = overlay != null && overlay.activeSelf;
                if (!showingOverlay)
                {
                    safeRoot?.gameObject.SetActive(true);
                    CurrentFocusIsSafeRoot = false;
                }
                else if (!safeRoot.gameObject.activeSelf)
                {
                    safeRoot.gameObject.SetActive(true);
                    CurrentFocusIsSafeRoot = false;
                }
            }
        }

        private void Marker(float dt)
        {
            if (markerRect == null || craftPanel == null || !craftPanel.activeInHierarchy) return;
            marker += markerDirection * dt * .5f;
            if (marker >= 1f) { marker = 1f; markerDirection = -1f; }
            if (marker <= 0f) { marker = 0f; markerDirection = 1f; }
            markerRect.anchorMin = new Vector2(marker, .5f);
            markerRect.anchorMax = new Vector2(marker, .5f);
            if (markerFill != null) markerFill.rectTransform.sizeDelta = new Vector2(marker * 420f, 18f);
            if (precisionLabel != null) precisionLabel.text = "Precision " + Mathf.RoundToInt(Precision * 100f) + "%";
        }

        public void SetProfile(PlayerSnapshot local, WorldSnapshot world, FarmSnapshot farm)
        {
            if (farm != null) SetWallet(HudText.Inventory(farm));
            if (local != null)
            {
                survivalFills[0].fillAmount = local.hunger / 100f;
                survivalFills[1].fillAmount = local.thirst / 100f;
                survivalFills[2].fillAmount = local.fatigue / 100f;
                survivalFills[3].fillAmount = local.hygiene / 100f;
                survivalFills[4].fillAmount = local.health / 100f;
                SetVitalLabel(0, "Hunger", local.hunger); SetVitalLabel(1, "Thirst", local.thirst);
                SetVitalLabel(2, "Rest", local.fatigue); SetVitalLabel(3, "Clean", local.hygiene);
                SetVitalLabel(4, "Health", local.health);
                journalPages[0] = HudText.Bag(local);
                journalPages[1] = HudText.Skills(local);
                journalPages[2] = HudText.Journal(local);
                if (journalHeader != null) journalHeader.text = HudText.Profile(local);
                ShowJournalTab(journalTab);
            }
            SetClockLine(HudText.Clock(world));
        }

        public void SetGoal(string line)
        {
            if (goalPlate == null || line == null || line == lastGoal) return;
            lastGoal = line;
            goalText.text = line;
            goalPlate.SetActive(line.Length > 0);
        }

        public void SetFocus(FarmFocus focus, int countdown)
        {
            var primary = focus?.Primary;
            currentPrimary = primary;
            if (primary == null)
            {
                actLabel.text = "Act";
                actImage.color = Grey;
                actButton.interactable = false;
                lastActText = "Act";
            }
            else
            {
                var label = "E: " + primary.label;
                if (countdown > 0) label += "  " + HudText.Countdown(countdown);
                if (label != lastActText) { lastActText = label; actLabel.text = label; }
                actImage.color = Apricot;
                actButton.interactable = true;
            }
            for (int i = 0; i < 4; i++)
            {
                var action = focus != null && focus.actions.Count > i + 1 ? focus.actions[i + 1] : null;
                contextActions[i] = action;
                contextButtons[i].gameObject.SetActive(action != null);
                if (action != null) contextLabels[i].text = action.label;
            }
        }

        public void SetQuickState(bool connected, bool mounted, bool pvp)
        {
            quickMounted = mounted ? 1 : 0;
            quickLabels[3].text = mounted ? "On foot" : "Ride";
            quickLabels[2].text = pvp ? "PvP on" : "PvP off";
            Recolor(quickButtons[2].GetComponent<Image>(), pvp ? Terracotta : HudPlate);
            foreach (var button in quickButtons) button.interactable = connected;
        }

        public void SetPhase(ConnectionPhase phase, FarmSession session)
        {
            // The welcome/retry card and the HUD are siblings under the canvas and are never
            // visible together: the card owns the screen until the session reports Connected.
            var connected = phase == ConnectionPhase.Connected;
            var showOverlay = !cinematic && !connected;
            // Cinematic (the sample tour's review captures) means the art only: no HUD plates,
            // minimap, quick buttons or joystick baked into the screenshot.
            var showHud = !showOverlay && !cinematic;
            if (overlay != null && overlay.activeSelf != showOverlay) overlay.SetActive(showOverlay);
            if (safeRoot != null && safeRoot.gameObject.activeSelf != showHud)
                safeRoot.gameObject.SetActive(showHud);
            if (phase != lastPhase)
            {
                lastPhase = phase;
                joystickPad.SetActive(connected && !cinematic);
                if (phase != ConnectionPhase.Connected) { CloseDialogue(); HideContainer(); CloseTrade(); SetIncomingTrade(null); }
                leaveButton.gameObject.SetActive(phase == ConnectionPhase.Connected);
                actButton.gameObject.SetActive(phase == ConnectionPhase.Connected);
                foreach (var button in quickButtons) button.gameObject.SetActive(phase == ConnectionPhase.Connected);
                if (phase != ConnectionPhase.Connected)
                    foreach (var button in contextButtons) button.gameObject.SetActive(false);
                connImage.color = phase == ConnectionPhase.Connected ? Moss :
                    phase == ConnectionPhase.Connecting || phase == ConnectionPhase.Reconnecting ? Apricot : Terracotta;
                if (showOverlay) ShowFailure(phase, session?.Status);
            }
            var conn = phase switch
            {
                ConnectionPhase.Connected => "Connected",
                ConnectionPhase.Connecting => "Connecting...",
                ConnectionPhase.Reconnecting => "Reconnecting...",
                ConnectionPhase.Paused => "Paused",
                _ => "Offline"
            };
            Set(ref lastConn, connText, conn);
        }

        public void WireCallbacks(Action<string, string> connect, Action leave, Action act)
        {
            ConnectRequested = connect; LeaveRequested = leave;
            connectButton.onClick.AddListener(() =>
            {
                if (ConnectRequested != null) ConnectRequested(nameField.text, urlField.text);
                else WantOverlayRelaunch();
            });
            leaveButton.onClick.AddListener(() => { if (LeaveRequested != null) LeaveRequested(); });
            actButton.onClick.AddListener(() => ActPressed());
            joystickPad.GetComponent<JoystickZone>().Stick = Stick;
            RaisePrimaryAction = act;
        }

        private Action RaisePrimaryAction;
        private FocusAction currentPrimary;

        public void SetPrimary(FocusAction action)
        {
            currentPrimary = action;
        }

        private void ActPressed()
        {
            if (currentPrimary != null) { if (ContextRequested != null) ContextRequested(currentPrimary); return; }
            if (RaisePrimaryAction != null) RaisePrimaryAction();
        }

        private void RaiseQuick(string action)
        {
            if (QuickRequested != null) QuickRequested(action);
        }

        private void ApplySafeArea()
        {
            var safe = Screen.safeArea;
            if (safe == lastSafe) return;
            lastSafe = safe;
            var full = new Vector2(Screen.width, Screen.height);
            safeRoot.anchorMin = safe.position / full;
            safeRoot.anchorMax = (safe.position + safe.size) / full;
        }
    }
}
