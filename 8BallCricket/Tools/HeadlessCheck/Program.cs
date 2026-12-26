// Usage:
//   dotnet run -- test                     unit tests (same files Unity's Test Runner runs)
//   dotnet run -- play [matches] [sd ms]   a bot plays whole matches through the touch input path
//                                          (sd = its timing error; -1 never swings; default: all levels)
//   dotnet run -- frames <outDir> [seed] [sd ms] [screen height]   dumps one match as JSON frames for render.js
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using EightBallCricket.Ball;
using EightBallCricket.Batting;
using EightBallCricket.Bowling;
using EightBallCricket.Cameras;
using EightBallCricket.Core;
using EightBallCricket.Match;
using EightBallCricket.Simulation;
using UnityEngine;
using UnityEngine.UI;

internal static class Program
{
    private static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "test";
        if (mode == "test") return new NUnitLite.AutoRun(Assembly.GetExecutingAssembly()).Execute(new[] { "--noresult", "--labels=Off" });
        if (mode == "play") return PlayMatches(args.Length > 1 ? int.Parse(args[1]) : 100, args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : (float?)null);
        if (mode == "frames") return DumpFrames(args[1], args.Length > 2 ? int.Parse(args[2]) : 5, args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 35f, args.Length > 4 ? int.Parse(args[4]) : 1920);
        Console.Error.WriteLine("Unknown mode " + mode);
        return 2;
    }

    private static int PlayMatches(int matches, float? onlyMs)
    {
        foreach (float ms in onlyMs.HasValue ? new[] { onlyMs.Value } : new[] { 20f, 45f, 80f, -1f })
        {
            float skill = ms < 0 ? float.PositiveInfinity : ms / 1000f;
            var tally = new SortedDictionary<string, int>();
            int won = 0, runs = 0, wickets = 0;
            double worstBatGap = 0;
            for (int seed = 0; seed < matches; seed++)
            {
                var session = new Session(seed, skill, seed % 3 == 0 ? 30 : 60);
                while (!session.Finished) session.Tick();
                if (session.Score.Result == MatchResult.Won) won++;
                runs += session.Score.Runs;
                wickets += session.Score.Wickets;
                worstBatGap = Math.Max(worstBatGap, session.WorstBatGap);
                foreach (string o in session.Outcomes) { tally.TryGetValue(o, out int n); tally[o] = n + 1; }
            }
            string who = float.IsInfinity(skill) ? "never swings  " : $"timing sd {skill * 1000:F0} ms";
            Console.WriteLine($"{who}: won {100.0 * won / matches:F0}%, avg {(double)runs / matches:F1}/{(double)wickets / matches:F1}, worst bat-ball gap at contact {worstBatGap * 100:F0} cm");
            Console.WriteLine("   " + string.Join("  ", tally.Select(p => p.Key + "=" + p.Value)));
        }
        return 0;
    }

    private static int DumpFrames(string dir, int seed, float ms, int screenHeight)
    {
        Screen.height = screenHeight;
        Directory.CreateDirectory(dir);
        foreach (string old in Directory.GetFiles(dir, "*.json")) File.Delete(old);
        var session = new Session(seed, ms < 0 ? float.PositiveInfinity : ms / 1000f, 60);
        for (int frame = 0; !session.Finished || session.SinceFinished < 60; frame++)
        {
            session.Tick();
            if (frame % 4 == 0 || session.Interesting) File.WriteAllText(Path.Combine(dir, $"{frame:D5}.json"), FrameWriter.Write(session));
        }
        Console.WriteLine("frames written; result " + session.Score.Result);
        return 0;
    }
}

/// <summary>One running game plus a bot that only touches the screen.</summary>
internal sealed class Session
{
    private readonly float skill;
    private readonly float dt;
    private readonly System.Random rng;
    private readonly BattingController batting;
    private readonly BallPhysicsController ball;
    private readonly Transform bat;
    private Vector2 dragStart, dragEnd;
    private float dragTime, releaseLead, swipeAngle;
    private bool finger, swiped, struckThisTick;
    private int ticks;
    private MatchPhase lastPhase;

    public readonly MatchManager Match;
    public readonly ScoreManager Score;
    public readonly CameraManager Cameras;
    public readonly List<string> Outcomes = new List<string>();
    public double WorstBatGap;
    public bool Finished;
    public int SinceFinished;
    public bool Interesting;
    public float SwingAngle;

    public Session(int seed, float skill, int fps)
    {
        this.skill = skill;
        dt = 1f / fps;
        rng = new System.Random(seed);
        Engine.Reset();
        UnityEngine.Random.Source = new System.Random(seed);
        var root = new GameObject("GameManager").AddComponent<GameManager>();
        var settings = new GameSettings();
        settings.bowling.deliveries = new[] { new DeliveryProfile() };
        Set(root, "settings", settings);
        Set(root, "litMaterial", new Material());
        Set(root, "trailMaterial", new Material());
        Engine.Awake(root);
        Match = Find<MatchManager>();
        batting = Find<BattingController>();
        ball = Find<BallPhysicsController>();
        Cameras = Find<CameraManager>();
        bat = GameObject.All.First(g => g.name == "Bat").transform;
        Score = ((MatchContext)Get(Match, "ctx")).Score;
        ball.Struck += () => struckThisTick = true;
    }

    public void Tick()
    {
        if (++ticks > 60 * 600) throw new Exception("match never finished, stuck in " + Match.Phase);
        DriveFinger();
        SwingAngle = swiped ? swipeAngle : 0f;
        Interesting = Match.Phase == MatchPhase.BallLive && ball.State.Position.z < 6f && ball.Clock < 1.4f;
        struckThisTick = false;
        Engine.Tick(dt);
        if (struckThisTick) MeasureBatGap();
        if (lastPhase == MatchPhase.BallLive && Match.Phase == MatchPhase.BallDead)
            Outcomes.Add(GameObject.All.First(g => g.name == "Banner").GetComponent<Text>().text);
        lastPhase = Match.Phase;
        Finished = Match.Phase == MatchPhase.Finished;
        if (Finished) SinceFinished++;
    }

