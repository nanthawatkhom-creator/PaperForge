using UnityEngine;
using PaperForge.Interfaces;
using PaperForge.Entities;
using PaperForge.Core;

namespace PaperForge.Stickers
{
    // shared cast context + base class for attack and modifier stickers
    public class StickerCastContext
    {
        public SketcherPlayer Caster;
        public PaperForgeGameManager Manager;
        public Vector3 Origin;
        public Vector2 AimDirection;
        public EnemyBase NearestEnemy;

        public int RepeatCount = 1;
        public float DamageMultiplier = 1f;
        public bool ApplyBurn = false;
        public int ExtraBounces = 0;
        public string LastModifierLabel = string.Empty;

        public bool HasActiveModifiers => RepeatCount > 1 || ApplyBurn || ExtraBounces > 0 || DamageMultiplier > 1.01f;

        public void ConsumeModifiers()
        {
            RepeatCount = 1;
            DamageMultiplier = 1f;
            ApplyBurn = false;
            ExtraBounces = 0;
            LastModifierLabel = string.Empty;
        }
    }

    public abstract class StickerBase : IStickerAction
    {
        public abstract string StickerId { get; }
        public abstract string DisplayName { get; }
        public abstract string ShortTag { get; }
        public abstract string MicroEffect { get; }
        public abstract string Description { get; }
        public abstract bool IsModifier { get; }
        public abstract Color BadgeTint { get; }

        public abstract Sprite GetIcon(AssetLibrary assets);
        public abstract void Apply(StickerCastContext context);
    }
}
