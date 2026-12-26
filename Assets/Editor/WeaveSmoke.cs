using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WuwaURP;
using Object = UnityEngine.Object;

// Run with WEAVE_VERSION=before or after, -executeMethod WeaveSmoke.Run and no -quit.
[InitializeOnLoad]
public static class WeaveSmoke
{
    const string Key = "Silk.WeaveSmoke";
    const int Width = 768, Height = 960;
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static IEnumerator frames;
    static double deadline;
    static string error;

    static WeaveSmoke()
    {
        if (SessionState.GetBool(Key, false)) Listen();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key, true);
        Listen();
        EditorApplication.EnterPlaymode();
    }

    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= Observe;
        Application.logMessageReceived += Observe;
    }

    static void Observe(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            error = message + "\n" + stack;
    }

    static void Tick()
    {
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Weave smoke");
            if (!Application.isPlaying || Time.frameCount < 10) return;
            frames ??= Visit();
            if (frames.MoveNext()) return;
            if (error != null) throw new Exception(error);
            Debug.Log("[WeaveSmoke] PASS 3 actors, 2 styles, 33 frames");
            Finish(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            Finish(1);
        }
    }

    static void Finish(int status)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        SessionState.EraseBool(Key);
        EditorApplication.Exit(status);
    }

    static IEnumerator Visit()
    {
        string version = Environment.GetEnvironmentVariable("WEAVE_VERSION");
        if (string.IsNullOrEmpty(version) || version != Path.GetFileName(version) || version == ".." || version == ".")
            throw new ArgumentException("Set WEAVE_VERSION to a capture directory name");
        string output = Path.Combine("Logs", "Weave", version);
        Directory.CreateDirectory(output);
        Time.captureFramerate = 60;
        var controller = Object.FindObjectOfType<CameraController>();
        GameObject.Find("CharacterRoster").transform.Find("YaeMiko").GetComponent<Button>().onClick.Invoke();
        StarRailWardrobeActor yae;
        do
        {
            yield return null;
            yae = Object.FindObjectOfType<StarRailWardrobeActor>();
        } while (!yae || yae.characterId != "YaeMiko" || yae.Stockings == null);
        if (yae.Idle) yae.ToggleIdle();
        yield return null;
        var bones = yae.fabricRenderers[0].bones;
        Transform Ankle(string side) => Array.Find(bones, t => t && t.name == "Bip001 " + side + " Foot");
        Shoot(output, "yae", controller.GetComponent<Camera>(), Object.FindObjectOfType<UIEvents>(true).directionalLight,
            Ankle("L"), Ankle("R"), yae.Stockings.wardrobe, yae.SelectStyle);

        // Exercise the real additive switch to obtain the active light rig,
        // renderer and wardrobe. Use the same entry points as the roster.
        var worldType = typeof(CameraController).Assembly.GetType("ViewerWorld", true);
        var world = Object.FindObjectOfType(worldType, true);
        var select = worldType.GetMethod("Select", Flags);
        var rigField = worldType.GetField("rig", Flags);
        string[] names = { "Katixiya", "Fleurdelys" };
        for (int i = 0; i < names.Length; ++i)
        {
            select.Invoke(world, new object[] { i });
            WuwaCamera rig;
            do
            {
                yield return null;
                rig = (WuwaCamera)rigField.GetValue(world);
            } while (!rig || rig.actor.name != names[i]);
            var outfit = worldType.GetProperty("Outfit", Flags).GetValue(world);
            var type = outfit.GetType();
            var interaction = (StockingInteraction)type.GetProperty("Interaction", Flags).GetValue(outfit);
            Debug.Log($"[WeaveSmoke] {names[i]} initial={type.GetProperty("Index", Flags).GetValue(outfit)}");
            var animation = rig.actor.GetComponent<Animation>();
            animation["Loop"].speed = 0;
            animation["Loop"].normalizedTime = .21f;
            animation.Sample();
            int settle = Time.frameCount + 6;
            while (Time.frameCount < settle) yield return null;
            Shoot(output, names[i].ToLowerInvariant(), rig.GetComponent<Camera>(), rig.sun,
                rig.tide.leftFoot, rig.tide.rightFoot, interaction.wardrobe,
                style => type.GetMethod("Select", Flags).Invoke(outfit, new object[] { style }));
        }
    }

    static void Shoot(string output, string id, Camera camera, Light sun, Transform left, Transform right,
        Wardrobe wardrobe, Action<int> select)
    {
        var pose = new Pose(camera.transform.position, camera.transform.rotation);
        var originalKey = sun.transform.rotation;
        float aspect = camera.aspect, fov = camera.fieldOfView;
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        var resolved = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 1);
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            // Lock scale to shin length, and aim at the nearer calf in crossed poses.
            Vector3 Calf(Transform foot) => Vector3.Lerp(foot.parent.position, foot.position, .34f);
            var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            var ankle = Vector3.Dot(Calf(left) - Calf(right), forward) < 0 ? left : right;
            float unit = Vector3.Distance(ankle.position, ankle.parent.position);
            var center = (Calf(left) + Calf(right)) * .5f;
            var detail = Calf(ankle);
            camera.aspect = (float)Width / Height;
            camera.fieldOfView = 16;
            camera.targetTexture = target;
            camera.transform.rotation = Quaternion.LookRotation(forward);
            Debug.Log($"[WeaveSmoke] {id} length={unit:F5} calf={detail:F5} forward={forward:F5}");
            Color32[] Shot(string name, Vector3 focus, float span, float yaw)
            {
                // Narrow the field of view instead of clipping through Yae's
                // shin with the viewer's near plane at the closest setting.
                camera.fieldOfView = span < .2f ? 6 : 16;
                float distance = unit * span * .5f / Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
                camera.transform.position = focus - forward * distance;
                sun.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.LookRotation(forward - .35f * Vector3.up);
                // The first render after an additive switch populates the reflection.
                if (name == "black-far") camera.Render();
                camera.Render();
                Graphics.Blit(target, resolved);
                RenderTexture.active = resolved;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                File.WriteAllBytes(Path.Combine(output, id + "-" + name + ".png"), image.EncodeToPNG());
                return image.GetPixels32();
            }
            Color32[] plain = null;
            foreach (bool net in new[] { false, true })
            {
                int index = Array.FindIndex(wardrobe.styles, s => s.title == (net ? "细网丝袜" : "经典黑丝"));
                if (index < 0) throw new InvalidDataException("Missing weave preset");
                select(index);
                if (wardrobe.Index != index) throw new InvalidDataException("Style change failed on " + id);
                string prefix = net ? "net-" : "black-";
                Shot(prefix + "far", center + Vector3.up * unit * .52f, 3.15f, -30);
                Shot(prefix + "mid", center + Vector3.up * unit * .16f, 1.35f, -30);
                var a = Shot(prefix + "near-left", detail, .35f, -52);
                var b = Shot(prefix + "near-right", detail, .35f, 52);
                CheckChange(id + " " + prefix + "light", a, b);
                if (net)
                {
                    var closeLeft = Shot("net-macro-left", detail, .135f, -52);
                    var closeRight = Shot("net-macro-right", detail, .135f, 52);
                    CheckChange(id + " crossing light", closeLeft, closeRight);
                    // Hold every material input (including the crossing shadow)
                    // constant except the two signed normal channels.
                    var preset = wardrobe.Current;
                    var map = preset.weave;
                    var flat = Object.Instantiate(map);
                    try
                    {
                        var pixels = flat.GetPixels32();
                        for (int i = 0; i < pixels.Length; ++i)
                            pixels[i].g = pixels[i].b = 128;
                        flat.SetPixels32(pixels);
                        flat.Apply();
                        preset.weave = flat;
                        wardrobe.SetGloss(wardrobe.Gloss);
                        var control = Shot("net-flat-right", detail, .135f, 52);
                        CheckChange(id + " strand normals", closeRight, control);
                    }
                    finally
                    {
                        preset.weave = map;
                        wardrobe.SetGloss(wardrobe.Gloss);
                        Object.Destroy(flat);
                    }
                }
                if (net) CheckChange(id + " style", plain, a);
                else plain = a;
            }
        }
        finally
        {
            camera.targetTexture = previous;
            camera.fieldOfView = fov;
            camera.aspect = aspect;
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            sun.transform.rotation = originalKey;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(resolved);
            Object.Destroy(image);
        }
    }

    static void CheckChange(string title, Color32[] a, Color32[] b)
    {
        // Restrict to the calf. A changing backdrop or reflection must not pass this test.
        int changed = 0;
        for (int y = Height / 3; y < 2 * Height / 3; ++y)
        for (int x = Width / 3; x < 2 * Width / 3; ++x)
        {
            int i = y * Width + x;
            if (Math.Abs(a[i].r-b[i].r) + Math.Abs(a[i].g-b[i].g) + Math.Abs(a[i].b-b[i].b) > 6) ++changed;
        }
        Debug.Log($"[WeaveSmoke] {title} changed={changed}");
        if (changed < 256) throw new InvalidDataException("No visible fabric response on " + title);
    }
}
