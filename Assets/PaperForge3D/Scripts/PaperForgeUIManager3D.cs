using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaperForge.Visual3D
{
    public class PaperForgeUIManager3D : MonoBehaviour
    {
        [Header("Overlays")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private GameObject titleOverlay;
        [SerializeField] private GameObject howToPlayModal;
        [SerializeField] private GameObject settingsModal;
        [SerializeField] private GameObject pauseModal;
        [SerializeField] private GameObject shopModal;
        [SerializeField] private GameObject endModal;
        [SerializeField] private GameObject oopMonitorPanel;

        [Header("Top-Left Hero HUD")]
        [SerializeField] private UnityEngine.UI.Image heroPortraitImage;
        [SerializeField] private UnityEngine.UI.Image[] heartIcons;
        [SerializeField] private UnityEngine.UI.Image hpFillBar;
        [SerializeField] private TextMeshProUGUI hpLabel;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private UnityEngine.UI.Image xpFillBar;
        [SerializeField] private UnityEngine.UI.Image dashFillBar;
        [SerializeField] private GameObject overclockBadge;
        [SerializeField] private TextMeshProUGUI overclockLabel;

        [Header("Top-Center Wave & Boss HUD")]
        [SerializeField] private TextMeshProUGUI stageLabel;
        [SerializeField] private UnityEngine.UI.Image waveProgressFill;
        [SerializeField] private TextMeshProUGUI timerPillLabel;
        [SerializeField] private TextMeshProUGUI scoreValueLabel;
        [SerializeField] private TextMeshProUGUI koValueLabel;
        [SerializeField] private GameObject waveToastRoot;
        [SerializeField] private RectTransform waveToastRibbon;
        [SerializeField] private TextMeshProUGUI waveToastTitle;
        [SerializeField] private TextMeshProUGUI waveToastSub;
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private UnityEngine.UI.Image bossHpFill;
        [SerializeField] private TextMeshProUGUI bossHpText;
        [SerializeField] private GameObject bossIntroBannerRoot;
        [SerializeField] private GameObject sealChargeRoot;
        [SerializeField] private UnityEngine.UI.Image sealChargeFill;

        [Header("Top-Right Minimap Radar")]
        [SerializeField] private RectTransform minimapArea;
        [SerializeField] private RectTransform minimapPlayerDot;
        [SerializeField] private RectTransform minimapSealDot;
        [SerializeField] private RectTransform minimapBossDot;
        [SerializeField] private RectTransform[] minimapEnemyDots;

        [Header("Bottom Action Weapon & Skill Hotbar")]
        [SerializeField] private TextMeshProUGUI hudStarsLabel;
        [SerializeField] private UnityEngine.UI.Button[] weaponSlotButtons;
        [SerializeField] private UnityEngine.UI.Image[] weaponSlotBgs;
        [SerializeField] private UnityEngine.UI.Image[] weaponSlotIcons;
        [SerializeField] private TextMeshProUGUI[] weaponSlotLabels;
        [SerializeField] private UnityEngine.UI.Button skillQButton;
        [SerializeField] private UnityEngine.UI.Image skillQCooldownMask;
        [SerializeField] private TextMeshProUGUI skillQStatusText;
        [SerializeField] private UnityEngine.UI.Button skillEButton;
        [SerializeField] private UnityEngine.UI.Image skillEBackground;
        [SerializeField] private UnityEngine.UI.Image skillECooldownMask;
        [SerializeField] private TextMeshProUGUI skillEStatusText;
        [SerializeField] private UnityEngine.UI.Button skillRButton;
        [SerializeField] private UnityEngine.UI.Image skillRCooldownMask;
        [SerializeField] private TextMeshProUGUI skillRStatusText;
        [SerializeField] private UnityEngine.UI.Image dashSlotCooldownMask;
        [SerializeField] private TextMeshProUGUI dashSlotStatusText;

        [Header("Papercraft Armory Shop Modal")]
        [SerializeField] private TextMeshProUGUI shopBannerTitle;
        [SerializeField] private TextMeshProUGUI shopStarsLabel;
        [SerializeField] private RectTransform shopStarsPillRect;
        [SerializeField] private UnityEngine.UI.Image[] shopWeaponCardBgs;
        [SerializeField] private TextMeshProUGUI[] shopWeaponHeaders;
        [SerializeField] private TextMeshProUGUI[] shopWeaponDescs;
        [SerializeField] private UnityEngine.UI.Button[] shopWeaponBuyButtons;
        [SerializeField] private TextMeshProUGUI[] shopWeaponBuyLabels;
        [SerializeField] private TextMeshProUGUI shopSkillQDesc;
        [SerializeField] private UnityEngine.UI.Button shopSkillQButton;
        [SerializeField] private TextMeshProUGUI shopSkillQBtnLabel;
        [SerializeField] private TextMeshProUGUI shopSkillEDesc;
        [SerializeField] private UnityEngine.UI.Button shopSkillEButton;
        [SerializeField] private TextMeshProUGUI shopSkillEBtnLabel;
        [SerializeField] private TextMeshProUGUI shopSkillRDesc;
        [SerializeField] private UnityEngine.UI.Button shopSkillRButton;
        [SerializeField] private TextMeshProUGUI shopSkillRBtnLabel;
        [SerializeField] private TextMeshProUGUI shopHealDesc;

        [Header("Papercraft Armory Interactive Redesign")]
        [SerializeField] private PapercraftArmoryCardHover[] armoryCardHovers;
        [SerializeField] private TextMeshProUGUI[] armoryCardLevelBadges;
        [SerializeField] private PapercraftStatDeltaRow[] armoryStatRowA;
        [SerializeField] private PapercraftStatDeltaRow[] armoryStatRowB;
        [SerializeField] private TextMeshProUGUI armoryPreviewTitle;
        [SerializeField] private TextMeshProUGUI armoryPreviewSummary;
        [SerializeField] private TextMeshProUGUI armoryPreviewBalance;
        [SerializeField] private Sprite shopBtnEnabledSprite;
        [SerializeField] private Sprite shopBtnDisabledSprite;
        [SerializeField] private RectTransform hudStarsPillRect;

        [Header("Anime Ultimate Cut-In Overlay")]
        [SerializeField] private GameObject animeCutInRoot;
        [SerializeField] private RectTransform animeCutInStrip;
        [SerializeField] private RectTransform animeCutInHeroPortrait;
        [SerializeField] private RectTransform animeCutInBrushArt;
        [SerializeField] private RectTransform animeCutInTitleGroup;
        [SerializeField] private UnityEngine.UI.Image animeCutInFlashOverlay;
        [SerializeField] private UnityEngine.UI.Button shopHealButton;
        [SerializeField] private TextMeshProUGUI shopHealBtnLabel;
        [SerializeField] private UnityEngine.UI.Button shopNextWaveButton;
        [SerializeField] private TextMeshProUGUI shopNextWaveLabel;

        [Header("Hotbar & Shop Skins")]
        [SerializeField] private Sprite weaponSlotActiveSprite;
        [SerializeField] private Sprite weaponSlotNormalSprite;
        [SerializeField] private Sprite weaponSlotLockedSprite;
        [SerializeField] private Sprite skillSlotESprite;
        [SerializeField] private Sprite skillSlotLockedSprite;
        [SerializeField] private Sprite shopWeaponCardNewSprite;
        [SerializeField] private Sprite shopWeaponCardOwnedSprite;
        [SerializeField] private Sprite victoryBannerSprite;
        [SerializeField] private Sprite gameOverBannerSprite;

        [Header("Main Menu & Sub-Modal Controls")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button howToPlayButton;
        [SerializeField] private UnityEngine.UI.Button closeHowToPlayButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button closeSettingsButton;
        [SerializeField] private UnityEngine.UI.Slider menuVolumeSlider;
        [SerializeField] private UnityEngine.UI.Toggle tiltShiftToggle;
        [SerializeField] private UnityEngine.UI.Toggle reducedMotionToggle;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("In-Game & End Controls")]
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button howToPlayFromPauseButton;
        [SerializeField] private UnityEngine.UI.Button restartFromPauseButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuFromPauseButton;
        [SerializeField] private UnityEngine.UI.Slider volumeSlider;
        [SerializeField] private UnityEngine.UI.Button oopToggleButton;
        [SerializeField] private TextMeshProUGUI oopMonitorText;
        [SerializeField] private UnityEngine.UI.Image endBannerImage;
        [SerializeField] private TextMeshProUGUI endTitleText;
        [SerializeField] private TextMeshProUGUI endSubtitleText;
        [SerializeField] private TextMeshProUGUI[] endStatValues;
        [SerializeField] private TextMeshProUGUI endTopCastsText;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuFromEndButton;

        private PaperForgeGameManager3D _mgr;
        private float _bossBannerTimer;
        private float _cutInTimer;
        private float _cutInTotal = 0.95f;
        private float _waveToastTimer;
        private int _lastAnnouncedWave = -1;
        private int _lastKnownHp = -1;
        private float _healFlashTimer;
        private int _lastKnownStars = -1;
        private float _hudStarPopTimer;
        private float _shopStarPopTimer;
        private float _displayedShopStars;
        private float _lastPurchaseTime = -10f;
        private int _hoveredArmoryCard = 0;
        private bool _howToPlayOpenedFromPause;
        private bool _wasQReady = true;
        private bool _wasEReady = true;
        private float _qReadyPop;
        private float _eReadyPop;

        public void ShowWaveAnnouncement(int waveNum, string title)
        {
            _lastAnnouncedWave = waveNum;
            _waveToastTimer = 2.4f;
            if (waveToastTitle != null) waveToastTitle.text = $"WAVE {waveNum} / {StageProgressionQueue.TotalWaves}";
            if (waveToastSub != null) waveToastSub.text = title.ToUpperInvariant();
            if (waveToastRoot != null) waveToastRoot.SetActive(true);
        }

        public void ShowBossIntroBanner()
        {
            _bossBannerTimer = 2.8f;
            if (bossIntroBannerRoot != null) bossIntroBannerRoot.SetActive(true);
        }

        public void PlayAnimeUltCutIn(float realDuration = 0.95f)
        {
            _cutInTotal = Mathf.Max(0.25f, realDuration);
            _cutInTimer = _cutInTotal;
            if (animeCutInRoot != null) animeCutInRoot.SetActive(true);
            UpdateAnimeCutInVisuals(0f);
        }

        public void Bind(PaperForgeGameManager3D mgr)
        {
            _mgr = mgr;
            WireBtn(playButton, () => _mgr.StartNewGame());
            WireBtn(howToPlayButton, () => { _howToPlayOpenedFromPause = false; SetSubModal(howToPlayModal, true); });
            WireBtn(howToPlayFromPauseButton, () => { _howToPlayOpenedFromPause = true; if (pauseModal != null) pauseModal.SetActive(false); SetSubModal(howToPlayModal, true); });
            WireBtn(closeHowToPlayButton, CloseHowToPlayCleanly);
            WireBtn(settingsButton, () => SetSubModal(settingsModal, true));
            WireBtn(closeSettingsButton, () => SetSubModal(settingsModal, false));
            WireBtn(quitButton, () => _mgr.QuitGame());

            WireBtn(playAgainButton, () => _mgr.StartNewGame());
            WireBtn(mainMenuFromEndButton, () => _mgr.ReturnToMainMenu());
            WireBtn(pauseButton, () => _mgr.TogglePause());
            WireBtn(resumeButton, () => _mgr.TogglePause());
            WireBtn(restartFromPauseButton, () => _mgr.StartNewGame());
            WireBtn(mainMenuFromPauseButton, () => _mgr.ReturnToMainMenu());
            WireBtn(oopToggleButton, ToggleOopMonitor);

            WireBtn(skillQButton, () => _mgr.Player?.TryCastSkillQ());
            WireBtn(skillEButton, () => _mgr.Player?.TryCastSkillE());
            WireBtn(skillRButton, () => _mgr.Player?.TryCastUltimateR());

            if (armoryCardHovers != null)
            {
                for (int i = 0; i < armoryCardHovers.Length; i++)
                {
                    if (armoryCardHovers[i] != null)
                        armoryCardHovers[i].BindHoverCallback(OnArmoryCardHovered);
                }
            }

            if (weaponSlotButtons != null)
            {
                for (int i = 0; i < weaponSlotButtons.Length; i++)
                {
                    int wIdx = i;
                    WireBtn(weaponSlotButtons[i], () =>
                    {
                        if (_mgr.Player != null && _mgr.Player.Arsenal.EquipWeapon(wIdx))
                            RefreshActionHotbar();
                    });
                }
            }

            if (shopWeaponBuyButtons != null)
            {
                for (int i = 0; i < shopWeaponBuyButtons.Length; i++)
                {
                    int wIdx = i;
                    WireBtn(shopWeaponBuyButtons[i], () =>
                    {
                        if (Time.unscaledTime - _lastPurchaseTime < 0.18f) return;
                        if (_mgr.Player != null && _mgr.Player.Arsenal.TryBuyOrUpgradeWeapon(wIdx))
                        {
                            _lastPurchaseTime = Time.unscaledTime;
                            _mgr.Sfx?.PlayShop();
                            TriggerArmoryPurchaseFeedback(0);
                            RefreshShopUI();
                            RefreshActionHotbar();
                        }
                    });
                }
            }

            WireBtn(shopSkillQButton, () =>
            {
                if (Time.unscaledTime - _lastPurchaseTime < 0.18f) return;
                if (_mgr.Player != null && _mgr.Player.Arsenal.TryUpgradeSkillQ())
                {
                    _lastPurchaseTime = Time.unscaledTime;
                    _mgr.Sfx?.PlayShop();
                    TriggerArmoryPurchaseFeedback(1);
                    RefreshShopUI();
                }
            });
            WireBtn(shopSkillEButton, () =>
            {
                if (Time.unscaledTime - _lastPurchaseTime < 0.18f) return;
                if (_mgr.Player != null && _mgr.Player.Arsenal.TryBuyOrUpgradeSkillE())
                {
                    _lastPurchaseTime = Time.unscaledTime;
                    _mgr.Sfx?.PlayShop();
                    TriggerArmoryPurchaseFeedback(2);
                    RefreshShopUI();
                    RefreshActionHotbar();
                }
            });
            WireBtn(shopSkillRButton, () =>
            {
                if (Time.unscaledTime - _lastPurchaseTime < 0.18f) return;
                if (_mgr.Player != null && _mgr.Player.Arsenal.TryUpgradeSkillR())
                {
                    _lastPurchaseTime = Time.unscaledTime;
                    _mgr.Sfx?.PlayShop();
                    TriggerArmoryPurchaseFeedback(3);
                    RefreshShopUI();
                }
            });
            WireBtn(shopHealButton, () =>
            {
                if (Time.unscaledTime - _lastPurchaseTime < 0.18f) return;
                if (_mgr.Player != null && _mgr.Player.Arsenal.TryBuyHealAndMaxHp(_mgr.Player))
                {
                    _lastPurchaseTime = Time.unscaledTime;
                    _mgr.Sfx?.PlaySeal();
                    TriggerArmoryPurchaseFeedback(4);
                    RefreshShopUI();
                }
            });
            WireBtn(shopNextWaveButton, () => _mgr.StartNextWaveFromShop());

            WireSlider(volumeSlider);
            WireSlider(menuVolumeSlider);

            if (tiltShiftToggle != null)
            {
                tiltShiftToggle.onValueChanged.RemoveAllListeners();
                tiltShiftToggle.isOn = true;
                tiltShiftToggle.onValueChanged.AddListener(v => _mgr.SetTiltShiftEnabled(v));
            }
            if (reducedMotionToggle != null)
            {
                reducedMotionToggle.onValueChanged.RemoveAllListeners();
                reducedMotionToggle.isOn = PapercraftTheme.ReducedMotion;
                reducedMotionToggle.onValueChanged.AddListener(v => PapercraftTheme.ReducedMotion = v);
            }

            if (oopMonitorPanel != null) oopMonitorPanel.SetActive(false);
            if (pauseModal != null) pauseModal.SetActive(false);
            if (howToPlayModal != null) howToPlayModal.SetActive(false);
            if (settingsModal != null) settingsModal.SetActive(false);
            if (shopModal != null) shopModal.SetActive(false);
            if (bossIntroBannerRoot != null) bossIntroBannerRoot.SetActive(false);
            if (animeCutInRoot != null) animeCutInRoot.SetActive(false);
            if (waveToastRoot != null) waveToastRoot.SetActive(false);
        }

        private void CloseHowToPlayCleanly()
        {
            SetSubModal(howToPlayModal, false);
            if (_howToPlayOpenedFromPause && _mgr != null && _mgr.IsPaused && pauseModal != null)
                pauseModal.SetActive(true);
            _howToPlayOpenedFromPause = false;
        }

        private void TriggerArmoryPurchaseFeedback(int cardIdx)
        {
            _shopStarPopTimer = 0.28f;
            if (armoryCardHovers != null && cardIdx >= 0 && cardIdx < armoryCardHovers.Length && armoryCardHovers[cardIdx] != null)
                armoryCardHovers[cardIdx].TriggerPurchasePop();
        }

        public void OnArmoryCardHovered(int cardIdx)
        {
            _hoveredArmoryCard = Mathf.Clamp(cardIdx, 0, 4);
            UpdateArmoryPreviewStrip();
        }

        private void WireSlider(UnityEngine.UI.Slider sl)
        {
            if (sl == null) return;
            sl.onValueChanged.RemoveAllListeners();
            sl.value = AudioListener.volume;
            sl.onValueChanged.AddListener(v =>
            {
                _mgr.SetMasterVolume(v);
                if (volumeSlider != null && volumeSlider != sl) volumeSlider.SetValueWithoutNotify(v);
                if (menuVolumeSlider != null && menuVolumeSlider != sl) menuVolumeSlider.SetValueWithoutNotify(v);
            });
        }

        public void SetSubModal(GameObject modal, bool visible)
        {
            if (howToPlayModal != null) howToPlayModal.SetActive(false);
            if (settingsModal != null) settingsModal.SetActive(false);
            if (modal != null) modal.SetActive(visible);
        }

        private static void WireBtn(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction act)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(act);
        }

        public void SetPauseVisible(bool visible)
        {
            if (pauseModal != null) pauseModal.SetActive(visible);
        }

        private void ToggleOopMonitor()
        {
            if (oopMonitorPanel != null) oopMonitorPanel.SetActive(!oopMonitorPanel.activeSelf);
        }

        public void ApplyGameStateUI(GameState state)
        {
            if (titleOverlay != null)   titleOverlay.SetActive(state == GameState.Title);
            if (howToPlayModal != null) howToPlayModal.SetActive(false);
            if (settingsModal != null)  settingsModal.SetActive(false);
            if (hudRoot != null)        hudRoot.SetActive(state != GameState.Title);
            if (pauseModal != null)     pauseModal.SetActive(false);
            if (shopModal != null)      shopModal.SetActive(state == GameState.Shop);
            if (endModal != null)       endModal.SetActive(state == GameState.Victory || state == GameState.GameOver);
            if (state != GameState.Playing && bossIntroBannerRoot != null) bossIntroBannerRoot.SetActive(false);
            if (state != GameState.Playing && animeCutInRoot != null) animeCutInRoot.SetActive(false);

            if (state == GameState.Shop)
            {
                if (_mgr != null && _mgr.Player != null) _displayedShopStars = _mgr.Player.Arsenal.PaperStars;
                _hoveredArmoryCard = 0;
                RefreshShopUI();
            }
            if (state == GameState.Playing)
            {
                RefreshActionHotbar();
                var stg = _mgr != null ? _mgr.StageQueue.CurrentStage : null;
                if (stg != null && stg.StageNumber != _lastAnnouncedWave)
                    ShowWaveAnnouncement(stg.StageNumber, stg.StageTitle);
            }
            if (state == GameState.Title) _lastAnnouncedWave = -1;
            if (state == GameState.Victory || state == GameState.GameOver)
                PopulateEndModal(state == GameState.Victory);
        }

        public void RefreshActionHotbar()
        {
            if (_mgr == null || _mgr.Player == null) return;
            var ars = _mgr.Player.Arsenal;

            for (int i = 0; i < PlayerArsenal.WeaponCount; i++)
            {
                bool unlocked = ars.IsWeaponUnlocked(i);
                bool active = (ars.ActiveWeaponIndex == i);

                if (weaponSlotBgs != null && i < weaponSlotBgs.Length && weaponSlotBgs[i] != null)
                    weaponSlotBgs[i].sprite = !unlocked ? weaponSlotLockedSprite : (active ? weaponSlotActiveSprite : weaponSlotNormalSprite);
                if (weaponSlotIcons != null && i < weaponSlotIcons.Length && weaponSlotIcons[i] != null)
                    weaponSlotIcons[i].color = unlocked ? Color.white : new Color(0.45f, 0.40f, 0.36f, 0.65f);
                if (weaponSlotLabels != null && i < weaponSlotLabels.Length && weaponSlotLabels[i] != null)
                {
                    weaponSlotLabels[i].text = unlocked
                        ? $"{PlayerArsenal.GetWeaponShortName(i)}\nLV.{ars.GetWeaponLevel(i)}"
                        : $"{PlayerArsenal.GetWeaponShortName(i)}\nLOCKED";
                    weaponSlotLabels[i].color = active ? new Color(0.74f, 0.18f, 0.12f) : (unlocked ? new Color(0.20f, 0.14f, 0.09f) : new Color(0.42f, 0.36f, 0.30f));
                }
            }

            if (skillEBackground != null)
                skillEBackground.sprite = ars.SkillELevel > 0 ? skillSlotESprite : skillSlotLockedSprite;
        }

        public void RefreshShopUI()
        {
            if (_mgr == null || _mgr.Player == null) return;
            var ars = _mgr.Player.Arsenal;
            var stage = _mgr.StageQueue.CurrentStage;
            int curWave = stage != null ? stage.StageNumber : 1;

            if (shopBannerTitle != null)
                shopBannerTitle.text = $"WAVE {curWave} CLEAR!  •  PAPERCRAFT ARMORY";
            if (shopStarsLabel != null)
                shopStarsLabel.text = $"{Mathf.RoundToInt(_displayedShopStars)}";
            if (shopNextWaveLabel != null)
                shopNextWaveLabel.text = curWave + 1 == StageProgressionQueue.TotalWaves
                    ? "FIGHT BOSS: WAVE 5  >>"
                    : $"START WAVE {curWave + 1}  >>";

            // Card 0: [LMB] Ink Brush Blade
            int bLv = ars.GetWeaponLevel(0);
            int bCost = ars.GetWeaponActionCost(0);
            bool bMax = bCost < 0;
            bool bCan = !bMax && ars.PaperStars >= bCost;
            int bDmgCur = ars.GetWeaponDamage(0);
            int bDmgNxt = 38 + bLv * 14;
            float bRchCur = ars.GetBrushReach();
            float bRchNxt = 3.70f + bLv * 0.38f;
            UpdateArmoryCard(0, bLv, true, bMax, bCan, bCost,
                shopWeaponBuyButtons != null && shopWeaponBuyButtons.Length > 0 ? shopWeaponBuyButtons[0] : null,
                shopWeaponBuyLabels  != null && shopWeaponBuyLabels.Length  > 0 ? shopWeaponBuyLabels[0]  : null,
                "DMG",   $"{bDmgCur}",        $"{bDmgNxt}",        bDmgCur / 94f,  bDmgNxt / 94f,
                "REACH", $"{bRchCur:0.0}m",   $"{bRchNxt:0.0}m",   bRchCur / 5.3f, bRchNxt / 5.3f);

            // Card 1: [Q] Ink Flash Slash
            int qLv = ars.SkillQLevel;
            int qCost = ars.GetSkillQCost();
            bool qMax = qCost < 0;
            bool qCan = !qMax && ars.PaperStars >= qCost;
            int qCur = 62 + (qLv - 1) * 22;
            int qNxt = 62 + qLv * 22;
            float qCdCur = Mathf.Max(2.8f, 5.2f - (qLv - 1) * 0.50f);
            float qCdNxt = Mathf.Max(2.8f, 5.2f - qLv * 0.50f);
            UpdateArmoryCard(1, qLv, true, qMax, qCan, qCost, shopSkillQButton, shopSkillQBtnLabel,
                "BURST", $"{qCur}",          $"{qNxt}",          qCur / 150f,           qNxt / 150f,
                "CD",    $"{qCdCur:0.0}s",   $"{qCdNxt:0.0}s",   (6f - qCdCur) / 3.5f,  (6f - qCdNxt) / 3.5f);

            // Card 2: [E] Sumi-e Gravity Seal
            int eLv = ars.SkillELevel;
            int eCost = ars.GetSkillECost();
            bool eMax = eCost < 0;
            bool eCan = !eMax && ars.PaperStars >= eCost;
            int eCur = 88 + (eLv - 1) * 26;
            int eNxt = 88 + eLv * 26;
            float eRadCur = 4.6f + (eLv - 1) * 0.45f;
            float eRadNxt = 4.6f + eLv * 0.45f;
            UpdateArmoryCard(2, eLv, true, eMax, eCan, eCost, shopSkillEButton, shopSkillEBtnLabel,
                "SLAM",  $"{eCur}",           $"{eNxt}",           eCur / 192f,    eNxt / 192f,
                "AREA",  $"{eRadCur:0.0}m",   $"{eRadNxt:0.0}m",   eRadCur / 6.5f, eRadNxt / 6.5f);

            // Card 3: [R] Grand Ink Eclipse
            int rLv = ars.SkillRLevel;
            int rCost = ars.GetSkillRCost();
            bool rMax = rCost < 0;
            bool rCan = !rMax && ars.PaperStars >= rCost;
            int rCur = 115 + (rLv - 1) * 32;
            int rNxt = 115 + rLv * 32;
            int pCur = 7 + (rLv - 1) * 2;
            int pNxt = 7 + rLv * 2;
            UpdateArmoryCard(3, rLv, true, rMax, rCan, rCost, shopSkillRButton, shopSkillRBtnLabel,
                "NOVA",    $"{rCur}", $"{rNxt}", rCur / 243f, rNxt / 243f,
                "PILLARS", $"{pCur}", $"{pNxt}", pCur / 15f,  pNxt / 15f);

            // Card 4: Heart & Swift Boots (Repeatable)
            int hCost = ars.GetHealCost();
            bool hCan = ars.PaperStars >= hCost;
            int curMaxHp = _mgr.Player.MaxHP;
            int nxtMaxHp = curMaxHp + 25;
            int spdCur = Mathf.RoundToInt(ars.MoveSpeedBonus * 100f);
            int spdNxt = spdCur + 5;
            UpdateArmoryCard(4, ars.HealPurchases + 1, false, false, hCan, hCost, shopHealButton, shopHealBtnLabel,
                "MAX HP", $"{curMaxHp}", $"{nxtMaxHp}", curMaxHp / 250f, nxtMaxHp / 250f,
                "SPEED",  $"{spdCur}%",  $"{spdNxt}%",  (spdCur - 80f) / 60f, (spdNxt - 80f) / 60f);

            UpdateArmoryPreviewStrip();
        }

        private void UpdateArmoryCard(int idx, int lv, bool capped5, bool maxed, bool canAfford, int cost,
            UnityEngine.UI.Button btn, TextMeshProUGUI btnLbl,
            string lA, string cA, string nA, float rCurA, float rNxtA,
            string lB, string cB, string nB, float rCurB, float rNxtB)
        {
            if (armoryCardHovers != null && idx < armoryCardHovers.Length && armoryCardHovers[idx] != null)
                armoryCardHovers[idx].SetMaxedState(maxed);
            if (armoryCardLevelBadges != null && idx < armoryCardLevelBadges.Length && armoryCardLevelBadges[idx] != null)
                armoryCardLevelBadges[idx].text = maxed ? "MAX" : (capped5 ? $"LV.{lv}/5" : $"+{lv - 1}");
            if (armoryStatRowA != null && idx < armoryStatRowA.Length && armoryStatRowA[idx] != null)
                armoryStatRowA[idx].Set(lA, cA, nA, rCurA, rNxtA, maxed);
            if (armoryStatRowB != null && idx < armoryStatRowB.Length && armoryStatRowB[idx] != null)
                armoryStatRowB[idx].Set(lB, cB, nB, rCurB, rNxtB, maxed);

            if (btn != null)
            {
                btn.interactable = canAfford;
                var img = btn.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    if (canAfford && shopBtnEnabledSprite != null) img.sprite = shopBtnEnabledSprite;
                    else if (!canAfford && shopBtnDisabledSprite != null) img.sprite = shopBtnDisabledSprite;
                }
            }
            if (btnLbl != null)
            {
                if (maxed) btnLbl.text = "MAXED";
                else if (idx == 4) btnLbl.text = canAfford ? $"TRAIN  {cost}" : $"NEED {cost}";
                else btnLbl.text = canAfford ? $"UPGRADE  {cost}" : $"NEED {cost}";
                btnLbl.color = canAfford ? PapercraftTheme.InkBlack : new Color(0.92f, 0.90f, 0.86f, 0.95f);
            }
        }

        private void UpdateArmoryPreviewStrip()
        {
            if (_mgr == null || _mgr.Player == null) return;
            var ars = _mgr.Player.Arsenal;
            int stars = ars.PaperStars;
            string[] titles = {
                "[LMB]  INK BRUSH BLADE",
                "[Q]  INK FLASH SLASH",
                "[E]  SUMI-E GRAVITY SEAL",
                "[R]  GRAND INK ECLIPSE",
                "HEART & SWIFT BOOTS"
            };
            string[] summaries = {
                "3-Hit Sumi-e Cleave • Breaks Stapler Armor • 3rd Hit fires Piercing Crescent Wave",
                "Dash straight through foes with invulnerability & delayed CRIT cross-slash burst",
                "Cast at cursor • Pulls enemies into swirling ink vortex + giant sky Wax Stamp slam",
                "Anime Cut-In time-freeze • 14.5m Eclipse domain with Sky Brush Pillars & final Nova",
                $"Instant +50 HP Heal, +25 Max HP & +5% Move Speed  (Current HP: {_mgr.Player.CurrentHP}/{_mgr.Player.MaxHP})"
            };
            int[] costs = { ars.GetWeaponActionCost(0), ars.GetSkillQCost(), ars.GetSkillECost(), ars.GetSkillRCost(), ars.GetHealCost() };
            int i = Mathf.Clamp(_hoveredArmoryCard, 0, 4);
            int cost = costs[i];

            if (armoryPreviewTitle != null) armoryPreviewTitle.text = titles[i];
            if (armoryPreviewSummary != null) armoryPreviewSummary.text = summaries[i];
            if (armoryPreviewBalance != null)
            {
                if (cost < 0) armoryPreviewBalance.text = "<color=#805821><b>MAX LEVEL MASTERED</b></color>";
                else if (stars >= cost) armoryPreviewBalance.text = $"<color=#387454><b>AFTER BUY:  {stars - cost} STARS LEFT</b></color>";
                else armoryPreviewBalance.text = $"<color=#B43B30><b>NEED {cost - stars} MORE STARS</b></color>";
            }
        }

        private void Update()
        {
            if (_mgr == null) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame && _mgr.CurrentState == GameState.Playing) ToggleOopMonitor();
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (howToPlayModal != null && howToPlayModal.activeSelf) CloseHowToPlayCleanly();
                    else if (_mgr.CurrentState == GameState.Title) SetSubModal(null, false);
                    else if (_mgr.CurrentState == GameState.Playing) _mgr.TogglePause();
                }
                if ((kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) && howToPlayModal != null && howToPlayModal.activeSelf)
                    CloseHowToPlayCleanly();
            }
