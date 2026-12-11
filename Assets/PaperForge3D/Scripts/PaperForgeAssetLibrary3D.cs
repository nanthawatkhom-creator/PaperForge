using UnityEngine;

namespace PaperForge.Visual3D
{
    [CreateAssetMenu(fileName = "PaperForgeAssetLibrary3D", menuName = "PaperForge/3D Asset Library")]
    public class PaperForgeAssetLibrary3D : ScriptableObject
    {
        [Header("Hero 6-Dir Anim Set")]
        public PaperForge6DirAnimSet heroAnimSet;

        [Header("Materials")]
        public Material cutoutLitMaterial;
        public Material contactShadowMaterial;

        [Header("4-Frame Animation Strips")]
        public Sprite[] enemySpiderFrames;
        public Sprite[] enemySprinterFrames;
        public Sprite[] enemySpitterFrames;
        public Sprite[] enemyStaplerFrames;
        public Sprite[] enemyKamikazeFrames;
        public Sprite[] bossEraserFrames;
        public Sprite[] projCraneFrames;
        public Sprite[] vfxExplosionFrames;
        public Sprite[] vfxConfettiFrames;
        public Sprite[] objWaxSealFrames;

        [Header("Papercraft Weapons (Shop, Hotbar & Held 2D Cutouts)")]
        public Sprite[] weaponSprites;

        [Header("Hand-Drawn Combat VFX")]
        public Sprite vfxArmorShieldBadge;
        public Sprite vfxCritBurstBadge;
        public Texture2D vfxSumieSlashTex;
        public Texture2D vfxSketchDangerRingTex;
        public Texture2D uiAimReticleTex;
        public Sprite vfxSumieVortexCircle;
        public Sprite vfxEclipseDomainCircle;
        public Sprite vfxInkFlashRibbon;
        public Sprite vfxVermilionHankoStamp;
        public Sprite vfxSkyBrushPillar;
        public Sprite iconSkillQDashSlash;
        public Sprite iconSkillEGravitySeal;
        public Sprite iconSkillRGrandEclipse;
        public Sprite uiAnimeCutInBg;

        [Header("Static Projectiles & Pickups")]
        public Sprite projPushpinDart;
        public Sprite projScissorSlash;
        public Sprite projOrigamiCrane;
        public Sprite projInkBomb;
        public Sprite projEnemyInkDrop;
        public Sprite pickupOrigamiStar;
        public Sprite stickerDoubleStamp;
        public Sprite objGoldenWaxSeal;

        [Header("UI & Dynamic Hero Portraits")]
        public Sprite uiHeroPortrait;
        public Sprite uiHeroPortraitFierce;
        public Sprite uiHeroPortraitHurt;
        public Sprite uiBossIntroBanner;
        public Sprite uiHeartFull;
        public Sprite uiHeartEmpty;
        public Sprite uiTornPaperPanel;
        public Sprite uiStickerSlot;
        public Sprite uiPaperclipPointer;

        [Header("CC0 Background Music & Combat SFX")]
        public AudioClip bgmMenuShop;
        public AudioClip bgmBattle;
        public AudioClip bgmBoss;
        public AudioClip sfxBrushSlash;
        public AudioClip sfxBrushFinisher;
        public AudioClip sfxPushpinShot;
        public AudioClip sfxCraneLaunch;
        public AudioClip sfxMortarFire;
        public AudioClip sfxScissorSpin;
        public AudioClip sfxInkBarrage;
        public AudioClip sfxPaperStormUlt;
        public AudioClip sfxExplosion1;
        public AudioClip sfxExplosion2;
        public AudioClip sfxDash;
        public AudioClip sfxEnemyHit;
        public AudioClip sfxArmorBreak;
        public AudioClip sfxBossRoar;
    }
}
