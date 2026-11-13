using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// The train compartment, built from primitives with its roof cut away. Bench A sits on the left
    /// (x &lt; 0) and faces right, the way the train travels. The window is the far wall (+z), the
    /// corridor is nearest the camera. Also owns the number plates and the props that show each
    /// station's hazards: loose luggage, low lamps, broken reading lamps and a draughty window.
    /// </summary>
    public sealed class Compartment : MonoBehaviour
    {
        public const float SeatTop = 0.5f;
        public const float SeatX = 1.3f;
        public const float Pitch = 0.94f;
        public const float WindowZ = 1.62f;
        const float WallX = 2.04f;
        const float DoorZ = -1.52f;
        const float RackX = 1.62f;
        const float RackY = 2.22f;
        const float BackX = 1.8f;
        const float PlateX = 0.64f;
        const float PlateY = 0.25f;
        const float PlateReach = 0.6f;
        const float LampX = 0.82f;
        const float LampPivotY = 3.25f;
        public const float ChainLength = 1.5f;
        const float CarLength = 16f;
        const float WindowHalf = 1.62f;
        const float WindowBottom = 0.85f;
        const float WindowTop = 2.05f;
        const float WallTop = 2.65f;
        const float ReadingRange = 1.7f;
        const float ReadingIntensity = 2.2f;

        /// <summary>Where the plates turn to face. Close to the camera during play.</summary>
        static readonly Vector3 ViewPoint = new Vector3(-0.4f, 6.4f, -6f);
        static readonly Color ReadingWarm = Make.Hex("FFD08A");

        readonly Plate[] numberPlate = new Plate[Seats.Count];
        Plate seven;
        int sevenSeat = -1;
        readonly Material[] highlight = new Material[Seats.Count];
        readonly Transform[] cushions = new Transform[Seats.Count];
        readonly Light[] readingLight = new Light[Seats.Count];
        readonly Renderer[] readingBulb = new Renderer[Seats.Count];
        readonly Transform[] readingHousing = new Transform[Seats.Count];
        readonly bool[] brokenLamp = new bool[Seats.Count];
        readonly Transform[] rackSegment = new Transform[Seats.Count];
        readonly Transform[] panes = new Transform[2];
        readonly Vector3[] paneHome = new Vector3[2];
        readonly Dictionary<int, List<Transform>> luggage = new Dictionary<int, List<Transform>>();
        readonly Dictionary<int, Transform> lamps = new Dictionary<int, Transform>();
        readonly List<Transform> wheels = new List<Transform>();
        // What hides when the camera swings round past a side wall: index 0 is the left side, 1 the right.
        readonly List<GameObject>[] cutaway = { new List<GameObject>(), new List<GameObject>() };
        readonly bool[] cut = new bool[2];
        const float CutawayX = 2.6f;
        const float LowWall = 0.95f;

        Transform hazardRoot;
        Transform plateRoot;
        Material bulbLit, bulbDim, bulbBroken;

        /// <summary>Set by the trip: how fast the wheels turn and the racks shake.</summary>
        public float Speed { get; set; }
        /// <summary>While true, loose luggage and low lamps wobble to draw the eye.</summary>
        public bool Wobble { get; set; } = true;

        public Plate SevenPlate => seven;

        /// <summary>Where the travel-direction arrow lies on the carpet. The train runs towards +x.</summary>
        public static readonly Vector3 ForwardArrow = new Vector3(0f, 0.02f, -1.12f);

        public static Compartment Create(Transform parent)
        {
            var compartment = new GameObject("Compartment").AddComponent<Compartment>();
            compartment.transform.SetParent(parent, false);
            compartment.Build();
            return compartment;
        }

        // ---------------------------------------------------------------- Seat geometry

        public static float Side(int seat) => Seats.Bench(seat) == 0 ? -1f : 1f;

        public static float SeatZ(int seat) => (1 - Seats.Spot(seat)) * Pitch;

        /// <summary>The top of the seat cushion, where a passenger sits.</summary>
        public static Vector3 SeatPoint(int seat) => new Vector3(Side(seat) * SeatX, SeatTop, SeatZ(seat));

        /// <summary>Passengers turn three-quarters to the audience, like actors on a stage.</summary>
        public static Quaternion Facing(int seat) => Quaternion.LookRotation(new Vector3(-Side(seat) * 0.8f, 0f, -0.62f));

        /// <summary>Each seat's number stands on the floor just in front of it, facing the audience.</summary>
        public static Vector3 PlateHome(int seat) => new Vector3(Side(seat) * PlateX, PlateY, SeatZ(seat));

        /// <summary>The plate stand closest to a point, or -1 if none is close.</summary>
        public static int PlateNear(Vector3 point)
        {
            int best = -1;
            float bestDistance = PlateReach;
            for (int seat = 0; seat < Seats.Count; seat++)
            {
                var p = PlateHome(seat);
                float d = new Vector2(p.x - point.x, p.z - point.z).magnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = seat;
                }
            }
            return best;
        }

        public static Quaternion PlateTurn(Vector3 position)
        {
            var view = Camera.main;
            var from = view != null ? view.transform.position : ViewPoint;
            var away = position - from;
            away.y = Mathf.Min(away.y, -0.2f * new Vector2(away.x, away.z).magnitude);
            return Quaternion.LookRotation(away);
        }

        public static Vector3 RackPoint(int seat) => new Vector3(Side(seat) * RackX, RackY, SeatZ(seat));

        /// <summary>The seat closest to a point on the floor plan, or -1 if none is close.</summary>
        public static int SeatNear(Vector3 point, float reach = 0.75f)
        {
            int best = -1;
            float bestDistance = reach;
            for (int seat = 0; seat < Seats.Count; seat++)
            {
                var p = SeatPoint(seat);
                float d = new Vector2(p.x - point.x, p.z - point.z).magnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = seat;
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- Build

        void Build()
        {
            bulbLit = Mats.Glow(ReadingWarm * 1.4f);
            bulbDim = Mats.Lit(Make.Hex("E8DCC0"));
            bulbBroken = Mats.Lit(Make.Hex("55505A"));

            var shell = Make.Node("Shell", transform, Vector3.zero);
            BuildCar(shell);
            BuildRoom(shell);
            for (int bench = 0; bench < 2; bench++) BuildBench(shell, bench);
            BuildWindow(shell);
            BuildTable(shell);

            hazardRoot = Make.Node("Hazards", transform, Vector3.zero);
            plateRoot = Make.Node("Plates", transform, Vector3.zero);
        }

        void BuildCar(Transform shell)
        {
            var body = Mats.Lit(Palette.Body);
            var stripe = Mats.Lit(Palette.BodyStripe);
            var roof = Mats.Lit(Palette.Roof);
            var dark = Mats.Lit(Make.Hex("2A2C30"));

            // Chassis under the floor, and the low corridor wall nearest the camera.
            Make.Box(shell, new Vector3(0f, -0.42f, -0.45f), new Vector3(CarLength, 0.74f, 4.3f), body);
            Make.Box(shell, new Vector3(0f, 0.38f, -2.62f), new Vector3(CarLength, 0.95f, 0.1f), body);
            Make.Box(shell, new Vector3(0f, 0.58f, -2.68f), new Vector3(CarLength, 0.1f, 0.02f), stripe, false);
            Make.Box(shell, new Vector3(0f, -0.25f, -2.68f), new Vector3(CarLength, 0.06f, 0.02f), stripe, false);
            Make.Box(shell, new Vector3(0f, -0.05f, -2.05f), new Vector3(CarLength, 0.1f, 1.1f), Mats.Lit(Make.Hex("A9835E")));

            // Neighbouring compartments keep their roofs on.
            float roofWidth = CarLength / 2f - WallX - 0.04f;
            float roofZ = (WindowZ + DoorZ) / 2f;
            float roofDepth = WindowZ - DoorZ + 0.2f;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (WallX + 0.04f + roofWidth / 2f);
                var list = cutaway[side < 0f ? 0 : 1];
                list.Add(Make.Box(shell, new Vector3(x, WallTop + 0.06f, roofZ), new Vector3(roofWidth, 0.12f, roofDepth), roof));
                Make.Box(shell, new Vector3(x, LowWall / 2f, DoorZ), new Vector3(roofWidth, LowWall, 0.08f), Mats.Lit(Palette.WallLow));
                list.Add(Make.Box(shell, new Vector3(x, (LowWall + WallTop) / 2f, DoorZ), new Vector3(roofWidth, WallTop - LowWall, 0.08f), Mats.Lit(Palette.WallLow)));
            }

            // Wheels on the corridor side, where the camera can see them turn.
            var wheel = Mats.Lit(Make.Hex("3A3D42"));
            var hub = Mats.Lit(Palette.Metal);
            foreach (float x in new[] { -5.6f, -3.9f, 3.9f, 5.6f })
            {
                var w = Make.Node("Wheel", shell, new Vector3(x, -0.8f, -2.72f));
                Make.Tube(w, Vector3.zero, new Vector3(0.72f, 0.05f, 0.72f), wheel).Turn(new Vector3(90f, 0f, 0f));
                Make.Box(w, new Vector3(0f, 0f, -0.06f), new Vector3(0.62f, 0.08f, 0.02f), hub, false);
                Make.Box(w, new Vector3(0f, 0f, -0.06f), new Vector3(0.08f, 0.62f, 0.02f), hub, false);
                wheels.Add(w);
            }
            Make.Box(shell, new Vector3(0f, -1.16f, -2.72f), new Vector3(80f, 0.08f, 0.1f), Mats.Lit(Palette.MetalDark));
            Make.Box(shell, new Vector3(0f, -0.62f, -2.7f), new Vector3(CarLength - 1f, 0.16f, 0.05f), dark, false);
        }

        void BuildRoom(Transform shell)
        {
            var wall = Mats.Lit(Palette.Wall);
            var low = Mats.Lit(Palette.WallLow);
            float depth = WindowZ - DoorZ;
            float midZ = (WindowZ + DoorZ) / 2f;

            Make.Box(shell, new Vector3(0f, -0.05f, midZ), new Vector3(WallX * 2f, 0.1f, depth), Mats.Lit(Palette.Floor));
            Make.Box(shell, new Vector3(0f, 0.004f, midZ), new Vector3(1.0f, 0.01f, depth - 0.1f), Mats.Lit(Palette.Carpet), false);

            // An arrow woven into the carpet shows which way the train runs, so you can tell which bench faces forward.
            var arrow = Mats.Lit(Make.Hex("E8C66A"));
            var a = ForwardArrow;
            Make.Box(shell, new Vector3(a.x - 0.1f, 0.012f, a.z), new Vector3(0.5f, 0.008f, 0.08f), arrow, false);
            Make.Box(shell, new Vector3(a.x + 0.13f, 0.013f, a.z + 0.08f), new Vector3(0.26f, 0.008f, 0.08f), arrow, false).Turn(new Vector3(0f, 40f, 0f));
            Make.Box(shell, new Vector3(a.x + 0.13f, 0.013f, a.z - 0.08f), new Vector3(0.26f, 0.008f, 0.08f), arrow, false).Turn(new Vector3(0f, -40f, 0f));

            foreach (float side in new[] { -1f, 1f })
            {
                // The partition wall: a low part that always stays, and an upper part that hides for side views.
                var list = cutaway[side < 0f ? 0 : 1];
                Make.Box(shell, new Vector3(side * WallX, LowWall / 2f, midZ), new Vector3(0.1f, LowWall, depth + 0.1f), wall);
                list.Add(Make.Box(shell, new Vector3(side * WallX, (LowWall + WallTop) / 2f, midZ), new Vector3(0.1f, WallTop - LowWall, depth + 0.1f), wall));
                Make.Box(shell, new Vector3(side * (WallX - 0.055f), 0.45f, midZ), new Vector3(0.02f, 0.9f, depth), low, false);
                list.Add(Make.Box(shell, new Vector3(side * WallX, WallTop + 0.03f, midZ), new Vector3(0.16f, 0.06f, depth + 0.16f), Mats.Lit(Palette.WoodDark)));
                Make.Box(shell, new Vector3(side * WallX, LowWall + 0.02f, midZ), new Vector3(0.14f, 0.04f, depth + 0.14f), Mats.Lit(Palette.WoodDark));
            }

            // The low wall and doorway on the corridor side.
            foreach (float side in new[] { -1f, 1f })
            {
                float width = WallX - 0.5f;
                Make.Box(shell, new Vector3(side * (0.5f + width / 2f), 0.28f, DoorZ), new Vector3(width, 0.56f, 0.08f), low);
                Make.Box(shell, new Vector3(side * (0.5f + width / 2f), 0.58f, DoorZ), new Vector3(width, 0.04f, 0.12f), Mats.Lit(Palette.WoodDark));
            }
        }

        void BuildBench(Transform shell, int bench)
        {
            float side = bench == 0 ? -1f : 1f;
            var frame = Mats.Lit(Palette.WoodDark);
            var velvet = Mats.Lit(Palette.Velvet);
            var velvetDark = Mats.Lit(Palette.VelvetDark);
            var metal = Mats.Lit(Palette.Metal);

            Make.Box(shell, new Vector3(side * 1.38f, 0.2f, 0f), new Vector3(0.74f, 0.4f, 2.86f), frame);
            Make.Box(shell, new Vector3(side * 1.4f, 0.32f, 1.47f), new Vector3(0.8f, 0.64f, 0.06f), Mats.Lit(Palette.Wood));
            Make.Box(shell, new Vector3(side * 1.4f, 0.32f, -1.47f), new Vector3(0.8f, 0.64f, 0.06f), Mats.Lit(Palette.Wood));

            // The rack's front rail runs the length of the bench.
            Make.Tube(shell, new Vector3(side * (RackX - 0.27f), RackY + 0.06f, 0f), new Vector3(0.03f, 1.45f, 0.03f), metal)
                .Turn(new Vector3(90f, 0f, 0f));

            for (int spot = 0; spot < Seats.PerBench; spot++)
            {
                int seat = bench * Seats.PerBench + spot;
                float z = SeatZ(seat);

                cushions[seat] = Make.Box(shell, new Vector3(side * 1.33f, SeatTop - 0.06f, z), new Vector3(0.72f, 0.12f, 0.86f), velvet).transform;
                Make.Box(shell, new Vector3(side * BackX, 0.98f, z), new Vector3(0.16f, 0.92f, 0.86f), velvetDark);
                Make.Box(shell, new Vector3(side * BackX, 1.47f, z), new Vector3(0.22f, 0.07f, 0.88f), frame);
                Make.Box(shell, new Vector3(side * (BackX - 0.09f), 1.22f, z), new Vector3(0.03f, 0.26f, 0.5f), Mats.Lit(Palette.PaperDim), false);

                rackSegment[seat] = Make.Box(shell, RackPoint(seat), new Vector3(0.56f, 0.04f, 0.9f), metal).transform;
                Make.Box(shell, new Vector3(side * (WallX - 0.12f), RackY - 0.1f, z), new Vector3(0.12f, 0.2f, 0.04f), metal);

                // Reading lamp under the rack.
                var housing = Make.Node("Reading lamp", shell, new Vector3(side * (RackX + 0.05f), RackY - 0.07f, z));
                Make.Box(housing, Vector3.zero, new Vector3(0.16f, 0.06f, 0.16f), Mats.Lit(Palette.MetalDark));
                readingBulb[seat] = Make.Ball(housing, new Vector3(0f, -0.05f, 0f), 0.1f, bulbDim, false).GetComponent<Renderer>();
                readingHousing[seat] = housing;
                var light = new GameObject("Light").AddComponent<Light>();
                light.transform.SetParent(housing, false);
                light.transform.localPosition = new Vector3(-side * 0.25f, -0.3f, 0f);
                light.type = LightType.Point;
                light.color = ReadingWarm;
                light.range = ReadingRange;
                light.intensity = ReadingIntensity;
                light.shadows = LightShadows.None;
                light.enabled = false;
                readingLight[seat] = light;

                // The little stand the number plate sits in.
                var stand = PlateHome(seat);
                Make.Box(shell, new Vector3(stand.x, 0.03f, stand.z + 0.04f), new Vector3(0.34f, 0.06f, 0.2f), frame);

                var disc = Make.Tube(shell, SeatPoint(seat) + Vector3.up * 0.012f, new Vector3(0.82f, 0.004f, 0.82f), Mats.OwnFade(Color.clear), false);
                highlight[seat] = disc.GetComponent<Renderer>().sharedMaterial;
            }
        }

        void BuildWindow(Transform shell)
        {
            var wall = Mats.Lit(Palette.Wall);
            var wood = Mats.Lit(Palette.Wood);
            float sideWidth = CarLength / 2f - WindowHalf;
            float windowMid = (WindowBottom + WindowTop) / 2f;
            float windowHeight = WindowTop - WindowBottom;

            Make.Box(shell, new Vector3(0f, WindowBottom / 2f, WindowZ), new Vector3(CarLength, WindowBottom, 0.12f), wall);
            Make.Box(shell, new Vector3(0f, (WindowTop + WallTop) / 2f, WindowZ), new Vector3(CarLength, WallTop - WindowTop, 0.12f), wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Make.Box(shell, new Vector3(side * (WindowHalf + sideWidth / 2f), windowMid, WindowZ), new Vector3(sideWidth, windowHeight, 0.12f), wall);
                // Curtains, tied back.
                Make.Box(shell, new Vector3(side * (WindowHalf + 0.08f), windowMid + 0.1f, WindowZ - 0.1f), new Vector3(0.22f, 1.1f, 0.06f), Mats.Lit(Palette.Carpet));
            }
            Make.Box(shell, new Vector3(0f, windowMid, WindowZ - 0.01f), new Vector3(0.1f, windowHeight, 0.14f), wood);
            Make.Box(shell, new Vector3(0f, WindowBottom, WindowZ - 0.08f), new Vector3(WindowHalf * 2f + 0.1f, 0.05f, 0.22f), wood);
            Make.Box(shell, new Vector3(0f, WindowTop, WindowZ - 0.04f), new Vector3(WindowHalf * 2f + 0.1f, 0.06f, 0.14f), wood);

            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * WindowHalf / 2f;
                var pane = Make.Node("Pane", shell, new Vector3(x, windowMid, WindowZ + 0.02f));
                Make.Quad(pane, Vector3.zero, new Vector3(WindowHalf - 0.08f, windowHeight - 0.06f, 1f), Mats.Fade(Palette.Glass));
                Make.Box(pane, new Vector3(0f, windowHeight / 2f - 0.05f, 0f), new Vector3(WindowHalf - 0.06f, 0.04f, 0.04f), wood, false);
                panes[i] = pane;
                paneHome[i] = pane.localPosition;
            }
        }

        void BuildTable(Transform shell)
        {
            var wood = Mats.Lit(Palette.Wood);
            Make.Box(shell, new Vector3(0f, 0.78f, WindowZ - 0.26f), new Vector3(0.9f, 0.05f, 0.42f), wood);
            Make.Box(shell, new Vector3(0f, 0.55f, WindowZ - 0.1f), new Vector3(0.06f, 0.45f, 0.06f), Mats.Lit(Palette.WoodDark));
            // A cup of tea that never spills.
            Make.Tube(shell, new Vector3(-0.18f, 0.86f, WindowZ - 0.26f), new Vector3(0.11f, 0.06f, 0.11f), Mats.Lit(Palette.Paper));
            Make.Tube(shell, new Vector3(-0.18f, 0.915f, WindowZ - 0.26f), new Vector3(0.09f, 0.005f, 0.09f), Mats.Lit(Make.Hex("9B5B2E")), false);
            Make.Box(shell, new Vector3(0.18f, 0.83f, WindowZ - 0.3f), new Vector3(0.22f, 0.04f, 0.16f), Mats.Lit(Make.Hex("D9534F")));
        }

        // ---------------------------------------------------------------- Level setup

        /// <summary>Shows this station's hazards and resets the window, lamps and seats.</summary>
        public void Configure(LevelDef level)
        {
            foreach (Transform child in hazardRoot) Destroy(child.gameObject);
            luggage.Clear();
            lamps.Clear();

            for (int seat = 0; seat < Seats.Count; seat++)
            {
                cushions[seat].gameObject.SetActive(level == null || !level.IsBlocked(seat));
                rackSegment[seat].localRotation = Quaternion.identity;
                rackSegment[seat].localPosition = RackPoint(seat);
                brokenLamp[seat] = level != null && level.Route.Any(s => s.Hazard == Hazard.Tunnel && s.Seats.Contains(seat));
                readingBulb[seat].sharedMaterial = brokenLamp[seat] ? bulbBroken : bulbDim;
                readingHousing[seat].localRotation = brokenLamp[seat] ? Quaternion.Euler(0f, 0f, 24f * Side(seat)) : Quaternion.identity;
                readingLight[seat].enabled = false;
                SetHighlight(seat, Color.clear);
            }
            for (int i = 0; i < 2; i++)
            {
                panes[i].localPosition = paneHome[i];
                panes[i].localRotation = Quaternion.identity;
            }

            var bagColors = new[] { Make.Hex("6E8B74"), Make.Hex("8A7A68"), Make.Hex("5F6F8E"), Make.Hex("9C6B5A") };
            for (int seat = 0; seat < Seats.Count; seat++)
            {
                int drops = level?.Count(Hazard.Brake, seat) ?? 0;
                if (drops > 0) AddLooseLuggage(seat, drops);
                else
                {
                    // A neat, strapped-down bag.
                    var bag = Make.Pill(hazardRoot, RackPoint(seat) + new Vector3(0f, 0.15f, 0.05f), new Vector3(0.26f, 0.3f, 0.26f),
                        Mats.Lit(bagColors[seat % bagColors.Length]));
                    bag.Turn(new Vector3(90f, 0f, 0f));
                }

                if (level != null && level.Count(Hazard.Curve, seat) > 0) AddLamp(seat);
                if (level != null && level.IsBlocked(seat)) AddBrokenSeat(seat);
            }

            if (level != null)
                foreach (var stop in level.Route.Where(s => s.Hazard == Hazard.Wind))
                    foreach (int seat in stop.Seats)
                        AddDraught(seat);
        }

        void AddLooseLuggage(int seat, int count)
        {
            var bags = new List<Transform>();
            var colors = new[] { Make.Hex("E07A3F"), Make.Hex("D9534F") };
            for (int i = 0; i < count; i++)
            {
                var bag = Make.Node("Suitcase", hazardRoot, RackPoint(seat) + new Vector3(0f, 0.2f + i * 0.36f, 0f));
                Make.Box(bag, Vector3.zero, new Vector3(0.44f, 0.34f, 0.62f), Mats.Lit(colors[i % colors.Length]));
                Make.Box(bag, new Vector3(0f, 0.2f, 0f), new Vector3(0.06f, 0.06f, 0.24f), Mats.Lit(Palette.WoodDark));
                Make.Box(bag, Vector3.zero, new Vector3(0.46f, 0.36f, 0.05f), Mats.Lit(Make.Hex("F2D6A0")), false);
                bags.Add(bag);
            }
            luggage[seat] = bags;

            // The rack sags and a bracket has snapped.
            rackSegment[seat].localRotation = Quaternion.Euler(0f, 0f, -Side(seat) * 7f);
            Make.Box(hazardRoot, RackPoint(seat) + new Vector3(Side(seat) * 0.25f, -0.12f, 0.3f), new Vector3(0.04f, 0.18f, 0.04f), Mats.Lit(Palette.Bad))
                .Turn(new Vector3(0f, 0f, 35f));
        }

        void AddLamp(int seat)
        {
            var pivot = Make.Node("Low lamp", hazardRoot, new Vector3(Side(seat) * LampX, LampPivotY, SeatZ(seat)));
            Make.Box(pivot, Vector3.zero, new Vector3(0.16f, 0.05f, 0.16f), Mats.Lit(Palette.MetalDark));
            Make.Tube(pivot, new Vector3(0f, -ChainLength / 2f, 0f), new Vector3(0.025f, ChainLength / 2f, 0.025f), Mats.Lit(Palette.MetalDark));
            Make.Ball(pivot, new Vector3(0f, -ChainLength, 0f), new Vector3(0.42f, 0.2f, 0.42f), Mats.Lit(Palette.Lamp));
            Make.Ball(pivot, new Vector3(0f, -ChainLength - 0.07f, 0f), 0.15f, Mats.Glow(ReadingWarm * 1.3f), false);
            lamps[seat] = pivot;
        }

        void AddBrokenSeat(int seat)
        {
            var at = SeatPoint(seat) + new Vector3(0f, -0.04f, 0f);
            var tape = Mats.Lit(Palette.Bad);
            var white = Mats.Lit(Palette.Paper);
            Make.Box(hazardRoot, at, new Vector3(0.95f, 0.03f, 0.1f), tape).Turn(new Vector3(0f, 42f, 0f));
            Make.Box(hazardRoot, at + Vector3.up * 0.01f, new Vector3(0.95f, 0.03f, 0.1f), white).Turn(new Vector3(0f, -42f, 0f));
            // Springs poking out of the bare frame.
            for (int i = 0; i < 3; i++)
                Make.Tube(hazardRoot, at + new Vector3((i - 1) * 0.18f, 0.06f, (i % 2) * 0.2f - 0.1f), new Vector3(0.05f, 0.08f, 0.05f), Mats.Lit(Palette.Metal));
        }

        void AddDraught(int seat)
        {
            int i = Seats.Bench(seat);
            panes[i].localPosition = paneHome[i] + new Vector3(0f, -0.55f, -0.02f);
            float x = panes[i].localPosition.x;
            var frost = Mats.Fade(new Color(0.75f, 0.92f, 1f, 0.35f));
            Make.Quad(hazardRoot, new Vector3(x, (WindowBottom + WindowTop) / 2f, WindowZ - 0.06f), new Vector3(WindowHalf - 0.1f, WindowTop - WindowBottom - 0.1f, 1f), frost);
            var ice = Mats.Lit(Make.Hex("DFF3FF"));
            for (int k = 0; k < 5; k++)
                Make.Pill(hazardRoot, new Vector3(x - 0.55f + k * 0.27f, WindowTop - 0.12f - (k % 2) * 0.04f, WindowZ - 0.08f),
                    new Vector3(0.05f, 0.1f + (k % 3) * 0.03f, 0.05f), ice, false);
        }

        // ---------------------------------------------------------------- Plates

        /// <summary>
        /// Seats are numbered 1 to 6. The 7 plate stands in front of one seat's number and covers
        /// it, so that seat becomes seat 7 and its own number is gone until the 7 moves on.
        /// </summary>
        public void SetupPlates(int sevenAt)
        {
            foreach (Transform child in plateRoot) Destroy(child.gameObject);
            for (int seat = 0; seat < Seats.Count; seat++)
            {
                var plate = Plate.Create(plateRoot, seat + 1);
                plate.transform.position = PlateHome(seat);
                plate.transform.rotation = PlateTurn(PlateHome(seat));
                numberPlate[seat] = plate;
            }
            seven = Plate.Create(plateRoot, 7);
            sevenSeat = sevenAt;
            seven.transform.position = PlateHome(sevenAt);
            seven.transform.rotation = PlateTurn(PlateHome(sevenAt));
            numberPlate[sevenAt].gameObject.SetActive(false);
        }

        /// <summary>The plate showing on a seat: the 7 if it stands there, otherwise the seat's own number.</summary>
        public Plate PlateAt(int seat) => seat == sevenSeat ? seven : numberPlate[seat];

        public int SevenSeat => sevenSeat;

        /// <summary>Carries the 7 to another seat, uncovering the number it stood in front of.</summary>
        public void MoveSeven(int to)
        {
            if (seven == null) return;
            if (to < 0 || to == sevenSeat) { SnapPlates(); return; }
            int from = sevenSeat;
            sevenSeat = to;
            Anim.Go(Glide(seven.transform, to, 0.35f, 0.4f));
            Anim.Go(ShowNumber(numberPlate[from], true));
            Anim.Go(ShowNumber(numberPlate[to], false));
        }

        public void SnapPlates()
        {
            if (seven != null) Anim.Go(Glide(seven.transform, sevenSeat, 0.25f, 0.15f));
        }

        static IEnumerator ShowNumber(Plate plate, bool show)
        {
            if (plate == null) yield break;
            plate.gameObject.SetActive(true);
            var t0 = plate.transform;
            yield return Anim.Over(0.25f, t =>
            {
                if (t0 == null) return;
                float s = show ? Anim.Back(t) : 1f - Anim.In(t);
                t0.localScale = Vector3.one * Mathf.Max(0.001f, s);
            });
            if (plate != null)
            {
                plate.transform.localScale = Vector3.one;
                plate.gameObject.SetActive(show);
            }
        }

        IEnumerator Glide(Transform plate, int seat, float seconds, float lift)
        {
            var start = plate.position;
            var end = PlateHome(seat);
            yield return Anim.Over(seconds, t =>
            {
                if (plate == null) return;
                float e = Anim.InOut(t);
                plate.position = Anim.Arc(start, end, lift, e);
                plate.rotation = PlateTurn(plate.position);
            });
        }

        // ---------------------------------------------------------------- Highlights and lights

        public void SetHighlight(int seat, Color color)
        {
            if (seat < 0 || highlight[seat] == null) return;
            Mats.SetColor(highlight[seat], color);
        }

        public void ClearHighlights()
        {
            for (int seat = 0; seat < Seats.Count; seat++) SetHighlight(seat, Color.clear);
        }

        public bool LampBroken(int seat) => brokenLamp[seat];

        /// <summary>Reading lamps come on in the tunnel; broken ones only flicker.</summary>
        public void SetReadingLamps(bool on)
        {
            for (int seat = 0; seat < Seats.Count; seat++)
            {
                bool lit = on && !brokenLamp[seat];
                readingLight[seat].enabled = lit;
                readingBulb[seat].sharedMaterial = lit ? bulbLit : brokenLamp[seat] ? bulbBroken : bulbDim;
            }
        }

        public IEnumerator FlickerBroken()
        {
            for (int i = 0; i < 4; i++)
            {
                SetBroken(i % 2 == 0);
                yield return Anim.Wait(i % 2 == 0 ? 0.06f : 0.14f);
            }
            SetBroken(false);
        }

        void SetBroken(bool lit)
        {
            for (int seat = 0; seat < Seats.Count; seat++)
                if (brokenLamp[seat]) readingBulb[seat].sharedMaterial = lit ? bulbLit : bulbBroken;
        }

        /// <summary>Opens up the side of the car the camera is looking in from.</summary>
        void SetCut(int side, bool open)
        {
            if (cut[side] == open) return;
            cut[side] = open;
            foreach (var piece in cutaway[side]) piece.SetActive(!open);
        }

        // ---------------------------------------------------------------- Props for the trip

        public IReadOnlyList<Transform> Luggage(int seat) =>
            luggage.TryGetValue(seat, out var bags) ? bags : (IReadOnlyList<Transform>)new Transform[0];

        public Transform Lamp(int seat) => lamps.TryGetValue(seat, out var pivot) ? pivot : null;

        public Transform Pane(int seat) => panes[Seats.Bench(seat)];

        public Transform Cushion(int seat) => cushions[seat];

        void Update()
        {
            var view = Camera.main;
            if (view != null)
            {
                float x = view.transform.position.x;
                SetCut(0, x < -CutawayX);
                SetCut(1, x > CutawayX);
            }

            foreach (var wheel in wheels) wheel.Rotate(0f, 0f, -Speed * 120f * Time.deltaTime, Space.Self);

            float time = Time.time;
            foreach (var pair in luggage)
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    var bag = pair.Value[i];
                    if (bag == null || bag.parent != hazardRoot || !Wobble) continue;
                    bag.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 5f + i + pair.Key) * 4f + Side(pair.Key) * -5f);
                }
            if (Wobble)
                foreach (var pair in lamps)
                    pair.Value.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.6f + pair.Key) * 4f);
        }
    }
}
