using System;
using UnityEngine;

// One camera response for both stages. The hit test comes from the active
// outfit, so a wheel glide and a pan stay attached to the same world point.
internal sealed class ViewerNavigation
{
    readonly Camera view;
    readonly Transform transform;
    readonly Func<Vector2, StockingSurface.Hit> pick;
    Transform actor;
    Vector3 home;
    Quaternion homeRotation;
    internal Vector3 Focus { get; set; }
    internal bool Coasting => turnSpeed != 0;
    float pendingZoomSteps;
    bool zoomAnchorDirty;
    const float WheelDeltaPerStep = 120f;
    const float WheelZoomRatio = .95f;
    const float ZoomResponse = 20f;
    const float MaxZoomStepsPerSecond = 36f;
    const float MaxPendingZoomSteps = 6f;
    readonly float minDepth, maxDepth, floor;
    const float TurnDegreesPerWidth = 540f;
    const float TurnVelocityResponse = 25f;
    const float TurnDamping = 11f;
    const float MaxTurnSpeed = 440f;
    const float StopTurnSpeed = 5f;
    float turnSpeed;

    internal ViewerNavigation(Camera view, Func<Vector2, StockingSurface.Hit> pick,
        float minDepth = .38f, float maxDepth = 5.6f, float floor = float.NegativeInfinity)
    {
        this.view = view;
        transform = view.transform;
        this.pick = pick;
        this.minDepth = minDepth;
        this.maxDepth = maxDepth;
        this.floor = floor;
    }

    internal void Reset(Transform target, Vector3 position, Quaternion rotation, Vector3 focus)
    {
        StopWheelZoom();
        StopTurn();
        actor = target;
        home = position;
        homeRotation = rotation;
        Focus = focus;
        transform.SetPositionAndRotation(position, rotation);
    }

    internal void StopTurn() => turnSpeed = 0;

    internal void Pan(Vector2 from, Vector2 to)
    {
        Vector3 shift = OnPlane(from, Focus) - OnPlane(to, Focus);
        shift.y = Mathf.Max(floor - transform.position.y, shift.y);
        transform.position += shift;
        Focus += shift;
    }

    Vector3 OnPlane(Vector2 pixel, Vector3 anchor)
    {
        var ray = view.ScreenPointToRay(pixel);
        var plane = new Plane(transform.forward, anchor);
        return plane.Raycast(ray, out float d) ? ray.GetPoint(d) : anchor;
    }

    Vector3 ZoomAnchor(Vector2 pixel)
    {
        var hit = pick(pixel);
        return hit.hit ? hit.world : OnPlane(pixel, Focus);
    }

    internal void Zoom(Vector2 pixel, float ratio)
    {
        Vector3 anchor = ZoomAnchor(pixel);
        float depth = Vector3.Dot(anchor - transform.position, transform.forward);
        if (depth <= 0)
            return;
        float next = Mathf.Clamp(depth * ratio, minDepth, maxDepth);
        MoveToAnchor(anchor, next / depth);
    }

    void MoveToAnchor(Vector3 anchor, float ratio)
    {
        Vector3 next = anchor + (transform.position - anchor) * ratio;
        if (next.y < floor)
            next = Vector3.Lerp(transform.position, next, Mathf.InverseLerp(transform.position.y, next.y, floor));
        transform.position = next;
        Focus = anchor;
    }

    internal void StopWheelZoom()
    {
        pendingZoomSteps = 0;
        zoomAnchorDirty = false;
    }

    internal void QueueWheelZoom(float delta)
    {
        if (delta == 0) return;
        turnSpeed = 0;
        // A reversal should move the camera on the very next frame.
        if (pendingZoomSteps * delta < 0) pendingZoomSteps = 0;
        // Bound the glide after a fast spin or a backlog of wheel messages.
        pendingZoomSteps = Mathf.Clamp(pendingZoomSteps + delta / WheelDeltaPerStep,
            -MaxPendingZoomSteps, MaxPendingZoomSteps);
        zoomAnchorDirty = true;
    }

