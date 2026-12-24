using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Audio
{
    /// <summary>
    /// Synthesizes all placeholder SFX and the airport terminal ambient bed at runtime
    /// with AudioClip.Create (5 ms fade-in/out envelopes so nothing clicks).
    /// Uses a static gain layer (MusicVol / SFXVol) so settings sliders work immediately
    /// even without manually authored AudioMixer groups in the Editor window.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        [Range(0f, 1f)] public float musicVolume = 0.55f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;

        public AudioSource AmbientSource => ambientSource;
        public AudioSource SfxSource => sfxSource;

        private AudioSource ambientSource;
        private AudioSource sfxSource;

        private AudioClip ambientClip;
        private AudioClip bumpClip;
        private AudioClip slipClip;
        private AudioClip flushClip;
        private AudioClip urgentClip;
        private AudioClip winClip;
        private AudioClip loseClip;
        private AudioClip clickClip;
        private AudioClip startClip;

        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            musicVolume = PlayerPrefs.GetFloat("LP_MusicVol", 0.55f);
            sfxVolume = PlayerPrefs.GetFloat("LP_SFXVol", 0.8f);

            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;
            ambientSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.playOnAwake = false;

            GenerateClips();
            ambientSource.clip = ambientClip;
            ApplyVolumes();
            ambientSource.Play();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("LP_MusicVol", musicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("LP_SFXVol", sfxVolume);
            ApplyVolumes();
        }

        public void ApplyVolumes()
        {
            float duck = (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Paused) ? 0.5f : 1f;
            if (ambientSource != null) ambientSource.volume = musicVolume * 0.28f * duck;
            if (sfxSource != null) sfxSource.volume = sfxVolume;
        }

        public void PlayClick() => PlayOneShot(clickClip, 0.45f, 0.06f);
        public void PlayStart() => PlayOneShot(startClip, 0.65f, 0f);
        public void PlayBump() => PlayOneShot(bumpClip, 0.85f, 0.08f);
        public void PlaySlip() => PlayOneShot(slipClip, 0.7f, 0.08f);
        public void PlayFlush() => PlayOneShot(flushClip, 0.75f, 0.04f);
        public void PlayUrgent() => PlayOneShot(urgentClip, 0.6f, 0.05f);
        public void PlayWin() => PlayOneShot(winClip, 0.8f, 0f);
        public void PlayLose() => PlayOneShot(loseClip, 0.85f, 0f);

        private void PlayOneShot(AudioClip clip, float gain, float pitchJitter)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitchJitter > 0f ? Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
            sfxSource.volume = sfxVolume * gain;
            sfxSource.PlayOneShot(clip);
        }

        private void GenerateClips()
        {
            ambientClip = MakeAirportHum(5.0f);
            bumpClip = MakeSweep(0.18f, 190f, 58f, square: false, noiseMix: 0.35f);
            slipClip = MakeSweep(0.32f, 620f, 1280f, square: false, noiseMix: 0.08f);
            flushClip = MakeFilteredNoise(0.85f, 0.08f);
            urgentClip = MakeNotes(new[] { 784f, 988f }, 0.09f, 0.02f);
            winClip = MakeNotes(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.13f, 0.03f);
            loseClip = MakeNotes(new[] { 349.23f, 329.63f, 311.13f, 277.18f }, 0.22f, 0.02f);
            clickClip = MakeFilteredNoise(0.022f, 0.45f);
            startClip = MakeSweep(0.14f, 520f, 880f, square: false, noiseMix: 0.05f);
        }

        private AudioClip MakeAirportHum(float seconds)
        {
            int count = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[count];
            float brown = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float white = Random.Range(-1f, 1f);
                brown = Mathf.Clamp((brown + white * 0.04f) * 0.992f, -1f, 1f);
                float swell = Mathf.Sin(t * Mathf.PI * 2f / seconds) * 0.25f + 0.75f;
                float tone = Mathf.Sin(t * 2f * Mathf.PI * 110f) * 0.08f;
                data[i] = (brown * 0.6f + tone) * swell;
            }
            ApplyEnvelope(data, 0.04f);
            var clip = AudioClip.Create("AirportAmbient", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSweep(float seconds, float f0, float f1, bool square, float noiseMix)
        {
            int count = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float freq = Mathf.Lerp(f0, f1, u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float sig = square ? Mathf.Sign(Mathf.Sin(phase)) : Mathf.Sin(phase);
                float noise = Random.Range(-1f, 1f) * noiseMix;
                float decay = 1f - u;
                data[i] = (sig * (1f - noiseMix) + noise) * decay * decay;
            }
            ApplyEnvelope(data, 0.005f);
            var clip = AudioClip.Create("Sweep", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeFilteredNoise(float seconds, float smoothing)
        {
            int count = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[count];
            float last = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float n = Random.Range(-1f, 1f);
                last = Mathf.Lerp(last, n, smoothing);
                float env = Mathf.Sin(u * Mathf.PI);
                data[i] = last * env;
            }
            ApplyEnvelope(data, 0.005f);
            var clip = AudioClip.Create("NoiseBurst", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNotes(float[] freqs, float noteLen, float overlap)
        {
            float step = Mathf.Max(0.02f, noteLen - overlap);
            float total = step * (freqs.Length - 1) + noteLen;
            int count = Mathf.CeilToInt(SampleRate * total);
            float[] data = new float[count];

            for (int n = 0; n < freqs.Length; n++)
            {
                int start = Mathf.FloorToInt(n * step * SampleRate);
                int len = Mathf.CeilToInt(noteLen * SampleRate);
                float phase = 0f;
                for (int i = 0; i < len && start + i < count; i++)
                {
                    float u = (float)i / len;
                    phase += (2f * Mathf.PI * freqs[n]) / SampleRate;
                    float env = Mathf.Min(1f, u * 12f) * (1f - u * 0.75f);
                    float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.15f;
                    data[start + i] = Mathf.Clamp(data[start + i] + wave * env * 0.6f, -1f, 1f);
                }
            }
            ApplyEnvelope(data, 0.005f);
            var clip = AudioClip.Create("Notes", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void ApplyEnvelope(float[] data, float fadeSeconds)
        {
            int fadeSamples = Mathf.Min(data.Length / 4, Mathf.Max(1, Mathf.RoundToInt(fadeSeconds * SampleRate)));
            for (int i = 0; i < fadeSamples; i++)
            {
                float g = (float)i / fadeSamples;
                data[i] *= g;
                data[data.Length - 1 - i] *= g;
            }
        }
    }
}
