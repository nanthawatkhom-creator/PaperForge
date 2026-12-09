using UnityEngine;
using PaperForge.Core;
using PaperForge.Visuals;

namespace PaperForge.Stickers
{
    // modifier stickers that buff the next attack in the queue
    public class DoubleStampModifier : StickerBase
    {
        public override string StickerId => "mod_double_stamp";
        public override string DisplayName => "x2 Double Stamp";
        public override string ShortTag => "x2 MOD";
        public override string MicroEffect => "NEXT x2";
        public override string Description => "NEXT attack x2 (+15% DMG)";
        public override bool IsModifier => true;
        public override Color BadgeTint => new Color(0.76f, 0.18f, 0.18f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.doubleStampSprite;

        public override void Apply(StickerCastContext ctx)
        {
            ctx.RepeatCount = Mathf.Min(ctx.RepeatCount * 2, 6);
            ctx.DamageMultiplier *= 1.15f;
            ctx.LastModifierLabel = string.IsNullOrEmpty(ctx.LastModifierLabel) ? "x2 STAMP" : ctx.LastModifierLabel + "+x2";
            ctx.Manager.SpawnFloatingText(ctx.Origin + Vector3.up * 0.85f, "x2 STAMP!", new Color(0.85f, 0.18f, 0.15f));
            ProceduralSfx.Instance?.PlayStampMod();
        }
    }

    public class EmberWaxModifier : StickerBase
    {
        public override string StickerId => "mod_ember_wax";
        public override string DisplayName => "Ember Wax";
        public override string ShortTag => "BURN";
        public override string MicroEffect => "+BURN";
        public override string Description => "NEXT attack +Burn (+35% DMG)";
        public override bool IsModifier => true;
        public override Color BadgeTint => new Color(0.92f, 0.44f, 0.12f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.waxSealStaticSprite;

        public override void Apply(StickerCastContext ctx)
        {
            ctx.ApplyBurn = true;
            ctx.DamageMultiplier *= 1.35f;
            ctx.LastModifierLabel = string.IsNullOrEmpty(ctx.LastModifierLabel) ? "EMBER" : ctx.LastModifierLabel + "+EMBER";
            ctx.Manager.SpawnFloatingText(ctx.Origin + Vector3.up * 0.85f, "EMBER WAX!", new Color(0.95f, 0.42f, 0.10f));
            ProceduralSfx.Instance?.PlayStampMod();
        }
    }

    public class BounceClipModifier : StickerBase
    {
        public override string StickerId => "mod_bounce_clip";
        public override string DisplayName => "Paperclip Bounce";
        public override string ShortTag => "RICOCHET";
        public override string MicroEffect => "+2 HIT";
        public override string Description => "NEXT attack +2 Ricochets";
        public override bool IsModifier => true;
        public override Color BadgeTint => new Color(0.24f, 0.56f, 0.62f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.paperclipPointerSprite;

        public override void Apply(StickerCastContext ctx)
        {
            ctx.ExtraBounces += 2;
            ctx.DamageMultiplier *= 1.10f;
            ctx.LastModifierLabel = string.IsNullOrEmpty(ctx.LastModifierLabel) ? "BOUNCE" : ctx.LastModifierLabel + "+BOUNCE";
            ctx.Manager.SpawnFloatingText(ctx.Origin + Vector3.up * 0.85f, "RICOCHET!", new Color(0.18f, 0.55f, 0.62f));
            ProceduralSfx.Instance?.PlayStampMod();
        }
    }
}
