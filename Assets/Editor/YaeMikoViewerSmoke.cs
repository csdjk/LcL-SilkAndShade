using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class YaeMikoViewerSmoke
{
    const string Key="YaeMikoViewerSmoke";
    static int stage,frame;
    static double deadline;
    static string error;
    static RenderPipelineAsset pipeline,quality;
    static Camera camera;
    static GameObject original;
    static Canvas canvas;
    static Quaternion originalRotation;

    static YaeMikoViewerSmoke()
    {
        if(SessionState.GetBool(Key,false))
        {
            deadline=EditorApplication.timeSinceStartup+90;
            Application.logMessageReceived+=Observe;
            EditorApplication.update+=Tick;
        }
    }
    public static void BakeAndRun()
    {
        YaeMikoBake.Run();
        Run();
    }

    public static void Run() => Start(false);
    public static void Motion() => Start(true);
    public static void BakeFurinaAndRun()
    {
        FurinaBake.Run();
        Start(false, "Furina");
    }
    public static void RunRaiden() => Start(false, "Raiden");
    public static void BakeRaidenAndRun()
    {
        RaidenBake.Run();
        RunRaiden();
    }
    static string ActorId => SessionState.GetString(Key+".actor", "YaeMiko");
    static bool IsRaiden => ActorId == "Raiden";

    static void Start(bool motion, string id = "YaeMiko")
    {
        SessionState.SetString(Key+".actor",id);
        SessionState.SetBool(Key+".motion",motion);
        WardrobeMaterialAudit.Run();
        if (IsRaiden || ActorId=="Furina") WardrobeMaterialAudit.CheckActor(ActorId);
        SessionState.SetBool(Key+".previousOptions",EditorSettings.enterPlayModeOptionsEnabled);
        EditorSettings.enterPlayModeOptionsEnabled=false;
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        deadline=EditorApplication.timeSinceStartup+100;
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=Observe;
        EditorApplication.EnterPlaymode();
    }
    static void Observe(string message,string stack,LogType type)
    {
        if(EditorApplication.isPlaying&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))error=message+"\n"+stack;
    }
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException(ActorId+" viewer stage "+stage);
            if(!EditorApplication.isPlaying||Time.frameCount<4)return;
            if(error!=null)throw new Exception(error);
            var controller=UnityEngine.Object.FindObjectOfType<CameraController>();
            Require(controller,"Camera controller missing");
            var roster=GameObject.Find("CharacterRoster");
            if (SessionState.GetBool(Key+".motion", false))
            {
                MotionStep(controller, roster);
                return;
            }
            if(stage==0)
            {
                Require(roster && motionRoster.Distinct().All(id => roster.transform.Find(id)?.GetComponent<Button>()),
                    "Required character buttons missing");
                camera=controller.GetComponent<Camera>();
                original=controller.rotateObject.Find("keQing2").gameObject;
                originalRotation=original.transform.localRotation;
                pipeline=GraphicsSettings.renderPipelineAsset;
                quality=QualitySettings.renderPipeline;
                canvas=GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
                roster.transform.Find(ActorId).GetComponent<Button>().onClick.Invoke();
                stage=1;frame=Time.frameCount;return;
            }
            var actor=UnityEngine.Object.FindObjectOfType<StarRailWardrobeActor>();
            if(stage==1)
            {
                if(!actor||actor.characterId!=ActorId||Time.frameCount<frame+(IsRaiden?35:4))return;
                Require(!original.activeInHierarchy&&actor.authoredRig&&actor.WearingStockings&&actor.Styles[actor.StyleIndex].pattern==KnitPattern.Plain,"Original outfit or actor state invalid");
                Require(pipeline==GraphicsSettings.renderPipelineAsset&&quality==QualitySettings.renderPipeline,"Shared render pipeline changed");
                Require(canvas&&canvas.gameObject.activeInHierarchy&&camera==controller.GetComponent<Camera>(),"Shared UI/camera missing");
                var renderer=actor.fabricRenderers.Single();
                Require(renderer.bones.Length>=100&&renderer.sharedMesh.boneWeights.Length==renderer.sharedMesh.vertexCount,"Authored skinning lost");
                if(actor.Idle)actor.ToggleIdle();
                var sharedMaterials=renderer.sharedMaterials;
                Require(sharedMaterials.All(m=>m&&m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader)),"Invalid "+ActorId+" materials");
                var visible=actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
                Bounds bounds=visible[0].bounds;foreach(var r in visible)bounds.Encapsulate(r.bounds);
                var homePosition=camera.transform.position;var homeRotation=camera.transform.rotation;
                Vector3 forward=camera.transform.forward;
                float dist=bounds.size.y*.59f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
                if (ActorId=="Furina")
                {
                    var label=canvas.transform.Find("Wardrobe/Identity/Actor").GetComponent<Text>();
                    Require(label.text=="芙宁娜" && label.text.All(c=>label.font.HasCharacter(c)),"Missing name or glyph");
                    camera.transform.position=actor.head.position+Vector3.up*.082f-forward*(.185f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
                    Capture(camera,"icon",256,256);
                    camera.transform.position=actor.transform.position+Vector3.up*.85f-forward*dist;
                    Capture(camera,"classic",768,1024);
                    actor.SelectStyle(-1);
                    Capture(camera,"original",768,1024);
                    var turn=Quaternion.AngleAxis(180,Vector3.up);
                    camera.transform.SetPositionAndRotation(actor.transform.position+Vector3.up*.85f-turn*forward*dist,turn*homeRotation);
                    Capture(camera,"back",768,1024);
                    Require(actor.longHair && !actor.longHair.enabled, "Expected short hair by default");
                    TestFurinaControls(actor);
                    camera.transform.SetPositionAndRotation(actor.transform.position+Vector3.up*.85f-forward*dist,homeRotation);
                    Capture(camera,"white-front",768,1024);
                    camera.transform.SetPositionAndRotation(actor.transform.position+Vector3.up*.85f-turn*forward*dist,turn*homeRotation);
                    Capture(camera,"white-back",768,1024);
                    canvas.transform.Find("Wardrobe/Navigation/Outfit/蓝装").GetComponent<Button>().onClick.Invoke();
                    Require(!actor.WearingWhite && !actor.longHair.enabled && renderer.sharedMaterials.SequenceEqual(sharedMaterials),
                        "Blue outfit did not restore the original materials and short hair");
                    canvas.transform.Find("Wardrobe/Navigation/Hairstyle/长发").GetComponent<Button>().onClick.Invoke();
                    Capture(camera,"long-back",768,1024);
                    var lockPixel=TestLongHair(actor);
                    var side=Quaternion.AngleAxis(110,Vector3.up);
                    camera.transform.SetPositionAndRotation(actor.transform.position+Vector3.up*1.1f-side*forward*dist*.63f,side*homeRotation);
                    Capture(camera,"long-side",768,900);
                    canvas.transform.Find("Wardrobe/Navigation/Hairstyle/短发").GetComponent<Button>().onClick.Invoke();
                    camera.transform.SetPositionAndRotation(actor.transform.position+Vector3.up*.85f-turn*forward*dist,turn*homeRotation);
                    Require(!actor.longHair.enabled && actor.Stockings.Pick(lockPixel).part?.renderer != actor.longHair,
                        "Hidden long hair intercepted a pointer");
                }
                else if (IsRaiden)
                {
                    var label=canvas.transform.Find("Wardrobe/Identity/Actor").GetComponent<Text>();
                    Require(label.text=="雷电将军" && label.text.All(c=>label.font.HasCharacter(c)),"Missing name or glyph");
                    var center=actor.transform.position+Vector3.up*.89f;
                    var focus=actor.transform.position+Vector3.up*.155f;
                    camera.transform.position=focus-forward*(.21f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
                    Capture(camera,"shoes",600,480);
                    camera.transform.position=actor.head.position+Vector3.up*.069f-forward*(.205f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
                    Capture(camera,"icon",256,256);
                    camera.transform.position=center-forward*dist;
                    Capture(camera,"classic",768,1024);
                    var hips=actor.transform.position+Vector3.up*.95f;
                    float close=.155f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
                    foreach(int yaw in new[]{-43,43,0})
                    {
                        var angle=Quaternion.AngleAxis(yaw,Vector3.up);
                        camera.transform.SetPositionAndRotation(hips-angle*forward*close,angle*homeRotation);
                        Capture(camera,"coverage"+yaw,768,480);
                    }
                    camera.transform.SetPositionAndRotation(center-forward*dist,homeRotation);
                    actor.SelectStyle(-1);
                    Capture(camera,"original",768,1024);
                    var turn=Quaternion.AngleAxis(180,Vector3.up);
                    camera.transform.SetPositionAndRotation(center-turn*forward*dist,turn*homeRotation);
                    Capture(camera,"back",768,1024);
                    TestBraidTurn(actor,renderer);
                }
                else
                {
                    camera.transform.position=bounds.center-forward*dist;
                    Capture(camera,"classic",768,1024);
                    var focus=actor.transform.position+Vector3.up*.115f;
                    foreach(int angle in new[]{0,62,155})
                    {
                        var look=Quaternion.AngleAxis(angle,Vector3.up)*forward;
                        camera.transform.position=focus-look*(.16f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f))+Vector3.up*.074f;
                        camera.transform.LookAt(focus);
                        Capture(camera,"feet"+angle,800,600);
                    }
                    camera.transform.SetPositionAndRotation(bounds.center-forward*dist,homeRotation);
                    actor.SelectStyle(-1);
                    Capture(camera,"original",768,1024);
                    camera.transform.position=bounds.center+Vector3.up*bounds.size.y*.32f-forward*dist*.36f;
                    Capture(camera,"portrait",640,640);
                    var sun=UnityEngine.Object.FindObjectOfType<CharacterLight>().transform;
                    var rotation=sun.rotation;
                    foreach(int azimuth in new[]{-72,0,72,165})
                    {
                        sun.rotation=Quaternion.Euler(30,azimuth,0);
                        actor.UpdateFace();
                        Capture(camera,"sun"+azimuth,640,640);
                    }
                    sun.rotation=rotation;
                }
                camera.transform.SetPositionAndRotation(homePosition,homeRotation);
                int style=Array.FindIndex(actor.Styles,x=>x.HasHem);
                Require(style>=0,"No selectable wardrobe style");
                var root=canvas.transform.Find("Wardrobe");
                var styles=root.Find("Styles");
                if(!styles.gameObject.activeSelf)root.Find("Navigation/丝袜").GetComponent<Button>().onClick.Invoke();
                styles.Find("Styles viewport/Styles content/"+actor.Styles[style].title).GetComponent<Button>().onClick.Invoke();
                Require(actor.StyleIndex==style,"Shared wardrobe button did not select preset");
                styles.Find("Sheen").GetComponent<Slider>().value=.72f;
                Require(Mathf.Abs(actor.Gloss-.72f)<.001f,"Shared gloss control did not apply");
                var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                Require(block.GetVector("_Hose").x==6 && Mathf.Abs(block.GetVector("_Hose").z-.72f)<.001f,"Shared hosiery shader did not receive the cuff and gloss");
                Require(block.GetTexture("_HosePattern") && block.GetTexture("_FiberTile"),"Weave or fiber missing");
                camera.transform.position=(IsRaiden ? actor.transform.position+Vector3.up*.89f : bounds.center)-forward*dist;
                Capture(camera,"wardrobe",768,1024);
                camera.transform.SetPositionAndRotation(homePosition,homeRotation);
                TestOutfit(actor,camera);
                TestFabric(actor,camera);
                styles.Find("Styles viewport/Styles content/"+actor.Styles[actor.StyleIndex].title).GetComponent<Button>().onClick.Invoke();
                Require(actor.StyleIndex==-1&&renderer.sharedMaterials.SequenceEqual(sharedMaterials),"Original outfit did not restore");
                Debug.Log(ActorId+" VIEWER PASS character roster, shared stage, rig, wardrobe, rendering");
                roster.transform.Find("HuangQuan").GetComponent<Button>().onClick.Invoke();
                stage=2;frame=Time.frameCount;return;
            }
            if(stage==2)
            {
                if(!actor||actor.characterId!="HuangQuan"||Time.frameCount<frame+3)return;
                Require(actor.fabricRenderers[0].sharedMaterial.shader.name=="LcL/StarRail/ToonBody","Existing Star Rail renderer changed");
                roster.transform.Find("JinLiu").GetComponent<Button>().onClick.Invoke();
                stage=3;frame=Time.frameCount;return;
            }
            if(stage==3)
            {
                if(!actor||actor.characterId!="JinLiu"||Time.frameCount<frame+3)return;
                roster.transform.Find(ActorId).GetComponent<Button>().onClick.Invoke();
                stage=5;frame=Time.frameCount;return;
            }
            if(stage==5)
            {
                if(!actor||actor.characterId!=ActorId||Time.frameCount<frame+3)return;
                Require(actor.StyleIndex==-1,"Returning to "+ActorId+" lost outfit state");
                roster.transform.Find("Keqing").GetComponent<Button>().onClick.Invoke();
                stage=4;frame=Time.frameCount;return;
            }
            if(stage==4&&Time.frameCount>frame+3)
            {
                if(actor)return;
                Require(original.activeInHierarchy&&Quaternion.Angle(original.transform.localRotation,originalRotation)<.1f,"Default character failed to restore");
                Debug.Log(ActorId+" SWITCH_BACK PASS");
                Finish(0);
            }
        }
        catch(Exception ex){Debug.LogException(ex);Finish(1);}
    }
    static readonly string[] motionRoster = { "Keqing", "YaeMiko", "HuangQuan", "JinLiu", "Keqing" };
    static int motionFailures;

    static void MotionStep(CameraController controller, GameObject roster)
    {
        if (Time.frameCount < frame + 5) return;
        var actor = UnityEngine.Object.FindObjectOfType<StarRailWardrobeActor>();
        string id = motionRoster[stage];
        if (id == "Keqing" ? actor != null : !actor || actor.characterId != id) return;
        if (stage == motionRoster.Length - 1)
        {
            Require(motionFailures == 0, "Motion failures: " + motionFailures);
            Debug.Log("MOTION_PASS");
            Finish(0);
            return;
        }
        if (actor && actor.Idle) actor.ToggleIdle();
        camera = controller.GetComponent<Camera>();
        var root = actor ? actor.transform : controller.rotateObject.Find("keQing2");
        var cloth = actor ? actor.Stockings : (StockingInteraction)typeof(CameraController)
            .GetField("fabric", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(controller);
        if (id == "YaeMiko")
        {
            TestPanels(actor);
            TestOutfit(actor, camera);
        }
        TestInertia(id, root, actor, cloth);
        TestBodice(controller, id, root, actor, cloth);
        frame = Time.frameCount;
        roster.transform.Find(motionRoster[++stage]).GetComponent<Button>().onClick.Invoke();
    }

    static void TestPanels(StarRailWardrobeActor actor)
    {
        var cloth = actor.Stockings;
        var skin = actor.fabricRenderers[0];
        var bones = skin.bones;
        var weights = skin.sharedMesh.boneWeights;
        var pose = new Mesh();
        var prior = camera.targetTexture;
        var screen = RenderTexture.GetTemporary(960, 720, 24);
        var home = new Pose(camera.transform.position, camera.transform.rotation);
        bool previousRecalculation = skin.forceMatrixRecalculationPerRender;
        var output = Path.Combine("Logs", Environment.GetEnvironmentVariable("SILK_MOTION_CASE") ?? "motion");
        Directory.CreateDirectory(output);
        try
        {
            camera.targetTexture = screen;
            skin.forceMatrixRecalculationPerRender = true;
            actor.SelectStyle(-1);
            Vector3 focus = actor.transform.position + Vector3.up * 1.01f;
            camera.transform.position = focus - camera.transform.forward * (.51f / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f));
            camera.Render();
            skin.BakeMesh(pose);
            var points = pose.vertices;
            foreach (string side in new[] { "L", "R" })
            {
                int index = Array.FindIndex(bones, t => t && t.name == "+HemF "+side+" C02");
                Require(index >= 0, "Missing front hem");
                var targets = Enumerable.Range(0, points.Length)
                    .Where(i => weights[i].boneIndex0 == index && weights[i].weight0 > .8f)
                    .OrderBy(i => skin.transform.TransformPoint(points[i]).y);
                Vector2 pixel = default;
                StockingSurface.Hit hit = default;
                foreach (var i in targets)
                {
                    Vector3 world = skin.transform.TransformPoint(points[i]);
                    pixel = camera.WorldToScreenPoint(world);
                    hit = cloth.Pick(pixel);
                    if (cloth.CanGrab(hit) && !hit.cloth && !hit.hem && Vector3.Distance(hit.world,world) < .003f &&
                        actor.TryBegin(camera,pixel) && cloth.body.Held) break;
                }
                Require(cloth.body.Held, "No accessible front hem "+side);
                void Step(float dt) { actor.Tick(dt); cloth.body.Tick(dt); }
                var goal = hit.world + Vector3.up * .29f + camera.transform.right * (side == "L" ? .08f : -.08f);
                var end = (Vector2)camera.WorldToScreenPoint(goal);
                if (side == "L") Capture(camera, "rest", 960, 720, output);
                for (int i = 1; i <= 32; ++i)
                {
                    actor.Drag(Vector2.Lerp(pixel,end,i/16f),true);
                    Step(1f/60);
                }
                var moved = cloth.body.Contact - hit.world;
                Capture(camera, "lift-"+side, 960, 720, output);
                Require(Vector3.Dot(moved, actor.transform.forward) > .03f, "Hem folded inward");
                // Reverse direction without releasing, then lift along the
                // hanging axis. Both used to run into the same short travel cap.
                float sign = side == "L" ? 1 : -1;
                var across = camera.WorldToScreenPoint(hit.world - camera.transform.right * (sign * .18f));
                actor.Drag(across, true);
                for (int i = 0; i < 18; ++i) Step(1f/30);
                var lateral = Vector3.Dot(cloth.body.Contact - hit.world, camera.transform.right);
                Require(-sign * lateral > .065f, "Hem did not reverse with the pointer");
                actor.Drag(camera.WorldToScreenPoint(hit.world - Vector3.up * .17f), true);
                for (int i = 0; i < 24; ++i) Step(1f/60);
                float down = hit.world.y - cloth.body.Contact.y;
                Require(down > .002f && down < .035f, "Unexpected panel stretch: " + down);
                end = camera.WorldToScreenPoint(hit.world + Vector3.up * .27f);
                actor.Drag(end, true);
                for (int i = 0; i < 54; ++i) Step(1f/120);
                var axial = cloth.body.Contact - hit.world;
                Require(axial.y > .15f && Vector3.Dot(axial,actor.transform.forward) > 0, "Axial lift stalled");
                actor.Drag(end,false);
                for (int i = 0; i < 100; ++i) Step(i%2==0 ? .027f : .012f);
                float error = Vector3.Distance(cloth.body.Contact, hit.world);
                Debug.Log($"MOTION_HEM {side} grip={pixel:F2} delta={moved:F5} reverse={lateral:F4} down={down:F4} axial={axial.y:F4} recovery={error:F6}");
                if (!(moved.y > .16f && moved.y < .42f && error < .0025f && !cloth.Held)) motionFailures++;
                actor.CancelGrip();
            }
        }
        finally
        {
            camera.targetTexture = prior;
            skin.forceMatrixRecalculationPerRender = previousRecalculation;
            RenderTexture.ReleaseTemporary(screen);
            camera.transform.SetPositionAndRotation(home.position,home.rotation);
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    static void TestInertia(string id, Transform root, StarRailWardrobeActor actor, StockingInteraction cloth)
    {
        var skin = actor ? actor.fabricRenderers[0] : root.Find("body").GetComponent<SkinnedMeshRenderer>();
        var rotation = root.localRotation;
        var pose = new Mesh();
        void Step(float dt)
        {
            if (actor) actor.Tick(dt); else cloth.body.BeforeAnimation();
            cloth?.body.Tick(dt);
        }
        try
        {
            for (int i = 0; i < 60; i++) Step(1f/60);
            skin.BakeMesh(pose);
            var rest = pose.vertices;
            var bind = skin.sharedMesh.vertices;
            int probe = Enumerable.Range(0,bind.Length)
                .Where(i => bind[i].y > 1.09f && bind[i].y < 1.30f && Mathf.Abs(bind[i].x) < .10f)
                .OrderByDescending(i => bind[i].z).First();
            float Travel()
            {
                skin.BakeMesh(pose);
                return Vector3.Distance(rest[probe],pose.vertices[probe]);
            }
            foreach (int fps in new[] { 30, 60, 120 })
            {
                float dt = 1f / fps;
                int count = fps / 5;
                var from = root.localRotation;
                for (int i = 1; i <= count; i++)
                {
                    root.localRotation = from * Quaternion.Euler(0, (fps == 60 ? 48 : -48) * i / (float)count, 0);
                    Step(dt);
                }
                float turn = Travel();
                for (int i = 0; i < Mathf.CeilToInt(fps / 12f); i++) Step(dt);
                float stop = Travel();
                for (int i = 0; i < fps; i++) Step(dt);
                float settled = Travel();
                Debug.Log($"MOTION_BODY {id} {fps}Hz bind={bind[probe]:F4} turn={turn:F6} stop={stop:F6} settled={settled:F6}");
                if (!(stop > .001f && Mathf.Max(turn,stop) < .035f && settled < .0003f)) motionFailures++;
            }
        }
        finally
        {
            root.localRotation = rotation;
            cloth?.Cancel();
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    // Enter at the camera's actual mouse dispatcher, not at the spring. Verify
    // the rendered mesh, including the rig without dedicated garment bones.
    static void TestBodice(CameraController controller, string id, Transform root, StarRailWardrobeActor actor, StockingInteraction cloth)
    {
        var skin = actor ? actor.fabricRenderers[0] : root.Find("body").GetComponent<SkinnedMeshRenderer>();
        var pointer = typeof(CameraController).GetMethod("ProcessPointer",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var pose = new Mesh();
        var prior = camera.targetTexture;
        var rt = RenderTexture.GetTemporary(960, 720, 24);
        var rotation = root.localRotation;
        var recalculate = skin.forceMatrixRecalculationPerRender;
        void Step(float dt)
        {
            if (actor) actor.Tick(dt); else cloth.body.BeforeAnimation();
            cloth?.body.Tick(dt);
        }
        void Mouse(Vector2 p, bool down, bool held, bool ui = false) =>
            pointer.Invoke(controller, new object[] { p, ui, down, false, false, held, false, false, null, 1f/60, false });
        try
        {
            camera.targetTexture = rt;
            skin.forceMatrixRecalculationPerRender = true;
            controller.CancelPointer();
            Step(1f / 60);
            camera.Render();
            skin.BakeMesh(pose);
            var rest = pose.vertices;
            var bind = skin.sharedMesh.vertices;
            var probes = new int[2];
            var random = new System.Random(174291);
            for (int side = 0; side < 2; side++)
                probes[side] = Enumerable.Range(0, bind.Length)
                    .Where(i => bind[i].y > 1.09f && bind[i].y < 1.30f && Mathf.Abs(bind[i].x - (side == 0 ? -.055f : .055f)) < .014f)
                    .OrderByDescending(i => bind[i].z).First();
            Vector3 Moved(int index) => skin.transform.TransformVector(pose.vertices[index] - rest[index]);
            for (int side = 0; side < 2; side++)
            {
                int pick = probes[side];
                Vector3 point = skin.transform.TransformPoint(rest[pick]);
                Vector2 pixel = camera.WorldToScreenPoint(point);
                Vector2 end = camera.WorldToScreenPoint(point + camera.transform.up * .075f + camera.transform.right * .035f);
                Mouse(pixel, true, true, true);
                Mouse(end, false, false);
                Step(1f/60);
                skin.BakeMesh(pose);
                Require(Moved(pick).magnitude < .0001f && Quaternion.Angle(rotation, root.localRotation) < .1f, "UI leaked a grip");
                Mouse(pixel, true, true);
                Mouse(pixel, false, false);
                Step(1f/60);
                skin.BakeMesh(pose);
                float tap = Moved(pick).magnitude;
                Mouse(pixel, true, true);
                Mouse(end, false, true);
                for (int i=0; i<18; i++) Step(1f/60);
                skin.BakeMesh(pose);
                var moved = Moved(pick);
                float other = Moved(probes[1-side]).magnitude;
                float yaw = Quaternion.Angle(rotation,root.localRotation);
                Mouse(pixel - (end-pixel)*12, false, true);
                for (int i=0; i<24; i++) Step(i%2 == 0 ? 1f/30 : 1f/120);
                skin.BakeMesh(pose);
                var reverse = Moved(pick);
                Mouse(pixel, false, false);
                Step(1f/120);
                skin.BakeMesh(pose);
                float released = Moved(pick).magnitude;
                for (int i=0; i<60; i++) Step(1f/60);
                skin.BakeMesh(pose);
                float error = Moved(pick).magnitude;
                Debug.Log($"BODICE_DRAG {id} side={side} pixel={pixel:F2} tap={tap:F5} delta={moved:F5} other={other:F5} reverse={reverse:F5} released={released:F5} settled={error:F6} yaw={yaw:F2}");
                if (!(tap > .0003f && moved.y > .009f && Vector3.Dot(moved,camera.transform.right) > .002f &&
                    other < .7f * moved.magnitude && reverse.y < -.009f && reverse.magnitude < .05f &&
                    released > .005f && error < .0003f && yaw < .1f)) motionFailures++;
                root.localRotation = rotation;
                controller.CancelPointer();
                Step(1f/60);
                // Off-canvas moves and an interrupted drag must never leave
                // a captured press, even if the next event is still held.
                Mouse(pixel, true, true);
                for (int i = 0; i < 12; i++)
                {
                    var p = pixel + new Vector2(random.Next(-1600,1601), random.Next(-1200,1201));
                    Mouse(p, false, true);
                    Step(random.Next(4,51) * .001f);
                    skin.BakeMesh(pose);
                    Require(Moved(pick).magnitude < .036f, $"Unbounded grip {id} side={side} input={i}");
                }
                controller.CancelPointer();
                Mouse(end, false, true);
                Step(1f/60);
                skin.BakeMesh(pose);
                Require(Moved(pick).magnitude < .0001f && Quaternion.Angle(rotation, root.localRotation) < .1f,
                    $"Interrupted grip did not clear: {id} side={side}");
            }
            if (cloth == null)
            {
                int style = actor.StyleIndex;
                actor.SelectStyle(Array.FindIndex(actor.Styles, x => x.HasHem));
                try { StarRailViewerSmoke.TestDrag(actor, camera); }
                finally { actor.SelectStyle(style); }
            }
        }
        finally
        {
            controller.CancelPointer();
            root.localRotation = rotation;
            camera.targetTexture = prior;
            skin.forceMatrixRecalculationPerRender = recalculate;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    static void TestFurinaControls(StarRailWardrobeActor actor)
    {
        var root=canvas.transform.Find("Wardrobe");
        var nav=root.Find("Navigation");
        var toggle=nav.Find("雨滴").GetComponent<Toggle>();
        toggle.isOn=true;
        nav.Find("雨滴/Settings").GetComponent<Button>().onClick.Invoke();
        var rain=root.Find("Rain");
        var sliders=rain.GetComponentsInChildren<Slider>();
        Require(sliders.Length==6 && Shader.GetGlobalFloat("_WardrobeRain")==1,"Rain panel missing");
        foreach(var control in sliders) control.value=75;
        var drops=Shader.GetGlobalVector("_RainDrops");
        var surface=Shader.GetGlobalVector("_RainSurface");
        Require(drops.x<0 && drops.y==.75f && drops.z==.75f && surface==new Vector4(.75f,.75f,.75f,0),"Rain controls disconnected");
        var position=camera.transform.position;
        var rotation=camera.transform.rotation;
        nav.Find("Hairstyle/长发").GetComponent<Button>().onClick.Invoke();
        Require(actor.longHair.enabled && actor.StyleIndex==-1 && camera.transform.position==position &&
            camera.transform.rotation==rotation && toggle.isOn && Shader.GetGlobalVector("_RainDrops")==drops,
            "Changing hair reset the stage");
        actor.SelectStyle(0);
        var body=actor.fabricRenderers[0];
        var blue=body.sharedMaterials;
        nav.Find("Outfit/白装").GetComponent<Button>().onClick.Invoke();
        Require(actor.WearingWhite && actor.longHair.enabled && actor.StyleIndex==0 &&
            camera.transform.position==position && camera.transform.rotation==rotation && toggle.isOn &&
            Shader.GetGlobalVector("_RainDrops")==drops && body.sharedMaterials.SequenceEqual(actor.whiteOutfit),
            "White outfit did not preserve the stage");
        for(int i=0;i<blue.Length;i++)
        {
            var white=actor.whiteOutfit[i];
            Require(white.shader==blue[i].shader && white.GetTexture("_MainTex") &&
                white.GetTexture("_MainTex")!=blue[i].GetTexture("_MainTex") &&
                white.GetTexture("_MTSpecularRamp")==blue[i].GetTexture("_MTSpecularRamp") &&
                white.GetVector("_WardrobeFill")==blue[i].GetVector("_WardrobeFill") &&
                white.GetTexture("_LightMapTex")==blue[i].GetTexture("_LightMapTex"),"Invalid white outfit slot "+i);
        }
        nav.Find("Hairstyle/短发").GetComponent<Button>().onClick.Invoke();
        actor.SelectStyle(-1);
        Require(!actor.longHair.enabled && body.sharedMaterials.SequenceEqual(actor.whiteOutfit),"White outfit lost on style change");
        nav.Find("Outfit/白装").GetComponent<Button>().onClick.Invoke();
        Require(actor.longHair.enabled,"Expected white outfit to recall long hair");
        Debug.Log("FURINA_OUTFIT PASS both hair lengths, materials, camera, style and rain");
        rain.Find("恢复默认").GetComponent<Button>().onClick.Invoke();
        Require(sliders.All(s=>s.value==100) && Shader.GetGlobalVector("_RainSurface")==new Vector4(1,1,1,0),
            "Rain reset failed");
        nav.Find("雨滴/Settings").GetComponent<Button>().onClick.Invoke();
        toggle.isOn=false;
        Debug.Log("FURINA_CONTROLS PASS hair, camera, style, six rain controls and reset");
    }

    static Vector2 TestLongHair(StarRailWardrobeActor actor)
    {
        var cloth=actor.Stockings;
        var last=Vector2.zero;
        void Step(){actor.Tick(1f/60);cloth.body.Tick(1f/60);}
        foreach(var side in new[]{"L","R"})
        {
            var tip=actor.longHair.bones.Single(t=>t.name=="+HairB "+side+" A54");
            var center=(Vector2)camera.WorldToScreenPoint(tip.position);
            bool found=false;
            for(int i=-4;i<=4 && !found;i++)
            for(int j=-4;j<=4;j++)
            {
                var pixel=center+new Vector2(i,j)*camera.pixelHeight*.006f;
                var hit=cloth.Pick(pixel);
                if(hit.part?.renderer!=actor.longHair || !actor.TryBegin(camera,pixel))continue;
                last=pixel;
                var target=pixel+Vector2.right*(side=="L"?-80:80);
                actor.Drag(target,true);
                for(int k=0;k<24;k++)Step();
                float shift=Vector3.Distance(cloth.body.Contact,hit.world);
                actor.Drag(target,false);
                for(int k=0;k<140;k++)Step();
                float error=Vector3.Distance(cloth.body.Contact,hit.world);
                Require(shift>.005f && error<.004f && !cloth.Held,"Long lock drag failed "+side+" shift="+shift+" error="+error);
                Debug.Log("FURINA_LOCK PASS "+side+" shift="+shift+" error="+error);
                found=true;
                break;
            }
            Require(found,"Missing hair hits on "+side);
        }
        var wind=typeof(CharacterDrag).GetProperty("OutfitWind",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var tails=actor.longHair.bones.Where(t=>t.name.EndsWith(" A54")).ToArray();
        var root=actor.transform;
        var rotation=root.localRotation;
        var rest=tails.Select(t=>root.InverseTransformPoint(t.position)).ToArray();
        wind.SetValue(cloth.body,1f);
        for(int i=0;i<65;i++)Step();
        Require(tails.Length==2 && tails.Select((t,i)=>Vector3.Distance(rest[i],root.InverseTransformPoint(t.position))).All(d=>d>.003f),
            "Wind did not reach both long hair chains");
        wind.SetValue(cloth.body,0f);
        for(int i=1;i<=60;i++)
        {
            float yaw=90*Mathf.Sin(i*Mathf.PI/30);
            root.localRotation=Quaternion.AngleAxis(yaw,Vector3.up)*rotation;
            Step();
            foreach(var tail in tails)
                Require(root.InverseTransformPoint(tail.position).z < -.16f,"Hair swung through torso at frame "+i);
        }
        root.localRotation=rotation;
        for(int i=0;i<150;i++)Step();
        Require(tails.Select((t,i)=>Vector3.Distance(rest[i],root.InverseTransformPoint(t.position))).All(d=>d<.004f),
            "Long hair did not settle after turning");
        Debug.Log("FURINA_MOTION PASS wind, turn, clearance and recovery");
        return last;
    }

    static void TestBraidTurn(StarRailWardrobeActor actor,SkinnedMeshRenderer renderer)
    {
        var root=actor.transform;
        var rotation=root.localRotation;
        var tip=renderer.bones.First(t=>t.name=="+HairB L B06");
        var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>();
        var recalculate=skins.Select(s=>s.forceMatrixRecalculationPerRender).ToArray();
        void Step(){actor.Tick(1f/60);actor.Stockings.body.Tick(1f/60);}
        for(int i=0;i<60;i++)Step();
        var rest=root.InverseTransformPoint(tip.position);
        try
        {
            foreach(var skin in skins)skin.forceMatrixRecalculationPerRender=true;
            for(int i=1;i<=135;i++)
            {
                root.localRotation=Quaternion.AngleAxis(60*Mathf.Clamp01(i/15f),Vector3.up)*rotation;
                Step();
                if(i==15||i==22||i==35||i==135)
                {
                    float lag=Vector3.Distance(rest,root.InverseTransformPoint(tip.position));
                    Debug.Log("RAIDEN_BRAID frame="+i+" lag="+lag);
                    if(i==35)Require(lag>.04f && lag<.2f,"Braid lost its follow-through");
                    if(i==135)Require(lag<.0025f,"Braid failed to settle");
                    Capture(camera,"turn"+i,576,768);
                }
            }
            TestRaidenSpin(actor,renderer);
        }
        finally
        {
            root.localRotation=rotation;
            for(int k=0;k<skins.Length;k++)skins[k].forceMatrixRecalculationPerRender=recalculate[k];
            actor.CancelGrip();
            for(int i=0;i<120;i++)Step();
        }
    }

    // Sweep both directions at 420 degrees/s. Check the posed surfaces, since
    // an unobstructed joint does not imply clearance for the skinned strands.
    static void TestRaidenSpin(StarRailWardrobeActor actor, SkinnedMeshRenderer skin)
    {
        var root=actor.transform;
        var start=root.localRotation;
        var mesh=skin.sharedMesh;
        var bones=skin.bones;
        var groups=mesh.boneWeights.Select(w=>bones[w.boneIndex0].name).ToArray();
        var indices=mesh.triangles;
        var pose=new Mesh();
        var vertices=new List<Vector3>(mesh.vertexCount);
        var chest=new List<int>();
        var panels=new List<int>();
        var front=new List<int>();
        var back=new List<int>();
        var cuffs=new List<int>();
        var torso=groups.Select(n=>n.StartsWith("+Breast") || n=="Bip001 Spine2").ToArray();
        var panel=groups.Select(n=>n.StartsWith("+SleeveB")).ToArray();
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(torso[a]&&torso[b]&&torso[c])chest.Add(i);
            if(panel[a]&&panel[b]&&panel[c])panels.Add(i);
        }
        for(int i=0;i<groups.Length;i++)
        {
            string name=groups[i];
            if(name.StartsWith("+HairS L"))front.Add(i);
            if(name.StartsWith("+HairB L"))back.Add(i);
            if(name.StartsWith("+ForearmArmTwist"))cuffs.Add(i);
        }
        Require(front.Count>0 && back.Count>0 && cuffs.Count>0 && chest.Count>0 && panels.Count>0,"Missing Raiden contact regions");
        var rest=new Vector3[groups.Length];
        var local=new Vector3[groups.Length];
        var samples=front.Concat(back).Concat(cuffs).Concat(chest.Concat(panels)
            .SelectMany(i=>new[]{indices[i],indices[i+1],indices[i+2]})).Distinct().ToArray();
        float cuffDrift=0, panelDrift=0;
        try
        {
            for(int frame=0;frame<=84;frame++)
            {
                float yaw=frame<=24?7*frame:frame<=60?168-7*(frame-24):-84+7*(frame-60);
                root.localRotation=Quaternion.AngleAxis(yaw,Vector3.up)*start;
                actor.Tick(1f/60);
                actor.Stockings.body.Tick(1f/60);
                skin.BakeMesh(pose);
                pose.GetVertices(vertices);
                var map=root.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                foreach(int k in samples)local[k]=map.MultiplyPoint3x4(vertices[k]);
                if(frame==0)local.CopyTo(rest,0);
                foreach(int k in cuffs)cuffDrift=Mathf.Max(cuffDrift,Vector3.Distance(rest[k],local[k]));
                foreach(int i in panels)
                    for(int k=i;k<i+3;k++)
                        panelDrift=Mathf.Max(panelDrift,Vector3.Distance(rest[indices[k]],local[indices[k]]));
                Check(front,chest,1,frame);
                Check(back,panels,-1,frame);
            }
            Require(panelDrift<.003f && cuffDrift<.008f,"Excessive panel or cuff motion");
            Debug.Log($"RAIDEN_SPIN PASS frames=85 panel={panelDrift:F5} cuff={cuffDrift:F5}");
        }
        finally
        {
            root.localRotation=start;
            UnityEngine.Object.DestroyImmediate(pose);
        }

        void Check(List<int> hairs,List<int> faces,int side,int frame)
        {
            var candidates=new List<Vector3>(hairs.Count);
            foreach(int k in hairs)
                if(local[k].y<(side>0?1.47f:1.32f))candidates.Add(local[k]);
            foreach(int i in faces)
            {
                Vector3 a=local[indices[i]],b=local[indices[i+1]],c=local[indices[i+2]];
                Vector3 u=b-a,v=c-a;
                float det=u.x*v.y-v.x*u.y;
                if(Mathf.Abs(det)<1e-9f)continue;
                float low=Mathf.Min(a.y,Mathf.Min(b.y,c.y)), high=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                foreach(var point in candidates)
                {
                    if(point.y<low || point.y>high)continue;
                    Vector3 d=point-a;
                    float s=(d.x*v.y-d.y*v.x)/det;
                    if(s<0 || s>1)continue;
                    float t=(u.x*d.y-u.y*d.x)/det;
                    if(t<0 || s+t>1)continue;
                    float overlap=(s*u.z+t*v.z-d.z)*side;
                    if(overlap>.001f)throw new InvalidOperationException($"Hair {point} crossed face {i} by {overlap:F4} on frame {frame}");
                }
            }
        }
    }

    // Find exposed points using the same skin and ray query as the player.
    // In particular, the screen centre must not pick the long hair through the face.
    static void TestOutfit(StarRailWardrobeActor actor, Camera view)
    {
        int style=actor.StyleIndex;
        var cloth=actor.Stockings;
        var mesh=actor.fabricRenderers[0];
        var bones=mesh.bones;
        var w=mesh.sharedMesh.boneWeights;
        var pose=new Mesh();
        var start=view.transform.position;
        var rot=view.transform.rotation;
        int passed=0;
        try
        {
            actor.SelectStyle(-1);
            // Cancel clears additive transforms. Compare to the solved resting
            // contact, including the clearance between the front lock and chest.
            void RestStep(){actor.Tick(1f/60);cloth.body.Tick(1f/60);}
            RestStep();
            mesh.BakeMesh(pose);
            var points=pose.vertices;
            var pivot=actor.transform.position+Vector3.up*.88f;
            bool raiden=actor.characterId=="Raiden";
            bool furina=actor.characterId=="Furina";
            var targets=furina ? new[]{"+Fringe CF","+HairS L","+HairS R","+HemB L","+BowknotF"} :
                raiden ? new[]{"+Fringe CF","+HairB L B0","+HairS L","+HairS R","+HemB L","+ForearmArmTwist R","+BowknotB"} :
                new[]{"+Fringe CF","+HairS L A6","+HairB L A55","+EardropS R","+HemF L","+SkirtS R B54",
                "+SleeveB L","+ForearmArmTwist R","+ArmLetsS L","+BowknotS R","+PendantF","+LegBagS L","+LetF R"};
            foreach(var key in targets)
            {
                var candidates=Enumerable.Range(0,w.Length).Where(i=>bones[w[i].boneIndex0].name.StartsWith(key))
                    .OrderByDescending(i=>w[i].weight0).ToArray();
                bool found=false;
                Vector2 pixel=default;
                StockingSurface.Hit hit=default;
                int angle=0;
                foreach(int yaw in new[]{0,180,75,-75,145,-145})
                {
                    var turn=Quaternion.AngleAxis(yaw,Vector3.up);
                    view.transform.SetPositionAndRotation(pivot+turn*(start-pivot),turn*rot);
                    angle=yaw;
                    for(int k=0;k<candidates.Length;k+=Math.Max(1,candidates.Length/25))
                    {
                        int id=candidates[k];
                        var target=mesh.transform.TransformPoint(points[id]);
                        pixel=view.WorldToScreenPoint(target);
                        hit=cloth.Pick(pixel);
                        if(!cloth.CanGrab(hit)||hit.cloth||hit.hem||Vector3.Distance(hit.world,target)>.004f)continue;
                        bool exact=false;
                        for(int n=0;n<3;n++)
                        {
                            var b=w[hit.part.triangles[hit.triangle+n]];
                            if(hit.bary[n]>.28f && bones[b.boneIndex0].name.StartsWith(key))exact=true;
                        }
                        if(exact){found=true;break;}
                    }
                    if(found)break;
                }
                if(!found){Debug.Log("SOFT_MISSING "+key+" n="+candidates.Length);continue;}
                Require(actor.TryBegin(view,pixel)&&cloth.body.Held,"Outfit grab "+key);
                var delta=view.transform.right*(pixel.x>view.pixelWidth*.5f?.17f:-.17f)+Vector3.up*.053f;
                var pointer=view.WorldToScreenPoint(hit.world+delta);
                actor.Drag(pointer,true);
                void Step(float dt){actor.Tick(dt);cloth.body.Tick(dt);}
                for(int n=0;n<24;n++)Step(1f/60);
                if(raiden && key=="+Fringe CF")
                {
                    var recalculate=mesh.forceMatrixRecalculationPerRender;
                    var position=view.transform.position;
                    mesh.forceMatrixRecalculationPerRender=true;
                    view.transform.position=actor.head.position+Vector3.up*.069f-view.transform.forward*(.205f/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f));
                    Capture(view,"fringe",512,512);
                    view.transform.position=position;
                    mesh.forceMatrixRecalculationPerRender=recalculate;
                }
                var moved=cloth.body.Contact;
                actor.Drag(pointer,false);
                for(int n=0;n<100;n++)Step(n%2==0?.027f:.012f);
                var distance=Vector3.Distance(moved,hit.world);
                var error=Vector3.Distance(cloth.body.Contact,hit.world);
                Debug.Log($"SOFT_DRAG {key} yaw={angle} pixel={pixel.x/view.pixelWidth:F4},{1-pixel.y/view.pixelHeight:F4} distance={distance:F5} error={error:F6}");
                if(distance>.001f && distance<.59f && error<.0025f && !cloth.Held)passed++;
                actor.CancelGrip();
                RestStep();
            }
            Require(passed==targets.Length,"Incomplete secondary motion "+passed+"/"+targets.Length);
            // Verify both the paused pose and the dynamic wind channel without
            // involving the main camera's other actor.
            var tail=bones.First(t=>t.name==(furina?"+HairS L B32":raiden?"+HairB L B06":"+HairB L A55"));
            var edge=bones.First(t=>t.name==(furina?"+HemB L A75":raiden?"+HemB L B05":"+SkirtS L B54"));
            var rest=tail.position;
            var hem=edge.position;
            var wind=typeof(CharacterDrag).GetProperty("OutfitWind",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            wind.SetValue(cloth.body,1f);
            for(int n=0;n<46;n++){actor.Tick(.016f);cloth.body.Tick(.016f);}
            Require((tail.position-rest).magnitude>.002f && (edge.position-hem).magnitude>.002f,"Wind did not reach hair and skirt");
            wind.SetValue(cloth.body,0f);
            Debug.Log("SOFT_ALL PASS "+passed+" and wind");
        }
        finally
        {
            actor.CancelGrip();
            actor.SelectStyle(style);
            view.transform.SetPositionAndRotation(start,rot);
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    static void TestFabric(StarRailWardrobeActor actor,Camera camera)
    {
        var cloth=actor.Stockings;
        var renderer=actor.fabricRenderers.Single();
        var block=new MaterialPropertyBlock();
        var points=new Dictionary<string,Vector2>();
        var bounds=renderer.bounds;
        float height=camera.pixelHeight;
        void Step(Vector2 pixel)
        {
            // Match CameraController. Repeated steps in one editor frame
            // must first remove the previous procedural leg reaction.
            actor.Tick(1f/60);
            cloth.Update(pixel,false);
        }
        for(float v=.1f;v<.64f;v+=.005f)
        {
            for(float x=-.12f;x<.12f;x+=.006f)
            {
                var pixel=new Vector2(camera.pixelWidth*.5f+x*height,v*height);
                var hit=cloth.Pick(pixel);
                if(!hit.cloth)continue;
                var key=hit.bind.w<0?"L":"R";
                if(hit.hem) points["hem"]=pixel;
                else if(hit.bind.y>.28f && hit.bind.y<.37f &&
                    (!points.TryGetValue(key,out var last) || Mathf.Abs(pixel.x-camera.pixelWidth*.5f)>Mathf.Abs(last.x-camera.pixelWidth*.5f)))
                    points[key]=pixel;
            }
            if(points.Count==3) break;
        }
        Require(points.Count==3,"Incomplete fabric picking "+string.Join(",",points.Keys)+" screen "+camera.pixelWidth+"x"+camera.pixelHeight+" "+bounds);
        var start=points["hem"];
        Require(actor.TryBegin(camera,start),"Cuff pick failed");
        var moved=start+Vector2.down*height*.11f;
        for(int i=0;i<10;i++) { actor.Drag(moved,true); Step(moved); }
        renderer.GetPropertyBlock(block);
        Require(block.GetVector("_HoseHemOffset").sqrMagnitude>1e-6f || block.GetVector("_HoseHemGrip").z!=0,"Cuff did not move");
        actor.Drag(moved,false);
        cloth.Cancel();
        actor.SelectStyle(Array.FindIndex(actor.Styles, x=>x.pattern==KnitPattern.Plain));
        foreach(var side in new[]{"L","R"})
        {
            start=points[side];
            Require(actor.TryBegin(camera,start),"Fabric hit failed");
            var delta=Vector2.right*height*(start.x<camera.pixelWidth*.5f?-.035f:.035f);
            var previousStep=Time.captureDeltaTime;
            var home=camera.transform.position;
            try
            {
                Time.captureDeltaTime=1f/60;
                var point=cloth.Pick(start).world;
                void CloseUp(string id)
                {
                    camera.transform.position=point-camera.transform.forward*(.145f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
                    Capture(camera,"drape"+side+id,760,640);
                    camera.transform.position=home;
                }
                var target=start+.72f*delta;
                for(int n=1;n<=24;n++)
                {
                    var cursor=Vector2.Lerp(start,target,n/8f);
                    actor.Drag(cursor,true);
                    Step(cursor);
                    if(n==8) CloseUp("rising");
                }
                CloseUp("held");
                renderer.GetPropertyBlock(block);
                float lifted=block.GetFloat("_KnitRelease");
                Require(cloth.Held && cloth.Count==0 && lifted>.05f,"Light pull detached or ruptured incorrectly "+lifted);
                actor.Drag(target,false);
                Step(target);
                renderer.GetPropertyBlock(block);
                Require(block.GetFloat("_KnitRelease")>.01f,"Release snapped in one frame");
                for(int n=2;n<=52;n++)
                {
                    Step(target);
                    if(n==5) CloseUp("return");
                }
                renderer.GetPropertyBlock(block);
                Require(!cloth.Held && cloth.Count==0 && block.GetFloat("_KnitEnabled")==0,"Release did not settle");
                Debug.Log(actor.characterId+" DRAPE PASS "+side+" lift="+lifted+" settled without damage");
                // Move slightly inside the silhouette for the destructive tug.
                start-=delta*.15f;
                Require(cloth.Pick(start).cloth && actor.TryBegin(camera,start),"Re-grip failed");
            }
            finally { Time.captureDeltaTime=previousStep; camera.transform.position=home; }
            actor.Drag(start+delta,true);
            Step(start+delta);
            renderer.GetPropertyBlock(block);
            Require(block.GetVector("_KnitPull").x>0,"Shared pinch did not start");
            actor.Drag(start+delta*10,true);
            Step(start+delta*10);
            actor.Drag(start,false);
            Require(cloth.Count>0,"Tear did not register");
            if(side=="L") cloth.Undo();
            else
            {
                var style = actor.StyleIndex;
                actor.SelectStyle(-1);
                actor.CancelGrip();
                renderer.GetPropertyBlock(block);
                Require(!actor.WearingStockings && !cloth.Pick(start).cloth && block.GetFloat("_KnitEnabled")==0 &&
                    block.GetVector("_Hose").y==0,"Deselected stockings still active");
                Require(!renderer.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"Threads visible through original outfit");
                actor.SelectStyle(style);
                Require(renderer.HasPropertyBlock(),"Stockings did not reappear");
                cloth.Repair();
            }
            Require(cloth.Count==0,"Damage did not clear");
        }
        Debug.Log(actor.characterId+" FABRIC_RAYCAST PASS both sides, cuff, stretch, tear, undo, repair");
    }
    static void Capture(Camera camera,string id,int width,int height,string directory="Logs")
    {
        var previous=camera.targetTexture;var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(directory,(ActorId=="Furina" ? "silk-furina-" : IsRaiden ? "silk-raiden-" : "silk-yae-")+id+".png"),tex.EncodeToPNG());
        }
        finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        EditorSettings.enterPlayModeOptionsEnabled=SessionState.GetBool(Key+".previousOptions",true);
        EditorApplication.Exit(code);
    }
}
