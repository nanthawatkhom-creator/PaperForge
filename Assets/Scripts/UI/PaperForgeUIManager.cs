using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using PaperForge.Core;
using PaperForge.DataStructures;
using PaperForge.Entities;
using PaperForge.Stickers;

namespace PaperForge.UI
{
    // builds and updates title screen, HUD, level-up craft modal, and OOP monitor
    public class PaperForgeUIManager : MonoBehaviour
    {
        private PaperForgeGameManager manager;
        private SketcherPlayer player;
        private Font bodyFont;
        private Font headingFont;

        // Panels
        private GameObject titlePanel;
        private GameObject hudPanel;
        private GameObject goalPillRoot;
        private GameObject bossBarRoot;
        private GameObject oopTogglePill;
        private GameObject oopMonitorPanel;
        private GameObject levelUpPanel;
        private GameObject pausePanel;
        private GameObject endPanel;
        private Image damageVignette;

        // HUD elements
        private readonly List<Image> heartImages = new List<Image>();
        private Image hpFillBar;
        private Text hpNumericText;
        private Image xpFillBar;
        private Text levelText;
        private Text scoreText;
        private Text timerText;
        private Text objectiveBannerText;
        private Text questToastText;
        private Image bossFillBar;
        private Text bossHpText;
        private Image soundBtnImage;
        private RectTransform canvasRect;
        private readonly List<Button> currentChoiceButtons = new List<Button>();

        // Bottom Sticker Dock & Dash Ring
        private RectTransform dockCardRect;
        private RectTransform reelContainer;
        private RectTransform paperclipPointer;
        private Text primedComboText;
        private Image reelTimerFillBar;
        private Image dashRingFill;
        private Image dashBaseImg;
        private readonly List<RectTransform> reelSlotRects = new List<RectTransform>();

        // Interactive Hover Tooltip Card (works on both HUD Reel & Level-Up Queue)
        private GameObject tooltipRoot;
        private RectTransform tooltipRect;
        private Text tooltipTitle;
        private Text tooltipBadge;
        private Text tooltipDesc;

        // Level-Up Modal dynamic containers
        private Transform choicesContainer;
        private Transform reorderContainer;
        private Text undoBtnText;
        private Text craftStatusText;
        private Image continueBtnImg;
        private Text continueBtnLabel;
        private bool pickedCardThisLevel;

        // Damage flash tracking
        private int lastKnownHP = -1;
        private float vignetteAlpha;

        // OOP Monitor (collapsed by default)
        private Text oopMonitorText;
        private bool showOopMonitor = false;

        // End Screen Texts
        private Text endTitleText;
        private Text endSummaryText;

        // Storybook Ink Palette
        private static readonly Color InkDark = new Color(0.18f, 0.13f, 0.10f, 1f);
        private static readonly Color InkMuted = new Color(0.38f, 0.31f, 0.25f, 1f);
        private static readonly Color CrimsonWax = new Color(0.75f, 0.18f, 0.18f, 1f);
        private static readonly Color GoldWax = new Color(0.86f, 0.58f, 0.10f, 1f);
        private static readonly Color TealRibbon = new Color(0.16f, 0.47f, 0.52f, 1f);
        private static readonly Color StickyTint = new Color(1.0f, 0.96f, 0.76f, 0.98f);

        public void Initialize(PaperForgeGameManager gameManager, SketcherPlayer targetPlayer)
        {
            manager = gameManager;
            player = targetPlayer;

            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyFont = (manager.Assets != null && manager.Assets.storybookFont != null) ? manager.Assets.storybookFont : fallback;
            headingFont = (manager.Assets != null && manager.Assets.storybookBoldFont != null) ? manager.Assets.storybookBoldFont : bodyFont;

            BuildCanvasHierarchy();

            player.StickerReel.OnReelChanged += RebuildBottomStickerReel;
            player.StickerReel.OnStickerStepped += HandleStickerStepped;
            lastKnownHP = player.CurrentHP;
            RebuildBottomStickerReel();
        }

        private void BuildCanvasHierarchy()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasRect = GetComponent<RectTransform>();

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            BuildDamageVignette();
            BuildHudPanel();
            BuildOopMonitorStickyNote();
            BuildTitlePanel();
            BuildLevelUpCraftModal();
            BuildPausePanel();
            BuildEndPanel();
            BuildStickerTooltipCard();
        }

        private void BuildStickerTooltipCard()
        {
            tooltipRoot = CreatePaintedPanel("StickerTooltip", transform, manager.Assets.cardNotchedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 148), Color.white);
            tooltipRect = tooltipRoot.GetComponent<RectTransform>();

            // Disable raycast on tooltip so it never blocks pointer exit
            foreach (var img in tooltipRoot.GetComponentsInChildren<Image>()) img.raycastTarget = false;

            tooltipBadge = CreateText("TipBadge", tooltipRoot.transform, "ATTACK", 14, headingFont, CrimsonWax,
                new Vector2(0, 42), new Vector2(300, 22), TextAnchor.MiddleCenter);
            tooltipTitle = CreateText("TipTitle", tooltipRoot.transform, "Origami Crane", 23, headingFont, InkDark,
                new Vector2(0, 14), new Vector2(300, 30), TextAnchor.MiddleCenter);
            tooltipDesc = CreateText("TipDesc", tooltipRoot.transform, "18 DMG | Homing crane", 17, bodyFont, InkMuted,
                new Vector2(0, -24), new Vector2(300, 46), TextAnchor.MiddleCenter);

