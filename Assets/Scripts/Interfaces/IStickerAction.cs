using PaperForge.Stickers;

namespace PaperForge.Interfaces
{
    // sticker contract so attacks and modifiers can share the same queue
    public interface IStickerAction
    {
        string StickerId { get; }
        string DisplayName { get; }
        string Description { get; }
        bool IsModifier { get; }

        void Apply(StickerCastContext context);
    }
}
