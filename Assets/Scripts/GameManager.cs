using UnityEngine;
using UnityEngine.SceneManagement;

namespace OmarFromHell
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public float timeRemaining = 300f;
        public int lives = 3;
        public int score;
        public int pranksCompleted;
        public int totalPranks = 5;

        public bool isPlaying { get; private set; }
        public bool isPaused { get; private set; }
        public bool isGameOver { get; private set; }
        public bool isVictory { get; private set; }
        public bool isIntroActive { get; private set; }
        public bool isMenuScene { get; private set; }

        public PlayerController Player { get; private set; }
        public EnemyAI Enemy { get; private set; }
        public PrankSystem Pranks { get; private set; }
        public EscapeExitDoor ExitDoor { get; private set; }
        public GameHUD Hud { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapScene()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureInScene();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) => EnsureInScene();

        private static void EnsureInScene()
        {
            if (FindAnyObjectByType<GameManager>() != null) return;
            new GameObject("GameManager").AddComponent<GameManager>();
        }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            isMenuScene = SceneManager.GetActiveScene().name != "OmarFaragHouse";
            foreach (var oldCanvas in FindObjectsByType<Canvas>())
                oldCanvas.gameObject.SetActive(false);

            if (isMenuScene)
            {
                Hud = gameObject.AddComponent<GameHUD>();
                return;
            }
            WireSceneSystems();
        }

        private void Start()
        {
            MediaManager.EnsureInstance();
            if (!isMenuScene)
            {
                MediaManager.Instance?.ResetOrder();
                BeginClosetIntro();
            }
        }

        private void WireSceneSystems()
        {
            var playerObj = GameObject.Find("OmOmar");
            if (playerObj != null)
            {
                if (playerObj.GetComponent<CharacterRig>() == null) playerObj.AddComponent<CharacterRig>();
                Player = playerObj.GetComponent<PlayerController>() ?? playerObj.AddComponent<PlayerController>();
            }

            var enemyObj = GameObject.Find("OmarFarag");
            if (enemyObj != null)
            {
                if (enemyObj.GetComponent<CharacterRig>() == null) enemyObj.AddComponent<CharacterRig>();
                Enemy = enemyObj.GetComponent<EnemyAI>() ?? enemyObj.AddComponent<EnemyAI>();
            }

            Pranks = gameObject.AddComponent<PrankSystem>();
            Pranks.BindScenePranks();

            HouseInteractables.WireAllInScene();
            ExitDoor = EscapeExitDoor.EnsureDiningRoomExit();

            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraFollow>() == null)
                cam.gameObject.AddComponent<CameraFollow>().target = Player != null ? Player.transform : null;

            foreach (var oldCanvas in FindObjectsByType<Canvas>())
                oldCanvas.gameObject.SetActive(false);

            Hud = gameObject.AddComponent<GameHUD>();
        }

        private void BeginClosetIntro()
        {
            isPlaying = true;
            var introCloset = HidingWardrobe.FindByName("Wardrobe_1F_Hallway");
            if (introCloset != null && Player != null)
            {
                isIntroActive = true;
                introCloset.PlayIntroExit(Player, () => isIntroActive = false);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !isGameOver)
                TogglePause();

            if (!isPlaying || isPaused || isGameOver || isIntroActive) return;
            if (MediaManager.IsFullScreenVideoPlaying) return;

            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                EndGame(false);
            }
        }

        public void RegisterPrankCompleted(string prankName, int points)
        {
            pranksCompleted++;
            score += points;
            ExitDoor?.RefreshSign(pranksCompleted, totalPranks);
            Hud?.ShowToast($"تم مقلب {prankName}! (\u202A+{points}\u202C نقطة)");
            MediaManager.Instance?.PlayNextPrankVideo();

            if (pranksCompleted >= totalPranks)
            {
                ExitDoor?.Unlock();
                Hud?.ShowToast("خلصت كل المقالب! اهرب من باب السفرة!");
            }
        }

        public void OnPlayerCaught()
        {
            if (isGameOver) return;
            lives--;

            if (lives <= 0)
            {
                MediaManager.Instance?.PlayNextCaughtVideo();
                EndGame(false);
                return;
            }

            Player?.RespawnSafe();
            Enemy?.RespawnSafe();
            Physics.SyncTransforms();
            MediaManager.Instance?.PlayNextCaughtVideo();
        }

        public void OnPlayerEscaped()
        {
            if (isGameOver) return;
            score += Mathf.RoundToInt(timeRemaining * 5f);
            MediaManager.Instance?.PlayEndingVideo(() => EndGame(true));
        }

        public void EndGame(bool victory)
        {
            isGameOver = true;
            isVictory = victory;
            isPlaying = false;
            Time.timeScale = 0f;
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
        }

        public void RestartLevel()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static int GetFloorIndex(float y)
        {
            if (y < -2f) return 0; // Basement
            if (y < 2.2f) return 1; // 1F
            if (y < 6.2f) return 2; // 2F
            return 3; // 3F
        }

        public static string GetRoomName(Vector3 pos)
        {
            int floor = GetFloorIndex(pos.y);
            if (floor == 0) return "البدروم";
            if (floor == 1) return pos.x < -3.5f ? "الحمام (الدور 1)" : (pos.x > 3.5f ? "السفرة (الدور 1)" : "الطرقة الكبيرة (الدور 1)");
            if (floor == 2) return pos.x < 0f ? "الصالة (الدور 2)" : "المطبخ الكبير (الدور 2)";
            return pos.x < 0f ? "المكتب (الدور 3)" : "أوضة النوم (الدور 3)";
        }
    }
}
