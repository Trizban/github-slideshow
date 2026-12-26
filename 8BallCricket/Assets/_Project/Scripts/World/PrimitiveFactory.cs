using System.Collections.Generic;
using UnityEngine;

namespace EightBallCricket.World
{
    /// <summary>
    /// Creates collider-free primitives that share one material per colour, so they batch.
    /// The base material is a project asset, which keeps its shader in Android builds
    /// (Shader.Find on an unreferenced shader works in the Editor and fails on device).
    /// </summary>
    public sealed class PrimitiveFactory
    {
        private readonly Material litTemplate;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public PrimitiveFactory(Material litTemplate)
        {
            this.litTemplate = litTemplate;
        }

        public Transform Create(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localScale = scale;
            return t;
        }

        private Material MaterialFor(Color color)
        {
            Material material;
            if (materials.TryGetValue(color, out material)) return material;
            material = new Material(litTemplate);
            material.color = color;
            material.enableInstancing = true;
            materials.Add(color, material);
            return material;
        }
    }
}
