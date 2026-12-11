using System.Collections.Generic;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public class ProjectileBase3D : MonoBehaviour
    {
        private PaperForgeGameManager3D _manager;
        private SpriteRenderer _sr;
        private Sprite[] _animFrames;
        private Vector3 _dir;
        private float _speed;
        private int _damage;
        private int _pierceRemaining;
        private bool _isHoming;
        private float _explodeRadius;
        private bool _applyBurn;
        private bool _breaksArmor;
        private bool _isCrit;
        private bool _isEnemy;
        private float _lifetime;
        private float _animTimer;
        private Camera _cam;
        private readonly HashSet<EnemyBase3D> _hitEnemies = new HashSet<EnemyBase3D>();

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _cam = Camera.main;
        }

        public void Launch(PaperForgeGameManager3D mgr, Sprite singleSprite, Sprite[] animFrames, Material mat,
            Vector3 origin, Vector3 direction, int dmg, float speed, int pierce, int bouncesIgnored,
            bool homing, float explodeRadius, bool burn, bool isEnemy, float scale,
            bool breaksArmor = false, bool isCrit = false)
        {
            _manager = mgr;
            _animFrames = animFrames;
            _sr.sprite = (animFrames != null && animFrames.Length > 0) ? animFrames[0] : singleSprite;
            if (mat != null) _sr.sharedMaterial = mat;
            _sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            _sr.color = isCrit && !isEnemy ? new Color(1f, 0.90f, 0.42f, 1f)
                      : (burn && !isEnemy ? new Color(1f, 0.72f, 0.42f, 1f) : Color.white);

            transform.position = origin;
            transform.localScale = Vector3.one * scale;
            direction.y = 0f;
            _dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            _speed = speed;
            _damage = dmg;
            _pierceRemaining = pierce;
            _isHoming = homing;
            _explodeRadius = explodeRadius;
            _applyBurn = burn;
            _breaksArmor = breaksArmor;
            _isCrit = isCrit;
            _isEnemy = isEnemy;
            _lifetime = isEnemy ? 3.8f : 3.0f;
            _animTimer = 0f;
            _hitEnemies.Clear();
            _cam = Camera.main;
        }

        private void Update()
        {
            if (_manager == null || _manager.CurrentState != GameState.Playing) return;
            float dt = Time.deltaTime;
            _lifetime -= dt;
            if (_lifetime <= 0f) { ReturnSelf(); return; }

            if (_isHoming && !_isEnemy && _manager.TryFindNearestEnemy(transform.position, 18f, out EnemyBase3D target))
            {
                Vector3 desired = target.transform.position - transform.position;
                desired.y = 0f;
                if (desired.sqrMagnitude > 0.01f)
                    _dir = Vector3.Slerp(_dir, desired.normalized, dt * 7.6f).normalized;
            }

            float step = _speed * dt;
            // ZERO BOUNCE / RICOCHET: Impacts on walls or barricades detonate (if AoE) or terminate cleanly
            if (Physics.Raycast(transform.position, _dir, out RaycastHit wallHit, step + 0.22f) && !wallHit.collider.CompareTag("Player"))
            {
                if (_explodeRadius > 0f) TriggerExplosion();
                ReturnSelf();
                return;
            }

            Vector3 nextPos = transform.position + _dir * step;
            float maxX = PaperForgeArenaBounds.PlayableHalfX;
            float maxZ = PaperForgeArenaBounds.PlayableHalfZ;

            if (Mathf.Abs(nextPos.x) > maxX || Mathf.Abs(nextPos.z) > maxZ)
            {
                if (_explodeRadius > 0f) TriggerExplosion();
                ReturnSelf();
                return;
            }

            transform.position = nextPos;

            if (_animFrames != null && _animFrames.Length > 0)
            {
                _animTimer += dt * 12f;
                _sr.sprite = _animFrames[Mathf.FloorToInt(_animTimer) % _animFrames.Length];
            }

            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation;

            if (_isEnemy)
            {
                var p = _manager.Player;
                if (p != null && !p.IsDead)
                {
                    Vector3 d = p.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude <= 0.65f)
                    {
                        p.TakeDamage(_damage, false);
                        ReturnSelf();
                    }
                }
            }
            else
            {
                EnemyBase3D hit = _manager.FindHitEnemy(transform.position, 0.52f, _hitEnemies);
                if (hit != null)
                {
                    _hitEnemies.Add(hit);
                    if (_explodeRadius > 0f)
                    {
                        TriggerExplosion();
                        ReturnSelf();
                        return;
                    }

                    hit.TakeHit(_damage, _isCrit || _applyBurn, _breaksArmor);
                    if (_applyBurn) hit.ApplyBurn(3.5f, 7);

                    if (_pierceRemaining > 0) _pierceRemaining--;
                    else ReturnSelf();
                }
            }
        }

        private void TriggerExplosion()
        {
            _manager.SpawnInkExplosion(transform.position, _explodeRadius * 0.78f);
            _manager.DealAreaDamage(transform.position, _explodeRadius, _damage, _applyBurn, _breaksArmor);
            _manager.ShakeCamera(0.24f, 0.13f);
            _manager.Sfx?.PlayBoom();
        }

        private void ReturnSelf() => _manager?.ReturnProjectile(this);
    }
}
