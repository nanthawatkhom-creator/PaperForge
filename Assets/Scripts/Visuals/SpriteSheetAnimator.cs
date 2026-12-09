using UnityEngine;

namespace PaperForge.Visuals
{
    // simple 4-frame sprite sheet player with paper wobble
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteSheetAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 8f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool enablePaperWobble = true;
        [SerializeField] private float wobbleAngle = 4.5f;
        [SerializeField] private float wobbleSpeed = 9f;

        private SpriteRenderer spriteRenderer;
        private int currentFrame;
        private float frameTimer;
        private float wobbleTimer;
        private float flashTimer;
        private Color baseColor = Color.white;
        private bool isMoving;

        public SpriteRenderer Renderer => spriteRenderer != null ? spriteRenderer : (spriteRenderer = GetComponent<SpriteRenderer>());
        public bool IsFinished { get; private set; }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Configure(Sprite[] animFrames, float fps = 8f, bool shouldLoop = true, bool paperWobble = true)
        {
            frames = animFrames;
            framesPerSecond = fps;
            loop = shouldLoop;
            enablePaperWobble = paperWobble;
            ResetAnimation();
        }

        public void ResetAnimation()
        {
            currentFrame = 0;
            frameTimer = 0f;
            flashTimer = 0f;
            IsFinished = false;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.color = baseColor;
            if (frames != null && frames.Length > 0 && frames[0] != null)
            {
                spriteRenderer.sprite = frames[0];
            }
        }

        public void SetMoving(bool moving) => isMoving = moving;

        public void SetFacingX(float dirX, bool defaultFacesRight = true)
        {
            if (Mathf.Abs(dirX) < 0.05f) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.flipX = defaultFacesRight ? (dirX < 0f) : (dirX > 0f);
        }

        public void TriggerHitFlash(Color flashColor, float duration = 0.12f)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.color = flashColor;
            flashTimer = duration;
        }

        public void SetBaseColor(Color color)
        {
            baseColor = color;
            if (flashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = baseColor;
                }
            }

            if (frames != null && frames.Length > 1 && !IsFinished)
            {
                frameTimer += dt;
                float step = 1f / Mathf.Max(1f, framesPerSecond);
                if (frameTimer >= step)
                {
                    frameTimer -= step;
                    currentFrame++;
                    if (currentFrame >= frames.Length)
                    {
                        if (loop)
                        {
                            currentFrame = 0;
                        }
                        else
                        {
                            currentFrame = frames.Length - 1;
                            IsFinished = true;
                        }
                    }
                    if (spriteRenderer != null && frames[currentFrame] != null)
                    {
                        spriteRenderer.sprite = frames[currentFrame];
                    }
                }
            }

            if (enablePaperWobble)
            {
                if (isMoving)
                {
                    wobbleTimer += dt * wobbleSpeed;
                    float zRot = Mathf.Sin(wobbleTimer) * wobbleAngle;
                    transform.localRotation = Quaternion.Euler(0f, 0f, zRot);
                }
                else
                {
                    transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, dt * 12f);
                }
            }
        }
    }
}
