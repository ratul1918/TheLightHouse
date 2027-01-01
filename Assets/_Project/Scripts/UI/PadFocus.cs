using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>Gives a controller somewhere to start. Every menu was built for a pointer, so nothing in it was ever chosen first.</summary>
    internal sealed class PadFocus : MonoBehaviour
    {
        static readonly List<RaycastResult> under = new();
        static readonly Vector3[] corners = new Vector3[4];
        PointerEventData probe;
        float next;
        Selectable marked;
        Outline ring;
        GameObject pointer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (FindAnyObjectByType<PadFocus>()) return;
            DontDestroyOnLoad(new GameObject("Controller focus").AddComponent<PadFocus>().gameObject);
        }

        void LateUpdate()
        {
            var events = EventSystem.current;
            var chosen = events && events.currentSelectedGameObject ? events.currentSelectedGameObject.GetComponent<Selectable>() : null;
            Mark(Controls.Pad && Cursor.lockState != CursorLockMode.Locked ? chosen : null);
            if (!events || !Controls.Pad || Cursor.lockState == CursorLockMode.Locked || MiniGameScreen.IsOpen || Time.unscaledTime < next) return;
            next = Time.unscaledTime + .15f;
            if (chosen && chosen.isActiveAndEnabled && chosen.IsInteractable() && Uncovered(chosen)) return;
            Selectable first = null;
            float best = float.MaxValue;
            foreach (var one in Selectable.allSelectablesArray)
            {
                if (!one || !one.IsInteractable() || one is Scrollbar) continue;
                var at = Centre(one);
                float order = Screen.height - at.y + at.x * .2f;
                if (order >= best || !Uncovered(one)) continue;
                best = order;
                first = one;
            }
            if (first) events.SetSelectedGameObject(first.gameObject);
        }

        static Vector2 Centre(Selectable one)
        {
            ((RectTransform)one.transform).GetWorldCorners(corners);
            var canvas = one.GetComponentInParent<Canvas>();
            canvas = canvas ? canvas.rootCanvas : null;
            return RectTransformUtility.WorldToScreenPoint(canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null,
                (corners[0] + corners[2]) * .5f);
        }

        bool Uncovered(Selectable one)
        {
            probe ??= new PointerEventData(EventSystem.current);
            probe.position = Centre(one);
            under.Clear();
            EventSystem.current.RaycastAll(probe, under);
            return under.Count > 0 && under[0].gameObject.transform.IsChildOf(one.transform);
        }

        void Point(RectTransform words)
        {
            pointer = new GameObject("Controller mark", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            pointer.GetComponent<LayoutElement>().ignoreLayout = true;
            var bar = pointer.GetComponent<Image>();
            bar.color = new Color(.95f, .79f, .50f, .95f);
            bar.raycastTarget = false;
            var at = (RectTransform)pointer.transform;
            at.SetParent(words, false);
            at.anchorMin = new(0, .18f);
            at.anchorMax = new(0, .82f);
            at.pivot = new(1, .5f);
            at.anchoredPosition = new(-12, 0);
            at.sizeDelta = new(4, 0);
        }

        void Mark(Selectable one)
        {
            if (marked == one) return;
            marked = one;
            if (ring) Destroy(ring);
            if (pointer) Destroy(pointer);
            ring = null;
            if (!one || !one.targetGraphic) return;
            // An outline round bare letters smears them, and the button already changes their colour. A small mark beside them is enough.
            if (one.targetGraphic is TMPro.TMP_Text or Text)
            {
                Point((RectTransform)one.targetGraphic.transform);
                return;
            }
            ring = one.targetGraphic.gameObject.AddComponent<Outline>();
            ring.effectColor = new Color(.95f, .79f, .50f, .95f);
            ring.effectDistance = new Vector2(3, -3);
            ring.useGraphicAlpha = false;
        }
    }
}
