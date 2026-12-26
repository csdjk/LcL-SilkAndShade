using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using WuwaURP;

// Keep the original controller, wardrobe and generated actor instances alive.
// Only the overlay and its EventSystem are shared across the two stages.
[DefaultExecutionOrder(100)]
internal sealed partial class ViewerWorld : MonoBehaviour
{
    internal readonly struct Entry
    {
        public readonly string id, label, latin, scene;
        public Entry(string id, string label, string latin, string scene)
        {
            this.id = id;
            this.label = label;
            this.latin = latin;
            this.scene = scene;
        }
    }

    static readonly Entry[] PublicActors = {
        new Entry("Katixiya", "卡提希娅", "C A R T E T H Y I A", "KatixiyaTide")
    };
#if UNITY_EDITOR
    // Keep both stages available to the batch-mode wardrobe regression tests.
    static readonly Entry[] TestActors = {
        PublicActors[0],
        new Entry("Fleurdelys", "芙露德莉斯", "F L E U R D E L Y S", "FleurdelysTide")
    };
    internal static Entry[] Catalog => Application.isBatchMode ? TestActors : PublicActors;
#else
    internal static Entry[] Catalog => PublicActors;
#endif

    readonly List<GameObject> suspended = new List<GameObject>();
    WardrobePanel panel;
    CameraController home;
    WuwaCamera rig;
    AnimationState loop;
    Camera eye;
    Material sky, water;
    Transform backdrop;
    Quaternion facing, key, framing;
    Vector3 origin;
    Vector4 rim;
    float keyPower, exposure, reflection, frameAspect;
    bool atHome;
    ViewerNavigation navigation;
    HeadGaze gaze;
    struct ActorState
    {
        internal Wardrobe.Memory wardrobe;
        internal bool worn, paused;
        internal TideFootwear.Memory shoes;
        internal YaeLooseCloth.Fold[][] folds;
        internal float time;
    }
    readonly ActorState[] settings = new ActorState[Catalog.Length];
    bool busy;
    int selected;
    StockingInteraction homeInteraction;
#if UNITY_WEBGL && !UNITY_EDITOR
    ViewerCursor cursor;
#endif
    internal TideOutfit Outfit { get; private set; }

    internal bool Active => rig != null;
    internal bool Paused => Active && loop.speed == 0;
    internal void Bind(WardrobePanel owner, CameraController controller, StockingInteraction interaction)
    {
        panel = owner;
        home = controller;
        homeInteraction = interaction;
#if UNITY_WEBGL && !UNITY_EDITOR
        cursor = new ViewerCursor(pixel => Outfit.CanGrab(pixel));
#endif
    }

