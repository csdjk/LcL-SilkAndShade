using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WuwaURP;
using WuwaURP.Editor;

[InitializeOnLoad]
public static partial class TideInteractionSmoke
{
    const string Key = "Silk.TideInteraction.Check";
    const string SceneKey = "Silk.TideInteraction.Scene";
    static readonly string Output = Environment.GetEnvironmentVariable("TIDE_SMOKE_OUTPUT") ?? "Logs/TideInteraction/";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static double deadline;
    static string error;
    static bool done;
    static string scene = "Assets/WuwaURP/KatixiyaTide.unity";

    static TideInteractionSmoke()
    {
        if (SessionState.GetBool(Key, false)) Listen();
    }

    public static void Run() => Start("Assets/WuwaURP/KatixiyaTide.unity");
    public static void RunFleurdelys() => Start("Assets/WuwaURP/FleurdelysTide.unity");

    static void Start(string path)
    {
        scene = path;
        SessionState.SetString(SceneKey, path);
        EditorSceneManager.OpenScene(path);
        SessionState.SetBool(Key, true);
        done = false;
        error = null;
        Listen();
        EditorApplication.EnterPlaymode();
    }

    static void Listen()
    {
        scene = SessionState.GetString(SceneKey, scene);
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= Observe;
        Application.logMessageReceived += Observe;
    }

