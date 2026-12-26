#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Unity renders both the UI and the model into one canvas. Let the browser
// draw the native cursor, using the same hit targets as the input handlers.
internal sealed class ViewerCursor
{
    enum Mode { Arrow, Pointer, Grab, Grabbing }
    [DllImport("__Internal")] static extern void LcLViewerCursor(Mode mode);
    readonly Func<Vector2, bool> canGrab;
    Mode current;
    float nextPick;
    bool grabbable, draggingControl;
    GameObject pendingDrag;
    Vector2 press;

    internal ViewerCursor(Func<Vector2, bool> canGrab) => this.canGrab = canGrab;

    void Set(Mode mode)
    {
        if (current == mode) return;
        LcLViewerCursor(mode);
        current = mode;
    }

    internal void Reset()
    {
        draggingControl = false;
        pendingDrag = null;
        nextPick = 0;
        Set(Mode.Arrow);
    }

    internal void Update(Mouse mouse, bool overUI, bool dragging, StockingInteraction outfit)
    {
        if (mouse == null || !Application.isFocused)
        {
            Reset();
            return;
        }
        var pixel = mouse.position.ReadValue();
        if (!mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)
        {
            draggingControl = false;
            pendingDrag = null;
        }
        if (pendingDrag && (pixel - press).magnitude >= EventSystem.current.pixelDragThreshold)
        {
            draggingControl = true;
            pendingDrag = null;
        }
        if (dragging || draggingControl)
        {
            nextPick = 0;
            Set(Mode.Grabbing);
            return;
        }
        if (overUI)
        {
            nextPick = 0;
            Set(Control(mouse, pixel));
            return;
        }

        if (outfit != null)
        {
            var hit = outfit.HoverHit;
            grabbable = hit.hit && (hit.Pickup || outfit.CanGrab(hit));
            nextPick = 0;
        }
        else if (Time.unscaledTime >= nextPick)
        {
            grabbable = canGrab(pixel);
            nextPick = Time.unscaledTime + .055f;
        }
        Set(grabbable ? Mode.Grab : Mode.Arrow);
    }

    Mode Control(Mouse mouse, Vector2 pixel)
    {
        var module = (InputSystemUIInputModule)EventSystem.current.currentInputModule;
        var target = module.GetLastRaycastResult(mouse.deviceId).gameObject;
        if (!target) return Mode.Arrow;
        var control = target.GetComponentInParent<Selectable>();
        if (control && (!control.isActiveAndEnabled || !control.IsInteractable())) return Mode.Arrow;
        // A button inside a scroll view takes clicks, but its parent owns drags.
        var drag = ExecuteEvents.GetEventHandler<IDragHandler>(target);
        if (drag && (!control || control is Slider || control is Scrollbar))
        {
            draggingControl = mouse.leftButton.wasPressedThisFrame;
            return draggingControl ? Mode.Grabbing : Mode.Grab;
        }
        if (drag && mouse.leftButton.wasPressedThisFrame)
        {
            pendingDrag = drag;
            press = pixel;
        }
        return control ? Mode.Pointer : Mode.Arrow;
    }
}
#endif
