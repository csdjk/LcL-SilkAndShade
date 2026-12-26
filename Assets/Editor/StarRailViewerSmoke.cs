using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class StarRailViewerSmoke
{
    const string Key = "StarRailViewerSmoke";
    static readonly string lightingPass = Environment.GetEnvironmentVariable("SILK_LIGHTING_PASS");
    static readonly string output = string.IsNullOrEmpty(lightingPass) ? "Logs/StarRailRig" :
        "Logs/StarRailLight/" + lightingPass;
    static int stage, frame;
    static double deadline;
    static string runtimeError;
    static RenderPipelineAsset originalGraphics, originalQuality;
    static Volume originalVolume;
    static Canvas originalWardrobe;
    static Camera originalCamera;
    static Vector3 originalCameraPosition;
    static Quaternion originalCameraRotation, originalActorRotation;
    static GameObject originalStage;
    static Color originalBackground;
    static StarRailViewerSmoke()
    {
        if (SessionState.GetBool(Key, false))
        {
            deadline = EditorApplication.timeSinceStartup + 60;
            Application.logMessageReceived += ObserveLog;
            EditorApplication.update += Tick;
        }
    }

    public static void BakeAndRun()
    {
        StarRailWardrobeBake.Run();
        Run();
    }

    public static void Run()
    {
        Directory.CreateDirectory(output);
        SessionState.SetBool(Key + ".previousOptions", EditorSettings.enterPlayModeOptionsEnabled);
        EditorSettings.enterPlayModeOptionsEnabled = false;
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key, true);
        deadline = EditorApplication.timeSinceStartup + 180;
        Application.logMessageReceived -= ObserveLog;
        Application.logMessageReceived += ObserveLog;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void ObserveLog(string message, string stack, LogType type)
    {
        if (EditorApplication.isPlaying && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            runtimeError = message + "\n" + stack;
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Viewer smoke stage " + stage);
            if (!EditorApplication.isPlaying || Time.frameCount < 3) return;
            if (runtimeError != null) throw new InvalidOperationException(runtimeError);
            var controller = UnityEngine.Object.FindObjectOfType<CameraController>();
            Require(controller, "Main camera controller missing");
            var old = controller.rotateObject.Find("keQing2");
            Require(old, "Default character missing");
            if (stage == 0)
            {
                Require(old.gameObject.activeInHierarchy, "Keqing default must remain active");
                var roster = GameObject.Find("CharacterRoster");
                Require(roster && roster.GetComponentsInChildren<Button>().Length >= 3, "Character selection UI missing");
                originalGraphics = GraphicsSettings.renderPipelineAsset;
                originalQuality = QualitySettings.renderPipeline;
                originalCamera = controller.GetComponent<Camera>();
                originalCameraPosition = originalCamera.transform.position;
                originalCameraRotation = originalCamera.transform.rotation;
                originalActorRotation = old.localRotation;
                originalBackground = originalCamera.backgroundColor;
                originalVolume = GameObject.Find("Global Volume").GetComponent<Volume>();
                originalStage = controller.rotateObject.gameObject;
                originalWardrobe = GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
                Require(originalWardrobe && roster.transform.IsChildOf(originalWardrobe.transform), "Roster should share wardrobe canvas");
                foreach (var id in new[]{"Keqing","HuangQuan","JinLiu"})
                {
                    var portrait = roster.transform.Find(id + "/Portrait");
                    Require(portrait && portrait.GetComponent<Image>() && portrait.GetComponent<Image>().sprite, "Missing round portrait: " + id);
                }
                var font = Resources.Load<Font>("Stockings/KeqingUI");
                Require(font && "刻晴黄泉镜流丝袜过膝加载角色光照环境暂停待机".All(c => font.HasCharacter(c)), "UI font incomplete");
                roster.transform.Find("HuangQuan").GetComponent<Button>().onClick.Invoke();
                stage = 1;
                return;
            }
            var actor = UnityEngine.Object.FindObjectOfType<StarRailWardrobeActor>();
            if (stage == 1 || stage == 2)
            {
                string id = stage == 1 ? "HuangQuan" : "JinLiu";
                if (!actor || actor.characterId != id || Time.frameCount < frame+4) return;
                Require(!old.gameObject.activeInHierarchy, "Default actor must not remain visible");
                Require(UnityEngine.Object.FindObjectsOfType<StarRailWardrobeActor>().Length == 1, "More than one active alternate");
                var camera = controller.GetComponent<Camera>();
                AssertShared(controller);
                var reflection = UnityEngine.Object.FindObjectOfType<PlanerReflection>();
                Require(reflection && actor.GetComponentsInChildren<Renderer>(true).All(r =>
                    (reflection.settings.reflectLayers.value & (1 << r.gameObject.layer)) != 0),
                    "Character not included in shared planar reflection");
                Debug.Log("SHARED_REFLECTION_LAYER PASS " + id);
                Require(Vector3.Distance(actor.transform.position, old.position) < .001f &&
                    Quaternion.Angle(actor.transform.localRotation, originalActorRotation) < .01f,
                    "Shared actor transform mismatch");
                var root = originalWardrobe.transform.Find("Wardrobe");
                var navigation = root.Find("Navigation");
                Require(navigation.Find("光照").gameObject.activeInHierarchy && navigation.Find("环境").gameObject.activeInHierarchy &&
                    !navigation.Find("内裤").gameObject.activeSelf, "Shared tabs are not correctly visible");
                var stylesPanel = root.Find("Styles");
                if (!stylesPanel.gameObject.activeSelf) navigation.Find("丝袜").GetComponent<Button>().onClick.Invoke();
                Require(stylesPanel.gameObject.activeInHierarchy, "Shared style panel did not open");
                Require(!stylesPanel.Find("原始服装"), "Unexpected third style filter");
                var shader = actor.fabricRenderers[0].sharedMaterial.shader;
                foreach (var candidate in new[] { shader, actor.fabricShader })
                    Require(candidate && candidate.FindPropertyIndex("_ES_HeightLerpBottomColor") < 0 &&
                        candidate.FindPropertyIndex("_CharaWorldSpaceOffset") < 0, "Height tint still enabled on " + id);
                Require(shader.name == "LcL/StarRail/ToonBody" && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Original material shader invalid: " + shader.name);
                Require(actor.transform.Find("Face2").GetComponent<SkinnedMeshRenderer>().sharedMaterial.shader.name == "LcL/StarRail/ToonFace2",
                    "Original Face2 material not applied");
                Require(actor.Idle && actor.WearingStockings && actor.Styles[actor.StyleIndex].pattern==KnitPattern.Plain,"Default idle/knit missing");
                foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                    skin.forceMatrixRecalculationPerRender = true;
                Require(actor.knitMaterial.GetFloat("_MainTexAlphaUse")==0,"Star Rail alpha overrides the knit shader");
                var arm=actor.idleArms[0];
                var startArm=arm.localRotation;
                for (int j=0;j<55;j++) { actor.Tick(1f/60); actor.Stockings.body.Tick(1f/60); }
                Require(Quaternion.Angle(startArm,arm.localRotation)>.1f,"Idle did not reach the shoulders");
                Capture(camera,id+"-idle",768,1024);
                var moving=arm.localRotation;
                actor.ToggleIdle();
                actor.Tick(1f/60);
                Require(Quaternion.Angle(arm.localRotation,moving)<.1f,"Pause snapped to rest");
                for (int j=0;j<20;j++) { actor.Tick(1f/60); actor.Stockings.body.Tick(1f/60); }
                actor.CancelGrip();
                Require(Quaternion.Angle(arm.localRotation,Quaternion.identity)<.01f,"Shoulder rest pose failed");
                if (!string.IsNullOrEmpty(lightingPass)) CaptureLighting(camera,actor);
                TestOutfit(actor,camera);
                CompareOriginal(camera, actor);
                int style = Array.FindIndex(actor.Styles, x => x.HasHem);
                Require(style >= 0, "Hem style missing");
                var styleButton = stylesPanel.Find("Styles viewport/Styles content/" + actor.Styles[style].title).GetComponent<Button>();
                styleButton.onClick.Invoke();
                Require(actor.StyleIndex == style && actor.fabricRenderers[0].sharedMaterials[actor.stockingSlot] == actor.knitMaterial, "Shared fabric control not selected");
                stylesPanel.Find("Sheen").GetComponent<Slider>().value = .7f;
                Require(Mathf.Abs(actor.Gloss - .7f) < .001f, "Shared gloss slider did not apply");
                var lookBlock = new MaterialPropertyBlock();
                actor.fabricRenderers[0].GetPropertyBlock(lookBlock);
                Require(lookBlock.GetVector("_SRLook").x > .99f &&
                    !ShaderUtil.ShaderHasError(actor.fabricRenderers[0].sharedMaterial.shader),
                    "Interactive fabric lost the calibrated look");
                Capture(camera,id+"-fabric",768,1024);
                var savedPosition=camera.transform.position;
                camera.transform.position=actor.transform.position+Vector3.up*.72f-camera.transform.forward*(.23f/Mathf.Tan(.5f*camera.fieldOfView*Mathf.Deg2Rad));
                WriteCapture(camera,id+"-cuff",900,760);
                camera.transform.position=savedPosition;
                TestDrag(actor, camera);
                foreach (int preset in Enumerable.Range(0,actor.Styles.Length))
                {
                    actor.SelectStyle(preset);
                    actor.fabricRenderers[0].GetPropertyBlock(lookBlock,actor.stockingSlot);
                    Require(lookBlock.GetVector("_Hose").x==(int)actor.Styles[preset].pattern &&
                        lookBlock.GetTexture("_FiberTile") && lookBlock.GetTexture("_HosePattern"),"Missing weave preset "+preset);
                }
                Debug.Log($"STAR_RAIL_STYLES PASS {id} count={actor.Styles.Length}");
                stylesPanel.Find("Styles viewport/Styles content/" + actor.Styles[actor.StyleIndex].title).GetComponent<Button>().onClick.Invoke();
                Require(!stylesPanel.Find("Sheen").GetComponent<Slider>().interactable, "Gloss active without stockings");
                Require(actor.StyleIndex == -1 && actor.fabricRenderers[0].sharedMaterials[actor.stockingSlot].shader == shader, "Original material not restored");
                navigation.Find("光照").GetComponent<Button>().onClick.Invoke();
                Require(root.Find("Lighting").gameObject.activeSelf, "Shared lighting panel not available");
                navigation.Find("环境").GetComponent<Button>().onClick.Invoke();
                Require(root.Find("Ambience").gameObject.activeSelf, "Shared environment panel not available");
                navigation.Find("环境").GetComponent<Button>().onClick.Invoke();
                Debug.Log("STAR_RAIL_VIEWER PASS " + id);
                originalWardrobe.transform.Find("Wardrobe/CharacterRoster/" + (stage == 1 ? "JinLiu" : "YaeMiko")).GetComponent<Button>().onClick.Invoke();
                stage++;
                frame = Time.frameCount;
                return;
            }
            if (stage >= 3 && stage <= 5 && Time.frameCount > frame + 3)
            {
                string expected = stage==3 ? "YaeMiko" : stage==4 ? "HuangQuan" : "JinLiu";
                if (!actor || actor.characterId != expected) return;
                if (stage==3)
                {
                    Require(actor.WearingStockings && actor.Idle,"Yae state affected by captured outfits");
                    if (!string.IsNullOrEmpty(lightingPass))
                    {
                        actor.ToggleIdle();
                        CaptureLighting(originalCamera,actor);
                        actor.ToggleIdle();
                    }
                }
                else
                {
                    Require(actor.StyleIndex==-1 && !actor.Idle && !actor.Stockings.Held,"Wardrobe state lost on re-entry");
                    actor.ToggleIdle();
                    actor.SelectStyle(Array.FindIndex(actor.Styles,s=>s.HasHem));
                    Require(Mathf.Abs(actor.Gloss-.7f)<.001f,"Per-style gloss lost");
                }
                string next = stage==3 ? "HuangQuan" : stage==4 ? "JinLiu" : "Keqing";
                originalWardrobe.transform.Find("Wardrobe/CharacterRoster/"+next).GetComponent<Button>().onClick.Invoke();
                Debug.Log("STAR_RAIL_REVISIT PASS "+expected);
                stage++;
                frame=Time.frameCount;
                return;
            }
            if (stage == 6 && Time.frameCount > frame + 3)
            {
                if (actor) return;
                Require(old.gameObject.activeInHierarchy, "Keqing failed to restore");
                AssertShared(controller);
                Require(originalWardrobe.transform.Find("Wardrobe/Navigation/内裤").gameObject.activeSelf,
                    "Keqing-specific tab did not restore");
                controller.ResetView();
                Debug.Log("STAR_RAIL_VIEWER PASS Keqing restored");
                Debug.Log("STAR_RAIL_VIEWER ALL PASS");
                Finish(0);
            }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            Finish(1);
        }
    }

    static void AssertShared(CameraController controller)
    {
        Require(GraphicsSettings.renderPipelineAsset == originalGraphics && QualitySettings.renderPipeline == originalQuality,
            "Pipeline was changed instead of sharing Genshin");
        Require(controller.rotateObject.gameObject == originalStage && originalVolume && originalVolume.gameObject.activeInHierarchy,
            "Shared scene or post-processing volume changed");
        Require(controller.GetComponent<Camera>() == originalCamera &&
            Vector3.Distance(originalCamera.transform.position, originalCameraPosition) < .001f &&
            Quaternion.Angle(originalCamera.transform.rotation, originalCameraRotation) < .01f &&
            originalCamera.backgroundColor == originalBackground, "Shared camera changed");
        Require(originalWardrobe && originalWardrobe.gameObject.activeInHierarchy &&
            GameObject.Find("WardrobeCanvas") == originalWardrobe.gameObject, "Shared wardrobe recreated or hidden");
        Debug.Log("SHARED_SCENE_UI PASS");
    }

    static void TestOutfit(StarRailWardrobeActor actor, Camera view)
    {
        var cloth = actor.Stockings;
        var pose = new Mesh();
        var home = new Pose(view.transform.position,view.transform.rotation);
        var pivot = actor.transform.position + Vector3.up * .84f;
        var bones = actor.fabricRenderers[0].bones;
        var targets = new[] {"+HairB", "+HairS", "+Fringe", "+SkirtS", "+HemF", "+SleeveB", "+ForearmArmTwist", "+BowknotS", "+PendantF", "+EardropS", "+ArmLetsS", "+LegBagS", "+LetF"};
        var missing = new System.Collections.Generic.HashSet<string>(targets);
        void Step(int n)
        {
            for (int i=0;i<n;i++) { actor.Tick(1f/60); cloth.body.Tick(1f/60); }
        }
        try
        {
            actor.SelectStyle(-1);
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.name.StartsWith("Body") && !skin.name.StartsWith("Hair")) continue;
                skin.BakeMesh(pose);
                var vertices = pose.vertices;
                var weights = skin.sharedMesh.boneWeights;
                foreach (var target in targets)
                {
                    if (!missing.Contains(target)) continue;
                    var candidates = Enumerable.Range(0,vertices.Length)
                        .Where(i=>bones[weights[i].boneIndex0].name.StartsWith(target))
                        .OrderByDescending(i=>weights[i].weight0).ToArray();
                    if (candidates.Length==0) continue;
                    foreach (int angle in target=="+HairB" || target=="+SkirtS" ? new[]{180,140,-140,75,-75,0} : new[]{0,180,75,-75,140,-140})
                    {
                        var turn=Quaternion.AngleAxis(angle,Vector3.up);
                        view.transform.SetPositionAndRotation(pivot+turn*(home.position-pivot),turn*home.rotation);
                        for (int k=0;k<candidates.Length;k+=Math.Max(1,candidates.Length/60))
                        {
                            var world=skin.transform.TransformPoint(vertices[candidates[k]]);
                            Vector2 pixel=view.WorldToScreenPoint(world);
                            var hit=cloth.Pick(pixel);
                            if (!hit.hit || hit.part.renderer!=skin || !cloth.CanGrab(hit) ||
                                Vector3.Distance(hit.world,world)>.003f) continue;
                            if (!Enumerable.Range(0,3).Any(c=>hit.bary[c]>.28f &&
                                bones[weights[hit.part.triangles[hit.triangle+c]].boneIndex0].name.StartsWith(target))) continue;
                            Require(actor.TryBegin(view,pixel) && cloth.body.Held,target+" grab failed");
                            Vector2 drag=view.WorldToScreenPoint(hit.world+view.transform.right*.14f+Vector3.up*.12f);
                            actor.Drag(drag,true);
                            Step(26);
                            float travel=Vector3.Distance(hit.world,cloth.body.Contact);
                            if (target=="+SkirtS" || target=="+HairB") Capture(view,actor.characterId+"-"+target.Substring(1),768,1024);
                            actor.Drag(drag,false);
                            Step(120);
                            float error=Vector3.Distance(hit.world,cloth.body.Contact);
                            actor.CancelGrip();
                            Debug.Log($"STAR_RAIL_DRAG {actor.characterId} {target} travel={travel:F5} settled={error:F6}");
                            Require(travel<.6f && error<.0025f && !cloth.Held,"Unstable "+target);
                            if (travel<.001f) continue;
                            missing.Remove(target);
                            break;
                        }
                        if (!missing.Contains(target)) break;
                    }
                }
            }
            Require(missing.Count==0,"No visible drag response: "+string.Join(",",missing));
            var hair=bones.First(b=>b.name=="+HairB R A5");
            var skirt=bones.First(b=>b.name=="+SkirtS R A5");
            var a=hair.position; var b0=skirt.position;
            var wind=typeof(CharacterDrag).GetProperty("OutfitWind",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            wind.SetValue(cloth.body,1f);
            Step(60);
            Require(Vector3.Distance(a,hair.position)>.002f && Vector3.Distance(b0,skirt.position)>.002f,"Wind test failed");
            wind.SetValue(cloth.body,0f);
            Step(160);
            Debug.Log("STAR_RAIL_WIND PASS "+actor.characterId);
        }
        finally
        {
            actor.CancelGrip();
            view.transform.SetPositionAndRotation(home.position,home.rotation);
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    internal static void TestDrag(StarRailWardrobeActor actor, Camera camera)
    {
        var cloth=actor.Stockings;
        var body=actor.fabricRenderers.Single();
        var chart=new System.Collections.Generic.List<Vector4>();
        body.sharedMesh.GetUVs(2,chart);
        var pose=new Mesh();
        var block=new MaterialPropertyBlock();
        var dt=Time.captureDeltaTime;
        void Step(Vector2 pixel,int count)
        {
            for (int i=0;i<count;i++) { actor.Tick(1f/60); cloth.Update(pixel,false); }
            body.GetPropertyBlock(block,actor.stockingSlot);
        }
        Vector2 Pick(int sign,bool cuff)
        {
            body.BakeMesh(pose);
            var vertices=pose.vertices;
            float y=cuff ? .655f : actor.characterId=="HuangQuan" && sign>0 ? .647f : .596f;
            var candidates=Enumerable.Range(0,chart.Count).Where(i=>chart[i].w==sign && Mathf.Abs(chart[i].y-y)<.03f)
                .OrderBy(i=>Mathf.Abs(chart[i].y-y)+Mathf.Abs(chart[i].x-sign*.063f)*.35f-chart[i].z*.15f);
            foreach (var i in candidates.Take(1500))
            {
                Vector2 pixel=camera.WorldToScreenPoint(body.transform.TransformPoint(vertices[i]));
                var hit=cloth.Pick(pixel);
                if (hit.cloth && hit.hem==cuff && hit.bind.w*sign>.99f) return pixel;
            }
            throw new InvalidOperationException($"{actor.characterId} pick failed side={sign} cuff={cuff}");
        }
        try
        {
            Time.captureDeltaTime=1f/60;
            int high=Array.FindIndex(actor.Styles,s=>s.HasHem);
            int plain=Array.FindIndex(actor.Styles,s=>s.pattern==KnitPattern.Plain);
            foreach (int side in new[]{-1,1})
            {
                actor.SelectStyle(high);
                var start=Pick(side,true);
                Require(actor.TryBegin(camera,start),"Cuff grip failed");
                var end=start+Vector2.down*camera.pixelHeight*.045f;
                actor.Drag(end,true);
                Step(end,20);
                var offset=block.GetVector("_HoseHemOffset");
                Require(offset[side<0?0:1]<-.001f,"Cuff did not follow");
                actor.Drag(end,false);
                Step(end,32);
                actor.SelectStyle(plain);
                start=Pick(side,false);
                Require(actor.TryBegin(camera,start),"Fabric grip failed");
                var delta=Vector2.right*camera.pixelHeight*(start.x<camera.pixelWidth*.5f?-.022f:.022f);
                for (int n=1;n<=12;n++)
                {
                    end=start+delta*Mathf.Min(1,n/8f);
                    actor.Drag(end,true);
                    Step(end,1);
                }
                if (side<0)
                {
                    var home=camera.transform.position;
                    camera.transform.position=cloth.Pick(start).world-camera.transform.forward*(.19f/Mathf.Tan(.5f*camera.fieldOfView*Mathf.Deg2Rad));
                    Capture(camera,actor.characterId+"-pull",900,760);
                    camera.transform.position=home;
                }
                float lift=block.GetFloat("_KnitRelease");
                Require(cloth.Held && cloth.Count==0 && lift>.01f,"Light pull failed "+lift);
                actor.Drag(end,false);
                Step(end,60);
                Require(!cloth.Held && block.GetFloat("_KnitEnabled")==0,"Fabric failed to settle");
                start=Pick(side,false);
                Require(actor.TryBegin(camera,start),"Re-grip failed");
                actor.Drag(start+delta*15,true);
                Step(start+delta*15,8);
                actor.Drag(start,false);
                Require(cloth.Count==1 && block.GetFloat("_KnitEnabled")==1,"Tear failed");
                if (side<0) actor.UndoHem(); else actor.ResetFabric();
                Require(cloth.Count==0,"Repair failed");
                Debug.Log($"STAR_RAIL_FABRIC PASS {actor.characterId} side={side} hem={offset} lift={lift} tear and restore");
            }
        }
        finally
        {
            Time.captureDeltaTime=dt;
            actor.CancelGrip();
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    // Same pose and camera across Unity runs. Keep the production look fully
    // enabled on both sides, unlike the raw source check in CompareOriginal.
    static void CaptureLighting(Camera camera, StarRailWardrobeActor actor)
    {
        var light = UnityEngine.Object.FindObjectOfType<CharacterLight>();
        Require(light && light.lightComponent.isActiveAndEnabled,"No active character key light");
        var key = light.LightRotation;
        var origin = camera.transform.position;
        var pose = actor.transform.rotation;
        string id = actor.characterId;
        float halfAngle = camera.fieldOfView * .5f * Mathf.Deg2Rad;
        void Frame(float height, float halfSpan)
        {
            camera.transform.position = actor.transform.position + Vector3.up * height
                - camera.transform.forward * (halfSpan / Mathf.Tan(halfAngle));
        }
        try
        {
            actor.UpdateFace();
            Frame(.89f,1.03f);
            WriteCapture(camera,id+"-full",768,1024);
            Frame(1.32f,.50f);
            WriteCapture(camera,id+"-portrait",900,1000);
            actor.transform.rotation = Quaternion.AngleAxis(55,Vector3.up) * pose;
            actor.UpdateFace();
            WriteCapture(camera,id+"-side",900,1000);
            actor.transform.rotation = pose;
            actor.UpdateFace();
            light.LightRotation = Quaternion.LookRotation(-camera.transform.forward + Vector3.down*.42f + camera.transform.right*.35f);
            WriteCapture(camera,id+"-backlight",900,1000);
            Debug.Log($"STAR_RAIL_LIGHT {id} key={key.eulerAngles} back={light.LightRotation.eulerAngles} position={camera.transform.position} pose={pose.eulerAngles}");
        }
        finally
        {
            light.LightRotation = key;
            actor.transform.rotation = pose;
            actor.UpdateFace();
            camera.transform.position = origin;
        }
    }

    static void CompareOriginal(Camera camera, StarRailWardrobeActor actor)
    {
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        var actorRotation = actor.transform.rotation;
        var block = new MaterialPropertyBlock();
        var renderers = actor.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                bounds.Encapsulate(renderer.bounds);
            foreach (var mat in renderer.sharedMaterials)
                Require(mat && mat.shader.isSupported && !ShaderUtil.ShaderHasError(mat.shader),
                    "Star Rail look shader invalid: " + renderer.name);
        }
        var body = actor.fabricRenderers[0];
        body.GetPropertyBlock(block);
        Require(block.GetVector("_SRLook").x > .99f, "Look profile not enabled");
        var forward = camera.transform.forward;
        float distance = Mathf.Max(.8f, bounds.size.y * .60f / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f));
        Vector3 center = bounds.center;
        try
        {
            camera.transform.position = center - forward * distance;
            actor.SetLookStrength(0f);
            Capture(camera, actor.characterId + "-look-before", 768, 1024);
            actor.SetLookStrength(1f);
            Capture(camera, actor.characterId + "-look-after", 768, 1024);
            // Also inspect the face, hair and upper-body materials at close range.
            Vector3 upper = center + Vector3.up * bounds.size.y * .29f;
            camera.transform.position = upper - forward * distance * .47f;
            actor.SetLookStrength(0f);
            Capture(camera, actor.characterId + "-detail-before", 900, 900);
            actor.SetLookStrength(1f);
            Capture(camera, actor.characterId + "-detail-after", 900, 900);
            // The same light rig must remain responsive when the actor turns.
            actor.transform.rotation = Quaternion.AngleAxis(35, Vector3.up) * actorRotation;
            Capture(camera, actor.characterId + "-detail-side", 900, 900);
            Debug.Log("STAR_RAIL_LOOK_COMPARE PASS " + actor.characterId + " bounds=" + bounds.size);
        }
        finally
        {
            actor.transform.rotation = actorRotation;
            actor.SetLookStrength(1f);
            camera.transform.SetPositionAndRotation(position, rotation);
        }
    }

    static void Capture(Camera camera, string id, int width = 960, int height = 720)
    {
        if (string.IsNullOrEmpty(lightingPass)) WriteCapture(camera,id,width,height);
    }

    static void WriteCapture(Camera camera, string id, int width, int height)
    {
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(output, id + ".png"), tex.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(tex);
        }
    }

    static void Finish(int code)
    {
        SessionState.SetBool(Key, false);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= ObserveLog;
        EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(Key + ".previousOptions", true);
        EditorApplication.Exit(code);
    }
}
