using UnityEngine;

namespace PaperForge.Visual3D
{
    public class TornPaperRiftObstacle3D : ObstacleBase3D
    {
        private float _dmgTimer;

        private void Awake()
        {
            obstacleName = "Torn Paper Rift";
            effectRadius = 1.35f;
        }

        public override void OnEntityStay(EntityBase entity, float dt)
        {
            if (entity is SketcherPlayer3D player)
            {
                _dmgTimer -= dt;
                if (_dmgTimer <= 0f)
                {
                    _dmgTimer = 0.85f;
                    player.TakeDamage(8, false);
                }
            }
        }
    }
}
