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
        Pickup,
        Pull
    }

    Gesture gesture;
    bool footwearTap;
    YaePickup pickup;
    Mouse dragMouse;
    Camera view;
    Transform actor, defaultActor;
    Vector3 stageOrigin;
    StarRailWardrobeActor alternate;
    readonly Dictionary<string, StarRailWardrobeActor> wardrobes = new Dictionary<string, StarRailWardrobeActor>();
    readonly Dictionary<string, ShowcaseActor> exhibits = new Dictionary<string, ShowcaseActor>();
    internal IReadOnlyDictionary<string, ShowcaseActor> Exhibits => exhibits;
    ShowcaseActor exhibit;
    readonly Dictionary<string,(int style,float gloss,bool idle)> actorSettings =
        new Dictionary<string,(int,float,bool)>();
    internal string CurrentCharacter => currentCharacter;
    string currentCharacter = "Keqing";
    bool switching;
    WallpaperSession wallpaper;
    HeadGaze gaze;
    internal bool WallpaperSwitching => switching;
    int desktopButtons;
    bool desktopHover;
    Vector2 desktopPixel;
    ViewerNavigation navigation;
    bool IsDefaultActor => !alternate && !exhibit;
    StockingInteraction fabric;
    CharacterDrag character;
    Vector3 home, framedHome;
    float framedAspect;
    Quaternion homeRotation, actorRotation;
    Vector2 previous, down, lastClick;
    float clickTime = -1;
    const float OrbitThreshold = 4f;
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
#if UNITY_WEBGL && !UNITY_EDITOR
        cursor = new ViewerCursor(pixel => alternate && alternate.CanGrab(alternate.Pick(view, pixel)));
