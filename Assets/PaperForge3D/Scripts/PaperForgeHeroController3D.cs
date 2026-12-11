using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaperForge.Visual3D
{
    // Playable 3D controller for SketcherPlayer in the PaperForge 3D courtyard.
    // WASD / Arrows = Move (Walk), Left Shift = Run, Space or Left Click = Attack (fires Origam...
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PaperForgeBillboard6Dir))]
    [RequireComponent(typeof(PaperForgeCharacter6DirAnimator))]
    public class PaperForgeHeroController3D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 6.2f;
        [SerializeField] private float gravity = -20f;

        [Header("Paper Hop Juice")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float walkHopHeight = 0.06f;
        [SerializeField] private float runHopHeight = 0.13f;

        [Header("Attack Projectile")]
        [SerializeField] private Sprite origamiCraneSprite;
        [SerializeField] private Material projectileMaterial;

        private CharacterController _cc;
        private PaperForgeBillboard6Dir _billboard;
        private PaperForgeCharacter6DirAnimator _animator;
        private Camera _cam;
        private float _verticalVel;
        private float _hopPhase;
        private Vector3 _visualBaseLocalPos;

        public void ConfigureProjectile(Sprite craneSprite, Material mat)
        {
            origamiCraneSprite = craneSprite;
            projectileMaterial = mat;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _billboard = GetComponent<PaperForgeBillboard6Dir>();
            _animator = GetComponent<PaperForgeCharacter6DirAnimator>();
            _cam = Camera.main;

            if (visualRoot == null)
            {
                var sr = GetComponentInChildren<SpriteRenderer>();
                if (sr != null) visualRoot = sr.transform;
            }
            if (visualRoot != null)
            {
                _visualBaseLocalPos = visualRoot.localPosition;
            }
        }

        private void OnEnable()
        {
            if (_animator != null)
                _animator.OnAttackHitFrame += HandleAttackHitFrame;
        }

        private void OnDisable()
        {
            if (_animator != null)
                _animator.OnAttackHitFrame -= HandleAttackHitFrame;
        }

        private void Update()
        {
            if (_cam == null) _cam = Camera.main;

            Vector2 moveInput = ReadMoveInput();
            bool sprintHeld = ReadSprintInput();
            bool attackPressed = ReadAttackInput(out bool usedMouse);

            if (attackPressed && !_animator.IsAttacking)
            {
                Vector3 aimDir = _billboard.WorldFacingXZ;
                if (usedMouse && TryGetMouseGroundDirection(out Vector3 mouseDir))
                {
                    aimDir = mouseDir;
                }
                else if (moveInput.sqrMagnitude > 0.01f)
                {
                    aimDir = ComputeCameraRelativeMove(moveInput).normalized;
                }
                _animator.TriggerAttack(aimDir);
            }

            Vector3 worldMove = ComputeCameraRelativeMove(moveInput);
            float targetSpeed = sprintHeld ? runSpeed : walkSpeed;
            if (_animator.IsAttacking)
            {
                targetSpeed *= 0.35f; // slight forward commitment during brush slash
            }

            Vector3 horizVel = worldMove * targetSpeed;

            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2f;
            _verticalVel += gravity * Time.deltaTime;

            Vector3 motion = new Vector3(horizVel.x, _verticalVel, horizVel.z) * Time.deltaTime;
            _cc.Move(motion);

            _animator.SetLocomotionVelocity(horizVel);
            UpdatePaperHop(horizVel.magnitude, sprintHeld);
        }

        private void UpdatePaperHop(float speed, bool isRunning)
        {
            if (visualRoot == null) return;
            if (speed > 0.25f && !_animator.IsAttacking)
            {
                _hopPhase += Time.deltaTime * (isRunning ? 15f : 10f);
                float h = Mathf.Abs(Mathf.Sin(_hopPhase)) * (isRunning ? runHopHeight : walkHopHeight);
                visualRoot.localPosition = _visualBaseLocalPos + Vector3.up * h;
            }
            else
            {
                _hopPhase = 0f;
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _visualBaseLocalPos, Time.deltaTime * 14f);
            }
        }

        private void HandleAttackHitFrame()
        {
            if (origamiCraneSprite == null) return;

            GameObject go = new GameObject("OrigamiCrane_Projectile");
            Vector3 spawnPos = transform.position + Vector3.up * 0.85f + _billboard.WorldFacingXZ * 0.7f;
            go.transform.position = spawnPos;
            go.transform.localScale = Vector3.one * 0.65f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = origamiCraneSprite;
            if (projectileMaterial != null) sr.sharedMaterial = projectileMaterial;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.35f;

            var proj = go.AddComponent<PaperForgeOrigamiProjectile3D>();
            proj.Launch(_billboard.WorldFacingXZ);
        }

        private Vector3 ComputeCameraRelativeMove(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f) return Vector3.zero;
            if (input.sqrMagnitude > 1f) input.Normalize();

            Vector3 camF = _cam != null ? _cam.transform.forward : Vector3.forward;
            Vector3 camR = _cam != null ? _cam.transform.right : Vector3.right;
            camF.y = 0f; camR.y = 0f;
            camF.Normalize(); camR.Normalize();

            return camF * input.y + camR * input.x;
        }

        private bool TryGetMouseGroundDirection(out Vector3 dir)
        {
            dir = _billboard.WorldFacingXZ;
            if (_cam == null) return false;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 screenPos = mouse.position.ReadValue();
#else
            Vector2 screenPos = Input.mousePosition;
#endif
            Ray ray = _cam.ScreenPointToRay(screenPos);
            Plane ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (ground.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                Vector3 delta = hit - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.04f)
                {
                    dir = delta.normalized;
                    return true;
                }
            }
            return false;
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  v.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    v.y += 1f;
            }
#else
            v.x = Input.GetAxisRaw("Horizontal");
            v.y = Input.GetAxisRaw("Vertical");
#endif
            return v;
        }

        private bool ReadSprintInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        private bool ReadAttackInput(out bool usedMouse)
        {
            usedMouse = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                usedMouse = true;
                return true;
            }
            return false;
#else
            if (Input.GetKeyDown(KeyCode.Space)) return true;
            if (Input.GetMouseButtonDown(0)) { usedMouse = true; return true; }
            return false;
#endif
        }
    }
}
