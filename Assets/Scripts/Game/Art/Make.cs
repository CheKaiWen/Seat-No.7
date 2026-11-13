using UnityEngine;

namespace SeatSeven
{
    /// <summary>Builds the toy-like scene out of Unity's primitive shapes.</summary>
    public static class Make
    {
        public static Transform Node(string name, Transform parent, Vector3 localPosition)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = localPosition;
            return node;
        }

        public static GameObject Shape(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material,
            bool shadows = true)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = type.ToString();
            var collider = shape.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return shape;
        }

        public static GameObject Box(Transform parent, Vector3 position, Vector3 scale, Material material, bool shadows = true) =>
            Shape(PrimitiveType.Cube, parent, position, scale, material, shadows);

        public static GameObject Ball(Transform parent, Vector3 position, float size, Material material, bool shadows = true) =>
            Shape(PrimitiveType.Sphere, parent, position, Vector3.one * size, material, shadows);

        public static GameObject Ball(Transform parent, Vector3 position, Vector3 scale, Material material, bool shadows = true) =>
            Shape(PrimitiveType.Sphere, parent, position, scale, material, shadows);

        /// <summary>A cylinder. Unity's is 2 units tall, so scale.y is half the height.</summary>
        public static GameObject Tube(Transform parent, Vector3 position, Vector3 scale, Material material, bool shadows = true) =>
            Shape(PrimitiveType.Cylinder, parent, position, scale, material, shadows);

        public static GameObject Pill(Transform parent, Vector3 position, Vector3 scale, Material material, bool shadows = true) =>
            Shape(PrimitiveType.Capsule, parent, position, scale, material, shadows);

        public static GameObject Quad(Transform parent, Vector3 position, Vector3 scale, Material material) =>
            Shape(PrimitiveType.Quad, parent, position, scale, material, false);

        public static T Turn<T>(this T shape, Vector3 euler) where T : Object
        {
            var transform = shape is GameObject go ? go.transform : (shape as Component).transform;
            transform.localRotation = Quaternion.Euler(euler);
            return shape;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var color);
            return color;
        }
    }
}