#endif
        actor = defaultActor = rotateObject.Find("keQing2");
        stageOrigin = actor.localPosition;
        character = new CharacterDrag(actor);
    }

    void Start()
    {
        foreach (Transform child in rotateObject)
        {
            if (child == defaultActor || !child.TryGetComponent<ShowcaseActor>(out var item)) continue;
            item.Prepare();
            if (child.name == "Keqing" || child.name.Contains("/") || exhibits.ContainsKey(child.name)
                || child.GetComponentInChildren<StarRailWardrobeActor>(true)
                || child.GetComponentInChildren<Renderer>(true) == null || !(item.height > 0))
            {
                Debug.LogError("Invalid showcase actor: " + child.name, item);
                continue;
            }
            exhibits.Add(child.name, item);
        }
        view = GetComponent<Camera>();
        navigation = new ViewerNavigation(view, PickActor);
        home = cameraPosList.Count > 0 ? cameraPosList[0] : transform.position;
        // Lower the full-body view around the floor anchor. Keeping the soles
        // at the same screen height reduces foreshortening without a zoom jump.
        float pitch = Mathf.DeltaAngle(0, transform.eulerAngles.x);
        var level = Quaternion.AngleAxis(Mathf.Min(0, 3f - pitch), transform.right);
        home = defaultActor.position + level * (home - defaultActor.position);
        homeRotation = level * transform.rotation;
        actorRotation = actor.localRotation;
        ResetView();
        fabric = new StockingInteraction(view, actor, character);
        wallpaper = WallpaperSession.TryAttach(this);
#if UNITY_WEBGL && !UNITY_EDITOR
        int fragment = Application.absoluteURL.IndexOf('#');
        if (fragment >= 0)
        {
            string requested = Application.absoluteURL.Substring(fragment + 1);
            const string bareSuffix = "/barefoot";
            bool barefoot = requested.EndsWith(bareSuffix, System.StringComparison.Ordinal);
            if (barefoot) requested = requested.Substring(0, requested.Length - bareSuffix.Length);
            if (barefoot && requested == currentCharacter && fabric.Footwear.Supported)
                fabric.ToggleFootwear();
            if (exhibits.ContainsKey(requested) || System.Array.IndexOf(CharacterRosterPanel.CatalogIds(), requested) >= 0)
                SelectCharacter(requested, barefoot);
        }
        StartCoroutine(NotifyFirstFrame());
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLSceneReady();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLViewerTouchMouse();
    ViewerCursor cursor;

    System.Collections.IEnumerator NotifyFirstFrame()
    {
        yield return new WaitForEndOfFrame();
        WebGLInput.captureAllKeyboardInput = false;
        LcLSceneReady();
#if VIEWER_ACTOR_BUNDLES
        int limit = LcLMipLimit();
        if (limit > 0) yield return StreamViewerDetail(limit);
#endif
    }
#endif

    internal void SelectCharacter(string id, bool barefoot = false)
    {
        if (switching || id == currentCharacter) return;
        gaze.Restore();
        gaze = default;
        CancelPointer();
        StartCoroutine(SwitchCharacter(id, barefoot));
    }

#if UNITY_WEBGL && VIEWER_ACTOR_BUNDLES && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLMipLimit();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLRequestMip(string textureName, int width);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLMipSize();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLCopyMip(byte[] destination);

    // The packed page starts with Unity's small mips. Keep the texture instance
    // so every shared material and runtime material copy sees the same upgrade.
    System.Collections.IEnumerator StreamViewerDetail(int limit)
    {
        var textures = new List<Texture2D>();
        foreach (var texture in Resources.FindObjectsOfTypeAll<Texture2D>())
            if (texture.name.StartsWith("ViewerMip-", System.StringComparison.Ordinal))
                textures.Add(texture);
        for (int width = 1024; width <= limit; width *= 2)
            foreach (var texture in textures)
            {
                if (!texture || texture.width * 2 != width) continue;
                while (switching || !IsDefaultActor) yield return null;
                LcLRequestMip(texture.name, width);
                int size;
                while ((size = LcLMipSize()) == 0) yield return null;
                if (size > 0) ApplyViewerDetail(texture, width, size, width == limit);
                yield return null;
            }
    }

    static void ApplyViewerDetail(Texture2D texture, int width, int size, bool last)
    {
        var tail = texture.GetRawTextureData();
        var pixels = new byte[size + tail.Length];
        LcLCopyMip(pixels);
        System.Buffer.BlockCopy(tail, 0, pixels, size, tail.Length);
        if (!texture.Reinitialize(width, width, texture.graphicsFormat, true))
        {
            Debug.LogWarning("Could not resize viewer texture: " + texture.name);
            return;
        }
        texture.LoadRawTextureData(pixels);
        texture.Apply(false, last);
    }

    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLRequestActor(string id);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLActorSize();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLCopyActor(byte[] destination);

    readonly Dictionary<string, GameObject> actorPrefabs = new Dictionary<string, GameObject>();

    // SelectCharacter serializes requests. Retain the loaded prefab, not the download buffer.
    System.Collections.IEnumerator FetchActor(string id)
    {
        LcLRequestActor(id);
        int size;
        while ((size = LcLActorSize()) == 0) yield return null;
        if (size < 0) yield break;
        byte[] bytes = new byte[size];
        LcLCopyActor(bytes);
        var load = AssetBundle.LoadFromMemoryAsync(bytes);
        bytes = null;
        yield return load;
        var bundle = load.assetBundle;
        if (!bundle) yield break;
        try
        {
            var request = bundle.LoadAssetAsync<GameObject>(id);
            yield return request;
            if (!(request.asset is GameObject prefab)) yield break;
            if (prefab.TryGetComponent<StarRailWardrobeActor>(out var actor) && actor.characterId == id)
                actorPrefabs.Add(id, prefab);
        }
        finally { bundle.Unload(false); }
    }
#endif

    // Resting silhouette heights, including shoes and headwear. Keqing (1.564)
    // anchors the stage. Targets are visual ratios, not canonical heights.
    // Scale the whole rig before binding cloth so all bind-space charts survive.
    static float StageScale(string id)
    {
        switch (id)
        {
            case "HuangQuan": return 1.74f / 1.657f;
            case "JinLiu":    return 1.69f / 1.634f;
            case "YaeMiko":   return 1.74f / 1.793f;
            case "Raiden":    return 1.74f / 1.774f;
            case "Furina":    return 1.67f / 1.729f;
            default:          return 1f;
        }
    }

    System.Collections.IEnumerator SwitchCharacter(string id, bool barefoot)
    {
        switching = true;
        fabric.SetCharacterLoading(true);
        StarRailWardrobeActor next = null;
#if UNITY_WEBGL && VIEWER_ACTOR_BUNDLES && !UNITY_EDITOR
        if (id != "Keqing" && !exhibits.ContainsKey(id) && !actorPrefabs.ContainsKey(id))
            yield return FetchActor(id);
#endif
        exhibits.TryGetValue(id, out var nextExhibit);
        if (!nextExhibit && id != "Keqing" && !wardrobes.TryGetValue(id, out next))
        {
#if UNITY_WEBGL && VIEWER_ACTOR_BUNDLES && !UNITY_EDITOR
            actorPrefabs.TryGetValue(id, out var prefab);
#else
            var request = Resources.LoadAsync<GameObject>("StarRail/Adapted/" + id);
            yield return request;
            var prefab = request.asset as GameObject;
#endif
            if (prefab)
            {
                var instance = Instantiate(prefab, rotateObject, false);
                instance.SetActive(false);
                next = instance.GetComponent<StarRailWardrobeActor>();
                if (!next) Destroy(instance);
            }
            if (!next)
            {
                switching = false;
                fabric.SetCharacter(currentCharacter, alternate, exhibit);
                Debug.LogWarning("Character resource is not available: " + id);
                yield break;
            }
            next.transform.localPosition = stageOrigin;
            next.transform.localRotation = actorRotation;
            next.transform.localScale = defaultActor.localScale * StageScale(id);
            next.BindSharedStage();
            if (next.stockingData)
            {
                next.AttachStockings(view, fabric.audio);
                // Preserve each visited wardrobe's folds, tears and per-style settings.
                wardrobes.Add(id, next);
            }
            else if (actorSettings.TryGetValue(id,out var saved))
            {
                next.SelectStyle(saved.style);
                next.SetGloss(saved.gloss);
                if(saved.idle!=next.Idle)next.ToggleIdle();
            }
        }

        if (alternate)
        {
            alternate.gameObject.SetActive(false);
            if (!alternate.stockingData)
            {
                actorSettings[currentCharacter]=(alternate.StyleIndex,alternate.Gloss,alternate.Idle);
                Destroy(alternate.gameObject);
            }
        }

        if (exhibit) exhibit.gameObject.SetActive(false);
        exhibit = nextExhibit;
        alternate = next;
        currentCharacter = id;
        defaultActor.gameObject.SetActive(IsDefaultActor);
        actor = exhibit ? exhibit.transform : alternate ? alternate.transform : defaultActor;
        actor.gameObject.SetActive(true);
        if (barefoot && alternate) alternate.Stockings?.Footwear.SetBare(true);
        ResetView();
        switching = false;
        fabric.SetCharacter(id, alternate, exhibit);
    }

    public void ResetView()
    {
        navigation.Reset(actor, home, homeRotation, HomeFocus);
        actor.localRotation = exhibit ? exhibit.InitialRotation : actorRotation;
        if (alternate && alternate.Stockings != null) alternate.CancelGrip();
        FrameHome();
    }

    Vector3 HomeFocus => actor.position + Vector3.up *
        (exhibit ? exhibit.height * StageScale(currentCharacter) * .5f : .8f);
    bool AtHomeView => (transform.position - framedHome).sqrMagnitude < 1e-8f &&
        Quaternion.Angle(transform.rotation, homeRotation) < .01f &&
        // Yae moves vertically during hover even when the camera hasn't moved.
        (currentCharacter == "YaeMiko" || (navigation.Focus - HomeFocus).sqrMagnitude < 1e-8f);

    internal void ToggleTPose()
    {
        if (exhibit) { exhibit.SetPlaying(!exhibit.Playing); return; }
        bool adjustView = AtHomeView;
        if (IsDefaultActor) fabric.ToggleTPose(); else alternate.ToggleIdle();
        if (adjustView)
            FrameHome();
        else
            framedHome = home;
    }

    void FrameHome()
    {
        framedAspect = view.aspect;
        // Reserve a strip of floor outside each foot for thrown items. Use
        // the stage depth so idle and hover never pump the camera zoom.
        if (currentCharacter == "YaeMiko" && framedAspect < .61f)
        {
            float depth = Vector3.Dot(rotateObject.TransformPoint(stageOrigin) - home, transform.forward);
            float retreatRatio = Mathf.Min(.25f, .61f / framedAspect - 1f);
            framedHome = home - transform.forward * (depth * retreatRatio);
            transform.position = framedHome;
            return;
        }
        // Custom exhibits still fit by height.
        if (exhibit)
        {
            framedHome = HomeFocus + (home - rotateObject.TransformPoint(stageOrigin) - Vector3.up * .8f) * (exhibit.height / 1.6f);
            transform.position = framedHome;
            return;
        }
        framedHome = home;
        transform.position = home;
        if (!IsDefaultActor || !character.ShowingTPose) return;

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

    StockingSurface.Hit PickActor(Vector2 pixel)
    {
        if (alternate) return alternate.Pick(view, pixel);
        return IsDefaultActor ? fabric.Pick(pixel) : exhibit.Pick(view.ScreenPointToRay(pixel));
    }

    public void Zoom(Vector2 pixel, float amount) => navigation.Zoom(pixel, Mathf.Pow(.80f, amount));

    void Update()
    {
        gaze.Restore();
        if (wallpaper && wallpaper.Paused) return;
        if (IsDefaultActor) fabric?.body.BeforeAnimation();
    }
    void FollowPointer(Transform head, bool free = true)
    {
        if (!head) return;
        float blend = 1 - Mathf.Exp(-8 * Mathf.Min(Time.deltaTime, .05f));
        gaze.Apply(view, actor, head, free ? HeadGaze.Pointer(wallpaper) : null, blend);
    }

    void UpdateFabric(Vector2 pixel, bool hover)
    {
        if (exhibit)
        {
            if (exhibit.Playing) FollowPointer(exhibit.head);
            fabric.audio.Tick(Time.unscaledDeltaTime, false);
            fabric.TickPanel();
            return;
        }
        if (IsDefaultActor)
        {
            fabric.Footwear.Tick(Time.unscaledDeltaTime,!character.ShowingTPose);
            if (!character.ShowingTPose) FollowPointer(character.Head);
            fabric.Update(pixel,hover);
            return;
        }
        // Pick the pose seen on the previous frame, then remove the procedural
        // layer and evaluate this frame's animation before simulating the outfit.
        alternate.Tick(Time.unscaledDeltaTime);
        // Ease the pointer look back to neutral before the hand meets the cheek.
        if (alternate.Idle) FollowPointer(alternate.head, alternate.Stockings?.Footwear.CurrentStance != Footwear.Stance.Seated);
        if (alternate.Stockings != null)
        {
            alternate.Stockings.body.OutfitWind = fabric.body.skirt.Wind;
            alternate.Stockings.Update(pixel,hover);
            fabric.TickPanel();
        }
        else
        {
            fabric.audio.Tick(Time.unscaledDeltaTime,false);
            fabric.TickPanel();
        }
        alternate.UpdateFace();
    }

    void LateUpdate()
    {
#if UNITY_EDITOR
        // A script reload restores the camera reference but not the managed
        // rig, cloth solvers or UI delegates. Awake/Start won't run again on
        // this instance. Restart the play-mode scene to rebuild them together.
        if (view && character == null)
        {
            Debug.Log("Reinitializing viewer after editor script reload.", this);
            enabled = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
            return;
        }
#endif
        if (wallpaper && !wallpaper.Interactive)
        {
            if (wallpaper.Paused || fabric == null || switching)
            {
                // Pause/transition invalidation is handled once by WallpaperSession.
                return;
            }
            wallpaper.Pointer?.Publish(actor,view);
            wallpaper.Pointer?.Dispatch(this);
            navigation.AdvanceWheelZoom(desktopPixel, Time.unscaledDeltaTime);
            ProcessPointer(desktopPixel,false,false,false,false,
                (desktopButtons&1)!=0,(desktopButtons&2)!=0,(desktopButtons&4)!=0,
                null,Time.unscaledDeltaTime,true);
            UpdateFabric(desktopPixel,desktopHover&&gesture==Gesture.None);
            return;
        }
        if ((currentCharacter == "YaeMiko" || (IsDefaultActor && character.ShowingTPose)) &&
            !Mathf.Approximately(framedAspect, view.aspect) && AtHomeView)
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
        if (fabric == null || switching)
            return;
        if (mouse == null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            cursor.Reset();
#endif
            // A hovering wardrobe still needs pose updates on pointerless devices.
            if (IsDefaultActor || (alternate && alternate.Stockings?.Footwear.Hovering == true))
                UpdateFabric(Vector2.zero,false);
            return;
        }
        Vector2 pixel = mouse.position.ReadValue();
        if (!Application.isFocused)
        {
            UpdateFabric(pixel, false);
            return;
        }

        bool pointerPressed = mouse.leftButton.wasPressedThisFrame ||
                              mouse.rightButton.wasPressedThisFrame ||
                              mouse.middleButton.wasPressedThisFrame;
        if (pointerPressed)
            navigation.StopTurn();
        if (pointerPressed || (keyboard != null && keyboard.anyKey.wasPressedThisFrame))
            fabric.UnlockAudio();

        if (IsDefaultActor && keyboard != null && keyboard.fKey.wasPressedThisFrame)
            fabric.Pin();
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
            fabric.ToggleInterface();
        if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
            fabric.CaptureScreenshot();
        bool ui = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        if (keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) && keyboard.zKey.wasPressedThisFrame)
            UndoTear();
        UpdateMouseZoom(pixel, mouse.scroll.y.ReadValue(), ui, pointerPressed);
        ProcessPointer(pixel,ui,
            mouse.leftButton.wasPressedThisFrame,mouse.rightButton.wasPressedThisFrame,mouse.middleButton.wasPressedThisFrame,
            mouse.leftButton.isPressed,mouse.rightButton.isPressed,mouse.middleButton.isPressed,
            mouse,Time.unscaledDeltaTime,true);
        UpdateFabric(pixel, gesture == Gesture.None && !ui && pixel.x >= 0 && pixel.y >= 0 && pixel.x < Screen.width && pixel.y < Screen.height);
#if UNITY_WEBGL && !UNITY_EDITOR
        bool dragging = gesture == Gesture.Pull || gesture == Gesture.Pickup;
        cursor.Update(mouse, ui, dragging, IsDefaultActor ? fabric : alternate ? alternate.Stockings : null);
#endif
    }

    void UpdateMouseZoom(Vector2 pixel, float scroll, bool ui, bool pointerPressed)
    {
        if (ui || gesture != Gesture.None)
        {
            navigation.StopWheelZoom();
            return;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        if (pointerPressed)
        {
            navigation.StopWheelZoom();
            return;
        }
        // The touch adapter emits wheel events for pinches. Keep those direct.
        if (scroll == 0 || LcLViewerTouchMouse() == 0)
        {
            navigation.QueueWheelZoom(scroll);
            navigation.AdvanceWheelZoom(pixel, Time.unscaledDeltaTime);
            return;
        }
        navigation.StopWheelZoom();
#endif
        if (scroll != 0)
        {
            navigation.StopTurn();
            Zoom(pixel, Mathf.Sign(scroll));
        }
    }

    // Keep the input state machine shared with WebGL and normal edit mode.
    void ProcessPointer(Vector2 pixel,bool ui,bool leftDown,bool rightDown,bool middleDown,
        bool leftHeld,bool rightHeld,bool middleHeld,Mouse mouse,float dt,bool advanceIdle)
    {
        if (gesture == Gesture.None && !ui)
        {
            if (middleDown)
                gesture = Gesture.Pan;
            else if (rightDown)
            {
                gesture = Gesture.OrbitCamera;
                empty = false;
            }
            else if (leftDown)
            {
                // A character hit can be non-draggable. Only a miss starts a blank click.
                var hit = PickActor(pixel);
                empty = !hit.hit;
                var wardrobe = IsDefaultActor ? fabric : alternate ? alternate.Stockings : null;
                footwearTap = wardrobe?.Footwear.IsFoot(hit) == true && !hit.hem;
                if (hit.Pickup)
                {
                    pickup = new YaePickup(wardrobe, view, hit);
                    gesture = Gesture.Pickup;
                }
                else if (IsDefaultActor && fabric.CanGrab(hit))
                {
                    fabric.Begin(hit, pixel);
                    gesture = Gesture.Pull;
                }
                else if (alternate && alternate.TryBegin(view, pixel, hit))
                {
                    gesture = Gesture.Pull;
                }
                else gesture = Gesture.TurnActor;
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

        Vector2 delta = pixel - previous;
        // The last stocking course clears during the cloth update. Keep
        // the original press, including its movement history and button-up.
        if (gesture == Gesture.Pull && (IsDefaultActor ? fabric : alternate ? alternate.Stockings : null)?.TakeDetachedHem() is YaePickup loose)
        {
            pickup = loose;
            gesture = Gesture.Pickup;
            footwearTap = false;
        }
        switch (gesture)
        {
            case Gesture.None:
                if (advanceIdle && navigation.Coasting)
                    navigation.CoastActor(dt);
                break;
            case Gesture.Pickup:
                pickup.Move(pixel, pixel - down, OrbitThreshold, ui, dt);
                if (!leftHeld)
                {
                    if (pickup.TappedWornShoe && !ui) fabric.ToggleFootwear();
                    else pickup.Release(pixel, ui);
                }
                // Keep the same button press, but measure the next pull from
                // the toe, not from the original floor or thigh pickup.
                if (pickup.CaughtToe)
                {
                    down = pixel;
                    footwearTap = false;
                    pickup = null;
                    gesture = Gesture.Pull;
                    if (!leftHeld)
                    {
                        if (IsDefaultActor) fabric.Drag(pixel, false);
                        else alternate.Drag(pixel, false);
                    }
                }
                if (!leftHeld) EndGesture();
                break;
            case Gesture.Pull:
                // Open shoes can expose the existing fabric interaction.
                // Only a stationary tap switches shoes. Drags still pull fabric.
                if ((pixel-down).sqrMagnitude > OrbitThreshold*OrbitThreshold) footwearTap=false;
                if (IsDefaultActor) fabric.Drag(pixel, leftHeld);
                else alternate.Drag(pixel, leftHeld);
                if (!leftHeld)
                {
                    if (footwearTap && !ui) fabric.ToggleFootwear();
                    EndGesture();
                }
                break;
            case Gesture.Pan:
                navigation.Pan(previous, pixel);
                if (!middleHeld)
                    EndGesture();
                break;
            case Gesture.TurnActor:
            case Gesture.OrbitCamera:
                // Consume the click tolerance once, then follow even small reversals.
                if (!rotating)
                {
                    Vector2 orbitTravel = pixel - down;
                    if (orbitTravel.sqrMagnitude > OrbitThreshold * OrbitThreshold)
                    {
                        rotating = true;
                        clickTime = -1;
                        delta = orbitTravel - orbitTravel.normalized * OrbitThreshold;
                    }
                }
                bool orbit = gesture == Gesture.OrbitCamera;
                bool pressed = (orbit ? rightHeld : leftHeld);
                if (rotating)
                {
                    if (orbit && delta.sqrMagnitude > 0)
                        navigation.Orbit(delta);
                    else if (!orbit && (pressed || delta.x != 0))
                        navigation.TurnActor(delta.x, dt);
                }
                if (!pressed)
                {
                    if (!orbit && footwearTap && !rotating && !ui)
                        fabric.ToggleFootwear();
                    else if (empty && !rotating && !ui)
                    {
                        // A dismissing tap must not count toward a double-click reset.
                        if (fabric.CloseOpenPanel())
                            clickTime = -1;
                        else if (Time.unscaledTime - clickTime < .33f && (pixel - lastClick).sqrMagnitude < 100)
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
    }

    internal void ReceiveWallpaperPointer(int type,Vector2 pixel,int value)
    {
        if (!wallpaper || wallpaper.Interactive || wallpaper.Paused || fabric == null || switching)
            return;
        if (type == WallpaperPointerInput.Cancel)
        {
            ResetWallpaperPointer();
            return;
        }
        if (type == WallpaperPointerInput.Leave)
        {
            desktopHover=false;
            return;
        }
        desktopPixel=pixel;
        desktopHover=true;
        if(type==WallpaperPointerInput.Move) return;
        bool leftDown=false,rightDown=false,middleDown=false;
        if(type==WallpaperPointerInput.Wheel)
        {
            if (gesture == Gesture.None) navigation.QueueWheelZoom(value);
            return;
        }
        if(type==WallpaperPointerInput.Down)
        {
            navigation.StopWheelZoom();
            desktopButtons|=value;
            leftDown=(value&1)!=0;
            rightDown=(value&2)!=0;
            middleDown=(value&4)!=0;
            navigation.StopTurn();
            fabric.UnlockAudio();
        }
        else if(type==WallpaperPointerInput.Up) desktopButtons&=~value;
        ProcessPointer(pixel,false,leftDown,rightDown,middleDown,
            (desktopButtons&1)!=0,(desktopButtons&2)!=0,(desktopButtons&4)!=0,
            null,Time.unscaledDeltaTime,false);
    }

    internal void ResetWallpaperPointer()
    {
        navigation?.StopWheelZoom();
        if(desktopButtons!=0||desktopHover||gesture!=Gesture.None||navigation?.Coasting==true)
            CancelPointer();
        desktopButtons=0;
        desktopHover=false;
    }

    public void UndoTear()
    {
        EndGesture();
        clickTime = -1;
        if (exhibit) return;
        if (IsDefaultActor) fabric?.Undo(); else alternate.UndoHem();
    }

    public void Repair()
    {
        EndGesture();
        clickTime = -1;
        if (exhibit) return;
        if (IsDefaultActor) fabric?.Repair(); else alternate.ResetFabric();
    }

    void EndGesture(bool coast = false)
    {
        if (gesture == Gesture.Pull && alternate)
            alternate.Stockings?.TakeDetachedHem()?.Drop(Vector3.zero);
        pickup?.Drop(Vector3.zero);
        pickup = null;
        if (!coast)
            navigation?.StopTurn();
        gesture = Gesture.None;
        footwearTap = false;
        dragMouse = null;
    }

    public void CancelPointer()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        cursor.Reset();
#endif
        navigation?.StopWheelZoom();
        EndGesture();
        clickTime = -1;
        if (IsDefaultActor) fabric?.Cancel();
        else if (alternate) alternate.CancelGrip();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && (!wallpaper || wallpaper.Interactive))
            CancelPointer();
    }

    internal void SetWallpaperPresentation(bool interactive) => fabric?.SetWallpaperPresentation(interactive);

    internal WallpaperSnapshot CaptureWallpaperSnapshot()
    {
        var state = new WallpaperSnapshot
        {
            character = currentCharacter,
            style = exhibit ? -1 : IsDefaultActor ? fabric.StyleIndex : alternate.StyleIndex,
            gloss = exhibit ? 0 : IsDefaultActor ? fabric.wardrobe.Gloss : alternate.Gloss,
            cameraPosition = transform.position,
            cameraRotation = transform.rotation,
            actorRotation = actor.localRotation,
            focus = navigation.Focus,
            idle = exhibit ? exhibit.Playing : IsDefaultActor ? !character.ShowingTPose : alternate.Idle
        };
        fabric.CaptureWallpaperControls(state);
        return state;
    }

    internal void RestoreWallpaperSnapshot(WallpaperSnapshot state)
    {
        if (state == null) return;
        if (exhibit) exhibit.SetPlaying(state.idle);
        else if (IsDefaultActor)
        {
            fabric.SelectStyle(Mathf.Clamp(state.style,-1,fabric.wardrobe.styles.Length-1));
            if (fabric.StyleIndex >= 0) fabric.wardrobe.SetGloss(Mathf.Clamp01(state.gloss));
            if (character.ShowingTPose == state.idle) fabric.ToggleTPose();
        }
        else
        {
            alternate.SelectStyle(Mathf.Clamp(state.style,-1,alternate.Styles.Length-1));
            alternate.SetGloss(Mathf.Clamp01(state.gloss));
            if (alternate.Idle != state.idle) alternate.ToggleIdle();
        }
        if (Finite(state.cameraPosition) && Finite(state.focus) &&
            ValidRotation(state.cameraRotation) && ValidRotation(state.actorRotation) &&
            state.cameraPosition.sqrMagnitude < 1000 && state.focus.sqrMagnitude < 1000 &&
            Vector3.Distance(state.cameraPosition,state.focus) > .1f)
        {
            transform.SetPositionAndRotation(state.cameraPosition,state.cameraRotation);
            navigation.Focus = state.focus;
            actor.localRotation = state.actorRotation;
        }
        fabric.RestoreWallpaperControls(state);
    }

    static bool Finite(Vector3 v) => !float.IsNaN(v.sqrMagnitude) && !float.IsInfinity(v.sqrMagnitude);
    static bool ValidRotation(Quaternion q)
    {
        float length = q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w;
        return length > .95f && length < 1.05f;
    }

    void OnDisable()
    {
        gaze.Restore();
        gaze = default;
        CancelPointer();
    }
    void OnDestroy()
    {
        fabric?.Dispose();
        foreach (var entry in wardrobes.Values) if (entry) Destroy(entry.gameObject);
        if (alternate && !alternate.stockingData) Destroy(alternate.gameObject);
    }
}
