using UnityEngine;
using UnityEngine.UI;

namespace BlackHoleGame
{
    // Pause window. The buttons call GameSession, the panel follows the state of the game.
    public sealed class PauseView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;

        private GameSession session;

        private void Start()
        {
            session = GameSession.Instance;
            session.StateChanged += OnStateChanged;
            resumeButton.onClick.AddListener(session.Resume);
            restartButton.onClick.AddListener(session.Restart);
            menuButton.onClick.AddListener(session.ExitToMenu);
            panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (session != null) session.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState state) => panel.SetActive(state == GameState.Paused);
    }
}