    static void Observe(string message, string trace, LogType type)
    {
        if (!done && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            error = message + " " + trace;
    }

    static Color32[] Capture(Camera cam, Light sun, string name, bool measure = false)
    {
        float aspect = cam.aspect;
        var tex = new Texture2D(936, 1024, TextureFormat.RGB24, false);
        try
        {
            CompareMSAA.Render(cam, sun, name, 936, 1024, tex, 0);
            tex.Apply(false);
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), tex.EncodeToPNG());
            return measure ? tex.GetPixels32() : null;
        }
        finally
        {
            cam.aspect = aspect;
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    static int Changed(Color32[] first, Color32[] second, int firstRow = 0)
    {
        int count = 0;
        for (int i = firstRow * 936; i < first.Length; i++)
        {
            var a = first[i];
            var b = second[i];
            if (Math.Abs(a.r-b.r) + Math.Abs(a.g-b.g) + Math.Abs(a.b-b.b) > 12) count++;
        }
        return count;
    }

    // Keep camera, pose, simulation time and lighting fixed. Only the rain
    // phase and switches change between captures of the same frame.
    static void CheckEffects(Camera cam, WuwaCamera rig, bool worn)
    {
        var outline = typeof(WuwaCamera).GetField("outline", Flags);
        var name = rig.actor.name.ToLowerInvariant() + (worn ? "-knit-" : "-skin-");
        Color32[] Shot(string state) => Capture(cam, rig.sun, name + state, true);
        var amount = Shader.GetGlobalFloat("_WardrobeRain");
        var drops = Shader.GetGlobalVector("_RainDrops");
        var surface = Shader.GetGlobalVector("_RainSurface");
        try
        {
            Shader.SetGlobalFloat("_WardrobeRain", 0);
            if (!(bool)outline.GetValue(rig)) throw new InvalidDataException("Default outline missing");
            var dry = Shot("dry");
            Shader.SetGlobalVector("_RainDrops", new Vector4(0,1,0,0));
            Shader.SetGlobalVector("_RainSurface", new Vector4(1,1,1,0));
            Shader.SetGlobalFloat("_WardrobeRain", 1);
            var rain = Shot("rain");
            Shader.SetGlobalVector("_RainDrops", new Vector4(0,1,0,1.2f));
            var moved = Shot("flow");
            Shader.SetGlobalFloat("_WardrobeRain", 0);
            outline.SetValue(rig, false);
            var plain = Shot("outline-off");
            outline.SetValue(rig, true);
            var restored = Shot("restored");
            int wet = Changed(dry,rain), flow = Changed(rain,moved);
            int ink = Changed(dry,plain), drift = Changed(dry,restored);
            Debug.Log($"[TideEffects] {name} rain={wet} flow={flow} outline={ink} restored={drift}");
            if (wet < 50 || flow < 32 || ink < 100 || drift > 8)
                throw new InvalidDataException("Rain, motion, outline or restore image mismatch: " + name);
        }
        finally
        {
            outline.SetValue(rig, true);
            Shader.SetGlobalFloat("_WardrobeRain", amount);
            Shader.SetGlobalVector("_RainDrops", drops);
            Shader.SetGlobalVector("_RainSurface", surface);
        }
    }

    // Sample the real skinned sole over the idle loop, independently of
    // the toe-space approximation used to align the stage at runtime.
    static void CheckBareContact(WuwaCamera rig)
    {
        var actor = rig.actor;
        var tr = actor.transform;
        var animation = actor.GetComponent<Animation>();
        var loop = animation["Loop"];
        float time = loop.time;
        var start = tr.position;
        var mesh = new Mesh();
        var points = new List<Vector3>();
        var sole = new HashSet<int>();
        var vertices = actor.sharedMesh.vertices;
        foreach (int i in actor.sharedMesh.GetTriangles((int)StarTide.KatixiyaPart.Up))
            if (vertices[i].y < .056f) sole.Add(i);
        float min = float.PositiveInfinity, max = float.NegativeInfinity;
        const int samples = 61;
        try
        {
            for (int frame = 0; frame < samples; frame++)
            {
                loop.time = loop.length * frame / samples;
                animation.Sample();
                rig.tide.AlignToWater(tr,Time.time);
                actor.BakeMesh(mesh);
                mesh.GetVertices(points);
                float bottom = float.PositiveInfinity;
                var matrix = tr.localToWorldMatrix;
                foreach (int i in sole) bottom = Mathf.Min(bottom,matrix.MultiplyPoint3x4(points[i]).y);
                float mm = (bottom - rig.tide.transform.position.y)*1000;
                min = Mathf.Min(min,mm);
                max = Mathf.Max(max,mm);
            }
            Debug.Log($"[TideSole] samples={samples} gap={min:F3}..{max:F3} mm");
            if (sole.Count == 0 || float.IsNaN(min) || float.IsInfinity(min) || min < -2.5f || max > 1.0f)
                throw new InvalidDataException("Barefoot contact outside waterline over idle loop");
        }
        finally
        {
            loop.time = time;
            animation.Sample();
            tr.position = start;
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    static void CheckFootSeams(Mesh mesh)
    {
        var points = mesh.vertices;
        var triangles = mesh.GetTriangles((int)StarTide.KatixiyaPart.Up);
        var rim = new HashSet<(Vector3,Vector3)>();
        for (int t = 0; t < triangles.Length; t += 3)
        {
            Vector3 p = points[triangles[t]], q = points[triangles[t+1]], r = points[triangles[t+2]];
            // Closing the two ends of a toe ring collapses a face at each
            // endpoint. Its two opposite edges cancel within that face.
            if (p.Equals(q) || p.Equals(r) || q.Equals(r)) continue;
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = points[triangles[t+k]], b = points[triangles[t+(k+1)%3]];
                if (a.y >= .145f || b.y >= .145f) continue;
                if (!rim.Remove((b,a)) && !rim.Add((a,b)))
                    throw new InvalidDataException("Overlapping foot surface at " + a);
            }
        }
        if (rim.Count != 0) throw new InvalidDataException("Open skin edges under sandals: " + rim.Count);
    }

    static Color32[] CheckFeet(Camera cam, WuwaCamera rig, object interaction, string state, bool single = false)
    {
        var toes = rig.actor.transform.Find("Woven toes").GetComponent<SkinnedMeshRenderer>();
        var tr = cam.transform;
        var position = tr.position;
        var rotation = tr.rotation;
        try
        {
            var center = (rig.tide.leftToe.position + rig.tide.rightToe.position) * .5f + Vector3.up * .055f;
            var forward = (Vector3.ProjectOnPlane(tr.forward, Vector3.up).normalized - Vector3.up * .42f).normalized;
            tr.SetPositionAndRotation(center - forward * 1.38f, Quaternion.LookRotation(forward));
            var pixels = Capture(cam, rig.sun, rig.actor.name.ToLowerInvariant() + "-feet-" + state, true);
            if (state == "net")
            {
                Vector3 side = Quaternion.AngleAxis(72, Vector3.up) * forward;
                tr.SetPositionAndRotation(center - side * 1.56f, Quaternion.LookRotation(side));
                Capture(cam, rig.sun, rig.actor.name.ToLowerInvariant() + "-feet-net-side");
                tr.SetPositionAndRotation(center - forward * 1.38f, Quaternion.LookRotation(forward));
            }
            if (!toes.enabled)
                throw new InvalidDataException("Foot coverage missing with stockings on: " + state);
            // Check the user's ray-pick path as well as the visible toe layer.
            var pick = interaction.GetType().GetMethod("Pick", Flags);
            StockingSurface.Hit instep = default;
            int seen = 0;
            int step = Mathf.Max(4, cam.pixelHeight / 48);
            for (int y = 0; y < cam.pixelHeight && seen != 3; y += step)
                for (int x = 0; x < cam.pixelWidth; x += step)
                {
                    var hit = (StockingSurface.Hit)pick.Invoke(interaction, new object[] { new Vector2(x, y) });
                    if (hit.bind.w == 0 || hit.bind.y >= .105f) continue;
                    if (hit.cloth != (!single || hit.bind.w < 0))
                        throw new InvalidDataException("Foot pick disagrees with fabric: " + state + " " + hit.bind);
                    if (hit.bind.w > 0 && hit.bind.y > .050f && hit.bind.y < .070f &&
                        (!instep.hit || Mathf.Abs(hit.bind.x - .034f) < Mathf.Abs(instep.bind.x - .034f)))
                        instep = hit;
                    seen |= hit.bind.w > 0 ? 1 : 2;
                    if (seen == 3) break;
                }
            if (seen != 3) throw new InvalidDataException($"Expected both feet in view: {state}, saw {seen}");
            if (state == "net") CheckInstepPull(cam, rig, interaction, instep);
            return pixels;
        }
        finally
        {
            tr.SetPositionAndRotation(position, rotation);
        }
    }

    static void CheckInstepPull(Camera cam, WuwaCamera rig, object interaction, StockingSurface.Hit hit)
    {
        if (!hit.cloth) throw new InvalidDataException("No exposed instep found");
        var type = interaction.GetType();
        var begin = type.GetMethod("Begin", Flags, null, new[] { typeof(StockingSurface.Hit), typeof(Vector2) }, null);
        var drag = type.GetMethod("Drag", Flags);
        var update = type.GetMethod("Update", Flags);
        Vector2 from = cam.WorldToScreenPoint(hit.world);
        Vector2 to = cam.WorldToScreenPoint(hit.world + cam.transform.right * .018f + cam.transform.up * .012f);
        begin.Invoke(interaction, new object[] { hit, from });
        for (int i = 1; i <= 8; i++)
        {
            Vector2 at = Vector2.Lerp(from, to, i / 8f);
            drag.Invoke(interaction, new object[] { at, true });
            update.Invoke(interaction, new object[] { at, false });
        }
        if (!(bool)type.GetProperty("Held", Flags).GetValue(interaction))
            throw new InvalidDataException("Instep lost grip during a small pull");
        Capture(cam, rig.sun, rig.actor.name.ToLowerInvariant() + "-feet-pull");
        drag.Invoke(interaction, new object[] { to, false });
        type.GetMethod("Cancel", Flags).Invoke(interaction, null);
    }

    static void Tick()
    {
        if (done) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Tide interaction smoke");
            if (!Application.isPlaying || Time.frameCount < 12) return;
            done = true;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Observe;
            RunChecks();
            Debug.Log("[TideInteractionSmoke] PASS " + scene);
            SessionState.EraseBool(Key);
            SessionState.EraseString(SceneKey);
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            done = true;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Observe;
            Debug.LogException(ex);
            SessionState.EraseBool(Key);
            SessionState.EraseString(SceneKey);
            EditorApplication.Exit(1);
        }
    }

    static void RunChecks()
    {
        Directory.CreateDirectory(Output);
        var cam = Camera.main;
        var rig = cam.GetComponent<WuwaCamera>();
        var actor = rig.actor;
        if (actor.name != "Katixiya" && actor.name != "Fleurdelys")
            throw new InvalidDataException("Unexpected Tide actor " + actor.name);
        ActorStage(cam, rig);
    }

    // Returns the actor name after a full wear / barefoot / tear-free pass.
    static void ActorStage(Camera cam, WuwaCamera rig)
    {
        var actor = rig.actor;
        var assembly = typeof(WuwaCamera).Assembly;
        var outfitType = assembly.GetType("TideOutfit") ?? throw new InvalidDataException("TideOutfit missing");
        var audioType = assembly.GetType("FabricAudio") ?? throw new InvalidDataException("FabricAudio missing");
        var outfit = actor.gameObject.AddComponent(outfitType);
        var audioCtor = audioType.GetConstructor(Flags, null, new[] { typeof(Camera) }, null)
            ?? throw new InvalidDataException("FabricAudio(Camera) constructor missing");
        var audio = audioCtor.Invoke(new object[] { cam });
        bool katixiya = actor.name == "Katixiya";
        int[] slots = { 3, 4, 7 };
        int[] source = { actor.sharedMesh.GetTriangles(slots[0]).Length, actor.sharedMesh.GetTriangles(slots[1]).Length, actor.sharedMesh.GetTriangles(slots[2]).Length };
        outfitType.GetMethod("Bind", Flags).Invoke(outfit, new object[] { actor, cam, audio });
        bool Get(string property) => (bool)outfitType.GetProperty(property, Flags).GetValue(outfit);
        void Call(string method, params object[] args) => outfitType.GetMethod(method, Flags).Invoke(outfit, args);
        if (!Get("CanTakeOffShoes"))
            throw new InvalidDataException("Footwear mask state mismatch for " + actor.name);
        var mesh = actor.sharedMesh;
        int[] dressed = { mesh.GetTriangles(slots[0]).Length, mesh.GetTriangles(slots[1]).Length, mesh.GetTriangles(slots[2]).Length };
        SkinnedMeshRenderer sandals;
        {
            if (katixiya) CheckFootSeams(mesh);
            var footwear = outfitType.GetProperty("Footwear", Flags).GetValue(outfit);
            sandals = (SkinnedMeshRenderer)footwear.GetType().GetProperty("Model", Flags).GetValue(footwear);
            if (sandals == null || sandals == actor || sandals.transform.parent != actor.transform)
                throw new InvalidDataException("Sandals are not a separate model under the actor");
            if (!sandals.enabled) throw new InvalidDataException("Sandals model is hidden while dressed");
            // Several simulated poses are rendered in one editor frame.
            sandals.forceMatrixRecalculationPerRender = true;
            var sandalMesh = sandals.sharedMesh;
            if (sandalMesh == null || sandalMesh == mesh)
                throw new InvalidDataException("Sandals do not own a separate mesh");
            int[] shoe = { sandalMesh.GetTriangles(slots[0]).Length, sandalMesh.GetTriangles(slots[1]).Length, sandalMesh.GetTriangles(slots[2]).Length };
            for (int i = 0; i < slots.Length; i++)
            {
                if ((shoe[i] > 0) != (katixiya || slots[i] == 4))
                    throw new InvalidDataException("Wrong footwear material slot " + slots[i]);
                if (dressed[i] + shoe[i] != source[i])
                    throw new InvalidDataException("Body and sandals triangle sum mismatch in slot " + slots[i]);
            }
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tideFit") >= 0)
        {
            FitStudy(cam, rig, outfit, sandals);
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tideCloth") >= 0)
        {
            CheckLooseCloth(cam,rig,outfit);
            return;
        }
        var interaction = (StockingInteraction)outfitType.GetProperty("Interaction", Flags).GetValue(outfit);
        var wardrobe = interaction.wardrobe;
        var toes = actor.transform.Find("Woven toes").GetComponent<SkinnedMeshRenderer>();
        int Style() => (int)outfitType.GetProperty("Index", Flags).GetValue(outfit);
        Call("RestoreWardrobe", null, false);
        if (Style() != wardrobe.Index || wardrobe.Current.title != "经典黑丝" ||
            wardrobe.Current.pattern != KnitPattern.Plain || !toes.enabled)
            throw new InvalidDataException("Tide first visit did not open in classic black: " + actor.name);
        Call("Select", -1);
        CheckEffects(cam, rig, false);
        Call("Select", 0);
        if (Style() != 0)
            throw new InvalidDataException("Stocking selection failed");
        if ((int)interaction.GetType().GetProperty("StyleIndex", Flags).GetValue(interaction) < 0)
            throw new InvalidDataException("Stocking interaction not active");
        for (int i = 0; i < 5; i++) Call("Solve", 1f / 60, Vector2.zero);
        CheckEffects(cam, rig, true);
        var dressedFrame = CheckFeet(cam, rig, interaction, "default");
        if (katixiya)
        {
            Capture(cam, rig.sun, "katixiya-stocking");
            var shoes = outfitType.GetProperty("Footwear", Flags).GetValue(outfit);
            var shoeType = shoes.GetType();
            int Removed() => (int)shoeType.GetProperty("Removed", Flags).GetValue(shoes);
            var initialBones = sandals.bones;
            int ChangedBones()
            {
                var current = sandals.bones;
                int count = 0;
                for (int i = 0; i < current.Length; i++) if (initialBones[i] != current[i]) count++;
                return count;
            }
            void Advance(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    Call("Update");
                    Call("LateUpdate");
                    rig.tide.AlignToWater(actor.transform,Time.time);
                    Call("Solve", 1f / 60, Vector2.zero);
                }
            }
            shoeType.GetMethod("Toggle", Flags).Invoke(shoes, new object[] { -1 });
            Advance(60);
            int firstShoe = ChangedBones();
            if (Removed() != 1 || firstShoe == 0 || Get("Bare"))
                throw new InvalidDataException("Single shoe did not detach");
            var singleFrame = CheckFeet(cam, rig, interaction, "one-shoe");
            Call("ToggleFootwear");
            Advance(75);
            if (!Get("Bare") || !sandals.enabled || ChangedBones() <= firstShoe)
                throw new InvalidDataException("Pair did not separate from the feet");
            for (int i = 0; i < slots.Length; i++)
                if (mesh.GetTriangles(slots[i]).Length != dressed[i])
                    throw new InvalidDataException("Body mesh changed when sandals were removed in slot " + slots[i]);
            for (int i = 0; i < 5; i++) Call("Solve", 1f / 60, Vector2.zero);
            Capture(cam, rig.sun, "katixiya-barefoot");
            var unshodFrame = CheckFeet(cam, rig, interaction, "unshod");
            var memory = shoeType.GetNestedType("Memory", BindingFlags.NonPublic);
            var saved = Activator.CreateInstance(memory, Flags, null, new object[] { shoes }, null);
            var floor = sandals.transform.Find("Sandal contact");
            var placement = new Pose[2];
            for (int i = 0; i < 2; i++)
                placement[i] = new Pose(floor.GetChild(i).localPosition, floor.GetChild(i).localRotation);
            Call("ToggleFootwear");
            Advance(30);
            if (Removed() != 0 || !sandals.enabled || ChangedBones() != 0)
                throw new InvalidDataException("Sandal skin binding not restored");
            var restoredFrame = CheckFeet(cam, rig, interaction, "restored");
            // Ignore the lower waterline. The landing waves intentionally
            // outlive the return of the sandals to their mounts.
            int left = Changed(dressedFrame,singleFrame,280), right = Changed(singleFrame,unshodFrame,280);
            int delta = Changed(dressedFrame,restoredFrame,280);
            Debug.Log($"[TideShoes] first={left} second={right} restored={delta}");
            if (Math.Min(left,right) < 500 || delta > .03f*Math.Min(left,right))
                throw new InvalidDataException("Single-shoe, pair or restored image mismatch");
            shoeType.GetMethod("Restore", Flags).Invoke(shoes, new[] { saved });
            for (int i = 0; i < 2; i++)
            {
                var prop = floor.GetChild(i);
                if (Vector3.Distance(prop.localPosition,placement[i].position) > .001f ||
                    Quaternion.Angle(prop.localRotation,placement[i].rotation) > .2f)
                    throw new InvalidDataException("Restored shoe placement changed");
            }
            Call("Select",-1);
            Advance(2);
            CheckBareContact(rig);
            Call("Select",0);
            Call("ToggleFootwear");
            Advance(30);
        }
        else
        {
            CheckAnklet(cam,rig,outfit,sandals);
            Call("Select",-1);
            CheckBareContact(rig);
            Call("Select",0);
        }
        int tears = DragStage(outfit, outfitType, interaction, cam, actor);
        var bodyState = new MaterialPropertyBlock();
        var toeState = new MaterialPropertyBlock();
        for (int i = 0; i < wardrobe.styles.Length; i++)
        {
            Call("Select", i);
            actor.GetPropertyBlock(bodyState, slots[0]);
            toes.GetPropertyBlock(toeState);
            if (!toes.enabled || toeState.GetFloat("_HoseTop") <= 0 ||
                toeState.GetVector("_Hose") != bodyState.GetVector("_Hose") ||
                toeState.GetVector("_HoseDye") != bodyState.GetVector("_HoseDye"))
                throw new InvalidDataException("Foot and leg styles disagree: " + wardrobe.styles[i].title);
            if (wardrobe.styles[i].pattern == KnitPattern.Net)
                CheckFeet(cam, rig, interaction, "net");
        }
        int thigh = Array.FindIndex(wardrobe.styles, s => s.pattern == KnitPattern.ThighHigh);
        if (thigh < 0) throw new InvalidDataException("No removable style");
        Call("Select", thigh);
        var footwearController = outfitType.GetProperty("Footwear", Flags).GetValue(outfit);
        if (sandals != null)
        {
            // A closed strap owns the foot until that side is clear.
            typeof(Wardrobe).GetMethod("RemoveStocking", Flags).Invoke(wardrobe, new object[] { 1f });
            Call("Solve", 1f / 60, Vector2.zero);
            toes.GetPropertyBlock(toeState);
            if (toeState.GetVector("_HoseHemOffset").y == -1f)
                throw new InvalidDataException("Removed through a closed sandal");
            footwearController.GetType().GetMethod("Open", Flags).Invoke(footwearController,new object[] { 1 });
            for (int n=0; n<38; n++) { Call("Update"); Call("LateUpdate"); Call("Solve",1f / 60,Vector2.zero); }
        }
        typeof(Wardrobe).GetMethod("RemoveStocking", Flags).Invoke(wardrobe, new object[] { 1f });
        Call("Solve", 1f / 60, Vector2.zero);
        toes.GetPropertyBlock(toeState);
        if (toeState.GetVector("_HoseHemOffset").y != -1f)
            throw new InvalidDataException("Removed side still has a toe layer");
        CheckFeet(cam, rig, interaction, "single", true);
        var memoryType = typeof(Wardrobe).GetNestedType("Memory", BindingFlags.NonPublic);
        var snapshot = Activator.CreateInstance(memoryType, Flags, null, new object[] { wardrobe }, null);
        Call("Select", -1);
        if (Style() != -1)
            throw new InvalidDataException("Stocking removal failed");
        if (toes.enabled)
            throw new InvalidDataException("Toe fabric remained visible after removing stockings");
        Call("RestoreWardrobe", snapshot, true);
        toes.GetPropertyBlock(toeState);
        if (Style() != thigh || !toes.enabled || toeState.GetVector("_HoseHemOffset").y != -1f)
            throw new InvalidDataException("Returning to Tide reset the selected style or the removed side");
        Call("RestoreWardrobe", snapshot, false);
        if (Style() != -1 || toes.enabled)
            throw new InvalidDataException("Returning to Tide overrode the bare selection");
        Debug.Log("[TideWardrobe] PASS " + actor.name + " classic black, removed side, bare selection");
        interaction.GetType().GetMethod("Repair", Flags).Invoke(interaction, null);
        interaction.GetType().GetMethod("Undo", Flags).Invoke(interaction, null);
        Debug.Log($"[TideInteractionSmoke] {actor.name} PASS dressed={string.Join("/", dressed)} tears={tears} styles={wardrobe.styles.Length}");
    }

    // Picks a real cloth triangle on screen, drags it past the tear threshold,
    // then verifies Undo and Repair restore the damage counter.
    static int DragStage(Component outfit, Type outfitType, object interaction, Camera cam, SkinnedMeshRenderer actor)
    {
        var type = interaction.GetType();
        var pick = type.GetMethod("Pick", Flags);
        var begin = type.GetMethod("Begin", Flags, null, new[] { typeof(StockingSurface.Hit), typeof(Vector2) }, null);
        var drag = type.GetMethod("Drag", Flags);
        var solve = outfitType.GetMethod("Solve", Flags);
        var held = type.GetProperty("Held", Flags);
        var count = type.GetProperty("Count", Flags);
        Vector2 cloth = default;
        int hits = 0, hems = 0, cloths = 0;
        for (int y = 0; y < cam.pixelHeight && cloth == default; y += 6)
            for (int x = 0; x < cam.pixelWidth; x += 6)
            {
                var hit = pick.Invoke(interaction, new object[] { new Vector2(x, y) });
                bool h = (bool)hit.GetType().GetField("hit").GetValue(hit);
                bool he = (bool)hit.GetType().GetField("hem").GetValue(hit);
                bool cl = (bool)hit.GetType().GetField("cloth").GetValue(hit);
                if (h) hits++;
                if (he) hems++;
                if (cl) cloths++;
                if (cl)
                {
                    cloth = new Vector2(x, y);
                    break;
                }
            }
        if (cloth == default)
            throw new InvalidDataException($"No cloth triangle picked on screen ({cam.pixelWidth}x{cam.pixelHeight}, " +
                $"hits={hits} hems={hems} cloths={cloths}, style={type.GetProperty("StyleIndex", Flags).GetValue(interaction)}, " +
                $"visible={(bool)type.GetField("fabricVisible", Flags).GetValue(interaction)}, " +
                $"cam={cam.transform.position} fov={cam.fieldOfView}, " +
                $"actor={actor.transform.position} bounds={actor.bounds} enabled={actor.enabled} isVisible={actor.isVisible})");
        begin.Invoke(interaction, new[] { pick.Invoke(interaction, new object[] { cloth }), (object)cloth });
        if (!(bool)held.GetValue(interaction)) throw new InvalidDataException("Cloth grab did not begin");
        Vector2 point = cloth;
        for (int i = 0; i < 16; i++)
        {
            point += new Vector2(14f, 9f);
            drag.Invoke(interaction, new object[] { point, true });
            solve.Invoke(outfit, new object[] { 1f / 60, point });
        }
        drag.Invoke(interaction, new object[] { point, false });
        solve.Invoke(outfit, new object[] { 1f / 60, point });
        int tears = (int)count.GetValue(interaction);
        if (tears < 1) throw new InvalidDataException("Cloth drag did not tear at " + cloth);
        type.GetMethod("Undo", Flags).Invoke(interaction, null);
        if ((int)count.GetValue(interaction) != 0) throw new InvalidDataException("Undo did not clear damage");
        type.GetMethod("Repair", Flags).Invoke(interaction, null);
        if ((int)count.GetValue(interaction) != 0) throw new InvalidDataException("Repair did not clear damage");
        return tears;
    }
}
