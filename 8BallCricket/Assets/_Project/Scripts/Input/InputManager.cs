using System;
using EightBallCricket.Simulation;
using UnityEngine;
using UnityInput = UnityEngine.Input;

namespace EightBallCricket.Input
{
    /// <summary>Single-finger touch (or left mouse button in the Editor) turned into swipes and taps.</summary>
    [DefaultExecutionOrder(-50)]
    public class InputManager : MonoBehaviour
    {
        private readonly SwipeTracker tracker = new SwipeTracker();
        private BattingSettings cfg;
        private int fingerId = -1;
        private bool tracking;

        public event Action<Swipe> SwipeChanged;
        public event Action<Swipe> SwipeReleased;
        public event Action Tapped;

        public void Initialize(BattingSettings settings)
        {
            cfg = settings;
        }

        private void Update()
        {
            if (cfg == null) return;
            if (UnityInput.touchCount > 0) ReadTouches();
            else ReadMouse();
        }

        private void ReadTouches()
        {
            for (int i = 0; i < UnityInput.touchCount; i++)
            {
                Touch touch = UnityInput.GetTouch(i);
                if (!tracking && touch.phase == TouchPhase.Began)
                {
                    fingerId = touch.fingerId;
                    Begin(touch.position);
                }
                else if (tracking && touch.fingerId == fingerId)
                {
                    if (touch.phase == TouchPhase.Canceled) Cancel();
                    else if (touch.phase == TouchPhase.Ended) Release(touch.position);
                    else Move(touch.position);
                }
            }
        }

        private void ReadMouse()
        {
            // A finger that vanished without an Ended event (focus lost) must not leave the bat stuck.
            if (tracking && fingerId >= 0)
            {
                Cancel();
                return;
            }
            Vector2 position = UnityInput.mousePosition;
            if (UnityInput.GetMouseButtonDown(0)) Begin(position);
            else if (tracking && UnityInput.GetMouseButtonUp(0)) Release(position);
            else if (tracking) Move(position);
        }

        private void Begin(Vector2 position)
        {
            tracking = true;
            tracker.Begin(position, Time.unscaledTime);
        }

        private void Move(Vector2 position)
        {
            tracker.Add(position, Time.unscaledTime);
            if (SwipeChanged != null) SwipeChanged(tracker.Read(Screen.width, cfg));
        }

        private void Release(Vector2 position)
        {
            tracker.Add(position, Time.unscaledTime);
            Swipe swipe = tracker.Read(Screen.width, cfg);
            tracking = false;
            fingerId = -1;
            if (SwipeReleased != null) SwipeReleased(swipe);
            if (!swipe.IsValid && Tapped != null) Tapped();
        }

        private void Cancel()
        {
            tracking = false;
            fingerId = -1;
            // An invalid swipe tells listeners to drop the aim without playing a shot.
            if (SwipeReleased != null) SwipeReleased(new Swipe());
        }
    }
}
