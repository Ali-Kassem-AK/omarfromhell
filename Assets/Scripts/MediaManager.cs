using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;

namespace OmarFromHell
{
    public class MediaManager : MonoBehaviour
    {
        public static MediaManager Instance { get; private set; }
        public static bool IsVideoPlaying { get; private set; }
        public static bool IsFullScreenVideoPlaying => IsVideoPlaying && Instance != null && Instance.videoFullScreen;

        public float normalMusicVolume = 0.42f;
        public float duckedMusicVolume = 0.22f;

        private AudioSource bgmSource;
        private AudioSource voiceSource;
        private AudioSource sfxSource;
        private VideoPlayer videoPlayer;
        private Texture2D blackTex;
        private Texture2D borderTex;
        private bool videoFullScreen;
        private Action onVideoDone;

        private string[] prankVideos = Array.Empty<string>();
        private string[] caughtVideos = Array.Empty<string>();
        private int prankIndex;
        private int caughtIndex;
        private int chaseVoiceIndex;

        public void ResetOrder() { prankIndex = 0; caughtIndex = 0; }

        public static void EnsureInstance()
        {
            if (Instance != null) return;
            var go = new GameObject("MediaManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MediaManager>();
        }

        private void Awake()
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = normalMusicVolume;

            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            var music = Resources.Load<AudioClip>("Audio/Music/BackgroundMusic");
            if (music != null) { bgmSource.clip = music; bgmSource.Play(); }

            blackTex = MakeTex(Color.black);
            borderTex = MakeTex(new Color(0.95f, 0.75f, 0.2f, 1f));

            videoPlayer = gameObject.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.renderMode = VideoRenderMode.APIOnly;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.loopPointReached += _ => StopVideo();
            videoPlayer.errorReceived += (_, __) => StopVideo();

            prankVideos = LoadVideoList("Videos/Pranks");
            caughtVideos = LoadVideoList("Videos/CaughtByOmar");
        }

        private string[] LoadVideoList(string subFolder)
        {
            string dir = Path.Combine(Application.streamingAssetsPath, subFolder);
            return Directory.Exists(dir)
                ? Directory.GetFiles(dir, "*.mp4").OrderBy(OrdinalRank).ThenBy(f => f).ToArray()
                : Array.Empty<string>();
        }

        private static int OrdinalRank(string path)
        {
            string n = Path.GetFileName(path).ToLowerInvariant();
            if (n.Contains("first")) return 1;
            if (n.Contains("second")) return 2;
            if (n.Contains("third")) return 3;
            if (n.Contains("fourth")) return 4;
            if (n.Contains("fifth")) return 5;
            return 99;
        }

        private void Update()
        {
            if (bgmSource.clip != null && !bgmSource.isPlaying) bgmSource.Play();

            float targetVol = IsVideoPlaying ? duckedMusicVolume : normalMusicVolume;
            bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, targetVol, 2.5f * Time.unscaledDeltaTime);

            if (IsVideoPlaying && Input.GetKeyDown(KeyCode.Space))
                StopVideo();
        }

        public void PlayVoice(string character, string category)
        {
            if (IsFullScreenVideoPlaying) return;
            var all = Resources.LoadAll<AudioClip>($"Audio/Voices/{character}");
            if (all == null || all.Length == 0) return;

            string key = category == "Chase" ? "run" : (category == "LostSight" ? "sight" : "prank");
            var matches = all.Where(c => c.name.ToLowerInvariant().Contains(key)).OrderBy(c => c.name).ToArray();
            var pool = matches.Length > 0 ? matches : all;

            var clip = category == "Chase" ? pool[chaseVoiceIndex++ % pool.Length] : pool[0];
            voiceSource.Stop();
            voiceSource.PlayOneShot(clip, 1f);
        }