    internal void AdvanceWheelZoom(Vector2 pixel, float dt)
    {
        if (pendingZoomSteps == 0) return;
        // Pick once per input frame. Keep the same world point under the
        // cursor throughout the glide, even while the character animates.
        Vector3 anchor = zoomAnchorDirty ? ZoomAnchor(pixel) : Focus;
        zoomAnchorDirty = false;
        Vector3 offset = transform.position - anchor;
        float depth = -Vector3.Dot(offset, transform.forward);
        if (depth <= 0 || (pendingZoomSteps > 0 ? depth <= minDepth : depth >= maxDepth))
        {
            StopWheelZoom();
            return;
        }

        dt = Mathf.Min(dt, 1f / 30f);
        float limit = MaxZoomStepsPerSecond * dt;
        float step = Mathf.Clamp(pendingZoomSteps * (1f - Mathf.Exp(-ZoomResponse * dt)), -limit, limit);
        if (Mathf.Abs(pendingZoomSteps - step) < .001f) step = pendingZoomSteps;
        pendingZoomSteps -= step;
        float next = depth * Mathf.Pow(WheelZoomRatio, step);
        // A new pick can already lie outside the range. Only clamp in
        // the direction of travel so changing anchors cannot cause a jump.
        next = step > 0 ? Mathf.Max(minDepth, next) : Mathf.Min(maxDepth, next);
        MoveToAnchor(anchor, next / depth);
    }

    internal void TurnActor(float pixels, float dt)
    {
        // Rotate just the character. The stage also contains the floor and sky.
        // A close-up needs finer control, independent of the last zoom anchor.
        float homeDepth = Mathf.Max(.01f, Vector3.Dot(actor.position - home, homeRotation * Vector3.forward));
        float depth = Vector3.Dot(actor.position - transform.position, transform.forward);
        float scale = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0, depth / homeDepth)), .7f, 1f);
        float width = Mathf.Max(1, Mathf.Min(view.pixelWidth, view.pixelHeight * 1.5f));
        float angle = -pixels * TurnDegreesPerWidth * scale / width;
        if (angle != 0)
            actor.Rotate(Vector3.up, angle, Space.World);
        if (dt <= 0)
            return;

        // Follow the drag directly. Filter only the velocity used on release.
        float speed = Mathf.Clamp(angle / dt, -MaxTurnSpeed, MaxTurnSpeed);
        if (speed * turnSpeed < 0)
            turnSpeed = 0;
        turnSpeed = Mathf.Lerp(turnSpeed, speed, 1f - Mathf.Exp(-TurnVelocityResponse * dt));
    }

    internal void CoastActor(float dt)
    {
        if (Mathf.Abs(turnSpeed) <= StopTurnSpeed)
        {
            turnSpeed = 0;
            return;
        }

        // Integrate the decay across this frame so the glide is consistent
        // on different refresh rates and after a slow frame.
        float nextSpeed = turnSpeed * Mathf.Exp(-TurnDamping * dt);
        actor.Rotate(Vector3.up, (turnSpeed - nextSpeed) / TurnDamping, Space.World);
        turnSpeed = nextSpeed;
    }

    internal void Orbit(Vector2 delta)
    {
        float pitch = Mathf.DeltaAngle(0, transform.eulerAngles.x);
        float next = Mathf.Clamp(pitch - delta.y * 120f / Mathf.Max(1, view.pixelHeight), -80, 80);
        transform.RotateAround(Focus, Vector3.up, delta.x * 240f / Mathf.Max(1, view.pixelWidth));
        Vector3 before = transform.position;
        Quaternion rotation = transform.rotation;
        transform.RotateAround(Focus, transform.right, next - pitch);
        // Never let an orbit put the eye below a reflective floor.
        if (transform.position.y < floor)
        {
            transform.position = before;
            transform.rotation = rotation;
        }
    }
}
