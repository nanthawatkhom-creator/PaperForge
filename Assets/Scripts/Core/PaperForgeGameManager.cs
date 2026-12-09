using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PaperForge.Collectibles;
using PaperForge.Combat;
using PaperForge.DataStructures;
using PaperForge.Entities;
using PaperForge.Obstacles;
using PaperForge.Stickers;
using PaperForge.UI;
using PaperForge.Visuals;

namespace PaperForge.Core
{
    public enum GameState
    {
        Title,
        Playing,
        LevelUp,
        Paused,
        Victory,
        GameOver
    }

    // main game controller: pools, stages, seals, boss spawn, and game states
    public class PaperForgeGameManager : MonoBehaviour
    {
        public static PaperForgeGameManager Instance { get; private set; }

        [Header("Core References")]
        public AssetLibrary Assets;
        public PaperForgeUIManager UI;
        public Vector2 ArenaHalfSize = new Vector2(13.2f, 7.0f);

        public GameState CurrentState { get; private set; } = GameState.Title;
        public bool IsPlaying => CurrentState == GameState.Playing;

        public SketcherPlayer Player { get; private set; }
        public GreatEraserBoss ActiveBoss { get; private set; }
        public StageProgressionQueue StageQueue { get; } = new StageProgressionQueue();

        // Queue-backed Generic Object Pools
        public GenericObjectPool<ProjectileBase> ProjectilePool { get; private set; }
        public GenericObjectPool<InkSpiderEnemy> SpiderPool { get; private set; }
        public GenericObjectPool<FountainSpitterEnemy> SpitterPool { get; private set; }
        public GenericObjectPool<StaplerBruteEnemy> StaplerPool { get; private set; }
        public GenericObjectPool<OrigamiStarPickup> PickupPool { get; private set; }
        public GenericObjectPool<InkExplosionVfx> ExplosionPool { get; private set; }

        // Arena Objectives & Obstacles
        private readonly List<GoldenWaxSealObjective> waxSeals = new List<GoldenWaxSealObjective>();
        private readonly List<TornPaperRiftObstacle> riftPortals = new List<TornPaperRiftObstacle>();
        private readonly List<EnemyBase> liveEnemies = new List<EnemyBase>();

        // Diegetic Objective Pointer orbiting player
        private Transform objectivePointer;
        private SpriteRenderer objectivePointerRenderer;

        // Run stats
        public int Score { get; private set; }
        public int KillCount { get; private set; }
        public int SealsRepairedCount { get; private set; }
        public float RunElapsedTime { get; private set; }
        public float RunTimeRemaining { get; private set; } = 120f;
        public const float TotalTimeLimit = 120f;
        private Transform fxRoot;
        public int KillStreak { get; private set; }
        private float killStreakTimer;
        private float hitstopTimer;
        private float spawnTimer;

        private static readonly Color[] EnemyDeathConfetti =
        {
            new Color(0.16f, 0.14f, 0.18f),
            new Color(0.84f, 0.22f, 0.18f),
            new Color(0.96f, 0.92f, 0.82f),
            new Color(0.92f, 0.68f, 0.16f)
        };

        public int ActiveEnemyCount => liveEnemies.Count;
        public IReadOnlyList<GoldenWaxSealObjective> WaxSeals => waxSeals;

        private void Awake()
        {
            Instance = this;
            if (Assets == null) Assets = GetComponent<AssetLibrary>();
        }

        private void Start()
        {
            if (ProceduralSfx.Instance == null)
            {
                var sfxGo = new GameObject("ProceduralSfx");
                sfxGo.transform.position = new Vector3(0f, 500f, 0f);
                sfxGo.AddComponent<ProceduralSfx>();
            }

            BuildArenaAndPools();
            SetState(GameState.Title);
        }

