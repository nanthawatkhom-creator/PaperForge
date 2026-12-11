using UnityEngine;

namespace PaperForge.Visual3D
{
    public class GluePuddleObstacle3D : ObstacleBase3D
    {
        private void Awake()
        {
            obstacleName = "Glue Puddle";
            effectRadius = 1.7f;
        }

        public override void OnEntityStay(EntityBase entity, float dt)
        {
            if (entity != null) entity.SpeedMultiplier = 0.5f;
        }

        public override void OnEntityExit(EntityBase entity)
        {
            if (entity != null) entity.SpeedMultiplier = 1f;
        }
    }
}
