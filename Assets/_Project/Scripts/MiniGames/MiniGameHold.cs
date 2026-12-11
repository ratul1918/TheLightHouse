using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLightHouse
{
    internal sealed class MiniGameHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        internal bool Held { get; private set; }
        public void OnPointerDown(PointerEventData data) => Held = data.button == PointerEventData.InputButton.Left;
        public void OnPointerUp(PointerEventData data) => Held = false;
        public void OnPointerExit(PointerEventData data) => Held = false;
        void OnDisable() => Held = false;
    }
}
