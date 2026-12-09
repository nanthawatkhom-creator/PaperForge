using PaperForge.Entities;

namespace PaperForge.Interfaces
{
    // interface for pickup items (xp star, heart)
    public interface ICollectible
    {
        void Collect(SketcherPlayer player);
    }
}
