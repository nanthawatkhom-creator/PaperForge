using UnityEngine;

namespace PaperForge.Visual3D
{
    public class StaplerBruteEnemy3D : EnemyBase3D
    {
        private float _stateTimer;
        private int _phase; // 0 = stalk, 1 = telegraph, 2 = dash
        private Vector3 _dashDir;

        public override void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            int stg = mgr != null && mgr.StageQueue.CurrentStage != null ? mgr.StageQueue.CurrentStage.StageNumber : 1;
            maxHP = 185 + (stg - 1) * 48;
            contactDamage = 26;
            scoreValue = 75;
            xpDrop = 14;
            hitRadius = 0.90f;
            animFps = 7.5f;
            IsArmored = true;
            _phase = 0;
            _stateTimer = 1.15f;
            base.SpawnActivate(mgr, player, pos);
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector3 toPlayer = playerTarget.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 fwd = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : Vector3.forward;

            _stateTimer -= dt;
            if (_phase == 0)
            {
                MoveToward(fwd, 2.55f, dt);
                if (IsArmored && visualRenderer != null)
                    visualRenderer.color = new Color(0.86f, 0.90f, 0.96f, 1f); // Subtle metallic armor sheen
                if (_stateTimer <= 0f && toPlayer.magnitude < 11f)
                {
                    _phase = 1;
                    _stateTimer = 0.46f;
                    _dashDir = fwd;
                }
            }
            else if (_phase == 1)
            {
                if (visualRenderer != null) visualRenderer.color = new Color(1f, 0.36f, 0.30f, 1f);
                if (billboard != null) billboard.SetFacingDirection(_dashDir);
                if (_stateTimer <= 0f)
                {
                    _phase = 2;
                    _stateTimer = 0.48f;
                    manager?.Sfx?.PlayDash();
                }
            }
            else
            {
                MoveToward(_dashDir, 12.6f, dt);
                if (_stateTimer <= 0f)
                {
                    _phase = 0;
                    _stateTimer = 1.65f;
                }
            }
        }
    }
}