#else
            if (Input.GetKeyDown(KeyCode.Tab) && _mgr.CurrentState == GameState.Playing) ToggleOopMonitor();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (howToPlayModal != null && howToPlayModal.activeSelf) CloseHowToPlayCleanly();
                else if (_mgr.CurrentState == GameState.Title) SetSubModal(null, false);
                else if (_mgr.CurrentState == GameState.Playing) _mgr.TogglePause();
            }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) && howToPlayModal != null && howToPlayModal.activeSelf)
                CloseHowToPlayCleanly();
#endif

            // Animate Shop Stars currency reduction smoothly while Armory is open
            if (_mgr.CurrentState == GameState.Shop && _mgr.Player != null)
            {
                float targetStars = _mgr.Player.Arsenal.PaperStars;
                _displayedShopStars = Mathf.MoveTowards(_displayedShopStars, targetStars, Mathf.Max(45f, Mathf.Abs(targetStars - _displayedShopStars) * 6f) * Time.unscaledDeltaTime);
                if (shopStarsLabel != null) shopStarsLabel.text = $"{Mathf.RoundToInt(_displayedShopStars)}";
                if (_shopStarPopTimer > 0f)
                {
                    _shopStarPopTimer = Mathf.Max(0f, _shopStarPopTimer - Time.unscaledDeltaTime);
                    if (shopStarsPillRect != null)
                        shopStarsPillRect.localScale = Vector3.one * (1f + (PapercraftTheme.ReducedMotion ? 0f : Mathf.Sin((_shopStarPopTimer / 0.28f) * Mathf.PI) * 0.12f));
                }
                else if (shopStarsPillRect != null) shopStarsPillRect.localScale = Vector3.one;
            }

            if (_mgr.CurrentState == GameState.Title) return;

            var p = _mgr.Player;
            if (p != null)
            {
                float hpRatio = p.CurrentHP / (float)Mathf.Max(1, p.MaxHP);
                if (_lastKnownHp >= 0 && p.CurrentHP > _lastKnownHp) _healFlashTimer = 0.45f;
                _lastKnownHp = p.CurrentHP;
                if (_healFlashTimer > 0f) _healFlashTimer = Mathf.Max(0f, _healFlashTimer - Time.unscaledDeltaTime);

                if (heartIcons != null && _mgr.Assets != null)
                {
                    int filled = Mathf.CeilToInt(hpRatio * heartIcons.Length);
                    float lowPulse = (hpRatio <= 0.35f && !PapercraftTheme.ReducedMotion) ? (1f + 0.11f * Mathf.Sin(Time.unscaledTime * 10f)) : 1f;
                    for (int i = 0; i < heartIcons.Length; i++)
                    {
                        if (heartIcons[i] != null)
                        {
                            heartIcons[i].sprite = (i < filled) ? _mgr.Assets.uiHeartFull : _mgr.Assets.uiHeartEmpty;
                            heartIcons[i].transform.localScale = Vector3.one * (i < filled ? lowPulse : 1f);
                        }
                    }
                }
                if (hpFillBar != null)
                {
                    hpFillBar.fillAmount = Mathf.Clamp01(hpRatio);
                    if (_healFlashTimer > 0f) hpFillBar.color = Color.Lerp(PapercraftTheme.InkRed, PapercraftTheme.ForestGreen, _healFlashTimer / 0.45f);
                    else if (hpRatio <= 0.35f) hpFillBar.color = Color.Lerp(PapercraftTheme.InkRed, new Color(0.95f, 0.28f, 0.20f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11f));
                    else hpFillBar.color = PapercraftTheme.InkRed;
                }
                if (hpLabel != null) hpLabel.text = $"{p.CurrentHP}/{p.MaxHP}";
                if (heroPortraitImage != null && _mgr.Assets != null)
                {
                    if (hpRatio <= 0.35f && _mgr.Assets.uiHeroPortraitHurt != null)
                        heroPortraitImage.sprite = _mgr.Assets.uiHeroPortraitHurt;
                    else if ((p.IsOverclocked || p.IsUltimateReady) && _mgr.Assets.uiHeroPortraitFierce != null)
                        heroPortraitImage.sprite = _mgr.Assets.uiHeroPortraitFierce;
                    else
                        heroPortraitImage.sprite = _mgr.Assets.uiHeroPortrait;
                }
                if (_waveToastTimer > 0f)
                {
                    _waveToastTimer -= Time.unscaledDeltaTime;
                    if (waveToastRibbon != null)
                    {
                        float pIn = Mathf.Clamp01((2.4f - _waveToastTimer) / 0.24f);
                        float pOut = Mathf.Clamp01(_waveToastTimer / 0.28f);
                        float sx = PapercraftTheme.ReducedMotion ? 1f : Mathf.Min(1f - Mathf.Pow(1f - pIn, 3f), pOut);
                        waveToastRibbon.localScale = new Vector3(Mathf.Max(0.01f, sx), 1f, 1f);
                    }
                    if (_waveToastTimer <= 0f && waveToastRoot != null) waveToastRoot.SetActive(false);
                }
                if (_bossBannerTimer > 0f)
                {
                    _bossBannerTimer -= Time.unscaledDeltaTime;
                    if (_bossBannerTimer <= 0f && bossIntroBannerRoot != null)
                        bossIntroBannerRoot.SetActive(false);
                }
                if (_cutInTimer > 0f)
                {
                    _cutInTimer -= Time.unscaledDeltaTime;
                    float progress = 1f - Mathf.Clamp01(_cutInTimer / _cutInTotal);
                    UpdateAnimeCutInVisuals(progress);
                    if (_cutInTimer <= 0f && animeCutInRoot != null)
                        animeCutInRoot.SetActive(false);
                }
                if (levelLabel != null) levelLabel.text = $"LV.{p.Arsenal.GetWeaponLevel(p.Arsenal.ActiveWeaponIndex)}";
                if (xpFillBar != null) xpFillBar.fillAmount = p.UltimateRatio;
                if (dashFillBar != null) dashFillBar.fillAmount = p.DashReadyRatio;

                if (_lastKnownStars >= 0 && p.Arsenal.PaperStars > _lastKnownStars) _hudStarPopTimer = 0.25f;
                _lastKnownStars = p.Arsenal.PaperStars;
                if (_hudStarPopTimer > 0f) _hudStarPopTimer = Mathf.Max(0f, _hudStarPopTimer - Time.unscaledDeltaTime);
                if (hudStarsPillRect != null)
                    hudStarsPillRect.localScale = Vector3.one * (1f + (PapercraftTheme.ReducedMotion ? 0f : Mathf.Sin((_hudStarPopTimer / 0.25f) * Mathf.PI) * 0.14f));
                if (hudStarsLabel != null) hudStarsLabel.text = $"{p.Arsenal.PaperStars}";

                if (overclockBadge != null)
                {
                    overclockBadge.SetActive(p.IsOverclocked);
                    if (p.IsOverclocked && overclockLabel != null)
                        overclockLabel.text = $"OVERCLOCK +50% ({p.OverclockTimer:0.0}s)";
                }

                // Live Weapon Slot highlights & Skill Cooldowns + Ready-State Pop Glow
                RefreshActionHotbar();

                bool qReady = p.SkillQRemaining <= 0.05f;
                if (qReady && !_wasQReady) _qReadyPop = 0.28f;
                _wasQReady = qReady;
                if (_qReadyPop > 0f) _qReadyPop = Mathf.Max(0f, _qReadyPop - Time.unscaledDeltaTime);
                if (skillQCooldownMask != null) skillQCooldownMask.fillAmount = 1f - p.SkillQReadyRatio;
                if (skillQStatusText != null) skillQStatusText.text = !qReady ? $"{p.SkillQRemaining:0.0}s" : "READY";
                if (skillQButton != null) skillQButton.transform.localScale = Vector3.one * (1f + (PapercraftTheme.ReducedMotion ? 0f : Mathf.Sin((_qReadyPop / 0.28f) * Mathf.PI) * 0.10f));

                bool eReady = p.SkillERemaining <= 0.05f;
                if (eReady && !_wasEReady) _eReadyPop = 0.28f;
                _wasEReady = eReady;
                if (_eReadyPop > 0f) _eReadyPop = Mathf.Max(0f, _eReadyPop - Time.unscaledDeltaTime);
                if (skillECooldownMask != null) skillECooldownMask.fillAmount = 1f - p.SkillEReadyRatio;
                if (skillEStatusText != null) skillEStatusText.text = !eReady ? $"{p.SkillERemaining:0.0}s" : "READY";
                if (skillEButton != null) skillEButton.transform.localScale = Vector3.one * (1f + (PapercraftTheme.ReducedMotion ? 0f : Mathf.Sin((_eReadyPop / 0.28f) * Mathf.PI) * 0.10f));

                bool rReady = p.IsUltimateReady;
                if (skillRCooldownMask != null) skillRCooldownMask.fillAmount = 1f - p.UltimateRatio;
                if (skillRStatusText != null) skillRStatusText.text = rReady ? "READY!" : $"{Mathf.FloorToInt(p.UltimateCharge)}%";
                if (skillRButton != null)
                {
                    float pulse = (rReady && !PapercraftTheme.ReducedMotion) ? (1.0f + 0.07f * Mathf.Sin(Time.unscaledTime * 8.5f)) : 1.0f;
                    skillRButton.transform.localScale = Vector3.one * pulse;
                }

                if (dashSlotCooldownMask != null) dashSlotCooldownMask.fillAmount = 1f - p.DashReadyRatio;
                if (dashSlotStatusText != null) dashSlotStatusText.text = p.DashReadyRatio >= 0.99f ? "READY" : "...";
            }

            var stage = _mgr.StageQueue.CurrentStage;
            if (stage != null)
            {
                if (stageLabel != null) stageLabel.text = $"WAVE {stage.StageNumber}/{StageProgressionQueue.TotalWaves}  •  {stage.StageTitle}";
                if (waveProgressFill != null)
                {
                    float wp = stage.SpawnBoss
                        ? (_mgr.ActiveBoss != null ? 1f - (_mgr.ActiveBoss.CurrentHP / (float)Mathf.Max(1, _mgr.ActiveBoss.MaxHP)) : 1f)
                        : (_mgr.WaveKillsDone / (float)Mathf.Max(1, _mgr.WaveTotalToKill));
                    waveProgressFill.fillAmount = Mathf.Clamp01(wp);
                }
                if (timerPillLabel != null)
                    timerPillLabel.text = stage.SpawnBoss ? "BOSS!" : $"LEFT {_mgr.WaveEnemiesRemaining}";
            }
            if (scoreValueLabel != null) scoreValueLabel.text = $"SCORE <b>{_mgr.Score:N0}</b>";
            if (koValueLabel != null)    koValueLabel.text    = $"KO <b>{_mgr.EnemiesDefeated}</b>";

            if (bossBarRoot != null)
            {
                bool showBoss = _mgr.ActiveBoss != null && !_mgr.ActiveBoss.IsDead;
                bossBarRoot.SetActive(showBoss);
                if (showBoss)
                {
                    if (bossHpFill != null) bossHpFill.fillAmount = _mgr.ActiveBoss.CurrentHP / (float)Mathf.Max(1, _mgr.ActiveBoss.MaxHP);
                    if (bossHpText != null)
                        bossHpText.text = _mgr.ActiveBoss.IsPhase2
                            ? $"THE GREAT ERASER - PHASE 2 FRENZY!  ({_mgr.ActiveBoss.CurrentHP}/{_mgr.ActiveBoss.MaxHP})"
                            : $"THE GREAT ERASER  ({_mgr.ActiveBoss.CurrentHP}/{_mgr.ActiveBoss.MaxHP})";
                }
            }

            if (sealChargeRoot != null && _mgr.WaxSeal != null)
            {
                bool charging = _mgr.WaxSeal.ChargeProgress > 0.01f;
                sealChargeRoot.SetActive(charging);
                if (charging && sealChargeFill != null) sealChargeFill.fillAmount = _mgr.WaxSeal.ChargeProgress;
            }

            UpdateMinimap();

            if (oopMonitorPanel != null && oopMonitorPanel.activeSelf && oopMonitorText != null && p != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("<b>WAVE ACTION SYSTEMS</b>");
                sb.AppendLine($"Weapon: {PlayerArsenal.GetWeaponName(p.Arsenal.ActiveWeaponIndex)} LV.{p.Arsenal.GetWeaponLevel(p.Arsenal.ActiveWeaponIndex)}");
                sb.AppendLine($"Stars: {p.Arsenal.PaperStars} | Wave Left: {_mgr.WaveEnemiesRemaining}");
                sb.AppendLine($"Pools: Proj={_mgr.ProjectilePool.ActiveCount} Spid={_mgr.SpiderPool.ActiveCount} Spit={_mgr.SpitterPool.ActiveCount}");
                sb.AppendLine($"Heavy: Stap={_mgr.StaplerPool.ActiveCount} Kami={_mgr.KamikazePool.ActiveCount}");
                oopMonitorText.text = sb.ToString();
            }
        }

        private void UpdateMinimap()
        {
            if (minimapArea == null || _mgr == null) return;
            Vector2 sz = minimapArea.rect.size;
            if (sz.x < 10f || sz.y < 10f) return;

            if (minimapPlayerDot != null && _mgr.Player != null)
                minimapPlayerDot.anchoredPosition = WorldToMap(_mgr.Player.transform.position, sz);
            if (minimapSealDot != null) minimapSealDot.gameObject.SetActive(false);
            if (minimapBossDot != null)
            {
                bool hasBoss = _mgr.ActiveBoss != null && !_mgr.ActiveBoss.IsDead;
                minimapBossDot.gameObject.SetActive(hasBoss);
                if (hasBoss) minimapBossDot.anchoredPosition = WorldToMap(_mgr.ActiveBoss.transform.position, sz);
            }
            if (minimapEnemyDots != null)
            {
                var enemies = _mgr.ActiveEnemies;
                int dotIdx = 0;
                for (int i = 0; i < enemies.Count && dotIdx < minimapEnemyDots.Length; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.IsDead || e.IsBoss || !e.gameObject.activeInHierarchy) continue;
                    minimapEnemyDots[dotIdx].gameObject.SetActive(true);
                    minimapEnemyDots[dotIdx].anchoredPosition = WorldToMap(e.transform.position, sz);
                    dotIdx++;
                }
                for (; dotIdx < minimapEnemyDots.Length; dotIdx++)
                    minimapEnemyDots[dotIdx].gameObject.SetActive(false);
            }
        }

        private static Vector2 WorldToMap(Vector3 worldPos, Vector2 mapSize)
        {
            float nx = Mathf.Clamp(worldPos.x / PaperForgeArenaBounds.PlayableHalfX, -1f, 1f);
            float nz = Mathf.Clamp(worldPos.z / PaperForgeArenaBounds.PlayableHalfZ, -1f, 1f);
            return new Vector2(nx * (mapSize.x * 0.44f), nz * (mapSize.y * 0.44f));
        }

        private void PopulateEndModal(bool victory)
        {
            if (endBannerImage != null)
                endBannerImage.sprite = victory ? victoryBannerSprite : gameOverBannerSprite;

            if (endTitleText != null)
            {
                endTitleText.text = victory ? "SKETCHBOOK SAVED!" : "ERASED FROM THE PAGE";
                endTitleText.color = victory ? new Color(0.18f, 0.12f, 0.06f, 1f) : new Color(0.97f, 0.94f, 0.88f, 1f);
            }
            if (endSubtitleText != null)
            {
                endSubtitleText.text = victory ? "VICTORY  •  ALL 5 WAVES & BOSS CLEARED!" : "GAME OVER";
                endSubtitleText.color = victory ? new Color(0.68f, 0.44f, 0.08f, 1f) : new Color(0.77f, 0.24f, 0.18f, 1f);
            }

            if (_mgr != null && _mgr.Player != null)
            {
                var stg = _mgr.StageQueue.CurrentStage;
                if (endStatValues != null && endStatValues.Length >= 4)
                {
                    endStatValues[0].text = _mgr.Score.ToString("N0");
                    endStatValues[1].text = _mgr.EnemiesDefeated.ToString();
                    endStatValues[2].text = "WAVE " + (stg != null ? stg.StageNumber : 1);
                    endStatValues[3].text = _mgr.TotalRunTime.ToString("0.0") + "s";
                }
                if (endTopCastsText != null)
                {
                    var ordered = _mgr.Player.Arsenal.WeaponUseStats.OrderByDescending(kv => kv.Value).Take(5);
                    var sb = new StringBuilder();
                    int n = 0;
                    foreach (var kv in ordered)
                    {
                        if (n == 3) sb.Append("\n");
                        else if (n > 0) sb.Append("   •   ");
                        string gluedName = kv.Key.Replace(" ", "\u00A0");
                        sb.Append($"<b>{gluedName}\u00A0x{kv.Value}</b>");
                        n++;
                    }
                    endTopCastsText.text = n > 0 ? sb.ToString() : "Ready for your next run!";
                }
            }
        }

        private void UpdateAnimeCutInVisuals(float t)
        {
            // anime entrance (0..0.18), tension drift (0.18..0.82), explosive exit (0.82..1.0)
            float enter = Mathf.Clamp01(t / 0.16f);
            float easeIn = 1f - Mathf.Pow(1f - enter, 3f);
            float exit = Mathf.Clamp01((t - 0.84f) / 0.16f);
            float easeOut = exit * exit;

            if (animeCutInStrip != null)
            {
                float sy = Mathf.Lerp(0.08f, 1.0f, easeIn) * Mathf.Lerp(1.0f, 0.05f, easeOut);
                animeCutInStrip.localScale = new Vector3(1.04f, sy, 1f);
            }
            if (animeCutInHeroPortrait != null)
            {
                float px = Mathf.Lerp(860f, 470f, easeIn) - (t * 62f) - easeOut * 680f;
                animeCutInHeroPortrait.anchoredPosition = new Vector2(px, 22f);
                float sc = Mathf.Lerp(1.32f, 1.08f, easeIn) + t * 0.08f;
                animeCutInHeroPortrait.localScale = Vector3.one * sc;
            }
            if (animeCutInBrushArt != null)
            {
                float bx = Mathf.Lerp(820f, 440f, easeIn) - (t * 38f) - easeOut * 640f;
                animeCutInBrushArt.anchoredPosition = new Vector2(bx, 12f);
                animeCutInBrushArt.localRotation = Quaternion.Euler(0f, 0f, -t * 140f);
            }
            if (animeCutInTitleGroup != null)
            {
                float tx = Mathf.Lerp(-920f, -260f, easeIn) + (t * 32f) - easeOut * 640f;
                animeCutInTitleGroup.anchoredPosition = new Vector2(tx, 0f);
            }
            if (animeCutInFlashOverlay != null)
            {
                // Sharp white-gold flash at initial activation AND right at climax release
                float flashA = Mathf.Max(Mathf.Clamp01(1f - t * 6.5f) * 0.55f, Mathf.Clamp01((t - 0.78f) * 4.5f) * 0.72f);
                animeCutInFlashOverlay.color = new Color(1f, 0.94f, 0.80f, flashA);
            }
        }
    }
}
