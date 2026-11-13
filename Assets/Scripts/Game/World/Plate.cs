using UnityEngine;

namespace SeatSeven
{
    /// <summary>A seat number plate with a seven-segment number. The 7 plate is gold and can be dragged.</summary>
    public sealed class Plate : MonoBehaviour
    {
        const float Width = 0.36f;
        const float Height = 0.42f;
        const float Depth = 0.05f;
        const float DigitHeight = 0.27f;
        const float DigitWidth = 0.16f;
        const float Stroke = 0.045f;

        // Segments a b c d e f g, lit per digit.
        static readonly string[] Digits = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };

        readonly GameObject[] segments = new GameObject[7];
        Light glow;
        Transform face;

        public int Number { get; private set; }
        public bool IsSeven => Number == 7;
        public Transform Face => face;

        public static Plate Create(Transform parent, int number)
        {
            var plate = new GameObject("Plate " + number).AddComponent<Plate>();
            plate.transform.SetParent(parent, false);
            plate.Build(number);
            return plate;
        }

        void Build(int number)
        {
            Number = number;
            bool seven = number == 7;
            face = Make.Node("Face", transform, Vector3.zero);

            var bodyColor = seven ? Palette.Gold : Palette.PlateCream;
            Make.Box(face, Vector3.zero, new Vector3(Width, Height, Depth), seven ? Mats.Glow(Palette.GoldBright) : Mats.Lit(bodyColor));
            Make.Box(face, new Vector3(0f, 0f, Depth * 0.5f), new Vector3(Width + 0.04f, Height + 0.04f, 0.02f), Mats.Lit(seven ? Palette.WoodDark : Palette.Wood));

            var digitMaterial = seven ? Mats.Glow(Palette.SevenDigit) : Mats.Lit(Palette.Digit);
            float z = -Depth * 0.5f - 0.006f;
            float half = DigitHeight * 0.5f;
            float w = DigitWidth * 0.5f;
            var horizontal = new Vector3(DigitWidth, Stroke, 0.012f);
            var vertical = new Vector3(Stroke, half + Stroke * 0.5f, 0.012f);
            segments[0] = Make.Box(face, new Vector3(0f, half, z), horizontal, digitMaterial, false);
            segments[1] = Make.Box(face, new Vector3(w, half * 0.5f, z), vertical, digitMaterial, false);
            segments[2] = Make.Box(face, new Vector3(w, -half * 0.5f, z), vertical, digitMaterial, false);
            segments[3] = Make.Box(face, new Vector3(0f, -half, z), horizontal, digitMaterial, false);
            segments[4] = Make.Box(face, new Vector3(-w, -half * 0.5f, z), vertical, digitMaterial, false);
            segments[5] = Make.Box(face, new Vector3(-w, half * 0.5f, z), vertical, digitMaterial, false);
            segments[6] = Make.Box(face, new Vector3(0f, 0f, z), horizontal, digitMaterial, false);

            string lit = Digits[Mathf.Clamp(number, 0, 9)];
            for (int i = 0; i < 7; i++) segments[i].SetActive(lit.IndexOf((char)('a' + i)) >= 0);

            if (seven)
            {
                // Lean the seven's stem, like a hand-painted 7.
                segments[1].transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                segments[2].transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                segments[2].transform.localPosition += new Vector3(-0.025f, 0f, 0f);

                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(transform, false);
                light.transform.localPosition = new Vector3(0f, 0f, -0.3f);
                light.type = LightType.Point;
                light.color = Palette.Gold;
                light.range = 1.6f;
                light.intensity = 1.2f;
                light.shadows = LightShadows.None;
                glow = light;

                var collider = gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(Width + 0.25f, Height + 0.25f, 0.3f);
            }
        }

        void Update()
        {
            if (glow != null) glow.intensity = 1.0f + 0.35f * Mathf.Sin(Time.time * 2.4f);
            // Plates always turn to the camera, so the numbers stay readable from any angle.
            transform.rotation = Compartment.PlateTurn(transform.position);
        }

        /// <summary>Flash the 7 when its luck saves someone.</summary>
        public System.Collections.IEnumerator Flash()
        {
            if (glow == null) yield break;
            yield return Anim.Over(0.9f, t =>
            {
                float pulse = Anim.Hump(t);
                face.localScale = Vector3.one * (1f + 0.6f * pulse);
                glow.range = 1.4f + 3f * pulse;
                glow.intensity = 1.2f + 6f * pulse;
            });
            face.localScale = Vector3.one;
        }

        /// <summary>Dim the 7 once its luck is used up.</summary>
        public void SetSpent(bool spent)
        {
            if (glow != null) glow.enabled = !spent;
            face.localScale = spent ? Vector3.one * 0.85f : Vector3.one;
        }
    }
}
