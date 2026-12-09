using UnityEngine;

namespace PaperForge.Core
{
    // holds sprite and font references assigned by setup script
    public class AssetLibrary : MonoBehaviour
    {
        [Header("4-Frame Animation Sprite Arrays")]
        public Sprite[] heroAnimFrames;
        public Sprite[] craneAnimFrames;
        public Sprite[] spiderAnimFrames;
        public Sprite[] spitterAnimFrames;
        public Sprite[] staplerAnimFrames;
        public Sprite[] bossEraserAnimFrames;
        public Sprite[] inkExplosionAnimFrames;
        public Sprite[] waxSealAnimFrames;

        [Header("Static Projectiles & Stickers")]
        public Sprite pushpinSprite;
        public Sprite scissorSprite;
        public Sprite inkBombSprite;
        public Sprite doubleStampSprite;
        public Sprite enemyInkDropSprite;

        [Header("Obstacles & Pickups")]
        public Sprite gluePuddleSprite;
        public Sprite rulerBarrierSprite;
        public Sprite tornPaperRiftSprite;
        public Sprite origamiStarSprite;
        public Sprite waxSealStaticSprite;

        [Header("Environment & UI")]
        public Sprite sketchbookFloorSprite;
        public Sprite tornPaperPanelSprite;
        public Sprite stickerSlotSprite;
        public Sprite paperclipPointerSprite;
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public Sprite heroPortraitSprite;
        public Sprite bossPortraitSprite;

        [Header("Hand-Painted UI Art Kit")]
        public Sprite parchmentBoardSprite;
        public Sprite logoPaperforgeSprite;
        public Sprite btnCrimsonSprite;
        public Sprite btnGoldSprite;
        public Sprite ribbonTealSprite;
        public Sprite cardNotchedSprite;
        public Sprite kraftTapeSprite;
        public Sprite comboArrowSprite;

        [Header("Reference-Matched HUD & World VFX")]
        public Sprite sealAuraRingSprite;
        public Sprite heroFootRingSprite;
        public Sprite groundShadowSprite;
        public Sprite hudProfileCardSprite;
        public Sprite topGoalBannerSprite;
        public Sprite stickerDockSprite;
        public Sprite btnDashCircleSprite;
        public Sprite darkPillBadgeSprite;
        public Sprite btnPauseIconSprite;
        public Sprite iconWarningSprite;
        public Sprite iconClockSprite;
        public Sprite heroCloseupPortraitSprite;
        public Sprite circleMaskSprite;
        public Sprite btnDashBaseSprite;
        public Sprite btnDashRingFillSprite;
        public Sprite joystickBgSprite;
        public Sprite joystickKnobSprite;
        public Sprite btnSoundOnSprite;
        public Sprite btnSoundOffSprite;
        public Sprite btnOopGearSprite;
        public Sprite wrapComboBadgeSprite;

        [Header("Storybook Typography")]
        public Font storybookFont;
        public Font storybookBoldFont;
    }
}
