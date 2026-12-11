using UnityEngine;

namespace PaperForge.Visual3D
{
    public class InkSpiderEnemy3D : EnemyBase3D
    {
        private float _weaveOffset;
        private bool _isCrimsonSprinter;
        private float _moveSpeed = 4.2f;
        private Sprite[] _defaultSpiderFrames;

        public void ConfigureSprinter(bool sprinter, Sprite[] sprinterFrames = null)
        {
            if (_defaultSpiderFrames == null && animFrames != null) _defaultSpiderFrames = animFrames;
            _isCrimsonSprinter = sprinter;
            if (sprinter && sprinterFrames != null && sprinterFrames.Length > 0)
                animFrames = sprinterFrames;
            else if (!sprinter && _defaultSpiderFrames != null && _defaultSpiderFrames.Length > 0)
                animFrames = _defaultSpiderFrames;
        }

        public override void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            int wv = mgr != null && mgr.StageQueue.CurrentStage != null ? mgr.StageQueue.CurrentStage.StageNumber : 1;
            if (_isCrimsonSprinter)
            {
                maxHP = 40 + (wv - 1) * 14;
                contactDamage = 16;
                scoreValue = 35;
                xpDrop = 7;
                hitRadius = 0.64f;
                animFps = 14f;
                _moveSpeed = 6.25f + (wv - 1) * 0.25f;
                transform.localScale = Vector3.one * 0.98f;
            }
            else
            {
                maxHP = 58 + (wv - 1) * 20;
                contactDamage = 15;
                scoreValue = 25;
                xpDrop = 5;
                hitRadius = 0.70f;
                animFps = 11f;
                _moveSpeed = 4.55f + (wv - 1) * 0.20f;
                transform.localScale = Vector3.one;
            }
            IsArmored = false;
            _weaveOffset = Random.Range(0f, 6.28f);
            base.SpawnActivate(mgr, player, pos);
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector3 toPlayer = playerTarget.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) return;

            Vector3 fwd = toPlayer.normalized;
            Vector3 perp = new Vector3(-fwd.z, 0f, fwd.x);
            float weaveAmp = _isCrimsonSprinter ? 0.34f : 0.68f;
            float weave = Mathf.Sin(Time.time * (_isCrimsonSprinter ? 8.5f : 5.5f) + _weaveOffset) * weaveAmp;
            MoveToward(fwd + perp * weave, _moveSpeed, dt);
        }
    }
}
