using EightBallCricket.Simulation;
using UnityEngine;

namespace EightBallCricket.World
{
    /// <summary>Builds the Phase 1 ground: outfield, pitch, creases, rope, wall, stumps and light.</summary>
    public class StadiumManager : MonoBehaviour
    {
        private const int MowingRings = 6;
        private const int RopeSegments = 72;
        private const int WallSegments = 48;

        private PrimitiveFactory factory;
        private Transform pitchMarker;

        public StumpsView StrikerStumps { get; private set; }

        public void Build(PrimitiveFactory primitiveFactory)
        {
            factory = primitiveFactory;
            BuildLight();
            BuildOutfield();
            BuildPitch();
            BuildRing("Rope", FieldGeometry.BoundaryRadius, RopeSegments, 0.14f, 0.2f, Palette.Rope);
            BuildRing("Wall", FieldGeometry.BoundaryRadius + 7f, WallSegments, 2.6f, 0.4f, Palette.Wall);
            StrikerStumps = BuildStumps("StrikerStumps", 0f);
            BuildStumps("BowlerStumps", FieldGeometry.PitchLength);

            pitchMarker = factory.Create(PrimitiveType.Cylinder, "PitchMarker", transform, Vector3.zero, new Vector3(0.34f, 0.004f, 0.34f), Palette.PitchMarker);
            HidePitchMarker();
        }

        public void ShowPitchMarker(Vector3 spot)
        {
            pitchMarker.localPosition = new Vector3(spot.x, 0.022f, spot.z);
            pitchMarker.gameObject.SetActive(true);
        }

        public void HidePitchMarker()
        {
            pitchMarker.gameObject.SetActive(false);
        }

        private void BuildLight()
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            Light sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Sun;
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.55f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.Ambient;
        }

        private void BuildOutfield()
        {
            Transform ground = Group("Outfield");
            Disc(ground, "Outside", 150f, -0.08f, Palette.GrassOutside);
            for (int i = MowingRings; i >= 1; i--)
            {
                float radius = (FieldGeometry.BoundaryRadius + 1.5f) * i / MowingRings;
                Disc(ground, "Mown" + i, radius, -0.01f * i, i % 2 == 0 ? Palette.GrassDark : Palette.GrassLight);
            }
        }

        /// <param name="top">Height of the disc's upper face.</param>
        private void Disc(Transform parent, string name, float radius, float top, Color color)
        {
            const float halfThickness = 0.05f;
            Vector3 position = FieldGeometry.FieldCentre + Vector3.up * (top - halfThickness);
            factory.Create(PrimitiveType.Cylinder, name, parent, position, new Vector3(radius * 2f, halfThickness, radius * 2f), color);
        }

        private void BuildPitch()
        {
            Transform pitch = Group("Pitch");
            Slab(pitch, "Surface", 0f, FieldGeometry.PitchLength * 0.5f, FieldGeometry.PitchHalfWidth * 2f, FieldGeometry.PitchLength + 3f, 0.004f, Palette.PitchClay);
            CreaseLines(pitch, "Striker", 0f, 1f);
            CreaseLines(pitch, "Bowler", FieldGeometry.PitchLength, -1f);
        }

        private void CreaseLines(Transform parent, string end, float stumpsZ, float towardsMiddle)
        {
            const float width = 0.05f;
            const float returnCreaseX = 1.32f;
            float poppingZ = stumpsZ + FieldGeometry.CreaseDistance * towardsMiddle;
            Slab(parent, end + "BowlingCrease", 0f, stumpsZ, returnCreaseX * 2f, width, 0.012f, Palette.Chalk);
            Slab(parent, end + "PoppingCrease", 0f, poppingZ, FieldGeometry.PitchHalfWidth * 2f, width, 0.012f, Palette.Chalk);
            for (int side = -1; side <= 1; side += 2)
            {
                Slab(parent, end + "ReturnCrease", returnCreaseX * side, stumpsZ + 0.1f * towardsMiddle, width, 2.2f, 0.012f, Palette.Chalk);
                // Wide guideline, matching the off-side limit in BowlingSettings.
                Slab(parent, end + "WideLine", 0.89f * side, (stumpsZ + poppingZ) * 0.5f, 0.03f, FieldGeometry.CreaseDistance, 0.012f, Palette.Chalk);
            }
        }

        private void Slab(Transform parent, string name, float x, float z, float width, float length, float top, Color color)
        {
            const float thickness = 0.02f;
            factory.Create(PrimitiveType.Cube, name, parent, new Vector3(x, top - thickness * 0.5f, z), new Vector3(width, thickness, length), color);
        }

        private void BuildRing(string name, float radius, int segments, float height, float depth, Color color)
        {
            Transform ring = Group(name);
            float width = 2f * Mathf.PI * radius / segments * 1.02f;
            for (int i = 0; i < segments; i++)
            {
                float degrees = 360f * i / segments;
                Vector3 position = FieldGeometry.FieldCentre + ShotResolver.AngleToDirection(degrees) * radius + Vector3.up * (height * 0.5f - 0.06f);
                Transform piece = factory.Create(PrimitiveType.Cube, name + i, ring, position, new Vector3(width, height, depth), color);
                piece.localRotation = Quaternion.Euler(0f, degrees, 0f);
            }
        }

        private StumpsView BuildStumps(string name, float z)
        {
            Transform holder = Group(name);
            holder.localPosition = new Vector3(0f, 0f, z);
            StumpsView stumps = holder.gameObject.AddComponent<StumpsView>();
            stumps.Build(factory);
            return stumps;
        }

        private Transform Group(string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }
    }
}
