using System;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public enum CharacterAnimState
    {
        Idle   = 0,
        Walk   = 1,
        Run    = 2,
        Attack = 3
    }

    [Serializable]
    public class Directional4x4Clip
    {
        public string stateName;
        public float fps = 16f;
        public bool loop = true;
        public int framesPerRow = 12;
        [Tooltip("Row-major sprites: 4 direction rows (S, SE, NE, N) x framesPerRow columns (12 or 4).")]
        public Sprite[] frames16 = new Sprite[48];

        public int ResolvedFramesPerRow
        {
            get
            {
                if (frames16 == null || frames16.Length < 4) return 4;
                if (framesPerRow > 0 && frames16.Length >= framesPerRow * 4) return framesPerRow;
                return Mathf.Max(1, frames16.Length / 4);
            }
        }

        public Sprite GetFrame(int rowIndex, int frameCol)
        {
            if (frames16 == null || frames16.Length < 4) return null;
            int cols = ResolvedFramesPerRow;
            int idx = Mathf.Clamp(rowIndex, 0, 3) * cols + Mathf.Clamp(frameCol, 0, cols - 1);
            if (idx < 0 || idx >= frames16.Length) return null;
            return frames16[idx];
        }
    }

    [CreateAssetMenu(fileName = "NewPaperForgeAnimSet", menuName = "PaperForge/6-Dir Character Anim Set")]
    public class PaperForge6DirAnimSet : ScriptableObject
    {
        public string characterId = "Hero_Sketcher";
        public Directional4x4Clip idle   = new Directional4x4Clip { stateName = "Idle",   fps = 14f, loop = true,  framesPerRow = 12 };
        public Directional4x4Clip walk   = new Directional4x4Clip { stateName = "Walk",   fps = 20f, loop = true,  framesPerRow = 12 };
        public Directional4x4Clip run    = new Directional4x4Clip { stateName = "Run",    fps = 26f, loop = true,  framesPerRow = 12 };
        public Directional4x4Clip attack = new Directional4x4Clip { stateName = "Attack", fps = 30f, loop = false, framesPerRow = 12 };

        public Directional4x4Clip GetClip(CharacterAnimState state)
        {
            switch (state)
            {
                case CharacterAnimState.Walk:   return walk;
                case CharacterAnimState.Run:    return run;
                case CharacterAnimState.Attack: return attack;
                default:                        return idle;
            }
        }
    }
}
