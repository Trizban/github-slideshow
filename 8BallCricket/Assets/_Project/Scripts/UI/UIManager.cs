using EightBallCricket.Batting;
using EightBallCricket.Input;
using EightBallCricket.Match;
using EightBallCricket.Simulation;
using EightBallCricket.World;
using UnityEngine;
using UnityEngine.UI;

namespace EightBallCricket.UI
{
    /// <summary>Portrait HUD. Text is only rebuilt when something changes.</summary>
    public class UIManager : MonoBehaviour
    {
        private const float PopSeconds = 1.1f;
        private const float BannerSeconds = 1.7f;

        private ScoreManager score;
        private BattingController batting;
        private Canvas canvas;
        private RectTransform safeArea;
        private Rect appliedSafeArea;

        private Text scoreText, ballsText, targetText, speedText, timingText, bannerText;
        private Text panelTitle, panelBody, panelPrompt;
        private GameObject panel;
        private RectTransform swipeArrow;
        private Image swipeArrowImage;
        private float timingLeft;
        private float bannerLeft;

        public void Initialize(ScoreManager scoreManager, InputManager input, BattingController battingController)
        {
            score = scoreManager;
            batting = battingController;
            BuildCanvas();
            BuildHud();
            BuildPanel();
            score.Changed += RefreshScore;
            input.SwipeChanged += OnSwipeChanged;
            input.SwipeReleased += OnSwipeReleased;
            batting.SwingJudged += ShowTiming;
        }

        public void ShowIntro(int target, int balls)
        {
            ShowPanel("8 BALL CRICKET",
                "Score " + target + " from " + balls + " balls\n\nHold and drag to aim the shot.\nLift your finger as the ball\nreaches the bat.\n\nLonger drag = more power and loft,\nbut a smaller timing window.",
                "TAP TO BAT", Palette.UiAccent);
        }

        public void ShowResult(MatchResult result, ScoreManager final)
        {
            string title = result == MatchResult.Won ? "YOU WIN!" : result == MatchResult.Tied ? "MATCH TIED" : "YOU LOSE";
            Color color = result == MatchResult.Won ? Palette.UiGood : result == MatchResult.Tied ? Palette.UiAccent : Palette.UiBad;
            string margin = result == MatchResult.Won
                ? "with " + final.BallsRemaining + (final.BallsRemaining == 1 ? " ball" : " balls") + " to spare"
                : "Target was " + final.Target;
            ShowPanel(title, final.Runs + "/" + final.Wickets + " from " + final.LegalBalls + " balls\n" + margin, "TAP TO PLAY AGAIN", color);
        }

        public void HidePanel()
        {
            panel.SetActive(false);
            speedText.text = "";
        }

        public void ShowDelivery(string deliveryName, float speedKph)
        {
            speedText.text = deliveryName.ToUpperInvariant() + "  " + Mathf.RoundToInt(speedKph) + " km/h";
        }

        public void ShowOutcome(BallOutcome ball)
        {
            string text;
            Color color = Palette.UiText;
            if (ball.Extra == Extra.Wide)
            {
                text = "WIDE";
                color = Palette.UiAccent;
            }
            else if (ball.Extra == Extra.NoBall)
            {
                text = ball.BatRuns > 0 ? "NO BALL + " + ball.BatRuns : "NO BALL";
                color = Palette.UiAccent;
            }
            else if (ball.Bowled)
            {
                text = "BOWLED!";
                color = Palette.UiBad;
            }
            else if (ball.BatRuns == 6 || ball.BatRuns == 4)
            {
                text = ball.BatRuns == 6 ? "SIX!" : "FOUR!";
                color = Palette.UiGood;
            }
            else
            {
                text = ball.BatRuns == 0 ? "NO RUN" : ball.BatRuns == 1 ? "1 RUN" : ball.BatRuns + " RUNS";
            }
            bannerText.text = text;
            bannerText.color = color;
            bannerLeft = BannerSeconds;
        }

        private void ShowTiming(ShotResult result)
        {
            timingText.text = result.Rating.ToString().ToUpperInvariant();
            switch (result.Rating)
            {
                case TimingRating.Perfect: timingText.color = Palette.UiGood; break;
                case TimingRating.Good: timingText.color = Palette.UiAccent; break;
                case TimingRating.Miss: timingText.color = Palette.UiBad; break;
                default: timingText.color = Palette.UiText; break;
            }
            timingLeft = PopSeconds;
        }

        private void RefreshScore()
        {
            scoreText.text = score.Runs + "/" + score.Wickets;
            ballsText.text = "BALL " + score.LegalBalls + "/" + score.BallsPerInnings;
            targetText.text = score.RunsNeeded > 0
                ? "TARGET " + score.Target + "\nNEED " + score.RunsNeeded + " OFF " + score.BallsRemaining
                : "TARGET " + score.Target + "\nREACHED";
        }

