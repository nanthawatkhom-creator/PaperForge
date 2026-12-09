using UnityEngine;
using PaperForge.Entities;

namespace PaperForge.Obstacles
{
    // void tear hazard that also acts as enemy spawn point
    public class TornPaperRiftObstacle : ObstacleBase
    {
        public override string ObstacleName => "Torn Paper Rift";
        private float damageCooldown;

        private void Update()
        {
            if (damageCooldown > 0f) damageCooldown -= Time.deltaTime;
        }

        public override void OnEntityStay(EntityBase entity, float deltaTime)
        {
            if (entity is SketcherPlayer player && !player.IsDashing && damageCooldown <= 0f)
            {
                player.TakeDamage(10);
                Vector3 pushDir = (player.transform.position - transform.position).normalized;
                if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.up;
                player.transform.position += pushDir * 0.9f;
                damageCooldown = 0.85f;
            }
        }
    }
}