        private void BuildArenaAndPools()
        {
            Transform worldRoot = new GameObject("WorldRuntime").transform;
            Transform poolRoot = new GameObject("ObjectPools").transform;
            fxRoot = new GameObject("RuntimeVFX").transform;
            PaperJuiceSpawner.FxParent = fxRoot;

            // 1. Create Player
            Player = CreatePlayer(worldRoot);
            Player.OnPlayerDied += HandlePlayerDeath;

            // Setup Camera Follow
            var cam = Camera.main;
            if (cam != null)
            {
                var camCtrl = cam.GetComponent<CameraController2D>();
                if (camCtrl == null) camCtrl = cam.gameObject.AddComponent<CameraController2D>();
                // Keep camera view strictly inside the 35x19.68 sketchbook floor so no blank edges appear
                camCtrl.SetTarget(Player.transform, new Vector2(5.2f, 3.0f));
            }

            // 2. Create Diegetic Golden Pointer (Guides player to nearest uncharged Wax Seal or Boss)
            CreateObjectivePointer();

            // 3. Create 3 Golden Wax Seal Objectives (cleanly separated from corner rifts)
            Vector3[] sealPositions =
            {
                new Vector3(-6.2f, 2.4f, 0f),
                new Vector3(6.2f, 2.4f, 0f),
                new Vector3(0.0f, -3.6f, 0f)
            };
            for (int i = 0; i < sealPositions.Length; i++)
            {
                var seal = CreateWaxSeal(worldRoot, sealPositions[i], i + 1);
                seal.OnSealRepaired += HandleSealRepaired;
                waxSeals.Add(seal);
            }

            // 4. Create Obstacles: Glue Puddles (Slow), Metal Rulers (Cover), Torn Paper Rifts (Hazard + Spawner)
            CreateGluePuddle(worldRoot, new Vector3(-3.8f, -1.6f, 0f), 1.35f);
            CreateGluePuddle(worldRoot, new Vector3(4.2f, 0.9f, 0f), 1.30f);

            CreateRulerBarrier(worldRoot, new Vector3(-3.6f, 2.1f, 0f), 18f);
            CreateRulerBarrier(worldRoot, new Vector3(3.9f, -2.3f, 0f), -22f);

            Vector3[] riftPositions =
            {
                new Vector3(-10.2f, -4.9f, 0f),
                new Vector3(10.2f, -4.9f, 0f),
                new Vector3(-10.2f, 4.9f, 0f),
                new Vector3(10.2f, 4.9f, 0f)
            };
            foreach (var rp in riftPositions)
            {
                riftPortals.Add(CreateTornPaperRift(worldRoot, rp));
            }

            // 5. Initialize Queue-based Generic Object Pools
            ProjectilePool = new GenericObjectPool<ProjectileBase>(() => CreateProjectileObj(), poolRoot, 24);
            SpiderPool = new GenericObjectPool<InkSpiderEnemy>(() => CreateEnemyObj<InkSpiderEnemy>("InkSpider", 0.72f, 0.48f), poolRoot, 12);
            SpitterPool = new GenericObjectPool<FountainSpitterEnemy>(() => CreateEnemyObj<FountainSpitterEnemy>("FountainSpitter", 0.78f, 0.50f), poolRoot, 8);
            StaplerPool = new GenericObjectPool<StaplerBruteEnemy>(() => CreateEnemyObj<StaplerBruteEnemy>("StaplerBrute", 0.88f, 0.55f), poolRoot, 6);
            PickupPool = new GenericObjectPool<OrigamiStarPickup>(() => CreatePickupObj(), poolRoot, 20);
            ExplosionPool = new GenericObjectPool<InkExplosionVfx>(() => CreateExplosionObj(), poolRoot, 10);

            // 6. Pre-create The Great Eraser Boss (inactive until 3 seals repaired)
            ActiveBoss = CreateEnemyObj<GreatEraserBoss>("GreatEraserBoss", 1.55f, 0.78f);
            ActiveBoss.transform.SetParent(worldRoot, false);
            ActiveBoss.gameObject.SetActive(false);

            // Wire UI
            if (UI != null)
            {
                UI.Initialize(this, Player);
            }
        }

