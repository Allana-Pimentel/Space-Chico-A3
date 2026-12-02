using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceChico
{
    public enum GameState { Playing, Cutscene, Paused, LevelComplete, GameOver }

    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public string levelName = "Pântano Bioluminescente";
        public string menuSceneName = "00_Intro";
        public PlayerController player;
        public HUD hud;
        public PauseMenuUI pauseMenuUI;
        public GameOverUI gameOverUI;
        public LevelCompleteUI levelCompleteUI;

        public GameState State { get; private set; } = GameState.Playing;
        public event Action<GameState> StateChanged;
        public float LevelTime { get; private set; }
        public bool IsGameplayRunning => State == GameState.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureValidScene()
        {
            string s = SceneManager.GetActiveScene().name;
            if (s != "00_Intro" && s != "01_Pantano") SceneManager.LoadScene("01_Pantano");
        }

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Layers.ApplyCollisionMatrix();
            LevelExpander.ExpandIfPantano();

            if (pauseMenuUI == null) pauseMenuUI = FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (gameOverUI == null) gameOverUI = FindAnyObjectByType<GameOverUI>(FindObjectsInactive.Include);
            if (levelCompleteUI == null) levelCompleteUI = FindAnyObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);
            if (hud == null) hud = FindAnyObjectByType<HUD>(FindObjectsInactive.Include);
            if (player == null) player = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);

            var ship = GameObject.Find("Prop_CrashedShip");
            if (ship != null)
            {
                ship.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
                ship.transform.position = new Vector3(-3.8f, 1.15f, 0f);
                if (ship.GetComponent<CrashedShipSmoke>() == null)
                    ship.AddComponent<CrashedShipSmoke>();
            }

            var spores = GameObject.Find("AmbientSpores");
            if (spores != null) Destroy(spores);
        }

        void Start()
        {
            if (pauseMenuUI == null) pauseMenuUI = FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (gameOverUI == null) gameOverUI = FindAnyObjectByType<GameOverUI>(FindObjectsInactive.Include);
            if (levelCompleteUI == null) levelCompleteUI = FindAnyObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);

            if (IntroShipCutscene.DeveTocarIntro())
                gameObject.AddComponent<IntroShipCutscene>().IniciarCutscene();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (State == GameState.Paused)
            {
                if (GameInput.Pressed(GameAction.Pause)) Resume();
                return;
            }
            if (State != GameState.Playing) return;
            LevelTime += Time.deltaTime;
            if (GameInput.Pressed(GameAction.Pause)) Pause();
        }

        public void SetState(GameState s)
        {
            State = s;
            Time.timeScale = (s == GameState.Playing || s == GameState.Cutscene) ? 1f : 0f;
            StateChanged?.Invoke(s);
        }

        public void Pause()
        {
            if (State == GameState.Playing)
            {
                if (pauseMenuUI == null) pauseMenuUI = FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
                SetState(GameState.Paused);
                AudioManager.Play(Sfx.UiOpen);
                if (pauseMenuUI != null) pauseMenuUI.Open();
            }
        }

        public void Resume()
        {
            if (State == GameState.Paused)
            {
                if (pauseMenuUI != null) pauseMenuUI.Close();
                AudioManager.Play(Sfx.UiClose);
                SetState(GameState.Playing);
            }
        }

        public void CompleteLevel()
        {
            if (State == GameState.LevelComplete) return;
            StartCoroutine(RotinaComemoracaoVitoria());
        }

        IEnumerator RotinaComemoracaoVitoria()
        {
            
            State = GameState.Cutscene;
            Time.timeScale = 1f;
            StateChanged?.Invoke(State);
            AudioManager.Play(Sfx.LevelComplete);
            if (player != null) ProgressData.TotalCrystals = player.Stats.Crystals;
            ProgressData.CrystalsAtLevelStart = ProgressData.TotalCrystals;

            yield return new WaitForSeconds(2.1f);

            if (levelCompleteUI == null) levelCompleteUI = FindAnyObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);
            SetState(GameState.LevelComplete);
            if (levelCompleteUI != null && player != null)
                levelCompleteUI.Show(levelName, player.Stats.Crystals, LevelTime, player.Stats.MaxLife);
        }

        public void TriggerGameOver(string reason)
        {
            if (State == GameState.GameOver) return;
            if (gameOverUI == null) gameOverUI = FindAnyObjectByType<GameOverUI>(FindObjectsInactive.Include);
            SetState(GameState.GameOver);
            AudioManager.Play(Sfx.GameOver);
            if (gameOverUI != null) gameOverUI.Show(reason);
            else StartCoroutine(ReiniciarFaseAposMorte());
        }

        IEnumerator ReiniciarFaseAposMorte()
        {
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(1.1f);
            RestartLevel();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            ProgressData.TotalCrystals = ProgressData.CrystalsAtLevelStart;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        public void QuitToMenu() { Time.timeScale = 1f; SceneManager.LoadScene(menuSceneName); }
    }

    public class CrashedShipSmoke : MonoBehaviour
    {
        private static Sprite smokePuffSprite;
        private float spawnTimer;
        private Vector3 baseScale;

        private static Sprite GetPuffSprite()
        {
            if (smokePuffSprite != null) return smokePuffSprite;
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s * 0.5f) / (s * 0.45f);
                    float dy = (y - s * 0.5f) / (s * 0.45f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(0.84f, 0.82f, 0.94f, a * a));
                }
            }
            tex.Apply();
            smokePuffSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return smokePuffSprite;
        }

        void Start() => baseScale = transform.localScale;

        void Update()
        {
            float s = 1f + Mathf.Sin(Time.time * 4.5f) * 0.008f;
            transform.localScale = new Vector3(baseScale.x * s, baseScale.y * (2f - s), 1f);

            if ((spawnTimer -= Time.deltaTime) <= 0f)
            {
                spawnTimer = 0.24f;
                StartCoroutine(AnimateSmokePuff());
            }
        }

        IEnumerator AnimateSmokePuff()
        {
            var puff = new GameObject("ShipSmokePuff");
            var sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = GetPuffSprite();
            sr.sortingOrder = 16;

            Vector3 startPos = transform.position + new Vector3(
                UnityEngine.Random.Range(1.35f, 2.05f),
                UnityEngine.Random.Range(0.55f, 1.05f),
                0f
            );
            puff.transform.position = startPos;

            float life = UnityEngine.Random.Range(1.4f, 2.0f);
            float driftX = UnityEngine.Random.Range(0.25f, 0.75f);
            float riseY = UnityEngine.Random.Range(1.4f, 2.2f);
            float startScale = UnityEngine.Random.Range(0.45f, 0.7f);
            float endScale = startScale * UnityEngine.Random.Range(1.9f, 2.5f);

            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                if (puff == null) yield break;
                float p = t / life;
                float sway = Mathf.Sin(p * Mathf.PI * 2.5f) * 0.22f;
                puff.transform.position = startPos + new Vector3(driftX * p + sway, riseY * p, 0f);
                float sc = Mathf.Lerp(startScale, endScale, p);
                puff.transform.localScale = new Vector3(sc, sc, 1f);

                float alpha = Mathf.Sin(p * Mathf.PI) * 0.65f * (1f - p * 0.4f);
                sr.color = new Color(0.85f, 0.83f, 0.95f, alpha);
                yield return null;
            }

            if (puff != null) Destroy(puff);
        }
    }
}