            tooltipRoot.SetActive(false);
        }

        private void ShowStickerTooltip(StickerBase sticker, RectTransform anchorSlot)
        {
            if (tooltipRoot == null || sticker == null || anchorSlot == null || canvasRect == null) return;
            tooltipRoot.SetActive(true);
            tooltipRoot.transform.SetAsLastSibling();

            int casts = player.StickerReel.CastStatistics.TryGetValue(sticker.DisplayName, out int c) ? c : 0;
            tooltipBadge.text = sticker.IsModifier ? "MODIFIER  (BUFFS NEXT ATTACK)" : "ATTACK STICKER";
            tooltipBadge.color = sticker.BadgeTint;
            tooltipTitle.text = sticker.DisplayName;
            tooltipDesc.text = $"{sticker.Description}\nUsed: {casts} times";

            // convert slot screen position into canvas space and clamp safely inside viewport
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, anchorSlot.position, null, out Vector2 localPos))
            {
                float clampedX = Mathf.Clamp(localPos.x, -740f, 740f);
                float clampedY = Mathf.Clamp(localPos.y + 150f, -380f, 430f);
                tooltipRect.anchoredPosition = new Vector2(clampedX, clampedY);
            }
        }

        private void HideStickerTooltip()
        {
            if (tooltipRoot != null) tooltipRoot.SetActive(false);
        }

        private void BuildDamageVignette()
        {
            var go = CreateUIObject("DamageVignette", transform);
            StretchFull(go.GetComponent<RectTransform>());
            damageVignette = go.AddComponent<Image>();
            damageVignette.color = new Color(0.82f, 0.12f, 0.12f, 0f);
            damageVignette.raycastTarget = false;
        }

        private void BuildHudPanel()
        {
            hudPanel = CreateUIObject("HUD_Panel", transform);
            StretchFull(hudPanel.GetComponent<RectTransform>());

            // 1. TOP-LEFT PROFILE CARD (clean padding away from Hero Portrait frame)
            var topLeft = CreatePaintedPanel("TopLeftProfileCard", hudPanel.transform, manager.Assets.hudProfileCardSprite,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(294, -102), new Vector2(552, 174), Color.white);

            Sprite heroSpr = manager.Assets.heroCloseupPortraitSprite != null ? manager.Assets.heroCloseupPortraitSprite
                : (manager.Assets.heroPortraitSprite != null ? manager.Assets.heroPortraitSprite : null);
            CreateImage("HeroPortrait", topLeft.transform, heroSpr, new Vector2(-194, 4), new Vector2(118, 118));

            // Row 1: Lv.1 + 5 Hearts (shifted right so zero overlap with portrait)
            levelText = CreateText("LevelText", topLeft.transform, "Lv.1", 26, headingFont, InkDark,
                new Vector2(-46, 44), new Vector2(80, 34), TextAnchor.MiddleLeft);
            heartImages.Clear();
            for (int i = 0; i < 5; i++)
            {
                var h = CreateImage($"Heart_{i}", topLeft.transform, manager.Assets.heartFullSprite,
                    new Vector2(20 + i * 36, 44), new Vector2(32, 32));
                heartImages.Add(h);
            }

            // Row 2: Teal HP Bar + Numeric Readout
            hpFillBar = CreateProgressBar("HPBar", topLeft.transform, new Vector2(-2, 2), new Vector2(168, 17), TealRibbon);
            hpNumericText = CreateText("HPNumeric", topLeft.transform, "100 / 100", 16, headingFont, InkDark,
                new Vector2(142, 2), new Vector2(106, 24), TextAnchor.MiddleLeft);

            // Row 3: EXP Badge + Golden EXP Bar + Score
            var expBadge = CreateSolidBox("ExpBadge", topLeft.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-64, -34), new Vector2(44, 20), GoldWax);
            CreateText("ExpLbl", expBadge.transform, "EXP", 12, headingFont, InkDark, Vector2.zero, new Vector2(42, 18), TextAnchor.MiddleCenter);
            xpFillBar = CreateProgressBar("XPBar", topLeft.transform, new Vector2(36, -34), new Vector2(140, 14), GoldWax);
            scoreText = CreateText("ScoreText", topLeft.transform, "0 PTS", 15, headingFont, InkMuted,
                new Vector2(162, -34), new Vector2(96, 22), TextAnchor.MiddleLeft);

            // 2. TOP-CENTER DARK TORN GOAL BANNER WITH GOLDEN TRIM
            goalPillRoot = CreatePaintedPanel("TopGoalBanner", hudPanel.transform, manager.Assets.topGoalBannerSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -54), new Vector2(540, 86), Color.white);
            CreateImage("GoalSealIcon", goalPillRoot.transform, manager.Assets.waxSealStaticSprite, new Vector2(-192, 4), new Vector2(48, 48));
            objectiveBannerText = CreateText("ObjBanner", goalPillRoot.transform, "REPAIR SEALS    0 / 3",
                25, headingFont, Color.white, new Vector2(22, 4), new Vector2(390, 40), TextAnchor.MiddleCenter, addShadow: true);

            // Boss HP Bar (replaces Goal Banner smoothly when Boss arrives)
            bossBarRoot = CreatePaintedPanel("BossBarCard", hudPanel.transform, manager.Assets.topGoalBannerSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -56), new Vector2(640, 96), Color.white);
            bossHpText = CreateText("BossTitle", bossBarRoot.transform, "THE GREAT ERASER",
                21, headingFont, new Color(1f, 0.86f, 0.42f), new Vector2(0, 18), new Vector2(540, 28), TextAnchor.MiddleCenter, addShadow: true);
            bossFillBar = CreateProgressBar("BossHP", bossBarRoot.transform, new Vector2(0, -14), new Vector2(500, 18), CrimsonWax);
            bossBarRoot.SetActive(false);

            // 3. TOP-RIGHT COUNTDOWN TIMER + SOUND MUTE + PAUSE BUTTON
            var timerPill = CreatePaintedPanel("TimerPill", hudPanel.transform, manager.Assets.darkPillBadgeSprite,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-274, -52), new Vector2(194, 64), Color.white);
            CreateImage("ClockIcon", timerPill.transform, manager.Assets.iconClockSprite, new Vector2(-54, 2), new Vector2(34, 34));
            timerText = CreateText("TimerTxt", timerPill.transform, "02:00", 25, headingFont, Color.white,
                new Vector2(18, 2), new Vector2(114, 36), TextAnchor.MiddleCenter, addShadow: true);

            var soundBtn = CreateArtButton("TopSoundBtn", hudPanel.transform, manager.Assets.btnSoundOnSprite, "", Color.white,
                Vector2.zero, new Vector2(64, 64), 16, () =>
                {
                    PaperForge.Visuals.ProceduralSfx.Instance?.ToggleMute();
                    RefreshMuteVisual();
                });
            var sRt = soundBtn.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(1f, 1f);
            sRt.anchoredPosition = new Vector2(-132, -52);
            soundBtnImage = soundBtn.GetComponent<Image>();

            var pauseBtn = CreateArtButton("TopPauseBtn", hudPanel.transform, manager.Assets.btnPauseIconSprite, "", Color.white,
                Vector2.zero, new Vector2(64, 64), 18, () => manager.TogglePause());
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-58, -52);

            // 4. RIGHT-SIDE OBJECTIVE QUEST TOAST
            var toast = CreatePaintedPanel("ObjectiveToast", hudPanel.transform, manager.Assets.darkPillBadgeSprite,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-176, -142), new Vector2(316, 76), Color.white);
            CreateImage("WarnIcon", toast.transform, manager.Assets.iconWarningSprite, new Vector2(-116, 2), new Vector2(44, 44));
            questToastText = CreateText("QuestToastTxt", toast.transform, "Repair all 3 seals\nbefore time runs out!",
                15, headingFont, Color.white, new Vector2(24, 2), new Vector2(216, 48), TextAnchor.MiddleLeft);

            // 5. BOTTOM-CENTER SNUG STICKER DOCK (always auto-fires, clean centered tab)
            var reelCard = CreatePaintedPanel("StickerDock", hudPanel.transform, manager.Assets.stickerDockSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 102), new Vector2(760, 192), Color.white);
            dockCardRect = reelCard.GetComponent<RectTransform>();

            CreateText("DockTabTitle", reelCard.transform, "STICKER REEL", 16, headingFont, Color.white,
                new Vector2(0, 68), new Vector2(200, 26), TextAnchor.MiddleCenter);

            primedComboText = CreateText("PrimedText", reelCard.transform, "", 16, headingFont, CrimsonWax,
                new Vector2(0, 106), new Vector2(420, 28), TextAnchor.MiddleCenter, addShadow: true);

            reelTimerFillBar = CreateProgressBar("ReelCycleBar", reelCard.transform, new Vector2(0, -78), new Vector2(520, 7), GoldWax);

            var slotsGo = CreateUIObject("SlotsHolder", reelCard.transform);
            reelContainer = slotsGo.GetComponent<RectTransform>();
            reelContainer.anchoredPosition = new Vector2(0, -10);
            reelContainer.sizeDelta = new Vector2(680, 124);

            var clipImg = CreateImage("PaperclipPointer", reelCard.transform, manager.Assets.paperclipPointerSprite,
                new Vector2(0, 32), new Vector2(40, 40));
            paperclipPointer = clipImg.GetComponent<RectTransform>();

            // 6. BOTTOM-LEFT VIRTUAL JOYSTICK (for mobile touch & drag controls)
            var joyBgObj = CreateUIObject("VirtualJoystick", hudPanel.transform);
            var joyBgRt = joyBgObj.GetComponent<RectTransform>();
            joyBgRt.anchorMin = joyBgRt.anchorMax = new Vector2(0f, 0f);
            joyBgRt.anchoredPosition = new Vector2(124, 114);
            joyBgRt.sizeDelta = new Vector2(174, 174);
            var joyBgImg = joyBgObj.AddComponent<Image>();
            joyBgImg.sprite = manager.Assets.joystickBgSprite;
            joyBgImg.preserveAspect = true;

            var joyKnobObj = CreateUIObject("JoystickKnob", joyBgObj.transform);
            var joyKnobRt = joyKnobObj.GetComponent<RectTransform>();
            joyKnobRt.anchoredPosition = Vector2.zero;
            joyKnobRt.sizeDelta = new Vector2(76, 76);
            var joyKnobImg = joyKnobObj.AddComponent<Image>();
            joyKnobImg.sprite = manager.Assets.joystickKnobSprite;
            joyKnobImg.preserveAspect = true;
            joyKnobImg.raycastTarget = false;

            var joyCtrl = joyBgObj.AddComponent<VirtualJoystick>();
            joyCtrl.Setup(joyBgRt, joyKnobRt, 54f);

            // 7. BOTTOM-RIGHT DASH BUTTON WITH OUTER GOLDEN RADIAL COOLDOWN RING
            var dashBtn = CreateArtButton("DashCircleBtn", hudPanel.transform, manager.Assets.btnDashBaseSprite, "", Color.white,
                Vector2.zero, new Vector2(166, 166), 16, () => player.TryTriggerDash());
            var dRt = dashBtn.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(1f, 0f);
            dRt.anchoredPosition = new Vector2(-118, 112);
            dashBaseImg = dashBtn.GetComponent<Image>();

            // Glowing Golden Outer Ring sweeping 0% -> 100% clockwise during cooldown
            var ringGo = CreateUIObject("DashGoldenRingFill", dashBtn.transform);
            StretchFull(ringGo.GetComponent<RectTransform>());
            dashRingFill = ringGo.AddComponent<Image>();
            dashRingFill.sprite = manager.Assets.btnDashRingFillSprite;
            dashRingFill.type = Image.Type.Filled;
            dashRingFill.fillMethod = Image.FillMethod.Radial360;
            dashRingFill.fillOrigin = (int)Image.Origin360.Top;
            dashRingFill.fillClockwise = true;
            dashRingFill.fillAmount = 1f;
            dashRingFill.raycastTarget = false;

            var spBadge = CreatePaintedPanel("SpaceBadge", dashBtn.transform, manager.Assets.darkPillBadgeSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, -6), new Vector2(82, 26), Color.white);
            CreateText("SpaceTxt", spBadge.transform, "SPACE", 12, headingFont, new Color(1f, 0.90f, 0.50f),
                Vector2.zero, new Vector2(76, 20), TextAnchor.MiddleCenter);
        }

        private void BuildOopMonitorStickyNote()
        {
            // compact circular gear button tucked neatly beside Top-Left Profile Card (frees top-right corner)
            var gearBtn = CreateArtButton("OopGearBtn", transform, manager.Assets.btnOopGearSprite, "",
                InkDark, Vector2.zero, new Vector2(64, 64), 14, () => ToggleOopMonitor());
            var gearRt = gearBtn.GetComponent<RectTransform>();
            gearRt.anchorMin = gearRt.anchorMax = new Vector2(0f, 1f);
            gearRt.anchoredPosition = new Vector2(604, -64);

            var tabTag = CreatePaintedPanel("TabMicroTag", gearBtn.transform, manager.Assets.darkPillBadgeSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, -10), new Vector2(66, 22), Color.white);
            CreateText("TabTxt", tabTag.transform, "TAB", 11, headingFont, Color.white, Vector2.zero, new Vector2(60, 18), TextAnchor.MiddleCenter);
            oopTogglePill = gearBtn.gameObject;

            oopMonitorPanel = CreatePaintedPanel("OOPMonitorStickyNote", transform, manager.Assets.cardNotchedSprite,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(246, -372), new Vector2(436, 344), StickyTint);
            oopMonitorPanel.AddComponent<PaperModalPop>();

            CreateText("MonitorTitle", oopMonitorPanel.transform, "OOP & DATA STRUCTURES", 18, headingFont, CrimsonWax,
                new Vector2(-24, 128), new Vector2(280, 28), TextAnchor.MiddleLeft);
            CreateArtButton("CloseOopBtn", oopMonitorPanel.transform, manager.Assets.btnCrimsonSprite, "X", Color.white,
                new Vector2(154, 128), new Vector2(44, 30), 15, () => ToggleOopMonitor());

            oopMonitorText = CreateText("MonitorBody", oopMonitorPanel.transform, "", 15, bodyFont, InkDark,
                new Vector2(0, -14), new Vector2(344, 244), TextAnchor.UpperLeft);

            oopMonitorPanel.SetActive(false);
        }

        // title screen
        private void BuildTitlePanel()
        {
            titlePanel = CreateOverlayDimmer("TitleScreen", transform, new Color(0.14f, 0.11f, 0.08f, 0.42f));

            // 1. Hand-Painted Antique Torn Parchment Board with Inked Corner Flourishes
            var board = CreatePaintedPanel("TitleBoard", titlePanel.transform, manager.Assets.parchmentBoardSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260, 720), Color.white);
            board.AddComponent<PaperModalPop>();

            // 2. Hand-Inked Calligraphy "PAPERFORGE" Logo flanked by 2 Golden Wax Seals
            CreateImage("LogoPaperForge", board.transform, manager.Assets.logoPaperforgeSprite,
                new Vector2(0, 152), new Vector2(610, 185));
            CreateImage("SealLeft", board.transform, manager.Assets.waxSealStaticSprite, new Vector2(-372, 156), new Vector2(106, 106));
            CreateImage("SealRight", board.transform, manager.Assets.waxSealStaticSprite, new Vector2(372, 156), new Vector2(106, 106));

            // 3. Cute Hero & Angry Great Eraser peeking on left & right edges of the Parchment Board
            Sprite heroSpr = manager.Assets.heroPortraitSprite != null ? manager.Assets.heroPortraitSprite
                : (manager.Assets.heroAnimFrames != null && manager.Assets.heroAnimFrames.Length > 0 ? manager.Assets.heroAnimFrames[0] : null);
            var heroImg = CreateImage("TitleHero", board.transform, heroSpr, new Vector2(-575, -50), new Vector2(275, 275));
            heroImg.transform.localRotation = Quaternion.Euler(0, 0, 5f);

            Sprite bossSpr = manager.Assets.bossPortraitSprite != null ? manager.Assets.bossPortraitSprite
                : (manager.Assets.bossEraserAnimFrames != null && manager.Assets.bossEraserAnimFrames.Length > 0 ? manager.Assets.bossEraserAnimFrames[0] : null);
            var bossImg = CreateImage("TitleBoss", board.transform, bossSpr, new Vector2(582, -32), new Vector2(235, 235));
            bossImg.transform.localRotation = Quaternion.Euler(0, 0, -6f);

            // 4. Three Side-by-Side Hand-Painted Notched Parchment Rule Cards
            // Card 1: [Seal][Seal][Seal] -> [Eraser]
            var c1 = CreatePaintedPanel("RuleCard1", board.transform, manager.Assets.cardNotchedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-328, -24), new Vector2(308, 152), Color.white);
            CreateImage("S1", c1.transform, manager.Assets.waxSealStaticSprite, new Vector2(-94, 18), new Vector2(44, 44));
            CreateImage("S2", c1.transform, manager.Assets.waxSealStaticSprite, new Vector2(-48, 18), new Vector2(44, 44));
            CreateImage("S3", c1.transform, manager.Assets.waxSealStaticSprite, new Vector2(-2, 18), new Vector2(44, 44));
            CreateText("A1", c1.transform, "->", 22, headingFont, InkDark, new Vector2(40, 18), new Vector2(36, 30), TextAnchor.MiddleCenter);
            CreateImage("BossMini", c1.transform, bossSpr, new Vector2(92, 18), new Vector2(54, 54));
            CreateText("Lbl1", c1.transform, "SEAL 3 -> DEFEAT BOSS", 15, headingFont, InkDark, new Vector2(0, -34), new Vector2(268, 26), TextAnchor.MiddleCenter);

            // Card 2: [x2] -> [Origami Crane]
            var c2 = CreatePaintedPanel("RuleCard2", board.transform, manager.Assets.cardNotchedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(308, 152), Color.white);
            CreateImage("ModMini", c2.transform, manager.Assets.doubleStampSprite, new Vector2(-74, 18), new Vector2(60, 60));
            CreateImage("ComboArrowMini", c2.transform, manager.Assets.comboArrowSprite, new Vector2(0, 18), new Vector2(52, 52));
            Sprite craneSpr = (manager.Assets.craneAnimFrames != null && manager.Assets.craneAnimFrames.Length > 0) ? manager.Assets.craneAnimFrames[0] : manager.Assets.pushpinSprite;
            CreateImage("AtkMini", c2.transform, craneSpr, new Vector2(74, 18), new Vector2(62, 62));
            CreateText("Lbl2", c2.transform, "CHAIN MOD -> ATK!", 15, headingFont, CrimsonWax, new Vector2(0, -34), new Vector2(268, 26), TextAnchor.MiddleCenter);

            // Card 3: Cozy Sketched Controls Card
            var c3 = CreatePaintedPanel("RuleCard3", board.transform, manager.Assets.cardNotchedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(328, -24), new Vector2(308, 152), Color.white);
            CreateText("CtrlLine1", c3.transform, "[W] [A] [S] [D]   Move", 17, headingFont, InkDark,
                new Vector2(0, 22), new Vector2(266, 30), TextAnchor.MiddleCenter);
            CreateText("CtrlLine2", c3.transform, "[SPACE] Dash  |  [M] Mute", 16, headingFont, InkMuted,
                new Vector2(0, -24), new Vector2(266, 30), TextAnchor.MiddleCenter);

            // 5. Tactile Hand-Painted Crimson Leather Stitched PLAY Button with Brass Rivets
            CreateArtButton("PlayButton", board.transform, manager.Assets.btnCrimsonSprite, "PLAY", Color.white,
                new Vector2(0, -190), new Vector2(330, 102), 38, () => manager.StartNewGame());

            CreateText("VerTag", board.transform, "v1.0  |  Press ENTER", 15, bodyFont, InkMuted,
                new Vector2(440, -260), new Vector2(220, 24), TextAnchor.MiddleRight);
        }

        // level-up craft modal
        private void BuildLevelUpCraftModal()
        {
            levelUpPanel = CreateOverlayDimmer("LevelUpCraftModal", transform, new Color(0.11f, 0.09f, 0.07f, 0.65f));
            var board = CreatePaintedPanel("CraftBoard", levelUpPanel.transform, manager.Assets.parchmentBoardSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 880), Color.white);
            board.AddComponent<PaperModalPop>();

            // Serif Header + Hand-Painted Teal Swallowtail Ribbon (generous margins inside top border)
            CreateText("CraftTitle", board.transform, "~  LEVEL UP!  ~", 44, headingFont, InkDark,
                new Vector2(0, 314), new Vector2(640, 52), TextAnchor.MiddleCenter, addShadow: true);

            var ribbon = CreatePaintedPanel("SubRibbon", board.transform, manager.Assets.ribbonTealSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(660, 74), Color.white);
            craftStatusText = CreateText("CraftSub", ribbon.transform, "Pick 1 Sticker & Arrange Combos",
                18, headingFont, Color.white, new Vector2(0, 4), new Vector2(440, 28), TextAnchor.MiddleCenter, addShadow: true);

            // Top Zone: 3 Choice Cards (clean gap below ribbon and above UNDO)
            var choicesGo = CreateUIObject("ChoicesRow", board.transform);
            var cRt = choicesGo.GetComponent<RectTransform>();
            cRt.anchoredPosition = new Vector2(0, 86);
            cRt.sizeDelta = new Vector2(1060, 262);
            choicesContainer = choicesGo.transform;

            // Middle Header + Teal Ribbon UNDO Button
            CreateText("ReorderHeader", board.transform, "YOUR STICKER QUEUE", 20, headingFont, InkDark,
                new Vector2(-235, -62), new Vector2(420, 30), TextAnchor.MiddleLeft);

            var undoBtn = CreateArtButton("UndoStackBtn", board.transform, manager.Assets.ribbonTealSprite, "UNDO (0)", Color.white,
                new Vector2(408, -62), new Vector2(190, 48), 16, () =>
                {
                    if (player.StickerReel.UndoLastReorder()) RefreshReorderRow();
                });
            undoBtnText = undoBtn.GetComponentInChildren<Text>();

            // Real Hand-Torn Kraft-Paper Tape Strip for the Queue
            var tapeBg = CreatePaintedPanel("QueueKraftTape", board.transform, manager.Assets.kraftTapeSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -176), new Vector2(1060, 184), Color.white);

            var reorderGo = CreateUIObject("ReorderRow", tapeBg.transform);
            var rRt = reorderGo.GetComponent<RectTransform>();
            rRt.anchoredPosition = Vector2.zero;
            rRt.sizeDelta = new Vector2(1000, 178);
            reorderContainer = reorderGo.transform;

            // Hand-Painted Embossed Golden Ribbon CONTINUE Button
            var contBtn = CreateArtButton("ResumeCraftBtn", board.transform, manager.Assets.btnGoldSprite, "SKIP  >", InkDark,
                new Vector2(0, -328), new Vector2(390, 82), 24, () =>
                {
                    HideStickerTooltip();
                    manager.CloseLevelUpAndResume();
                });
            continueBtnImg = contBtn.GetComponent<Image>();
            continueBtnLabel = contBtn.GetComponentInChildren<Text>();

            levelUpPanel.SetActive(false);
        }

        private void BuildPausePanel()
        {
            pausePanel = CreateOverlayDimmer("PauseScreen", transform, new Color(0.12f, 0.10f, 0.08f, 0.62f));
            var board = CreatePaintedPanel("PauseBoard", pausePanel.transform, manager.Assets.parchmentBoardSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 460), Color.white);
            board.AddComponent<PaperModalPop>();

            CreateText("PauseTitle", board.transform, "~ PAUSED ~", 44, headingFont, InkDark,
                new Vector2(0, 134), new Vector2(420, 56), TextAnchor.MiddleCenter, addShadow: true);
            CreateArtButton("ResumeBtn", board.transform, manager.Assets.ribbonTealSprite, "RESUME  (ESC)", Color.white,
                new Vector2(0, 42), new Vector2(330, 74), 22, () => manager.TogglePause());
            CreateArtButton("RestartPauseBtn", board.transform, manager.Assets.btnGoldSprite, "RESTART", InkDark,
                new Vector2(0, -40), new Vector2(310, 72), 22, () => manager.StartNewGame());
            CreateArtButton("TitlePauseBtn", board.transform, manager.Assets.btnCrimsonSprite, "MAIN MENU", Color.white,
                new Vector2(0, -124), new Vector2(300, 72), 21, () => manager.ReturnToTitle());
            pausePanel.SetActive(false);
        }

        private void BuildEndPanel()
        {
            endPanel = CreateOverlayDimmer("EndScreen", transform, new Color(0.12f, 0.10f, 0.08f, 0.70f));
            var board = CreatePaintedPanel("EndBoard", endPanel.transform, manager.Assets.parchmentBoardSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560), Color.white);
            board.AddComponent<PaperModalPop>();

            endTitleText = CreateText("EndTitle", board.transform, "VICTORY!", 54, headingFont, GoldWax,
                new Vector2(0, 168), new Vector2(640, 70), TextAnchor.MiddleCenter, addShadow: true);
            endSummaryText = CreateText("EndSummary", board.transform, "", 24, headingFont, InkDark,
                new Vector2(0, 32), new Vector2(600, 170), TextAnchor.MiddleCenter);
            CreateArtButton("PlayAgainBtn", board.transform, manager.Assets.btnCrimsonSprite, "PLAY AGAIN", Color.white,
                new Vector2(0, -104), new Vector2(330, 86), 26, () => manager.StartNewGame());
            CreateArtButton("BackTitleBtn", board.transform, manager.Assets.btnGoldSprite, "MAIN MENU", InkDark,
                new Vector2(0, -190), new Vector2(270, 64), 20, () => manager.ReturnToTitle());
            endPanel.SetActive(false);
        }

        // runtime state & updates

        public void RefreshMuteVisual()
        {
            if (soundBtnImage == null || manager == null || manager.Assets == null) return;
            bool muted = PaperForge.Visuals.ProceduralSfx.Instance != null && PaperForge.Visuals.ProceduralSfx.Instance.IsMuted;
            soundBtnImage.sprite = muted ? manager.Assets.btnSoundOffSprite : manager.Assets.btnSoundOnSprite;
        }

        public void TrySelectChoiceByIndex(int index)
        {
            if (pickedCardThisLevel || index < 0 || index >= currentChoiceButtons.Count) return;
            var btn = currentChoiceButtons[index];
            if (btn != null && btn.interactable)
            {
                btn.onClick.Invoke();
            }
        }

        public void ApplyGameStateUI(GameState state)
        {
            bool inGame = state != GameState.Title;
            HideStickerTooltip();
            if (state != GameState.Playing) VirtualJoystick.Instance?.ResetStick();
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (hudPanel != null) hudPanel.SetActive(inGame);
            if (oopTogglePill != null) oopTogglePill.SetActive(inGame);
            if (oopMonitorPanel != null) oopMonitorPanel.SetActive(inGame && showOopMonitor);
            if (levelUpPanel != null) levelUpPanel.SetActive(state == GameState.LevelUp);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (endPanel != null) endPanel.SetActive(state == GameState.Victory || state == GameState.GameOver);

            if (state == GameState.Victory || state == GameState.GameOver)
            {
                bool won = state == GameState.Victory;
                endTitleText.text = won ? "SKETCHBOOK SEALED!" : "ERASED...";
                endTitleText.color = won ? GoldWax : CrimsonWax;
                endSummaryText.text =
                    $"SCORE: {manager.Score}   |   KILLS: {manager.KillCount}\n\n" +
                    $"SEALS REPAIRED: {manager.SealsRepairedCount} / 3\n" +
                    $"COMBOS: {player.StickerReel.TotalCombosTriggered}   |   TIME: {Mathf.FloorToInt(manager.RunElapsedTime)}s";
            }
        }

        public void ToggleOopMonitor()
        {
            showOopMonitor = !showOopMonitor;
            bool inGame = manager != null && manager.CurrentState != GameState.Title;
            if (oopMonitorPanel != null) oopMonitorPanel.SetActive(inGame && showOopMonitor);
        }

        public void OpenLevelUpModal()
        {
            pickedCardThisLevel = false;
            currentChoiceButtons.Clear();
            UpdateContinueButtonVisual(false);

            craftStatusText.text = player.StickerReel.Count < StickerReelQueue.MaxSlots
                ? "Pick 1 Sticker & Arrange Combos"
                : "Reel Full! Pick a Power Boost";

            foreach (Transform child in choicesContainer) Destroy(child.gameObject);

            if (player.StickerReel.Count < StickerReelQueue.MaxSlots)
            {
                var choices = manager.GenerateRandomStickerChoices(3);
                for (int i = 0; i < choices.Count; i++)
                {
                    StickerBase choice = choices[i];
                    float x = (i - 1) * 336f;

                    // Hand-Painted Notched Parchment Choice Card
                    var card = CreatePaintedPanel($"Choice_{i}", choicesContainer, manager.Assets.cardNotchedSprite,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(314, 266), Color.white);

                    // Painted top Ribbon badge (Crimson for MODIFIER, Teal for ATTACK)
                    Sprite badgeRibbon = choice.IsModifier ? manager.Assets.btnCrimsonSprite : manager.Assets.ribbonTealSprite;
                    var tagObj = CreatePaintedPanel("RibbonTag", card.transform, badgeRibbon,
                        new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(168, 42), Color.white);
                    CreateText("Badge", tagObj.transform, choice.IsModifier ? "MODIFIER" : "ATTACK", 14, headingFont, Color.white,
                        new Vector2(0, 2), new Vector2(140, 24), TextAnchor.MiddleCenter, addShadow: true);

                    CreateImage("Icon", card.transform, choice.GetIcon(manager.Assets), new Vector2(0, 36), new Vector2(88, 88));
                    CreateText("Name", card.transform, choice.DisplayName, 22, headingFont, InkDark,
                        new Vector2(0, -24), new Vector2(266, 28), TextAnchor.MiddleCenter);
                    CreateText("Desc", card.transform, choice.Description, 15, bodyFont, InkMuted,
                        new Vector2(0, -52), new Vector2(266, 24), TextAnchor.MiddleCenter);

                    Sprite btnArt = choice.IsModifier ? manager.Assets.btnCrimsonSprite : manager.Assets.btnGoldSprite;
                    Color btnTxtCol = choice.IsModifier ? Color.white : InkDark;
                    var pickBtn = CreateArtButton("PickBtn", card.transform, btnArt, $"[{i + 1}] ADD", btnTxtCol,
                        new Vector2(0, -96), new Vector2(180, 54), 18, () =>
                        {
                            if (pickedCardThisLevel) return;
                            pickedCardThisLevel = true;
                            player.StickerReel.AddSticker(choice);
                            craftStatusText.text = $"Added {choice.DisplayName}!";
                            UpdateContinueButtonVisual(true);
                            DisableAllChoiceButtons();
                            RefreshReorderRow();
                        });
                    currentChoiceButtons.Add(pickBtn);
                }
            }
            else
            {
                CreateUpgradeBoostCard(-336f, "Faster Reel", "+18% Fire Speed", manager.Assets.btnGoldSprite, InkDark, () => player.UpgradeReelSpeed(0.84f));
                CreateUpgradeBoostCard(0f, "Swift Feet", "+15% Move Speed", manager.Assets.ribbonTealSprite, Color.white, () => player.UpgradeMoveSpeed(0.75f));
                CreateUpgradeBoostCard(336f, "Paper Patch", "Heal +45 HP", manager.Assets.btnCrimsonSprite, Color.white, () => player.Heal(45));
            }

            RefreshReorderRow();
        }

        private void UpdateContinueButtonVisual(bool ready)
        {
            if (continueBtnImg != null) continueBtnImg.color = ready ? Color.white : new Color(0.82f, 0.80f, 0.76f, 0.75f);
            if (continueBtnLabel != null) continueBtnLabel.text = ready ? "READY - CONTINUE  >" : "SKIP  >";
        }

        private void CreateUpgradeBoostCard(float x, string title, string desc, Sprite btnSpr, Color btnTxtCol, System.Action apply)
        {
            var card = CreatePaintedPanel($"Boost_{title}", choicesContainer, manager.Assets.cardNotchedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(314, 244), Color.white);
            CreateText("Name", card.transform, title, 25, headingFont, InkDark, new Vector2(0, 48), new Vector2(260, 34), TextAnchor.MiddleCenter);
            CreateText("Desc", card.transform, desc, 19, bodyFont, InkMuted, new Vector2(0, 4), new Vector2(260, 32), TextAnchor.MiddleCenter);
            var boostBtn = CreateArtButton("PickBoost", card.transform, btnSpr, "SELECT", btnTxtCol, new Vector2(0, -68), new Vector2(190, 58), 19, () =>
            {
                if (pickedCardThisLevel) return;
                pickedCardThisLevel = true;
                apply?.Invoke();
                craftStatusText.text = $"Applied {title}! Press READY - CONTINUE";
                UpdateContinueButtonVisual(true);
                DisableAllChoiceButtons();
            });
            currentChoiceButtons.Add(boostBtn);
        }

        private void DisableAllChoiceButtons()
        {
            foreach (var btn in choicesContainer.GetComponentsInChildren<Button>())
            {
                btn.interactable = false;
            }
        }

        private void RefreshReorderRow()
        {
            HideStickerTooltip();
            foreach (Transform child in reorderContainer) Destroy(child.gameObject);

            var slots = player.StickerReel.OrderedSlots;
            int n = slots.Count;
            float spacing = n >= 6 ? 156f : 172f;
            float startX = -((n - 1) * spacing) * 0.5f;

            for (int i = 0; i < n; i++)
            {
                int slotIndex = i;
                StickerBase s = slots[i];
                float x = startX + i * spacing;

                var slotCard = CreateImage($"ReorderSlot_{i}", reorderContainer, manager.Assets.stickerSlotSprite,
                    new Vector2(x, 18), new Vector2(114, 114));
                slotCard.color = s.IsModifier ? new Color(1f, 0.94f, 0.78f) : Color.white;
                slotCard.raycastTarget = true;

                var tip = slotCard.gameObject.AddComponent<StickerTooltipTrigger>();
                var slotRt = slotCard.GetComponent<RectTransform>();
                tip.Bind(() => ShowStickerTooltip(s, slotRt), HideStickerTooltip);

                CreateImage("Icon", slotCard.transform, s.GetIcon(manager.Assets), new Vector2(0, 12), new Vector2(68, 68));

                // Clear readable Name + Effect badge right on the slot
                var pill = CreateSolidBox("EffectPill", slotCard.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0, 6), new Vector2(104, 24), s.BadgeTint);
                CreateText("Tag", pill.transform, $"{s.ShortTag} | {s.MicroEffect}", 11, headingFont, Color.white,
                    Vector2.zero, new Vector2(102, 22), TextAnchor.MiddleCenter);

                if (i > 0)
                {
                    CreateArtButton("Left", reorderContainer, manager.Assets.btnGoldSprite, "<", InkDark,
                        new Vector2(x - 28, -58), new Vector2(46, 30), 15, () =>
                        {
                            player.StickerReel.SwapSlots(slotIndex, slotIndex - 1);
                            RefreshReorderRow();
                        });
                }
                if (i < n - 1)
                {
                    CreateArtButton("Right", reorderContainer, manager.Assets.btnGoldSprite, ">", InkDark,
                        new Vector2(x + 28, -58), new Vector2(46, 30), 15, () =>
                        {
                            player.StickerReel.SwapSlots(slotIndex, slotIndex + 1);
                            RefreshReorderRow();
                        });
                }

                // Hand-Painted Glowing Combo Link Arrow when MOD precedes ATK
                if (i < n - 1)
                {
                    bool isComboLink = s.IsModifier && !slots[i + 1].IsModifier;
                    if (isComboLink && manager.Assets.comboArrowSprite != null)
                    {
                        CreateImage($"Link_{i}", reorderContainer, manager.Assets.comboArrowSprite,
                            new Vector2(x + spacing * 0.5f, 18), new Vector2(54, 54));
                    }
                    else
                    {
                        CreateText($"Link_{i}", reorderContainer, "->", 24, headingFont, InkDark,
                            new Vector2(x + spacing * 0.5f, 18), new Vector2(40, 36), TextAnchor.MiddleCenter);
                    }
                }
            }

            // show wrap-around circular queue combo badge when last slot is MOD and first slot is ATK
            if (n >= 2 && slots[n - 1].IsModifier && !slots[0].IsModifier && manager.Assets.wrapComboBadgeSprite != null)
            {
                float rightEdgeX = startX + (n - 1) * spacing + 84f;
                CreateImage("WrapComboLoop", reorderContainer, manager.Assets.wrapComboBadgeSprite,
                    new Vector2(rightEdgeX, 18), new Vector2(44, 44));
            }

            if (undoBtnText != null)
            {
                undoBtnText.text = $"UNDO ({player.StickerReel.UndoDepth})";
            }
        }

        private void RebuildBottomStickerReel()
        {
            HideStickerTooltip();
            if (reelContainer == null || player == null) return;
            foreach (Transform child in reelContainer) Destroy(child.gameObject);
            reelSlotRects.Clear();

            var slots = player.StickerReel.OrderedSlots;
            int n = slots.Count;

            // Dynamically hug the slot count so the dock NEVER has awkward empty brown space
            float spacing = n >= 6 ? 156f : (n >= 5 ? 168f : 184f);
            float cardW = n >= 6 ? 116f : 132f;
            float dockW = Mathf.Clamp(n * spacing + 175f, 700f, 1140f);
            if (dockCardRect != null) dockCardRect.sizeDelta = new Vector2(dockW, 192f);

            float startX = -((n - 1) * spacing) * 0.5f;

            for (int i = 0; i < n; i++)
            {
                StickerBase s = slots[i];
                float x = startX + i * spacing;

                var slotObj = CreateImage($"Slot_{i}", reelContainer, manager.Assets.stickerSlotSprite, new Vector2(x, 8), new Vector2(cardW, 98));
                slotObj.preserveAspect = false;
                slotObj.color = s.IsModifier ? new Color(1f, 0.94f, 0.78f) : Color.white;
                slotObj.raycastTarget = true;

                var slotRt = slotObj.GetComponent<RectTransform>();
                reelSlotRects.Add(slotRt);

                var tip = slotObj.gameObject.AddComponent<StickerTooltipTrigger>();
                tip.Bind(() => ShowStickerTooltip(s, slotRt), HideStickerTooltip);

                CreateImage("StickerIcon", slotObj.transform, s.GetIcon(manager.Assets), new Vector2(0, 8), new Vector2(64, 64));

                // Corner slot index badge (1, 2, 3...)
                var idxBadge = CreateSolidBox("SlotIndex", slotObj.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-16, 22), new Vector2(24, 22), InkDark);
                CreateText("IdxTxt", idxBadge.transform, (i + 1).ToString(), 12, headingFont, Color.white,
                    Vector2.zero, new Vector2(22, 20), TextAnchor.MiddleCenter);

                // Flush colored effect banner sitting cleanly INSIDE the bottom tray
                var pill = CreateSolidBox("TagPill", slotObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0, -10), new Vector2(cardW + 4f, 26), s.BadgeTint);
                CreateText("Tag", pill.transform, $"{s.ShortTag} | {s.MicroEffect}", 12, headingFont, Color.white,
                    Vector2.zero, new Vector2(cardW, 24), TextAnchor.MiddleCenter, addShadow: true);

                if (i < n - 1)
                {
                    bool isComboLink = s.IsModifier && !slots[i + 1].IsModifier;
                    if (isComboLink && manager.Assets.comboArrowSprite != null)
                    {
                        CreateImage($"Arrow_{i}", reelContainer, manager.Assets.comboArrowSprite,
                            new Vector2(x + spacing * 0.5f, 6), new Vector2(46, 46));
                    }
                    else
                    {
                        CreateText($"Arrow_{i}", reelContainer, ">>", 24, headingFont, new Color(0.95f, 0.90f, 0.80f),
                            new Vector2(x + spacing * 0.5f, 6), new Vector2(36, 36), TextAnchor.MiddleCenter);
                    }
                }
            }

            // show wrap-around circular queue combo badge on live bottom dock too
            if (n >= 2 && slots[n - 1].IsModifier && !slots[0].IsModifier && manager.Assets.wrapComboBadgeSprite != null)
            {
                float rightEdgeX = startX + (n - 1) * spacing + cardW * 0.5f + 26f;
                CreateImage("LiveWrapCombo", reelContainer, manager.Assets.wrapComboBadgeSprite,
                    new Vector2(rightEdgeX, 8), new Vector2(40, 40));
            }

            UpdatePaperclipPosition(player.StickerReel.ActiveDisplayIndex);
        }

        private void HandleStickerStepped(int activeIndex, StickerBase sticker)
        {
            UpdatePaperclipPosition(activeIndex);
            if (activeIndex >= 0 && activeIndex < reelSlotRects.Count)
            {
                reelSlotRects[activeIndex].localScale = Vector3.one * 1.24f;
            }
        }

        private void UpdatePaperclipPosition(int index)
        {
            if (paperclipPointer == null || reelSlotRects.Count == 0) return;
            int clamped = Mathf.Clamp(index, 0, reelSlotRects.Count - 1);
            paperclipPointer.anchoredPosition = new Vector2(reelSlotRects[clamped].anchoredPosition.x + 36f, 46f);
        }

        private void Update()
        {
            if (vignetteAlpha > 0f && damageVignette != null)
            {
                vignetteAlpha = Mathf.Max(0f, vignetteAlpha - Time.unscaledDeltaTime * 2.2f);
                damageVignette.color = new Color(0.82f, 0.12f, 0.12f, vignetteAlpha);
            }

            if (manager == null || player == null || manager.CurrentState == GameState.Title) return;

            if (lastKnownHP > 0 && player.CurrentHP < lastKnownHP)
            {
                vignetteAlpha = 0.28f;
            }
            lastKnownHP = player.CurrentHP;

            float hpPerHeart = player.MaxHP / 5f;
            for (int i = 0; i < heartImages.Count; i++)
            {
                bool filled = player.CurrentHP > i * hpPerHeart;
                heartImages[i].sprite = filled ? manager.Assets.heartFullSprite : manager.Assets.heartEmptySprite;
            }

            if (hpFillBar != null) hpFillBar.fillAmount = Mathf.Clamp01((float)player.CurrentHP / Mathf.Max(1, player.MaxHP));
            if (hpNumericText != null) hpNumericText.text = $"{player.CurrentHP} / {player.MaxHP}";

            for (int i = 0; i < reelSlotRects.Count; i++)
            {
                if (reelSlotRects[i] != null)
                {
                    reelSlotRects[i].localScale = Vector3.Lerp(reelSlotRects[i].localScale, Vector3.one, Time.unscaledDeltaTime * 14f);
                }
            }

            scoreText.text = manager.KillStreak >= 3
                ? $"{manager.Score} (x{manager.KillStreak})"
                : $"{manager.Score} PTS";
            levelText.text = $"Lv.{player.Level}";
            xpFillBar.fillAmount = Mathf.Clamp01((float)player.CurrentXP / Mathf.Max(1, player.XPToNextLevel));
            if (dashRingFill != null) dashRingFill.fillAmount = player.DashReadyRatio;
            if (dashBaseImg != null) dashBaseImg.color = player.DashReadyRatio >= 0.99f ? Color.white : new Color(0.62f, 0.60f, 0.58f, 0.95f);
            if (reelTimerFillBar != null) reelTimerFillBar.fillAmount = player.ReelProgressRatio;

            if (timerText != null)
            {
                int sec = Mathf.CeilToInt(manager.RunTimeRemaining);
                timerText.text = $"{sec / 60:00}:{sec % 60:00}";
                timerText.color = sec <= 30 ? new Color(1f, 0.45f, 0.42f) : Color.white;
            }

            bool bossAlive = manager.ActiveBoss != null && manager.ActiveBoss.gameObject.activeSelf && !manager.ActiveBoss.IsDead;
            bossBarRoot.SetActive(bossAlive);
            goalPillRoot.SetActive(!bossAlive);

            if (bossAlive)
            {
                bossFillBar.fillAmount = Mathf.Clamp01((float)manager.ActiveBoss.CurrentHP / manager.ActiveBoss.MaxHP);
                bossHpText.text = $"THE GREAT ERASER   ({manager.ActiveBoss.CurrentHP} / {manager.ActiveBoss.MaxHP})";
                if (questToastText != null) questToastText.text = "Defeat THE GREAT ERASER\nbefore time runs out!";
            }
            else
            {
                objectiveBannerText.text = player.IsOverclocked
                    ? $"OVERCLOCK +50%!   {manager.SealsRepairedCount} / 3"
                    : $"REPAIR SEALS    {manager.SealsRepairedCount} / 3";
                objectiveBannerText.color = player.IsOverclocked ? new Color(1f, 0.90f, 0.42f) : Color.white;
                if (questToastText != null) questToastText.text = "Repair all 3 seals\nbefore time runs out!";
            }

            primedComboText.text = player.HasPrimedModifier
                ? $"COMBO READY: {player.PrimedModifierLabel}!"
                : "";

            if (showOopMonitor && oopMonitorText != null)
            {
                UpdateOopMonitorContent();
            }
        }

        private void UpdateOopMonitorContent()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"- Stage Queue: {manager.StageQueue.CurrentStage.StageTitle}");
            sb.AppendLine($"- Reel Queue: Slot #{player.StickerReel.ActiveDisplayIndex + 1} / {player.StickerReel.Count}");
            sb.AppendLine($"- Undo Stack: {player.StickerReel.UndoDepth}   |   Combos: {player.StickerReel.TotalCombosTriggered}");
            sb.AppendLine();
            sb.AppendLine("OBJECT POOLS (Queue<T>):");
            sb.AppendLine($"  Projectiles: {manager.ProjectilePool.ActiveCount} active / {manager.ProjectilePool.AvailableCount} pool");
            sb.AppendLine($"  Enemies: {manager.SpiderPool.ActiveCount} Spd | {manager.SpitterPool.ActiveCount} Spt | {manager.StaplerPool.ActiveCount} Stp");
            sb.AppendLine($"  Pickups: {manager.PickupPool.ActiveCount}   |   Ink VFX: {manager.ExplosionPool.ActiveCount}");
            sb.AppendLine();
            sb.AppendLine("CAST STATS (Dictionary<K,V>):");

            foreach (var kv in player.StickerReel.CastStatistics)
            {
                sb.AppendLine($"  {kv.Key}: {kv.Value}");
            }
            oopMonitorText.text = sb.ToString();
        }

        // illustrated ui factory helpers

        private GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private GameObject CreateOverlayDimmer(string name, Transform parent, Color col)
        {
            var go = CreateUIObject(name, parent);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private GameObject CreateSolidBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color col)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private GameObject CreatePaintedPanel(string name, Transform parent, Sprite paintedSprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color tint)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = paintedSprite != null ? paintedSprite : manager.Assets.tornPaperPanelSprite;
            img.type = Image.Type.Simple;
            img.color = tint;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.10f, 0.07f, 0.04f, 0.26f);
            shadow.effectDistance = new Vector2(5f, -6f);
            return go;
        }

        private Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private Text CreateText(string name, Transform parent, string content, int fontSize, Font font, Color col, Vector2 pos, Vector2 size, TextAnchor align, bool addShadow = false)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var t = go.AddComponent<Text>();
            t.font = font != null ? font : bodyFont;
            t.text = content;
            t.fontSize = fontSize;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            if (addShadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0.12f, 0.08f, 0.05f, 0.34f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        private Image CreateProgressBar(string name, Transform parent, Vector2 pos, Vector2 size, Color fillCol)
        {
            var bg = CreateSolidBox(name + "_Bg", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, size, new Color(0.22f, 0.18f, 0.14f, 0.30f));
            var ol = bg.AddComponent<Outline>();
            ol.effectColor = new Color(0.24f, 0.18f, 0.14f, 0.75f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var fill = CreateUIObject(name + "_Fill", bg.transform);
            StretchFull(fill.GetComponent<RectTransform>());
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = fillCol;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 1f;
            return fillImg;
        }

        private Button CreateArtButton(string name, Transform parent, Sprite artSprite, string label, Color textCol, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = artSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.10f, 0.07f, 0.04f, 0.28f);
            shadow.effectDistance = new Vector2(3f, -4f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            go.AddComponent<PaperButtonJuice>();

            CreateText("Label", go.transform, label, fontSize, headingFont, textCol, new Vector2(0, 2), size, TextAnchor.MiddleCenter, addShadow: true);
            return btn;
        }
    }
}
