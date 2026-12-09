using PaperForge.Entities;

namespace PaperForge.Obstacles
{
    // slows down player/enemies walking on it unless dashing
    public class GluePuddleObstacle : ObstacleBase
    {
        public override string ObstacleName => "Spilled Glue Puddle";

        public override void OnEntityStay(EntityBase entity, float deltaTime)
        {
            if (entity is SketcherPlayer player && player.IsDashing)
            {
                entity.SetSpeedMultiplier(1f);
                return;
            }
            entity.SetSpeedMultiplier(0.50f);
        }

        public override void OnEntityExit(EntityBase entity)
        {
            entity.SetSpeedMultiplier(1f);
        }
    }
}
