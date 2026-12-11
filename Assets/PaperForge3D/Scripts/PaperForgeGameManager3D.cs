using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public class PaperForgeGameManager3D : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private PaperForgeAssetLibrary3D assets;
        [SerializeField] private SketcherPlayer3D player;
        [SerializeField] private PaperForgeUIManager3D uiManager;
        [SerializeField] private GoldenWaxSealObjective3D waxSealObjective;
        [SerializeField] private ObstacleBase3D[] arenaObstacles;
        [SerializeField] private PaperForgeDioramaCamera dioramaCamera;

        public GameState CurrentState { get; private set; } = GameState.Title;
        public bool IsPaused { get; private set; } = false;
        public PaperForgeAssetLibrary3D Assets => assets;
        public SketcherPlayer3D Player => player;
        public PaperForgeSfx3D Sfx { get; private set; }
        public StageProgressionQueue StageQueue { get; } = new StageProgressionQueue();
        public GreatEraserBoss3D ActiveBoss { get; private set; }
        public GoldenWaxSealObjective3D WaxSeal => waxSealObjective;
        public IReadOnlyList<EnemyBase3D> ActiveEnemies => _activeEnemies;
        public ObstacleBase3D[] ArenaObstacles => arenaObstacles;

        public int Score { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public float TotalRunTime { get; private set; }
        public int WaveKillsDone { get; private set; }
        public int WaveTotalToKill => StageQueue.CurrentStage != null ? StageQueue.CurrentStage.TotalEnemies : 14;
        public int WaveEnemiesRemaining => StageQueue.CurrentStage != null && StageQueue.CurrentStage.SpawnBoss
            ? (ActiveBoss != null && !ActiveBoss.IsDead ? 1 : 0)
            : Mathf.Max(0, WaveTotalToKill - WaveKillsDone);

        public GenericObjectPool<ProjectileBase3D> ProjectilePool { get; private set; }
        public GenericObjectPool<InkSpiderEnemy3D> SpiderPool { get; private set; }
        public GenericObjectPool<FountainSpitterEnemy3D> SpitterPool { get; private set; }
        public GenericObjectPool<StaplerBruteEnemy3D> StaplerPool { get; private set; }
        public GenericObjectPool<KamikazeBeetleEnemy3D> KamikazePool { get; private set; }
        public GenericObjectPool<OrigamiStarPickup3D> PickupPool { get; private set; }
        public GenericObjectPool<InkExplosionVfx3D> ExplosionPool { get; private set; }
        public GenericObjectPool<PaperForgeDamagePopup3D> PopupPool { get; private set; }

        private readonly List<EnemyBase3D> _activeEnemies = new List<EnemyBase3D>();
        private readonly HashSet<ObstacleBase3D> _playerInObstacles = new HashSet<ObstacleBase3D>();
        private Transform _poolRoot;
        private float _spawnTimer;
        private int _waveSpawnedCount;
        private bool _bossSpawned;

        private static readonly Vector3[] SealSpots = {
            new Vector3(  3.2f, 0f,  -5.2f),
            new Vector3(-11.5f, 0f,   8.8f),
            new Vector3( 11.5f, 0f,   8.8f),
            new Vector3(  0.0f, 0f,  11.6f),
            new Vector3(  0.0f, 0f, -10.4f),
            new Vector3(-11.4f, 0f,  -9.6f),
            new Vector3( 11.4f, 0f,  -9.6f)
        };
        private int _sealSpotIdx = 0;

        private void Awake()
        {
            Sfx = GetComponent<PaperForgeSfx3D>();
            if (Sfx == null) Sfx = gameObject.AddComponent<PaperForgeSfx3D>();
            Sfx.BindAssets(assets);
            if (dioramaCamera == null && Camera.main != null)
                dioramaCamera = Camera.main.GetComponent<PaperForgeDioramaCamera>();

            GameObject poolGo = new GameObject("ObjectPools_Root");
            _poolRoot = poolGo.transform;

            ProjectilePool = new GenericObjectPool<ProjectileBase3D>(() => new GameObject("Pooled_Projectile").AddComponent<ProjectileBase3D>(), _poolRoot, 44);
            SpiderPool     = new GenericObjectPool<InkSpiderEnemy3D>(() => CreatePooledEnemy<InkSpiderEnemy3D>("Pooled_InkSpider", assets.enemySpiderFrames, 0.95f, 0.95f), _poolRoot, 26);
            SpitterPool    = new GenericObjectPool<FountainSpitterEnemy3D>(() => CreatePooledEnemy<FountainSpitterEnemy3D>("Pooled_FountainSpitter", assets.enemySpitterFrames, 1.08f, 1.05f), _poolRoot, 14);
            StaplerPool    = new GenericObjectPool<StaplerBruteEnemy3D>(() => CreatePooledEnemy<StaplerBruteEnemy3D>("Pooled_StaplerBrute", assets.enemyStaplerFrames, 1.18f, 1.18f), _poolRoot, 12);
            KamikazePool   = new GenericObjectPool<KamikazeBeetleEnemy3D>(() => CreatePooledEnemy<KamikazeBeetleEnemy3D>("Pooled_KamikazeBeetle",
                assets != null && assets.enemyKamikazeFrames != null && assets.enemyKamikazeFrames.Length > 0 ? assets.enemyKamikazeFrames : assets.enemySpitterFrames, 1.15f, 1.10f), _poolRoot, 12);
            PickupPool     = new GenericObjectPool<OrigamiStarPickup3D>(() => new GameObject("Pooled_StarPickup").AddComponent<OrigamiStarPickup3D>(), _poolRoot, 32);
            ExplosionPool  = new GenericObjectPool<InkExplosionVfx3D>(() => new GameObject("Pooled_InkExplosion").AddComponent<InkExplosionVfx3D>(), _poolRoot, 18);
            PopupPool      = new GenericObjectPool<PaperForgeDamagePopup3D>(() => new GameObject("Pooled_DmgPopup").AddComponent<PaperForgeDamagePopup3D>(), _poolRoot, 28);
        }

        private void Start()
        {
            if (player != null)
            {
                var sr = player.GetComponentInChildren<SpriteRenderer>();
                player.Initialize(this, sr != null ? sr.transform : null, sr);
            }

            // Capture base removed per design: hide any legacy wax seal reference if still present
            if (waxSealObjective != null) waxSealObjective.gameObject.SetActive(false);

            uiManager?.Bind(this);
            SetGameState(GameState.Title);
        }

        private T CreatePooledEnemy<T>(string objName, Sprite[] frames, float visualScale, float shadowScale) where T : EnemyBase3D
        {
            GameObject go = new GameObject(objName);
            T enemy = go.AddComponent<T>();
            enemy.SetupVisuals(frames, assets != null ? assets.cutoutLitMaterial : null, assets != null ? assets.contactShadowMaterial : null, visualScale, shadowScale);
            return enemy;
        }

        public void StartNewGame()
        {
            GrandInkEclipseUlt3D.ResetStaticState();
            IsPaused = false;
            Time.timeScale = 1f;
            ReturnAllPooled();
            if (ActiveBoss != null) { Destroy(ActiveBoss.gameObject); ActiveBoss = null; }
            _activeEnemies.Clear();
            _playerInObstacles.Clear();

            Score = 0;
            EnemiesDefeated = 0;
            TotalRunTime = 0f;
            _bossSpawned = false;

            StageQueue.InitializeStages();
            if (player != null) player.ResetForNewRun(new Vector3(0f, 0f, -4.2f));
            dioramaCamera?.SnapImmediate();

            BeginCurrentWaveCombat();
        }

        private void BeginCurrentWaveCombat()
        {
            WaveKillsDone = 0;
            _waveSpawnedCount = 0;
            _bossSpawned = false;
            _spawnTimer = 0.35f;

            var stage = StageQueue.CurrentStage;
            SetGameState(GameState.Playing);

            if (stage != null)
            {
                Sfx?.SetMusic(stage.SpawnBoss ? MusicTrackKind.Boss : MusicTrackKind.Battle);
                if (stage.SpawnBoss)
                {
                    SpawnGreatEraserBoss();
                }
                else
                {
                    // Intense opening wave squad right away
                    int opening = Mathf.Min(stage.StageNumber == 1 ? 7 : 9, stage.TotalEnemies);
                    for (int i = 0; i < opening; i++) SpawnWeightedWaveEnemy(stage);
                }
                SpawnPopup(player.transform.position + Vector3.up * 2.4f, $"WAVE {stage.StageNumber}: {stage.StageTitle.ToUpper()}!", new Color(1f, 0.84f, 0.24f), 6.2f, true);
            }
            uiManager?.RefreshActionHotbar();
        }

        public void StartNextWaveFromShop()
        {
            if (CurrentState != GameState.Shop) return;
            if (StageQueue.AdvanceNextStage())
            {
                Sfx?.PlaySeal();
                BeginCurrentWaveCombat();
            }
            else
            {
                SetGameState(GameState.Victory);
            }
        }

        public void OpenArmoryShopNow()
        {
            if (CurrentState != GameState.Playing && CurrentState != GameState.Shop) return;
            SetGameState(GameState.Shop);
            uiManager?.RefreshShopUI();
        }

        public void TogglePause()
        {
            if (CurrentState != GameState.Playing) return;
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            uiManager?.SetPauseVisible(IsPaused);
        }

        public void ReturnToMainMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            ReturnAllPooled();
            if (ActiveBoss != null) { Destroy(ActiveBoss.gameObject); ActiveBoss = null; }
            _activeEnemies.Clear();
            _playerInObstacles.Clear();
            SetGameState(GameState.Title);
        }

        public void SetTiltShiftEnabled(bool on) => dioramaCamera?.SetTiltShiftEnabled(on);

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SetMasterVolume(float vol) => AudioListener.volume = Mathf.Clamp01(vol);
        public void ShakeCamera(float intensity, float duration = 0.16f) => dioramaCamera?.AddShake(intensity, duration);
        public void TriggerAnimeUltCutInUI(float realDuration = 0.95f) => uiManager?.PlayAnimeUltCutIn(realDuration);

        public void SpawnPopup(Vector3 pos, string text, Color color, float size = 4.6f, bool showCritBadge = false)
        {
            if (PopupPool == null) return;
            // Keep screen super crisp & uncluttered even during rapid Pushpin fire
            if (PopupPool.ActiveCount >= 18 && !showCritBadge) return;
            var pop = PopupPool.Get(pos, Quaternion.identity);
            pop.Show(this, pos, text, color, size, showCritBadge);
        }

        public void SetGameState(GameState state)
        {
            CurrentState = state;
            if (state != GameState.Playing) IsPaused = false;
            Time.timeScale = (state == GameState.Shop || IsPaused) ? 0f : 1f;
            if (state == GameState.Title || state == GameState.Shop || state == GameState.Victory || state == GameState.GameOver)
                Sfx?.SetMusic(MusicTrackKind.MenuShop);
            uiManager?.ApplyGameStateUI(state);
        }

        public void OnPlayerDefeated() => SetGameState(GameState.GameOver);

        private void Update()
        {
            if (CurrentState != GameState.Playing || IsPaused) return;

            float dt = Time.deltaTime;
            TotalRunTime += dt;

            StageWaveConfig stage = StageQueue.CurrentStage;
            if (stage != null)
            {
                if (stage.SpawnBoss)
                {
                    if (!_bossSpawned) SpawnGreatEraserBoss();
                    _spawnTimer -= dt;
                    if (_spawnTimer <= 0f && _activeEnemies.Count < stage.MaxActiveEnemies)
                    {
                        _spawnTimer = stage.SpawnInterval;
                        SpawnWeightedWaveEnemy(stage);
                    }
                }
                else
                {
                    _spawnTimer -= dt;
                    if (_spawnTimer <= 0f && _waveSpawnedCount < stage.TotalEnemies && _activeEnemies.Count < stage.MaxActiveEnemies)
                    {
                        _spawnTimer = stage.SpawnInterval;
                        SpawnWeightedWaveEnemy(stage);
                    }
                }
            }

            EvaluateObstacles(dt);
        }

        private void EvaluateObstacles(float dt)
        {
            if (player == null || arenaObstacles == null) return;
            foreach (var obs in arenaObstacles)
            {
                if (obs == null) continue;
                Vector3 d = player.transform.position - obs.transform.position;
                d.y = 0f;
                bool inside = d.magnitude <= obs.EffectRadius;
                if (inside)
                {
                    _playerInObstacles.Add(obs);
                    obs.OnEntityStay(player, dt);
                }
                else if (_playerInObstacles.Remove(obs))
                {
                    obs.OnEntityExit(player);
                }
            }
        }

        private void HandleSealRepaired(GoldenWaxSealObjective3D seal)
        {
            Sfx?.PlaySeal();
            Score += 150;
            player?.ActivateOverclock(10f);
            player?.Heal(22);
            player?.AddStars(35);

            _sealSpotIdx = (_sealSpotIdx + 1) % SealSpots.Length;
            seal.ResetSeal(SealSpots[_sealSpotIdx]);
        }

        private void SpawnWeightedWaveEnemy(StageWaveConfig cfg)
        {
            _waveSpawnedCount++;
            Vector3 pos = PickEdgeSpawnPos();
            float r = UnityEngine.Random.value;
            float acc = cfg.SpiderWeight;
            if (r < acc) { SpawnSpiderAt(pos, false); return; }
            acc += cfg.SprinterWeight;
            if (r < acc) { SpawnSpiderAt(pos, true); return; }
            acc += cfg.SpitterWeight;
            if (r < acc) { SpawnSpitterAt(pos); return; }
            acc += cfg.StaplerWeight;
            if (r < acc) { SpawnStaplerAt(pos); return; }
            SpawnKamikazeAt(pos);
        }

        private Vector3 PickEdgeSpawnPos()
        {
            float sx = PaperForgeArenaBounds.PlayableHalfX - 1.5f;
            float sz = PaperForgeArenaBounds.PlayableHalfZ - 1.5f;
            int edge = UnityEngine.Random.Range(0, 4);
            switch (edge)
            {
                case 0: return new Vector3(UnityEngine.Random.Range(-sx + 3f, sx - 3f), 0f,  sz - 1.5f);
                case 1: return new Vector3(UnityEngine.Random.Range(-sx + 3f, sx - 3f), 0f, -sz + 1.5f);
                case 2: return new Vector3(-sx + 1.5f, 0f, UnityEngine.Random.Range(-sz + 3f, sz - 3f));
                default:return new Vector3( sx - 1.5f, 0f, UnityEngine.Random.Range(-sz + 3f, sz - 3f));
            }
        }

        private void SpawnSpiderAt(Vector3 pos, bool sprinter)
        {
            var e = SpiderPool.Get(pos, Quaternion.identity);
            e.ConfigureSprinter(sprinter, assets != null ? assets.enemySprinterFrames : null);
            e.SpawnActivate(this, player, pos);
            _activeEnemies.Add(e);
        }

        private void SpawnSpitterAt(Vector3 pos)
        {
            var e = SpitterPool.Get(pos, Quaternion.identity);
            e.SpawnActivate(this, player, pos);
            _activeEnemies.Add(e);
        }

        private void SpawnStaplerAt(Vector3 pos)
        {
            var e = StaplerPool.Get(pos, Quaternion.identity);
            e.SpawnActivate(this, player, pos);
            _activeEnemies.Add(e);
        }

        private void SpawnKamikazeAt(Vector3 pos)
        {
            var e = KamikazePool.Get(pos, Quaternion.identity);
            e.SpawnActivate(this, player, pos);
            _activeEnemies.Add(e);
        }

        private void SpawnGreatEraserBoss()
        {
            _bossSpawned = true;
            GameObject go = new GameObject("Boss_GreatEraser_Active");
            ActiveBoss = go.AddComponent<GreatEraserBoss3D>();
            ActiveBoss.SetupVisuals(assets != null ? assets.bossEraserFrames : null,
                assets != null ? assets.cutoutLitMaterial : null,
                assets != null ? assets.contactShadowMaterial : null, 2.15f, 2.25f);
            ActiveBoss.SpawnActivate(this, player, new Vector3(0f, 0f, 18.2f));
            _activeEnemies.Add(ActiveBoss);
            uiManager?.ShowBossIntroBanner();
            ShakeCamera(0.45f, 0.35f);
            Sfx?.PlayBossRoar();
        }

        public int PerformMeleeArcDamage(Vector3 origin, Vector3 forward, float radius, float arcDegrees, int damage, float knockback, bool breaksArmor, bool isCrit)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            float cosHalf = Mathf.Cos((arcDegrees * 0.5f) * Mathf.Deg2Rad);

            var snap = new List<EnemyBase3D>(_activeEnemies);
            int hitCount = 0;
            for (int i = 0; i < snap.Count; i++)
            {
                var e = snap[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - origin; d.y = 0f;
                float dist = d.magnitude;
                if (dist > radius + e.HitRadius) continue;

                if (arcDegrees < 359f && dist > 0.25f)
                {
                    float dot = Vector3.Dot(forward, d / dist);
                    if (dot < cosHalf) continue;
                }

                e.TakeHit(damage, isCrit, breaksArmor);
                Vector3 pushDir = dist > 0.05f ? (d / dist) : forward;
                e.ApplyKnockback(pushDir * (knockback * 0.22f));
                hitCount++;
            }
            return hitCount;
        }

        public void SpawnPlayerProjectile(ProjectileKind kind, Vector3 origin, Vector3 dir, int dmg, float speed,
            int pierce, int bounces, bool homing, float explodeRadius, bool burn,
            bool breaksArmor = false, bool isCrit = false, float scaleMult = 1f)
        {
            var proj = ProjectilePool.Get(origin, Quaternion.identity);
            Sprite sp = null; Sprite[] frames = null; float scale = 0.62f;
            if (assets != null)
            {
                switch (kind)
                {
                    case ProjectileKind.PushpinDart:  sp = assets.projPushpinDart;  scale = 0.56f; break;
                    case ProjectileKind.ScissorSlash: sp = assets.projScissorSlash; scale = 0.84f; break;
                    case ProjectileKind.OrigamiCrane: sp = assets.projOrigamiCrane; frames = assets.projCraneFrames; scale = 0.72f; break;
                    case ProjectileKind.InkBomb:      sp = assets.projInkBomb;      scale = 0.70f; break;
                }
            }
            proj.Launch(this, sp, frames, assets != null ? assets.cutoutLitMaterial : null,
                origin, dir, dmg, speed, pierce, bounces, homing, explodeRadius, burn, false, scale * scaleMult, breaksArmor, isCrit);
        }

        public void SpawnEnemyProjectile(Vector3 origin, Vector3 dir, int dmg, float speed)
        {
            var proj = ProjectilePool.Get(origin, Quaternion.identity);
            proj.Launch(this, assets != null ? assets.projEnemyInkDrop : null, null,
                assets != null ? assets.cutoutLitMaterial : null,
                origin, dir, dmg, speed, 0, 0, false, 0f, false, true, 0.48f);
        }

        public void SpawnInkExplosion(Vector3 pos, float scale)
        {
            var vfx = ExplosionPool.Get(pos, Quaternion.identity);
            vfx.Play(this, assets != null ? assets.vfxExplosionFrames : null,
                assets != null ? assets.cutoutLitMaterial : null, pos, scale);
        }

        public void SpawnConfettiBurst(Vector3 pos, float scale)
        {
            var frames = assets != null && assets.vfxConfettiFrames != null && assets.vfxConfettiFrames.Length > 0
                ? assets.vfxConfettiFrames : assets?.vfxExplosionFrames;
            var vfx = ExplosionPool.Get(pos, Quaternion.identity);
            vfx.Play(this, frames, assets != null ? assets.cutoutLitMaterial : null, pos, scale);
        }

        public void DealAreaDamage(Vector3 center, float radius, int damage, bool applyBurn, bool breaksArmor = true)
        {
            var snap = new List<EnemyBase3D>(_activeEnemies);
            for (int i = 0; i < snap.Count; i++)
            {
                var e = snap[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - center; d.y = 0f;
                if (d.magnitude <= radius + e.HitRadius)
                {
                    e.TakeHit(damage, true, breaksArmor);
                    if (applyBurn) e.ApplyBurn(3.5f, 7);
                }
            }
        }

        public EnemyBase3D FindHitEnemy(Vector3 pos, float projRadius, HashSet<EnemyBase3D> ignore)
        {
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                var e = _activeEnemies[i];
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                if (ignore != null && ignore.Contains(e)) continue;
                Vector3 d = e.transform.position - pos; d.y = 0f;
                if (d.magnitude <= projRadius + e.HitRadius) return e;
            }
            return null;
        }

        public bool TryFindNearestEnemy(Vector3 from, float maxRange, out EnemyBase3D result)
            => TryFindNearestEnemyExcluding(from, maxRange, null, out result);

        public bool TryFindNearestEnemyExcluding(Vector3 from, float maxRange, HashSet<EnemyBase3D> exclude, out EnemyBase3D result)
        {
            result = null;
            float best = maxRange * maxRange;
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                var e = _activeEnemies[i];
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                if (exclude != null && exclude.Contains(e)) continue;
                Vector3 d = e.transform.position - from; d.y = 0f;
                if (d.sqrMagnitude < best) { best = d.sqrMagnitude; result = e; }
            }
            return result != null;
        }

        public void OnEnemyDefeated(EnemyBase3D enemy, int scoreVal, int starDrop)
        {
            if (enemy == null) return;
            Vector3 deathPos = enemy.transform.position;
            _activeEnemies.Remove(enemy);
            Score += scoreVal;
            EnemiesDefeated++;
            WaveKillsDone++;
            SpawnInkExplosion(deathPos + Vector3.up * 0.6f, enemy.IsBoss ? 2.8f : 1.18f);
            SpawnConfettiBurst(deathPos + Vector3.up * 0.9f, enemy.IsBoss ? 2.4f : 1.25f);

            if (player != null && !player.IsDead)
            {
                float ultGain = enemy.IsBoss ? 20f
                    : (enemy is StaplerBruteEnemy3D || enemy is KamikazeBeetleEnemy3D ? 3.6f : 2.4f);
                player.AddUltimateCharge(ultGain);
            }

            // Drop collectible Gold Stars (or Heart when HP < 55%)
            bool heartDrop = player != null && player.CurrentHP < player.MaxHP * 0.55f && UnityEngine.Random.value < 0.28f;
            var pickup = PickupPool.Get(deathPos, Quaternion.identity);
            Sprite dropSprite = heartDrop ? assets?.uiHeartFull : assets?.pickupOrigamiStar;
            pickup.Activate(this, dropSprite, assets != null ? assets.cutoutLitMaterial : null, deathPos, starDrop, heartDrop);

            if (enemy is InkSpiderEnemy3D spider) SpiderPool.ReturnToPool(spider);
            else if (enemy is FountainSpitterEnemy3D spitter) SpitterPool.ReturnToPool(spitter);
            else if (enemy is StaplerBruteEnemy3D stapler) StaplerPool.ReturnToPool(stapler);
            else if (enemy is KamikazeBeetleEnemy3D kami) KamikazePool.ReturnToPool(kami);
            else if (enemy is GreatEraserBoss3D boss)
            {
                Destroy(boss.gameObject);
                ActiveBoss = null;
                ShakeCamera(0.55f, 0.42f);
                Sfx?.PlayLevel();
                SetGameState(GameState.Victory);
                return;
            }

            // Check Wave Clear -> Collect all remaining stars, award Bonus Stars, & Open Papercraft Armory Shop
            var stage = StageQueue.CurrentStage;
            if (stage != null && !stage.SpawnBoss && WaveKillsDone >= stage.TotalEnemies && _activeEnemies.Count == 0)
            {
                // Auto-collect any leftover gold stars on the floor so player never loses loot
                var leftover = new List<OrigamiStarPickup3D>(PickupPool.ActiveItems);
                for (int i = 0; i < leftover.Count; i++) leftover[i].Collect(player);

                player?.AddStars(stage.ClearBonusStars);
                Sfx?.PlayLevel();
                SetGameState(GameState.Shop);
                uiManager?.RefreshShopUI();
            }
        }

        public void ReturnProjectile(ProjectileBase3D p) => ProjectilePool?.ReturnToPool(p);
        public void ReturnPickup(OrigamiStarPickup3D p) => PickupPool?.ReturnToPool(p);
        public void ReturnExplosion(InkExplosionVfx3D v) => ExplosionPool?.ReturnToPool(v);
        public void ReturnPopup(PaperForgeDamagePopup3D p) => PopupPool?.ReturnToPool(p);

        private void ReturnAllPooled()
        {
            ProjectilePool?.ReturnAll();
            SpiderPool?.ReturnAll();
            SpitterPool?.ReturnAll();
            StaplerPool?.ReturnAll();
            KamikazePool?.ReturnAll();
            PickupPool?.ReturnAll();
            ExplosionPool?.ReturnAll();
            PopupPool?.ReturnAll();
        }
    }
}
