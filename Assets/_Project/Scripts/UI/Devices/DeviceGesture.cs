using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLightHouse
{
    public sealed class DeviceGesture : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IScrollHandler
    {
        internal DevicePopup Popup { get; set; }
        internal int Wheel { get; set; } = -1;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Popup.PointerDown((RectTransform)transform, eventData, Wheel);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Popup.PointerUp();
        }

        public void OnDrag(PointerEventData eventData) => Popup.Drag((RectTransform)transform, eventData);
        public void OnScroll(PointerEventData eventData) => Popup.Scroll(eventData.scrollDelta.y, Wheel);
    }
}
