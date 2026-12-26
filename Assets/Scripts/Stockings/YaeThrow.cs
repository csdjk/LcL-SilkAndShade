using UnityEngine;

// A grip samples the motion at the depth of the picked object. Keep the
// release flick separate from the long pull needed to get over the heel.
internal struct YaeThrow
{
    Vector3 right, forward;
    Vector2 last, velocity;
    float metresPerPixel;
    internal Vector2 Speed => velocity;

    internal void Begin(Camera camera,Transform floor,Vector3 contact)
    {
        var screen=camera.WorldToScreenPoint(contact);
        metresPerPixel=floor.InverseTransformVector(camera.ScreenToWorldPoint(screen+Vector3.right)-contact).magnitude;
        right=floor.InverseTransformDirection(camera.transform.right);
        right.y=0;
        right.Normalize();
        forward=Vector3.Cross(right,Vector3.up);
        if(Vector3.Dot(floor.TransformDirection(forward),camera.transform.forward)<0) forward=-forward;
        last=velocity=Vector2.zero;
    }

    internal void Sample(Vector2 displacement)
    {
        float dt=Mathf.Clamp(Time.unscaledDeltaTime,.001f,.1f);
        var delta=(displacement-last)*metresPerPixel;
        velocity=Vector2.Lerp(velocity,Vector2.ClampMagnitude(delta/dt,5),1-Mathf.Exp(-dt*14));
        last=displacement;
    }

    // x/z are the direction on the display floor, magnitude is hand effort.
    internal Vector3 Impulse(float pullLength)
    {
        var travel=last*metresPerPixel;
        var pull=Vector2.ClampMagnitude(travel/pullLength,1);
        var flick=Vector2.ClampMagnitude(velocity*.45f,1);
        var heading=(pull.normalized*.55f+flick).normalized;
        float strength=Mathf.Clamp01(pull.magnitude*.54f+flick.magnitude*.46f);
        return (right*heading.x+forward*heading.y)*strength;
    }
}
