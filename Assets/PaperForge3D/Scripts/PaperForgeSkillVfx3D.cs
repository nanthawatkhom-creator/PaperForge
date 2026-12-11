using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PaperForge.Visual3D
{
    // Cute crisp paper dust puff beneath hero boots on footsteps & dashes
    public class PaperDustPuff3D : MonoBehaviour
    {
        private static Sprite _circleSprite;
        private SpriteRenderer _sr;
        private float _life;
        private float _maxLife = 0.28f;
        private float _baseScale;
        private Vector3 _drift;

        private static float SStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            int sz = 32;
            Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float h = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(h, h)) / h;
                    float a = SStep(1f, 0.25f, d);
                    t.SetPixel(x, y, new Color(0.95f, 0.90f, 0.80f, a));
                }
            }
            t.Apply();
            _circleSprite = Sprite.Create(t, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
            return _circleSprite;
        }

        public static void Spawn(Vector3 pos, float scale = 0.28f)
        {
            GameObject go = new GameObject("VFX_PaperDust");
            go.transform.position = pos;
            var p = go.AddComponent<PaperDustPuff3D>();
            p._sr = go.AddComponent<SpriteRenderer>();
            p._sr.sprite = GetCircleSprite();
            p._sr.color = new Color(0.96f, 0.91f, 0.80f, 0.72f);
            p._sr.sortingOrder = 6;
            p._baseScale = scale;
            p._drift = new Vector3(Random.Range(-0.6f, 0.6f), 0.7f, Random.Range(-0.6f, 0.6f));
            go.transform.localScale = Vector3.one * scale;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            float t = _life / _maxLife;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.position += _drift * Time.deltaTime;
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            transform.localScale = Vector3.one * (_baseScale * (1f + t * 0.95f));
            _sr.color = new Color(0.96f, 0.91f, 0.80f, (1f - t) * 0.65f);
        }
    }

    // Sumi-e Black & Crimson Afterimage Ghost trailing behind the Hero during Dash & [Q] Ink Fl...
    public class InkAfterimageGhost3D : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _baseCol;
        private float _life;
        private float _duration;

        public static void Spawn(SpriteRenderer source, Color tint, float duration = 0.34f)
        {
            if (source == null || source.sprite == null) return;
            GameObject go = new GameObject("VFX_InkAfterimage");
            go.transform.position = source.transform.position;
            go.transform.rotation = source.transform.rotation;
            go.transform.localScale = source.transform.lossyScale;

            var g = go.AddComponent<InkAfterimageGhost3D>();
            g._sr = go.AddComponent<SpriteRenderer>();
            g._sr.sprite = source.sprite;
            g._sr.flipX = source.flipX;
            g._sr.color = tint;
            g._sr.sortingOrder = 9;
            g._baseCol = tint;
            g._duration = duration;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            float t = _life / Mathf.Max(0.05f, _duration);
            if (t >= 1f) { Destroy(gameObject); return; }
            Color c = _baseCol;
            c.a = _baseCol.a * (1f - t);
            _sr.color = c;
        }
    }

    // Skill Q: Ink Flash Slash (dash through enemies and burst)
    // Draws a crimson-black calligraphy ribbon along the dash path, marks pierced enemies,
    // holds for 0.22s anime tension, then detonates every tagged foe simultaneously with cross-...
    public class InkFlashSlashVfx3D : MonoBehaviour
    {
        private static Sprite _ribbonSprite;
        private PaperForgeGameManager3D _mgr;
        private List<EnemyBase3D> _markedEnemies;
        private List<GameObject> _markIcons = new List<GameObject>();
        private SpriteRenderer _ribbonSr;
        private int _burstDamage;
        private float _delayTimer = 0.24f;
        private float _fadeTimer = 0.36f;
        private bool _detonated;

        private static float SStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static Sprite GetRibbonSprite()
        {
            if (_ribbonSprite != null) return _ribbonSprite;
            int w = 128, h = 32;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = (y / (float)h) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float taper = Mathf.Sin(u * Mathf.PI);
                    float edge = SStep(taper, taper * 0.25f, Mathf.Abs(v));
                    float core = SStep(0.32f * taper, 0f, Mathf.Abs(v));
                    Color c = Color.Lerp(new Color(0.10f, 0.07f, 0.09f, 1f), new Color(0.92f, 0.18f, 0.14f, 1f), edge);
                    c = Color.Lerp(c, new Color(1f, 0.94f, 0.72f, 1f), core);
                    c.a = edge;
                    t.SetPixel(x, y, c);
                }
            }
            t.Apply();
            _ribbonSprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return _ribbonSprite;
        }

        public static void Spawn(PaperForgeGameManager3D mgr, Vector3 startPos, Vector3 endPos, List<EnemyBase3D> marked, int burstDamage)
        {
            GameObject go = new GameObject("SkillQ_InkFlashSlash");
            Vector3 mid = (startPos + endPos) * 0.5f;
            go.transform.position = new Vector3(mid.x, 0.42f, mid.z);

            Vector3 delta = endPos - startPos; delta.y = 0f;
            float dist = Mathf.Max(1.5f, delta.magnitude);
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;

            var fx = go.AddComponent<InkFlashSlashVfx3D>();
            fx._mgr = mgr;
            fx._markedEnemies = marked;
            fx._burstDamage = burstDamage;

            // Flat calligraphy dash-slash ribbon (with flying white origami cranes) along the dash path
            Sprite slashSp = (mgr != null && mgr.Assets != null && mgr.Assets.vfxInkFlashRibbon != null)
                ? mgr.Assets.vfxInkFlashRibbon : GetRibbonSprite();
            GameObject trail = new GameObject("SlashRibbon");
            trail.transform.SetParent(go.transform, false);
            trail.transform.localPosition = new Vector3(0f, -0.34f, 0f); // y = 0.08f hugging floor cleanly
            trail.transform.rotation = Quaternion.Euler(90f, yaw - 90f, 0f);
            float spW = Mathf.Max(0.5f, slashSp.bounds.size.x);
            float spH = Mathf.Max(0.5f, slashSp.bounds.size.y);
            trail.transform.localScale = new Vector3((dist * 1.18f) / spW, (2.65f) / spH, 1f);
            fx._ribbonSr = trail.AddComponent<SpriteRenderer>();
            fx._ribbonSr.sprite = slashSp;
            fx._ribbonSr.sortingOrder = 4;

            // Place crisp crimson cross-slash mark over every pierced enemy
            foreach (var e in marked)
            {
                if (e == null || e.IsDead) continue;
                GameObject mGo = new GameObject("FlashMark");
                mGo.transform.position = e.transform.position + Vector3.up * 1.15f;
                if (Camera.main != null) mGo.transform.rotation = Camera.main.transform.rotation * Quaternion.Euler(0f, 0f, 42f);
                mGo.transform.localScale = new Vector3(1.45f / spW, 0.72f / spH, 1f);
                var msr = mGo.AddComponent<SpriteRenderer>();
                msr.sprite = slashSp;
                msr.color = new Color(1f, 0.92f, 0.90f, 0.96f);
                msr.sortingOrder = 22;
                fx._markIcons.Add(mGo);
            }
        }

        private void Update()
        {
            if (!_detonated)
            {
                _delayTimer -= Time.deltaTime;
                for (int i = 0; i < _markIcons.Count && i < _markedEnemies.Count; i++)
                {
                    if (_markIcons[i] != null && _markedEnemies[i] != null && !_markedEnemies[i].IsDead)
                        _markIcons[i].transform.position = _markedEnemies[i].transform.position + Vector3.up * 1.15f;
                }
                if (_delayTimer <= 0f)
                {
                    _detonated = true;
                    DetonateMarked();
                }
            }
            else
            {
                _fadeTimer -= Time.deltaTime;
                if (_fadeTimer <= 0f) { Destroy(gameObject); return; }
                if (_ribbonSr != null)
                {
                    Color c = _ribbonSr.color;
                    c.a = Mathf.Clamp01(_fadeTimer / 0.36f);
                    _ribbonSr.color = c;
                }
            }
        }

        private void DetonateMarked()
        {
            for (int i = 0; i < _markIcons.Count; i++)
                if (_markIcons[i] != null) Destroy(_markIcons[i]);
            _markIcons.Clear();

            if (_mgr == null || _markedEnemies == null) return;
            Texture2D slashTex = _mgr.Assets != null ? _mgr.Assets.vfxSumieSlashTex : null;
            int hits = 0;
            foreach (var e in _markedEnemies)
            {
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                Vector3 ep = e.transform.position;
                e.TakeHit(_burstDamage, true, true);
                e.ApplyBurn(2.5f, 6);
                MeleeSlashVfx3D.Spawn(ep, Random.insideUnitSphere, 2.2f, true, hits % 2 == 0, slashTex);
                _mgr.SpawnConfettiBurst(ep + Vector3.up * 0.7f, 1.15f);
                hits++;
            }
            if (hits > 0)
            {
                _mgr.ShakeCamera(0.32f, 0.18f);
                _mgr.Sfx?.PlayBrushSlash(true);
            }
        }
    }

    // Skill E: Sumi-e Gravity Seal (pull enemies and stamp AoE)
    // Pulls enemies inward for 1.30s while burning them, then SLAMS a giant Vermilion Stamp Sea...
    public class SumieGravitySealVfx3D : MonoBehaviour
    {
        private PaperForgeGameManager3D _mgr;
        private Transform _vortexTf;
        private SpriteRenderer _vortexSr;
        private Transform _stampTf;
        private SpriteRenderer _stampSr;
        private float _radius;
        private int _tickDmg;
        private int _slamDmg;
        private float _timer;
        private float _pullDuration = 1.25f;
        private float _tickAccum;
        private bool _slammed;

        public static void Spawn(PaperForgeGameManager3D mgr, Vector3 targetPos, float radius, int tickDmg, int slamDmg)
        {
            GameObject root = new GameObject("SkillE_SumieGravitySeal");
            root.transform.position = new Vector3(targetPos.x, 0.015f, targetPos.z);

            var fx = root.AddComponent<SumieGravitySealVfx3D>();
            fx._mgr = mgr;
            fx._radius = radius;
            fx._tickDmg = tickDmg;
            fx._slamDmg = slamDmg;

            // 1. Hand-inked Sumi-e Gravity Seal Circle drawn flush onto the sketchbook floor (sortingOrder = 1, ZERO floating)
            Sprite vSp = mgr?.Assets != null ? mgr.Assets.vfxSumieVortexCircle : null;
            float vBaseW = vSp != null ? Mathf.Max(0.5f, vSp.bounds.size.x) : 5f;
            GameObject vGo = new GameObject("VortexCircle");
            vGo.transform.SetParent(root.transform, false);
            vGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            vGo.transform.localScale = Vector3.one * ((radius * 2.15f) / vBaseW);
            fx._vortexTf = vGo.transform;
            fx._vortexSr = vGo.AddComponent<SpriteRenderer>();
            fx._vortexSr.sprite = vSp;
            fx._vortexSr.color = new Color(1f, 1f, 1f, 0.96f);
            fx._vortexSr.sortingOrder = 1;

            // 2. Giant Hand-Drawn Vermilion Wax Stamp poised high in the sky, slamming flat onto the floor
            Sprite sSp = mgr?.Assets != null ? mgr.Assets.vfxVermilionHankoStamp : null;
            float sBaseW = sSp != null ? Mathf.Max(0.5f, sSp.bounds.size.x) : 5f;
            GameObject sGo = new GameObject("SkyHankoStamp");
            sGo.transform.SetParent(root.transform, false);
            sGo.transform.localPosition = new Vector3(0f, 13.5f, 0f);
            sGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            sGo.transform.localScale = Vector3.one * ((radius * 1.45f) / sBaseW);
            fx._stampTf = sGo.transform;
            fx._stampSr = sGo.AddComponent<SpriteRenderer>();
            fx._stampSr.sprite = sSp;
            fx._stampSr.color = new Color(1f, 1f, 1f, 0f);
            fx._stampSr.sortingOrder = 3;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _timer += dt;

            if (_vortexTf != null) _vortexTf.Rotate(0f, 0f, -210f * dt, Space.Self);

            if (!_slammed)
            {
                // Gravity-pull all nearby enemies cleanly toward the vortex center
                if (_mgr != null)
                {
                    var snap = new List<EnemyBase3D>(_mgr.ActiveEnemies);
                    _tickAccum += dt;
                    bool doTick = _tickAccum >= 0.34f;
                    if (doTick) _tickAccum = 0f;

                    for (int i = 0; i < snap.Count; i++)
                    {
                        var e = snap[i];
                        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                        Vector3 toCenter = transform.position - e.transform.position;
                        toCenter.y = 0f;
                        float dist = toCenter.magnitude;
                        if (dist <= _radius + 1.2f)
                        {
                            if (dist > 0.45f)
                            {
                                float pullStrength = e.IsBoss ? 2.2f : 7.8f;
                                Vector3 pullPos = e.transform.position + toCenter.normalized * (pullStrength * dt);
                                e.transform.position = PaperForgeArenaBounds.ClampInside(pullPos, 0.6f);
                            }
                            if (doTick) e.TakeHit(_tickDmg, false, false);
                        }
                    }
                }

                // In the final 0.22s before impact, the giant Vermilion Stamp plummets from y=14.5 -> 0.14
                float dropWindow = 0.22f;
                if (_timer >= _pullDuration - dropWindow && _stampTf != null)
                {
                    float p = Mathf.Clamp01((_timer - (_pullDuration - dropWindow)) / dropWindow);
                    float eased = p * p * p;
                    _stampTf.localPosition = new Vector3(0f, Mathf.Lerp(14.5f, 0.14f, eased), 0f);
                    _stampSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(p * 1.4f));
                }

                if (_timer >= _pullDuration)
                {
                    _slammed = true;
                    if (_stampTf != null) _stampTf.localPosition = new Vector3(0f, 0.14f, 0f);
                    if (_stampSr != null) _stampSr.color = Color.white;
                    if (_mgr != null)
                    {
                        _mgr.DealAreaDamage(transform.position, _radius * 1.08f, _slamDmg, true, true);
                        _mgr.SpawnInkExplosion(transform.position + Vector3.up * 0.4f, 2.8f);
                        _mgr.SpawnConfettiBurst(transform.position + Vector3.up * 0.9f, 2.4f);
                        _mgr.ShakeCamera(0.46f, 0.28f);
                        _mgr.Sfx?.PlaySlam();
                        _mgr.SpawnPopup(transform.position + Vector3.up * 2.2f, "VERMILION SEAL!!", new Color(1f, 0.32f, 0.22f), 6.2f, true);
                    }
                }
            }
            else
            {
                float post = _timer - _pullDuration;
                float fade = 1f - Mathf.Clamp01(post / 0.58f);
                if (fade <= 0f) { Destroy(gameObject); return; }
                if (_vortexSr != null) _vortexSr.color = new Color(1f, 1f, 1f, fade * 0.9f);
                if (_stampSr != null) _stampSr.color = new Color(1f, 1f, 1f, fade);
                if (_stampTf != null)
                {
                    float sBaseW = (_stampSr != null && _stampSr.sprite != null) ? Mathf.Max(0.5f, _stampSr.sprite.bounds.size.x) : 5f;
                    _stampTf.localScale = Vector3.one * (((_radius * 1.45f) / sBaseW) * (1f + post * 0.25f));
                }
            }
        }
    }

    // Ultimate R: Grand Ink Eclipse (cut-in domain and brush pillars)
    // Phase 0 (0.95s real-time): Time freeze (0.03x) + Camera Zoom-In + Full-Width Anime Cut-In...
    // Phase 1 (1.15s): 15m Rotating Sumi-e Eclipse Domain + Sequential Brush Pillars locking on...
    public class GrandInkEclipseUlt3D : MonoBehaviour
    {
        public static bool IsCutInActive { get; private set; }
        public static void ResetStaticState() => IsCutInActive = false;

        private void OnDestroy()
        {
            if (IsCutInActive)
            {
                IsCutInActive = false;
                Time.timeScale = 1f;
            }
        }

        public static void Launch(PaperForgeGameManager3D mgr, SketcherPlayer3D player, int ultLevel)
        {
            if (mgr == null || player == null) return;
            GameObject go = new GameObject("UltimateR_GrandInkEclipse");
            go.transform.position = player.transform.position;
            var ult = go.AddComponent<GrandInkEclipseUlt3D>();
            ult.StartCoroutine(ult.ExecuteRoutine(mgr, player, ultLevel));
        }

        private IEnumerator ExecuteRoutine(PaperForgeGameManager3D mgr, SketcherPlayer3D player, int ultLevel)
        {
            IsCutInActive = true;
            float prevScale = Time.timeScale;
            Time.timeScale = 0.03f;

            // PHASE 0: ANIME CUT-IN CINEMATIC (1.15s real-time)
            Camera.main?.GetComponent<PaperForgeDioramaCamera>()?.TriggerUltimateZoom(1.18f);
            mgr.TriggerAnimeUltCutInUI(1.18f);
            mgr.Sfx?.PlayPaperStormUlt();

            float elapsedReal = 0f;
            while (elapsedReal < 1.15f)
            {
                elapsedReal += Time.unscaledDeltaTime;
                yield return null;
            }

            // Restore gameplay time (unless player paused/left game)
            if (mgr != null && mgr.CurrentState == GameState.Playing && !mgr.IsPaused)
                Time.timeScale = 1f;
            else
                Time.timeScale = prevScale;
            IsCutInActive = false;

            if (mgr == null || player == null || mgr.CurrentState != GameState.Playing)
            {
                Destroy(gameObject);
                yield break;
            }

            // PHASE 1: EXPAND 14.5m ORIGAMI ECLIPSE DOMAIN FLUSH ON FLOOR
            Vector3 origin = player.transform.position;
            float domainRadius = 14.5f;
            Sprite domSp = (mgr.Assets != null && mgr.Assets.vfxEclipseDomainCircle != null)
                ? mgr.Assets.vfxEclipseDomainCircle : mgr.Assets?.vfxSumieVortexCircle;
            float domBaseW = domSp != null ? Mathf.Max(0.5f, domSp.bounds.size.x) : 10f;
            float targetDomScale = (domainRadius * 2.02f) / domBaseW;

            GameObject domGo = new GameObject("EclipseDomainCircle");
            domGo.transform.position = new Vector3(origin.x, 0.016f, origin.z);
            domGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            domGo.transform.localScale = Vector3.one * (targetDomScale * 0.25f);
            var domSr = domGo.AddComponent<SpriteRenderer>();
            domSr.sprite = domSp;
            domSr.color = new Color(1f, 1f, 1f, 0.96f);
            domSr.sortingOrder = 1; // flush on sketchbook paper below characters & shadows

            mgr.ShakeCamera(0.55f, 0.35f);
            mgr.SpawnPopup(origin + Vector3.up * 2.6f, "GRAND INK ECLIPSE!!", new Color(1f, 0.82f, 0.20f), 7.0f, true);

            // PHASE 2: RAIN DOWN BRUSH PILLARS ON ENEMIES & BOSSES
            int pillarCount = 7 + (ultLevel - 1) * 2;
            int pillarDmg   = 82 + (ultLevel - 1) * 24;
            int novaDmg     = 115 + (ultLevel - 1) * 32;

            for (int i = 0; i < pillarCount; i++)
            {
                if (mgr.CurrentState != GameState.Playing) break;

                // Expand & gently rotate the crisp golden-crimson mandala
                float frac = (i + 1f) / pillarCount;
                domGo.transform.localScale = Vector3.one * Mathf.Lerp(targetDomScale * 0.35f, targetDomScale, Mathf.Min(1f, frac * 1.9f));
                domGo.transform.Rotate(0f, 0f, -14f, Space.Self);

                // Pick live enemy target inside domain, or ringed strike around player
                Vector3 strikePos = PickStrikePoint(mgr, origin, domainRadius, i, pillarCount);
                SpawnSkyPillar(mgr, strikePos, pillarDmg);

                yield return new WaitForSeconds(0.14f);
            }

            // Phase 3: final grand eclipse shatter nova across the entire domain
            if (mgr.CurrentState == GameState.Playing)
            {
                mgr.DealAreaDamage(origin, domainRadius, novaDmg, true, true);
                mgr.SpawnInkExplosion(origin + Vector3.up * 0.8f, 4.2f);
                mgr.SpawnConfettiBurst(origin + Vector3.up * 1.4f, 3.8f);
                mgr.ShakeCamera(0.65f, 0.42f);
                mgr.Sfx?.PlayBoom();
            }

            // Smoothly fade domain circle
            float fadeT = 0.45f;
            while (fadeT > 0f && domSr != null)
            {
                fadeT -= Time.deltaTime;
                domGo.transform.Rotate(0f, 0f, -180f * Time.deltaTime, Space.Self);
                domSr.color = new Color(1f, 0.85f, 0.65f, Mathf.Clamp01(fadeT / 0.45f) * 0.9f);
                yield return null;
            }
            if (domGo != null) Destroy(domGo);
            Destroy(gameObject);
        }

        private static Vector3 PickStrikePoint(PaperForgeGameManager3D mgr, Vector3 origin, float radius, int idx, int total)
        {
            var enemies = mgr.ActiveEnemies;
            if (enemies != null && enemies.Count > 0)
            {
                // Prioritize Boss or spread cleanly across live enemies
                if (mgr.ActiveBoss != null && !mgr.ActiveBoss.IsDead && idx % 2 == 0)
                    return mgr.ActiveBoss.transform.position + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                var e = enemies[idx % enemies.Count];
                if (e != null && !e.IsDead) return e.transform.position;
            }
            float ang = (idx / (float)Mathf.Max(1, total)) * Mathf.PI * 2f;
            float dist = Random.Range(3.5f, radius * 0.78f);
            return PaperForgeArenaBounds.ClampInside(origin + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist), 1.0f);
        }

        private static void SpawnSkyPillar(PaperForgeGameManager3D mgr, Vector3 pos, int dmg)
        {
            GameObject pGo = new GameObject("VFX_SkyBrushPillar");
            pGo.transform.position = new Vector3(pos.x, 0.03f, pos.z);
            Sprite pSp = mgr.Assets != null ? mgr.Assets.vfxSkyBrushPillar : null;
            var sr = pGo.AddComponent<SpriteRenderer>();
            sr.sprite = pSp;
            sr.sortingOrder = 18;
            float baseH = pSp != null ? Mathf.Max(1f, pSp.bounds.size.y) : 5f;
            float targetScale = 10.5f / baseH;
            pGo.transform.localScale = new Vector3(targetScale, targetScale * 1.05f, 1f);
            if (Camera.main != null) pGo.transform.rotation = Camera.main.transform.rotation;

            var fade = pGo.AddComponent<SkyPillarFade3D>();
            fade.Init(sr, targetScale);

            mgr.DealAreaDamage(pos, 3.6f, dmg, true, true);
            mgr.SpawnInkExplosion(pos + Vector3.up * 0.6f, 1.85f);
            mgr.SpawnConfettiBurst(pos + Vector3.up * 1.1f, 1.65f);
            mgr.ShakeCamera(0.28f, 0.14f);
            mgr.Sfx?.PlayBrushSlash(true);
        }
    }

    public class SkyPillarFade3D : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _baseScale = 1f;
        private float _t;
        public void Init(SpriteRenderer sr, float baseScale) { _sr = sr; _baseScale = baseScale; }
        private void Update()
        {
            _t += Time.deltaTime;
            float p = _t / 0.46f;
            if (p >= 1f) { Destroy(gameObject); return; }
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            float sx = Mathf.Lerp(_baseScale * 1.15f, _baseScale * 0.55f, p);
            float sy = Mathf.Lerp(_baseScale * 1.12f, _baseScale * 0.95f, p);
            transform.localScale = new Vector3(sx, sy, 1f);
            if (_sr != null) _sr.color = new Color(1f, 1f, 1f, 1f - p * p);
        }
    }
}
