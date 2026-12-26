// Just enough of the UnityEngine object model to run the game's scripts headlessly.
// This is a test double, not the engine: a pass here does not replace pressing Play in Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute { public string menuName { get; set; } public string fileName { get; set; } }
    [AttributeUsage(AttributeTargets.Class)] public class DefaultExecutionOrder : Attribute { public int order; public DefaultExecutionOrder(int o) { order = o; } }

    public class Object
    {
        public string name = "";
        public static void Destroy(Object o) { if (o is Component c && c.gameObject != null) c.gameObject.Remove(c); }
        public static T Instantiate<T>(T original, Transform parent) where T : Object => throw new NotSupportedException();
    }
    public class ScriptableObject : Object { }
    public class Material : Object { public Color color; public bool enableInstancing; public Material() { } public Material(Material m) { } }
    public class Font : Object { }
    public static class Resources { public static T GetBuiltinResource<T>(string n) where T : new() => new T(); }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class Collider : Component { }
    public class AudioListener : Behaviour { }
    public class Renderer : Component { public Material sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; }
    public class TrailRenderer : Renderer { public bool emitting; public float time, startWidth, endWidth; public Color startColor, endColor; public void Clear() { } }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity, shadowStrength; public LightShadows shadows; }
    public class Camera : Behaviour
    {
        public CameraClearFlags clearFlags; public Color backgroundColor;
        public float nearClipPlane, farClipPlane, fieldOfView = 60;
        public float aspect => (float)Screen.width / Screen.height;
    }

    public class Transform : Component
    {
        public Transform parent;
        public readonly List<Transform> children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 lossyScale => parent == null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Quaternion rotation
        {
            get => parent == null ? localRotation : parent.rotation * localRotation;
            set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value;
        }
        public virtual Vector3 position
        {
            get => parent == null ? localPosition : parent.position + parent.rotation * Vector3.Scale(parent.lossyScale, localPosition);
            set
            {
                if (parent == null) { localPosition = value; return; }
                Vector3 d = Quaternion.Inverse(parent.rotation) * (value - parent.position), s = parent.lossyScale;
                localPosition = new Vector3(d.x / s.x, d.y / s.y, d.z / s.z);
            }
        }
        public Vector3 up => rotation * Vector3.up;
        public void SetParent(Transform p, bool worldPositionStays)
        {
            parent?.children.Remove(this);
            parent = p;
            p?.children.Add(this);
        }
        public void Rotate(Vector3 euler, Space space)
        {
            Quaternion q = Quaternion.Euler(euler.x, euler.y, euler.z);
            rotation = space == Space.World ? q * rotation : rotation * q;
        }
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(.5f, .5f), anchorMax = new Vector2(.5f, .5f), offsetMin, offsetMax, sizeDelta, pivot = new Vector2(.5f, .5f);
        public Vector3? screenPosition;
        public override Vector3 position { get => screenPosition ?? base.position; set => screenPosition = value; }
    }

    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        public readonly List<Component> components = new List<Component>();
        public Transform transform;
        public string tag = "";
        public bool activeSelf = true;
        public PrimitiveType? primitive;
        public bool activeInHierarchy { get { for (Transform t = transform; t != null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }

        public GameObject(string name, params Type[] types)
        {
            this.name = name;
            transform = types.Contains(typeof(RectTransform)) ? new RectTransform() : new Transform();
            Add(transform);
            All.Add(this);
        }
        public T AddComponent<T>() where T : Component
        {
            var c = (T)Activator.CreateInstance(typeof(T));
            Add(c);
            if (c is MonoBehaviour m) Engine.Register(m);
            return c;
        }
        private void Add(Component c) { c.gameObject = this; components.Add(c); }
        public void Remove(Component c) => components.Remove(c);
        public T GetComponent<T>() => components.OfType<T>().FirstOrDefault();
        public void SetActive(bool a) => activeSelf = a;
        public static GameObject CreatePrimitive(PrimitiveType t)
        {
            var go = new GameObject(t.ToString()) { primitive = t };
            go.AddComponent<Renderer>();
            go.AddComponent<Collider>();
            return go;
        }
    }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube }
    public enum Space { World, Self }
    public enum LightType { Directional }
    public enum LightShadows { None, Hard, Soft }
    public enum CameraClearFlags { SolidColor }
    public enum ScreenOrientation { Portrait }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public enum RenderMode { ScreenSpaceOverlay }
    public enum FontStyle { Bold }
    public enum HorizontalWrapMode { Wrap }
    public enum VerticalWrapMode { Overflow }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }

    public struct Touch { public int fingerId; public Vector2 position; public TouchPhase phase; }

    public static class Input
    {
        public static readonly List<Touch> touches = new List<Touch>();
        public static int touchCount => touches.Count;
        public static Touch GetTouch(int i) => touches[i];
        public static Vector3 mousePosition => Vector3.zero;
        public static bool GetMouseButtonDown(int b) => false;
        public static bool GetMouseButtonUp(int b) => false;
    }
    public static class Time { public static float deltaTime, unscaledTime; }
    public static class SleepTimeout { public const int NeverSleep = -1; }
    public static class Screen
    {
        public static int width = 1080, height = 1920, sleepTimeout;
        public static ScreenOrientation orientation;
        public static Rect safeArea => new Rect(0, 0, width, height);
    }
    public static class Application { public static int targetFrameRate; }
    public static class QualitySettings { public static int vSyncCount; public static float shadowDistance; }
    public static class RenderSettings { public static Rendering.AmbientMode ambientMode; public static Color ambientLight; }
    public static class Debug
    {
        public static void Log(object o) => Console.WriteLine(o);
        public static void LogError(object o, Object c = null) => throw new Exception("LogError: " + o);
    }
    public static class Random
    {
        public static System.Random Source = new System.Random(1);
        public static float value => (float)Source.NextDouble();
        public static int Range(int a, int b) => Source.Next(a, b);
        public static float Range(float a, float b) => a + (b - a) * value;
    }

    public class Canvas : Behaviour { public RenderMode renderMode; public float scaleFactor => Screen.width / 1080f; }

    /// <summary>Runs Awake, Update and LateUpdate in Unity's order.</summary>
    public static class Engine
    {
        private static readonly List<MonoBehaviour> behaviours = new List<MonoBehaviour>();
        private static readonly Dictionary<(Type, string), MethodInfo> cache = new Dictionary<(Type, string), MethodInfo>();
        public static void Reset() { behaviours.Clear(); GameObject.All.Clear(); Input.touches.Clear(); }
        public static void Register(MonoBehaviour m)
        {
            int at = behaviours.FindIndex(b => Order(b) > Order(m));
            if (at < 0) behaviours.Add(m); else behaviours.Insert(at, m);
        }
        public static void Awake(MonoBehaviour m) => Call(m, "Awake");
        public static void Tick(float dt)
        {
            Time.deltaTime = dt;
            Time.unscaledTime += dt;
            foreach (string message in new[] { "Update", "LateUpdate" })
                foreach (MonoBehaviour m in behaviours)
                    if (m.enabled && m.gameObject.activeInHierarchy) Call(m, message);
        }
        private static int Order(MonoBehaviour m) => m.GetType().GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;
        private static void Call(MonoBehaviour m, string message)
        {
            var key = (m.GetType(), message);
            if (!cache.TryGetValue(key, out MethodInfo method))
                cache[key] = method = m.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(m, null);
        }
    }
}

namespace UnityEngine.Rendering
{
    public enum AmbientMode { Flat }
    public enum ShadowCastingMode { Off, On }
}

namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour { public Color color; public bool raycastTarget; public RectTransform rectTransform => (RectTransform)transform; }
    public class Image : Graphic { }
    public class Text : Graphic
    {
        public Font font; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public string text = "";
        public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow;
    }
    public class Outline : MonoBehaviour { public Color effectColor; public Vector2 effectDistance; }
    public class CanvasScaler : MonoBehaviour { public enum ScaleMode { ScaleWithScreenSize } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight; }
}
