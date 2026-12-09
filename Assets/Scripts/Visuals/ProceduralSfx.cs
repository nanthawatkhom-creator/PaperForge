using UnityEngine;

namespace PaperForge.Visuals
{
    // lightweight synth SFX generated in code so it works on WebGL easily
    public class ProceduralSfx : MonoBehaviour
    {
        public static ProceduralSfx Instance { get; private set; }

        private AudioSource sfxSource;
        private float lastHitTime = -1f;
        private float lastPickupTime = -1f;
        private float lastDartTime = -1f;
        public bool IsMuted { get; private set; }
        private AudioClip dartClip;
        private AudioClip scissorClip;
        private AudioClip craneClip;
        private AudioClip inkBoomClip;
        private AudioClip stampModClip;
        private AudioClip hitClip;
        private AudioClip pickupClip;
        private AudioClip dashClip;
        private AudioClip sealCompleteClip;
        private AudioClip levelUpClip;
        private AudioClip bossSlamClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = 0.45f;
            BuildAllClips();
        }

        private void BuildAllClips()
        {
            dartClip = CreateSweepClip("Dart", 0.08f, 680f, 340f, 0.25f, 0.15f);
            scissorClip = CreateSweepClip("Scissor", 0.12f, 1100f, 420f, 0.22f, 0.45f);
            craneClip = CreateSweepClip("Crane", 0.14f, 460f, 760f, 0.20f, 0.12f);
            inkBoomClip = CreateSweepClip("InkBoom", 0.24f, 180f, 52f, 0.40f, 0.55f);
            stampModClip = CreateSweepClip("StampMod", 0.10f, 220f, 390f, 0.30f, 0.20f);
            hitClip = CreateSweepClip("Hit", 0.07f, 280f, 120f, 0.28f, 0.30f);
            pickupClip = CreateChordClip("Pickup", 0.13f, new[] { 660f, 880f }, 0.22f);
            dashClip = CreateSweepClip("Dash", 0.15f, 320f, 640f, 0.22f, 0.50f);
            sealCompleteClip = CreateChordClip("SealDone", 0.45f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.30f);
            levelUpClip = CreateChordClip("LevelUp", 0.35f, new[] { 440f, 554.37f, 659.25f, 880f }, 0.28f);
            bossSlamClip = CreateSweepClip("BossSlam", 0.32f, 140f, 38f, 0.48f, 0.65f);
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (sfxSource != null) sfxSource.mute = IsMuted;
        }

        public void PlayDart()
        {
            if (Time.unscaledTime - lastDartTime < 0.045f) return;
            lastDartTime = Time.unscaledTime;
            PlayOneShotSafe(dartClip, 0.55f, Random.Range(0.94f, 1.08f));
        }
        public void PlayScissor() => PlayOneShotSafe(scissorClip, 0.65f, Random.Range(0.95f, 1.12f));
        public void PlayCrane() => PlayOneShotSafe(craneClip, 0.60f, Random.Range(0.95f, 1.10f));
        public void PlayInkBoom() => PlayOneShotSafe(inkBoomClip, 0.80f, Random.Range(0.88f, 1.05f));
        public void PlayStampMod() => PlayOneShotSafe(stampModClip, 0.70f, Random.Range(0.96f, 1.06f));
        public void PlayHit()
        {
            if (Time.unscaledTime - lastHitTime < 0.05f) return;
            lastHitTime = Time.unscaledTime;
            PlayOneShotSafe(hitClip, 0.50f, Random.Range(0.90f, 1.15f));
        }
        public void PlayPickup()
        {
            if (Time.unscaledTime - lastPickupTime < 0.045f) return;
            lastPickupTime = Time.unscaledTime;
            PlayOneShotSafe(pickupClip, 0.60f, Random.Range(0.96f, 1.12f));
        }
        public void PlayDash() => PlayOneShotSafe(dashClip, 0.7f, Random.Range(0.95f, 1.08f));
        public void PlaySealComplete() => PlayOneShotSafe(sealCompleteClip, 0.9f, 1.0f);
        public void PlayLevelUp() => PlayOneShotSafe(levelUpClip, 0.85f, 1.0f);
        public void PlayBossSlam() => PlayOneShotSafe(bossSlamClip, 0.95f, 0.95f);

        private void PlayOneShotSafe(AudioClip clip, float vol, float pitch)
        {
            if (IsMuted || sfxSource == null || clip == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, vol);
        }

        private AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float amp, float noiseMix)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(64, (int)(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 1.8f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = ((tone * (1f - noiseMix)) + (noise * noiseMix)) * env * amp;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateChordClip(string name, float duration, float[] freqs, float amp)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(64, (int)(sampleRate * duration));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.3f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float noteStart = f * 0.08f;
                    if (t >= noteStart)
                    {
                        float nt = t - noteStart;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * nt * duration);
                    }
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
