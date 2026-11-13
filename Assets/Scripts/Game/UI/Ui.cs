using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SeatSeven
{
    /// <summary>Builds uGUI pieces in code: panels, labels, icons and buttons.</summary>
    public static class Ui
    {
        static Font font;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                font = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Anchors and sizes a rect. Anchor and pivot share one point unless stretched.</summary>
        public static RectTransform At(this RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Fill(this RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = IconArt.Get(SeatSeven.Icon.Round);
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        /// <summary>A filled circle: the rounded panel sprite squeezed until its corners meet.</summary>
        public static Image Disc(Transform parent, Color color, float size)
        {
            var image = Panel(parent, color, "Disc");
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.raycastTarget = false;
            return image;
        }

        public static Image Plain(Transform parent, Color color, string name = "Plain")
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rect = Rect("Label", parent);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.fontStyle = style;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.05f;
            label.supportRichText = true;
            label.raycastTarget = false;
            return label;
        }

        public static Text Shadowed(this Text label, Color shadow, float distance = 2f)
        {
            var effect = label.gameObject.AddComponent<Shadow>();
            effect.effectColor = shadow;
            effect.effectDistance = new Vector2(distance, -distance);
            return label;
        }

        public static Image Icon(Transform parent, Icon icon, Color color, float size)
        {
            var rect = Rect(icon.ToString(), parent);
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = IconArt.Get(icon);
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        public static Button Button(Transform parent, string text, Color background, Color ink, UnityAction onClick, int fontSize = 32)
        {
            var image = Panel(parent, background, "Button");
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            image.gameObject.AddComponent<Pop>();

            var label = Label(image.transform, text, fontSize, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.Fill(6f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        public static void SetText(this Button button, string text) => button.GetComponentInChildren<Text>().text = text;

        public static VerticalLayoutGroup Column(GameObject go, float spacing, RectOffset padding, TextAnchor align = TextAnchor.UpperLeft)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup Row(GameObject go, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static LayoutElement Size(Component c, float width = -1f, float height = -1f, float flexible = -1f)
        {
            if (!c.gameObject.TryGetComponent<LayoutElement>(out var element)) element = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f) { element.preferredWidth = width; element.minWidth = width; }
            if (height >= 0f) { element.preferredHeight = height; element.minHeight = height; }
            if (flexible >= 0f) element.flexibleWidth = flexible;
            return element;
        }

        public static ContentSizeFitter FitHeight(GameObject go)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return fitter;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Object.Destroy(parent.GetChild(i).gameObject);
        }
    }

    /// <summary>Grows a little under the pointer and dips when pressed.</summary>
    public sealed class Pop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        float target = 1f;

        public void OnPointerEnter(PointerEventData e)
        {
            target = 1.06f;
            Sfx.Play(Sfx.Tick, 0.25f);
        }

        public void OnPointerExit(PointerEventData e) => target = 1f;
        public void OnPointerDown(PointerEventData e) => target = 0.95f;

        public void OnPointerUp(PointerEventData e)
        {
            target = 1.06f;
            Sfx.Play(Sfx.Click, 0.6f);
        }

        void OnDisable()
        {
            target = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Keeps a UI element over a point in the 3D scene.</summary>
    public sealed class Follow : MonoBehaviour
    {
        public System.Func<Vector3> Target;
        public Vector2 Offset;
        Camera view;
        RectTransform rect, canvas;

        public static Follow Attach(RectTransform rect, RectTransform canvas, System.Func<Vector3> target, Vector2 offset = default)
        {
            var follow = rect.gameObject.AddComponent<Follow>();
            follow.rect = rect;
            follow.canvas = canvas;
            follow.Target = target;
            follow.Offset = offset;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            follow.LateUpdate();
            return follow;
        }

        void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null || Target == null) return;
            var screen = view.WorldToScreenPoint(Target());
            float scale = canvas.rect.width / Mathf.Max(1f, Screen.width);
            rect.anchoredPosition = new Vector2(screen.x * scale, screen.y * scale) + Offset;
        }
    }
}
