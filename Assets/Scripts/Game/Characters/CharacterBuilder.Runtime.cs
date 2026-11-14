using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeatSeven
{
    /// <summary>The joints and private materials used by the existing passenger performances.</summary>
    public sealed class CharacterRig
    {
        public CastSpec Spec;
        public Transform Root, Pose, Head, ArmLeft, ArmRight, LegLeft, LegRight, Propeller;
        public Material Face, Skin, Top, Bottom;
        public float Scale = 1f, HeadY, HeadRadius, HeadTop, HipHeight;
        /// <summary>Set only on the simple primitive characters, whose expressions reshape these instead of painting a face.</summary>
        public Transform[] Eyes;
        public Transform Mouth;
        public float EyeSize;
    }

    public sealed partial class CharacterBuilder
    {
        public static CharacterRig Build(Transform parent, CastSpec spec, Kind kind, bool standing = false)
        {
            if (Simple) return SimpleCharacter.Build(parent, spec, kind, standing);
            string key = PassengerModelAsset.ResourceKey(spec.Id, kind, standing);
            var source = Chibi ? Resources.Load<GameObject>(key) : null;
            if (source != null && source.GetComponent<PassengerModelAsset>() != null)
            {
                var instance = Object.Instantiate(source, parent, false).GetComponent<PassengerModelAsset>();
                instance.name = spec.Id + " · Passenger";
                return instance.CreateRig(spec);
            }
            return CharacterRuntime.Create(parent, Build(spec, kind, standing));
        }
    }

    /// <summary>Converts the authored mesh data to real Unity renderers without changing game rules.</summary>
    public static class CharacterRuntime
    {
        public static CharacterRig Create(Transform parent, CharacterModel model)
        {
            var owner = new GameObject(model.Spec.Id + " · Passenger").AddComponent<CharacterResourceOwner>();
            owner.transform.SetParent(parent, false);
            var nodes = new Dictionary<ModelNode, Transform>();
            var mats = new Dictionary<string, Material>();
            foreach (var pair in model.Materials)
            {
                var material = MaterialFor(pair.Value, model.Spec);
                mats.Add(pair.Key, material);
                owner.Materials.Add(material);
            }
            Transform Add(ModelNode n, Transform p)
            {
                var t = new GameObject(n.Name).transform;
                t.SetParent(p, false);
                t.localPosition = n.Position;
                nodes.Add(n, t);
                foreach (var pair in n.Kits)
                {
                    if (pair.Value.IsEmpty) continue;
                    var shape = new GameObject(pair.Key);
                    shape.transform.SetParent(t, false);
                    var mesh = pair.Value.ToMesh(model.Spec.Id + "_" + n.Name + "_" + pair.Key);
                    owner.Meshes.Add(mesh);
                    shape.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = shape.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = mats[pair.Key];
                    renderer.shadowCastingMode = pair.Key == "Face" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.receiveShadows = pair.Key != "Face";
                }
                foreach (var child in n.Children) Add(child, t);
                return t;
            }
            Add(model.Root, owner.transform);
            Transform Joint(ModelNode n) => n != null && nodes.TryGetValue(n, out var joint) ? joint : null;
            return new CharacterRig
            {
                Spec = model.Spec, Root = owner.transform, Pose = Joint(model.Pose), Head = Joint(model.Head),
                ArmLeft = Joint(model.ArmL), ArmRight = Joint(model.ArmR), LegLeft = Joint(model.LegL), LegRight = Joint(model.LegR),
                Propeller = Joint(model.Propeller), HeadY = model.HeadY, HeadRadius = model.HeadRadius, HeadTop = model.HeadTop, HipHeight = model.HipHeight,
                Face = mats["Face"], Skin = mats["Skin"], Top = mats["Top"], Bottom = mats["Bottom"],
            };
        }

        public static Material MaterialFor(MatSpec spec, CastSpec cast)
        {
            Material material;
            if (spec.Surface == Surface.Glow) material = Mats.OwnGlow(spec.Color);
            else if (spec.Surface == Surface.Glass) material = Mats.OwnFade(spec.Color);
            else if (spec.Surface == Surface.Lit) material = Mats.Own(spec.Color);
            else material = Mats.Toon(spec.Color, spec.Shade, spec.Outline * 0.28f, spec.Gloss * 0.28f);
            material.name = cast.Id + " · " + spec.Name;
            if (material.HasProperty("_SurfaceKind"))
            {
                material.SetFloat("_SurfaceKind", spec.Surface == Surface.Face ? 1f : spec.Surface == Surface.Hair ? 2f : 0f);
                material.SetColor("_TipColor", spec.Tip ?? spec.Color);
                material.SetFloat("_TipBlend", spec.Tip.HasValue ? 1f : 0f);
                material.SetFloat("_RingY", spec.RingY);
                material.SetFloat("_RingWidth", spec.RingWidth);
            }
            if (spec.Surface == Surface.Face)
            {
                material.SetTexture("_BaseMap", FacePainter.Get(cast.Id, cast.Face, Face.Normal));
                if (material.HasProperty("_RimColor")) material.SetColor("_RimColor", new Color(1f, 0.92f, 0.88f, 0.08f));
                if (material.HasProperty("_OutlineColor")) material.SetColor("_OutlineColor", Geo.Mix(cast.Skin, Geo.Hex("A06169"), 0.6f));
            }
            if (spec.Gloss > 0f && material.HasProperty("_HighlightSize")) material.SetFloat("_HighlightSize", 0.025f);
            return material;
        }
    }
}
