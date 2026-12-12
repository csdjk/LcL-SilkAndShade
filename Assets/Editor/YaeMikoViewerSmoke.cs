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

    public static void Run()
    {
        WardrobeMaterialAudit.Run();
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
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Yae viewer stage "+stage);
            if(!EditorApplication.isPlaying||Time.frameCount<4)return;
            if(error!=null)throw new Exception(error);
            var controller=UnityEngine.Object.FindObjectOfType<CameraController>();
            Require(controller,"Camera controller missing");
            var roster=GameObject.Find("CharacterRoster");
            if(stage==0)
            {
                Require(roster&&roster.GetComponentsInChildren<Button>().Length==4,"Four-character roster missing");
                camera=controller.GetComponent<Camera>();
                original=controller.rotateObject.Find("keQing2").gameObject;
                originalRotation=original.transform.localRotation;
                pipeline=GraphicsSettings.renderPipelineAsset;
                quality=QualitySettings.renderPipeline;
                canvas=GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
                roster.transform.Find("YaeMiko").GetComponent<Button>().onClick.Invoke();
                stage=1;frame=Time.frameCount;return;
            }
            var actor=UnityEngine.Object.FindObjectOfType<StarRailWardrobeActor>();
            if(stage==1)
            {
                if(!actor||actor.characterId!="YaeMiko"||Time.frameCount<frame+4)return;
                Require(!original.activeInHierarchy&&actor.authoredRig&&actor.WearingStockings&&actor.Styles[actor.StyleIndex].pattern==KnitPattern.Plain,"Original outfit or actor state invalid");
                Require(pipeline==GraphicsSettings.renderPipelineAsset&&quality==QualitySettings.renderPipeline,"Shared render pipeline changed");
                Require(canvas&&canvas.gameObject.activeInHierarchy&&camera==controller.GetComponent<Camera>(),"Shared UI/camera missing");
                var renderer=actor.fabricRenderers.Single();
                Require(renderer.bones.Length>=100&&renderer.sharedMesh.boneWeights.Length==renderer.sharedMesh.vertexCount,"Authored skinning lost");
                if(actor.Idle)actor.ToggleIdle();
                var sharedMaterials=renderer.sharedMaterials;
                Require(sharedMaterials.All(m=>m&&m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader)),"Invalid Yae materials");
                var visible=actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
                Bounds bounds=visible[0].bounds;foreach(var r in visible)bounds.Encapsulate(r.bounds);
                var homePosition=camera.transform.position;var homeRotation=camera.transform.rotation;
                Vector3 forward=camera.transform.forward;
                float dist=bounds.size.y*.59f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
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
                camera.transform.position=bounds.center-forward*dist;
                Capture(camera,"wardrobe",768,1024);
                camera.transform.SetPositionAndRotation(homePosition,homeRotation);
                TestOutfit(actor,camera);
                TestFabric(actor,camera);
                styles.Find("原始服装").GetComponent<Button>().onClick.Invoke();
                Require(actor.StyleIndex==-1&&renderer.sharedMaterials.SequenceEqual(sharedMaterials),"Original outfit did not restore");
                Debug.Log("YAE_VIEWER PASS four-character roster, shared stage, rig, wardrobe, rendering");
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
                roster.transform.Find("YaeMiko").GetComponent<Button>().onClick.Invoke();
                stage=5;frame=Time.frameCount;return;
            }
            if(stage==5)
            {
                if(!actor||actor.characterId!="YaeMiko"||Time.frameCount<frame+3)return;
                Require(actor.StyleIndex==-1,"Returning to Yae lost outfit state");
                roster.transform.Find("Keqing").GetComponent<Button>().onClick.Invoke();
                stage=4;frame=Time.frameCount;return;
            }
            if(stage==4&&Time.frameCount>frame+3)
            {
                if(actor)return;
                Require(original.activeInHierarchy&&Quaternion.Angle(original.transform.localRotation,originalRotation)<.1f,"Default character failed to restore");
                Debug.Log("YAE_FOUR_CHARACTER_REGRESSION PASS");
                Finish(0);
            }
        }
        catch(Exception ex){Debug.LogException(ex);Finish(1);}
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
            mesh.BakeMesh(pose);
            var points=pose.vertices;
            var pivot=actor.transform.position+Vector3.up*.88f;
            var targets=new[]{"+Fringe CF","+HairS L A6","+HairB L A55","+EardropS R","+HemF L","+SkirtS R B54",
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
                var moved=cloth.body.Contact;
                actor.Drag(pointer,false);
                for(int n=0;n<100;n++)Step(n%2==0?.027f:.012f);
                var distance=Vector3.Distance(moved,hit.world);
                var error=Vector3.Distance(cloth.body.Contact,hit.world);
                Debug.Log($"SOFT_DRAG {key} yaw={angle} pixel={pixel.x/view.pixelWidth:F4},{1-pixel.y/view.pixelHeight:F4} distance={distance:F5} error={error:F6}");
                if(distance>.001f && distance<.59f && error<.0025f && !cloth.Held)passed++;
                actor.CancelGrip();
            }
            Require(passed==targets.Length,"Incomplete secondary motion "+passed+"/"+targets.Length);
            // Verify both the paused pose and the dynamic wind channel without
            // involving the main camera's other actor.
            var tail=bones.First(t=>t.name=="+HairB L A55");
            var edge=bones.First(t=>t.name=="+SkirtS L B54");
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
                Debug.Log("YAE_DRAPE PASS "+side+" lift="+lifted+" settled without damage");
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
                Require(!renderer.HasPropertyBlock() && !actor.WearingStockings,"Original outfit still has cloth");
                Require(!renderer.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"Threads visible through original outfit");
                actor.SelectStyle(style);
                Require(renderer.HasPropertyBlock(),"Stockings did not reappear");
                cloth.Repair();
            }
            Require(cloth.Count==0,"Damage did not clear");
        }
        Debug.Log("YAE_FABRIC_RAYCAST PASS both sides, cuff, stretch, tear, undo, repair");
    }
    static void Capture(Camera camera,string id,int width,int height)
    {
        var previous=camera.targetTexture;var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
            File.WriteAllBytes("Logs/silk-yae-"+id+".png",tex.EncodeToPNG());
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
