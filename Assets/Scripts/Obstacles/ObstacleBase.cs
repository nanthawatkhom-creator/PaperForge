using UnityEngine;
using PaperForge.Entities;
using PaperForge.Interfaces;

namespace PaperForge.Obstacles
{
    // base class for arena obstacles
    public abstract class ObstacleBase : MonoBehaviour, IObstacleEffect
    {
        public abstract string ObstacleName { get; }

        public virtual void OnEntityStay(EntityBase entity, float deltaTime) { }
        public virtual void OnEntityExit(EntityBase entity) { }

        private void OnTriggerStay2D(Collider2D other)
        {
            var entity = other.GetComponent<EntityBase>();
            if (entity != null && !entity.IsDead)
            {
                OnEntityStay(entity, Time.deltaTime);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var entity = other.GetComponent<EntityBase>();
            if (entity != null)
            {
                OnEntityExit(entity);
            }
        }
    }
}
