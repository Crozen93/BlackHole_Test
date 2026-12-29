using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlackHoleGame
{
    // Pages with level buttons. The last page is the one with the newest opened level.
    public sealed class LevelSelectView : MonoBehaviour
    {
        [SerializeField] private LevelButton[] levelButtons;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject mainScreen;

        private int page;

        // Pages with closed levels only are not shown.
        private int LastPage => (LevelProgress.OpenedCount - 1) / levelButtons.Length;

        private void Awake()
        {
            foreach (LevelButton levelButton in levelButtons) levelButton.Clicked += StartLevel;
            previousButton.onClick.AddListener(() => ShowPage(page - 1));
            nextButton.onClick.AddListener(() => ShowPage(page + 1));
            closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => ShowPage(LastPage);

        private void ShowPage(int newPage)
        {
            page = Mathf.Clamp(newPage, 0, LastPage);
            for (int i = 0; i < levelButtons.Length; i++) levelButtons[i].Show(page * levelButtons.Length + i);

            previousButton.gameObject.SetActive(page > 0);
            nextButton.gameObject.SetActive(page < LastPage);
        }

        private void StartLevel(int levelIndex)
        {
            GameProgress.StartFrom(levelIndex);
            SceneManager.LoadScene(SceneNames.GamePlay);
        }

        private void Close()
        {
            gameObject.SetActive(false);
            mainScreen.SetActive(true);
        }
    }
}
