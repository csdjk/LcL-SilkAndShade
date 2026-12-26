using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Apply the tilt in actor space so authored and preview skeletons can use
// different local bone axes. Always restore the pose before its next evaluation.
internal struct HeadGaze
{
    Transform adjusted;
    Quaternion animatedRotation;
    internal Vector2 Direction { get; private set; }
    internal bool Nearby { get; private set; }

    internal static Vector2? Pointer(WallpaperSession wallpaper)
    {
        if (wallpaper && !wallpaper.Interactive)
            return wallpaper.Paused ? null : wallpaper.Pointer?.GazePixel;
        if (!Application.isFocused || Mouse.current == null ||
            (EventSystem.current && EventSystem.current.IsPointerOverGameObject())) return null;
        Vector2 p = Mouse.current.position.ReadValue();
        if (p.x < 0 || p.y < 0 || p.x >= Screen.width || p.y >= Screen.height) return null;
        return p;
    }

    internal void Restore()
    {
        if (adjusted) adjusted.localRotation = animatedRotation;
        adjusted = null;
    }

    internal void Apply(Camera view, Transform actor, Transform head, Vector2? pointer, float blend,
        Vector3 pose = default, bool reverseForward = false)
    {
        // Both Tide rigs face local -Z. Use the same basis for the visibility
        // test and the tilt, without changing the skeleton or its bind pose.
        Quaternion space = actor.rotation;
        if (reverseForward) space *= Quaternion.AngleAxis(180, Vector3.up);
        Vector2 target = Vector2.zero;
        Nearby = false;
        if (pointer.HasValue)
        {
            var center = view.WorldToScreenPoint(head.position + Vector3.up * .09f);
            float facing = Mathf.Clamp01(Vector3.Dot(space * Vector3.forward, -view.transform.forward) * 2);
            if (center.z > view.nearClipPlane && facing > 0)
            {
                Vector2 offset = (pointer.Value - (Vector2)center) / view.pixelHeight;
                target = Vector2.ClampMagnitude(offset / .35f, 1) * facing;
                Nearby = offset.sqrMagnitude < .018f && facing > .5f;
            }
        }
        Direction = Vector2.Lerp(Direction, target, blend);
        if (Direction.sqrMagnitude < .000001f) Direction = Vector2.zero;
        if (Direction == Vector2.zero && pose == Vector3.zero) return;
        animatedRotation = head.localRotation;
        adjusted = head;
        Quaternion tilt = Quaternion.Euler(pose.x - Direction.y * 7, pose.y - Direction.x * 13, pose.z);
        head.rotation = space * tilt * Quaternion.Inverse(space) * head.rotation;
    }
}
