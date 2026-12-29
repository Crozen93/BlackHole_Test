using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackHoleGame
{
    // The heart of the game scene and the only singleton: builds the level, keeps the game state,
    // pause and score, decides when the level is won or lost.
    // It knows nothing about the UI, the views listen to StateChanged and Score.Changed.
    // Runs first (-100), so Instance is ready before any other script asks for it.
    [DefaultExecutionOrder(-100)]
    [NoAutoStaticsCleanup]
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        [SerializeField] private LevelSequence levels;
        [SerializeField] private Transform levelRoot;
        [SerializeField] private ScrollRig scrollRig;
        [SerializeField] private Balloon balloon;
        [SerializeField] private BlackHole hole;
        [SerializeField] private AbsorptionSystem absorption;
        [SerializeField] private float restartDelay = 0.35f;
        [SerializeField] private float nextLevelDelay = 1f;

        [Header("Stars: part of the obstacles that has to be absorbed")]
        [SerializeField, Range(0f, 1f)] private float twoStars = 0.45f;
        [SerializeField, Range(0f, 1f)] private float threeStars = 0.65f;

        // The level is won when the balloon gets to this height.
        private float finishY;
        // Both are needed only to count the stars.
        private int fragmentCount;
        private int absorbedCount;

        public GameState State { get; private set; } = GameState.Playing;
        public LevelConfig Level { get; private set; }
        public ScoreKeeper Score { get; private set; }
        public int LevelNumber => GameProgress.LevelIndex + 1;

        public event Action<GameState> StateChanged;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            Score = new ScoreKeeper(GameProgress.StartScore);

            Level = levels.GetLevel(GameProgress.LevelIndex);
            finishY = LevelBuilder.Build(Level, scrollRig.transform.position.y, levelRoot);
            scrollRig.Speed = Level.scrollSpeed;
            foreach (FragmentedObstacle obstacle in FragmentedObstacle.Active) fragmentCount += obstacle.Fragments.Count;
        }

        private void OnEnable()
        {
            balloon.Popped += Lose;
            absorption.FragmentAbsorbed += OnFragmentAbsorbed;
        }

        private void OnDisable()
        {
            balloon.Popped -= Lose;
            absorption.FragmentAbsorbed -= OnFragmentAbsorbed;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (State == GameState.Playing && balloon.transform.position.y >= finishY) Win();
        }

        // The player switched to another app or got a call.
        private void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        // timeScale stops everything that uses deltaTime: scrolling, obstacles, flying pieces.
        public void Pause()
        {
            if (State != GameState.Playing) return;

            Time.timeScale = 0f;
            hole.InputEnabled = false;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;

            Time.timeScale = 1f;
            hole.InputEnabled = true;
            SetState(GameState.Playing);
        }

        // Reloads the whole scene, so nothing has to be reset by hand.
        // GameProgress tells which level to build after the reload.
        public void Restart()
        {
            Score.SaveBest();
            SceneManager.LoadScene(SceneNames.GamePlay);
        }

        public void ExitToMenu()
        {
            Score.SaveBest();
            SceneManager.LoadScene(SceneNames.Menu);
        }

        // GameProgress already points to the next level here, so Restart loads the next one.
        private void Win()
        {
            Score.SaveBest();
            LevelProgress.Complete(GameProgress.LevelIndex, CountStars());
            GameProgress.CompleteLevel(Score.Score);
            hole.InputEnabled = false;
            SetState(GameState.Won);
            Invoke(nameof(Restart), nextLevelDelay);
        }

        private void Lose()
        {
            if (State != GameState.Playing) return;

            scrollRig.Speed = 0f;
            hole.InputEnabled = false;
            SetState(GameState.Lost);
            Invoke(nameof(Restart), restartDelay);
        }

        private void OnFragmentAbsorbed()
        {
            if (State != GameState.Playing) return;

            absorbedCount++;
            Score.Add(1);
        }

        private int CountStars()
        {
            float part = (float)absorbedCount / Mathf.Max(1, fragmentCount);
            if (part >= threeStars) return 3;
            return part >= twoStars ? 2 : 1;
        }

        private void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
