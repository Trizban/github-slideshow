// Hosts the real game scripts in WebAssembly. main.js draws what Frame() and Ui() describe.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using EightBallCricket.Ball;
using EightBallCricket.Bowling;
using EightBallCricket.Core;
using UnityEngine;
using UnityEngine.UI;

public static partial class Preview
{
    private const int FloatsPerPart = 11;
    private const int HeaderFloats = 9;

    private static readonly List<GameObject> statics = new List<GameObject>();
    private static readonly List<GameObject> movers = new List<GameObject>();
    private static readonly Queue<Touch> pending = new Queue<Touch>();
    private static Touch? held;
    private static Camera camera;
    private static TrailRenderer trail;
    private static Canvas canvas;
    private static double[] frame;
    private static string lastUi = "";

    public static void Main() { }

    [JSExport]
    internal static void Start(int width, int height)
    {
        Resize(width, height);
        UnityEngine.Random.Source = new System.Random();
        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        var settings = new GameSettings();
        // Same values as Settings/Delivery_Fast.asset, which are the class defaults.
        settings.bowling.deliveries = new[] { new DeliveryProfile() };
        Set(manager, "settings", settings);
        Set(manager, "litMaterial", new Material());
        Set(manager, "trailMaterial", new Material());
        Engine.Awake(manager);

        camera = Find<Camera>();
        canvas = Find<Canvas>();
        trail = Find<TrailRenderer>();
        foreach (GameObject go in GameObject.All.Where(g => g.primitive != null)) (IsStatic(go) ? statics : movers).Add(go);
        frame = new double[HeaderFloats + movers.Count * FloatsPerPart];
    }

    [JSExport]
    internal static void Resize(int width, int height)
    {
        Screen.width = width;
        Screen.height = height;
    }

    /// <summary>Phase: 0 began, 1 moved, 2 ended, 3 cancelled. Pixels, origin at the bottom left.</summary>
    [JSExport]
    internal static void Pointer(int phase, double x, double y)
    {
        TouchPhase p = phase == 0 ? TouchPhase.Began : phase == 1 ? TouchPhase.Moved : phase == 2 ? TouchPhase.Ended : TouchPhase.Canceled;
        pending.Enqueue(new Touch { fingerId = 0, phase = p, position = new Vector2((float)x, (float)y) });
    }

    /// <summary>Shape and colour of each part, plus full transforms for the ones that never move.</summary>
    [JSExport]
    internal static string Parts()
    {
        return "{\"statics\":[" + string.Join(",", statics.Select(g => $"[{(int)g.primitive},{C(ColorOf(g))},{V(g.transform.position)},{Q(g.transform.rotation)},{V(g.transform.lossyScale)}]"))
             + "],\"movers\":[" + string.Join(",", movers.Select(g => $"[{(int)g.primitive},{C(ColorOf(g))}]"))
             + "],\"ball\":" + movers.FindIndex(g => g.name == "BallMesh") + "}";
    }

    [JSExport]
    internal static double[] Frame(double dt)
    {
        FeedTouch();
        Engine.Tick((float)dt);

        int i = 0;
        Put(ref i, camera.transform.position);
        Put(ref i, camera.transform.rotation);
        frame[i++] = camera.fieldOfView;
        frame[i++] = trail.emitting ? 1 : 0;
        foreach (GameObject go in movers)
        {
            Transform t = go.transform;
            frame[i++] = go.activeInHierarchy ? 1 : 0;
            Put(ref i, t.position);
            Put(ref i, t.rotation);
            Put(ref i, t.lossyScale);
        }
        return frame;
    }

    /// <summary>HUD as JSON, or null when nothing changed.</summary>
    [JSExport]
    internal static string Ui()
    {
        var items = new List<string>();
        foreach (Transform child in canvas.transform.children) Walk(child, 0, 0, Screen.width, Screen.height, items);
        string json = "[" + string.Join(",", items) + "]";
        if (json == lastUi) return null;
        lastUi = json;
        return json;
    }

