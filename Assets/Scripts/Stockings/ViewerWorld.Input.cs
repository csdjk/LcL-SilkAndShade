using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

internal sealed partial class ViewerWorld
{
    enum Gesture { None, Turn, Orbit, Pan, Pull, Shoe, Pair, Pinch, TwoFingerOrbit }
    Gesture gesture;
    Vector2 down, previous, lastClick;
    bool empty, moved, touchActive;
    int footSide;
    float pressedAt, lastClickTime = -1, pinchDistance;

    bool MultiTouch => gesture == Gesture.Pair || gesture == Gesture.Pinch || gesture == Gesture.TwoFingerOrbit;

    void Update() => gaze.Restore();

    void LateUpdate()
    {
        if (!Active || busy) return;
        if (!Mathf.Approximately(frameAspect, eye.aspect))
        {
            if (atHome) FrameStage();
            else FitSky();
        }

        float dt = Time.unscaledDeltaTime;
        var mouse = Mouse.current;
        bool ui = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        bool hover = false;
        Vector2 pixel = previous;
        if (Application.isFocused)
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (Outfit.Damaged && keys.zKey.wasPressedThisFrame && (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed))
                    Outfit.Interaction.Undo();
                if (keys.hKey.wasPressedThisFrame) panel.ToggleVisibility();
                if (keys.pKey.wasPressedThisFrame) panel.Capture();
                if (keys.escapeKey.wasPressedThisFrame) panel.CloseOpenPanel();
            }
            if (HandleTouch(ui, dt))
                pixel = previous;
            else if (mouse != null)
            {
                pixel = mouse.position.ReadValue();
                HandleMouse(mouse, pixel, ui, dt);
                hover = gesture == Gesture.None && !ui && !mouse.leftButton.isPressed && eye.pixelRect.Contains(pixel);
            }
            if (gesture == Gesture.None && navigation.Coasting) navigation.CoastActor(dt);
        }
        if (!Paused)
            gaze.Apply(eye, rig.actor.transform, rig.head, hover ? (Vector2?)pixel : null,
                1 - Mathf.Exp(-8 * Mathf.Min(dt, .05f)), reverseForward: true);
        bool bare = Outfit.Bare;
        Outfit.Solve(dt, pixel);
        if (bare != Outfit.Bare) panel.Refresh();
        panel.Tick();
#if UNITY_WEBGL && !UNITY_EDITOR
        cursor.Update(touchActive ? null : mouse, ui, Outfit.Held, null);
#endif
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && Active) CancelPointer();
    }

    void CancelPointer()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        cursor.Reset();
#endif
        gesture = Gesture.None;
        touchActive = false;
        lastClickTime = -1;
        navigation.StopTurn();
        navigation.StopWheelZoom();
        Outfit.ResetMotion();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLViewerTouchMouse();
#endif

    void HandleMouse(Mouse mouse, Vector2 pixel, bool ui, float dt)
    {
        bool press = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                     mouse.middleButton.wasPressedThisFrame;
        if (press && gesture == Gesture.None)
            Begin(pixel, ui, mouse.middleButton.wasPressedThisFrame ? Gesture.Pan :
                mouse.rightButton.wasPressedThisFrame ? Gesture.Orbit : Gesture.Turn);
        if (ui || press || gesture != Gesture.None)
            navigation.StopWheelZoom();
        else
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0) atHome = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (scroll != 0 && LcLViewerTouchMouse() != 0)
            {
                navigation.StopWheelZoom();
                navigation.Zoom(pixel, Mathf.Pow(.8f, Mathf.Sign(scroll)));
                return;
            }
