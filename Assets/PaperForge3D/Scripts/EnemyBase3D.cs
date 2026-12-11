using UnityEngine;

namespace PaperForge.Visual3D
{
    public abstract class EnemyBase3D : EntityBase
    {
        protected PaperForgeGameManager3D manager;
        protected SketcherPlayer3D playerTarget;
        protected PaperForgeBillboard6Dir billboard;
        protected Sprite[] animFrames;
        protected float animFps = 7f;
        protected int contactDamage = 12;
        protected int scoreValue = 25;
        protected int xpDrop = 16;
        protected float hitRadius = 0.72f;

        private float _animTimer;
        private float _contactCooldown;
        private Transform _hpBarFill;
        private Vector3 _hpBarBaseScale;
        private SpriteRenderer _armorBadgeSr;

        public float HitRadius => hitRadius;
        public virtual bool IsBoss => false;
        public bool IsArmored { get; protected set; } = false;

        public void ApplyKnockback(Vector3 impulse)
        {
            if (IsDead) return;
            float resist = IsBoss ? 0.14f : (IsArmored ? 0.45f : 1.0f);
            impulse.y = 0f;
            Vector3 next = PaperForgeArenaBounds.ClampInside(transform.position + impulse * resist, 0.8f);
            next.y = 0f;
            transform.position = next;
        }

        public void TakeHit(int amount, bool isCrit, bool breaksArmor)
        {
            if (IsDead || amount <= 0) return;
            if (IsArmored)
            {
                if (breaksArmor)
                {
                    IsArmored = false;
                    UpdateArmorBadgeVisual();
                    int bonusDmg = Mathf.RoundToInt(amount * 1.25f);
                    manager?.SpawnPopup(transform.position + Vector3.up * 2.05f, $"BREAK {bonusDmg}!", new Color(1f, 0.96f, 0.80f), 5.4f, true);
                    manager?.SpawnConfettiBurst(transform.position + Vector3.up * 1.1f, 1.45f);
                    manager?.ShakeCamera(0.18f, 0.12f);
                    manager?.Sfx?.PlayArmorBreak();
                    TakeDamage(bonusDmg, false); // Already displayed comic break popup
                    return;
                }
                else
                {
                    int reduced = Mathf.Max(3, Mathf.RoundToInt(amount * 0.45f));
                    manager?.SpawnPopup(transform.position + Vector3.up * 1.85f, reduced.ToString(), new Color(0.68f, 0.76f, 0.86f), 4.0f, false);
                    currentHP = Mathf.Max(0, currentHP - reduced);
                    UpdateMiniHPBar();
                    if (currentHP <= 0) OnDeath();
                    return;
                }
            }
            TakeDamage(amount, isCrit);
        }

        private static Mesh _sharedQuadMesh;
        private static Material _sharedHpBarMat;

        private static Mesh GetSharedQuadMesh()
        {
            if (_sharedQuadMesh != null) return _sharedQuadMesh;
            var m = new Mesh { name = "EnemySharedQuad" };
            m.vertices = new[] {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f), new Vector3(0.5f,  0.5f, 0f)
            };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals();
            _sharedQuadMesh = m;
            return _sharedQuadMesh;
        }

        private static GameObject CreateCleanQuad(string objName, Material mat, Color? tintColor = null)
        {
            GameObject go = new GameObject(objName);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetSharedQuadMesh();
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null)
            {
                mr.sharedMaterial = mat;
            }
            else
            {
                if (_sharedHpBarMat == null)
                {
                    Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    _sharedHpBarMat = new Material(sh);
                }
                Material inst = new Material(_sharedHpBarMat);
                if (tintColor.HasValue) inst.color = tintColor.Value;
                mr.sharedMaterial = inst;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public void SetupVisuals(Sprite[] frames, Material cutoutMat, Material shadowMat, float visualScale, float shadowScale)
        {
            animFrames = frames;
            billboard = GetComponent<PaperForgeBillboard6Dir>();
            if (billboard == null) billboard = gameObject.AddComponent<PaperForgeBillboard6Dir>();

            Transform visT = transform.Find("Visual_PaperCutout");
            if (visT == null)
            {
                GameObject vis = new GameObject("Visual_PaperCutout");
                vis.transform.SetParent(transform, false);
                vis.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                visT = vis.transform;
            }
            visT.localScale = Vector3.one * visualScale;

            visualRenderer = visT.GetComponent<SpriteRenderer>();
            if (visualRenderer == null) visualRenderer = visT.gameObject.AddComponent<SpriteRenderer>();
            if (frames != null && frames.Length > 0) visualRenderer.sprite = frames[0];
            if (cutoutMat != null) visualRenderer.sharedMaterial = cutoutMat;
            visualRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            visualRenderer.receiveShadows = true;

            if (transform.Find("ContactShadow") == null && shadowMat != null)
            {
                GameObject sh = CreateCleanQuad("ContactShadow", shadowMat);
                sh.transform.SetParent(transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.016f, 0f);
                sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                sh.transform.localScale = new Vector3(shadowScale, shadowScale * 0.62f, 1f);
            }

            if (!IsBoss && transform.Find("MiniHPBar") == null)
            {
                GameObject bar = new GameObject("MiniHPBar");
                bar.transform.SetParent(visT, false);
                bar.transform.localPosition = new Vector3(0f, 1.55f, 0f);

                GameObject bg = CreateCleanQuad("BG", null, new Color(0.18f, 0.14f, 0.12f, 0.9f));
                bg.transform.SetParent(bar.transform, false);
                bg.transform.localScale = new Vector3(0.95f, 0.13f, 1f);

                GameObject fill = CreateCleanQuad("Fill", null, new Color(0.86f, 0.24f, 0.20f, 1f));
                fill.transform.SetParent(bar.transform, false);
                fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                fill.transform.localScale = new Vector3(0.88f, 0.08f, 1f);
                _hpBarFill = fill.transform;
                _hpBarBaseScale = fill.transform.localScale;
            }
        }

        public virtual void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            manager = mgr;
            playerTarget = player;
            transform.position = PaperForgeArenaBounds.ClampInside(new Vector3(pos.x, 0f, pos.z), 1.0f);
            _animTimer = Random.Range(0f, 1f);
            _contactCooldown = 0.25f;
            ResetHealth(maxHP);
            UpdateMiniHPBar();
            EnsureArmorBadge();
            UpdateArmorBadgeVisual();
        }