    /// <summary>
    /// Unity reports a held finger on every frame and never two phases at once, so began and ended
    /// each get their own tick while moves in between are merged.
    /// </summary>
    private static void FeedTouch()
    {
        UnityEngine.Input.touches.Clear();
        Touch? now = null;
        while (pending.Count > 0)
        {
            Touch next = pending.Peek();
            if (now.HasValue && (now.Value.phase != TouchPhase.Moved || next.phase != TouchPhase.Moved)) break;
            now = pending.Dequeue();
        }
        if (!now.HasValue && held.HasValue)
        {
            Touch still = held.Value;
            still.phase = TouchPhase.Stationary;
            now = still;
        }
        if (!now.HasValue) return;
        bool over = now.Value.phase == TouchPhase.Ended || now.Value.phase == TouchPhase.Canceled;
        held = over ? null : now;
        UnityEngine.Input.touches.Add(now.Value);
    }

    private static bool IsStatic(GameObject go)
    {
        bool inStadium = false;
        for (Transform t = go.transform; t != null; t = t.parent)
        {
            if (t.gameObject.name == "StrikerStumps" || t.gameObject.name == "PitchMarker") return false;
            if (t.gameObject.name == "Stadium") inStadium = true;
        }
        return inStadium;
    }

    private static void Walk(Transform t, float x0, float y0, float x1, float y1, List<string> items)
    {
        if (!t.gameObject.activeSelf || !(t is RectTransform r)) return;
        float k = Screen.width / 1080f, w = x1 - x0, h = y1 - y0;
        float ax = x0 + w * r.anchorMin.x + r.offsetMin.x, bx = x0 + w * r.anchorMax.x + r.offsetMax.x;
        float ay = y0 + h * r.anchorMin.y + r.offsetMin.y, by = y0 + h * r.anchorMax.y + r.offsetMax.y;
        if (r.anchorMin.x == r.anchorMax.x)
        {
            float px = r.screenPosition?.x ?? ax, py = r.screenPosition?.y ?? ay;
            ax = px - r.sizeDelta.x * k * r.pivot.x; bx = ax + r.sizeDelta.x * k;
            ay = py - r.sizeDelta.y * k * r.pivot.y; by = ay + r.sizeDelta.y * k;
        }
        Quaternion q = r.localRotation;
        string box = $"\"r\":[{F(ax)},{F(ay)},{F(bx)},{F(by)}],\"a\":{F(2 * Mathf.Atan2(q.z, q.w) * Mathf.Rad2Deg)},\"pv\":[{F(r.pivot.x)},{F(r.pivot.y)}]";
        Image image = t.GetComponent<Image>();
        Text text = t.GetComponent<Text>();
        if (image != null) items.Add($"{{{box},\"c\":{C(image.color)}}}");
        if (text != null && text.enabled) items.Add($"{{{box},\"c\":{C(text.color)},\"s\":{F(text.fontSize * k * r.localScale.x)},\"al\":{(int)text.alignment},\"o\":{(t.GetComponent<Outline>() != null ? 1 : 0)},\"t\":\"{Escape(text.text)}\"}}");
        foreach (Transform c in t.children) Walk(c, ax, ay, bx, by, items);
    }

    private static Color ColorOf(GameObject g) => g.GetComponent<Renderer>().sharedMaterial.color;
    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
    private static void Put(ref int i, Vector3 v) { frame[i++] = v.x; frame[i++] = v.y; frame[i++] = v.z; }
    private static void Put(ref int i, Quaternion q) { frame[i++] = q.x; frame[i++] = q.y; frame[i++] = q.z; frame[i++] = q.w; }
    private static T Find<T>() where T : Component => GameObject.All.Select(g => g.GetComponent<T>()).First(c => c != null);
    private static void Set(object o, string n, object v) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, v);
    private static string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
    private static string V(Vector3 v) => $"[{F(v.x)},{F(v.y)},{F(v.z)}]";
    private static string Q(Quaternion q) => FormattableString.Invariant($"[{q.x:0.######},{q.y:0.######},{q.z:0.######},{q.w:0.######}]");
    private static string C(Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}]";
}
