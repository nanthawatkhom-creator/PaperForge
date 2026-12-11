using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaperForge.Visual3D
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PaperForgeBillboard6Dir))]
    [RequireComponent(typeof(PaperForgeCharacter6DirAnimator))]
    public class SketcherPlayer3D : EntityBase
    {
        [Header("Movement & Dash")]
        [SerializeField] private float walkSpeed = 5.6f;
        [SerializeField] private float runSpeed = 8.4f;
        [SerializeField] private float dashSpeed = 18.8f;
        [SerializeField] private float dashDuration = 0.20f;
        [SerializeField] private float dashCooldown = 1.00f;
        [SerializeField] private float gravity = -26f;
        [SerializeField] private Transform visualRoot;

        public PlayerArsenal Arsenal { get; } = new PlayerArsenal();

        public float DashReadyRatio => Mathf.Clamp01(1f - (_dashCooldownTimer / Mathf.Max(0.01f, dashCooldown)));
        public float OverclockTimer { get; private set; } = 0f;
        public bool IsOverclocked => OverclockTimer > 0f;

        // 3 active skills
        // [Q] Ink Flash Slash (Anime Iaijutsu Dash-Cut)
        public float SkillQCooldownMax => Mathf.Max(2.8f, 5.2f - (Arsenal.SkillQLevel - 1) * 0.50f);
        public float SkillQRemaining { get; private set; } = 0f;
        public float SkillQReadyRatio => Mathf.Clamp01(1f - (SkillQRemaining / Mathf.Max(0.01f, SkillQCooldownMax)));

        // [E] Sumi-e Gravity Seal (Cursor Ink Vortex Pull + Giant Sky Stamp)
        public float SkillECooldownMax => Mathf.Max(4.0f, 6.8f - (Arsenal.SkillELevel - 1) * 0.58f);
        public float SkillERemaining { get; private set; } = 0f;
        public float SkillEReadyRatio => Mathf.Clamp01(1f - (SkillERemaining / Mathf.Max(0.01f, SkillECooldownMax)));

        // [R] Grand Ink Eclipse (Anime Cut-In + Arena Domain + Sky Brush Pillars)
        public float UltimateCharge { get; private set; } = 0f;
        public float UltimateRatio => Mathf.Clamp01(UltimateCharge / 100f);
        public bool IsUltimateReady => UltimateCharge >= 100f;

        private CharacterController _cc;
        private PaperForgeBillboard6Dir _billboard;
        private PaperForgeCharacter6DirAnimator _animator;
        private PaperForgeGameManager3D _manager;
        private Camera _cam;

        private float _verticalVel;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _afterimageTimer;
        private Vector3 _dashDir;
        private float _invulnTimer;
        private float _attackCooldownTimer;
        private int _meleeComboStep;
        private Vector3 _visualBaseLocalPos;
        private Transform _aimReticleTf;

        public void Initialize(PaperForgeGameManager3D manager, Transform visRoot, SpriteRenderer sr)
        {
            _manager = manager;
            visualRoot = visRoot;
            visualRenderer = sr;
            if (visualRoot != null) _visualBaseLocalPos = visualRoot.localPosition;
            EnsureAimReticle();
        }

        private void EnsureAimReticle()
        {
            if (_aimReticleTf == null && _manager != null && _manager.Assets != null && _manager.Assets.uiAimReticleTex != null)
            {
                GameObject rGo = new GameObject("Ground_AimReticle");
                rGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                rGo.transform.localScale = Vector3.one * 1.15f;
                var sr = rGo.AddComponent<SpriteRenderer>();
                Texture2D t = _manager.Assets.uiAimReticleTex;
                sr.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
                sr.color = new Color(1f, 1f, 1f, 0.92f);
                sr.sortingOrder = 8;
                _aimReticleTf = rGo.transform;
                rGo.SetActive(false);
            }
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _billboard = GetComponent<PaperForgeBillboard6Dir>();
            _animator = GetComponent<PaperForgeCharacter6DirAnimator>();
            visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualRoot == null && visualRenderer != null) visualRoot = visualRenderer.transform;
            if (visualRoot != null) _visualBaseLocalPos = visualRoot.localPosition;
            _cam = Camera.main;
        }

        public void ResetForNewRun(Vector3 spawnPos)
        {
            _cc.enabled = false;
            transform.position = PaperForgeArenaBounds.ClampInside(spawnPos, 0.8f);
            _cc.enabled = true;

            ResetHealth(100);
            Arsenal.ResetForNewRun();
            OverclockTimer = 0f;
            UltimateCharge = 0f;
            SkillQRemaining = 0f;
            SkillERemaining = 0f;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            _attackCooldownTimer = 0f;
            _meleeComboStep = 0;
            _invulnTimer = 0.6f;
            _verticalVel = 0f;

            _animator.SetState(CharacterAnimState.Idle, true);
        }

        public Vector3 GetCastOrigin(Vector3 aimDir) => transform.position + Vector3.up * 0.82f + aimDir.normalized * 0.65f;

        public void AddStars(int amount)
        {
            if (amount <= 0) return;
            Arsenal.AddStars(amount);
            _manager?.SpawnPopup(transform.position + Vector3.up * 1.85f, $"+{amount} STARS", new Color(1f, 0.86f, 0.26f), 4.8f);
        }

        public void AddUltimateCharge(float amount)
        {
            bool wasReady = IsUltimateReady;
            UltimateCharge = Mathf.Clamp(UltimateCharge + amount, 0f, 100f);
            if (!wasReady && IsUltimateReady)
            {
                _manager?.SpawnPopup(transform.position + Vector3.up * 2.35f, "GRAND INK ECLIPSE [R] READY!", new Color(1f, 0.80f, 0.22f), 6.6f, true);
                _manager?.Sfx?.PlayLevel();
            }
        }

        public void UpgradeMaxHpAndHeal(int bonusMaxHp, int healAmt)
        {
            maxHP += bonusMaxHp;
            currentHP = Mathf.Min(maxHP, currentHP + healAmt + bonusMaxHp);
            _manager?.SpawnPopup(transform.position + Vector3.up * 2.0f, $"+{bonusMaxHp} MAX HP & +5% SPD!", new Color(0.32f, 0.92f, 0.48f), 5.6f);
        }

        public void ActivateOverclock(float duration)
        {
            OverclockTimer = Mathf.Max(OverclockTimer, duration);
            AddUltimateCharge(10f);
        }

        public override void Heal(int amount)
        {
            int before = currentHP;
            base.Heal(amount);
            int gained = currentHP - before;
            if (gained > 0)
                _manager?.SpawnPopup(transform.position + Vector3.up * 1.9f, $"+{gained} HP", new Color(0.32f, 0.88f, 0.45f), 5.4f);
        }

        public override void TakeDamage(int amount, bool isCrit = false)
        {
            if (_invulnTimer > 0f || _dashTimer > 0f || GrandInkEclipseUlt3D.IsCutInActive) return;
            _invulnTimer = 0.42f;
            base.TakeDamage(amount, isCrit);
            _manager?.SpawnPopup(transform.position + Vector3.up * 1.9f, $"-{amount}", new Color(0.95f, 0.24f, 0.20f), 6.2f);
            _manager?.ShakeCamera(0.24f, 0.16f);
            _manager?.Sfx?.PlayHit();
        }

        protected override void OnDeath() => _manager?.OnPlayerDefeated();

        private void Update()
        {
            if (_manager == null || _manager.CurrentState != GameState.Playing || IsDead)
                return;
            if (GrandInkEclipseUlt3D.IsCutInActive) return;

            float dt = Time.deltaTime;
            if (_cam == null) _cam = Camera.main;

            TickEntityStatus(dt);
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;
            if (SkillQRemaining > 0f) SkillQRemaining = Mathf.Max(0f, SkillQRemaining - dt);
            if (SkillERemaining > 0f) SkillERemaining = Mathf.Max(0f, SkillERemaining - dt);
            if (OverclockTimer > 0f) OverclockTimer -= dt;

            // 3 Distinct Active Skills: [Q] Ink Flash Slash, [E] Gravity Seal, [R] Grand Ink Eclipse
            if (ReadSkillQPressed()) TryCastSkillQ();
            if (ReadSkillEPressed()) TryCastSkillE();
            if (ReadSkillRPressed()) TryCastUltimateR();

            // Smooth 6-Dir Locomotion & Origami Dash
            Vector2 moveInput = ReadMoveInput();
            bool sprintHeld = ReadSprintInput();
            Vector3 worldMove = ComputeCameraRelativeMove(moveInput);

            if (ReadDashPressed())
                TryTriggerDash(worldMove.sqrMagnitude > 0.01f ? worldMove.normalized : _billboard.WorldFacingXZ);

            Vector3 horizVel;
            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                horizVel = _dashDir * dashSpeed;
                _afterimageTimer -= dt;
                if (_afterimageTimer <= 0f)
                {
                    _afterimageTimer = 0.045f;
                    InkAfterimageGhost3D.Spawn(_animator.HeroSpriteRenderer, new Color(0.18f, 0.22f, 0.35f, 0.55f), 0.24f);
                }
            }
            else
            {
                float spd = (sprintHeld ? runSpeed : walkSpeed) * speedMultiplier * Arsenal.MoveSpeedBonus;
                horizVel = worldMove * spd;
            }

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += gravity * dt;
            _cc.Move(new Vector3(horizVel.x, _verticalVel, horizVel.z) * dt);

            Vector3 clamped = PaperForgeArenaBounds.ClampInside(transform.position, 0.55f);
            if (transform.position.y < -0.25f || Mathf.Abs(clamped.x - transform.position.x) > 0.001f || Mathf.Abs(clamped.z - transform.position.z) > 0.001f)
            {
                _cc.enabled = false;
                transform.position = new Vector3(clamped.x, Mathf.Max(0.02f, transform.position.y), clamped.z);
                _verticalVel = 0f;
                _cc.enabled = true;
            }

            _animator.SetLocomotionVelocity(horizVel);
            UpdatePaperHop(horizVel.magnitude, sprintHeld || _dashTimer > 0f, dt);
            UpdateAimReticle(dt);

            // Pure Ink Brush 3-Hit Calligraphy Primary Combo (L-CLICK)
            if (ReadPrimaryFireHeld() && _attackCooldownTimer <= 0f)
                PerformPrimaryAttack();
        }

        private void UpdateAimReticle(float dt)
        {
            if (_aimReticleTf == null) return;
            bool playing = _manager != null && _manager.CurrentState == GameState.Playing && !IsDead;
            bool hasMouse = TryGetMouseGroundPoint(out Vector3 mp);
            _aimReticleTf.gameObject.SetActive(playing && hasMouse);
            if (playing && hasMouse)
            {
                _aimReticleTf.position = new Vector3(mp.x, 0.05f, mp.z);
                _aimReticleTf.Rotate(0f, 0f, 55f * dt, Space.Self);
            }
        }

        private bool TryGetMouseGroundPoint(out Vector3 hitPt)
        {
            hitPt = transform.position;
            if (_cam == null) return false;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 sp = mouse.position.ReadValue();
#else
            Vector2 sp = Input.mousePosition;
#endif
            Ray ray = _cam.ScreenPointToRay(sp);
            Plane p = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (p.Raycast(ray, out float enter))
            {
                hitPt = PaperForgeArenaBounds.ClampInside(ray.GetPoint(enter), 0.3f);
                return true;
            }
            return false;
        }

        public Vector3 GetCursorAimDirection()
        {
            if (TryGetMouseGroundDirection(out Vector3 mouseAim)) return mouseAim;
            if (_manager != null && _manager.TryFindNearestEnemy(transform.position, 28f, out EnemyBase3D nearest))
            {
                Vector3 d = nearest.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) return d.normalized;
            }
            return _billboard != null ? _billboard.WorldFacingXZ : Vector3.forward;
        }

        public void PerformPrimaryAttack()
        {
            float cd = Arsenal.GetWeaponCooldown(0) * (IsOverclocked ? 0.65f : 1.0f);
            _attackCooldownTimer = cd;

            Vector3 aim = GetCursorAimDirection();
            _billboard.SetFacingDirection(aim);
            _animator.TriggerAttack(aim);

            int baseDmg = Arsenal.GetWeaponDamage(0);
            Arsenal.RecordUse("Ink Brush Blade");
            Texture2D slashTex = _manager != null && _manager.Assets != null ? _manager.Assets.vfxSumieSlashTex : null;

            _meleeComboStep = (_meleeComboStep + 1) % 3;
            bool finisher = (_meleeComboStep == 0);
            float reach = Arsenal.GetBrushReach() * (finisher ? 1.15f : 1f);
            int dmg = finisher ? Mathf.RoundToInt(baseDmg * 1.65f) : baseDmg;

            MeleeSlashVfx3D.Spawn(transform.position, aim, reach, finisher, _meleeComboStep == 1, slashTex);
            int hits = _manager.PerformMeleeArcDamage(transform.position, aim, reach, finisher ? 220f : 145f, dmg, finisher ? 7.2f : 4.0f, true, finisher);

            if (finisher)
            {
                // 3rd Hit Heavy Finisher unleashes a piercing calligraphy crescent wave
                _manager.SpawnPlayerProjectile(ProjectileKind.ScissorSlash, GetCastOrigin(aim), aim,
                    Mathf.RoundToInt(baseDmg * 1.10f), 15.5f, 4, 0, false, 0f, false, true, true, 1.24f);
                _manager.ShakeCamera(0.24f, 0.13f);
                _manager.Sfx?.PlayBrushSlash(true);
            }
            else
            {
                _manager.Sfx?.PlayBrushSlash(false);
                if (hits > 0) _manager.ShakeCamera(0.11f, 0.08f);
            }
            if (hits > 0) AddUltimateCharge(Mathf.Min(1.6f, hits * 0.55f));
        }

        // Skill Q: Ink Flash Slash (dash through enemies and burst)
        // Dash toward cursor, mark hit enemies, then trigger burst
        public bool TryCastSkillQ()
        {
            if (SkillQRemaining > 0f || _manager == null || _manager.CurrentState != GameState.Playing) return false;
            SkillQRemaining = SkillQCooldownMax;
            int lv = Arsenal.SkillQLevel;
            float dashDist = 8.2f + (lv - 1) * 0.9f;
            int passDmg    = 28 + (lv - 1) * 10;
            int burstDmg   = 62 + (lv - 1) * 22;
            Arsenal.RecordUse("Ink Flash Slash [Q]");

            Vector3 aim = GetCursorAimDirection();
            Vector3 startPos = transform.position;
            Vector3 endPos = PaperForgeArenaBounds.ClampInside(startPos + aim * dashDist, 0.75f);

            // Spawn 4 Sumi-e Ink Afterimages along the dash line
            for (int i = 0; i < 4; i++)
            {
                float f = i / 4f;
                Vector3 gPos = Vector3.Lerp(startPos, endPos, f);
                _cc.enabled = false;
                transform.position = gPos;
                _cc.enabled = true;
                InkAfterimageGhost3D.Spawn(_animator.HeroSpriteRenderer,
                    Color.Lerp(new Color(0.08f, 0.06f, 0.10f, 0.85f), new Color(0.88f, 0.18f, 0.14f, 0.85f), f), 0.36f);
            }

            // Snap hero cleanly to end of flash dash with brief invulnerability
            _cc.enabled = false;
            transform.position = endPos;
            _cc.enabled = true;
            _invulnTimer = Mathf.Max(_invulnTimer, 0.55f);

            // Find & tag EVERY enemy along the dash corridor
            var marked = new List<EnemyBase3D>();
            var snap = new List<EnemyBase3D>(_manager.ActiveEnemies);
            Vector3 seg = endPos - startPos; seg.y = 0f;
            float segLenSq = Mathf.Max(0.01f, seg.sqrMagnitude);
            for (int i = 0; i < snap.Count; i++)
            {
                var e = snap[i];
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                Vector3 toE = e.transform.position - startPos; toE.y = 0f;
                float proj = Mathf.Clamp01(Vector3.Dot(toE, seg) / segLenSq);
                Vector3 closest = startPos + seg * proj;
                float dist = Vector3.Distance(new Vector3(e.transform.position.x, 0f, e.transform.position.z), new Vector3(closest.x, 0f, closest.z));
                if (dist <= 2.35f + e.HitRadius)
                {
                    e.TakeHit(passDmg, false, true);
                    marked.Add(e);
                }
            }

            InkFlashSlashVfx3D.Spawn(_manager, startPos, endPos, marked, burstDmg);
            _billboard.SetFacingDirection(aim);
            _animator.TriggerAttack(aim);
            _animator.TriggerJuiceImpulse(0.32f);
            _manager.ShakeCamera(0.28f, 0.16f);
            _manager.SpawnPopup(endPos + Vector3.up * 2.25f, "INK FLASH SLASH!", new Color(0.98f, 0.30f, 0.22f), 5.8f, true);
            _manager.Sfx?.PlayScissorSpin();
            return true;
        }

        // Skill E: Sumi-e Gravity Seal (pull enemies and stamp AoE)
        // Completely different mechanic: remote zone-control gravity vortex at cursor + heavy sky s...
        public bool TryCastSkillE()
        {
            if (SkillERemaining > 0f || _manager == null || _manager.CurrentState != GameState.Playing) return false;
            SkillERemaining = SkillECooldownMax;
            int lv = Arsenal.SkillELevel;
            float radius = 4.6f + (lv - 1) * 0.45f;
            int tickDmg  = 14 + (lv - 1) * 5;
            int slamDmg  = 88 + (lv - 1) * 26;
            Arsenal.RecordUse("Sumi-e Gravity Seal [E]");

            // Target directly at Mouse Cursor (clamped within 12.5m range)
            Vector3 targetPos;
            if (TryGetMouseGroundPoint(out Vector3 mp))
            {
                Vector3 diff = mp - transform.position; diff.y = 0f;
                if (diff.magnitude > 12.5f) mp = transform.position + diff.normalized * 12.5f;
                targetPos = PaperForgeArenaBounds.ClampInside(mp, 1.2f);
            }
            else
            {
                targetPos = PaperForgeArenaBounds.ClampInside(transform.position + GetCursorAimDirection() * 6.5f, 1.2f);
            }

            Vector3 dirToSeal = (targetPos - transform.position); dirToSeal.y = 0f;
            if (dirToSeal.sqrMagnitude > 0.01f) _billboard.SetFacingDirection(dirToSeal.normalized);

            SumieGravitySealVfx3D.Spawn(_manager, targetPos, radius, tickDmg, slamDmg);
            _animator.TriggerAttack(dirToSeal.sqrMagnitude > 0.01f ? dirToSeal.normalized : _billboard.WorldFacingXZ);
            _animator.TriggerJuiceImpulse(0.28f);
            _manager.ShakeCamera(0.22f, 0.14f);
            _manager.SpawnPopup(transform.position + Vector3.up * 2.25f, "SUMI-E GRAVITY SEAL!", new Color(1f, 0.72f, 0.24f), 5.8f, true);
            _manager.Sfx?.PlayInkBarrage();
            return true;
        }

        // Ultimate R: Grand Ink Eclipse (cut-in domain and brush pillars)
        public bool TryCastUltimateR()
        {
            if (!IsUltimateReady || GrandInkEclipseUlt3D.IsCutInActive || _manager == null || _manager.CurrentState != GameState.Playing)
                return false;

            UltimateCharge = 0f;
            Arsenal.RecordUse("Grand Ink Eclipse [R]");
            _invulnTimer = Mathf.Max(_invulnTimer, 2.4f);
            _animator.TriggerAttack(_billboard.WorldFacingXZ);
            _animator.TriggerJuiceImpulse(0.38f);

            GrandInkEclipseUlt3D.Launch(_manager, this, Arsenal.SkillRLevel);
            return true;
        }

        public bool TryTriggerDash(Vector3 dir)
        {
            if (_dashCooldownTimer > 0f || _dashTimer > 0f) return false;
            dir.y = 0f;
            _dashDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _afterimageTimer = 0f;
            _invulnTimer = Mathf.Max(_invulnTimer, dashDuration + 0.16f);
            _billboard.SetFacingDirection(_dashDir);
            _animator.TriggerJuiceImpulse(0.26f);
            PaperDustPuff3D.Spawn(transform.position + Vector3.up * 0.1f, 0.48f);
            _manager?.Sfx?.PlayDash();
            return true;
        }

        private void UpdatePaperHop(float speed, bool fast, float dt)
        {
            // Keep visualRoot grounded so it never double-bounces against our 12-frame smooth stride animation
            if (visualRoot != null)
                visualRoot.localPosition = _visualBaseLocalPos;
        }

        private Vector3 ComputeCameraRelativeMove(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f) return Vector3.zero;
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 f = _cam != null ? _cam.transform.forward : Vector3.forward;
            Vector3 r = _cam != null ? _cam.transform.right : Vector3.right;
            f.y = 0f; r.y = 0f;
            f.Normalize(); r.Normalize();
            return f * input.y + r * input.x;
        }

        private bool TryGetMouseGroundDirection(out Vector3 dir)
        {
            dir = _billboard.WorldFacingXZ;
            if (_cam == null) return false;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 sp = mouse.position.ReadValue();
#else
            Vector2 sp = Input.mousePosition;
#endif
            Ray ray = _cam.ScreenPointToRay(sp);
            Plane p = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (p.Raycast(ray, out float enter))
            {
                Vector3 d = ray.GetPoint(enter) - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.04f) { dir = d.normalized; return true; }
            }
            return false;
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  v.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    v.y += 1f;
            }
#else
            v.x = Input.GetAxisRaw("Horizontal");
            v.y = Input.GetAxisRaw("Vertical");
#endif
            return v;
        }

        private bool ReadSprintInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        private bool ReadDashPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
            var m = Mouse.current;
            return m != null && m.rightButton.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1);
#endif
        }

        private bool ReadSkillQPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        private bool ReadSkillEPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        private bool ReadSkillRPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        private bool ReadPrimaryFireHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null || !m.leftButton.isPressed) return false;
            return UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
#else
            return Input.GetMouseButton(0) && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
#endif
        }
    }
}
