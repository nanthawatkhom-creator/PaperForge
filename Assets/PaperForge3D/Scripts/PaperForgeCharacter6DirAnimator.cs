using System;
using UnityEngine;

namespace PaperForge.Visual3D
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PaperForgeBillboard6Dir))]
    public class PaperForgeCharacter6DirAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PaperForge6DirAnimSet animSet;

        [Header("Locomotion Thresholds")]
        [SerializeField] private float walkSpeedThreshold = 0.25f;
        [SerializeField] private float runSpeedThreshold  = 6.8f;

        [Header("Attack Timing")]
        [SerializeField] private float attackHitProgress = 0.30f;

        public CharacterAnimState CurrentState { get; private set; } = CharacterAnimState.Idle;
        public bool IsAttacking => CurrentState == CharacterAnimState.Attack;
        public SpriteRenderer HeroSpriteRenderer => spriteRenderer;
        public event Action OnAttackHitFrame;

        private PaperForgeBillboard6Dir _billboard;
        private float _stateTimer;
        private int _currentCol;
        private bool _attackHitFired;

        // Lively Paper-Puppet Secondary Motion (Paper-Mario turn flip + elastic squash/stretch + dust puffs)
        private Vector3 _baseVisualScale = Vector3.one;
        private bool _baseScaleCaptured;
        private bool _lastFlipX;
        private float _turnFlipSpring = 1f;
        private float _juiceImpulse;
        private float _stepDustTimer;
        private Vector3 _lastWorldVel;

        private void Awake()
        {
            _billboard = GetComponent<PaperForgeBillboard6Dir>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                _baseVisualScale = spriteRenderer.transform.localScale;
                _baseScaleCaptured = true;
            }
        }

        public void TriggerJuiceImpulse(float strength = 0.22f)
        {
            _juiceImpulse = Mathf.Max(_juiceImpulse, strength);
        }

        public void SetLocomotionVelocity(Vector3 worldVelocity)
        {
            _lastWorldVel = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
            float speed = _lastWorldVel.magnitude;

            if (speed > walkSpeedThreshold)
                _billboard.SetFacingDirection(_lastWorldVel);

            if (CurrentState == CharacterAnimState.Attack) return;

            if (speed >= runSpeedThreshold)
                SetState(CharacterAnimState.Run);
            else if (speed >= walkSpeedThreshold)
                SetState(CharacterAnimState.Walk);
            else
                SetState(CharacterAnimState.Idle);
        }

        public void TriggerAttack(Vector3 aimWorldDirection)
        {
            if (aimWorldDirection.sqrMagnitude > 0.0001f)
                _billboard.SetFacingDirection(aimWorldDirection);

            _attackHitFired = false;
            TriggerJuiceImpulse(0.24f);
            SetState(CharacterAnimState.Attack, forceRestart: true);
        }

        public void SetState(CharacterAnimState newState, bool forceRestart = false)
        {
            if (!forceRestart && CurrentState == newState) return;
            CurrentState = newState;
            _stateTimer = 0f;
            _currentCol = 0;
            ApplyCurrentSprite();
        }

        private void LateUpdate()
        {
            if (animSet == null || spriteRenderer == null) return;
            if (!_baseScaleCaptured)
            {
                _baseVisualScale = spriteRenderer.transform.localScale;
                _baseScaleCaptured = true;
            }

            Directional4x4Clip clip = animSet.GetClip(CurrentState);
            if (clip == null || clip.fps <= 0f) return;

            int totalCols = clip.ResolvedFramesPerRow;
            float dt = Time.deltaTime;
            _stateTimer += dt;
            int rawFrame = Mathf.FloorToInt(_stateTimer * clip.fps);

            if (clip.loop)
            {
                _currentCol = rawFrame % totalCols;
            }
            else
            {
                if (rawFrame >= totalCols)
                {
                    SetState(CharacterAnimState.Idle, forceRestart: true);
                    return;
                }
                _currentCol = rawFrame;

                float progress = (float)_currentCol / Mathf.Max(1, totalCols - 1);
                if (CurrentState == CharacterAnimState.Attack && !_attackHitFired && progress >= attackHitProgress)
                {
                    _attackHitFired = true;
                    OnAttackHitFrame?.Invoke();
                }
            }

            ApplyCurrentSprite();
            ApplyPaperPuppetMotion(dt);
        }

        private void ApplyCurrentSprite()
        {
            if (animSet == null || spriteRenderer == null) return;
            Directional4x4Clip clip = animSet.GetClip(CurrentState);
            Sprite s = clip?.GetFrame(_billboard.BaseRowIndex, _currentCol);
            if (s != null)
                spriteRenderer.sprite = s;
        }

        private void ApplyPaperPuppetMotion(float dt)
        {
            if (spriteRenderer == null) return;
            float safeDt = Mathf.Max(dt, Time.unscaledDeltaTime * 0.25f);

            // 1. Gentle Paper-Card Turn Flip Spring when switching Left <-> Right (no overshoot, zero jitter)
            if (_billboard.IsFlippedX != _lastFlipX)
            {
                _lastFlipX = _billboard.IsFlippedX;
                _turnFlipSpring = 0.68f;
            }
            _turnFlipSpring = Mathf.Lerp(_turnFlipSpring, 1f, 1f - Mathf.Exp(-18f * safeDt));

            // 2. Subtle Elastic Attack/Skill Squash & Stretch Spring (NEVER modifies localRotation so billboard never jitters)
            if (_juiceImpulse > 0.001f)
                _juiceImpulse = Mathf.Lerp(_juiceImpulse, 0f, 1f - Mathf.Exp(-16f * safeDt));
            else
                _juiceImpulse = 0f;

            float sx = _turnFlipSpring * (1f + _juiceImpulse * 0.36f);
            float sy = (1f - _juiceImpulse * 0.20f);
            spriteRenderer.transform.localScale = new Vector3(_baseVisualScale.x * sx, _baseVisualScale.y * sy, _baseVisualScale.z);

            // 3. Subtle Paper Dust Footstep Puffs on Walk, and Energetic Burst Dust + Sprint Trail on Run
            if ((CurrentState == CharacterAnimState.Walk || CurrentState == CharacterAnimState.Run) && dt > 0f)
            {
                _stepDustTimer -= dt;
                if (_stepDustTimer <= 0f)
                {
                    bool running = CurrentState == CharacterAnimState.Run;
                    _stepDustTimer = running ? 0.11f : 0.36f;
                    PaperDustPuff3D.Spawn(transform.position + new Vector3(UnityEngine.Random.Range(-0.16f, 0.16f), 0.06f, UnityEngine.Random.Range(-0.16f, 0.16f)),
                        running ? 0.36f : 0.18f);
                    if (running)
                    {
                        // Subtle light ink sprint afterimage whisper so holding Shift feels fast & anime
                        InkAfterimageGhost3D.Spawn(spriteRenderer, new Color(0.24f, 0.20f, 0.18f, 0.24f), 0.15f);
                    }
                }
            }
        }
    }
}
