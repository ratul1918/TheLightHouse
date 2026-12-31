using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>One sheet at a time, over a dark pane that takes every click meant for what lies behind it.</summary>
    [DefaultExecutionOrder(400)]
    internal sealed class MenuSheets : MonoBehaviour
    {
        sealed class Sheet
        {
            internal Func<GameObject> find;
            internal Action close;
            internal bool shown;
        }

        [SerializeField] Color32 pane = new(2, 6, 9, 208);
        readonly List<Sheet> sheets = new();
        Image blocker;
        internal bool Any { get; private set; }
        /// <summary>Put away while a sheet is open, so no half title shows beside it.</summary>
        internal CanvasGroup Behind;

        internal void Add(Func<GameObject> find, Action close) => sheets.Add(new Sheet { find = find, close = close });

        CanvasScaler scaler;
        float usual;
        /// <summary>On a screen wider than 16:9 the height decides the size, so nothing is cut off above or below.</summary>
        internal void Fit(CanvasScaler canvas)
        {
            scaler = canvas;
            if (scaler) usual = scaler.matchWidthOrHeight;
        }

        void LateUpdate()
        {
            if (scaler) scaler.matchWidthOrHeight = Screen.width > Screen.height * 1.79f ? 1 : usual;
            Sheet top = null;
            foreach (var sheet in sheets)
            {
                var body = sheet.find();
                bool open = body && body.activeInHierarchy;
                // The one opened last is the one he asked for.
                if (open && (top == null || !sheet.shown)) top = sheet;
                sheet.shown = open;
            }
            Any = top != null;
            if (top != null)
                foreach (var sheet in sheets)
                    if (sheet != top && sheet.shown) { sheet.close(); sheet.shown = false; }
            if (Behind) Behind.alpha = Any ? 0 : 1;
            if (!Any)
            {
                if (blocker) blocker.gameObject.SetActive(false);
                return;
            }
            Cover((RectTransform)top.find().transform);
        }

        void Cover(RectTransform body)
        {
            if (!blocker)
            {
                blocker = new GameObject("Menu pane", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                blocker.color = pane;
                blocker.raycastTarget = true;
            }
            // A sheet that lets the words behind it through cannot be read.
            if (body.TryGetComponent<Image>(out var paper) && paper.color.a is > .5f and < 1) paper.color = new(paper.color.r, paper.color.g, paper.color.b, 1);
            var r = blocker.rectTransform;
            if (r.parent != body.parent) r.SetParent(body.parent, false);
            // A sheet may sit inside a smaller column. The pane always reaches the edges of the screen.
            var screen = (RectTransform)body.GetComponentInParent<Canvas>().rootCanvas.transform;
            r.anchorMin = r.anchorMax = new(.5f, .5f);
            r.pivot = new(.5f, .5f);
            r.sizeDelta = screen.rect.size + Vector2.one * 8;
            r.position = screen.TransformPoint(screen.rect.center);
            r.rotation = screen.rotation;
            if (!blocker.gameObject.activeSelf) blocker.gameObject.SetActive(true);
            int behind = body.GetSiblingIndex();
            if (r.GetSiblingIndex() != behind - 1)
            {
                body.SetAsLastSibling();
                r.SetSiblingIndex(body.GetSiblingIndex());
                body.SetAsLastSibling();
            }
        }
    }
}
