using UnityEngine;

namespace PaperForge.Visual3D
{
    // 3D Sumi-e ink-brush crescent slash VFX mapped with hand-drawn brush stroke texture
    public class MeleeSlashVfx3D : MonoBehaviour
    {
        private MeshRenderer _mr;
        private Material _mat;
        private float _age;
        private float _duration = 0.24f;
        private Color _baseColor;
        private float _startYaw;
        private float _sweepDeg;
        private float _baseScale;

        public static void Spawn(Vector3 origin, Vector3 dir, float radius, bool heavyFinisher, bool flipSwing, Texture2D slashTex = null)
        {
            GameObject go = new GameObject("InkBrush_SlashArc");
            var fx = go.AddComponent<MeleeSlashVfx3D>();
            fx.Init(origin, dir, radius, heavyFinisher, flipSwing, slashTex);
        }

        private void Init(Vector3 origin, Vector3 dir, float radius, bool heavyFinisher, bool flipSwing, Texture2D slashTex)
        {
            transform.position = new Vector3(origin.x, 0.56f, origin.z);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            float aimYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _sweepDeg = flipSwing ? -56f : 56f;
            _startYaw = aimYaw - _sweepDeg * 0.55f;
            transform.rotation = Quaternion.Euler(0f, _startYaw, 0f);
            _baseScale = radius * (heavyFinisher ? 1.22f : 1.04f);
            transform.localScale = new Vector3(_baseScale, 1f, _baseScale);

            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildCrescentMesh();
            _mr = gameObject.AddComponent<MeshRenderer>();
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _mat = new Material(sh);
            _baseColor = heavyFinisher ? new Color(1.0f, 0.36f, 0.20f, 0.96f) : new Color(0.95f, 0.96f, 1.0f, 0.94f);
            if (slashTex != null) { _mat.mainTexture = slashTex; _mat.SetTexture("_BaseMap", slashTex); }
            _mat.color = _baseColor;
            _mat.SetColor("_BaseColor", _baseColor);
            _mat.renderQueue = 3100;
            _mr.sharedMaterial = _mat;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _duration = heavyFinisher ? 0.30f : 0.22f;
            _age = 0f;
        }

        private static Mesh _cachedMesh;
        private static Mesh BuildCrescentMesh()
        {
            if (_cachedMesh != null) return _cachedMesh;
            var m = new Mesh();
            int segs = 18;
            float halfArc = 70f * Mathf.Deg2Rad;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs   = new Vector2[(segs + 1) * 2];
            var tris  = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ang = Mathf.Lerp(-halfArc, halfArc, t);
                float thickness = Mathf.Sin(t * Mathf.PI);
                float rOuter = 1.0f;
                float rInner = Mathf.Lerp(0.88f, 0.36f, thickness);
                float s = Mathf.Sin(ang), c = Mathf.Cos(ang);
                verts[i * 2]     = new Vector3(s * rInner, 0f, c * rInner);
                verts[i * 2 + 1] = new Vector3(s * rOuter, 0.04f, c * rOuter);
                uvs[i * 2]       = new Vector2(t, 0f);
                uvs[i * 2 + 1]   = new Vector2(t, 1f);
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                tris[i * 6]     = b;
                tris[i * 6 + 1] = b + 1;
                tris[i * 6 + 2] = b + 2;
                tris[i * 6 + 3] = b + 2;
                tris[i * 6 + 4] = b + 1;
                tris[i * 6 + 5] = b + 3;
            }
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            _cachedMesh = m;
            return m;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _duration);
            if (t >= 1f)
            {
                if (_mat != null) Destroy(_mat);
                Destroy(gameObject);
                return;
            }
            float ease = 1f - Mathf.Pow(1f - t, 2.5f);
            transform.rotation = Quaternion.Euler(0f, _startYaw + _sweepDeg * ease, 0f);
            float sc = _baseScale * Mathf.Lerp(0.80f, 1.14f, ease);
            transform.localScale = new Vector3(sc, 1f, sc);

            Color c = _baseColor;
            c.a = _baseColor.a * (1f - t * t);
            _mat.color = c;
            _mat.SetColor("_BaseColor", c);
        }
    }
}
