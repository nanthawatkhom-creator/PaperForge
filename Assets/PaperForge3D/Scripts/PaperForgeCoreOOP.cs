using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public enum GameState
    {
        Title,
        Playing,
        Shop,
        Victory,
        GameOver
    }

    public enum WeaponId
    {
        InkBrushBlade = 0, // Starter Melee 130 deg Cleave + Armor Break + 3rd Hit Wave
        PushpinRepeater = 1, // Rapid-Fire Ranged Shooter
        OrigamiCraneCannon = 2, // Multi-Shot Homing Origami Volley
        InkMortarLauncher = 3 // Heavy Burning AoE Splash Artillery
    }

    public interface IDamageable
    {
        int CurrentHP { get; }
        int MaxHP { get; }
        bool IsDead { get; }
        void TakeDamage(int amount, bool isCrit = false);
        void Heal(int amount);
    }

    public interface IObstacleEffect
    {
        string ObstacleName { get; }
        void OnEntityStay(EntityBase entity, float dt);
        void OnEntityExit(EntityBase entity);
    }

    public interface ICollectible
    {
        void Collect(SketcherPlayer3D player);
    }

    // Pure Ink Brush Master & 3 Distinct Anime Skills Arsenal (NO guns)
    // Primary Ink Brush Mastery + [Q] Ink Flash Slash + [E] Sumi-e Gravity Seal + [R] Grand Ink...
    public class PlayerArsenal
    {
        public const int WeaponCount = 1;
        public const int MaxUpgradeLevel = 5;

        public readonly int[] WeaponLevels = new int[4]; // Index 0 = Ink Brush Mastery LV.1..5
        public int ActiveWeaponIndex { get; private set; } = 0;

        public int SkillQLevel { get; private set; } = 1; // [Q] Ink Flash Slash (Anime Iaijutsu Dash-Cut)
        public int SkillELevel { get; private set; } = 1; // [E] Sumi-e Gravity Seal (Vortex Pull + Sky Stamp)
        public int SkillRLevel { get; private set; } = 1; // [R] Grand Ink Eclipse (Anime Cut-In + Sky Brush Pillars)
        public int HealPurchases { get; private set; } = 0;
        public float MoveSpeedBonus => 1f + HealPurchases * 0.05f;

        public int PaperStars { get; private set; } = 0;
        public readonly Dictionary<string, int> WeaponUseStats = new Dictionary<string, int>();

        private static readonly string[] Names      = { "Ink Brush Blade" };
        private static readonly string[] ShortNames = { "INK BRUSH" };
        private static readonly string[] RoleTags   = { "CALLIGRAPHY" };
        private static readonly string[] Descs      = {
            "3-Hit Sumi-e Cleave + Armor Break\n3rd Hit launches Ink Crescent Wave!"
        };

        public void ResetForNewRun()
        {
            WeaponLevels[0] = 1; // Pure Ink Brush Mastery LV.1
            WeaponLevels[1] = 0;
            WeaponLevels[2] = 0;
            WeaponLevels[3] = 0;
            ActiveWeaponIndex = 0;
            SkillQLevel = 1; // [Q] Ink Flash Slash unlocked immediately
            SkillELevel = 1; // [E] Sumi-e Gravity Seal unlocked immediately
            SkillRLevel = 1; // [R] Grand Ink Eclipse Ultimate
            HealPurchases = 0;
            PaperStars = 0;
            WeaponUseStats.Clear();
        }

        public void AddStars(int amount) => PaperStars = Mathf.Max(0, PaperStars + amount);

        public void RecordUse(string name)
        {
            if (!WeaponUseStats.ContainsKey(name)) WeaponUseStats[name] = 0;
            WeaponUseStats[name]++;
        }

        public bool IsWeaponUnlocked(int idx) => idx == 0 && WeaponLevels[0] > 0;
        public int GetWeaponLevel(int idx) => idx == 0 ? WeaponLevels[0] : 0;
        public WeaponId ActiveWeapon => WeaponId.InkBrushBlade;

        public bool EquipWeapon(int idx)
        {
            ActiveWeaponIndex = 0;
            return idx == 0;
        }

        public void CycleWeapon(int delta) => ActiveWeaponIndex = 0;

        public static string GetWeaponName(int idx)      => Names[0];
        public static string GetWeaponShortName(int idx) => ShortNames[0];
        public static string GetWeaponRole(int idx)      => RoleTags[0];
        public static string GetWeaponDesc(int idx)      => Descs[0];

        public int GetWeaponActionCost(int idx)
        {
            int lv = WeaponLevels[0];
            if (lv >= MaxUpgradeLevel) return -1;
            return 65 + (lv - 1) * 55;
        }

        public int GetSkillQCost() => SkillQLevel >= MaxUpgradeLevel ? -1 : 75 + (SkillQLevel - 1) * 60;
        public int GetSkillECost() => SkillELevel >= MaxUpgradeLevel ? -1 : 80 + (SkillELevel - 1) * 65;
        public int GetSkillRCost() => SkillRLevel >= MaxUpgradeLevel ? -1 : 95 + (SkillRLevel - 1) * 75;
        public int GetHealCost()   => 50 + HealPurchases * 25;

        public bool TryBuyOrUpgradeWeapon(int idx)
        {
            int cost = GetWeaponActionCost(0);
            if (cost < 0 || PaperStars < cost) return false;
            PaperStars -= cost;
            WeaponLevels[0]++;
            return true;
        }

        public bool TryUpgradeSkillQ()
        {
            int cost = GetSkillQCost();
            if (cost < 0 || PaperStars < cost) return false;
            PaperStars -= cost;
            SkillQLevel++;
            return true;
        }

        public bool TryBuyOrUpgradeSkillE()
        {
            int cost = GetSkillECost();
            if (cost < 0 || PaperStars < cost) return false;
            PaperStars -= cost;
            SkillELevel++;
            return true;
        }

        public bool TryUpgradeSkillR()
        {
            int cost = GetSkillRCost();
            if (cost < 0 || PaperStars < cost) return false;
            PaperStars -= cost;
            SkillRLevel++;
            return true;
        }

        public bool TryBuyHealAndMaxHp(SketcherPlayer3D player)
        {
            int cost = GetHealCost();
            if (PaperStars < cost || player == null) return false;
            PaperStars -= cost;
            HealPurchases++;
            player.UpgradeMaxHpAndHeal(25, 50);
            return true;
        }

        public int GetWeaponDamage(int idx)
        {
            int lv = Mathf.Max(1, WeaponLevels[0]);
            return 38 + (lv - 1) * 14;
        }

        public float GetWeaponCooldown(int idx)
        {
            int lv = Mathf.Max(1, WeaponLevels[0]);
            return Mathf.Max(0.20f, 0.34f - (lv - 1) * 0.032f);
        }

        public int GetWeaponProjectileCount(int idx) => 1;
        public float GetBrushReach() => 3.70f + (Mathf.Max(1, WeaponLevels[0]) - 1) * 0.38f;
    }

    public class GenericObjectPool<T> where T : MonoBehaviour
    {
        private readonly Queue<T> _availableQueue = new Queue<T>();
        private readonly HashSet<T> _activeSet = new HashSet<T>();
        private readonly Func<T> _factory;
        private readonly Transform _parent;

        public int AvailableCount => _availableQueue.Count;
        public int ActiveCount => _activeSet.Count;
        public IEnumerable<T> ActiveItems => _activeSet;

        public GenericObjectPool(Func<T> factory, Transform parent, int prewarm = 0)
        {
            _factory = factory;
            _parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                T item = _factory();
                if (_parent != null) item.transform.SetParent(_parent, false);
                item.gameObject.SetActive(false);
                _availableQueue.Enqueue(item);
            }
        }

        public T Get(Vector3 pos, Quaternion rot)
        {
            T item = _availableQueue.Count > 0 ? _availableQueue.Dequeue() : _factory();
            if (_parent != null) item.transform.SetParent(_parent, false);
            item.transform.SetPositionAndRotation(pos, rot);
            item.gameObject.SetActive(true);
            _activeSet.Add(item);
            return item;
        }

        public void ReturnToPool(T item)
        {
            if (item == null) return;
            if (!_activeSet.Remove(item)) return;
            item.gameObject.SetActive(false);
            _availableQueue.Enqueue(item);
        }

        public void ReturnAll()
        {
            var copy = new List<T>(_activeSet);
            for (int i = 0; i < copy.Count; i++) ReturnToPool(copy[i]);
        }
    }

    [Serializable]
    public class StageWaveConfig
    {
        public int StageNumber;
        public string StageTitle;
        public int TotalEnemies;
        public int ClearBonusStars;
        public float SpawnInterval;
        public int MaxActiveEnemies;
        public float SpiderWeight;
        public float SprinterWeight;
        public float SpitterWeight;
        public float StaplerWeight;
        public float KamikazeWeight;
        public bool SpawnBoss;
    }

    public class StageProgressionQueue
    {
        private readonly Queue<StageWaveConfig> _stageQueue = new Queue<StageWaveConfig>();
        public StageWaveConfig CurrentStage { get; private set; }
        public int RemainingStages => _stageQueue.Count;
        public const int TotalWaves = 5;

        public void InitializeStages()
        {
            _stageQueue.Clear();
            // Wave 1: Intense Melee Swarm 24 enemies -> Earn enough Stars for first upgrade or Pushpin gun
            _stageQueue.Enqueue(new StageWaveConfig {
                StageNumber = 1, StageTitle = "Ink Brush Awakening", TotalEnemies = 24, ClearBonusStars = 25,
                SpawnInterval = 0.82f, MaxActiveEnemies = 14,
                SpiderWeight = 0.50f, SprinterWeight = 0.30f, SpitterWeight = 0.20f, StaplerWeight = 0.00f, KamikazeWeight = 0.00f, SpawnBoss = false
            });
            // Wave 2: Armored Stapler Brutes + 3-Way Spread Spitters + Fast Locust Sprinters
            _stageQueue.Enqueue(new StageWaveConfig {
                StageNumber = 2, StageTitle = "Stationery Skirmish", TotalEnemies = 36, ClearBonusStars = 40,
                SpawnInterval = 0.66f, MaxActiveEnemies = 20,
                SpiderWeight = 0.24f, SprinterWeight = 0.28f, SpitterWeight = 0.26f, StaplerWeight = 0.22f, KamikazeWeight = 0.00f, SpawnBoss = false
            });
            // Wave 3: Explosive Kamikaze Origami Bomb Beetles + Relentless Rush
            _stageQueue.Enqueue(new StageWaveConfig {
                StageNumber = 3, StageTitle = "Explosive Origami Rush!", TotalEnemies = 48, ClearBonusStars = 55,
                SpawnInterval = 0.54f, MaxActiveEnemies = 24,
                SpiderWeight = 0.16f, SprinterWeight = 0.26f, SpitterWeight = 0.20f, StaplerWeight = 0.18f, KamikazeWeight = 0.20f, SpawnBoss = false
            });
            // Wave 4: Brutal Combined-Arms Chaos 62 enemies
            _stageQueue.Enqueue(new StageWaveConfig {
                StageNumber = 4, StageTitle = "Chaos of the Desk!", TotalEnemies = 62, ClearBonusStars = 75,
                SpawnInterval = 0.44f, MaxActiveEnemies = 28,
                SpiderWeight = 0.12f, SprinterWeight = 0.24f, SpitterWeight = 0.22f, StaplerWeight = 0.21f, KamikazeWeight = 0.21f, SpawnBoss = false
            });
            // Wave 5: BOSS FIGHT + Intense Nonstop Escort Waves
            _stageQueue.Enqueue(new StageWaveConfig {
                StageNumber = 5, StageTitle = "BOSS: THE GREAT ERASER!", TotalEnemies = 999, ClearBonusStars = 200,
                SpawnInterval = 1.45f, MaxActiveEnemies = 14,
                SpiderWeight = 0.16f, SprinterWeight = 0.26f, SpitterWeight = 0.22f, StaplerWeight = 0.18f, KamikazeWeight = 0.18f, SpawnBoss = true
            });
            AdvanceNextStage();
        }

        public bool AdvanceNextStage()
        {
            if (_stageQueue.Count == 0) return false;
            CurrentStage = _stageQueue.Dequeue();
            return true;
        }
    }

    public enum ProjectileKind
    {
        PushpinDart,
        ScissorSlash,
        OrigamiCrane,
        InkBomb,
        EnemyInkDrop
    }
}
