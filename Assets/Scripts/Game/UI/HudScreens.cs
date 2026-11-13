using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SeatSeven
{
    /// <summary>The title, station select, planning panel, trip bar and results screens.</summary>
    public sealed partial class Hud
    {
        const float PanelWidth = 520f;

        Text planMoves;
        Button undoButton;
        readonly List<(Image icon, int passenger)> wishRows = new List<(Image, int)>();
        readonly List<Image> stopChips = new List<Image>();
        Button fastButton;

        // ---------------------------------------------------------------- Title

        public void ShowTitle(bool thanks)
        {
            ClearScreen();
            ClearTags();

            var card = Ui.Panel(screenLayer, new Color(1f, 0.97f, 0.91f, 0.9f), "Title");
            var column = card.rectTransform.At(new Vector2(0f, 0.5f), new Vector2(70f, 20f), new Vector2(900f, 800f));
            var layout = Ui.Column(card.gameObject, 14f, new RectOffset(52, 52, 44, 48), TextAnchor.MiddleLeft);
            layout.childForceExpandWidth = false;
            Ui.FitHeight(card.gameObject);

            var title = Ui.Label(column, Loc.T("game.title"), 140, Palette.Ink, TextAnchor.LowerLeft, FontStyle.Bold)
                .Shadowed(new Color(0.9f, 0.6f, 0.2f, 0.35f), 5f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Size(title, 796f, 160f);
            Ui.Size(Ui.Label(column, Loc.T("game.subtitle"), 48, Palette.ButtonHot, TextAnchor.UpperLeft, FontStyle.Bold), 796f);
            Ui.Size(Ui.Label(column, Loc.T("game.tagline"), 28, Palette.Ink, TextAnchor.UpperLeft), 796f);
            Ui.Size(Ui.Label(column, Loc.T("game.oddity"), 24, new Color(0.55f, 0.35f, 0.15f), TextAnchor.UpperLeft, FontStyle.Italic), 796f);
            Ui.Size(Ui.Rect("Gap", column), 10f, 20f);

            bool started = Progress.AnyCleared;
            var play = Ui.Button(column, Loc.T(started ? "menu.continue" : "menu.play"), Palette.ButtonHot, Color.white, game.Continue, 44);
            Ui.Size(play, 440f, 96f);
            var levels = Ui.Button(column, Loc.T("menu.levels"), Palette.Button, Palette.Paper, game.OpenLevels, 34);
            Ui.Size(levels, 440f, 78f);

            var small = Ui.Rect("Small", column);
            Ui.Row(small.gameObject, 12f).childForceExpandWidth = false;
            Ui.Size(small, 680f, 64f);
            var language = Ui.Button(small, Loc.T("menu.language"), Palette.Button, Palette.Paper, game.ToggleLanguage, 26);
            Ui.Size(language, 180f, 64f);
            var music = Ui.Button(small, Loc.T(MusicPlayer.Enabled ? "menu.music_on" : "menu.music_off"), Palette.Button, Palette.Paper, null, 24);
            music.onClick.AddListener(() =>
            {
                MusicPlayer.Enabled = !MusicPlayer.Enabled;
                music.SetText(Loc.T(MusicPlayer.Enabled ? "menu.music_on" : "menu.music_off"));
            });
            Ui.Size(music, 220f, 64f);
            var sound = Ui.Button(small, Loc.T(Sfx.Muted ? "menu.sound_off" : "menu.sound_on"), Palette.Button, Palette.Paper, null, 26);
            sound.onClick.AddListener(() =>
            {
                Sfx.Muted = !Sfx.Muted;
                sound.SetText(Loc.T(Sfx.Muted ? "menu.sound_off" : "menu.sound_on"));
            });
            Ui.Size(sound, 220f, 64f);

            if (thanks)
                Ui.Size(Ui.Label(column, Loc.T("menu.thanks"), 28, Make.Hex("2E8B57"), TextAnchor.UpperLeft, FontStyle.Bold), 796f);

            OverflowScrollPanel.Attach(column, 72f);

            var credit = Ui.Label(screenLayer, Loc.T("menu.credit"), 22, new Color(0.17f, 0.13f, 0.19f, 0.8f), TextAnchor.LowerLeft);
            credit.rectTransform.At(new Vector2(0f, 0f), new Vector2(40f, 28f), new Vector2(1200f, 40f));
        }

        // ---------------------------------------------------------------- Station select

        public void ShowLevels()
        {
            ClearScreen();
            var dim = Ui.Plain(screenLayer, new Color(0.08f, 0.06f, 0.1f, 0.72f), "Dim");
            dim.rectTransform.Fill();

            var heading = Ui.Label(screenLayer, Loc.T("menu.choose"), 60, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            heading.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(1200f, 80f));

            var grid = Ui.Rect("Grid", screenLayer).At(new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(1620f, 740f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(380f, 166f);
            layout.spacing = new Vector2(24f, 18f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            layout.childAlignment = TextAnchor.MiddleCenter;

            int next = Progress.NextToPlay();
            for (int i = 0; i < Levels.All.Length; i++)
                LevelCard(grid, i, i == next);

            OverflowScrollPanel.Attach(grid, 132f);

            var back = Ui.Button(screenLayer, Loc.T("menu.back"), Palette.Button, Palette.Paper, game.ToTitle, 32);
            ((RectTransform)back.transform).At(new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(300f, 72f));
        }

        void LevelCard(Transform grid, int index, bool current)
        {
            var level = Levels.All[index];
            bool open = Progress.Unlocked(index);
            int stars = Progress.Stars(level.Id);

            var card = Ui.Panel(grid, open ? Palette.PanelLight : new Color(0.4f, 0.37f, 0.42f, 0.9f), "Card");
            var button = card.gameObject.AddComponent<Button>();
            button.interactable = open;
            int i = index;
            button.onClick.AddListener(() => game.Play(i));
            if (open) card.gameObject.AddComponent<Pop>();
            if (current)
            {
                var ring = Ui.Panel(card.transform, Palette.ButtonHot, "Ring");
                ring.rectTransform.Fill(-6f);
                ring.transform.SetAsFirstSibling();
                ring.raycastTarget = false;
            }

            var number = Ui.Label(card.transform, Loc.F("plan.level", index + 1), 21, open ? Palette.ButtonHot : Palette.PaperDim, TextAnchor.UpperLeft, FontStyle.Bold);
            number.rectTransform.At(new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(340f, 30f));
            var name = Ui.Label(card.transform, open ? Loc.T(level.Id + ".name") : "? ? ?", 30, open ? Palette.Ink : Palette.PaperDim, TextAnchor.UpperLeft, FontStyle.Bold);
            name.rectTransform.At(new Vector2(0f, 1f), new Vector2(22f, -44f), new Vector2(340f, 70f));

            if (!open)
            {
                var icon = Ui.Icon(card.transform, Icon.Lock, Palette.PaperDim, 44f);
                icon.rectTransform.At(new Vector2(1f, 0f), new Vector2(-20f, 14f), new Vector2(44f, 44f));
                var hint = Ui.Label(card.transform, Loc.T("menu.locked"), 18, Palette.PaperDim, TextAnchor.LowerLeft);
                hint.rectTransform.At(new Vector2(0f, 0f), new Vector2(22f, 16f), new Vector2(260f, 28f));
                return;
            }

            for (int s = 0; s < 3; s++)
            {
                bool got = (stars & (1 << s)) != 0;
                var star = Ui.Icon(card.transform, got ? Icon.Star : Icon.StarHollow, got ? Palette.Wish : new Color(0.6f, 0.55f, 0.5f), 40f);
                star.rectTransform.At(new Vector2(0f, 0f), new Vector2(20f + s * 46f, 12f), new Vector2(40f, 40f));
            }

            // How hard: the fewest moves that earn every star.
            var best = Ui.Label(card.transform, Loc.F("plan.par", BestFor(level)), 18, new Color(0.45f, 0.4f, 0.38f), TextAnchor.LowerRight);
            best.rectTransform.At(new Vector2(1f, 0f), new Vector2(-18f, 16f), new Vector2(160f, 28f));
        }

        // ---------------------------------------------------------------- Planning

        public void ShowPlan(LevelDef level, int index, Transform sign)
        {
            ClearScreen();
            wishRows.Clear();

            var card = Ui.Panel(screenLayer, Palette.Panel, "Briefing");
            var rect = card.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(32f, -32f);
            rect.sizeDelta = new Vector2(PanelWidth, 400f);
            Ui.Column(card.gameObject, 10f, new RectOffset(28, 28, 24, 26));
            Ui.FitHeight(card.gameObject);

            Ui.Label(rect, Loc.F("plan.level", index + 1), 24, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Label(rect, Loc.T(level.Id + ".name"), 44, Palette.Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Label(rect, Loc.T(level.Id + ".story"), 23, Palette.PaperDim, TextAnchor.UpperLeft);

            Divider(rect);
            Ui.Label(rect, Loc.T("plan.route"), 21, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            for (int i = 0; i < level.Route.Length; i++) StopRow(rect, level, i);

            if (level.HasWishes)
            {
                Divider(rect);
                Ui.Label(rect, Loc.T("plan.wishes"), 21, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
                for (int p = 0; p < level.Passengers.Length; p++)
                    if (level.Passengers[p].Wish != WishType.None) WishRow(rect, level, p);
            }

            var tip = Ui.Panel(rect, new Color(1f, 0.78f, 0.24f, 0.16f), "Tip");
            Ui.Column(tip.gameObject, 4f, new RectOffset(16, 16, 12, 14));
            Ui.Label(tip.transform, Loc.T("plan.tip"), 20, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Label(tip.transform, Loc.T(level.Id + ".tip"), 23, Palette.Paper, TextAnchor.UpperLeft);

            OverflowScrollPanel.Attach(rect, 32f);

            // Top right: moves and the undo, reset and menu buttons.
            var bar = Ui.Rect("Bar", screenLayer).At(new Vector2(1f, 1f), new Vector2(-32f, -32f), new Vector2(1100f, 70f));
            var row = Ui.Row(bar.gameObject, 12f, TextAnchor.MiddleRight);
            row.childForceExpandWidth = false;
            var movesPill = Ui.Panel(bar, Palette.Panel, "Moves");
            Ui.Size(movesPill, 300f, 64f);
            planMoves = Ui.Label(movesPill.transform, "", 26, Palette.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            planMoves.rectTransform.Fill();
            undoButton = Ui.Button(bar, Loc.T("plan.undo"), Palette.Button, Palette.Paper, game.Undo, 26);
            Ui.Size(undoButton, 150f, 64f);
            Ui.Size(Ui.Button(bar, Loc.T("plan.reset"), Palette.Button, Palette.Paper, game.ResetLevel, 26), 150f, 64f);
            Ui.Size(Ui.Button(bar, Loc.T("plan.view"), Palette.Button, Palette.Paper, game.ResetView, 26), 150f, 64f);
            Ui.Size(Ui.Button(bar, Loc.T("menu.menu"), Palette.Button, Palette.Paper, game.ToTitle, 26), 150f, 64f);

            var departWrap = Ui.Rect("Depart", screenLayer).At(new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(340f, 124f));
            departWrap.gameObject.AddComponent<Breathe>();
            var depart = Ui.Button(departWrap, Loc.T("plan.depart"), Palette.ButtonHot, Color.white, game.Depart, 52);
            ((RectTransform)depart.transform).Fill();

            // The two rules worth repeating, along the bottom.
            // Sits between the briefing (left) and the Depart button (right), never under either.
            var hints = Ui.Panel(screenLayer, new Color(0.13f, 0.1f, 0.15f, 0.72f), "Hints");
            hints.rectTransform.At(new Vector2(0f, 0f), new Vector2(PanelWidth + 56f, 30f), new Vector2(900f, 82f));
            var hintRow = Ui.Row(hints.gameObject, 12f, TextAnchor.MiddleLeft);
            hintRow.padding = new RectOffset(14, 18, 8, 8);
            hintRow.childForceExpandWidth = false;
            var seven = Ui.Icon(hints.transform, Icon.Seven, Palette.Gold, 44f);
            Ui.Size(seven, 44f, 44f);
            var hintText = Ui.Label(hints.transform, Loc.T("plan.seven_short") + "\n<color=#C9BFB0>" + Loc.T("plan.controls") + "</color>", 19, Palette.Paper, TextAnchor.MiddleLeft);
            Ui.Size(hintText, 900f - 14f - 18f - 44f - 12f, -1f);

            RefreshPlan();
        }

        void Divider(Transform parent)
        {
            var line = Ui.Plain(parent, new Color(1f, 1f, 1f, 0.12f), "Divider");
            Ui.Size(line, -1f, 2f);
        }

        void StopRow(Transform parent, LevelDef level, int index)
        {
            var stop = level.Route[index];
            var row = Ui.Panel(parent, new Color(1f, 1f, 1f, 0.04f), "Stop");
            var layout = Ui.Row(row.gameObject, 14f, TextAnchor.UpperLeft);
            layout.padding = new RectOffset(10, 10, 8, 10);
            layout.childForceExpandWidth = false;
            var hover = row.gameObject.AddComponent<Hover>();
            int i = index;
            hover.Enter = () =>
            {
                row.color = new Color(1f, 1f, 1f, 0.14f);
                game.HighlightStop(i);
            };
            hover.Exit = () =>
            {
                row.color = new Color(1f, 1f, 1f, 0.04f);
                game.HighlightStop(-1);
            };

            var disc = Ui.Disc(row.transform, Palette.For(stop.Hazard), 54f);
            Ui.Size(disc, 54f, 54f);
            var icon = Ui.Icon(disc.transform, Palette.IconFor(stop.Hazard), Color.white, 34f);
            icon.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));

            var text = Ui.Rect("Text", row.transform);
            Ui.Column(text.gameObject, 2f, new RectOffset(0, 0, 0, 0));
            Ui.Size(text, PanelWidth - 56f - 54f - 34f, -1f);
            Ui.Label(text, $"{index + 1}.  {Loc.T(Palette.KeyFor(stop.Hazard))}", 27, Palette.Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Label(text, Loc.T(Palette.KeyFor(stop.Hazard) + ".desc"), 20, Palette.PaperDim, TextAnchor.UpperLeft);
        }

        void WishRow(Transform parent, LevelDef level, int passenger)
        {
            var row = Ui.Rect("Wish", parent);
            Ui.Row(row.gameObject, 10f, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var star = Ui.Icon(row, Icon.StarHollow, Palette.Wish, 32f);
            Ui.Size(star, 32f, 32f);
            var label = Ui.Label(row, WishText(level, passenger), 23, Palette.Paper, TextAnchor.MiddleLeft);
            Ui.Size(label, PanelWidth - 56f - 42f, -1f);
            wishRows.Add((star, passenger));
        }

        /// <summary>Updates the move counter, undo button and wish stars after a move.</summary>
        public void RefreshPlan()
        {
            if (planMoves != null)
                planMoves.text = Loc.F("plan.moves", game.Moves) + "   ·   " + Loc.F("plan.par", game.Par);
            if (undoButton != null) undoButton.interactable = game.CanUndo;
            foreach (var (icon, passenger) in wishRows)
            {
                bool met = Journey.WishMet(game.Level, game.Layout, passenger);
                icon.sprite = IconArt.Get(met ? Icon.Star : Icon.StarHollow);
                SetWish(passenger, met);
            }
        }

        // ---------------------------------------------------------------- Trip

        public void ShowTrip(LevelDef level)
        {
            ClearScreen();
            stopChips.Clear();

            var bar = Ui.Panel(screenLayer, Palette.Panel, "Route");
            var rect = bar.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(200f, 84f));
            var row = Ui.Row(bar.gameObject, 10f, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(18, 18, 10, 10);
            var fitter = bar.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < level.Route.Length; i++)
            {
                if (i > 0)
                {
                    var dash = Ui.Plain(rect, new Color(1f, 1f, 1f, 0.3f), "Dash");
                    Ui.Size(dash, 26f, 4f);
                }
                var stop = level.Route[i];
                var disc = Ui.Disc(rect, Palette.For(stop.Hazard), 60f);
                Ui.Size(disc, 60f, 60f);
                var icon = Ui.Icon(disc.transform, Palette.IconFor(stop.Hazard), Color.white, 38f);
                icon.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
                stopChips.Add(disc);
            }
            SetStop(-1);

            fastButton = Ui.Button(screenLayer, Loc.T("trip.fast"), Palette.Button, Palette.Paper, null, 30);
            ((RectTransform)fastButton.transform).At(new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(260f, 84f));
            fastButton.onClick.AddListener(() =>
            {
                game.ToggleFast();
                fastButton.GetComponent<Image>().color = game.Fast ? Palette.ButtonHot : Palette.Button;
            });
            fastButton.GetComponent<Image>().color = game.Fast ? Palette.ButtonHot : Palette.Button;
        }

        /// <summary>Lights up the stop being played; earlier ones dim.</summary>
        public void SetStop(int index)
        {
            for (int i = 0; i < stopChips.Count; i++)
            {
                var chip = stopChips[i];
                if (chip == null) continue;
                var color = chip.color;
                color.a = i == index ? 1f : i < index ? 0.35f : 0.75f;
                chip.color = color;
                chip.rectTransform.localScale = Vector3.one * (i == index ? 1.2f : 1f);
            }
        }

        // ---------------------------------------------------------------- Results

        public void ShowResult(LevelDef level, int index, Report report, int stars, bool last)
        {
            ClearScreen();
            var dim = Ui.Plain(modalLayer, new Color(0.05f, 0.03f, 0.07f, 0.55f), "Dim");
            dim.rectTransform.Fill();

            var card = Ui.Panel(modalLayer, Palette.PanelLight, "Result");
            var rect = card.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 500f));
            Ui.Column(card.gameObject, 14f, new RectOffset(44, 44, 36, 36), TextAnchor.UpperCenter);
            Ui.FitHeight(card.gameObject);

            bool safe = report.Safe;
            Ui.Label(rect, Loc.F("plan.level", index + 1) + "  ·  " + Loc.T(level.Id + ".name"), 24, Palette.ButtonHot, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(rect, Loc.T(safe ? "result.safe" : "result.fail"), 50, safe ? Make.Hex("2E8B57") : Make.Hex("C0392B"), TextAnchor.MiddleCenter, FontStyle.Bold);

            var starRow = Ui.Rect("Stars", rect);
            Ui.Row(starRow.gameObject, 26f, TextAnchor.MiddleCenter);
            Ui.Size(starRow, -1f, 96f);
            var bigStars = new List<Image>();
            for (int s = 0; s < 3; s++)
            {
                var star = Ui.Icon(starRow, Icon.StarHollow, new Color(0.72f, 0.66f, 0.6f), 92f);
                Ui.Size(star, 92f, 92f);
                bigStars.Add(star);
            }

            Criterion(rect, safe, Loc.T("result.star_safe"));
            if (level.HasWishes) Criterion(rect, (stars & Progress.StarWish) != 0, Loc.T("result.star_wish"));
            Criterion(rect, (stars & Progress.StarPar) != 0, Loc.F("result.star_par", game.Par) + "   <color=#8A7F75>(" + Loc.F("plan.moves", game.Moves) + ")</color>");

            var problems = new List<string>();
            foreach (var beat in report.Failures) problems.Add(FailureText(level, report, beat));
            if (safe && level.HasWishes)
                for (int p = 0, w = 0; p < level.Passengers.Length; p++)
                {
                    if (level.Passengers[p].Wish == WishType.None) continue;
                    if (!report.WishMet[w]) problems.Add(Loc.F("result.wish_missed", Loc.Name(level.Passengers[p])));
                    w++;
                }
            if (problems.Count > 0)
            {
                var box = Ui.Panel(rect, new Color(0.75f, 0.2f, 0.15f, safe ? 0.06f : 0.1f), "Problems");
                Ui.Column(box.gameObject, 6f, new RectOffset(20, 20, 14, 16));
                foreach (var problem in problems)
                    Ui.Label(box.transform, "•  " + problem, 24, Palette.Ink, TextAnchor.UpperLeft);
            }

            var buttons = Ui.Rect("Buttons", rect);
            var row = Ui.Row(buttons.gameObject, 18f, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = false;
            Ui.Size(buttons, -1f, 88f);
            if (safe)
            {
                Ui.Size(Ui.Button(buttons, Loc.T("result.replay"), Palette.Button, Palette.Paper, game.Replay, 30), 230f, 84f);
                Ui.Size(Ui.Button(buttons, Loc.T("result.adjust"), Palette.Button, Palette.Paper, game.Adjust, 30), 260f, 84f);
                Ui.Size(Ui.Button(buttons, Loc.T(last ? "result.final" : "result.next"), Palette.ButtonHot, Color.white, game.Next, 34), 280f, 84f);
            }
            else
            {
                Ui.Size(Ui.Button(buttons, Loc.T("menu.menu"), Palette.Button, Palette.Paper, game.ToTitle, 30), 200f, 84f);
                Ui.Size(Ui.Button(buttons, Loc.T("result.adjust"), Palette.ButtonHot, Color.white, game.Adjust, 34), 320f, 84f);
            }

            OverflowScrollPanel.Attach(rect, 32f);
            StartCoroutine(RevealStars(bigStars, stars, rect));
        }

        void Criterion(Transform parent, bool met, string text)
        {
            var row = Ui.Rect("Criterion", parent);
            Ui.Row(row.gameObject, 12f, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            Ui.Size(Ui.Icon(row, met ? Icon.Check : Icon.Cross, met ? Make.Hex("2E8B57") : new Color(0.7f, 0.62f, 0.58f), 30f), 30f, 30f);
            var label = Ui.Label(row, text, 26, met ? Palette.Ink : new Color(0.45f, 0.4f, 0.38f), TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        IEnumerator RevealStars(List<Image> stars, int earned, RectTransform card)
        {
            card.localScale = Vector3.one * 0.85f;
            yield return Anim.Over(0.25f, t => { if (card != null) card.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Anim.Back(t)); });
            int[] order = { Progress.StarSafe, Progress.StarWish, Progress.StarPar };
            int shown = 0;
            foreach (int bit in order)
            {
                if ((earned & bit) == 0) continue;
                var star = stars[shown++];
                yield return Anim.Wait(0.18f);
                if (star == null) yield break;
                star.sprite = IconArt.Get(Icon.Star);
                star.color = Palette.Wish;
                Sfx.Play(Sfx.Star, 0.8f, 1f + shown * 0.12f);
                var r = star.rectTransform;
                yield return Anim.Over(0.25f, t => { if (r != null) r.localScale = Vector3.one * (1f + 0.4f * Anim.Hump(t)); });
            }
        }

        public static string FailureText(LevelDef level, Report report, Beat beat)
        {
            string name = beat.Passenger >= 0 ? Loc.Name(level.Passengers[beat.Passenger]) : "";
            bool spent = SpentBefore(report, beat);
            switch (beat.Outcome)
            {
                case Outcome.Apart: return Loc.F("out.apart", name, Loc.Name(level.Passengers[beat.Other]));
                case Outcome.Scared: return Loc.F("out.scared", name);
                case Outcome.Chilled: return Loc.F("out.chilled", name);
                case Outcome.Bonked: return Loc.F(spent ? "out.bonked_spent" : "out.bonked", name);
                case Outcome.LampHit: return Loc.F(spent ? "out.lamphit_spent" : "out.lamphit", name);
                case Outcome.Quarrel: return Loc.F("out.quarrel", name, Loc.Name(level.Passengers[beat.Other]));
                case Outcome.Sick: return Loc.F("out.sick", name);
                case Outcome.WrongSeat: return Loc.F("out.wrongseat", name, level.Passengers[beat.Passenger].Ticket);
                default: return "";
            }
        }

        static readonly Dictionary<string, int> BestCache = new Dictionary<string, int>();

        static int BestFor(LevelDef level)
        {
            if (BestCache.TryGetValue(level.Id, out int best)) return best;
            var solved = Solver.Solve(level);
            best = solved.PerfectMoves >= 0 ? solved.PerfectMoves : solved.SafeMoves;
            BestCache[level.Id] = best;
            return best;
        }

        /// <summary>True if this seat held the 7 but its luck had already gone to an earlier accident.</summary>
        static bool SpentBefore(Report report, Beat beat)
        {
            int index = report.Beats.IndexOf(beat);
            for (int i = 0; i < index; i++)
                if (report.Beats[i].IsLucky && report.Beats[i].Seat == beat.Seat) return true;
            return false;
        }
    }

    /// <summary>A slow pulse that says "press me".</summary>
    public sealed class Breathe : MonoBehaviour
    {
        void Update()
        {
            float s = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3.2f);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
