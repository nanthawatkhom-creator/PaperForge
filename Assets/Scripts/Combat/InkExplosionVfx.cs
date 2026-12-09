using UnityEngine;
using PaperForge.Core;
using PaperForge.Visuals;

namespace PaperForge.Combat
{
    // plays 4-frame ink splash then returns to pool
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator))]
    public class InkExplosionVfx : MonoBehaviour
    {
        private PaperForgeGameManager manager;
        private SpriteSheetAnimator animator;

        private void Awake()
        {
            animator = GetComponent<SpriteSheetAnimator>();
        }

        public void PlayAt(PaperForgeGameManager gameManager, Vector3 position, float scale = 1.15f)
        {
            manager = gameManager;
            transform.position = position;
            transform.localScale = Vector3.one * scale;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.inkExplosionAnimFrames, 12f, false, false);
            }
        }

        private void Update()
        {
            if (animator != null && animator.IsFinished)
            {
                manager?.ReturnExplosion(this);
            }
        }
    }
}
