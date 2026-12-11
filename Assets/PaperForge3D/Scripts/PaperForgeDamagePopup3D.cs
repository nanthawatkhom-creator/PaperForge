using TMPro;
using UnityEngine;

namespace PaperForge.Visual3D
{
    // Stylized Papercraft Comic-Stamp Damage Popup
    // Elastic pop-in, slight hand-stamped tilt, Paper-Mario parabolic hop, and a golden starbur...
    // backing ONLY on Crit / Heavy / Armor-Break hits so rapid shots stay super crisp & never c...
    public class PaperForgeDamagePopup3D : MonoBehaviour
    {
        private PaperForgeGameManager3D _mgr;
        private TextMeshPro _tmp;
        private SpriteRenderer _critBadgeSr;
        private float _age;
        private float _duration = 0.56f;
        private Vector3 _vel;
        private Color _baseColor;
        private float _tiltAngle;
        private bool _hasBadge;
        private Camera _cam;
        private bool _styledMat;

        private void Awake()
        {
            _tmp = GetComponent<TextMeshPro>();
            if (_tmp == null) _tmp = gameObject.AddComponent<TextMeshPro>();
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.fontStyle = FontStyles.Bold;
            _tmp.sortingOrder = 58;
            _tmp.textWrappingMode = TextWrappingModes.NoWrap;
            _cam = Camera.main;

            // Optional crisp comic starburst sticker behind Crit / Heavy hits ONLY
            GameObject badgeGo = new GameObject("CritStarburstBacking");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            badgeGo.transform.localScale = new Vector3(0.72f, 0.62f, 1f);
            _critBadgeSr = badgeGo.AddComponent<SpriteRenderer>();
            _critBadgeSr.sortingOrder = 56;
            badgeGo.SetActive(false);
        }

        private void EnsureOutlineMaterial()
        {
            if (_styledMat || _tmp == null) return;
            var mat = _tmp.fontMaterial;
            if (mat != null)
            {
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.16f);
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.30f);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.14f, 0.08f, 0.04f, 1f));
                _styledMat = true;
            }
        }

        public void Show(PaperForgeGameManager3D mgr, Vector3 pos, string text, Color color, float fontSize = 4.6f, bool showCritBadge = false)
        {
            _mgr = mgr;
            _age = 0f;
            _hasBadge = showCritBadge;
            _duration = showCritBadge ? 0.74f : 0.52f;
            _baseColor = color;
            _tiltAngle = Random.Range(-9f, 9f);

            transform.position = pos + new Vector3(Random.Range(-0.32f, 0.32f), Random.Range(0f, 0.18f), Random.Range(-0.18f, 0.18f));
            _vel = new Vector3(Random.Range(-1.15f, 1.15f), showCritBadge ? 4.2f : 3.3f, 0f);

            _tmp.text = text;
            _tmp.color = color;
            _tmp.fontSize = fontSize;
            EnsureOutlineMaterial();

            if (_critBadgeSr != null)
            {
                Sprite badge = mgr != null && mgr.Assets != null ? mgr.Assets.vfxCritBurstBadge : null;
                bool active = showCritBadge && badge != null;
                _critBadgeSr.gameObject.SetActive(active);
                if (active)
                {
                    _critBadgeSr.sprite = badge;
                    _critBadgeSr.color = Color.white;
                    float widthMult = Mathf.Clamp(0.55f + text.Length * 0.14f, 0.72f, 1.55f);
                    _critBadgeSr.transform.localScale = new Vector3(widthMult, 0.64f, 1f);
                }
            }

            transform.localScale = Vector3.one * 0.45f;
            _cam = Camera.main;
            ApplyBillboardWithTilt();
        }

        private void ApplyBillboardWithTilt()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
                transform.rotation = _cam.transform.rotation * Quaternion.Euler(0f, 0f, _tiltAngle);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _duration) { _mgr?.ReturnPopup(this); return; }

            float t = _age / _duration;

            // Crisp Paper-Mario parabolic arc (pops up fast, hangs lightly, never drifts across whole screen)
            transform.position += _vel * dt;
            _vel.y -= 8.8f * dt;
            _vel.x = Mathf.Lerp(_vel.x, 0f, dt * 4f);

            // Elastic comic stamp pop-in (0.45 -> 1.28 -> 1.0 -> fade shrink)
            float scale;
            if (t < 0.16f)
                scale = Mathf.Lerp(0.45f, _hasBadge ? 1.32f : 1.18f, t / 0.16f);
            else if (t < 0.32f)
                scale = Mathf.Lerp(_hasBadge ? 1.32f : 1.18f, 1.0f, (t - 0.16f) / 0.16f);
            else if (t > 0.72f)
                scale = Mathf.Lerp(1.0f, 0.62f, (t - 0.72f) / 0.28f);
            else
                scale = 1.0f;
            transform.localScale = Vector3.one * scale;

            float alpha = t < 0.68f ? 1f : Mathf.Clamp01(1f - (t - 0.68f) / 0.32f);
            Color c = _baseColor;
            c.a = alpha;
            _tmp.color = c;
            if (_critBadgeSr != null && _critBadgeSr.gameObject.activeSelf)
                _critBadgeSr.color = new Color(1f, 1f, 1f, alpha);

            ApplyBillboardWithTilt();
        }
    }
}
