using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class TorchControlsHint : MonoBehaviour
    {
        [SerializeField] private Vector2 hintSize = new Vector2(350f, 30f);
        [SerializeField] private Vector2 margin = new Vector2(-24f, 24f);
        private GameObject _canvas;
        private bool _reading;
        private Text hint;
        private InputAction flashlight;
        private void Awake()
        {
            _canvas = new GameObject("Torch controls", typeof(Canvas), typeof(CanvasScaler));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = _canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = .5f;
            var label = new GameObject("Hint", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(_canvas.transform, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = hintSize; rect.anchoredPosition = margin;
            hint = label.GetComponent<Text>();
            hint.font = Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.fontSize = 20;
            hint.supportRichText = true;
            hint.alignment = TextAnchor.MiddleRight;
            hint.raycastTarget = false;
            hint.color = new Color32(0xD8,0xD4,0xC9,0xFF);
            flashlight = Resources.Load<InputActionAsset>("InputSystem_Actions")?.FindActionMap("Player")?.FindAction("Flashlight");
            RefreshBinding();
            label.AddComponent<Shadow>().effectDistance = new Vector2(1f, -1f);
        }
        private void OnEnable()
        {
            GameEvents.ReadingStateChanged += Reading;
            InputRebindManager.OnBindingsChanged += RefreshBinding;
            RefreshBinding();
        }

        private void OnDisable()
        {
            GameEvents.ReadingStateChanged -= Reading;
            InputRebindManager.OnBindingsChanged -= RefreshBinding;
            if (_canvas) _canvas.SetActive(false);
        }

        private void RefreshBinding()
        {
            if (!hint) return;
            string key = flashlight?.GetBindingDisplayString(group: "Keyboard&Mouse");
            hint.text = string.IsNullOrEmpty(key) ? "Pocket torch" : $"<color=#E7BE75>[ {key} ]</color>   Pocket torch";
        }
        private void Reading(ReadingStateChangedEvent e) => _reading = e.IsReading;
        FPVFlashlightHandsController hands;
        void Start() => hands = FindAnyObjectByType<FPVFlashlightHandsController>();
        private void Update() => _canvas.SetActive(hands && hands.IsEquipped && !_reading && Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked);
    }
}