    internal void EnterTide()
    {
        if (!Active) Select(selected);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    void Start()
    {
        int fragment = Application.absoluteURL.IndexOf('#');
        if (fragment < 0) return;
        string id = Application.absoluteURL.Substring(fragment + 1);
        for (int i = 0; i < Catalog.Length; i++)
            if (Catalog[i].id == id) Select(i);
    }
#endif

    internal void Select(int index)
    {
        if (index >= Catalog.Length || busy || home.WallpaperSwitching) return;
        if (Active ? selected == index : index < 0) return;
        StartCoroutine(Switch(index));
    }

    IEnumerator Switch(int index)
    {
        if (Active) CancelPointer();
        else home.CancelPointer();
        busy = true;
        panel.WorldLoading(true);
        try
        {
            if (index < 0)
            {
                if (!Active) yield break;
                var old = rig.gameObject.scene;
                SceneManager.SetActiveScene(home.gameObject.scene);
                ReleaseStage();
                foreach (var root in suspended) if (root) root.SetActive(true);
                suspended.Clear();
                home.GetComponent<Camera>().enabled = true;
                home.enabled = true;
                panel.ShowWorld(null, home.GetComponent<Camera>());
                yield return SceneManager.UnloadSceneAsync(old);
                yield break;
            }
            var entry = Catalog[index];
            if (!Application.CanStreamedLevelBeLoaded(entry.scene))
            {
                Debug.LogError("Missing viewer scene: " + entry.scene);
                panel.WorldFailed();
                yield break;
            }
            yield return SceneManager.LoadSceneAsync(entry.scene, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName(entry.scene);
            WuwaCamera next = null;
            MeshRenderer nebula = null;
            if (scene.isLoaded)
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.TryGetComponent<WuwaCamera>(out var camera)) next = camera;
                    if (root.name == "Star Tide") nebula = root.GetComponent<MeshRenderer>();
                }
            }
            var animation = next && next.actor ? next.actor.GetComponent<Animation>() : null;
            if (!next || !next.sun || !next.tide || !nebula || !animation || animation["Loop"] == null)
            {
                Debug.LogError("Incomplete viewer scene: " + entry.scene);
                panel.WorldFailed();
                if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
                yield break;
            }

            var saved = settings[index];
            TideOutfit outfit = null;
            try
            {
                outfit = next.actor.gameObject.AddComponent<TideOutfit>();
                outfit.Bind(next.actor, next.GetComponent<Camera>(), homeInteraction.audio);
                outfit.RestoreWardrobe(saved.wardrobe, saved.worn);
                if (saved.wardrobe != null)
                {
                    animation["Loop"].time = saved.time;
                    animation["Loop"].speed = saved.paused ? 0 : 1;
                    animation.Sample();
                    outfit.Footwear?.Restore(saved.shoes);
                    outfit.Stockings.Restore(saved.folds);
                }
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                panel.WorldFailed();
                SceneManager.UnloadSceneAsync(scene);
                yield break;
            }

            if (Active)
            {
                var old = rig.gameObject.scene;
                ReleaseStage();
                SceneManager.UnloadSceneAsync(old);
            }
            else
            {
                var events = EventSystem.current.transform.root.gameObject;
                // Keep the GameObject alive so a WebGL mip download can finish.
                home.enabled = false;
                home.GetComponent<Camera>().enabled = false;
                foreach (var root in home.gameObject.scene.GetRootGameObjects())
                {
                    if (!root.activeSelf || root == gameObject || root == events || root == home.gameObject) continue;
                    suspended.Add(root);
                    root.SetActive(false);
                }
            }
            SceneManager.SetActiveScene(scene);
            selected = index;
            rig = next;
            Outfit = outfit;
            eye = rig.GetComponent<Camera>();
            loop = animation["Loop"];
            facing = rig.actor.transform.rotation;
            origin = eye.transform.position;
            framing = eye.transform.rotation * Quaternion.Euler(index == 0 ? -1.35f : -1.65f, 0, 0);
            navigation = new ViewerNavigation(eye, Outfit.Pick, .72f, 9.6f, rig.tide.transform.position.y + .11f);
            // The original backdrop is a screen-space nebula on a fixed quad.
            // Keep it behind the water and actor even when orbiting the stage.
            backdrop = nebula.transform;
            backdrop.SetParent(eye.transform, false);
            backdrop.localRotation = Quaternion.identity;
            backdrop.localPosition = Vector3.forward * (eye.farClipPlane * .9f);
            FrameStage();
            key = rig.sun.transform.rotation;
            keyPower = rig.sun.intensity;
            exposure = rig.exposure;
            rim = rig.rim;
            sky = nebula.material;
            water = rig.tide.GetComponent<MeshRenderer>().material;
            reflection = water.GetFloat("_MirrorGain");
            panel.ShowWorld(entry, eye);
        }
        finally
        {
            panel.WorldLoading(false);
            busy = false;
        }
    }

    void ReleaseStage()
    {
        if (!Active) return;
        gaze.Restore();
        gaze = default;
        settings[selected] = new ActorState {
            folds = Outfit.Stockings.Save(),
            wardrobe = new Wardrobe.Memory(Outfit.Interaction.wardrobe),
            shoes = Outfit.Footwear != null ? new TideFootwear.Memory(Outfit.Footwear) : default,
            worn = Outfit.Index >= 0, paused = Paused, time = loop.time
        };
        Outfit.ResetMotion();
        foreach (var root in rig.gameObject.scene.GetRootGameObjects())
            if (root) root.SetActive(false);
        Destroy(sky);
        Destroy(water);
        rig = null;
        Outfit = null;
        loop = null;
        navigation = null;
        eye = null;
    }

    internal void ToggleIdle()
    {
        gaze.Restore();
        gaze = default;
        loop.speed = Paused ? 1 : 0;
    }

    internal void ResetView()
    {
        CancelPointer();
        rig.actor.transform.rotation = facing;
        FrameStage();
    }

    void FrameStage()
    {
        Vector3 center = rig.tide.transform.position + Vector3.up * (selected == 0 ? .78f : .92f);
        float depth = Vector3.Dot(center - origin, framing * Vector3.forward);
        float retreat = eye.aspect < 1 ? Mathf.Clamp(.61f / eye.aspect - 1, .09f, .36f) : .035f;
        navigation.Reset(rig.actor.transform, origin - framing * Vector3.forward * (depth * retreat), framing, center);
        atHome = true;
        FitSky();
    }

    void FitSky()
    {
        frameAspect = eye.aspect;
        float height = 2.05f * backdrop.localPosition.z * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad);
        backdrop.localScale = new Vector3(height * frameAspect, height, 1);
    }

    internal void SetLight(float yaw, float power, float brightness, float edge, bool outline)
    {
        rig.sun.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * key;
        rig.sun.intensity = power * keyPower;
        rig.exposure = brightness * exposure;
        rig.outline = outline;
        rig.rim = new Vector4(rim.x * edge, rim.y * edge, rim.z * edge, rim.w);
    }

    internal void SetSky(Color zenith, Color horizon, Color glow, float clouds, float stars, float mist, float mirror)
    {
        sky.SetVector("_TideZenith", zenith);
        sky.SetVector("_TideHorizon", horizon);
        sky.SetVector("_TideGlow", glow);
        sky.SetFloat("_NebulaGain", clouds);
        sky.SetFloat("_StarGain", stars);
        sky.SetFloat("_MistGain", mist);
        water.SetVector("_TideHorizon", horizon);
        rig.tide.ReflectionEnabled = mirror > 0;
        water.SetFloat("_MirrorGain", Mathf.Clamp01(mirror * reflection));
    }

    internal void ToggleFootwear()
    {
        if (Outfit.ToggleFootwear()) panel.Refresh();
    }
}
