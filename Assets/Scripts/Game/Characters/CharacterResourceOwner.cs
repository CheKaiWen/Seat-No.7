using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Only owns transient instances; imported prefab assets and cached face maps stay shared.</summary>
    public sealed class CharacterResourceOwner : MonoBehaviour
    {
        public readonly List<Material> Materials = new List<Material>();
        public readonly List<Mesh> Meshes = new List<Mesh>();

        void OnDestroy()
        {
            foreach (var material in Materials) Release(material);
            foreach (var mesh in Meshes) Release(mesh);
        }

        static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }
    }
}
