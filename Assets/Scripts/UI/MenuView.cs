using UnityEngine;
using UnityEngine.UI;

namespace BlackHoleGame
{
    // First screen: the best score and the START button that opens the list of levels.
    public sealed class MenuView : MonoBehaviour
    {
        [SerializeField] private Text bestScoreText;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject mainScreen;
        [SerializeField] private GameObject levelScreen;

        private void Start()
        {
            bestScoreText.text = "BEST " + ScoreKeeper.BestScore;
            startButton.onClick.AddListener(OpenLevels);
        }

        private void OpenLevels()
        {
            mainScreen.SetActive(false);
            levelScreen.SetActive(true);
        }
    }
}
