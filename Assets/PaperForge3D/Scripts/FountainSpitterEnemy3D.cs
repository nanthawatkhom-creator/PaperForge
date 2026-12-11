using UnityEngine;

namespace PaperForge.Visual3D
{
    public class FountainSpitterEnemy3D : EnemyBase3D
    {
        private float _shootTimer;
        private int _stageNum = 1;

        public override void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            _stageNum = mgr != null && mgr.StageQueue.CurrentStage != null ? mgr.StageQueue.CurrentStage.StageNumber : 1;
            maxHP = 88 + (_stageNum - 1) * 24;
            contactDamage = 14;
            scoreValue = 45;
            xpDrop = 9;
            hitRadius = 0.78f;
            animFps = 7.5f;
            IsArmored = false;
            _shootTimer = Random.Range(0.75f, 1.45f);
            base.SpawnActivate(mgr, player, pos);
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector3 toPlayer = playerTarget.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist < 0.01f) return;

            Vector3 fwd = toPlayer / dist;
            if (dist > 7.2f) MoveToward(fwd, 2.75f, dt);
            else if (dist < 4.4f) MoveToward(-fwd, 2.25f, dt);
            else if (billboard != null) billboard.SetFacingDirection(fwd);

            _shootTimer -= dt;
            if (_shootTimer <= 0f)
            {
                _shootTimer = _stageNum >= 3 ? 1.85f : 2.15f;
                Vector3 origin = transform.position + Vector3.up * 0.75f;
                if (_stageNum >= 2)
                {
                    // 3-Way Spread Fan in Stage 2+ forces active dodging / cover behind rulers
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 d = Quaternion.Euler(0f, i * 18f, 0f) * fwd;
                        manager.SpawnEnemyProjectile(origin, d, 13, 8.6f);
                    }
                }
                else
                {
                    manager.SpawnEnemyProjectile(origin, fwd, 12, 8.2f);
                }
            }
        }
    }
}
