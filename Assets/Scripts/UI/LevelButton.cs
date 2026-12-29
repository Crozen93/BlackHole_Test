using System;
using UnityEngine;
using UnityEngine.UI;

namespace BlackHoleGame
{
    // One cell in the list of levels: number, stars or a lock. What to do on click is up to LevelSelectView.
    public sealed class LevelButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text numberText;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private Image[] stars;
        [SerializeField] private Color starColor = Color.yellow;
        [SerializeField] private Color emptyStarColor = Color.gray;

        private int levelIndex;

        public event Action<int> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(levelIndex));
        }

        public void Show(int index)
        {
            levelIndex = index;
            bool isOpened = LevelProgress.IsOpened(index);
            int starCount = LevelProgress.GetStars(index);

            button.interactable = isOpened;
            numberText.text = (index + 1).ToString();
            numberText.gameObject.SetActive(isOpened);
            lockIcon.SetActive(!isOpened);
            for (int i = 0; i < stars.Length; i++) stars[i].color = i < starCount ? starColor : emptyStarColor;
        }
    }
}
