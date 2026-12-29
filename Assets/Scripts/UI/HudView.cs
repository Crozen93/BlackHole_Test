using UnityEngine;
using UnityEngine.UI;

namespace BlackHoleGame
{
    // Level number, score and the pause button. Only shows what GameSession tells.
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text levelText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Button pauseButton;

        private GameSession session;

        private void Start()
        {
            session = GameSession.Instance;
            levelText.text = "LVL " + session.LevelNumber;
            ShowScore(session.Score.Score);

            session.Score.Changed += ShowScore;
            session.StateChanged += OnStateChanged;
            pauseButton.onClick.AddListener(session.Pause);
        }

        // GameSession can live a bit longer than the view, so the events have to be removed.
        private void OnDestroy()
        {
            if (session == null) return;

            session.Score.Changed -= ShowScore;
            session.StateChanged -= OnStateChanged;
        }

        private void ShowScore(int score) => scoreText.text = score.ToString();

        private void OnStateChanged(GameState state) => pauseButton.interactable = state == GameState.Playing;
    }
}
