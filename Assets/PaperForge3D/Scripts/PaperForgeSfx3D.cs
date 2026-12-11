using UnityEngine;

namespace PaperForge.Visual3D
{
    public enum MusicTrackKind
    {
        None,
        MenuShop,
        Battle,
        Boss
    }

    public class PaperForgeSfx3D : MonoBehaviour
    {
        private AudioSource _sfxSrc;
        private AudioSource _bgmSrc;
        private PaperForgeAssetLibrary3D _lib;
        private MusicTrackKind _currentTrack = MusicTrackKind.None;

        // Fallback crisp chimes for pickup / shop / wave clear
        private AudioClip _pickupChime, _shopChime, _waveClearChime;

        private void Awake()
        {
            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.playOnAwake = false;
            _sfxSrc.spatialBlend = 0f;
            _sfxSrc.volume = 0.52f;

            _bgmSrc = gameObject.AddComponent<AudioSource>();
            _bgmSrc.playOnAwake = false;
            _bgmSrc.loop = true;
            _bgmSrc.spatialBlend = 0f;
            _bgmSrc.volume = 0.24f;

            _pickupChime    = MakeArpeggio(new[] { 783.99f, 1046.5f }, 0.055f, 0.24f);
            _shopChime      = MakeArpeggio(new[] { 587.33f, 783.99f, 1174.66f }, 0.065f, 0.26f);
            _waveClearChime = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.28f);
        }

        public void BindAssets(PaperForgeAssetLibrary3D lib)
        {
            _lib = lib;
        }

        public void SetMusic(MusicTrackKind kind)
        {
            if (_lib == null || _bgmSrc == null || _currentTrack == kind) return;
            _currentTrack = kind;

            AudioClip target = kind switch
            {
                MusicTrackKind.MenuShop => _lib.bgmMenuShop,
                MusicTrackKind.Battle   => _lib.bgmBattle,
                MusicTrackKind.Boss     => _lib.bgmBoss,
                _ => null
            };
            if (target == null) { _bgmSrc.Stop(); return; }
            if (_bgmSrc.clip == target && _bgmSrc.isPlaying) return;

            _bgmSrc.clip = target;
            _bgmSrc.volume = kind == MusicTrackKind.MenuShop ? 0.20f : (kind == MusicTrackKind.Boss ? 0.28f : 0.23f);
            _bgmSrc.Play();
        }

        // Distinct Per-Weapon & Per-Skill CC0 Combat Audio
        public void PlayBrushSlash(bool finisher) => PlayOne(finisher ? _lib?.sfxBrushFinisher : _lib?.sfxBrushSlash, finisher ? 0.88f : 0.96f, finisher ? 1.02f : 1.16f, finisher ? 0.72f : 0.56f);
        public void PlayPushpinShot()             => PlayOne(_lib?.sfxPushpinShot, 1.15f, 1.38f, 0.34f);
        public void PlayCraneLaunch()             => PlayOne(_lib?.sfxCraneLaunch, 1.02f, 1.22f, 0.52f);
        public void PlayMortarFire()              => PlayOne(_lib?.sfxMortarFire, 0.86f, 1.04f, 0.68f);
        public void PlayScissorSpin()             => PlayOne(_lib?.sfxScissorSpin, 0.94f, 1.08f, 0.74f);
        public void PlayInkBarrage()              => PlayOne(_lib?.sfxInkBarrage, 0.92f, 1.08f, 0.72f);
        public void PlayPaperStormUlt()           => PlayOne(_lib?.sfxPaperStormUlt, 0.95f, 1.05f, 0.85f);
        public void PlayArmorBreak()              => PlayOne(_lib?.sfxArmorBreak, 0.95f, 1.12f, 0.72f);
        public void PlayBossRoar()                => PlayOne(_lib?.sfxBossRoar, 0.76f, 0.88f, 0.82f);

        public void PlayCast()   => PlayBrushSlash(false);
        public void PlayHit()    => PlayOne(_lib?.sfxEnemyHit, 0.92f, 1.18f, 0.36f);
        public void PlayBoom()   => PlayOne(Random.value < 0.5f ? _lib?.sfxExplosion1 : _lib?.sfxExplosion2, 0.88f, 1.10f, 0.64f);
        public void PlayDash()   => PlayOne(_lib?.sfxDash, 1.05f, 1.22f, 0.48f);
        public void PlayPickup() => PlayOne(_pickupChime, 0.96f, 1.14f, 0.45f);
        public void PlayShop()   => PlayOne(_shopChime, 0.98f, 1.06f, 0.55f);
        public void PlayLevel()  => PlayOne(_waveClearChime, 1f, 1f, 0.62f);
        public void PlaySeal()   => PlayShop();
        public void PlaySlam()   => PlayOne(_lib?.sfxMortarFire, 0.72f, 0.86f, 0.72f);

        private void PlayOne(AudioClip clip, float minPitch, float maxPitch, float volScale = 0.6f)
        {
            if (_sfxSrc == null || clip == null) return;
            _sfxSrc.pitch = Random.Range(minPitch, maxPitch);
            _sfxSrc.PlayOneShot(clip, volScale);
        }

        private static AudioClip MakeArpeggio(float[] notes, float noteDur, float amp)
        {
            int sr = 22050;
            int per = Mathf.RoundToInt(sr * noteDur);
            float[] data = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            {
                float phase = 0f;
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)per;
                    float env = Mathf.Sin(t * Mathf.PI) * amp;
                    phase += (notes[k] * 2f * Mathf.PI) / sr;
                    data[k * per + i] = Mathf.Sin(phase) * env;
                }
            }
            var clip = AudioClip.Create("chime", data.Length, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