        private SketcherPlayer CreatePlayer(Transform parent)
        {
            var go = new GameObject("SketcherPlayer");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.85f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            go.AddComponent<SpriteSheetAnimator>();

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;

            var player = go.AddComponent<SketcherPlayer>();
            player.Setup(this);
            return player;
        }

        private void CreateObjectivePointer()
        {
            var go = new GameObject("ObjectivePointer");
            objectivePointer = go.transform;
            objectivePointerRenderer = go.AddComponent<SpriteRenderer>();
            objectivePointerRenderer.sprite = Assets != null ? (Assets.comboArrowSprite != null ? Assets.comboArrowSprite : Assets.pushpinSprite) : null;
            objectivePointerRenderer.color = new Color(1f, 0.92f, 0.45f, 0.92f);
            objectivePointerRenderer.sortingOrder = 25;
            objectivePointer.localScale = Vector3.one * 0.42f;
        }

        private GoldenWaxSealObjective CreateWaxSeal(Transform parent, Vector3 pos, int idx)
        {
            var go = new GameObject($"GoldenWaxSeal_{idx}");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.88f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;
            go.AddComponent<SpriteSheetAnimator>();

            var seal = go.AddComponent<GoldenWaxSealObjective>();
            seal.Setup(this, Player, pos);
            return seal;
        }

        private void CreateGluePuddle(Transform parent, Vector3 pos, float scale)
        {
            var go = new GameObject("GluePuddleObstacle");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Assets != null ? Assets.gluePuddleSprite : null;
            sr.sortingOrder = 1;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.88f;

            go.AddComponent<GluePuddleObstacle>();
        }

        private void CreateRulerBarrier(Transform parent, Vector3 pos, float angleZ)
        {
            var go = new GameObject("RulerBarrierObstacle");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleZ);
            go.transform.localScale = Vector3.one * 1.15f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Assets != null ? Assets.rulerBarrierSprite : null;
            sr.sortingOrder = 4;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.85f, 0.52f);
            col.isTrigger = false;