        private void OnSwipeChanged(Swipe swipe)
        {
            bool visible = swipe.IsValid && batting.CanAim && !panel.activeSelf;
            swipeArrow.gameObject.SetActive(visible);
            if (!visible) return;
            swipeArrow.position = swipe.StartPixels;
            swipeArrow.rotation = Quaternion.Euler(0f, 0f, -swipe.Angle);
            float length = (swipe.CurrentPixels - swipe.StartPixels).magnitude / canvas.scaleFactor;
            swipeArrow.sizeDelta = new Vector2(22f, length);
            swipeArrowImage.color = Color.Lerp(Palette.UiText, Palette.UiAccent, swipe.Power);
        }

        private void OnSwipeReleased(Swipe swipe)
        {
            swipeArrow.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (score == null) return;
            ApplySafeArea();
            timingLeft = Fade(timingText, timingLeft, PopSeconds);
            bannerLeft = Fade(bannerText, bannerLeft, BannerSeconds);
        }

        /// <summary>Pops the label in, then fades it out over the last third.</summary>
        private static float Fade(Text label, float left, float total)
        {
            if (left <= 0f)
            {
                if (label.enabled) label.enabled = false;
                return 0f;
            }
            label.enabled = true;
            float age = total - left;
            label.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, age / 0.12f);
            Color color = label.color;
            color.a = Mathf.Clamp01(left / (total * 0.33f));
            label.color = color;
            return left - Time.deltaTime;
        }

        private void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            if (area == appliedSafeArea || Screen.width == 0) return;
            appliedSafeArea = area;
            UIFactory.Stretch(safeArea,
                new Vector2(area.xMin / Screen.width, area.yMin / Screen.height),
                new Vector2(area.xMax / Screen.width, area.yMax / Screen.height));
        }

        private void BuildCanvas()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;

            safeArea = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(transform, false);
            UIFactory.Stretch(safeArea, Vector2.zero, Vector2.one);
        }

        private void BuildHud()
        {
            RectTransform bar = UIFactory.Panel("ScoreBar", safeArea, new Vector2(0.04f, 0.905f), new Vector2(0.96f, 0.985f), Palette.UiPanel);
            scoreText = UIFactory.Label("Score", bar, new Vector2(0.05f, 0f), new Vector2(0.38f, 1f), 92, Palette.UiText, TextAnchor.MiddleLeft);
            ballsText = UIFactory.Label("Balls", bar, new Vector2(0.36f, 0f), new Vector2(0.62f, 1f), 42, Palette.UiMuted, TextAnchor.MiddleCenter);
            targetText = UIFactory.Label("Target", bar, new Vector2(0.6f, 0f), new Vector2(0.96f, 1f), 40, Palette.UiAccent, TextAnchor.MiddleRight);

            speedText = UIFactory.Label("DeliverySpeed", safeArea, new Vector2(0.1f, 0.87f), new Vector2(0.9f, 0.9f), 34, Palette.UiText, TextAnchor.MiddleCenter);
            bannerText = UIFactory.Label("Banner", safeArea, new Vector2(0.05f, 0.77f), new Vector2(0.95f, 0.87f), 150, Palette.UiText, TextAnchor.MiddleCenter);
            timingText = UIFactory.Label("Timing", safeArea, new Vector2(0.05f, 0.71f), new Vector2(0.95f, 0.77f), 84, Palette.UiText, TextAnchor.MiddleCenter);
            AddOutline(speedText);
            AddOutline(bannerText);
            AddOutline(timingText);

            swipeArrow = UIFactory.Panel("SwipeArrow", transform, Vector2.zero, Vector2.zero, Palette.UiText);
            swipeArrow.pivot = new Vector2(0.5f, 0f);
            swipeArrowImage = swipeArrow.GetComponent<Image>();
            RectTransform tip = UIFactory.Panel("Tip", swipeArrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Palette.UiAccent);
            tip.sizeDelta = new Vector2(54f, 54f);
            tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
            swipeArrow.gameObject.SetActive(false);
        }

        private void BuildPanel()
        {
            RectTransform rect = UIFactory.Panel("MessagePanel", safeArea, new Vector2(0.07f, 0.2f), new Vector2(0.93f, 0.68f), Palette.UiPanel);
            panel = rect.gameObject;
            panelTitle = UIFactory.Label("Title", rect, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.96f), 96, Palette.UiText, TextAnchor.MiddleCenter);
            panelBody = UIFactory.Label("Body", rect, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.76f), 46, Palette.UiText, TextAnchor.MiddleCenter);
            panelPrompt = UIFactory.Label("Prompt", rect, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.18f), 60, Palette.UiAccent, TextAnchor.MiddleCenter);
        }

        private void ShowPanel(string title, string body, string prompt, Color titleColor)
        {
            panel.SetActive(true);
            panelTitle.text = title;
            panelTitle.color = titleColor;
            panelBody.text = body;
            panelPrompt.text = prompt;
        }

        private static void AddOutline(Text label)
        {
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(4f, -4f);
        }
    }
}
