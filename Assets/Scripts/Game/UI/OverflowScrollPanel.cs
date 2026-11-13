using UnityEngine;

namespace SeatSeven
{
    /// <summary>Keeps an existing information card inside the canvas, scrolling only when its content overflows.</summary>
    [DisallowMultipleComponent]
    public sealed class OverflowScrollPanel : MonoBehaviour
    {
        RectTransform panel, content, canvas;
        float screenMargin;

        public static UnityEngine.UI.ScrollRect Attach(RectTransform panel, float margin)
        {
            if (panel.TryGetComponent<OverflowScrollPanel>(out var existing))
                return existing.GetComponent<UnityEngine.UI.ScrollRect>();

            var column = panel.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            var grid = panel.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            if (column == null && grid == null)
                throw new System.InvalidOperationException("A scrollable card needs an existing column or grid: " + panel.name);

            // Preserve the existing widgets and their callbacks; only introduce a viewport around them.
            var children = new Transform[panel.childCount];
            for (int i = 0; i < children.Length; i++) children[i] = panel.GetChild(i);
            var viewportImage = Ui.Plain(panel, Color.white, "ScrollViewport");
            var viewport = viewportImage.rectTransform.Fill();
            if (panel.TryGetComponent<UnityEngine.UI.Image>(out var background))
            {
                viewportImage.sprite = background.sprite;
                viewportImage.type = background.type;
            }
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            var content = Ui.Rect("ScrollContent", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            if (column != null)
            {
                var copy = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                copy.padding = column.padding;
                copy.spacing = column.spacing;
                copy.childAlignment = column.childAlignment;
                copy.childControlWidth = column.childControlWidth;
                copy.childControlHeight = column.childControlHeight;
                copy.childForceExpandWidth = column.childForceExpandWidth;
                copy.childForceExpandHeight = column.childForceExpandHeight;
                column.enabled = false;
                Destroy(column);
            }
            else
            {
                var copy = content.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
                copy.padding = new RectOffset(grid.padding.left, grid.padding.right, grid.padding.top + 8, grid.padding.bottom + 8);
                copy.cellSize = grid.cellSize;
                copy.spacing = grid.spacing;
                copy.constraint = grid.constraint;
                copy.constraintCount = grid.constraintCount;
                copy.startAxis = grid.startAxis;
                copy.startCorner = grid.startCorner;
                copy.childAlignment = grid.childAlignment;
                grid.enabled = false;
                Destroy(grid);
            }
            if (panel.TryGetComponent<UnityEngine.UI.ContentSizeFitter>(out var oldFit))
            {
                oldFit.enabled = false;
                Destroy(oldFit);
            }
            foreach (var child in children) child.SetParent(content, false);
            var fitter = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var track = Ui.Panel(panel, new Color(0.55f, 0.48f, 0.42f, 0.25f), "VerticalScrollbar");
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(1f, 0f);
            trackRect.anchorMax = Vector2.one;
            trackRect.pivot = new Vector2(1f, 0.5f);
            trackRect.sizeDelta = new Vector2(14f, -32f);
            trackRect.anchoredPosition = new Vector2(-8f, 0f);
            var area = Ui.Rect("SlidingArea", trackRect).Fill(2f);
            var handle = Ui.Panel(area, Palette.Gold, "Handle");
            handle.rectTransform.Fill();
            var scrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.numberOfSteps = 0;
            scrollbar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            var scroll = panel.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.inertia = true;
            scroll.verticalScrollbar = scrollbar;
            // Reserve the panel's existing right padding, avoiding any width changes or text reflow loops.
            scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;

            var fit = panel.gameObject.AddComponent<OverflowScrollPanel>();
            fit.panel = panel;
            fit.content = content;
            fit.canvas = (RectTransform)panel.GetComponentInParent<Canvas>().rootCanvas.transform;
            fit.screenMargin = margin;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            fit.Fit();
            scroll.verticalNormalizedPosition = 1f;
            return scroll;
        }

        void LateUpdate() => Fit();

        void Fit()
        {
            if (content == null || canvas == null) return;
            float pivotY = canvas.InverseTransformPoint(panel.position).y;
            float available = float.PositiveInfinity;
            if (panel.pivot.y > 0.001f)
                available = Mathf.Min(available, (pivotY - canvas.rect.yMin - screenMargin) / panel.pivot.y);
            if (panel.pivot.y < 0.999f)
                available = Mathf.Min(available, (canvas.rect.yMax - screenMargin - pivotY) / (1f - panel.pivot.y));
            float desired = UnityEngine.UI.LayoutUtility.GetPreferredHeight(content);
            float height = Mathf.Max(1f, Mathf.Min(desired, available));
            if (Mathf.Abs(panel.rect.height - height) > 0.25f)
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
    }
}
