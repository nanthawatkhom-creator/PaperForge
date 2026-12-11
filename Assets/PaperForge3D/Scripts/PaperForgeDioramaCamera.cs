using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaperForge.Visual3D
{
    [DisallowMultipleComponent]
    public class PaperForgeDioramaCamera : MonoBehaviour
    {
        [Header("Target & Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 24.2f;
        [SerializeField] private float pitchDegrees = 42f;
        [SerializeField] private float yawDegrees = 0f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.85f, 1.4f);
        [SerializeField] private float followSmooth = 7.5f;
        [SerializeField] private float orbitSpeedDegrees = 75f;
        [SerializeField] private Volume globalVolume;

        private DepthOfField _dof;
        private PaperForgeGameManager3D _mgr;
        private float _shakeIntensity;
        private float _shakeTimer;
        private float _ultZoomTimer;
        private float _ultZoomTotal = 0.95f;
        private bool _tiltShiftEnabled = true;

        public bool TiltShiftEnabled => _tiltShiftEnabled;

        public void TriggerUltimateZoom(float realDuration = 0.95f)
        {
            _ultZoomTotal = Mathf.Max(0.2f, realDuration);
            _ultZoomTimer = _ultZoomTotal;
        }

        public void SetTarget(Transform t, Volume vol = null)
        {
            target = t;
            if (vol != null) globalVolume = vol;
            SnapImmediate();
        }

        public void SetTiltShiftEnabled(bool enabled)
        {
            _tiltShiftEnabled = enabled;
            EnsureDof();
            if (_dof != null)
            {
                _dof.active = enabled;
            }
        }

        public void AddShake(float intensity, float duration = 0.16f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Start()
        {
            _mgr = FindAnyObjectByType<PaperForgeGameManager3D>();
            EnsureDof();
            SnapImmediate();
        }

        private void EnsureDof()
        {
            if (_dof == null && globalVolume != null && globalVolume.sharedProfile != null && globalVolume.profile != null)
                globalVolume.profile.TryGet(out _dof);
        }

        public void SnapImmediate()
        {
            if (target == null) return;
            yawDegrees = 0f;
            Vector3 focusPoint = target.position + lookOffset;
            Quaternion rot = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            transform.position = focusPoint - (rot * Vector3.forward) * distance;
            transform.rotation = rot;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_mgr == null) _mgr = FindAnyObjectByType<PaperForgeGameManager3D>();

            bool inMainMenu = _mgr != null && _mgr.CurrentState == GameState.Title;

            Vector3 focusPoint;
            float activeDist = distance;
            float activePitch = pitchDegrees;

            if (inMainMenu)
            {
                // Gentle turntable framing the sunlit 3D courtyard cleanly on the right 60% of the Main Menu
                float swayYaw = Mathf.Sin(Time.unscaledTime * 0.22f) * 14f;
                yawDegrees = Mathf.Lerp(yawDegrees, swayYaw, Time.unscaledDeltaTime * 2.5f);
                focusPoint = new Vector3(-5.0f, 1.0f, 2.2f);
                activeDist = 33.5f;
                activePitch = 41f;
            }
            else
            {
                float orbitInput = 0f;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.zKey.isPressed) orbitInput -= 1f;
                    if (kb.cKey.isPressed) orbitInput += 1f;
                }
#else
                if (Input.GetKey(KeyCode.Z)) orbitInput -= 1f;
                if (Input.GetKey(KeyCode.C)) orbitInput += 1f;
#endif
                if (Mathf.Abs(orbitInput) > 0.01f)
                    yawDegrees += orbitInput * orbitSpeedDegrees * Time.unscaledDeltaTime;

                focusPoint = target.position + lookOffset;

                if (_ultZoomTimer > 0f)
                {
                    _ultZoomTimer -= Time.unscaledDeltaTime;
                    float zProgress = 1f - Mathf.Clamp01(_ultZoomTimer / _ultZoomTotal);
                    float punch = Mathf.Sin(zProgress * Mathf.PI);
                    activeDist = Mathf.Lerp(distance, 12.6f, punch);
                    activePitch = Mathf.Lerp(pitchDegrees, 30f, punch);
                    focusPoint = target.position + new Vector3(0f, 1.05f, 0.35f);
                }
            }

            Quaternion desiredRot = Quaternion.Euler(activePitch, yawDegrees, 0f);
            Vector3 desiredPos = focusPoint - (desiredRot * Vector3.forward) * activeDist;
            float smoothRate = _ultZoomTimer > 0f ? 14f : followSmooth;
            Vector3 smoothPos = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-smoothRate * Time.unscaledDeltaTime));

            if (_shakeTimer > 0f && !inMainMenu)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                smoothPos += Random.insideUnitSphere * _shakeIntensity;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = smoothPos;
            transform.rotation = desiredRot;

            EnsureDof();
            if (_dof != null && _tiltShiftEnabled && _dof.mode.value == DepthOfFieldMode.Bokeh)
            {
                _dof.focusDistance.overrideState = true;
                _dof.focusDistance.value = Vector3.Distance(transform.position, focusPoint);
            }
        }
    }
}