            go.AddComponent<RulerBarrierObstacle>();
        }

        private TornPaperRiftObstacle CreateTornPaperRift(Transform parent, Vector3 pos)
        {
            var go = new GameObject("TornPaperRiftObstacle");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.92f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Assets != null ? Assets.tornPaperRiftSprite : null;
            sr.sortingOrder = 2;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.62f;

            return go.AddComponent<TornPaperRiftObstacle>();
        }

        private T CreateEnemyObj<T>(string objName, float scale, float radius) where T : EnemyBase
        {
            var go = new GameObject(objName);
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 9;
            go.AddComponent<SpriteSheetAnimator>();

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = radius;
            col.isTrigger = false;

            if (Assets != null && Assets.groundShadowSprite != null)
            {
                var sh = new GameObject("GroundShadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, -0.58f, 0f);
                sh.transform.localScale = new Vector3(0.9f, 0.7f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = Assets.groundShadowSprite;
                shSr.sortingOrder = 5;
            }

            return go.AddComponent<T>();
        }

        private ProjectileBase CreateProjectileObj()
        {
            var go = new GameObject("PooledProjectile");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 14;
            go.AddComponent<SpriteSheetAnimator>();
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;
            return go.AddComponent<ProjectileBase>();
        }

        private OrigamiStarPickup CreatePickupObj()
        {
            var go = new GameObject("PooledPickup");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            return go.AddComponent<OrigamiStarPickup>();
        }

        private InkExplosionVfx CreateExplosionObj()
        {
            var go = new GameObject("PooledInkExplosion");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 18;
            go.AddComponent<SpriteSheetAnimator>();
            return go.AddComponent<InkExplosionVfx>();
        }

        // game loop control

        private void ClearTransientVfx()
        {
            if (fxRoot == null) return;
            for (int i = fxRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(fxRoot.GetChild(i).gameObject);
            }
        }

        public void StartNewGame()
        {
            ClearTransientVfx();
            ProjectilePool.ReturnAll();
            SpiderPool.ReturnAll();
            SpitterPool.ReturnAll();
            StaplerPool.ReturnAll();
            PickupPool.ReturnAll();
            ExplosionPool.ReturnAll();
            liveEnemies.Clear();

            if (ActiveBoss != null) ActiveBoss.gameObject.SetActive(false);

            Score = 0;
            KillCount = 0;
            KillStreak = 0;
            killStreakTimer = 0f;
            hitstopTimer = 0f;
            SealsRepairedCount = 0;
            RunElapsedTime = 0f;
            RunTimeRemaining = TotalTimeLimit;
            spawnTimer = 0.8f;

            foreach (var seal in waxSeals) seal.ResetSeal();
            StageQueue.InitializeStages();
            Player.ResetForNewRun();

            // Spawn a small welcoming pack so action starts immediately
            for (int i = 0; i < 3; i++) SpawnEnemyFromRift(EnemyKind.InkSpider);

            SetState(GameState.Playing);
        }

        public void ReturnToTitle()
        {
            ClearTransientVfx();
            ProjectilePool.ReturnAll();
            SpiderPool.ReturnAll();
            SpitterPool.ReturnAll();
            StaplerPool.ReturnAll();
            PickupPool.ReturnAll();
            ExplosionPool.ReturnAll();
            liveEnemies.Clear();
            if (ActiveBoss != null) ActiveBoss.gameObject.SetActive(false);
            SetState(GameState.Title);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing) SetState(GameState.Paused);
            else if (CurrentState == GameState.Paused) SetState(GameState.Playing);
        }

        public void TriggerLevelUpModal()
        {
            if (CurrentState != GameState.Playing) return;
            SetState(GameState.LevelUp);
            UI?.OpenLevelUpModal();
        }

        public void CloseLevelUpAndResume()
        {
            if (CurrentState == GameState.LevelUp)
            {
                if (Player != null && Player.ConsumePendingLevelUp())
                {
                    UI?.OpenLevelUpModal();
                    return;
                }
                SetState(GameState.Playing);
            }
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Playing) ? 1f : 0f;
            UI?.ApplyGameStateUI(newState);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame && (CurrentState == GameState.Playing || CurrentState == GameState.Paused))
                {
                    TogglePause();
                }
                if (kb.tabKey.wasPressedThisFrame)
                {
                    UI?.ToggleOopMonitor();
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    ProceduralSfx.Instance?.ToggleMute();
                    UI?.RefreshMuteVisual();
                }
                if (kb.enterKey.wasPressedThisFrame && CurrentState == GameState.Title)
                {
                    StartNewGame();
                }
                if (CurrentState == GameState.LevelUp)
                {
                    if (kb.digit1Key.wasPressedThisFrame) UI?.TrySelectChoiceByIndex(0);
                    else if (kb.digit2Key.wasPressedThisFrame) UI?.TrySelectChoiceByIndex(1);
                    else if (kb.digit3Key.wasPressedThisFrame) UI?.TrySelectChoiceByIndex(2);
                    else if (kb.enterKey.wasPressedThisFrame) CloseLevelUpAndResume();
                }
            }

            if (hitstopTimer > 0f)
            {
                hitstopTimer -= Time.unscaledDeltaTime;
                if (hitstopTimer <= 0f && CurrentState == GameState.Playing)
                {
                    Time.timeScale = 1f;
                }
                return;
            }

            if (!IsPlaying) return;

            float dt = Time.deltaTime;
            RunElapsedTime += dt;
            RunTimeRemaining = Mathf.Max(0f, RunTimeRemaining - dt);
            if (RunTimeRemaining <= 0f)
            {
                SetState(GameState.GameOver);
                return;
            }

            if (killStreakTimer > 0f)
            {
                killStreakTimer -= dt;
                if (killStreakTimer <= 0f) KillStreak = 0;
            }

            // Check if player is currently inside any Golden Wax Seal (Overclock +50%)
            bool insideAnySeal = false;
            foreach (var seal in waxSeals)
            {
                if (!seal.IsRepaired && seal.IsPlayerInside)
                {
                    insideAnySeal = true;
                    break;
                }
            }
            Player.SetOverclocked(insideAnySeal);

            UpdateObjectivePointer();
            UpdateEnemySpawning(dt);
        }

        private void UpdateObjectivePointer()
        {
            if (objectivePointer == null || Player == null) return;

            Transform target = null;
            if (ActiveBoss != null && ActiveBoss.gameObject.activeSelf && !ActiveBoss.IsDead)
            {
                target = ActiveBoss.transform;
                objectivePointerRenderer.color = new Color(0.92f, 0.22f, 0.25f, 0.9f);
            }
            else
            {
                float bestDist = float.MaxValue;
                foreach (var seal in waxSeals)
                {
                    if (seal.IsRepaired) continue;
                    float d = Vector2.Distance(Player.transform.position, seal.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        target = seal.transform;
                    }
                }
                objectivePointerRenderer.color = new Color(0.95f, 0.72f, 0.12f, 0.9f);
            }

            if (target == null || Vector2.Distance(Player.transform.position, target.position) < 2.2f)
            {
                objectivePointer.gameObject.SetActive(false);
                return;
            }

            objectivePointer.gameObject.SetActive(true);
            Vector2 dir = ((Vector2)(target.position - Player.transform.position)).normalized;
            objectivePointer.position = Player.transform.position + (Vector3)(dir * 1.45f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            objectivePointer.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void UpdateEnemySpawning(float dt)
        {
            var stage = StageQueue.CurrentStage;
            int activeNormalCount = SpiderPool.ActiveCount + SpitterPool.ActiveCount + StaplerPool.ActiveCount;
            if (activeNormalCount >= stage.MaxConcurrentEnemies) return;

            spawnTimer -= dt * (Player.IsOverclocked ? 1.35f : 1.0f);
            if (spawnTimer > 0f) return;

            spawnTimer = stage.SpawnInterval;
            float roll = UnityEngine.Random.value;
            EnemyKind chosen = EnemyKind.InkSpider;
            if (roll < stage.StaplerChance) chosen = EnemyKind.StaplerBrute;
            else if (roll < stage.StaplerChance + stage.SpitterChance) chosen = EnemyKind.FountainSpitter;

            SpawnEnemyFromRift(chosen);
        }

        private void SpawnEnemyFromRift(EnemyKind kind)
        {
            if (riftPortals.Count == 0) return;
            Vector3 spawnPos = riftPortals[UnityEngine.Random.Range(0, riftPortals.Count)].transform.position;
            spawnPos += (Vector3)(UnityEngine.Random.insideUnitCircle * 0.6f);

            EnemyBase enemy = null;
            switch (kind)
            {
                case EnemyKind.InkSpider:
                    enemy = SpiderPool.Get(spawnPos, Quaternion.identity);
                    break;
                case EnemyKind.FountainSpitter:
                    enemy = SpitterPool.Get(spawnPos, Quaternion.identity);
                    break;
                case EnemyKind.StaplerBrute:
                    enemy = StaplerPool.Get(spawnPos, Quaternion.identity);
                    break;
            }

            if (enemy != null)
            {
                enemy.SpawnActivate(this, Player, spawnPos);
                if (!liveEnemies.Contains(enemy)) liveEnemies.Add(enemy);
            }
        }

        private void HandleSealRepaired(GoldenWaxSealObjective seal)
        {
            SealsRepairedCount++;
            Score += 150;
            Player.Heal(20);
            StageQueue.AdvanceNextStage();

            if (SealsRepairedCount >= waxSeals.Count)
            {
                // pick boss spawn point farthest from player so boss never spawns on top of them
                Vector3[] candidates =
                {
                    new Vector3(0f, 5.2f, 0f),
                    new Vector3(0f, -5.2f, 0f),
                    new Vector3(-9.5f, 0f, 0f),
                    new Vector3(9.5f, 0f, 0f)
                };
                Vector3 bossPos = candidates[0];
                float bestDist = -1f;
                foreach (var c in candidates)
                {
                    float d = Vector2.Distance(c, Player.transform.position);
                    if (d > bestDist) { bestDist = d; bossPos = c; }
                }

                ActiveBoss.gameObject.SetActive(true);
                ActiveBoss.SpawnActivate(this, Player, bossPos);
                if (!liveEnemies.Contains(ActiveBoss)) liveEnemies.Add(ActiveBoss);

                PaperJuiceSpawner.SpawnShockwaveRing(bossPos, 0.5f, 4.5f, 0.7f, new Color(0.90f, 0.16f, 0.22f, 0.9f), 0.14f);
                SpawnInkExplosion(bossPos, 0, 0f, false);
                CameraController2D.Instance?.AddShake(0.35f, 0.3f);
                ProceduralSfx.Instance?.PlayBossSlam();
                SpawnFloatingText(bossPos + Vector3.up * 1.4f, "THE GREAT ERASER ARRIVES!", new Color(0.85f, 0.12f, 0.22f));
            }
        }

        private void HandlePlayerDeath()
        {
            SetState(GameState.GameOver);
        }

        // combat & pool helpers

        public void SpawnPlayerProjectile(
            Vector3 origin, Vector2 dir, float speed, int damage,
            Sprite staticSprite, Sprite[] animFrames,
            int pierceCount, int bounceCount, bool homing, float explodeRadius,
            bool applyBurn, float scale, float spinSpeed = 0f)
        {
            var proj = ProjectilePool.Get(origin, Quaternion.identity);
            proj.Launch(this, origin, dir, speed, damage, false, staticSprite, animFrames,
                pierceCount, bounceCount, homing, explodeRadius, applyBurn, scale, spinSpeed);
        }

        public void SpawnEnemyProjectile(Vector3 origin, Vector2 dir, float speed, int damage)
        {
            var proj = ProjectilePool.Get(origin, Quaternion.identity);
            proj.Launch(this, origin, dir, speed, damage, true,
                Assets != null ? Assets.enemyInkDropSprite : null, null,
                0, 0, false, 0f, false, 0.48f, 0f);
        }

        public void ReturnProjectile(ProjectileBase proj) => ProjectilePool?.ReturnToPool(proj);
        public void ReturnPickup(OrigamiStarPickup pickup) => PickupPool?.ReturnToPool(pickup);
        public void ReturnExplosion(InkExplosionVfx vfx) => ExplosionPool?.ReturnToPool(vfx);

        public void SpawnInkExplosion(Vector3 pos, int damage, float radius, bool applyBurn)
        {
            var vfx = ExplosionPool.Get(pos, Quaternion.identity);
            vfx.PlayAt(this, pos, radius > 0f ? 1.35f : 1.0f);

            if (damage > 0 && radius > 0f)
            {
                var snapshot = new List<EnemyBase>(liveEnemies);
                foreach (var enemy in snapshot)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    if (Vector2.Distance(pos, enemy.transform.position) <= radius)
                    {
                        enemy.TakeDamage(damage, true);
                        if (applyBurn) enemy.ApplyBurn(2.8f, 6);
                    }
                }
            }
        }

        public void TriggerHitstop(float duration = 0.035f)
        {
            if (CurrentState != GameState.Playing) return;
            hitstopTimer = Mathf.Max(hitstopTimer, duration);
            Time.timeScale = 0.08f;
        }

        public void TriggerDashShockwave(Vector3 origin, float radius, int damage)
        {
            var snapshot = new List<EnemyBase>(liveEnemies);
            foreach (var enemy in snapshot)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector3 diff = enemy.transform.position - origin;
                float dist = diff.magnitude;
                if (dist <= radius)
                {
                    Vector3 pushDir = dist > 0.01f ? diff / dist : Vector3.right;
                    enemy.transform.position += pushDir * 1.15f;
                    enemy.TakeDamage(damage, false);
                }
            }
        }

        public void OnEnemyDefeated(EnemyBase enemy, int scoreVal, int xpVal)
        {
            liveEnemies.Remove(enemy);
            KillCount++;
            KillStreak++;
            killStreakTimer = 3.2f;

            int streakBonus = KillStreak >= 3 ? KillStreak * 5 : 0;
            Score += scoreVal + streakBonus;

            SpawnInkExplosion(enemy.transform.position, 0, 0f, false);
            PaperJuiceSpawner.SpawnConfettiBurst(enemy.transform.position, enemy.Kind == EnemyKind.GreatEraserBoss ? 28 : 9, EnemyDeathConfetti, 2.5f, 6.8f);
            CameraController2D.Instance?.AddShake(enemy.Kind == EnemyKind.GreatEraserBoss ? 0.42f : 0.09f, 0.13f);

            if (KillStreak == 3 || KillStreak == 5 || KillStreak == 10)
            {
                string hype = KillStreak >= 10 ? "x10 MASTERPIECE!" : (KillStreak >= 5 ? "x5 INK FRENZY!" : "x3 STREAK!");
                SpawnFloatingText(Player.transform.position + Vector3.up * 1.25f, hype, new Color(0.86f, 0.46f, 0.08f));
                TriggerHitstop(0.032f);
            }

            if (enemy.Kind == EnemyKind.GreatEraserBoss)
            {
                enemy.gameObject.SetActive(false);
                ProceduralSfx.Instance?.PlaySealComplete();
                SetState(GameState.Victory);
                return;
            }

            // Drop Origami Star XP (or occasional Sketch Heart from Stapler Brute / low HP)
            bool dropHeart = (enemy.Kind == EnemyKind.StaplerBrute && UnityEngine.Random.value < 0.45f)
                          || (Player.CurrentHP < 50 && UnityEngine.Random.value < 0.16f);
            var pickup = PickupPool.Get(enemy.transform.position, Quaternion.identity);
            pickup.Spawn(this, Player, enemy.transform.position, xpVal, dropHeart);

            // Return enemy cleanly to its Queue-based pool
            switch (enemy)
            {
                case InkSpiderEnemy spider: SpiderPool.ReturnToPool(spider); break;
                case FountainSpitterEnemy spitter: SpitterPool.ReturnToPool(spitter); break;
                case StaplerBruteEnemy stapler: StaplerPool.ReturnToPool(stapler); break;
            }
        }

        public EnemyBase FindNearestEnemy(Vector3 fromPos, float maxRange, HashSet<EnemyBase> excludeEnemies = null)
        {
            EnemyBase best = null;
            float bestSqr = maxRange * maxRange;

            for (int i = 0; i < liveEnemies.Count; i++)
            {
                var e = liveEnemies[i];
                if (e == null || !e.gameObject.activeSelf || e.IsDead) continue;
                if (excludeEnemies != null && excludeEnemies.Contains(e)) continue;

                float sqr = (e.transform.position - fromPos).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = e;
                }
            }
            return best;
        }

        public void SpawnFloatingText(Vector3 pos, string text, Color color)
        {
            var go = new GameObject("FloatingText");
            if (fxRoot != null) go.transform.SetParent(fxRoot, false);
            var ft = go.AddComponent<FloatingDamageText>();
            ft.Show(pos, text, color);
        }

        public List<StickerBase> GenerateRandomStickerChoices(int count = 3)
        {
            var pool = new List<StickerBase>
            {
                new PushpinDartSticker(),
                new ScissorSlashSticker(),
                new OrigamiCraneSticker(),
                new InkBombSticker(),
                new DoubleStampModifier(),
                new EmberWaxModifier(),
                new BounceClipModifier()
            };

            var chosen = new List<StickerBase>();
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                chosen.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return chosen;
        }
    }
}
