using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SeatSeven
{
    /// <summary>
    /// All of the 2D interface. This file holds the canvas, the labels that float over the 3D
    /// scene, pop-up words and banners. HudScreens.cs holds the menus, planning panel and results.
    /// </summary>
    public sealed partial class Hud : MonoBehaviour
    {
        const float RefWidth = 1920f;
        const float RefHeight = 1080f;

        SeatGame game;
        RectTransform canvasRect;
        RectTransform tagLayer, screenLayer, popLayer, modalLayer;
        RectTransform tooltip;
        Text tooltipTitle, tooltipBody;
        readonly List<GameObject> passengerTags = new List<GameObject>();
        readonly Dictionary<int, Image> wishStars = new Dictionary<int, Image>();

        public static Hud Create(SeatGame game)
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(game.transform, false);
            }

            var go = new GameObject("Hud", typeof(RectTransform));
            go.transform.SetParent(game.transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<Hud>();
            hud.game = game;
            hud.canvasRect = (RectTransform)go.transform;
            hud.tagLayer = Ui.Rect("Tags", go.transform).Fill();
            hud.screenLayer = Ui.Rect("Screen", go.transform).Fill();
            hud.popLayer = Ui.Rect("Pops", go.transform).Fill();
            hud.modalLayer = Ui.Rect("Modal", go.transform).Fill();
            hud.BuildTooltip();
            return hud;
        }

        public bool PointerOverUi
        {
            get
            {
                var events = EventSystem.current;
                return events != null && events.IsPointerOverGameObject();
            }
        }

        public void ClearScreen()
        {
            Ui.Clear(screenLayer);
            Ui.Clear(modalLayer);
            HideTooltip();
            planMoves = null;
            undoButton = null;
        }

        // ---------------------------------------------------------------- Tags over the 3D scene

        /// <summary>Name tags over each passenger and hazard chips beside each seat.</summary>
        public void BuildTags(LevelDef level, IList<PassengerView> views)
        {
            ClearTags();
            if (level == null) return;

            foreach (var view in views)
            {
                var v = view;
                var tag = PassengerTag(level, v);
                Follow.Attach(tag, canvasRect, () => v.TagPoint);
                passengerTags.Add(tag.gameObject);
            }

            // Under the carpet arrow: which way the train goes.
            var arrowLabel = Ui.Label(tagLayer, Loc.T("plan.forward"), 20, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Bold)
                .Shadowed(new Color(0f, 0f, 0f, 0.6f));
            arrowLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            arrowLabel.rectTransform.sizeDelta = new Vector2(240f, 30f);
            arrowLabel.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Follow.Attach(arrowLabel.rectTransform, canvasRect, () => Compartment.ForwardArrow + new Vector3(0f, 0f, -0.22f));
            passengerTags.Add(arrowLabel.gameObject);

            for (int seat = 0; seat < Seats.Count; seat++)
            {
                var chips = SeatChips(level, seat);
                if (chips == null) continue;
                // Just above the seat's number plate, so each hazard reads as belonging to that seat.
                var above = Compartment.PlateHome(seat) + new Vector3(0f, 0.36f, 0f);
                Follow.Attach(chips, canvasRect, () => above);
                passengerTags.Add(chips.gameObject);
            }
        }

        public void ClearTags()
        {
            foreach (var tag in passengerTags) if (tag != null) Destroy(tag);
            passengerTags.Clear();
            wishStars.Clear();
        }

        public void SetTagsVisible(bool visible)
        {
            foreach (var tag in passengerTags)
                if (tag != null && tag.TryGetComponent<CanvasGroup>(out var group))
                    group.alpha = visible ? 1f : 0f;
        }

        RectTransform PassengerTag(LevelDef level, PassengerView view)
        {
            var def = view.Def;
            var rect = Ui.Rect("Tag " + def.Id, tagLayer);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var background = Ui.Panel(rect, new Color(0.13f, 0.1f, 0.15f, 0.82f));
            background.rectTransform.Fill();
            background.raycastTarget = false;

            var row = Ui.Row(rect.gameObject, 4f, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(10, 12, 3, 3);
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            background.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            foreach (var (icon, color) in TraitIcons(level, def))
                Ui.Size(Ui.Icon(rect, icon, color, 26f), 26f, 26f);
            if (def.Ticket > 0)
            {
                // A little ticket with the seat number printed on it.
                var ticket = Ui.Icon(rect, Icon.Ticket, Palette.TicketBlue, 34f);
                Ui.Size(ticket, 34f, 26f);
                ticket.preserveAspect = false;
                var number = Ui.Label(ticket.transform, def.Ticket.ToString(), 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                number.rectTransform.Fill();
                number.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
            if (def.Wish != WishType.None)
            {
                var star = Ui.Icon(rect, Icon.StarHollow, Palette.Wish, 26f);
                Ui.Size(star, 26f, 26f);
                wishStars[view.Index] = star;
            }

            var name = Ui.Label(rect, Loc.Name(def), 22, Palette.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            return rect;
        }

        /// <summary>Icons for what matters about a passenger on this route.</summary>
        static IEnumerable<(Icon, Color)> TraitIcons(LevelDef level, PassengerDef def)
        {
            if (def.Kind == Kind.Kid) yield return (Icon.Snow, Palette.Cold);
            if (def.Kind == Kind.Timid) yield return (Icon.Moon, Palette.Dark);
            if (def.Kind == Kind.Tall) yield return (Icon.Tall, Palette.Luggage);
            if (def.Kind == Kind.Carsick) yield return (Icon.Swirl, Palette.Sick);
            if (def.Pair >= 0) yield return (Icon.Heart, Palette.Pair);
            if (def.Rival >= 0) yield return (Icon.Bolt, Palette.Rival);
        }

        RectTransform SeatChips(LevelDef level, int seat)
        {
            var chips = new List<(Icon icon, Color color, int count)>();
            if (level.IsBlocked(seat)) chips.Add((Icon.Cross, Palette.Bad, 1));
            foreach (Hazard hazard in Enum.GetValues(typeof(Hazard)))
            {
                int count = level.Count(hazard, seat);
                if (count > 0) chips.Add((Palette.IconFor(hazard), Palette.For(hazard), count));
            }
            if (chips.Count == 0) return null;

            var rect = Ui.Rect("Chips " + seat, tagLayer);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Ui.Row(rect.gameObject, 4f, TextAnchor.MiddleCenter);
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (var chip in chips)
            {
                var disc = Ui.Disc(rect, chip.color, 46f);
                Ui.Size(disc, 46f, 46f);
                var icon = Ui.Icon(disc.transform, chip.icon, Color.white, 30f);
                icon.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
                if (chip.count > 1)
                {
                    var badge = Ui.Disc(disc.transform, Palette.Ink, 26f);
                    badge.rectTransform.At(new Vector2(1f, 1f), new Vector2(6f, 6f), new Vector2(26f, 26f));
                    var count = Ui.Label(badge.transform, "×" + chip.count, 16, Palette.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                    count.rectTransform.Fill();
                }
            }
            return rect;
        }

        public void SetWish(int passenger, bool met)
        {
            if (wishStars.TryGetValue(passenger, out var star) && star != null)
                star.sprite = IconArt.Get(met ? Icon.Star : Icon.StarHollow);
        }

        // ---------------------------------------------------------------- Tooltip

        void BuildTooltip()
        {
            var panel = Ui.Panel(modalLayer.parent, new Color(0.1f, 0.08f, 0.12f, 0.94f), "Tooltip");
            tooltip = panel.rectTransform;
            tooltip.pivot = new Vector2(0f, 1f);
            tooltip.anchorMin = tooltip.anchorMax = Vector2.zero;
            panel.raycastTarget = false;
            Ui.Column(panel.gameObject, 6f, new RectOffset(18, 18, 14, 16));
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tooltip.sizeDelta = new Vector2(400f, 100f);
            tooltipTitle = Ui.Label(tooltip, "", 26, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            tooltipBody = Ui.Label(tooltip, "", 21, Palette.Paper, TextAnchor.UpperLeft);
            tooltip.gameObject.SetActive(false);
        }

        public void ShowTooltip(LevelDef level, PassengerView view, Layout layout)
        {
            var def = view.Def;
            tooltipTitle.text = $"{Loc.Name(def)}  ·  {Loc.T("kind." + def.Kind.ToString().ToLowerInvariant())}";
            var lines = new List<string> { Loc.T("kind." + def.Kind.ToString().ToLowerInvariant() + ".desc") };
            foreach (int other in level.Partners(view.Index))
                lines.Add($"<color=#FF8FA8>●</color> " + Loc.F("pair.desc", Loc.Name(level.Passengers[other])));
            foreach (int other in level.RivalsOf(view.Index))
                lines.Add($"<color=#FF8A3D>●</color> " + Loc.F("rival.desc", Loc.Name(level.Passengers[other])));
            if (def.Ticket > 0)
                lines.Add($"<color=#7FA8F5>●</color> " + Loc.F("ticket.desc", def.Ticket));
            if (def.Wish != WishType.None)
            {
                bool met = Journey.WishMet(level, layout, view.Index);
                lines.Add((met ? "<color=#7BE39E>★</color> " : "<color=#FFC83D>☆</color> ") + WishText(level, view.Index));
            }
            ShowTooltip(tooltipTitle.text, string.Join("\n", lines));
        }

        public void ShowTooltip(string title, string body)
        {
            tooltipTitle.text = title;
            tooltipBody.text = body;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            PlaceTooltip();
        }

        public void HideTooltip()
        {
            if (tooltip != null) tooltip.gameObject.SetActive(false);
        }

        void PlaceTooltip()
        {
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer == null) return;
            var position = pointer.position.ReadValue();
            float scale = canvasRect.rect.width / Mathf.Max(1f, Screen.width);
            var p = position * scale + new Vector2(24f, -24f);
            float width = tooltip.rect.width;
            if (p.x + width > canvasRect.rect.width - 10f) p.x = position.x * scale - width - 24f;
            if (p.y - tooltip.rect.height < 10f) p.y = tooltip.rect.height + 10f;
            tooltip.anchoredPosition = p;
        }

        void LateUpdate()
        {
            if (tooltip != null && tooltip.gameObject.activeSelf) PlaceTooltip();
        }

        public static string WishText(LevelDef level, int passenger)
        {
            var def = level.Passengers[passenger];
            string name = Loc.Name(def);
            string other = def.WishOther >= 0 ? Loc.Name(level.Passengers[def.WishOther]) : "";
            return Loc.F("wish." + def.Wish.ToString().ToLowerInvariant(), name, other);
        }

        // ---------------------------------------------------------------- Pops and banners

        /// <summary>A word that floats up from a point in the scene and fades.</summary>
        public void Pop(Vector3 world, string text, Color color, int size = 34, float seconds = 1.6f)
        {
            var label = Ui.Label(popLayer, text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.rectTransform.sizeDelta = new Vector2(400f, 60f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.06f, 0.12f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
            var group = label.gameObject.AddComponent<CanvasGroup>();
            var follow = Follow.Attach(label.rectTransform, canvasRect, () => world);
            StartCoroutine(Float(label.transform, follow, group, seconds));
        }

        IEnumerator Float(Transform label, Follow follow, CanvasGroup group, float seconds)
        {
            label.localScale = Vector3.one * 0.4f;
            yield return Anim.Over(seconds, t =>
            {
                if (label == null) return;
                follow.Offset = new Vector2(0f, 30f + 70f * Anim.Out(t));
                label.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Anim.Back(Mathf.Min(1f, t * 5f)));
                group.alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
            });
            if (label != null) Destroy(label.gameObject);
        }

        /// <summary>A big caption across the top of the screen for each event on the route.</summary>
        public IEnumerator Banner(string text, Color color, Icon? icon, float hold = 0.9f)
        {
            var panel = Ui.Panel(popLayer, color, "Banner");
            var rect = panel.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(560f, 110f));
            var row = Ui.Row(panel.gameObject, 18f, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(30, 36, 10, 10);
            if (icon.HasValue) Ui.Size(Ui.Icon(rect, icon.Value, Color.white, 70f), 70f, 70f);
            var label = Ui.Label(rect, text, 56, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).Shadowed(new Color(0f, 0f, 0f, 0.35f), 3f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var group = panel.gameObject.AddComponent<CanvasGroup>();

            yield return Anim.Over(0.25f, t =>
            {
                rect.localScale = Vector3.one * Anim.Back(t);
                group.alpha = t;
            });
            yield return Anim.Wait(hold);
            yield return Anim.Over(0.25f, t =>
            {
                group.alpha = 1f - t;
                rect.anchoredPosition = new Vector2(0f, -150f + 40f * t);
            });
            Destroy(panel.gameObject);
        }
    }

    /// <summary>Calls back when the pointer enters or leaves a UI element.</summary>
    public sealed class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Enter, Exit;
        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
        void OnDisable() => Exit?.Invoke();
    }
}
