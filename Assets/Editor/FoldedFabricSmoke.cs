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

// -batchmode -executeMethod FoldedFabricSmoke.Run (no -quit).
// FOLDED_VERSION=base records the unfixed state. FOLDED_ACTOR limits the run to one roster ID.
[InitializeOnLoad]
public static class FoldedFabricSmoke
{
    const string Key = "Silk.FoldedFabricSmoke";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const int Size = 640;
    static double deadline;
    static IEnumerator frames;
    static string failure;

    static FoldedFabricSmoke()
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
        deadline = EditorApplication.timeSinceStartup + 300;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= Observe;
        Application.logMessageReceived += Observe;
    }

    static void Observe(string message, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            failure = message + "\n" + trace;
    }

    static void Tick()
    {
        int result = 0;
        try
        {
            if (failure != null) throw new Exception(failure);
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Folded fabric");
            if (!Application.isPlaying || Time.frameCount < 10) return;
            frames ??= Visit();
            if (frames.MoveNext()) return;
            if (failure != null) throw new Exception(failure);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            result = 1;
        }
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        SessionState.EraseBool(Key);
        EditorApplication.Exit(result);
    }

    static object Property(object owner, string key) => owner.GetType().GetProperty(key, Flags).GetValue(owner);
    static object Call(object owner, string key, params object[] args) =>
        owner.GetType().GetMethod(key, Flags).Invoke(owner, args);

    static IEnumerator Visit()
    {
        string version = Environment.GetEnvironmentVariable("FOLDED_VERSION") ?? "after";
        if (string.IsNullOrWhiteSpace(version) || version != Path.GetFileName(version) || version == "." || version == "..")
            throw new ArgumentException("Invalid FOLDED_VERSION");
        string output = Path.Combine("Logs", "Folded", version);
        Directory.CreateDirectory(output);
        string filter = Environment.GetEnvironmentVariable("FOLDED_ACTOR");
        Time.captureFramerate = 60;
        var controller = Object.FindObjectOfType<CameraController>();
        var roster = GameObject.Find("CharacterRoster").transform;
        int count = 0;
        foreach (var id in new[] { "Keqing", "YaeMiko", "Raiden", "Furina", "Katixiya", "Fleurdelys" })
        {
            if (!string.IsNullOrEmpty(filter) && id != filter) continue;
            Debug.Log("[Folded] Enter " + id);
            Camera camera;
            Light sun;
            StockingInteraction interaction;
            Action<int> select;
            if (id == "Katixiya" || id == "Fleurdelys")
            {
                var worldType = typeof(CameraController).Assembly.GetType("ViewerWorld", true);
                var world = Object.FindObjectOfType(worldType, true);
                Call(world, "Select", id == "Katixiya" ? 0 : 1);
                WuwaCamera rig;
                do
                {
                    yield return null;
                    rig = (WuwaCamera)worldType.GetField("rig", Flags).GetValue(world);
                } while (!rig || rig.actor.name != id);
                var outfit = Property(world, "Outfit");
                camera = rig.GetComponent<Camera>();
                sun = rig.sun;
                interaction = (StockingInteraction)Property(outfit, "Interaction");
                select = i => Call(outfit, "Select", i);
                var animation = rig.actor.GetComponent<Animation>();
                animation["Loop"].speed = 0;
                animation["Loop"].normalizedTime = .21f;
                animation.Sample();
                Call(Property(outfit, "Footwear"), "SetRemoved", 3);
                for (int k = 0; k < 120; k++)
                {
                    Call(outfit, "Update");
                    Call(outfit, "LateUpdate");
                    rig.tide.AlignToWater(rig.actor.transform, Time.time);
                    Call(outfit, "Solve", 1f / 60, Vector2.zero);
                }
            }
            else
            {
                StarRailWardrobeActor actor = null;
                if (id != "Keqing")
                {
                    roster.Find(id).GetComponent<Button>().onClick.Invoke();
                    do
                    {
                        yield return null;
                        actor = Object.FindObjectOfType<StarRailWardrobeActor>();
                    } while (!actor || actor.characterId != id || actor.Stockings == null);
                }
                camera = controller.GetComponent<Camera>();
                sun = Object.FindObjectOfType<UIEvents>(true).directionalLight;
                interaction = actor ? actor.Stockings : (StockingInteraction)typeof(CameraController).GetField("fabric", Flags).GetValue(controller);
                select = actor ? (Action<int>)actor.SelectStyle : interaction.SelectStyle;
                FootwearSmoke.BindFootwear(controller, actor)(true);
                // CameraController advances footwear with unscaled time. Use the same fixed
                // steps as FootwearSmoke so batch-mode render speed cannot shorten the slide.
                var shoes = typeof(StockingInteraction).GetField("Footwear", Flags).GetValue(interaction);
                for (int k = 0; k < 189; k++)
                {
                    if (actor) actor.Tick(1f / 60);
                    else
                    {
                        interaction.body.BeforeAnimation();
                        Call(shoes, "Tick", 1f / 60, true);
                    }
                    Call(interaction, "TickStockings", 1f / 60, 1f / 60);
                }
            }
            if (!(bool)Call(interaction.wardrobe, "CanSlipOff", 1f))
                throw new InvalidDataException("Right shoe blocked removal on " + id);
            Shoot(output, id, camera, sun, interaction, select, version == "base");
            count++;
            yield return null;
        }
        if (count == 0) throw new ArgumentException("Unknown FOLDED_ACTOR " + filter);
        Debug.Log($"[Folded] PASS actors={count} version={version}");
    }

    static void Shoot(string output, string id, Camera camera, Light sun, StockingInteraction interaction,
        Action<int> select, bool baseline)
    {
        var wardrobe = interaction.wardrobe;
        var folded = Property(interaction, "Folded");
        var original = new Pose(camera.transform.position, camera.transform.rotation);
        var originalSun = sun.transform.rotation;
        float aspect = camera.aspect, fov = camera.fieldOfView;
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        var resolved = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 1);
        var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        try
        {
            camera.aspect = 1;
            camera.fieldOfView = 16;
            camera.targetTexture = target;
            var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            sun.transform.rotation = Quaternion.AngleAxis(-42, Vector3.up) * Quaternion.LookRotation(forward - .85f * Vector3.up);
            MeshRenderer Draw() => (MeshRenderer)Call(folded, "Renderer", 1);
            void Aim(Vector3 center, float span, float pitch)
            {
                var axis = (forward - Vector3.up * pitch).normalized;
                camera.transform.SetPositionAndRotation(center - axis * (.5f * span / Mathf.Tan(8 * Mathf.Deg2Rad)),
                    Quaternion.LookRotation(axis));
            }
            Color32[] Shot(string key, bool compare = true)
            {
                camera.Render();
                Graphics.Blit(target, resolved);
                RenderTexture.active = resolved;
                image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                if (key != null) File.WriteAllBytes(Path.Combine(output, id + "-" + key + ".png"), image.EncodeToPNG());
                return compare ? image.GetPixels32() : null;
            }
            int black = Array.FindIndex(wardrobe.styles, s => s.title == "经典黑丝");
            if (black < 0) throw new InvalidDataException("Missing classic black");
            object pose = null;
            var center = Vector3.zero;
            Color32[] plain = null, empty = null;
            for (int j = 0; j < wardrobe.styles.Length; j++)
            {
                int index = (black + j) % wardrobe.styles.Length;
                string name = index.ToString("00");
                select(index);
                var previousDraw = Draw();
                if (wardrobe.Index != index || previousDraw && previousDraw.enabled)
                    throw new InvalidDataException($"Stale stocking on {id} {name}");
                Call(wardrobe, "RemoveStocking", 1f);
                Call(interaction, "SyncHem");
                var draw = Draw();
                if (!draw) throw new InvalidDataException("Missing detached renderer on " + id);
                bool representative = index == black || wardrobe.Current.pattern == KnitPattern.Net;
                if (representative)
                {
                    // Use the same handoff and fixed-step physics as a cuff that has cleared the toe.
                    var cloth = Call(folded, "Detach", 1, null);
                    Call(cloth, "Move", new Vector3(.36f, .31f, .08f));
                    for (int k = 0; k < 54; k++) Call(folded, "Tick", 1f / 60, 0f);
                    if (!(bool)Property(cloth, "Held")) throw new InvalidDataException("Lost held fold");
                    Aim(draw.bounds.center, .35f, .28f);
                    camera.Render();
                    Shot(name + "-held", false);
                    Call(cloth, "LetGo", Vector3.zero);
                    for (int k = 0; k < 95; k++) Call(folded, "Tick", 1f / 60, 0f);
                    if (!(bool)Property(cloth, "Landed")) throw new InvalidDataException("No ground contact");
                    if (index == black)
                    {
                        pose = Call(folded, "Save");
                        center = draw.bounds.center;
                    }
                }
                // Replay the first real landing for every style. Do not compare different tosses.
                Call(folded, "Restore", pose);
                CheckMaterial(draw, wardrobe);
                if (representative)
                {
                    Aim(Vector3.Lerp(draw.transform.parent.position, center, .45f) + Vector3.up * .11f, .98f, .72f);
                    Shot(name + "-stage", false);
                }
                Aim(center, .245f, 2.6f);
                if (index == black)
                {
                    draw.enabled = false;
                    camera.Render();
                    empty = Shot(null);
                    draw.enabled = true;
                }
                var pixels = Shot(name);
                if (index == black) plain = pixels;
                int visible = Difference(pixels, empty), changed = Difference(pixels, plain);
                Debug.Log($"[Folded] {id} {name} {wardrobe.Current.title} visible={visible} vsBlack={changed}");
                if (visible < 1024 || (!baseline && index != black && changed < 256))
                    throw new InvalidDataException($"No visible fabric response on {id} {name}");
            }
            select(black);
            var restored = Draw();
            bool resumed = restored && restored.enabled && Vector3.Distance(restored.bounds.center, center) < .002f;
            Debug.Log($"[Folded] {id} restored={resumed} styles={wardrobe.styles.Length} center={center:F4}");
            if (!baseline && !resumed) throw new InvalidDataException("Lost fold while switching " + id);
            if (resumed)
            {
                CheckMaterial(restored, wardrobe);
                float gloss = wardrobe.Gloss;
                wardrobe.SetGloss(0);
                CheckMaterial(restored, wardrobe);
                var matte = Shot(null);
                wardrobe.SetGloss(1);
                CheckMaterial(restored, wardrobe);
                int specular = Difference(matte, Shot(null));
                Debug.Log($"[Folded] {id} gloss response={specular}");
                if (specular < 256) throw new InvalidDataException("Missing fold highlights on " + id);
                wardrobe.SetGloss(gloss);
                CheckMaterial(restored, wardrobe);
            }
        }
        finally
        {
            camera.targetTexture = previous;
            camera.aspect = aspect;
            camera.fieldOfView = fov;
            camera.transform.SetPositionAndRotation(original.position, original.rotation);
            sun.transform.rotation = originalSun;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(resolved);
            Object.Destroy(image);
        }
    }

    static void CheckMaterial(MeshRenderer draw, Wardrobe wardrobe)
    {
        var style = wardrobe.Current;
        var block = new MaterialPropertyBlock();
        draw.GetPropertyBlock(block);
        if (!draw.enabled || !draw.sharedMaterial.shader.isSupported || ShaderUtil.ShaderHasError(draw.sharedMaterial.shader) ||
            block.GetTexture("_FiberTile") != Resources.Load<Texture2D>("Stockings/Fiber") ||
            block.GetTexture("_HosePattern") != (style.weave ? style.weave : Texture2D.whiteTexture) ||
            block.GetVector("_Hose") != new Vector4((int)style.pattern, style.density, wardrobe.Gloss, style.roughness) ||
            block.GetVector("_HoseDye") != (Vector4)style.dye.linear || block.GetVector("_HoseTrim") != (Vector4)style.trim.linear ||
            block.GetFloat("_HoseTop") != style.Top || block.GetFloat("_HoseDesign") != (int)style.thighHighDesign)
            throw new InvalidDataException("Detached fabric differs from wardrobe: " + style.title);
    }

    static int Difference(Color32[] a, Color32[] b)
    {
        int count = 0;
        for (int y = Size / 4; y < 3 * Size / 4; y++)
        for (int x = Size / 4; x < 3 * Size / 4; x++)
        {
            int i = y * Size + x;
            if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 6) ++count;
        }
        return count;
    }
}
