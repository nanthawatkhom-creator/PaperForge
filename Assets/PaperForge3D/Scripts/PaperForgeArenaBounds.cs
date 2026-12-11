using UnityEngine;

namespace PaperForge.Visual3D
{
    // Single source of truth for the grand expanded 60x48m PaperForge 3D courtyard bounds.
    // Prevents falling off the map across Player, Enemies, Projectiles, and Spawners.
    public static class PaperForgeArenaBounds
    {
        public const float PlayableHalfX = 28.2f;
        public const float PlayableHalfZ = 22.2f;
        public const float WallHalfX     = 30.0f;
        public const float WallHalfZ     = 24.0f;

        public static Vector3 ClampInside(Vector3 pos, float margin = 0.5f)
        {
            pos.x = Mathf.Clamp(pos.x, -(PlayableHalfX - margin), PlayableHalfX - margin);
            pos.z = Mathf.Clamp(pos.z, -(PlayableHalfZ - margin), PlayableHalfZ - margin);
            if (pos.y < 0f) pos.y = 0f;
            return pos;
        }
    }
}
