using PaperForge.Entities;

namespace PaperForge.Interfaces
{
    // arena obstacle effect contract
    public interface IObstacleEffect
    {
        string ObstacleName { get; }
        void OnEntityStay(EntityBase entity, float deltaTime);
        void OnEntityExit(EntityBase entity);
    }
}
