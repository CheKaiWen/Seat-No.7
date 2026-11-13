using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeatSeven
{
    /// <summary>
    /// Everything outside the train: fields that slide past, the station platform, the tunnel, and
    /// the light. The train travels towards +x, so the land moves towards -x.
    /// </summary>
    public sealed class Scenery : MonoBehaviour
    {
        const float GroundY = -1.25f;
        const float WrapX = 32f;
        const float TunnelSlide = 40f;
        const float TunnelLength = 30f;
        const float TunnelTail = 14f;
        const float CruiseSpeed = 9f;
        const float SunIntensity = 1.35f;

        static readonly Color AmbientDay = new Color(0.62f, 0.6f, 0.62f);
        static readonly Color AmbientDark = new Color(0.07f, 0.07f, 0.11f);
        static readonly Color SunColor = new Color(1f, 0.95f, 0.86f);

        struct Prop
        {
            public Transform Transform;
            public float Parallax;
        }

        readonly List<Prop> props = new List<Prop>();
        readonly List<Transform> tunnelLights = new List<Transform>();
        Transform land;
        Transform tunnel;
        Transform platform;
        Transform sign;
        Light sun;
        Camera view;
        float platformX;
        bool platformRides;
        float dark;

        public float Speed { get; set; }
        public static float Cruise => CruiseSpeed;
        public Transform Sign => sign;
        public float Darkness => dark;

        public static Scenery Create(Transform parent, Camera view, Light sun)
        {
            var scenery = new GameObject("Scenery").AddComponent<Scenery>();
            scenery.transform.SetParent(parent, false);
            scenery.view = view;
            scenery.sun = sun;
            scenery.Build();
            scenery.SetDark(0f);
            return scenery;
        }

        void Build()
        {
            land = Make.Node("Land", transform, Vector3.zero);
            Make.Box(transform, new Vector3(0f, GroundY - 0.05f, 25f), new Vector3(200f, 0.1f, 60f), Mats.Lit(Palette.Grass), false);
            Make.Box(transform, new Vector3(0f, GroundY - 0.04f, -6f), new Vector3(200f, 0.1f, 8f), Mats.Lit(Palette.GrassDark), false);
            Make.Box(transform, new Vector3(0f, GroundY + 0.01f, 9.5f), new Vector3(200f, 0.02f, 1.6f), Mats.Lit(Make.Hex("D9C39A")), false);
            Make.Box(transform, new Vector3(0f, GroundY + 0.02f, 2.6f), new Vector3(200f, 0.02f, 0.8f), Mats.Lit(Make.Hex("9C8E7C")), false);

            var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

            // Telegraph poles close to the line: they whip past and sell the speed.
            for (float x = -WrapX; x < WrapX; x += 8f)
            {
                var pole = Make.Node("Pole", land, new Vector3(x, GroundY, 3.3f));
                Make.Tube(pole, new Vector3(0f, 1.6f, 0f), new Vector3(0.1f, 1.6f, 0.1f), Mats.Lit(Palette.Trunk));
                Make.Box(pole, new Vector3(0f, 3f, 0f), new Vector3(0.08f, 0.08f, 0.9f), Mats.Lit(Palette.Trunk));
                Add(pole, 1f);
            }

            // Bushes and flowers by the line.
            for (int i = 0; i < 22; i++)
            {
                var bush = Make.Node("Bush", land, new Vector3(R(-WrapX, WrapX), GroundY, R(3.6f, 5.2f)));
                float size = R(0.5f, 0.9f);
                Make.Ball(bush, new Vector3(0f, size * 0.35f, 0f), new Vector3(size * 1.3f, size * 0.8f, size), Mats.Lit(i % 2 == 0 ? Palette.TreeLight : Palette.Tree));
                if (i % 3 == 0)
                    Make.Ball(bush, new Vector3(0.15f, size * 0.7f, -0.2f), 0.14f, Mats.Lit(i % 2 == 0 ? Make.Hex("FF8FA3") : Make.Hex("FFE066")), false);
                Add(bush, 1f);
            }

            // Trees and houses further out.
            for (int i = 0; i < 26; i++)
            {
                var tree = Make.Node("Tree", land, new Vector3(R(-WrapX, WrapX), GroundY, R(6f, 13f)));
                float height = R(1.2f, 2.2f);
                Make.Tube(tree, new Vector3(0f, height * 0.4f, 0f), new Vector3(0.22f, height * 0.4f, 0.22f), Mats.Lit(Palette.Trunk));
                bool round = i % 3 != 0;
                if (round)
                    Make.Ball(tree, new Vector3(0f, height, 0f), new Vector3(1.4f, 1.3f, 1.4f) * R(0.8f, 1.2f), Mats.Lit(i % 2 == 0 ? Palette.Tree : Palette.TreeLight));
                else
                    for (int k = 0; k < 3; k++)
                        Make.Ball(tree, new Vector3(0f, height * 0.8f + k * 0.45f, 0f), new Vector3(1.2f - k * 0.3f, 0.5f, 1.2f - k * 0.3f), Mats.Lit(Palette.Tree));
                Add(tree, 0.75f);
            }

            var walls = new[] { Make.Hex("F4E1C1"), Make.Hex("E9B8A3"), Make.Hex("C9DCEB"), Make.Hex("F6D58E") };
            var roofs = new[] { Make.Hex("C4553B"), Make.Hex("5B6C8F"), Make.Hex("8E5A3C") };
            for (int i = 0; i < 7; i++)
            {
                var house = Make.Node("House", land, new Vector3(-WrapX + i * 9.3f + R(0f, 3f), GroundY, R(10f, 14f)));
                float w = R(1.4f, 2.2f);
                Make.Box(house, new Vector3(0f, 0.7f, 0f), new Vector3(w, 1.4f, 1.6f), Mats.Lit(walls[i % walls.Length]));
                Make.Box(house, new Vector3(0f, 1.62f, 0f), new Vector3(w * 0.78f, w * 0.78f, 1.7f), Mats.Lit(roofs[i % roofs.Length])).Turn(new Vector3(0f, 0f, 45f));
                Make.Box(house, new Vector3(-w * 0.25f, 0.7f, -0.81f), new Vector3(0.3f, 0.3f, 0.02f), Mats.Lit(Make.Hex("5D7EA6")), false);
                Add(house, 0.6f);
            }

            for (int i = 0; i < 6; i++)
            {
                var hill = Make.Node("Hill", land, new Vector3(-WrapX + i * 11f, GroundY - 0.4f, R(18f, 24f)));
                Make.Ball(hill, Vector3.zero, new Vector3(R(10f, 15f), R(4f, 6f), 6f), Mats.Lit(i % 2 == 0 ? Palette.Hill : Palette.TreeLight), false);
                Add(hill, 0.25f);
            }

            BuildPlatform();
            BuildTunnel();
        }

        void Add(Transform prop, float parallax) => props.Add(new Prop { Transform = prop, Parallax = parallax });

        void BuildPlatform()
        {
            platform = Make.Node("Platform", transform, Vector3.zero);
            var stone = Mats.Lit(Make.Hex("BDB3A6"));
            var edge = Mats.Lit(Make.Hex("F2C94C"));
            var post = Mats.Lit(Make.Hex("5C6670"));
            Make.Box(platform, new Vector3(0f, -0.62f, 4.2f), new Vector3(18f, 1.25f, 3.6f), stone);
            Make.Box(platform, new Vector3(0f, 0.01f, 2.5f), new Vector3(18f, 0.03f, 0.18f), edge, false);
            for (float x = -7.5f; x <= 7.5f; x += 5f)
            {
                Make.Tube(platform, new Vector3(x, 1.4f, 5.3f), new Vector3(0.14f, 1.4f, 0.14f), post);
                Make.Box(platform, new Vector3(x + 0.8f, 0.28f, 5.4f), new Vector3(1.2f, 0.08f, 0.4f), Mats.Lit(Palette.Wood));
            }
            Make.Box(platform, new Vector3(0f, 2.85f, 4.9f), new Vector3(18f, 0.12f, 2.4f), Mats.Lit(Make.Hex("A6463C"))).Turn(new Vector3(-8f, 0f, 0f));

            // The station sign: the HUD writes the station's name on it.
            sign = Make.Node("Sign", platform, new Vector3(1.5f, 3.6f, 4.6f));
            Make.Box(sign, Vector3.zero, new Vector3(3.2f, 0.7f, 0.1f), Mats.Lit(Make.Hex("1F4E79")));
            Make.Box(sign, new Vector3(0f, 0f, -0.06f), new Vector3(3.0f, 0.55f, 0.02f), Mats.Lit(Palette.Paper), false);
            Make.Tube(sign, new Vector3(-1.2f, -0.5f, 0.1f), new Vector3(0.06f, 0.4f, 0.06f), post);
            Make.Tube(sign, new Vector3(1.2f, -0.5f, 0.1f), new Vector3(0.06f, 0.4f, 0.06f), post);
        }

        void BuildTunnel()
        {
            tunnel = Make.Node("Tunnel", transform, new Vector3(TunnelSlide, 0f, 0f));
            var rock = Mats.Lit(Palette.Tunnel);
            float centre = TunnelLength / 2f - 6f;
            Make.Box(tunnel, new Vector3(centre, 2f, 2.6f), new Vector3(TunnelLength, 7f, 0.6f), rock);
            Make.Box(tunnel, new Vector3(centre, 2f, 9f), new Vector3(TunnelLength, 12f, 12f), rock);
            Make.Box(tunnel, new Vector3(centre, GroundY + 0.03f, 1.9f), new Vector3(TunnelLength, 0.04f, 1.2f), rock, false);
            // The mouth: a stone arch the train dives into.
            var stone = Mats.Lit(Make.Hex("8A8178"));
            Make.Box(tunnel, new Vector3(-6.2f, 2.5f, 2.3f), new Vector3(0.6f, 8f, 1.2f), stone);
            for (int i = 0; i < 4; i++)
            {
                var lamp = Make.Box(tunnel, new Vector3(-6f + i * 7.5f, 1.4f, 2.28f), new Vector3(0.7f, 0.12f, 0.04f), Mats.Glow(new Color(1.4f, 1.0f, 0.55f)), false).transform;
                tunnelLights.Add(lamp);
            }
            tunnel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Running

        void Update()
        {
            float step = Speed * Time.deltaTime;
            foreach (var prop in props)
            {
                var p = prop.Transform.localPosition;
                p.x -= step * prop.Parallax;
                if (p.x < -WrapX) p.x += WrapX * 2f;
                prop.Transform.localPosition = p;
            }

            if (platformRides)
            {
                platformX -= step;
                if (platformX < -40f)
                {
                    platformRides = false;
                    platform.gameObject.SetActive(false);
                }
            }
            platform.localPosition = new Vector3(platformX, 0f, 0f);

            if (tunnel.gameObject.activeSelf)
                foreach (var lamp in tunnelLights)
                {
                    var p = lamp.localPosition;
                    p.x -= step;
                    if (p.x < -6f) p.x += TunnelLength;
                    lamp.localPosition = p;
                }
        }

        /// <summary>Puts the train at a standstill beside the platform.</summary>
        public void AtStation()
        {
            Speed = 0f;
            platformX = 0f;
            platformRides = false;
            platform.gameObject.SetActive(true);
            tunnel.gameObject.SetActive(false);
            SetDark(0f);
        }

        /// <summary>Rolling through open country, as on the title screen.</summary>
        public void Cruising()
        {
            Speed = CruiseSpeed * 0.6f;
            platform.gameObject.SetActive(false);
            platformRides = false;
            tunnel.gameObject.SetActive(false);
            SetDark(0f);
        }

        public IEnumerator Depart(float seconds)
        {
            platformRides = true;
            yield return Anim.Over(seconds, t => Speed = CruiseSpeed * Anim.In(t));
        }

        public IEnumerator Arrive(float seconds)
        {
            float start = Speed;
            // The platform slides in and stops right where it started.
            float distance = start * seconds * 0.5f;
            platform.gameObject.SetActive(true);
            platformRides = false;
            tunnel.gameObject.SetActive(false);
            yield return Anim.Over(seconds, t =>
            {
                Speed = start * (1f - t);
                platformX = distance * (1f - t) * (1f - t);
            });
            Speed = 0f;
            platformX = 0f;
        }

        public IEnumerator Brake(float seconds)
        {
            float start = Speed;
            yield return Anim.Over(seconds, t => Speed = Mathf.Lerp(start, 1.5f, Anim.Out(t)));
        }

        public IEnumerator Resume(float seconds)
        {
            float start = Speed;
            yield return Anim.Over(seconds, t => Speed = Mathf.Lerp(start, CruiseSpeed, t));
        }

        public IEnumerator EnterTunnel(float seconds)
        {
            tunnel.gameObject.SetActive(true);
            yield return Anim.Over(seconds, t =>
            {
                tunnel.localPosition = new Vector3(Mathf.Lerp(TunnelSlide, 0f, t), 0f, 0f);
                SetDark(Mathf.Clamp01(t * 1.6f - 0.3f));
            });
        }

        public IEnumerator ExitTunnel(float seconds)
        {
            // Jump so the far end sits just off screen, then let it sweep past.
            float from = TunnelTail - (TunnelLength - 6f);
            float to = from - TunnelTail * 2f - 2f;
            yield return Anim.Over(seconds, t =>
            {
                tunnel.localPosition = new Vector3(Mathf.Lerp(from, to, t), 0f, 0f);
                SetDark(1f - Mathf.Clamp01(t * 1.6f));
            });
            tunnel.gameObject.SetActive(false);
            tunnel.localPosition = new Vector3(TunnelSlide, 0f, 0f);
        }

        /// <summary>0 is daylight, 1 is deep in a tunnel.</summary>
        public void SetDark(float amount)
        {
            dark = amount;
            if (sun != null)
            {
                sun.intensity = Mathf.Lerp(SunIntensity, 0f, amount);
                sun.color = SunColor;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(AmbientDay, AmbientDark, amount);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 42f;
            RenderSettings.fogColor = Color.Lerp(Palette.Sky, Palette.Tunnel, amount);
            if (view != null) view.backgroundColor = Color.Lerp(Palette.Sky, Palette.Tunnel, amount);
        }
    }
}
