using UnityEngine;
using PaperForge.Core;
using PaperForge.Visuals;

namespace PaperForge.Stickers
{
    // attack sticker subclasses (pushpin, scissor, homing crane, ink bomb)
    public class PushpinDartSticker : StickerBase
    {
        public override string StickerId => "pushpin_dart";
        public override string DisplayName => "Pushpin Dart";
        public override string ShortTag => "PIN";
        public override string MicroEffect => "16 DMG";
        public override string Description => "16 DMG | Fast dart shot";
        public override bool IsModifier => false;
        public override Color BadgeTint => new Color(0.84f, 0.65f, 0.25f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.pushpinSprite;

        public override void Apply(StickerCastContext ctx)
        {
            int shots = Mathf.Clamp(ctx.RepeatCount, 1, 6);
            int damage = Mathf.RoundToInt(16 * ctx.DamageMultiplier);

            for (int i = 0; i < shots; i++)
            {
                float spread = (shots > 1) ? ((i - (shots - 1) * 0.5f) * 10f) : 0f;
                Vector2 dir = Quaternion.Euler(0, 0, spread) * ctx.AimDirection;
                ctx.Manager.SpawnPlayerProjectile(
                    ctx.Origin, dir, 13.5f, damage,
                    ctx.Manager.Assets.pushpinSprite, null,
                    pierceCount: 0, bounceCount: ctx.ExtraBounces,
                    homing: false, explodeRadius: 0f, applyBurn: ctx.ApplyBurn, scale: 0.52f);
            }

            ProceduralSfx.Instance?.PlayDart();
            ctx.ConsumeModifiers();
        }
    }

    public class ScissorSlashSticker : StickerBase
    {
        public override string StickerId => "scissor_slash";
        public override string DisplayName => "Scissor Slash";
        public override string ShortTag => "SNIP";
        public override string MicroEffect => "PIERCE";
        public override string Description => "20 DMG | Pierces 3 foes";
        public override bool IsModifier => false;
        public override Color BadgeTint => new Color(0.45f, 0.54f, 0.62f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.scissorSprite;

        public override void Apply(StickerCastContext ctx)
        {
            int shots = Mathf.Clamp(ctx.RepeatCount, 1, 5);
            int damage = Mathf.RoundToInt(20 * ctx.DamageMultiplier);

            for (int i = 0; i < shots; i++)
            {
                float spread = (shots > 1) ? ((i - (shots - 1) * 0.5f) * 18f) : 0f;
                Vector2 dir = Quaternion.Euler(0, 0, spread) * ctx.AimDirection;
                ctx.Manager.SpawnPlayerProjectile(
                    ctx.Origin, dir, 10.5f, damage,
                    ctx.Manager.Assets.scissorSprite, null,
                    pierceCount: 3, bounceCount: ctx.ExtraBounces,
                    homing: false, explodeRadius: 0f, applyBurn: ctx.ApplyBurn, scale: 0.72f, spinSpeed: 540f);
            }

            ProceduralSfx.Instance?.PlayScissor();
            ctx.ConsumeModifiers();
        }
    }

    public class OrigamiCraneSticker : StickerBase
    {
        public override string StickerId => "origami_crane";
        public override string DisplayName => "Origami Crane";
        public override string ShortTag => "CRANE";
        public override string MicroEffect => "HOMING";
        public override string Description => "18 DMG | Homing crane";
        public override bool IsModifier => false;
        public override Color BadgeTint => new Color(0.86f, 0.28f, 0.24f);

        public override Sprite GetIcon(AssetLibrary assets) =>
            (assets.craneAnimFrames != null && assets.craneAnimFrames.Length > 0)
                ? assets.craneAnimFrames[0]
                : assets.pushpinSprite;

        public override void Apply(StickerCastContext ctx)
        {
            int shots = Mathf.Clamp(ctx.RepeatCount, 1, 6);
            int damage = Mathf.RoundToInt(18 * ctx.DamageMultiplier);

            for (int i = 0; i < shots; i++)
            {
                float spread = (shots > 1) ? ((i - (shots - 1) * 0.5f) * 28f) : Random.Range(-15f, 15f);
                Vector2 dir = Quaternion.Euler(0, 0, spread) * ctx.AimDirection;
                ctx.Manager.SpawnPlayerProjectile(
                    ctx.Origin, dir, 9.2f, damage,
                    GetIcon(ctx.Manager.Assets), ctx.Manager.Assets.craneAnimFrames,
                    pierceCount: 0, bounceCount: ctx.ExtraBounces,
                    homing: true, explodeRadius: 0f, applyBurn: ctx.ApplyBurn, scale: 0.62f);
            }

            ProceduralSfx.Instance?.PlayCrane();
            ctx.ConsumeModifiers();
        }
    }

    public class InkBombSticker : StickerBase
    {
        public override string StickerId => "ink_bomb";
        public override string DisplayName => "Ink Bomb";
        public override string ShortTag => "BOMB";
        public override string MicroEffect => "AoE 26";
        public override string Description => "26 DMG | Ink splash AoE";
        public override bool IsModifier => false;
        public override Color BadgeTint => new Color(0.22f, 0.24f, 0.34f);

        public override Sprite GetIcon(AssetLibrary assets) => assets.inkBombSprite;

        public override void Apply(StickerCastContext ctx)
        {
            int shots = Mathf.Clamp(ctx.RepeatCount, 1, 4);
            int damage = Mathf.RoundToInt(26 * ctx.DamageMultiplier);

            for (int i = 0; i < shots; i++)
            {
                float spread = (shots > 1) ? ((i - (shots - 1) * 0.5f) * 22f) : 0f;
                Vector2 dir = Quaternion.Euler(0, 0, spread) * ctx.AimDirection;
                ctx.Manager.SpawnPlayerProjectile(
                    ctx.Origin, dir, 8.2f, damage,
                    ctx.Manager.Assets.inkBombSprite, null,
                    pierceCount: 0, bounceCount: ctx.ExtraBounces,
                    homing: false, explodeRadius: 2.35f, applyBurn: ctx.ApplyBurn, scale: 0.65f, spinSpeed: 320f);
            }

            ProceduralSfx.Instance?.PlayStampMod();
            ctx.ConsumeModifiers();
        }
    }
}