    /// <summary>Distance from the point of contact to the centre line of the blade, as rendered.</summary>
    private void MeasureBatGap()
    {
        Vector3 contact = ((DeliveryPlan)Get(batting, "delivery")).AtBat.Position;
        Vector3 grip = bat.position, down = -bat.up;
        float along = Mathf.Clamp(Vector3.Dot(contact - grip, down), 0.28f, 0.84f);
        WorstBatGap = Math.Max(WorstBatGap, (contact - (grip + down * along)).magnitude);
    }

    private void DriveFinger()
    {
        UnityEngine.Input.touches.Clear();
        if (Match.Phase == MatchPhase.Intro)
        {
            if (ticks == 30) Touch(new Vector2(540, 500), TouchPhase.Began);
            if (ticks == 31) Touch(new Vector2(540, 500), TouchPhase.Ended);
            return;
        }
        if (Match.Phase == MatchPhase.Preparing) { swiped = false; dragTime = 0; return; }
        if (float.IsInfinity(skill) || swiped) return;
        if (Match.Phase != MatchPhase.RunUp && Match.Phase != MatchPhase.BallLive) return;

        dragTime += dt;
        if (!finger)
        {
            if (dragTime < 1.4f) return;
            finger = true;
            float angle = (float)(rng.NextDouble() * 150 - 65) * Mathf.Deg2Rad;
            swipeAngle = angle * Mathf.Rad2Deg;
            float length = 140 + (float)rng.NextDouble() * 330;
            dragStart = new Vector2(540, 480);
            dragEnd = dragStart + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * length;
            releaseLead = 0.12f + Gaussian() * skill;
            Touch(dragStart, TouchPhase.Began);
            return;
        }
        Vector2 at = dragStart + (dragEnd - dragStart) * Mathf.Clamp01((dragTime - 1.4f) / 0.6f);
        bool release = Match.Phase == MatchPhase.BallLive && ArrivalTime() - ball.Clock <= releaseLead;
        Touch(at, release ? TouchPhase.Ended : TouchPhase.Moved);
        if (release) { finger = false; swiped = true; }
    }

    private float ArrivalTime() => ((DeliveryPlan)Get(batting, "delivery")).AtBat.Time;

    private float Gaussian() => (float)(Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble()));

    private static void Touch(Vector2 p, TouchPhase phase) => UnityEngine.Input.touches.Add(new Touch { fingerId = 0, position = p, phase = phase });
    private static T Find<T>() where T : Component => GameObject.All.Select(g => g.GetComponent<T>()).First(c => c != null);
    private static FieldInfo Field(object o, string n) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic);
    private static void Set(object o, string n, object v) => Field(o, n).SetValue(o, v);
    private static object Get(object o, string n) => Field(o, n).GetValue(o);
}

/// <summary>Serialises what the camera would see, for render.js.</summary>
internal static class FrameWriter
{
    public static string Write(Session s)
    {
        var b = new StringBuilder("{");
        Camera cam = GameObject.All.Select(g => g.GetComponent<Camera>()).First(c => c != null);
        b.Append($"\"shot\":\"{s.Cameras.Shot}\",\"swing\":{F(s.SwingAngle)},\"w\":{Screen.width},\"h\":{Screen.height},\"fov\":{F(cam.fieldOfView)},\"cp\":{V(cam.transform.position)},\"cr\":{Q(cam.transform.rotation)},\"p\":[");
        b.Append(string.Join(",", GameObject.All.Where(g => g.primitive != null && g.activeInHierarchy).Select(g =>
            $"[{(int)g.primitive},{V(g.transform.position)},{Q(g.transform.rotation)},{V(g.transform.lossyScale)},{C(g.GetComponent<Renderer>().sharedMaterial.color)}]")));
        b.Append("],\"ui\":[");
        var ui = new List<string>();
        Canvas canvas = GameObject.All.Select(g => g.GetComponent<Canvas>()).First(c => c != null);
        foreach (Transform child in canvas.transform.children) Walk(child, 0, 0, Screen.width, Screen.height, ui);
        return b.Append(string.Join(",", ui)).Append("]}").ToString();
    }

    private static void Walk(Transform t, float x0, float y0, float x1, float y1, List<string> ui)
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
        float angle = 2 * Mathf.Atan2(q.z, q.w) * Mathf.Rad2Deg;
        string box = $"\"r\":[{F(ax)},{F(ay)},{F(bx)},{F(by)}],\"a\":{F(angle)},\"pv\":[{F(r.pivot.x)},{F(r.pivot.y)}]";
        Image image = t.GetComponent<Image>();
        Text text = t.GetComponent<Text>();
        if (image != null) ui.Add($"{{{box},\"c\":{C(image.color)}}}");
        if (text != null && text.enabled) ui.Add($"{{{box},\"c\":{C(text.color)},\"s\":{F(text.fontSize * k * r.localScale.x)},\"al\":{(int)text.alignment},\"t\":{System.Text.Json.JsonSerializer.Serialize(text.text)}}}");
        foreach (Transform c in t.children) Walk(c, ax, ay, bx, by, ui);
    }

    private static string F(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);
    private static string V(Vector3 v) => $"[{F(v.x)},{F(v.y)},{F(v.z)}]";
    private static string Q(Quaternion q) => $"[{F(q.x)},{F(q.y)},{F(q.z)},{F(q.w)}]";
    private static string C(Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}]";
}