#endif
            navigation.QueueWheelZoom(scroll);
            navigation.AdvanceWheelZoom(pixel, dt);
        }
        bool held = gesture == Gesture.Orbit ? mouse.rightButton.isPressed :
            gesture == Gesture.Pan ? mouse.middleButton.isPressed : mouse.leftButton.isPressed;
        Move(pixel, held, ui, dt);
    }

    bool HandleTouch(bool ui, float dt)
    {
        var screen = Touchscreen.current;
        if (screen == null)
        {
            if (touchActive) CancelPointer();
            return false;
        }
        var primary = screen.primaryTouch;
        if (touchActive && primary.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
        {
            CancelPointer();
            return true;
        }
        if (!primary.press.isPressed && !touchActive && !primary.press.wasPressedThisFrame) return false;
        Vector2 pixel = primary.position.ReadValue();
        if (primary.press.wasPressedThisFrame)
        {
            if (gesture != Gesture.None) CancelPointer();
            touchActive = true;
            Begin(pixel, ui, Gesture.Turn);
        }

        // The first contact can own a garment. A second finger always
        // takes over the camera, even if the first one started on cloth.
        if (gesture != Gesture.None && primary.press.isPressed)
        {
            int count = 0;
            Vector2 first = default;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                if (++count == 1) { first = touch.position.ReadValue(); continue; }
                Vector2 second = touch.position.ReadValue();
                Vector2 center = (first + second) * .5f;
                float distance = Vector2.Distance(first, second);
                if (!MultiTouch)
                {
                    if (Outfit.Held) Outfit.ResetMotion();
                    navigation.StopTurn();
                    lastClickTime = -1;
                    gesture = Gesture.Pair;
                }
                else
                {
                    Vector2 delta = center - previous;
                    if (gesture == Gesture.Pair)
                    {
                        // Match the web gesture adapter. Lock once so a small
                        // change of span during an orbit never changes zoom.
                        float spread = Mathf.Abs(distance - pinchDistance);
                        float travel = delta.magnitude;
                        if (Mathf.Max(travel, spread) < 8) return true;
                        gesture = spread >= travel ? Gesture.Pinch : Gesture.TwoFingerOrbit;
                    }
                    if (gesture == Gesture.TwoFingerOrbit) navigation.Orbit(delta);
                    else if (distance > 1 && pinchDistance > 1) navigation.Zoom(center, pinchDistance / distance);
                    atHome = false;
                }
                pinchDistance = distance;
                previous = center;
                return true;
            }
        }
        // Ignore the remaining finger until both are up. Unity's primary
        // touch may still refer to the finger that left the screen first.
        if (!MultiTouch) Move(pixel, primary.press.isPressed, ui, dt);
        if (!primary.press.isPressed)
        {
            touchActive = false;
            gesture = Gesture.None;
        }
        return true;
    }

    void Begin(Vector2 pixel, bool ui, Gesture action)
    {
        navigation.StopTurn();
        navigation.StopWheelZoom();
        if (ui || !eye.pixelRect.Contains(pixel))
        {
            lastClickTime = -1;
            return;
        }
        Outfit.Interaction.UnlockAudio();
        down = previous = pixel;
        pressedAt = Time.unscaledTime;
        gesture = action;
        empty = moved = false;
        footSide = 0;
        if (action == Gesture.Turn)
        {
            bool touch = touchActive;
#if UNITY_WEBGL && !UNITY_EDITOR
            touch |= LcLViewerTouchMouse() != 0;
#endif
            var hit = Outfit.PickGrip(pixel,touch);
            empty = !hit.hit;
            footSide = Outfit.FootSide(hit);
            // A visible strap owns its drag. Exposed cloth can still be
            // stretched over the instep, with a short tap reserved for fitting.
            if (hit.foldedSide != 0)
            {
                Outfit.Stockings.Begin(hit);
                gesture = Gesture.Pull;
            }
            else if (hit.sandalSide != 0 || (footSide != 0 && !Outfit.Interaction.CanGrab(hit)
                && Outfit.Footwear.Worn(footSide)))
            {
                Outfit.Footwear.Begin(footSide, eye, hit.world);
                gesture = Gesture.Shoe;
            }
            else
            {
                Outfit.Interaction.Begin(hit, pixel);
                if (Outfit.Held) gesture = Gesture.Pull;
            }
        }
        if (!empty) lastClickTime = -1;
    }

    void Move(Vector2 pixel, bool held, bool ui, float dt)
    {
        if (gesture == Gesture.None) return;
        Vector2 delta = pixel - previous;
        float threshold = touchActive ? 10 : 4;
        Vector2 travel = pixel - down;
        if (!moved && travel.sqrMagnitude > threshold * threshold)
        {
            moved = true;
            lastClickTime = -1;
            delta = travel - travel.normalized * threshold;
        }
        switch (gesture)
        {
            case Gesture.Shoe:
                if (moved) Outfit.Footwear.Drag(pixel, travel);
                if (!held)
                {
                    bool tap = !moved && Time.unscaledTime - pressedAt <= .4f;
                    Outfit.Footwear.Release(tap, ui || (!moved && !tap));
                    panel.Refresh();
                    gesture = Gesture.None;
                }
                previous = pixel;
                return;
            case Gesture.Pull:
                if (Outfit.Stockings.Held)
                {
                    Outfit.Stockings.Drag(pixel,travel,moved,held,ui);
                    // A new pull starts at the toe, so another throw within
                    // this press does not inherit the original floor offset.
                    if (Outfit.Interaction.Held) down = pixel;
                }
                else Outfit.Interaction.Drag(pixel, held);
                break;
            case Gesture.Pan:
                navigation.Pan(previous, pixel);
                atHome = false;
                break;
            case Gesture.Orbit:
                if (moved) { navigation.Orbit(delta); atHome = false; }
                break;
            case Gesture.Turn:
                if (moved && (held || delta.x != 0)) navigation.TurnActor(delta.x, dt);
                break;
        }
        previous = pixel;
        if (held) return;
        gesture = Gesture.None;
        if (moved || ui || Time.unscaledTime - pressedAt > .4f) return;
        if (footSide != 0)
        {
            Outfit.Footwear.Toggle(footSide);
            panel.Refresh();
        }
        else if (empty)
        {
            if (panel.CloseOpenPanel()) lastClickTime = -1;
            else if (Time.unscaledTime - lastClickTime < .33f && (pixel - lastClick).sqrMagnitude < 100)
                ResetView();
            else
            {
                lastClickTime = Time.unscaledTime;
                lastClick = pixel;
                var ray = eye.ScreenPointToRay(pixel);
                if (new Plane(Vector3.up, rig.tide.transform.position).Raycast(ray, out float distance))
                {
                    Vector3 point = ray.GetPoint(distance);
                    if ((point - rig.tide.transform.position).sqrMagnitude < 16)
                        water.SetVector("_TouchWave", new Vector4(point.x, point.z, Time.time, 1));
                }
            }
        }
    }
}
