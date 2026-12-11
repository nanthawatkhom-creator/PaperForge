using UnityEngine;

namespace PaperForge.Visual3D
{
    public abstract class ObstacleBase3D : MonoBehaviour, IObstacleEffect
    {
        [SerializeField] protected string obstacleName = "Obstacle";
        [SerializeField] protected float effectRadius = 1.65f;
        public string ObstacleName => obstacleName;
        public float EffectRadius => effectRadius;

        public virtual void OnEntityStay(EntityBase entity, float dt) { }
        public virtual void OnEntityExit(EntityBase entity) { }
    }
}
