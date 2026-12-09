using UnityEngine;

namespace PaperForge.Visuals
{
    // lightweight procedural VFX (dash ghosts, torn paper confetti, shockwave rings)
    public static class PaperJuiceSpawner
    {
        private static Sprite whiteSquareSprite;
        private static Material sharedRingMaterial;
        public static Transform FxParent { get; set; }

        private static Sprite GetSquareSprite()
        {
            if (whiteSquareSprite != null) return whiteSquareSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            whiteSquareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return whiteSquareSprite;
        }

        public static Material GetSharedRingMaterial()
        {
            if (sharedRingMaterial == null)
            {
                sharedRingMaterial = new Material(Shader.Find("Sprites/Default"));
            }
            return sharedRingMaterial;
        }

        public static void SpawnDashAfterimage(Sprite sprite, Vector3 pos, Vector3 scale, bool flipX, Color tint)
        {
            if (sprite == null) return;
            var go = new GameObject("DashAfterimage");
            if (FxParent != null) go.transform.SetParent(FxParent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flipX;
            sr.color = tint;
            sr.sortingOrder = 8;

            var comp = go.AddComponent<FadeAndShrinkVfx>();
            comp.Init(0.26f, tint, 0.85f);
        }

        public static void SpawnConfettiBurst(Vector3 origin, int count, Color[] palette, float minSpeed = 2.5f, float maxSpeed = 6.5f)
        {
            Sprite sq = GetSquareSprite();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("PaperScrap");
                if (FxParent != null) go.transform.SetParent(FxParent, false);
                go.transform.position = origin + (Vector3)(Random.insideUnitCircle * 0.25f);
                float sx = Random.Range(0.10f, 0.22f);
                float sy = Random.Range(0.08f, 0.18f);
                go.transform.localScale = new Vector3(sx, sy, 1f);
                go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sq;
                sr.sortingOrder = 22;
                Color col = palette[Random.Range(0, palette.Length)];
                sr.color = col;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(minSpeed, maxSpeed);
                Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

                var scrap = go.AddComponent<PaperScrapParticle>();
                scrap.Init(vel, Random.Range(-480f, 480f), Random.Range(0.35f, 0.65f), col);
            }
        }

        public static void SpawnShockwaveRing(Vector3 origin, float startRadius, float endRadius, float duration, Color color, float lineWidth = 0.09f)
        {
            var go = new GameObject("PaperShockwaveRing");
            if (FxParent != null) go.transform.SetParent(FxParent, false);
            go.transform.position = origin;
            var ring = go.AddComponent<ExpandingRingVfx>();
            ring.Init(startRadius, endRadius, duration, color, lineWidth);
        }
    }

    public class FadeAndShrinkVfx : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float life;
        private float maxLife;
        private Color startColor;
        private Vector3 startScale;
        private float endScaleFactor;

        public void Init(float duration, Color color, float endScale = 0.85f)
        {
            sr = GetComponent<SpriteRenderer>();
            maxLife = Mathf.Max(0.05f, duration);
            life = maxLife;
            startColor = color;
            startScale = transform.localScale;
            endScaleFactor = endScale;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(life / maxLife);
            if (sr != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - t);
                sr.color = c;
            }
            transform.localScale = Vector3.Lerp(startScale, startScale * endScaleFactor, t);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    public class PaperScrapParticle : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Vector2 velocity;
        private float spin;
        private float life;
        private float maxLife;
        private Color startColor;

        public void Init(Vector2 vel, float spinSpeed, float duration, Color col)
        {
            sr = GetComponent<SpriteRenderer>();
            velocity = vel;
            spin = spinSpeed;
            maxLife = Mathf.Max(0.1f, duration);
            life = maxLife;
            startColor = col;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;

            // slow down paper scraps over time
            velocity *= Mathf.Pow(0.08f, dt);
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, spin * dt);

            float ratio = Mathf.Clamp01(life / maxLife);
            if (sr != null)
            {
                Color c = startColor;
                c.a = ratio;
                sr.color = c;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }

    public class ExpandingRingVfx : MonoBehaviour
    {
        private LineRenderer lr;
        private float startR;
        private float endR;
        private float life;
        private float maxLife;
        private Color startColor;
        private const int Segments = 36;

        public void Init(float startRadius, float endRadius, float duration, Color col, float width)
        {
            startR = startRadius;
            endR = endRadius;
            maxLife = Mathf.Max(0.08f, duration);
            life = maxLife;
            startColor = col;

            lr = gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = Segments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = 19;
            // share one material instance across all rings to avoid WebGL memory leaks
            lr.sharedMaterial = PaperJuiceSpawner.GetSharedRingMaterial();
            UpdateRing(0f);
        }

        private void Update()
        {
            life -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(life / maxLife);
            UpdateRing(t);
            if (life <= 0f) Destroy(gameObject);
        }

        private void UpdateRing(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            float r = Mathf.Lerp(startR, endR, eased);
            for (int i = 0; i < Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            Color c = startColor;
            c.a = startColor.a * (1f - t);
            lr.startColor = c;
            lr.endColor = c;
        }
    }
}
