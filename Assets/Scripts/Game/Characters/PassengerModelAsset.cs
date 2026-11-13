using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>A real reusable character prefab, with articulated joints and eight expression maps.</summary>
    public sealed class PassengerModelAsset : MonoBehaviour
    {
        public string CastId;
        public Kind Kind;
        public bool Standing;
        public Transform Pose, Head, ArmLeft, ArmRight, LegLeft, LegRight, Propeller;
        public Material Face, Skin, Top, Bottom;
        public Texture2D[] Expressions;
        public float HeadY, HeadRadius, HeadTop, HipHeight;

        public static string ResourceKey(string id, Kind kind, bool standing) =>
            "ChibiPassengers/" + id + "_" + kind + (standing ? "_Standing" : "");

        public CharacterRig CreateRig(CastSpec spec)
        {
            var owner = gameObject.AddComponent<CharacterResourceOwner>();
            var copies = new Dictionary<Material, Material>();
            Material Own(Material original)
            {
                if (original == null) return null;
                if (copies.TryGetValue(original, out var copy)) return copy;
                copy = new Material(original);
                copies.Add(original, copy);
                owner.Materials.Add(copy);
                return copy;
            }
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = Own(materials[i]);
                renderer.sharedMaterials = materials;
            }
            if (Expressions != null)
                for (int i = 0; i < Expressions.Length; i++)
                    if (Expressions[i] != null) FacePainter.Register(CastId, (SeatSeven.Face)i, Expressions[i]);
            return new CharacterRig
            {
                Spec = spec, Root = transform, Pose = Pose, Head = Head, ArmLeft = ArmLeft, ArmRight = ArmRight,
                LegLeft = LegLeft, LegRight = LegRight, Propeller = Propeller, Face = Own(Face), Skin = Own(Skin),
                Top = Own(Top), Bottom = Own(Bottom), HeadY = HeadY, HeadRadius = HeadRadius, HeadTop = HeadTop, HipHeight = HipHeight,
            };
        }
    }
}
