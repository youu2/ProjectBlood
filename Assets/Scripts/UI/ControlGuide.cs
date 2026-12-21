using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectBlood
{
    public sealed class ControlGuide : MonoBehaviour
    {
        [System.Serializable]
        private class Chapter
        {
            public Button tab;
            public GameObject page;
            public GameObject indicator;
        }

        [SerializeField] private RectTransform book;
        [SerializeField] private Chapter[] chapters;
        [SerializeField] private Button back;
        private bool previousPause;
        private int index;
        private RectTransform canvas;
        private Vector2 fittedSize;

        public bool Visible => gameObject.activeSelf;

        private void Awake()
        {
            back.onClick.AddListener(Close);
            for (int i = 0; i < chapters.Length; i++)
            {
                int chapter = i;
                chapters[i].tab.onClick.AddListener(() => Select(chapter));
            }
        }

        public void Open()
        {
            if (Visible) return;
            previousPause = Global.IsGamePaused;
            Global.IsGamePaused = true;
            canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            gameObject.SetActive(true);
            OnRectTransformDimensionsChange();
            Select(0);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!canvas || !isActiveAndEnabled) return;
            var size = canvas.rect.size;
            if (size == fittedSize || size.x <= 0 || size.y <= 0) return;
            fittedSize = size;
            var mask = (RectTransform)transform;
            // 暂停页的父节点仅 100x100。遮罩覆盖整个画布，内容按预制体尺寸等比缩小。
            float scale = Mathf.Min(1, size.x / book.rect.width, size.y / book.rect.height);
            mask.localScale = Vector3.one * scale;
            mask.sizeDelta = size / scale;
        }

        private void Select(int next)
        {
            index = (next + chapters.Length) % chapters.Length;
            for (int i = 0; i < chapters.Length; i++)
            {
                chapters[i].page.SetActive(i == index);
                chapters[i].indicator.SetActive(i == index);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) Select(index - 1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) Select(index + 1);
        }

        public void Close()
        {
            if (!Visible) return;
            gameObject.SetActive(false);
            Global.IsGamePaused = previousPause;
        }
    }
}
