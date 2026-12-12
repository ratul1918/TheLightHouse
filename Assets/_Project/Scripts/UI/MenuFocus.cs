using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(Button))]
    internal sealed class MenuFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField,Range(18,30)] int fontSize = 25;
        GameObject highlight;
        Button button;
        bool hover, selected;

        void Awake()
        {
            button = GetComponent<Button>();
            var label = GetComponentInChildren<Text>();
            if (label)
            {
                label.fontSize = fontSize;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.resizeTextMaxSize = fontSize;
                label.color = Color.white;
            }
            var border = DeviceSkin.Rect(transform,"Selection",Vector2.zero,Vector2.one,new(-21,0),new(45,0));
            border.SetAsFirstSibling();
            KeeperBanner.Mount(border,KeeperBanner.Style.Notice);
            highlight = border.gameObject;
            selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
        }

        void Refresh() => highlight.SetActive(button.IsInteractable() && (hover || selected));
        public void OnPointerEnter(PointerEventData data) { hover = true; Refresh(); }
        public void OnPointerExit(PointerEventData data) { hover = false; Refresh(); }
        public void OnSelect(BaseEventData data) { selected = true; Refresh(); }
        public void OnDeselect(BaseEventData data) { selected = false; Refresh(); }
        void OnDisable() { hover = selected = false; if (highlight) highlight.SetActive(false); }
    }
}
