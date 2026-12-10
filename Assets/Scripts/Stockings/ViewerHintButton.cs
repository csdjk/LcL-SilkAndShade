using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// A tap activates the control. Holding a touch reveals its name without
// activating it, including on the release frame of the new Input System.
internal sealed class ViewerHintButton : Button
{
    WardrobePanel panel;
    Func<string> caption;
    Coroutine hold;
    int? touch, consumed;

    public void BindHint(WardrobePanel owner, Func<string> text)
    {
        panel = owner;
        caption = text;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLViewerTouchMouse();
#endif

    static bool IsTouch(PointerEventData e)
    {
        if (!(e is ExtendedPointerEventData device)) return e.pointerId >= 0;
        if (device.pointerType == UIPointerType.Touch) return true;
#if UNITY_WEBGL && !UNITY_EDITOR
        return device.pointerType == UIPointerType.MouseOrPen && LcLViewerTouchMouse() != 0;
#else
        return false;
#endif
    }

    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        if (panel != null && !IsTouch(e))
            panel.ShowHint((RectTransform)transform, caption());
    }

    public override void OnPointerExit(PointerEventData e)
    {
        base.OnPointerExit(e);
        if (touch == e.pointerId) CancelHold();
        panel?.HideHint((RectTransform)transform);
    }

    public override void OnPointerDown(PointerEventData e)
    {
        base.OnPointerDown(e);
        if (e.button != PointerEventData.InputButton.Left || panel == null) return;
        CancelHold();
        consumed = null;
        if (!IsTouch(e)) return;
        touch = e.pointerId;
        hold = StartCoroutine(ShowAfterHold(e.pointerId));
    }

    IEnumerator ShowAfterHold(int pointer)
    {
        yield return new WaitForSecondsRealtime(.45f);
        hold = null;
        consumed = pointer;
        panel.ShowHint((RectTransform)transform, caption());
    }

    public override void OnPointerUp(PointerEventData e)
    {
        base.OnPointerUp(e);
        if (touch != e.pointerId) return;
        CancelHold();
        panel?.HideHint((RectTransform)transform);
    }

    public override void OnPointerClick(PointerEventData e)
    {
        if (consumed == e.pointerId)
        {
            consumed = null;
            return;
        }
        panel?.HideHint((RectTransform)transform);
        base.OnPointerClick(e);
    }

    void CancelHold()
    {
        if (hold != null) StopCoroutine(hold);
        hold = null;
        touch = null;
    }

    protected override void OnDisable()
    {
        CancelHold();
        consumed = null;
        panel?.HideHint((RectTransform)transform);
        base.OnDisable();
    }
}
