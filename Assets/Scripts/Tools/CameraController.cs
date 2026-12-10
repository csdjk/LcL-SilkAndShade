using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class CameraController : MonoBehaviour
{
    public Transform rotateObject;
    public GameObject cameraPosGo;
    public List<Vector3> cameraPosList = new List<Vector3>();
    enum Gesture
    {
        None,
        TurnActor,
        OrbitCamera,
        Pan,
        Pull
    }

    Gesture gesture;
    Mouse dragMouse;
    Camera view;
    Transform actor;
    StockingInteraction fabric;
    CharacterDrag character;
    Vector3 home, focus, framedHome;
    float framedAspect;
    Quaternion homeRotation, actorRotation;
    Vector2 previous, down, lastClick;
    float clickTime = -1;
    const float OrbitThreshold = 4f;
    const float TurnDegreesPerWidth = 540f;
    const float TurnVelocityResponse = 25f;
    const float TurnDamping = 11f;
    const float MaxTurnSpeed = 440f;
    const float StopTurnSpeed = 5f;
    float turnSpeed;
    bool empty, rotating;
#if UNITY_EDITOR
    void OnValidate()
    {
        if (!cameraPosGo)
            return;
        cameraPosList.Clear();
        foreach (Transform point in cameraPosGo.transform)
            cameraPosList.Add(point.position);
    }

#endif
    void Awake()
    {
        actor = rotateObject.Find("keQing2");
        character = new CharacterDrag(actor);
    }

    void Start()
    {
        view = GetComponent<Camera>();
        home = cameraPosList.Count > 0 ? cameraPosList[0] : transform.position;
        homeRotation = transform.rotation;
        actorRotation = actor.localRotation;
        ResetView();
        fabric = new StockingInteraction(view, actor, character);
#if UNITY_WEBGL && !UNITY_EDITOR
        StartCoroutine(NotifyFirstFrame());
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLSceneReady();

    System.Collections.IEnumerator NotifyFirstFrame()
    {
        yield return new WaitForEndOfFrame();
        WebGLInput.captureAllKeyboardInput = false;
        LcLSceneReady();
    }
#endif

    public void ResetView()
    {
        turnSpeed = 0;
        transform.SetPositionAndRotation(home, homeRotation);
        actor.localRotation = actorRotation;
        focus = HomeFocus;
        FrameHome();
    }

    Vector3 HomeFocus => actor.position + Vector3.up * .8f;
    bool AtHomeView => (transform.position - framedHome).sqrMagnitude < 1e-8f &&
        Quaternion.Angle(transform.rotation, homeRotation) < .01f &&
        (focus - HomeFocus).sqrMagnitude < 1e-8f;

    internal void ToggleTPose()
    {
        bool adjustView = AtHomeView;
        fabric.ToggleTPose();
        if (adjustView)
            FrameHome();
        else
            framedHome = home;
    }

    void FrameHome()
    {
        framedAspect = view.aspect;
        framedHome = home;
        transform.position = home;
        if (!character.ShowingTPose) return;

        // In a perspective view the distance from viewport center scales as
        // z / (z + retreat). Reserve room beyond the last finger joint for the skin.
        const float safeHalfWidth = .42f;
        float retreat = 0;
        foreach (var joint in character.handBones)
        {
            var p = view.WorldToViewportPoint(joint.position);
            retreat = Mathf.Max(retreat, p.z * (Mathf.Abs(p.x - .5f) / safeHalfWidth - 1f));
        }
        framedHome -= transform.forward * retreat;
        transform.position = framedHome;
    }

    Vector3 OnPlane(Vector2 pixel, Vector3 anchor)
    {
        var ray = view.ScreenPointToRay(pixel);
        var plane = new Plane(transform.forward, anchor);
        return plane.Raycast(ray, out float d) ? ray.GetPoint(d) : anchor;
    }

    public void Zoom(Vector2 pixel, float amount)
    {
        var hit = fabric.Pick(pixel);
        Vector3 anchor = hit.hit ? hit.world : OnPlane(pixel, focus);
        float depth = Vector3.Dot(anchor - transform.position, transform.forward);
        if (depth <= 0)
            return;
        float next = Mathf.Clamp(depth * Mathf.Pow(.80f, amount), .38f, 5.6f);
        transform.position = anchor + (transform.position - anchor) * (next / depth);
        focus = anchor;
    }

    void Update() => fabric?.body.BeforeAnimation();
    void TurnActor(float pixels, float dt)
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

    void CoastActor(float dt)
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

    void Orbit(Vector2 delta)
    {
        float pitch = Mathf.DeltaAngle(0, transform.eulerAngles.x);
        float next = Mathf.Clamp(pitch - delta.y * 120f / Mathf.Max(1, view.pixelHeight), -80, 80);
        transform.RotateAround(focus, Vector3.up, delta.x * 240f / Mathf.Max(1, view.pixelWidth));
        transform.RotateAround(focus, transform.right, next - pitch);
    }

    void LateUpdate()
    {
        if (character.ShowingTPose && !Mathf.Approximately(framedAspect, view.aspect) && AtHomeView)
            FrameHome();
        // Keep one coordinate source until release, even if another pointing
        // device becomes current while the button is held.
        if (dragMouse != null && !dragMouse.added)
            CancelPointer();
        var mouse = dragMouse ?? Mouse.current;
        var keyboard = Keyboard.current;
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (selected && selected.TryGetComponent<UnityEngine.UI.InputField>(out var textField) && textField.isFocused)
            keyboard = null;
        if (mouse == null || fabric == null)
            return;
        Vector2 pixel = mouse.position.ReadValue();
        if (!Application.isFocused)
        {
            fabric.Update(pixel, false);
            return;
        }

        bool pointerPressed = mouse.leftButton.wasPressedThisFrame ||
                              mouse.rightButton.wasPressedThisFrame ||
                              mouse.middleButton.wasPressedThisFrame;
        if (pointerPressed)
            turnSpeed = 0;
        if (pointerPressed || (keyboard != null && keyboard.anyKey.wasPressedThisFrame))
            fabric.UnlockAudio();

        if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
            fabric.Pin();
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
            fabric.ToggleInterface();
        if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
            fabric.CaptureScreenshot();
        bool ui = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        if (keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) && keyboard.zKey.wasPressedThisFrame)
            UndoTear();
        if (gesture == Gesture.None && !ui)
        {
            float scroll = mouse.scroll.y.ReadValue();
            if (scroll != 0)
            {
                turnSpeed = 0;
                Zoom(pixel, Mathf.Sign(scroll));
            }
            if (mouse.middleButton.wasPressedThisFrame)
                gesture = Gesture.Pan;
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                gesture = Gesture.OrbitCamera;
                empty = false;
            }
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                var hit = fabric.Pick(pixel);
                empty = !hit.hit;
                if (fabric.CanGrab(hit))
                {
                    fabric.Begin(hit, pixel);
                    gesture = Gesture.Pull;
                }
                else
                    gesture = Gesture.TurnActor;
            }

            if (gesture != Gesture.None)
            {
                dragMouse = mouse;
                down = previous = pixel;
                rotating = false;
                if (gesture != Gesture.TurnActor || !empty)
                    clickTime = -1;
            }
        }

        float dt = Time.unscaledDeltaTime;
        Vector2 delta = pixel - previous;
        switch (gesture)
        {
            case Gesture.None:
                if (turnSpeed != 0)
                    CoastActor(dt);
                break;
            case Gesture.Pull:
                fabric.Drag(pixel, mouse.leftButton.isPressed);
                if (!mouse.leftButton.isPressed)
                    EndGesture();
                break;
            case Gesture.Pan:
                Vector3 shift = OnPlane(previous, focus) - OnPlane(pixel, focus);
                transform.position += shift;
                focus += shift;
                if (!mouse.middleButton.isPressed)
                    EndGesture();
                break;
            case Gesture.TurnActor:
            case Gesture.OrbitCamera:
                // Consume the click tolerance once, then follow even small reversals.
                if (!rotating)
                {
                    Vector2 travel = pixel - down;
                    if (travel.sqrMagnitude > OrbitThreshold * OrbitThreshold)
                    {
                        rotating = true;
                        clickTime = -1;
                        delta = travel - travel.normalized * OrbitThreshold;
                    }
                }
                bool orbit = gesture == Gesture.OrbitCamera;
                bool pressed = (orbit ? mouse.rightButton : mouse.leftButton).isPressed;
                if (rotating)
                {
                    if (orbit && delta.sqrMagnitude > 0)
                        Orbit(delta);
                    else if (!orbit && (pressed || delta.x != 0))
                        TurnActor(delta.x, dt);
                }
                if (!pressed)
                {
                    if (empty && !rotating)
                    {
                        if (Time.unscaledTime - clickTime < .33f && (pixel - lastClick).sqrMagnitude < 100)
                        {
                            ResetView();
                            clickTime = -1;
                        }
                        else
                        {
                            clickTime = Time.unscaledTime;
                            lastClick = pixel;
                        }
                    }

                    EndGesture(coast: !orbit && rotating);
                }

                break;
        }

        previous = pixel;
        fabric.Update(pixel, gesture == Gesture.None && !ui && pixel.x >= 0 && pixel.y >= 0 && pixel.x < Screen.width && pixel.y < Screen.height);
    }

    public void UndoTear()
    {
        EndGesture();
        clickTime = -1;
        fabric?.Undo();
    }

    public void Repair()
    {
        EndGesture();
        clickTime = -1;
        fabric?.Repair();
    }

    void EndGesture(bool coast = false)
    {
        if (!coast)
            turnSpeed = 0;
        gesture = Gesture.None;
        dragMouse = null;
    }

    public void CancelPointer()
    {
        EndGesture();
        clickTime = -1;
        fabric?.Cancel();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused)
            CancelPointer();
    }

    void OnDisable() => CancelPointer();
    void OnDestroy() => fabric?.Dispose();
}