        private void EnsureArmorBadge()
        {
            if (_armorBadgeSr != null || manager == null || manager.Assets == null || manager.Assets.vfxArmorShieldBadge == null) return;
            Transform visT = transform.Find("Visual_PaperCutout");
            if (visT == null) return;
            GameObject go = new GameObject("ArmorShieldBadge");
            go.transform.SetParent(visT, false);
            go.transform.localPosition = new Vector3(-0.68f, IsBoss ? 2.1f : 1.56f, -0.02f);
            go.transform.localScale = Vector3.one * (IsBoss ? 0.55f : 0.42f);
            _armorBadgeSr = go.AddComponent<SpriteRenderer>();
            _armorBadgeSr.sprite = manager.Assets.vfxArmorShieldBadge;
            _armorBadgeSr.sortingOrder = 20;
        }

        private void UpdateArmorBadgeVisual()
        {
            if (_armorBadgeSr != null) _armorBadgeSr.gameObject.SetActive(IsArmored && !IsDead);
        }

        private void Update()
        {
            if (manager == null || manager.CurrentState != GameState.Playing || IsDead) return;
            float dt = Time.deltaTime;
            TickEntityStatus(dt);

            if (_contactCooldown > 0f) _contactCooldown -= dt;

            if (animFrames != null && animFrames.Length > 0 && visualRenderer != null)
            {
                _animTimer += dt * animFps;
                visualRenderer.sprite = animFrames[Mathf.FloorToInt(_animTimer) % animFrames.Length];
            }

            if (playerTarget != null && !playerTarget.IsDead)
            {
                ExecuteBehavior(dt);

                Vector3 delta = playerTarget.transform.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude <= hitRadius + 0.35f && _contactCooldown <= 0f)
                {
                    _contactCooldown = 0.85f;
                    playerTarget.TakeDamage(contactDamage, false);
                }
            }

            Vector3 p = PaperForgeArenaBounds.ClampInside(transform.position, 0.7f);
            p.y = 0f;
            transform.position = p;
        }

        protected void MoveToward(Vector3 dir, float speed, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();

            // Smoothly steer around solid 3D obstacles (ruler barricades, inkwell fountain, crates)
            Vector3 probe = transform.position + Vector3.up * 0.45f;
            float distStep = speed * speedMultiplier * dt;
            if (Physics.Raycast(probe, dir, out RaycastHit hit, hitRadius + 0.45f) && !hit.collider.CompareTag("Player"))
            {
                Vector3 slide = Vector3.Cross(Vector3.up, hit.normal).normalized;
                if (Vector3.Dot(slide, dir) < 0f) slide = -slide;
                dir = (dir * 0.3f + slide * 0.9f).normalized;
            }

            transform.position += dir * distStep;
            if (billboard != null) billboard.SetFacingDirection(dir);
        }

        protected override void OnDamagedFeedback(int amount, bool isCrit)
        {
            UpdateMiniHPBar();
            manager?.SpawnPopup(
                transform.position + Vector3.up * (IsBoss ? 2.65f : 1.58f),
                isCrit ? $"{amount}!" : amount.ToString(),
                isCrit ? new Color(1f, 0.96f, 0.82f) : new Color(1f, 0.97f, 0.89f),
                isCrit ? 5.6f : 4.5f,
                isCrit);
            manager?.Sfx?.PlayHit();
        }

        private void UpdateMiniHPBar()
        {
            if (_hpBarFill == null) return;
            float ratio = Mathf.Clamp01(currentHP / (float)Mathf.Max(1, maxHP));
            _hpBarFill.localScale = new Vector3(_hpBarBaseScale.x * ratio, _hpBarBaseScale.y, 1f);
            _hpBarFill.localPosition = new Vector3(-(_hpBarBaseScale.x * (1f - ratio)) * 0.5f, 0f, -0.01f);
        }

        protected abstract void ExecuteBehavior(float dt);

        protected override void OnDeath()
        {
            manager?.OnEnemyDefeated(this, scoreValue, xpDrop);
        }
    }
}
