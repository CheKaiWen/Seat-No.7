using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>How a surface is drawn.</summary>
    public enum Surface
    {
        /// <summary>Scenery: the ordinary lit material.</summary>
        Lit,
        /// <summary>Cel-shaded cloth and props.</summary>
        Toon,
        /// <summary>Cel-shaded skin, with a warm shade.</summary>
        Skin,
        /// <summary>The face: painted texture, flattened light, no cast shadows.</summary>
        Face,
        /// <summary>Hair: cel-shaded with a highlight ring.</summary>
        Hair,
        /// <summary>Unlit and bright.</summary>
        Glow,
        /// <summary>See-through.</summary>
        Glass,
    }

    /// <summary>A material described as data, so models can be built without Unity.</summary>
    public sealed class MatSpec
    {
        public string Name;
        public Surface Surface;
        public Color Color = Color.white;
        /// <summary>Tint of the shaded side for cel-shaded surfaces.</summary>
        public Color Shade = new Color(0.74f, 0.7f, 0.84f);
        public float Outline = 0.003f;
        /// <summary>Strength of the crisp highlight (hair ring, metal glint).</summary>
        public float Gloss;
        public Color Emission = Color.black;
        /// <summary>For Lit: 0 matte to 1 mirror-smooth.</summary>
        public float Smoothness = 0.18f;
        public float Metallic;
        /// <summary>For hair: height of the highlight ring and its width, in the head's own space.</summary>
        public float RingY, RingWidth;
        /// <summary>If set, the colour fades to this along the v texture coordinate (hair tips).</summary>
        public Color? Tip;
        /// <summary>For Lit: the name of a procedural pattern (see Patterns), or null for a flat colour.</summary>
        public string Pattern;
        public Vector2 Tiling = Vector2.one;
    }

    /// <summary>A joint or group in a model. Its kits hold the geometry, one per material.</summary>
    public sealed class ModelNode
    {
        public string Name;
        public Vector3 Position;
        public ModelNode Parent;
        public readonly List<ModelNode> Children = new List<ModelNode>();
        public readonly Dictionary<string, MeshKit> Kits = new Dictionary<string, MeshKit>();

        /// <summary>Position in the model's root space, with every node unturned.</summary>
        public Vector3 RootPosition => Parent == null ? Position : Parent.RootPosition + Position;
    }

    /// <summary>
    /// A model as plain data: a tree of nodes, each with geometry per material. Unity turns it into
    /// GameObjects (ModelView); the preview tool rasterises it directly.
    /// </summary>
    public class Model
    {
        public readonly ModelNode Root = new ModelNode { Name = "Root" };
        public readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>();
        public readonly Dictionary<string, ModelNode> Nodes = new Dictionary<string, ModelNode>();
        /// <summary>Placement applied to every shape added from now on, in the current node's space.</summary>
        public readonly Xf Xf = new Xf();

        public Model() => Nodes[Root.Name] = Root;

        public ModelNode Node(string name, ModelNode parent, Vector3 position)
        {
            var node = new ModelNode { Name = name, Parent = parent, Position = position };
            parent.Children.Add(node);
            Nodes[name] = node;
            return node;
        }

        /// <summary>The geometry bucket for one material under one node.</summary>
        public MeshKit Kit(ModelNode node, string material)
        {
            if (!node.Kits.TryGetValue(material, out var kit))
                node.Kits[material] = kit = new MeshKit { Xf = Xf };
            return kit;
        }

        public MatSpec Mat(string name, Surface surface, Color color)
        {
            if (!Materials.TryGetValue(name, out var spec))
                Materials[name] = spec = new MatSpec { Name = name };
            spec.Surface = surface;
            spec.Color = color;
            return spec;
        }

        public bool HasMat(string name) => Materials.ContainsKey(name);

        public IEnumerable<ModelNode> AllNodes()
        {
            var stack = new Stack<ModelNode>();
            stack.Push(Root);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                yield return node;
                foreach (var child in node.Children) stack.Push(child);
            }
        }
    }
}