        public void PlayFoley(string kind)
        {
            if (IsVideoPlaying) return;
            float freq = kind switch
            {
                "soap" => 260f, "confetti" => 520f, "tea" => 380f, "horn" => 440f,
                "alarm" => 880f, "unlock" => 660f, "locked" => 140f, "slap" => 190f, _ => 330f
            };
            sfxSource.PlayOneShot(SynthesizeTone(freq, 0.22f), 0.7f);
        }

        public void PlayNextPrankVideo()
        {
            if (prankVideos.Length == 0) return;
            PlayVideo(prankVideos[prankIndex++ % prankVideos.Length], false, null);
        }

        public void PlayNextCaughtVideo()
        {
            if (caughtVideos.Length == 0) return;
            PlayVideo(caughtVideos[caughtIndex++ % caughtVideos.Length], true, null);
        }

        public void PlayEndingVideo(Action onDone)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Videos/Ending/Ending.mp4");
            if (File.Exists(path)) PlayVideo(path, true, onDone);
            else onDone?.Invoke();
        }

        private void PlayVideo(string path, bool fullScreen, Action callback)
        {
            voiceSource.Stop();
            sfxSource.Stop();
            IsVideoPlaying = true;
            videoFullScreen = fullScreen;
            onVideoDone = callback;
            if (fullScreen) Time.timeScale = 0f;

            videoPlayer.url = path;
            videoPlayer.Play();
        }

        private void StopVideo()
        {
            if (!IsVideoPlaying) return;
            videoPlayer.Stop();
            IsVideoPlaying = false;
            if (videoFullScreen && GameManager.Instance != null && !GameManager.Instance.isGameOver)
                Time.timeScale = 1f;

            var cb = onVideoDone;
            onVideoDone = null;
            cb?.Invoke();
        }

        private void OnGUI()
        {
            if (!IsVideoPlaying) return;
            GUI.depth = -100;

            Texture tex = (videoPlayer != null && videoPlayer.isPrepared) ? videoPlayer.texture : null;

            if (videoFullScreen)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTex);
                if (tex != null && tex.width > 0 && tex.height > 0)
                    GUI.DrawTexture(FitRect(Screen.width, Screen.height, (float)tex.width / tex.height), tex, ScaleMode.StretchToFill);
                DrawSkipBadge(Screen.width - 142f, 12f);
                return;
            }

            if (tex == null || tex.width <= 0 || tex.height <= 0) return;

            float aspect = (float)tex.width / tex.height;
            float maxH = Mathf.Clamp(Screen.height * 0.42f, 180f, 340f);
            float maxW = Mathf.Min(Screen.width * 0.34f, 380f);
            float h = maxH;
            float w = h * aspect;
            if (w > maxW) { w = maxW; h = w / aspect; }

            Rect frame = new Rect(14f, 138f, w, h);
            GUI.DrawTexture(new Rect(frame.x - 3f, frame.y - 3f, frame.width + 6f, frame.height + 6f), borderTex);
            GUI.DrawTexture(frame, tex, ScaleMode.StretchToFill);
            DrawSkipBadge(frame.xMax - 132f, frame.y + 6f);
        }

        private static Rect FitRect(float areaW, float areaH, float aspect)
        {
            float w = areaW;
            float h = w / aspect;
            if (h > areaH) { h = areaH; w = h * aspect; }
            return new Rect((areaW - w) * 0.5f, (areaH - h) * 0.5f, w, h);
        }

        private void DrawSkipBadge(float x, float y)
        {
            Rect r = new Rect(x, y, 126f, 24f);
            GUI.DrawTexture(r, blackTex);
            var style = new GUIStyle(GUI.skin.label)
            {
                font = GameHUD.GetArabicFont(),
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = new Color(1f, 0.85f, 0.35f);
            GUI.Label(r, GameHUD.Ar("[SPACE] تخطي"), style);
        }

        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static AudioClip SynthesizeTone(float freq, float duration)
        {
            int sr = 44100;
            int count = Mathf.RoundToInt(sr * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float env = 1f - (float)i / count;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * i / sr) * env * 0.45f;
            }
            var clip = AudioClip.Create("Foley", count, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
