using System.Collections.Generic;

namespace PaperForge.DataStructures
{
    public struct StageWaveConfig
    {
        public int StageNumber;
        public string StageTitle;
        public float SpawnInterval;
        public int MaxConcurrentEnemies;
        public float SpitterChance;
        public float StaplerChance;
        public bool IsBossStage;
    }

    // queue of difficulty stages that advance each time a wax seal is repaired
    public class StageProgressionQueue
    {
        private readonly Queue<StageWaveConfig> stageQueue = new Queue<StageWaveConfig>();
        public StageWaveConfig CurrentStage { get; private set; }
        public int RemainingStages => stageQueue.Count;

        public void InitializeStages()
        {
            stageQueue.Clear();

            stageQueue.Enqueue(new StageWaveConfig
            {
                StageNumber = 1,
                StageTitle = "Seal 1: Ink Awakening",
                SpawnInterval = 2.0f,
                MaxConcurrentEnemies = 7,
                SpitterChance = 0.15f,
                StaplerChance = 0.0f,
                IsBossStage = false
            });

            stageQueue.Enqueue(new StageWaveConfig
            {
                StageNumber = 2,
                StageTitle = "Seal 2: Fountain Barrage",
                SpawnInterval = 1.65f,
                MaxConcurrentEnemies = 10,
                SpitterChance = 0.35f,
                StaplerChance = 0.15f,
                IsBossStage = false
            });

            stageQueue.Enqueue(new StageWaveConfig
            {
                StageNumber = 3,
                StageTitle = "Seal 3: Stationery Stampede",
                SpawnInterval = 1.35f,
                MaxConcurrentEnemies = 12,
                SpitterChance = 0.35f,
                StaplerChance = 0.30f,
                IsBossStage = false
            });

            stageQueue.Enqueue(new StageWaveConfig
            {
                StageNumber = 4,
                StageTitle = "FINAL: THE GREAT ERASER",
                SpawnInterval = 2.6f,
                MaxConcurrentEnemies = 7,
                SpitterChance = 0.30f,
                StaplerChance = 0.20f,
                IsBossStage = true
            });

            AdvanceNextStage();
        }

        public bool AdvanceNextStage()
        {
            if (stageQueue.Count == 0) return false;
            CurrentStage = stageQueue.Dequeue();
            return true;
        }
    }
}
