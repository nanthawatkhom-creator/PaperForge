using System;
using System.Collections.Generic;
using PaperForge.Stickers;

namespace PaperForge.DataStructures
{
    // circular Queue for auto-firing stickers + Stack for undo reorder + Dictionary for cast count
    public class StickerReelQueue
    {
        public const int MaxSlots = 6;

        // circular queue for auto-casting stickers
        private readonly Queue<StickerBase> reelQueue = new Queue<StickerBase>();

        // stack for undo history when swapping slots
        private readonly Stack<List<StickerBase>> undoStack = new Stack<List<StickerBase>>();

        // dictionary to track cast count per sticker
        private readonly Dictionary<string, int> castStatistics = new Dictionary<string, int>();

        // Persistent display list aligned with queue order for UI rendering & reordering
        private readonly List<StickerBase> orderedSlots = new List<StickerBase>();
        private int activeDisplayIndex = 0;

        public int Count => orderedSlots.Count;
        public int ActiveDisplayIndex => activeDisplayIndex;
        public int UndoDepth => undoStack.Count;
        public IReadOnlyList<StickerBase> OrderedSlots => orderedSlots;
        public IReadOnlyDictionary<string, int> CastStatistics => castStatistics;

        public string LastTriggeredSummary { get; private set; } = "Ready to sketch!";
        public int TotalCombosTriggered { get; private set; }

        public event Action OnReelChanged;
        public event Action<int, StickerBase> OnStickerStepped;

        public void ClearAndReset(IEnumerable<StickerBase> startingStickers)
        {
            reelQueue.Clear();
            undoStack.Clear();
            castStatistics.Clear();
            orderedSlots.Clear();
            activeDisplayIndex = 0;
            TotalCombosTriggered = 0;
            LastTriggeredSummary = "Reel initialized";

            foreach (var sticker in startingStickers)
            {
                AddStickerInternal(sticker);
            }
            RebuildQueueFromSlots();
            OnReelChanged?.Invoke();
        }

        public bool AddSticker(StickerBase sticker)
        {
            if (sticker == null || orderedSlots.Count >= MaxSlots) return false;
            PushUndoSnapshot();
            AddStickerInternal(sticker);
            RebuildQueueFromSlots();
            OnReelChanged?.Invoke();
            return true;
        }

        private void AddStickerInternal(StickerBase sticker)
        {
            orderedSlots.Add(sticker);
            if (!castStatistics.ContainsKey(sticker.DisplayName))
            {
                castStatistics[sticker.DisplayName] = 0;
            }
        }

        public void SwapSlots(int indexA, int indexB)
        {
            if (indexA < 0 || indexB < 0 || indexA >= orderedSlots.Count || indexB >= orderedSlots.Count || indexA == indexB)
                return;

            PushUndoSnapshot();
            StickerBase temp = orderedSlots[indexA];
            orderedSlots[indexA] = orderedSlots[indexB];
            orderedSlots[indexB] = temp;

            RebuildQueueFromSlots();
            OnReelChanged?.Invoke();
        }

        public bool UndoLastReorder()
        {
            if (undoStack.Count == 0) return false;
            List<StickerBase> previous = undoStack.Pop();
            orderedSlots.Clear();
            orderedSlots.AddRange(previous);
            activeDisplayIndex = 0;
            RebuildQueueFromSlots();
            OnReelChanged?.Invoke();
            return true;
        }

        private void PushUndoSnapshot()
        {
            undoStack.Push(new List<StickerBase>(orderedSlots));
        }

        private void RebuildQueueFromSlots()
        {
            reelQueue.Clear();
            foreach (var s in orderedSlots)
            {
                reelQueue.Enqueue(s);
            }
            activeDisplayIndex = 0;
        }

        public StickerBase StepNext(StickerCastContext context)
        {
            if (reelQueue.Count == 0) return null;

            StickerBase current = reelQueue.Dequeue();
            int steppedIndex = orderedSlots.IndexOf(current);
            if (steppedIndex >= 0) activeDisplayIndex = steppedIndex;

            // count sticker usage in dictionary
            if (!castStatistics.ContainsKey(current.DisplayName))
                castStatistics[current.DisplayName] = 0;
            castStatistics[current.DisplayName]++;

            bool hadModifiers = !current.IsModifier && context.HasActiveModifiers;
            string modLabel = context.LastModifierLabel;

            // run sticker effect (polymorphism)
            current.Apply(context);

            if (hadModifiers)
            {
                TotalCombosTriggered++;
                LastTriggeredSummary = $"{modLabel} -> {current.DisplayName}!";
            }
            else if (current.IsModifier)
            {
                LastTriggeredSummary = $"NEXT: {current.DisplayName}!";
            }
            else
            {
                LastTriggeredSummary = $"{current.DisplayName}";
            }

            // Re-enqueue to form a continuous circular belt
            reelQueue.Enqueue(current);
            OnStickerStepped?.Invoke(activeDisplayIndex, current);
            return current;
        }
    }
}
