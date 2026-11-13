using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeatSeven
{
    /// <summary>
    /// Runs the game: title, station select, planning the seats, the trip and the results. Builds
    /// the whole scene in code, so any scene works as long as this component exists (Boot adds it).
    /// </summary>
    public sealed class SeatGame : MonoBehaviour
    {
        enum Mode { Title, Levels, Plan, Trip, Result }

        const float FastScale = 2.2f;
        const float PassengerDragHeight = 0.95f;
        const float PlateDragHeight = 0.45f;
        const float CameraEase = 5f;
        const float MaxOrbitYaw = 80f;
        const float MinPitch = 12f;
        const float MaxPitch = 86f;
        const float MinZoom = 0.5f;
        const float MaxZoom = 1.45f;
        const float DragDegreesPerPixel = 0.22f;
        const float KeyDegreesPerSecond = 80f;
        const float ZoomStep = 0.09f;

        /// <summary>A camera framing: what it looks at, from which angle and how far, and how far the picture is slid sideways.</summary>
        struct Shot
        {
            public Vector3 Target;
            public float Yaw, Pitch, Distance, Fov;
            /// <summary>Slides the picture across the screen without turning the camera (-0.14 is 14% of the width to the right).</summary>
            public float Shift;

            public Shot(Vector3 target, float yaw, float pitch, float distance, float fov, float shift)
            {
                Target = target;
                Yaw = yaw;
                Pitch = pitch;
                Distance = distance;
                Fov = fov;
                Shift = shift;
            }
        }

        // The planning shot slides the car right to leave room for the briefing on the left.
        static readonly Shot TitleShot = new Shot(new Vector3(0f, 0.9f, 0.4f), 0f, 29f, 7.8f, 40f, -0.21f);
        static readonly Shot PlanShot = new Shot(new Vector3(0f, 0.72f, 0.3f), 0f, 42f, 8.3f, 38f, -0.14f);
        static readonly Shot TripShot = new Shot(new Vector3(0f, 0.85f, 0.35f), 0f, 40f, 7.9f, 38f, 0f);

        // Who rides the title screen.
        static readonly PassengerDef[] TitleCast =
        {
            new PassengerDef("rosa", Kind.Adult, 0, 1),
            new PassengerDef("mia", Kind.Kid, 1, 6),
            new PassengerDef("hu", Kind.Adult, 2, 2),
            new PassengerDef("dan", Kind.Tall, 3, 10),
            new PassengerDef("leo", Kind.Timid, 4, 8),
            new PassengerDef("kenji", Kind.Adult, 5, 5),
        };

        Mode mode;
        Camera view;
        Light sun;
        Compartment compartment;
        Scenery scenery;
        Hud hud;
        Transform passengerRoot;
        readonly List<PassengerView> passengers = new List<PassengerView>();

        int levelIndex = -1;
        LevelDef level;
        Layout layout, start;
        readonly Stack<Layout> history = new Stack<Layout>();
        int moves, par;
        Coroutine trip;
        Shot shot;
        Shot current;
        float orbitYaw, orbitPitch, orbitZoom = 1f;
        bool orbiting;
        Vector3 shake;
        float shakeLeft, shakePower;

        PassengerView dragging;
        bool draggingSeven;
        int dragTarget = -1;
        PassengerView hovered;

        public LevelDef Level => level;
        public Layout Layout => layout;
        public int Moves => moves;
        public int Par => par;
        public bool CanUndo => history.Count > 0;
        public bool Fast { get; private set; }
        public Camera View => view;
        public IList<PassengerView> Passengers => passengers;

        // ---------------------------------------------------------------- Setup

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            SetupCamera();
            SetupSun();

            var world = Make.Node("World", transform, Vector3.zero);
            compartment = Compartment.Create(world);
            scenery = Scenery.Create(world, view, sun);
            passengerRoot = Make.Node("Passengers", world, Vector3.zero);
            hud = Hud.Create(this);
            MusicPlayer.Begin();
        }

        void Start()
        {
            ReadAddress(out int startLevel, out var view0);
            if (startLevel >= 0) Play(startLevel);
            else ShowTitle(false);
            if (view0.HasValue)
            {
                orbitYaw = view0.Value.x;
                orbitPitch = view0.Value.y;
                orbitZoom = view0.Value.z;
            }
            current = shot;
            PlaceCamera(current, Vector3.zero);
        }

        /// <summary>
        /// Web builds accept "?level=5" to open a station directly, "lang=zh" or "lang=en" to pick
        /// the language, and "cam=yaw,pitch,zoom" to turn the view, which makes testing and sharing easy.
        /// </summary>
        static void ReadAddress(out int level, out Vector3? view)
        {
            level = -1;
            view = null;
            string url = Application.absoluteURL;
            int query = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
            if (query < 0) return;
            foreach (var part in url.Substring(query + 1).Split('&', '#'))
            {
                var pair = part.Split('=');
                if (pair.Length != 2) continue;
                if (pair[0] == "level" && int.TryParse(pair[1], out int n) && n >= 1 && n <= Levels.All.Length) level = n - 1;
                if (pair[0] == "lang") Loc.Current = pair[1].StartsWith("zh") ? Language.Chinese : Language.English;
                if (pair[0] == "cam")
                {
                    var v = pair[1].Split(',');
                    if (v.Length == 3 && float.TryParse(v[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yaw)
                        && float.TryParse(v[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pitch)
                        && float.TryParse(v[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float zoom))
                        view = new Vector3(yaw, pitch, zoom);
                }
            }
        }

        void SetupCamera()
        {
            view = Camera.main;
            if (view == null)
            {
                view = new GameObject("Main Camera").AddComponent<Camera>();
                view.tag = "MainCamera";
                view.gameObject.AddComponent<AudioListener>();
            }
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Palette.Sky;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 120f;
            view.fieldOfView = PlanShot.Fov;
            if (FindAnyObjectByType<AudioListener>() == null) view.gameObject.AddComponent<AudioListener>();
        }

        void SetupSun()
        {
            sun = FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
        }

        // ---------------------------------------------------------------- Screens

        public void ShowTitle(bool thanks)
        {
            StopTrip();
            mode = Mode.Title;
            levelIndex = -1;
            level = null;
            EndDrag(false);
            compartment.Configure(null);
            compartment.SetupPlates(4);
            SpawnPassengers(TitleCast, TitleCast.Select(p => p.Seat).ToArray());
            scenery.Cruising();
            shot = TitleShot;
            ResetView();
            MusicPlayer.SetMood(Mood.Title);
            hud.ShowTitle(thanks);
        }

        public void ToTitle() => ShowTitle(false);

        public void OpenLevels()
        {
            mode = Mode.Levels;
            hud.ShowLevels();
        }

        public void Continue() => Play(Progress.NextToPlay());

        public void ToggleLanguage()
        {
            Loc.Current = Loc.Current == Language.English ? Language.Chinese : Language.English;
            if (mode == Mode.Title) ShowTitle(false);
        }

        public void Play(int index)
        {
            StopTrip();
            levelIndex = Mathf.Clamp(index, 0, Levels.All.Length - 1);
            level = Levels.All[levelIndex];
            start = level.StartLayout();
            history.Clear();
            moves = 0;
            var solution = Solver.Solve(level);
            par = solution.PerfectMoves >= 0 ? solution.PerfectMoves : solution.SafeMoves;

            SpawnPassengers(level.Passengers, level.Passengers.Select(p => p.Seat).ToArray());
            ResetView();
            EnterPlanning(start);
            Sfx.Play(Sfx.Whistle, 0.35f, 1.25f);
        }

        /// <summary>Back to the platform with a given seating, before the train leaves.</summary>
        void EnterPlanning(Layout seating)
        {
            mode = Mode.Plan;
            layout = seating;
            Time.timeScale = 1f;
            Fast = false;
            compartment.Configure(level);
            compartment.Wobble = true;
            compartment.SetupPlates(layout.Seven);
            compartment.Speed = 0f;
            for (int i = 0; i < passengers.Count; i++)
            {
                passengers[i].Seat = layout.SeatOf(i);
                passengers[i].Recover();
            }
            scenery.AtStation();
            MusicPlayer.SetMood(Mood.Plan);
            shot = PlanShot;
            hud.ShowPlan(level, levelIndex, scenery.Sign);
            hud.BuildTags(level, passengers);
            hud.RefreshPlan();
        }

        void SpawnPassengers(PassengerDef[] defs, int[] seats)
        {
            foreach (var p in passengers) if (p != null) Destroy(p.gameObject);
            passengers.Clear();
            hovered = null;
            hud.ClearTags();
            for (int i = 0; i < defs.Length; i++)
            {
                var p = PassengerView.Create(passengerRoot, defs[i], i);
                p.PlaceAt(seats[i]);
                passengers.Add(p);
            }
        }

        // ---------------------------------------------------------------- Moves

        bool CanSeat(int seat) => seat >= 0 && level != null && !level.IsBlocked(seat);

        void MovePassenger(int passenger, int seat)
        {
            if (!CanSeat(seat) || layout.SeatOf(passenger) == seat)
            {
                passengers[passenger].MoveTo(layout.SeatOf(passenger));
                return;
            }
            int from = layout.SeatOf(passenger);
            int other = layout.At(seat);
            Commit(layout.Move(passenger, seat));
            passengers[passenger].MoveTo(seat);
            if (other >= 0) passengers[other].MoveTo(from, 0.06f);
            Sfx.Play(Sfx.Drop, 0.8f);
            if (other >= 0) Sfx.Play(Sfx.Pick, 0.4f, 0.8f);
        }

        void MoveSeven(int seat)
        {
            if (seat < 0 || seat == layout.Seven)
            {
                compartment.SnapPlates();
                return;
            }
            compartment.MoveSeven(seat);
            Commit(layout.MoveSeven(seat));
            Sfx.Play(Sfx.Star, 0.7f, 1.1f);
        }

        void Commit(Layout next)
        {
            history.Push(layout);
            layout = next;
            moves++;
            hud.RefreshPlan();
        }

        public void Undo()
        {
            if (mode != Mode.Plan || history.Count == 0) return;
            moves--;
            SyncTo(history.Pop());
        }

        public void ResetLevel()
        {
            if (mode != Mode.Plan) return;
            history.Clear();
            moves = 0;
            SyncTo(start);
        }

        void SyncTo(Layout target)
        {
            EndDrag(false);
            for (int i = 0; i < passengers.Count; i++)
                if (passengers[i].Seat != target.SeatOf(i)) passengers[i].MoveTo(target.SeatOf(i), i * 0.03f);
            if (target.Seven != layout.Seven) compartment.MoveSeven(target.Seven);
            layout = target;
            hud.RefreshPlan();
            Sfx.Play(Sfx.Pick, 0.5f, 0.9f);
        }

        /// <summary>Lights up the seats a route event will touch, while its row is hovered.</summary>
        public void HighlightStop(int stop)
        {
            if (mode != Mode.Plan || dragging != null || draggingSeven) return;
            compartment.ClearHighlights();
            if (stop < 0 || level == null || stop >= level.Route.Length) return;
            var hazard = level.Route[stop].Hazard;
            var color = Palette.For(hazard);
            color.a = 0.6f;
            if (hazard == Hazard.Curve && level.Has(Kind.Carsick))
            {
                // The forward-facing bench is where carsick passengers are fine.
                var calm = Palette.Sick;
                calm.a = 0.35f;
                for (int seat = 0; seat < Seats.PerBench; seat++) compartment.SetHighlight(seat, calm);
            }
            if (hazard == Hazard.Ticket)
            {
                // Light up the seats the tickets point to, with the 7 plate where it stands now.
                foreach (var p in level.Passengers)
                    for (int seat = 0; seat < Seats.Count; seat++)
                        if (p.Ticket > 0 && Seats.Label(seat, layout.Seven) == p.Ticket) compartment.SetHighlight(seat, color);
                return;
            }
            foreach (int seat in level.Route[stop].Seats) compartment.SetHighlight(seat, color);
        }

        // ---------------------------------------------------------------- The trip

        public void Depart()
        {
            if (mode != Mode.Plan) return;
            EndDrag(false);
            mode = Mode.Trip;
            hud.HideTooltip();
            compartment.ClearHighlights();
            var report = Journey.Run(level, layout);
            MusicPlayer.SetMood(Mood.Trip);
            shot = TripShot;
            trip = StartCoroutine(RunTrip(report));
        }

        IEnumerator RunTrip(Report report)
        {
            var run = new Trip(this, compartment, scenery, hud, passengers, level, layout, report);
            yield return run.Play();
            Time.timeScale = 1f;
            Fast = false;

            int stars = 0;
            if (report.Safe)
            {
                stars |= Progress.StarSafe;
                if (!level.HasWishes || report.AllWishes) stars |= Progress.StarWish;
                if (moves <= par) stars |= Progress.StarPar;
                Progress.Record(level.Id, stars);
            }
            mode = Mode.Result;
            trip = null;
            MusicPlayer.SetMood(Mood.Result);
            hud.ShowResult(level, levelIndex, report, stars, levelIndex == Levels.All.Length - 1);
        }

        void StopTrip()
        {
            if (trip != null) StopCoroutine(trip);
            trip = null;
            Time.timeScale = 1f;
            Fast = false;
        }

        public void ToggleFast()
        {
            Fast = !Fast;
            Time.timeScale = Fast ? FastScale : 1f;
        }

        /// <summary>Back to the platform with the seats as they were, to fix what went wrong.</summary>
        public void Adjust()
        {
            StopTrip();
            EnterPlanning(layout);
        }

        public void Replay() => Play(levelIndex);

        public void Next()
        {
            if (levelIndex >= Levels.All.Length - 1) ShowTitle(true);
            else Play(levelIndex + 1);
        }

        ConductorView conductor;

        /// <summary>The conductor for a ticket check, built the first time one is needed.</summary>
        public ConductorView CallConductor()
        {
            if (conductor == null) conductor = ConductorView.Create(passengerRoot.parent);
            return conductor;
        }

        public void Shake(float power, float seconds)
        {
            shakePower = power;
            shakeLeft = seconds;
        }

        // ---------------------------------------------------------------- Frame

        void Update()
        {
            compartment.Speed = scenery.Speed;
            PassengerView.Rumble = scenery.Speed / Scenery.Cruise;
            Sfx.SetRumble(PassengerView.Rumble);
            HandleOrbit();
            if (mode == Mode.Plan && !orbiting) HandlePointer();
            HandleKeys();
        }

        void LateUpdate()
        {
            // The mode's framing plus the player's own turn and zoom, eased towards smoothly.
            var goal = shot;
            goal.Yaw += orbitYaw;
            goal.Pitch = Mathf.Clamp(goal.Pitch + orbitPitch, MinPitch, MaxPitch);
            goal.Distance *= orbitZoom;
            // Turned away from straight on, centre the car again: the briefing is no longer in the way.
            goal.Shift *= Mathf.Clamp01(1f - Mathf.Abs(orbitYaw) / 35f);

            float k = 1f - Mathf.Exp(-CameraEase * Time.unscaledDeltaTime);
            current.Target = Vector3.Lerp(current.Target, goal.Target, k);
            current.Yaw = Mathf.LerpAngle(current.Yaw, goal.Yaw, k);
            current.Pitch = Mathf.Lerp(current.Pitch, goal.Pitch, k);
            current.Distance = Mathf.Lerp(current.Distance, goal.Distance, k);
            current.Fov = Mathf.Lerp(current.Fov, goal.Fov, k);
            current.Shift = Mathf.Lerp(current.Shift, goal.Shift, k);

            shake = Vector3.zero;
            if (shakeLeft > 0f)
            {
                shakeLeft -= Time.deltaTime;
                float p = shakePower * Mathf.Clamp01(shakeLeft * 3f);
                shake = new Vector3(Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f, 0f) * p;
            }
            PlaceCamera(current, shake);
        }

        void PlaceCamera(Shot at, Vector3 offset)
        {
            var turn = Quaternion.Euler(at.Pitch, at.Yaw, 0f);
            view.transform.rotation = turn;
            view.transform.position = at.Target + turn * new Vector3(0f, 0f, -at.Distance) + offset;
            view.fieldOfView = at.Fov;

            // Slide the picture sideways with an off-centre projection, so turning stays centred on the car.
            var projection = Matrix4x4.Perspective(at.Fov, view.aspect, view.nearClipPlane, view.farClipPlane);
            projection[0, 2] = at.Shift * 2f;
            view.projectionMatrix = projection;
        }

        /// <summary>Back to the framing the current screen was designed with.</summary>
        public void ResetView()
        {
            orbitYaw = 0f;
            orbitPitch = 0f;
            orbitZoom = 1f;
        }

        bool CanOrbit => mode == Mode.Plan || mode == Mode.Trip || mode == Mode.Result;

        /// <summary>Right-drag turns the view, the wheel zooms, WASD or arrow keys turn it too, C resets it.</summary>
        void HandleOrbit()
        {
            if (!CanOrbit) { orbiting = false; return; }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.wasPressedThisFrame && !hud.PointerOverUi) orbiting = true;
                if (!mouse.rightButton.isPressed) orbiting = false;
                if (orbiting)
                {
                    var delta = mouse.delta.ReadValue();
                    orbitYaw += delta.x * DragDegreesPerPixel;
                    orbitPitch -= delta.y * DragDegreesPerPixel;
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !hud.PointerOverUi)
                    orbitZoom *= scroll > 0f ? 1f - ZoomStep : 1f + ZoomStep;
            }

            var keys = Keyboard.current;
            if (keys != null && dragging == null && !draggingSeven)
            {
                float turn = KeyDegreesPerSecond * Time.unscaledDeltaTime;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) orbitYaw += turn;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) orbitYaw -= turn;
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) orbitPitch += turn * 0.7f;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) orbitPitch -= turn * 0.7f;
                if (keys.qKey.isPressed || keys.minusKey.isPressed) orbitZoom *= 1f + Time.unscaledDeltaTime;
                if (keys.eKey.isPressed || keys.equalsKey.isPressed) orbitZoom *= 1f - Time.unscaledDeltaTime;
                if (keys.cKey.wasPressedThisFrame) ResetView();
            }

            orbitYaw = Mathf.Clamp(orbitYaw, -MaxOrbitYaw, MaxOrbitYaw);
            orbitPitch = Mathf.Clamp(orbitPitch, MinPitch - shot.Pitch, MaxPitch - shot.Pitch);
            orbitZoom = Mathf.Clamp(orbitZoom, MinZoom, MaxZoom);
        }

        void HandleKeys()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (mode == Mode.Plan)
            {
                if (keys.zKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame) Undo();
                if (keys.rKey.wasPressedThisFrame) ResetLevel();
                if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Depart();
                if (keys.escapeKey.wasPressedThisFrame) ToTitle();
            }
            else if (mode == Mode.Trip)
            {
                if (keys.spaceKey.wasPressedThisFrame || keys.fKey.wasPressedThisFrame) ToggleFast();
            }
            else if (mode == Mode.Levels && keys.escapeKey.wasPressedThisFrame) ToTitle();

            // Ctrl+Shift+U on the title or station select opens every station (press again to lock).
            bool menu = mode == Mode.Title || mode == Mode.Levels;
            if (menu && keys.uKey.wasPressedThisFrame && keys.ctrlKey.isPressed && keys.shiftKey.isPressed)
            {
                Progress.UnlockAll = !Progress.UnlockAll;
                Sfx.Play(Sfx.Lucky, 0.6f);
                if (mode == Mode.Levels) hud.ShowLevels();
            }
        }

        // ---------------------------------------------------------------- Dragging

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            var position = pointer.position.ReadValue();
            var ray = view.ScreenPointToRay(position);

            if (dragging != null || draggingSeven)
            {
                ContinueDrag(ray);
                if (pointer.press.wasReleasedThisFrame || !pointer.press.isPressed) EndDrag(true);
                return;
            }

            bool overUi = hud.PointerOverUi;
            PassengerView hitPassenger = null;
            Plate hitPlate = null;
            if (!overUi && Physics.Raycast(ray, out var hit, 100f))
            {
                hitPassenger = hit.collider.GetComponentInParent<PassengerView>();
                hitPlate = hit.collider.GetComponentInParent<Plate>();
            }

            SetHovered(hitPassenger);
            if (hitPassenger == null && hitPlate != null && hitPlate.IsSeven)
                hud.ShowTooltip(Loc.T("plan.seven_title"), Loc.T("plan.seven"));
            else if (hitPassenger == null)
                hud.HideTooltip();

            if (!pointer.press.wasPressedThisFrame || overUi) return;

            if (hitPassenger != null)
            {
                dragging = hitPassenger;
                dragging.SetLifted(true);
                SetHovered(null);
                hud.HideTooltip();
                compartment.ClearHighlights();
                Sfx.Play(Sfx.Pick, 0.7f);
            }
            else if (hitPlate != null && hitPlate.IsSeven)
            {
                draggingSeven = true;
                hud.HideTooltip();
                compartment.ClearHighlights();
                Sfx.Play(Sfx.Pick, 0.7f, 1.3f);
            }
        }

        void SetHovered(PassengerView next)
        {
            if (hovered == next) return;
            if (hovered != null) hovered.Highlight(false);
            hovered = next;
            if (hovered != null)
            {
                hovered.Highlight(true);
                hud.ShowTooltip(level, hovered, layout);
                Sfx.Play(Sfx.Tick, 0.3f, 0.8f);
            }
        }

        void ContinueDrag(Ray ray)
        {
            float height = draggingSeven ? PlateDragHeight : PassengerDragHeight;
            var plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
            if (!plane.Raycast(ray, out float distance)) return;
            var point = ray.GetPoint(distance);
            point.x = Mathf.Clamp(point.x, -1.9f, 1.9f);
            point.z = Mathf.Clamp(point.z, -1.4f, 1.4f);

            int seat = draggingSeven ? Compartment.PlateNear(point) : Compartment.SeatNear(point, 0.85f);
            if (dragging != null && !CanSeat(seat)) seat = -1;
            if (seat != dragTarget)
            {
                compartment.ClearHighlights();
                dragTarget = seat;
                if (seat >= 0)
                {
                    var color = Palette.Good;
                    color.a = 0.6f;
                    compartment.SetHighlight(seat, color);
                    Sfx.Play(Sfx.Tick, 0.3f, 1.2f);
                }
            }

            if (dragging != null) dragging.DragTo(point + Vector3.up * 0.15f);
            else
            {
                var plate = compartment.SevenPlate;
                if (plate != null)
                {
                    var target = point + Vector3.up * 0.2f;
                    plate.transform.position = Vector3.Lerp(plate.transform.position, target, 1f - Mathf.Exp(-20f * Time.deltaTime));
                    plate.transform.rotation = Compartment.PlateTurn(plate.transform.position);
                }
            }
        }

        void EndDrag(bool drop)
        {
            if (dragging != null)
            {
                var p = dragging;
                dragging = null;
                p.SetLifted(false);
                if (drop && dragTarget >= 0) MovePassenger(p.Index, dragTarget);
                else p.MoveTo(layout != null && p.Index < layout.PassengerCount ? layout.SeatOf(p.Index) : p.Seat);
            }
            else if (draggingSeven)
            {
                draggingSeven = false;
                if (drop) MoveSeven(dragTarget);
                else compartment.SnapPlates();
            }
            dragTarget = -1;
            compartment.ClearHighlights();
        }
    }
}
