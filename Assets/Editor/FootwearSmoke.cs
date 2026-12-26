using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class FootwearSmoke
{
    const string Key="Silk.Footwear.Check";
    static readonly bool SandalStudy=Environment.GetCommandLineArgs().Contains("-yaeSandalStudy");
    static readonly bool SeatedStudy=Environment.GetCommandLineArgs().Contains("-yaeSeatedStudy");
    static readonly bool FloorStudy=Environment.GetCommandLineArgs().Contains("-yaeFloorStudy");
    static readonly bool CuffStudy=Environment.GetCommandLineArgs().Contains("-yaeCuffStudy");
    static readonly bool WrapGripStudy=CuffStudy || Environment.GetCommandLineArgs().Contains("-yaeWrapGripStudy");
    static readonly bool ShapeStudy=Environment.GetCommandLineArgs().Contains("-yaeShapeStudy");
    static readonly bool NprStudy=Environment.GetCommandLineArgs().Contains("-yaeNprStudy");
    static readonly bool SkinStudy=Environment.GetCommandLineArgs().Contains("-yaeSkinStudy");
    static readonly string[] Ids={"Keqing","YaeMiko","Raiden","Furina","JinLiu","HuangQuan"};
    static int index,frame;
    static int previewFrame=-1;
    static float previousStep;
    static int[] original;
    static Vector3 position;
    static Vector3[] calfScales;
    static double deadline;
    static string error;
    internal static Action<bool> BindFootwear(CameraController controller,StarRailWardrobeActor actor=null)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var outfit=actor ? actor.Stockings : (StockingInteraction)typeof(CameraController).GetField("fabric",flags).GetValue(controller);
        var footwear=typeof(StockingInteraction).GetField("Footwear",flags).GetValue(outfit);
        return (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>),footwear,"SetBare");
    }

    static FootwearSmoke()
    {
        if(SessionState.GetBool(Key,false)) Listen();
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key,true);
        Listen();
        EditorApplication.EnterPlaymode();
    }
    static void Listen()
    {
        deadline=EditorApplication.timeSinceStartup+(Environment.GetCommandLineArgs().Contains("-styleSeams") ? 540 : 150);
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        Application.logMessageReceived-=Observe;
        Application.logMessageReceived+=Observe;
    }
    static void Observe(string message,string trace,LogType type)
    {
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) error=message+" "+trace;
    }
    static void Tick()
    {
        try
        {
            if(error!=null) throw new Exception(error);
            if(EditorApplication.timeSinceStartup>deadline) throw new TimeoutException("Footwear stage "+index);
            if(!Application.isPlaying) return;
            if(previewFrame>=0)
            {
                if(Time.frameCount>frame) CaptureHover();
                return;
            }
            if(Time.frameCount<frame+8) return;
            var controller=Object.FindObjectOfType<CameraController>();
            var camera=controller.GetComponent<Camera>();
            var alternate=Object.FindObjectOfType<StarRailWardrobeActor>();
            if(SandalStudy && index==0)
            {
                index=1;
                frame=Time.frameCount;
                GameObject.Find("CharacterRoster").transform.Find("YaeMiko").GetComponent<Button>().onClick.Invoke();
                return;
            }
            if(index==Ids.Length)
            {
                if(alternate) return;
                if(!controller.rotateObject.Find("keQing2/Bare feet").GetComponent<SkinnedMeshRenderer>().enabled)
                    throw new Exception("Lost footwear selection on return");
                BindFootwear(controller)(false);
                Debug.Log("FOOTWEAR RETURN PASS");
                Finish(0);
                return;
            }
            string id=Ids[index];
            if(index>0 && (!alternate || alternate.characterId!=id)) return;
            var root=alternate ? alternate.transform : controller.rotateObject.Find("keQing2");
            var body=alternate ? alternate.fabricRenderers[0] : root.Find("body").GetComponent<SkinnedMeshRenderer>();
            var canvas=GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
            if(canvas.transform.Find("Wardrobe/Navigation/Footwear") || GameObject.Find("Gesture cursor"))
                throw new Exception("Obsolete footwear controls or gesture cursor on "+id);
            var setBare=BindFootwear(controller,alternate);
            if(Environment.GetCommandLineArgs().Contains("-upperSeams") ||
               Environment.GetCommandLineArgs().Contains("-thighLight") ||
               Environment.GetCommandLineArgs().Contains("-styleSeams") ||
               Environment.GetCommandLineArgs().Contains("-tugSeams"))
            {
                CheckUpperSeams(controller,camera,alternate,root,id);
                if(error!=null) throw new Exception(error);
                if(++index==Ids.Length){Finish(0);return;}
                frame=Time.frameCount;
                GameObject.Find("CharacterRoster").transform.Find(Ids[index]).GetComponent<Button>().onClick.Invoke();
                return;
            }
            if(id=="Keqing" || id=="Raiden" || id=="Furina" ||
                (id=="YaeMiko" && Environment.GetCommandLineArgs().Contains("-fittedActors")))
            {
                CheckFitted(controller,camera,alternate,root,setBare,canvas.transform.Find("Wardrobe/Tools"),id);
                if(error!=null) throw new Exception(error);
                bool fittedOnly=Environment.GetCommandLineArgs().Contains("-fittedActors");
                if(fittedOnly && index==3){Finish(0);return;}
                index++;
                frame=Time.frameCount;
                GameObject.Find("CharacterRoster").transform.Find(Ids[index]).GetComponent<Button>().onClick.Invoke();
                return;
            }
            if(SandalStudy)
            {
                CheckSandals(controller,camera,alternate,body,setBare);
                if(error!=null) throw new Exception(error);
                Debug.Log("FOOTWEAR PASS Yae sandals");
                Finish(0);
                return;
            }
            if(original==null)
            {
                original=body.sharedMesh.triangles;
                if(id=="YaeMiko") alternate.SelectStyle(-1);
                if(id=="YaeMiko") calfScales=CalfScales(body);
                position=root.localPosition;
                if(position!=Vector3.zero) throw new Exception("Leaked shoe height "+id);
                if(index==0) Capture(camera,canvas,"original",Screen.width,Screen.height);
                setBare(true);
                if(id=="YaeMiko")
                {
                    CheckTakeoff(alternate);
                    if(Environment.GetCommandLineArgs().Contains("-yaeHoverPreview"))
                    {
                        setBare(false);
                        for(int i=0;i<140;i++) alternate.Tick(1f/60);
                        setBare(true);
                        previousStep=Time.captureDeltaTime;
                        Time.captureFramerate=30;
                        previewFrame=0;
                    }
                    else alternate.ToggleIdle(); // Hold the last sampled pose through the next render.
                }
                frame=Time.frameCount;
                return;
            }
            var direction=camera.transform.forward;
            var home=camera.transform.position;
            var orientation=camera.transform.rotation;
            var feet=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
            bool invalidBody=id=="YaeMiko" ? !body.sharedMesh.triangles.SequenceEqual(original) :
                body.sharedMesh.triangles.Length>=original.Length;
            if(!feet.enabled || invalidBody ||
                ShaderUtil.ShaderHasError(feet.sharedMaterial.shader)) throw new Exception("Invalid feet "+id);
            if(id=="YaeMiko") CheckLegs(feet,body);
            else CheckForefeet(feet,id);
            if(id=="YaeMiko")
            {
                CaptureFootProfile(camera,root);
                bool geometryStudy=Environment.GetCommandLineArgs().Contains("-yaeFootStudy");
                if(geometryStudy || ShapeStudy) ExportLeg(feet);
                if(geometryStudy || SkinStudy || NprStudy)
                    CaptureLighting(camera,root,feet.sharedMaterial);
                if (!alternate.Idle) alternate.ToggleIdle();
                for (int i=0;i<28;i++) alternate.Tick(.05f);
                var height=root.localPosition;
                alternate.ToggleIdle();
                alternate.Tick(.05f);
                if(root.localPosition!=height) throw new Exception("Hover advanced during pause");
                alternate.ToggleIdle();
                for(int i=0;i<10;i++) alternate.Tick(.05f);
                if (height==root.localPosition || !CalfScales(body).SequenceEqual(calfScales))
                    throw new Exception("Yae pose did not advance");
                Capture(camera,null,"YaeMiko-portrait",900,1280);
            }
            if(index==0 || id=="Furina") Capture(camera,canvas,id+"-ui",Screen.width,Screen.height);
            if(id=="Furina")
            {
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var fabric=typeof(CameraController).GetField("fabric",flags).GetValue(controller);
                var panel=typeof(StockingInteraction).GetField("panel",flags).GetValue(fabric);
                var layout=panel.GetType().GetMethod("LayoutViewport",flags);
                foreach(var viewport in new[]{new Vector2Int(1600,900),new Vector2Int(480,900)})
                {
                    layout.Invoke(panel,new object[]{viewport.x,viewport.y});
                    Capture(camera,canvas,"ui-"+viewport.x,viewport.x,viewport.y);
                }
                layout.Invoke(panel,new object[]{Screen.width,Screen.height});
            }
            var focus=feet.bounds.center;
            focus.y=feet.bounds.min.y+.088f;
            var posedPoint=Vector3.zero;
            if(id=="YaeMiko")
            {
                var posed=new Mesh();
                feet.BakeMesh(posed,true);
                var v=posed.vertices;
                var target=v.Where(p=>p.x>0).OrderBy(p=>p.y).First();
                posedPoint=target+Vector3.up*.021f;
                float gap=root.TransformPoint(v.OrderBy(p=>p.y).First()).y-root.parent.TransformPoint(position).y;
                if(gap<.015f || gap>.14f) throw new Exception("Unexpected Yae clearance "+gap);
                Debug.Log("YAE HOVER clearance="+gap+" localBounds="+posed.bounds);
                focus=root.TransformPoint(new Vector3(.02f,.12f,.02f));
                Object.Destroy(posed);
            }
            float dist=.218f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            foreach(int angle in new[]{0,50,90})
            {
                camera.transform.position=focus-Quaternion.AngleAxis(angle,Vector3.up)*direction*dist+Vector3.up*.45f;
                camera.transform.LookAt(focus);
                Capture(camera,null,id+"-"+angle,840,520);
            }
            if(index==0 || id=="YaeMiko")
            {
                focus=root.TransformPoint(new Vector3(0,.075f,.064f));
                camera.transform.position=focus+new Vector3(.075f,.61f,-.6f);
                camera.transform.LookAt(focus);
                Capture(camera,null,index==0 ? "detail" : "YaeMiko-detail",2048,1536);
            }
            camera.transform.SetPositionAndRotation(home,orientation);
            var ankle=body.bones.First(b=>b && (b.name=="FootL" || b.name=="Bip001 R Foot"));
            var point=root.InverseTransformPoint(ankle.position);
            point.y=(position.y-root.localPosition.y)/root.localScale.y+.024f;
            point.z+=.075f;
            if(id=="YaeMiko")
            {
                // The new skin covers the entire leg. Only the foot is a toggle.
                var shin=root.InverseTransformPoint(body.bones.First(b=>b && b.name=="Bip001 R Calf").position);
                shin=Vector3.Lerp(point,shin,.66f);
                camera.transform.position=root.TransformPoint(shin+Vector3.forward*.8f);
                camera.transform.LookAt(root.TransformPoint(shin),root.up);
                camera.Render();
                var calfPixel=(Vector2)camera.WorldToScreenPoint(root.TransformPoint(shin));
                var legHit=Probe(controller,feet,calfPixel);
                if(legHit.part?.renderer!=feet) throw new Exception("Yae leg missed in picker");
                Pointer(controller,calfPixel,true);
                Pointer(controller,calfPixel,false);
                if(!feet.enabled) throw new Exception("Tap on shin toggled footwear");
                point=posedPoint;
            }
            camera.transform.position=root.TransformPoint(point+new Vector3(0,.42f,.85f));
            camera.transform.LookAt(root.TransformPoint(point));
            camera.Render();
            var pixel=(Vector2)camera.WorldToScreenPoint(root.TransformPoint(point));
            Probe(controller,feet,pixel);
            var rotation=root.localRotation;
            Pointer(controller,pixel,true);
            Pointer(controller,pixel+Vector2.right*24,true,false);
            Pointer(controller,pixel+Vector2.right*24,false);
            if(!feet.enabled || Quaternion.Angle(rotation,root.localRotation)<1)
                throw new Exception("Drag should rotate "+id);
            controller.CancelPointer();
            root.localRotation=rotation;
            bool CheckShoes(bool shod)
            {
                if(id!="YaeMiko") return feet.enabled!=shod;
                for(int i=0;i<140;i++) alternate.Tick(1f/60);
                var shoes=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Sandal ")).ToArray();
                return feet.enabled && shoes.Length==2 && shoes.All(r=>r.enabled && (r.transform.parent!=root.Find("Footwear floor"))==shod);
            }
            Pointer(controller,pixel,true);
            Pointer(controller,pixel,false);
            if(!CheckShoes(true)) throw new Exception("Tap on foot missed "+id);
            if(id=="YaeMiko")
            {
                point=root.InverseTransformPoint(ankle.position);
                point.z+=.075f;
            }
            point.y=.03f;
            pixel=camera.WorldToScreenPoint(root.TransformPoint(point));
            Probe(controller,body,pixel);
            Pointer(controller,pixel,true);
            Pointer(controller,pixel,false);
            if(!CheckShoes(false)) throw new Exception("Tap on shoe missed "+id);
            camera.transform.SetPositionAndRotation(home,orientation);
            setBare(false);
            if(!CheckShoes(true) || root.localPosition!=position || !body.sharedMesh.triangles.SequenceEqual(original)
                || (id=="YaeMiko" && !CalfScales(body).SequenceEqual(calfScales)))
                throw new Exception("Failed to restore "+id);
            Debug.Log("FOOTWEAR PASS "+id+" "+Screen.width+"x"+Screen.height);
            original=null;
            if(error!=null) throw new Exception(error);
            if(index==0) setBare(true);
            index++;
            frame=Time.frameCount;
            GameObject.Find("CharacterRoster").transform.Find(Ids[index%Ids.Length]).GetComponent<Button>().onClick.Invoke();
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }

    static float CheckKnitContact(Camera camera,StarRailWardrobeActor actor,SkinnedMeshRenderer hosiery)
    {
        var posed=new Mesh();
        hosiery.BakeMesh(posed,true);
        var points=posed.vertices;
        var uv=new List<Vector4>();
        hosiery.sharedMesh.GetUVs(2,uv);
        Object.Destroy(posed);
        var root=actor.transform;
        var saved=camera.transform.position;
        var rotation=camera.transform.rotation;
        float worst=0;
        int hits=0;
        foreach(int side in new[]{-1,1})
        foreach(float h in new[]{.31f,.48f,.60f})
        {
            var center=points[Enumerable.Range(0,points.Length).Where(i=>uv[i].w*side>.5f && Mathf.Abs(uv[i].y-h)<.018f)
                .OrderByDescending(i=>points[i].z).First()];
            camera.transform.position=root.TransformPoint(center+Vector3.forward*.46f);
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            camera.Render();
            var hit=actor.Stockings.Pick(camera.WorldToScreenPoint(root.TransformPoint(center)));
            if(!hit.cloth || hit.hem) continue;
            var contact=hit.part.Contact(hit.triangle,hit.bary);
            worst=Mathf.Max(worst,Vector3.Distance(root.InverseTransformPoint(contact),root.InverseTransformPoint(hit.world)));
            hits++;
        }
        camera.transform.SetPositionAndRotation(saved,rotation);
        Debug.Log($"YAE CONTACT {hits} samples, max distance {worst*1000:F3} mm");
        if(hits<4) throw new Exception("Insufficient visible stocking samples");
        return worst;
    }

    static void SeatReview(Camera camera,StarRailWardrobeActor actor,SkinnedMeshRenderer body,SkinnedMeshRenderer feet,SkinnedMeshRenderer stocking)
    {
        var args=Environment.GetCommandLineArgs();
        string key=args[Array.IndexOf(args,"-yaeSeatReview")+1];
        var root=actor.transform;
        var dir="QueenStudy/"+key+"/";
        Directory.CreateDirectory("Logs/footwear-"+dir);
        var renderers=root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(t=>t.enabled && t.sharedMesh!=null).ToArray();
        foreach(var r in renderers) r.forceMatrixRecalculationPerRender=true;
        var tools=GameObject.Find("WardrobeCanvas").transform.Find("Wardrobe/Tools");
        var stance=tools.Find("Yae stance").GetComponent<Button>();
        var transforms=root.GetComponentsInChildren<Transform>();
        var baked=new Mesh();
        void Step(int n)
        {
            for (int j=0;j<n;j++) {actor.Tick(1f/60); actor.Stockings.body.Tick(1f/60);}
        }
        void Dump(string name,bool bind=false)
        {
            using(var writer=new BinaryWriter(File.Create("Logs/footwear-"+dir+name+".bin")))
            {
                void V(Vector3 v){writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);}
                writer.Write(transforms.Length);
                foreach(var t in transforms)
                {
                    writer.Write(t.name);
                    V(root.InverseTransformPoint(t.position));
                    var rot=Quaternion.Inverse(root.rotation)*t.rotation;
                    writer.Write(rot.x);writer.Write(rot.y);writer.Write(rot.z);writer.Write(rot.w);
                }
                writer.Write(renderers.Length);
                foreach(var r in renderers)
                {
                    var mesh=r.sharedMesh;
                    writer.Write(r==body ? "body" : r==feet ? "feet" : r==stocking ? "stocking" : r.name);
                    if (bind)
                    {
                        Debug.Log($"REVIEW {r.name} {mesh.name} {mesh.vertexCount} {string.Join(",", r.sharedMaterials.Select(x=>x?x.name:"_"))}");
                        var bones=r.bones;
                        writer.Write(bones.Length);
                        foreach(var b in bones)writer.Write(b?b.name:"_");
                        var weights=mesh.boneWeights;
                        writer.Write(weights.Length);
                        foreach(var w in weights)
                        {
                            writer.Write(w.boneIndex0);writer.Write(w.boneIndex1);writer.Write(w.boneIndex2);writer.Write(w.boneIndex3);
                            writer.Write(w.weight0);writer.Write(w.weight1);writer.Write(w.weight2);writer.Write(w.weight3);
                        }
                        writer.Write(mesh.subMeshCount);
                        for(int i=0;i<mesh.subMeshCount;i++)
                        {
                            var indices=mesh.GetTriangles(i);
                            writer.Write(indices.Length);
                            foreach(int idx in indices)writer.Write(idx);
                        }
                    }
                    r.BakeMesh(baked,true);
                    var m=root.worldToLocalMatrix*r.transform.localToWorldMatrix;
                    writer.Write(baked.vertexCount);
                    foreach(var p in baked.vertices)V(m.MultiplyPoint3x4(p));
                    baked.Clear();
                }
            }
        }
        void Picture(string name,float yaw,float pitch=.05f,int mode=0)
        {
            Vector3 center=mode==0?new Vector3(.066f,1.025f,.188f):mode==1?new Vector3(.055f,1.285f,.204f):mode==2?new Vector3(.098f,1.448f,.186f):new Vector3(.05f,1.026f,.2f);
            var axis=Quaternion.Euler(0,yaw,0)*new Vector3(0,pitch,1).normalized;
            float size=mode==0?.887f:mode==1?.395f:mode==2?.192f:.754f;
            camera.transform.position=root.TransformPoint(center+axis*(size/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            Capture(camera,null,dir+name,mode==0?588:mode==1?694:mode==2?580:396,mode==0?812:mode==1?608:mode==2?512:488);
        }
        Dump("bind",true);
        stance.onClick.Invoke();
        Step(52);
        stance.onClick.Invoke();
        int prev=0;
        foreach(int f in new[]{12,24,36,48,60,72,86,125})
        {
            Step(f-prev);
            prev=f;
            Dump(f.ToString());
            if(f<80) Picture("in"+f,24,.12f,3);
        }
        Picture("front",0);Picture("three",-35,.11f);Picture("right",44);Picture("rear",151,-.04f);
        Picture("side",88);Picture("left",-90);Picture("hands",0,.28f,1);Picture("handsR",65,.17f,1);
        Picture("handsL",-54,.26f,1);Picture("top",9,1.55f,1);Picture("face",25,.02f,2);
        if(args.Contains("-queenMore"))
        {
            Step(50);Dump("175");Step(64);Dump("239");Step(60);Dump("299");
            stance.onClick.Invoke();
            for(int i=1;i<=6;i++){Step(12);Dump("out"+(i*12));Picture("out"+(i*12),-28,.1f,3);}
        }
        Object.Destroy(baked);
        Debug.Log("REVIEW DONE "+key);
    }

    static void CheckUpperSeams(CameraController controller,Camera camera,StarRailWardrobeActor actor,Transform root,string id)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var outfit=actor ? actor.Stockings : (StockingInteraction)typeof(CameraController).GetField("fabric",flags).GetValue(controller);
        var wardrobe=outfit.wardrobe;
        var slide=typeof(Wardrobe).GetMethod("SlideHem",flags);
        var sync=typeof(StockingInteraction).GetMethod("SyncHem",flags);
        float near=camera.nearClipPlane;
        camera.nearClipPlane=.015f;
        var center=new Vector3(0,id=="Keqing" ? .806f : id=="Furina" ? .754f : id=="Raiden" ? .93f : .871f,0);
        void Shot(string state,float angle,float tilt=-.18f)
        {
            var direction=Quaternion.Euler(0,angle,0)*new Vector3(0,tilt,1).normalized;
            camera.transform.position=root.TransformPoint(center+direction*.168f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad));
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            Capture(camera,null,"upper-"+id+"-"+state,720,496);
        }
        try
        {
            foreach(var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                skinned.forceMatrixRecalculationPerRender=true;
            if(root.Find("Fitted stockings"))
            {
                var skin=actor ? actor.fabricRenderers[0] : root.Find("body").GetComponent<SkinnedMeshRenderer>();
                var hose=root.Find("Fitted stockings").GetComponent<SkinnedMeshRenderer>();
                Vector3[] Ring(SkinnedMeshRenderer r)
                {
                    var mesh=r.sharedMesh;
                    var x=mesh.vertices;
                    var coords=new List<Vector4>();
                    mesh.GetUVs(2,coords);
                    var bones=r.bones;
                    var bw=mesh.boneWeights;
                    var poses=mesh.bindposes;
                    for(int k=0;k<mesh.blendShapeCount;k++)
                    {
                        if(r.GetBlendShapeWeight(k)==0) continue;
                        var d=new Vector3[x.Length];
                        mesh.GetBlendShapeFrameVertices(k,0,d,null,null);
                        for(int i=0;i<x.Length;i++)x[i]+=d[i]*(r.GetBlendShapeWeight(k)*.01f);
                    }
                    Vector3 At(int i)
                    {
                        Vector3 Sk(int j,float w)=>w==0?Vector3.zero:bones[j].TransformPoint(poses[j].MultiplyPoint3x4(x[i]))*w;
                        var b=bw[i];
                        return Sk(b.boneIndex0,b.weight0)+Sk(b.boneIndex1,b.weight1);
                    }
                    return mesh.triangles.Distinct().Where(i=>Mathf.Abs(coords[i].w)==1 && Mathf.Abs(coords[i].y-.75f)<1e-6f).Select(At).ToArray();
                }
                var a=Ring(skin);
                var b=Ring(hose);
                float max=b.Max(v=>a.Min(p=>(v-p).magnitude));
                if(max>.00001f) throw new InvalidOperationException($"{id} thigh gap {max}");
                Debug.Log($"FIT RING {id} vertices={b.Length} max={max}");
            }
            var args=Environment.GetCommandLineArgs();
            if(args.Contains("-thighLight") || args.Contains("-raidenLight"))
            {
                if(args.Contains("-raidenLight") && id!="Raiden") return;
                var key=Object.FindObjectOfType<UIEvents>(true).directionalLight.transform;
                var original=key.rotation;
                string prefix=args.Contains("-baseline") ? "before-" : "lit-";
                if(args.Contains("-thighLight")) prefix="light-"+prefix;
                try
                {
                    if(!wardrobe.Current.HasHem)
                        outfit.SelectStyle(Array.FindIndex(wardrobe.styles,s=>s.pattern==KnitPattern.ThighHigh));
                    foreach(var side in new[]{1f,-1f}) slide.Invoke(wardrobe,new object[]{side,.49f});
                    sync.Invoke(outfit,null);
                    Shot(prefix+"front",0,-.25f);
                    Shot(prefix+"side",51,-.28f);
                    Shot(prefix+"rear",155,-.20f);
                    Shot(prefix+"other",-40,-.21f);
                    key.rotation=Quaternion.AngleAxis(-32,Vector3.up)*original;
                    Shot(prefix+"left",0,-.25f);
                    key.rotation=Quaternion.AngleAxis(40,Vector3.up)*original;
                    Shot(prefix+"right",0,-.25f);
                    key.rotation=original;
                    outfit.SelectStyle(4);
                    Shot(prefix+"white",0,-.25f);
                    outfit.SelectStyle(8);
                    Shot(prefix+"lace",0,-.25f);
                    Debug.Log("FIT LIGHT "+id+" "+prefix);
                }
                finally { key.rotation=original; }
                return;
            }
            if(args.Contains("-styleSeams") || args.Contains("-tugSeams"))
            {
                if(args.Contains("-styleSeams"))
                {
                    for(int k=0;k<wardrobe.styles.Length;k++)
                    {
                        outfit.SelectStyle(k);
                        float top=wardrobe.Current.Top;
                        string tag="style-"+k+"-";
                        Shot(tag+"side",76,-.18f);
                        Shot(tag+"rear",167,-.25f);
                        Shot(tag+"low",14,-.48f);
                        if(!wardrobe.Current.HasHem) continue;
                        void Move(float h)
                        {
                            slide.Invoke(wardrobe,new object[]{1f,h});
                            sync.Invoke(outfit,null);
                        }
                        Move(Mathf.Min(.755f,top-.045f));
                        Shot(tag+"rolling",32,-.39f);
                        Move(.55f);
                        Shot(tag+"below",76,-.18f);
                        Move(top);
                        Shot(tag+"return",14,-.48f);
                    }
                    // Inspect the rear beneath long coats as a second pass. Only
                    // the temporary renderer loses its obstructing costume faces.
                    var body=actor ? actor.fabricRenderers[0] : root.Find("body").GetComponent<SkinnedMeshRenderer>();
                    var original=body.sharedMesh;
                    var isolated=Object.Instantiate(original);
                    var coords=new List<Vector4>();
                    isolated.GetUVs(2,coords);
                    var hide=root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r!=body &&
                        r.name!="Bare feet" && r.name!="Fitted stockings").ToArray();
                    try
                    {
                        for(int slot=0;slot<isolated.subMeshCount;slot++)
                        {
                            var ids=isolated.GetTriangles(slot);
                            var keep=new List<int>();
                            for(int i=0;i<ids.Length;i+=3)
                            {
                                var p=coords[ids[i]];
                                if(Mathf.Abs(p.w)!=1 || coords[ids[i+1]].w!=p.w || coords[ids[i+2]].w!=p.w) continue;
                                keep.Add(ids[i]);keep.Add(ids[i+1]);keep.Add(ids[i+2]);
                            }
                            isolated.SetTriangles(keep,slot,false);
                        }
                        body.sharedMesh=isolated;
                        foreach(var r in hide) r.enabled=false;
                        for(int k=0;k<wardrobe.styles.Length;k++)
                        {
                            outfit.SelectStyle(k);
                            Shot("style-"+k+"-back-knit",170,-.19f);
                            Shot("style-"+k+"-side-knit",82,-.16f);
                        }
                    }
                    finally
                    {
                        body.sharedMesh=original;
                        foreach(var r in hide) r.enabled=true;
                        Object.Destroy(isolated);
                    }
                    Debug.Log($"FIT STYLES {id} {wardrobe.styles.Length}");
                }
                var knit=root.Find("Fitted stockings");
                if(!knit) return;
                var patch=(StockingPatch)typeof(StockingInteraction).GetField("patch",flags).GetValue(outfit);
                var tick=typeof(StockingInteraction).GetMethod("TickStockings",flags);
                var step=new object[]{1f/60,1f/60};
                var mesh=knit.GetComponent<SkinnedMeshRenderer>();
                var chart=new List<Vector4>();
                mesh.sharedMesh.GetUVs(2,chart);
                foreach(int k in new[]{2,4,8})
                {
                    outfit.SelectStyle(k);
                    Shot("pull-"+k+"-start",0,-.21f);
                    var sample=new Mesh();
                    mesh.BakeMesh(sample,true);
                    var pos=sample.vertices;
                    Object.Destroy(sample);
                    bool grabbed=false;
                    foreach(int v in Enumerable.Range(0,chart.Count).Where(i=>chart[i].w<0)
                        .OrderBy(i=>Mathf.Abs(chart[i].y-.736f)-chart[i].z*.15f).Take(520))
                    {
                        Vector2 at=camera.WorldToScreenPoint(root.TransformPoint(pos[v]));
                        var hit=outfit.Pick(at);
                        if(!hit.cloth || hit.bind.y<.705f || hit.bind.y>.745f) continue;
                        outfit.Begin(hit,at);
                        for(int j=1;j<=24;j++)
                        {
                            outfit.Drag(at+new Vector2(.105f,-.05f)*(camera.pixelHeight*Mathf.Min(j/16f,1)),true);
                            tick.Invoke(outfit,step);
                        }
                        if(!patch.Held) throw new Exception($"No stretch {id} at {hit.bind} hem={hit.hem} tears={outfit.Count}");
                        var lifted=(Mesh)typeof(StockingPatch).GetField("mesh",flags).GetValue(patch);
                        var points=new List<Vector4>();
                        lifted.GetUVs(2,points);
                        if(!lifted.triangles.Any(i=>points[i].y>.752f) || !lifted.triangles.Any(i=>points[i].y<.748f))
                            throw new Exception($"Truncated thigh pull {id} {k}");
                        Debug.Log($"FIT PULL {id} {k} y={hit.bind.y} lift={Vector3.Distance(patch.Pin,patch.Anchor)}");
                        Shot("pull-"+k+"-held",0,-.21f);
                        Shot("pull-"+k+"-oblique",-43,-.29f);
                        outfit.Drag(at,false);
                        for(int j=0;j<48;j++) tick.Invoke(outfit,step);
                        if(patch.Active || outfit.Count!=0) throw new Exception("Pull not settled "+id);
                        grabbed=true;
                        break;
                    }
                    if(!grabbed) throw new Exception("Missing pull "+id+" "+k);
                }
                return;
            }
            Shot("full",0);
            Shot("angle",15,-.43f);
            Shot("slit",51,-.28f);
            Shot("rear",164,-.25f);
            if(!wardrobe.Current.HasHem)
                outfit.SelectStyle(Array.FindIndex(wardrobe.styles,s=>s.pattern==KnitPattern.ThighHigh));
            float full=wardrobe.Current.Top;
            foreach(float h in new[]{.814f,.78f,.755f,.75f,.745f,.72f,.64f,.49f})
            {
                if(h>=full) continue;
                slide.Invoke(wardrobe,new object[]{1f,h});
                sync.Invoke(outfit,null);
                Shot(Mathf.RoundToInt(h*1000).ToString(),0);
                if(h==.49f) Shot("down",51,-.28f);
            }
            slide.Invoke(wardrobe,new object[]{1f,full});
            sync.Invoke(outfit,null);
            Shot("return",0);
            Debug.Log($"FIT SEAM {id} {full}");
        }
        finally { camera.nearClipPlane=near; }
    }

    static void CheckFitted(CameraController controller,Camera camera,StarRailWardrobeActor actor,Transform root,
        Action<bool> setBare,Transform tools,string id)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var outfit=actor ? actor.Stockings : (StockingInteraction)typeof(CameraController).GetField("fabric",flags).GetValue(controller);
        var footwear=typeof(StockingInteraction).GetField("Footwear",flags).GetValue(outfit);
        var tick=footwear.GetType().GetMethod("Tick",flags);
        var knitTick=typeof(StockingInteraction).GetMethod("TickStockings",flags);
        var height=typeof(Wardrobe).GetMethod("HemHeight",flags);
        float Top(int side)=>(float)height.Invoke(outfit.wardrobe,new object[]{(float)side});
        void Step(int count)
        {
            for(int i=0;i<count;i++)
            {
                if(actor) actor.Tick(1f/60);
                else
                {
                    outfit.body.BeforeAnimation();
                    tick.Invoke(footwear,new object[]{1f/60,true});
                }
                knitTick.Invoke(outfit,new object[]{1f/60,1f/60});
            }
        }
        var pose=tools.Find("Yae stance").GetComponent<Button>();
        if(pose.gameObject.activeInHierarchy==(id=="Keqing")) throw new Exception("Wrong stance button on "+id);
        var legs=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
        var knit=root.Find("Fitted stockings").GetComponent<SkinnedMeshRenderer>();
        var stage=root.Find("Footwear floor");
        var legMesh=legs.sharedMesh;
        foreach(var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            skinned.forceMatrixRecalculationPerRender=true;
        Transform Shoe(string side)=>root.GetComponentsInChildren<MeshFilter>().Single(p=>p.name=="Sandal "+side).transform;
        void Photo(string label,float angle,float y,float span)
        {
            var center=new Vector3(0,y,.025f);
            var axis=Quaternion.Euler(0,angle,0)*new Vector3(0,.25f,1).normalized;
            camera.transform.position=root.TransformPoint(center+axis*span/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad));
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            Capture(camera,null,"fitted-"+id+"-"+label,600,568);
        }
        if(id=="Keqing")
        {
            // A level view hides the upper material boundary behind the skirt.
            var center=new Vector3(0,.82f,0);
            var direction=new Vector3(0,-.24f,1).normalized;
            camera.transform.position=root.TransformPoint(center+direction*.135f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad));
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            float near=camera.nearClipPlane;
            camera.nearClipPlane=.015f;
            try { Capture(camera,null,"fitted-Keqing-upper",720,420); }
            finally { camera.nearClipPlane=near; }
        }
        Photo("top",2,id=="Raiden"?.88f:.73f,.245f);
        Photo("legs",9,.56f,.585f);
        if(id=="YaeMiko") return;
        camera.Render();
        var chart=new List<Vector4>();
        knit.sharedMesh.GetUVs(2,chart);
        var initialMesh=new Mesh();
        knit.BakeMesh(initialMesh,true);
        var initialPositions=initialMesh.vertices;
        Object.Destroy(initialMesh);
        float full=Top(1);
        bool handled=false;
        foreach(int v in Enumerable.Range(0,chart.Count).Where(k=>chart[k].w>0)
            .OrderBy(k=>Mathf.Abs(chart[k].y-.64f)-chart[k].z*.18f).Take(400))
        {
            Vector2 at=camera.WorldToScreenPoint(root.TransformPoint(initialPositions[v]));
            var hit=outfit.Pick(at);
            if(!hit.hem || hit.bind.w<=0) continue;
            Pointer(controller,at,true);
            for(int j=1;j<=24;j++) Hold(at-Vector2.up*(.108f*camera.pixelHeight*j/24),1);
            Step(15);
            if(Top(1)>full-.06f || Top(-1)!=full) throw new Exception("Shod cuff drag failed "+id);
            Capture(camera,null,"fitted-"+id+"-shod",600,568);
            for(int j=23;j>=0;j--) Hold(at-Vector2.up*(.108f*camera.pixelHeight*j/24),1);
            Pointer(controller,at,false);
            Step(35);
            if(Top(1)<full-.005f) throw new Exception($"Shod reversal failed {id} {Top(1)}");
            handled=true;
            break;
        }
        if(!handled) throw new Exception("Missing shod grip "+id);
        Photo("side",76,.172f,.244f);
        Photo("start",0,.19f,.25f);
        Debug.Log($"FIT {id} {legMesh.vertexCount} {knit.enabled} {Top(-1)}");
        camera.Render();
        var left=Shoe("L");
        Vector2 grab=camera.WorldToScreenPoint(left.GetComponent<Renderer>().bounds.center);
        Pointer(controller,grab,true);
        var far=grab+new Vector2(-.36f,-.34f)*camera.pixelHeight;
        Pointer(controller,far,true,false);
        Step(18);
        Photo("action",3,.48f,.55f);
        Photo("lift",37,.235f,.32f);
        Step(3);
        Photo("heel",63,.24f,.36f);
        Photo("trim",5,.80f,.38f);
        Step(2);
        Photo("peel",70,.235f,.35f);
        Step(3);
        Photo("exit",68,.25f,.34f);
        Step(2);
        Photo("slide",44,.255f,.33f);
        Step(9);
        Photo("tip",34,.26f,.34f);
        Step(72);
        if(left.parent!=stage || Shoe("R").parent==stage) throw new Exception("Independent drag failed "+id);
        Pointer(controller,far,false);
        Step(100);
        setBare(true);
        Step(189);
        if(Shoe("L").parent!=stage || Shoe("R").parent!=stage || !knit.enabled) throw new Exception("Not removed "+id);
        Photo("off",0,.36f,.41f);
        if(id!="Keqing")
        {
            pose.onClick.Invoke();
            Step(62);
            Photo("raised",12,.72f,.795f);
            Photo("panel",2,.92f,.275f);
            pose.onClick.Invoke();
        }
        Step(60);
        Photo("flat",5,.155f,.235f);
        Photo("standing",4,.45f,.54f);
        camera.Render();
        var coords=new List<Vector4>();
        knit.sharedMesh.GetUVs(2,coords);
        var mesh=new Mesh();
        knit.BakeMesh(mesh,true);
        var points=mesh.vertices;
        Object.Destroy(mesh);
        float start=Top(-1);
        bool caught=false;
        foreach(int v in Enumerable.Range(0,coords.Count).Where(k=>coords[k].w<0 && coords[k].y<start)
            .OrderBy(k=>Mathf.Abs(coords[k].y-.635f)-coords[k].z*.18f).Take(400))
        {
            Vector2 at=camera.WorldToScreenPoint(root.TransformPoint(points[v]));
            var hit=outfit.Pick(at);
            if(!hit.hem || hit.bind.w>=0) continue;
            Pointer(controller,at,true);
            if(!outfit.Held) throw new Exception("No hem grip "+id);
            for(int j=0;j<88 && Top(-1)>start-.22f;j++)
            {
                at.y-=camera.pixelHeight*.008f;
                Pointer(controller,at,true,false);
                Step(1);
            }
            Pointer(controller,at,false);
            Step(40);
            float paused=Top(-1);
            Step(20);
            Debug.Log($"FIT paused {id} {paused} {Top(-1)} {Top(1)}");
            if(paused>start-.08f || Mathf.Abs(Top(-1)-paused)>.005f || Top(1)<start-.005f)
                throw new Exception("Independent cuff progress lost "+id);
            Photo("paused",5,.45f,.54f);
            caught=true;
            break;
        }
        if(!caught) throw new Exception("No reachable cuff "+id);
        // Continue from the paused cuff, keep the mouse held through
        // detachment, catch the toe again and pull back over the heel.
        mesh=new Mesh();
        knit.BakeMesh(mesh,true);
        points=mesh.vertices;
        Object.Destroy(mesh);
        Vector2 cursor=default;
        bool resumed=false;
        float pausedHeight=Top(-1);
        foreach(int v in Enumerable.Range(0,coords.Count).Where(k=>coords[k].w<0)
            .OrderBy(k=>Mathf.Abs(pausedHeight-coords[k].y-.015f)-coords[k].z*.18f).Take(250))
        {
            cursor=camera.WorldToScreenPoint(root.TransformPoint(points[v]));
            var hit=outfit.Pick(cursor);
            if(!hit.hem || hit.bind.w>=0) continue;
            Pointer(controller,cursor,true);
            resumed=outfit.Held;
            break;
        }
        if(!resumed) throw new Exception("No paused cuff grip "+id);
        void Hold(Vector2 pixel,int steps)
        {
            for(int i=0;i<steps;i++) { Pointer(controller,pixel,true,false); Step(1); }
        }
        float span=camera.pixelHeight;
        for(int i=0;i<160 && Top(-1)>0;i++)
        {
            cursor.y-=span*.009f;
            Hold(cursor,1);
        }
        if(Top(-1)>0) throw new Exception("No hem release "+id);
        var loose=stage.Find("Folded stocking L").GetComponent<Renderer>();
        var toe=knit.bones.Where(b=>b && b.name=="Hover forefoot").OrderBy(b=>root.InverseTransformPoint(b.position).x).First();
        Vector2 target=camera.WorldToScreenPoint(toe.position);
        Hold(target+new Vector2(.28f,.25f)*span,36);
        if(!loose.enabled || stage.InverseTransformPoint(loose.bounds.center).y<.12f)
            throw new Exception("Dropped hem while held "+id);
        // The lifted foot returns to the ground while the fabric is away.
        target=camera.WorldToScreenPoint(toe.position);
        Hold(target,68);
        if(loose.enabled || !outfit.Held || Top(-1)<.018f || Top(-1)>.05f)
            throw new Exception($"No toe attachment {id} {Top(-1)}");
        for(int j=1;j<=40;j++) Hold(target+Vector2.up*(.33f*span*j/40),1);
        Pointer(controller,target+Vector2.up*(.33f*span),false);
        Step(35);
        if(Top(-1)<.20f || Top(-1)>.58f || Top(1)!=start) throw new Exception("Lost toe pull "+id);
        Debug.Log($"FIT toe return {id} {Top(-1)}");
        mesh=new Mesh();
        knit.BakeMesh(mesh,true);
        points=mesh.vertices;
        Object.Destroy(mesh);
        float midway=Top(-1);
        foreach(int v in Enumerable.Range(0,coords.Count).Where(k=>coords[k].w<0)
            .OrderBy(k=>Mathf.Abs(midway-coords[k].y-.015f)-coords[k].z*.18f).Take(250))
        {
            cursor=camera.WorldToScreenPoint(root.TransformPoint(points[v]));
            var hit=outfit.Pick(cursor);
            if(!hit.hem || hit.bind.w>=0) continue;
            Pointer(controller,cursor,true);
            for(int j=1;j<=60;j++) Hold(cursor+Vector2.up*(.55f*span*j/60),1);
            Pointer(controller,cursor+Vector2.up*(.55f*span),false);
            Step(35);
            break;
        }
        if(Top(-1)<start-.005f || Top(1)!=start) throw new Exception($"Incomplete return {id} {Top(-1)}");
        if(id=="Raiden")
        {
            var ring=root.GetComponentsInChildren<MeshFilter>().Single(p=>p.name=="Anklet R");
            var originalParent=ring.transform.parent;
            Vector2 latch=camera.WorldToScreenPoint(ring.GetComponent<Renderer>().bounds.center);
            Pointer(controller,latch,true);
            Hold(latch+new Vector2(-.22f,.20f)*span,65);
            if(ring.transform.parent!=stage) throw new Exception("No anklet drag");
            Hold(latch,65);
            Pointer(controller,latch,false);
            Step(55);
            if(ring.transform.parent!=originalParent) throw new Exception("No anklet return");
            Debug.Log("FIT anklet return "+id);
        }
        if(actor && actor.HasWhiteOutfit) actor.SetWhiteOutfit(true);
        setBare(false);
        Step(196);
        if(Shoe("L").parent==stage || Shoe("R").parent==stage || legMesh!=legs.sharedMesh)
            throw new Exception("Not restored "+id);
        Photo("restored",15,.19f,.25f);
        Photo("outfit",2,.79f,.92f);
        Debug.Log("FIT PASS "+id);
    }

    static void CheckSandals(CameraController controller,Camera camera,StarRailWardrobeActor actor,
        SkinnedMeshRenderer body,Action<bool> setBare)
    {
        Transform root=actor.transform;
        var start=root.localPosition;
        var rotation=root.localRotation;
        var stage=root.Find("Footwear floor");
        var floorOrigin=root.position;
        var source=body.sharedMesh.triangles;
        var feet=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
        var stocking=root.Find("Fitted stockings").GetComponent<SkinnedMeshRenderer>();
        var legMesh=feet.sharedMesh;
        var clothMesh=stocking.sharedMesh;
        var legFaces=legMesh.triangles;
        var clothFaces=clothMesh.triangles;
        MeshFilter Shoe(string side) => root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Sandal "+side);
        bool Parked(string side)
        {
            var shoe=Shoe(side);
            return shoe.transform.parent==root.Find("Footwear floor") && shoe.GetComponent<Renderer>().enabled &&
                   shoe.transform.localScale==Vector3.one && Mathf.Abs(shoe.transform.localPosition.x)>.25f;
        }
        feet.forceMatrixRecalculationPerRender=stocking.forceMatrixRecalculationPerRender=true;
        float distance=Mathf.Min(260,camera.pixelHeight*.30f);
        // Several poses are rendered in the same editor update. Recompute
        // skinning each time so the leg and the rigid shoe share a timestamp.
        body.forceMatrixRecalculationPerRender=true;
        if(Environment.GetCommandLineArgs().Contains("-yaeSeatReview"))
        {
            SeatReview(camera,actor,body,feet,stocking);
            return;
        }
        var focus=new Vector3(.02f,.18f,.04f);
        var dir=new Vector3(.22f,.33f,1).normalized;
        camera.transform.position=root.TransformPoint(focus+dir*(.216f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
        camera.transform.LookAt(root.TransformPoint(focus),root.up);
        camera.Render();
        void Shot(string name) => Capture(camera,null,"sandal-"+name,1000,700);

        var palette=body.bones;
        var weights=body.sharedMesh.boneWeights;
        bool InPanel(int i) => palette[weights[i].boneIndex0].name.StartsWith("+HemF ");
        var hemFaces=new List<int>();
        for(int j=0;j<source.Length;j+=3)
            if(InPanel(source[j]) || InPanel(source[j+1]) || InPanel(source[j+2]))
                hemFaces.AddRange(new[]{source[j],source[j+1],source[j+2]});
        if(hemFaces.Count==0) throw new Exception("Missing front panels");
        int[] hemIndices=hemFaces.ToArray();
        var handFaces=new List<int>();
        if(SeatedStudy)
        {
            var palm=palette.Select(t=>t && (t.name=="Bip001 L Hand" || t.name.StartsWith("Bip001 L Finger"))).ToArray();
            for(int j=0;j<source.Length;j+=3)
            {
                if(!palm[weights[source[j]].boneIndex0]) continue;
                handFaces.Add(source[j]);
                handFaces.Add(source[j+1]);
                handFaces.Add(source[j+2]);
            }
            if(handFaces.Count==0) throw new Exception("Missing left hand on seated rig");
        }
        var handIndices=handFaces.ToArray();
        var panelMesh=new Mesh();
        var panelVertices=hemFaces.Distinct().ToArray();
        int panels=0;
        void CheckPanel(int frame)
        {
            body.BakeMesh(panelMesh,true);
            var vertices=panelMesh.vertices;
            if(SeatedStudy)
                CheckClearance(body,"lap",vertices,hemIndices,frame,null,handIndices);
            var tr=root.worldToLocalMatrix*body.transform.localToWorldMatrix;
            foreach(int i in panelVertices) vertices[i]=tr.MultiplyPoint3x4(vertices[i]);
            CheckClearance(stocking,"front hem",vertices,hemIndices,frame,null);
            CheckClearance(feet,"front hem",vertices,hemIndices,frame,null);
            panels++;
        }
        void Waist(string name)
        {
            var target=new Vector3(0,.796f,.10f);
            var pos=camera.transform.position;
            var rot=camera.transform.rotation;
            camera.transform.position=root.TransformPoint(target+new Vector3(.16f,-.04f,1).normalized*(.205f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
            camera.transform.LookAt(root.TransformPoint(target),root.up);
            Shot(name);
            camera.transform.SetPositionAndRotation(pos,rot);
        }
        var posed=new Mesh();
        var points=new List<Vector3>();
        var previous=new Vector3[legMesh.vertexCount];
        float maxMotion=0;
        int peakFrame=0;
        int observed=0;
        // Both meshes are in actor space. Test only the closed foot, since
        // the thigh rims intentionally share a boundary under the costume.
        var courses=new List<Vector4>();
        clothMesh.GetUVs(2,courses);
        var footFaces=new List<int>();
        for(int i=0;i<clothFaces.Length;i+=3)
        {
            int a=clothFaces[i], b=clothFaces[i+1], c=clothFaces[i+2];
            if(Mathf.Min(courses[a].y,Mathf.Min(courses[b].y,courses[c].y))>.142f) continue;
            footFaces.Add(a);
            footFaces.Add(b);
            footFaces.Add(c);
        }
        if(footFaces.Count==0) throw new Exception("Missing stocking foot");
        var footIndices=footFaces.ToArray();
        void CheckFit()
        {
            stocking.BakeMesh(posed,true);
            CheckClearance(feet,"stocking foot",posed.vertices,footIndices,observed,null);
        }
        bool tracking=false;
        void Measure()
        {
            feet.BakeMesh(posed,true);
            posed.GetVertices(points);
            var lift=(root.localPosition-start)/root.localScale.y;
            for(int i=0;i<points.Count;i+=16)
            {
                var point=points[i]+lift;
                if(tracking && (point-previous[i]).sqrMagnitude>maxMotion*maxMotion)
                {
                    maxMotion=(point-previous[i]).magnitude;
                    peakFrame=observed;
                }
                previous[i]=point;
            }
            observed++;
            tracking=true;
        }
        Transform[] armJoints=null;
        Quaternion[] armRotations=null;
        float maxArmTurn=0;
        int armFrame=0;
        string armJoint=null;
        var leftLeg=new List<int>();
        var rightLeg=new List<int>();
        if(SeatedStudy)
        {
            armJoints=root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Bip001 ") &&
                (t.name.EndsWith(" Forearm") || t.name.EndsWith(" Hand") || t.name.EndsWith(" UpperArm"))).ToArray();
            armRotations=armJoints.Select(t=>t.rotation).ToArray();
            var bind=legMesh.vertices;
            for(int i=0;i<legFaces.Length;i+=3)
            {
                // Compare the calves, knees and thighs. The much denser toe
                // caps are already covered by the shoe and stocking checks.
                if(bind[legFaces[i]].y<.16f) continue;
                var side=bind[legFaces[i]].x<0 ? leftLeg : rightLeg;
                side.Add(legFaces[i]);
                side.Add(legFaces[i+1]);
                side.Add(legFaces[i+2]);
            }
        }
        var leftFaces=leftLeg.ToArray();
        var rightFaces=rightLeg.ToArray();
        void Step(int count)
        {
            for(int t=0;t<count;t++)
            {
                actor.Tick(1f/60);
                actor.Stockings.body.Tick(1f/60);
                if((stage.position-floorOrigin).sqrMagnitude>1e-8f)
                    throw new Exception($"Ground moved with the pose at frame {observed}");
                if(!feet.enabled || feet.sharedMesh!=legMesh || stocking.sharedMesh!=clothMesh ||
                    legMesh.GetIndexCount(0)!=legFaces.Length || clothMesh.GetIndexCount(0)!=clothFaces.Length)
                    throw new Exception("Leg or stocking was swapped");
                Measure();
                if(SeatedStudy)
                {
                    for(int j=0;j<armJoints.Length;j++)
                    {
                        float turn=Quaternion.Angle(armRotations[j],armJoints[j].rotation);
                        if(turn>maxArmTurn)
                        {
                            maxArmTurn=turn;
                            armJoint=armJoints[j].name;
                            armFrame=observed;
                        }
                        armRotations[j]=armJoints[j].rotation;
                    }
                }
                if(observed%(SeatedStudy ? 6 : 12)==0)
                {
                    CheckPanel(observed);
                    if(SeatedStudy)
                        CheckClearance(feet,"opposite leg",posed.vertices,leftFaces,observed,null,rightFaces);
                }
            }
        }
        Vector2 Grab(string side)
        {
            Transform foot=body.bones.First(b=>b && b.name=="Bip001 "+side+" Foot");
            var hit=root.InverseTransformPoint(foot.position)+new Vector3(side=="L" ? .012f : -.019f,-.089f,.076f);
            var pixel=(Vector2)camera.WorldToScreenPoint(root.TransformPoint(hit));
            if(!Probe(controller,body,pixel).hit) throw new Exception("Shoe not pickable "+side);
            Pointer(controller,pixel,true);
            return pixel;
        }
        void RestoreCheck()
        {
            if(!body.sharedMesh.triangles.SequenceEqual(source) || root.localPosition!=start ||
               root.localRotation!=rotation || !feet.enabled || !stocking.enabled ||
               !legMesh.triangles.SequenceEqual(legFaces) || !clothMesh.triangles.SequenceEqual(clothFaces) ||
               !Shoe("L").GetComponent<Renderer>().enabled || !Shoe("R").GetComponent<Renderer>().enabled)
                throw new Exception("Sandal reset failed");
        }
        RestoreCheck();
        Measure();
        if(SeatedStudy)
        {
            var tools=GameObject.Find("WardrobeCanvas").transform.Find("Wardrobe/Tools");
            var stance=tools.Find("Yae stance").GetComponent<Button>();
            var idle=tools.Find("T Pose").GetComponent<Button>();
            var joints=root.GetComponentsInChildren<Transform>();
            Vector3 At(string n) => root.InverseTransformPoint(joints.First(t=>t.name=="Bip001 "+n).position);
            void Picture(string name,float yaw,float pitch=.05f)
            {
                var center=new Vector3(.066f,1.025f,.188f);
                var axis=Quaternion.Euler(0,yaw,0)*new Vector3(0,pitch,1).normalized;
                camera.transform.position=root.TransformPoint(center+axis*(.887f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
                camera.transform.LookAt(root.TransformPoint(center),root.up);
                Capture(camera,null,"seated-"+name,860,1060);
            }
            stance.onClick.Invoke();
            Step(50);
            stance.onClick.Invoke();
            Step(42);
            Picture("transition",15);
            Step(70);
            Picture("front",0);
            Picture("side",86);
            Picture("three-quarter",-38,.13f);
            Picture("other",42);
            Debug.Log($"YAE SIT hand {At("R Hand")} head {At("Head")} knees {At("L Calf")} {At("R Calf")}");
            if(At("L Calf").y<At("R Calf").y+.10f || At("L Foot").x<At("R Foot").x+.11f ||
               At("L Foot").y<.43f || At("R Foot").y<.34f || (At("R Hand")-At("Head")).magnitude>.19f)
                throw new Exception("Missing crossed legs or hand contact");
            idle.onClick.Invoke();
            Step(18);
            var paused=root.localPosition;
            Step(22);
            if(root.localPosition!=paused) throw new Exception("Seated motion ignored pause");
            stance.onClick.Invoke();
            Step(96);
            RestoreCheck();
            setBare(true);
            Step(138);
            stance.onClick.Invoke();
            Step(19);
            stance.onClick.Invoke();
            Step(66);
            stance.onClick.Invoke();
            Step(7);
            stance.onClick.Invoke();
            stance.onClick.Invoke();
            Step(45);
            if(actor.Idle || !Parked("L") || !Parked("R") || At("L Calf").y<1 || At("R Foot").y<.34f)
                throw new Exception("Interrupted barefoot sit lost stance, pause or footwear");
            Picture("bare",12);
            stance.onClick.Invoke();
            Step(96);
            if(maxMotion>.025f) throw new Exception($"Seated discontinuity {maxMotion} at {peakFrame}");
            Debug.Log($"YAE SIT peak arm turn {maxArmTurn:F2} on {armJoint} at {armFrame}");
            Debug.Log($"YAE SEATED PASS {observed} frames, max step {maxMotion*1000:F2} mm");
            Object.Destroy(panelMesh);
            Object.Destroy(posed);
            return;
        }
        void CheckStance()
        {
            var canvas=GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
            var tools=canvas.transform.Find("Wardrobe/Tools");
            var stance=tools.Find("Yae stance").GetComponent<Button>();
            var idle=tools.Find("T Pose").GetComponent<Button>();
            if(!stance.isActiveAndEnabled || !idle.isActiveAndEnabled)
                throw new Exception("Missing Yae pose controls");
            var clothes=actor.Stockings;
            int style=actor.StyleIndex, damage=clothes.Count;
            Vector4 Cuff()
            {
                var block=new MaterialPropertyBlock();
                stocking.GetPropertyBlock(block);
                return block.GetVector("_HoseHemOffset");
            }
            var hems=Cuff();
            var view=camera.transform.position;
            var angle=camera.transform.rotation;
            void Change()
            {
                stance.onClick.Invoke();
                if(actor.StyleIndex!=style || clothes.Count!=damage || Cuff()!=hems ||
                   camera.transform.position!=view || camera.transform.rotation!=angle)
                    throw new Exception("Stance changed the wardrobe or camera");
            }
            float Height() => (root.localPosition.y-start.y)/root.localScale.y;
            void CheckShoes(float minimum=0)
            {
                foreach(var key in new[]{"L","R"})
                {
                    var sandal=Shoe(key);
                    if(!sandal.GetComponent<Renderer>().enabled) throw new Exception("Pose removed a sandal");
                    var toActor=root.worldToLocalMatrix*sandal.transform.localToWorldMatrix;
                    var v=sandal.sharedMesh.vertices.Select(toActor.MultiplyPoint3x4).ToArray();
                    float gap=v.Min(p=>p.y)+Height();
                    if(minimum>0) Debug.Log($"YAE SEATED {key} sandal gap {gap*1000:F1} mm");
                    if(gap<minimum) throw new Exception("Sandal too close to floor");
                    CheckClearance(feet,key,v,sandal.sharedMesh.triangles,observed,null);
                    CheckClearance(stocking,key,v,sandal.sharedMesh.triangles,observed,null);
                }
            }
            void CheckGround()
            {
                if(!feet.enabled || !stocking.enabled || !Parked("L") || !Parked("R"))
                    throw new Exception("Standing changed shoes");
                foreach(var leg in new[]{feet,stocking})
                {
                    leg.BakeMesh(posed,true);
                    var v=posed.vertices;
                    foreach(int side in new[]{-1,1})
                    {
                        var sole=v.Where(p=>p.x*side>0 && p.y<.14f).ToArray();
                        float low=sole.Min(p=>p.y)+Height();
                        var contact=sole.Where(p=>p.y+Height()<.005f).ToArray();
                        Debug.Log($"YAE STAND {leg.name} side {side} gap {low*1000:F2} mm contacts {contact.Length}");
                        if(low<0 || low>.003f || contact.Length<5 || contact.Max(p=>p.z)-contact.Min(p=>p.z)<.09f)
                            throw new Exception("Foot is not planted");
                    }
                }
            }
            Measure();
            if(!actor.Idle) idle.onClick.Invoke();
            Change();
            Step(22);
            CheckShoes();
            Step(38);
            CheckShoes();
            if(Height()<.09f || !actor.Idle) throw new Exception("Missing shod hover");
            idle.onClick.Invoke();
            var paused=root.localPosition;
            Step(6);
            if(actor.Idle || root.localPosition!=paused) throw new Exception("Pose ignored pause");
            Change();
            Step(96);
            CheckShoes(.12f);
            if(Height()>=0) throw new Exception("Missing seated hover");
            Change();
            Step(96);
            RestoreCheck();
            if(actor.Idle) throw new Exception("Stance resumed idle");
            setBare(true);
            Step(129);
            CheckGround();
            Shot("stance-flat");
            Change();
            Step(18);
            Change();
            Step(8);
            Change();
            Change();
            Step(55);
            if(Height()<.02f || actor.Idle) throw new Exception("Interrupted pose did not settle");
            Shot("stance-hover");
            Change();
            Change();
            Step(50);
            CheckGround();
            idle.onClick.Invoke();
            setBare(false);
            Step(134);
            RestoreCheck();
            if(maxMotion>.025f) throw new Exception("Pose discontinuity "+maxMotion);
            Debug.Log($"YAE STANCE PASS {observed} frames, max step {maxMotion*1000:F2} mm");
        }
        if(Environment.GetCommandLineArgs().Contains("-yaeGripStudy"))
        {
            // Drive the actual pointer handler. Keep the button down until
            // fitting has completed, so releasing cannot mask a broken grip.
            var toes=feet.bones.Where(b=>b && b.name=="Hover forefoot")
                .OrderBy(b=>root.InverseTransformPoint(b.position).x).ToArray();
            Vector2 Pixel(Transform bone) => camera.WorldToScreenPoint(bone.position);
            Vector2 Out(int i) => (Pixel(toes[i])-Pixel(toes[1-i])).normalized;
            float span=camera.pixelHeight/.432f;
            int checks=0;
            void Hold(MeshFilter item,Vector2 pixel,int frames,string label)
            {
                float maxStep=0,turn=0;
                var tr=item.transform;
                for(int j=0;j<frames;j++)
                {
                    var last=tr.position;
                    var angle=tr.rotation;
                    Pointer(controller,pixel,true,false);
                    Step(1);
                    float step=stage.InverseTransformVector(tr.position-last).magnitude;
                    maxStep=Mathf.Max(maxStep,step);
                    turn=Mathf.Max(turn,Quaternion.Angle(angle,tr.rotation));
                    if(j%3==0 || (tr.parent==stage && j<6))
                    {
                        CheckSlide(feet,item,observed);
                        CheckSlide(stocking,item,observed);
                        checks++;
                    }
                }
                Debug.Log($"YAE GRIP {label} peak={maxStep*1000:F1} mm, turn={turn:F1} degrees, position={stage.InverseTransformPoint(tr.position):F3}");
                if(maxStep>.062f || turn>22) throw new Exception("Grip discontinuity "+label);
            }
            void Return(MeshFilter item,int i,int frames)
            {
                Vector2 near=Pixel(toes[i])+Out(i)*(.046f*span);
                Hold(item,near,frames,"return-"+i);
                if(item.transform.parent==stage) throw new Exception("No auto fit until mouse-up");
                CheckSlide(feet,item,observed);
                Hold(item,near+Out(i)*distance,7,"latched-"+i);
                Pointer(controller,near,false);
                Step(16);
                if(item.transform.parent==stage) throw new Exception("Mouse-up undid fitting");
            }
            for(int i=0;i<2;i++)
            {
                string side=i==0 ? "L" : "R";
                var item=Shoe(side);
                var at=Grab(side);
                var local=item.transform.InverseTransformPoint(actor.Stockings.Pick(at).world);
                var away=at+Out(i)*distance+Vector2.down*distance*.45f;
                Hold(item,away,69,"leave-"+side);
                if(item.transform.parent!=stage) throw new Exception("Shoe did not leave while held");
                var follow=at+Out(i)*distance+Vector2.up*distance*.94f;
                Hold(item,follow,32,"carry-"+side);
                float gap=Vector2.Distance(follow,camera.WorldToScreenPoint(item.transform.TransformPoint(local)))/span;
                Debug.Log($"YAE GRIP {side} grip error={gap*1000:F1} mm");
                if(gap>.025f) throw new Exception("Shoe dropped or lost the pickup point");
                if(i==1)
                {
                    Hold(item,Pixel(toes[0]),24,"wrong-foot");
                    if(item.transform.parent!=stage) throw new Exception("Lateral mismatch dressed the shoe");
                }
                Return(item,i,88);
                RestoreCheck();
            }
            setBare(true);
            Step(148);
            var landed=Shoe("L");
            var pickup=(Vector2)camera.WorldToScreenPoint(landed.GetComponent<Renderer>().bounds.center);
            if(!actor.Stockings.Pick(pickup).hit) throw new Exception("No floor hit");
            Pointer(controller,pickup,true);
            Hold(landed,pickup+Vector2.up*(span*.14f),32,"floor");
            Return(landed,0,149);
            if(Shoe("R").transform.parent!=stage) throw new Exception("Dressed both shoes");
            var press=Grab("L");
            var handle=landed.transform.InverseTransformPoint(actor.Stockings.Pick(press).world);
            var hand=press+Out(0)*distance;
            Hold(landed,hand,70,"take-again");
            var far=hand+Out(0)*(.96f*span)+Vector2.up*(.2f*span);
            Hold(landed,far,62,"past-edge");
            Vector2 carried=camera.WorldToScreenPoint(landed.transform.TransformPoint(handle));
            Debug.Log($"YAE GRIP past edge cursor={far} grip={carried}");
            if(Mathf.Abs(landed.transform.localPosition.x)<.59f || (carried-far).magnitude>span*.035f)
                throw new Exception("Grip stopped at the edge");
            Pointer(controller,far,false);
            Step(169);
            Vector3 rest=landed.transform.localPosition;
            if(landed.transform.parent!=stage || Mathf.Abs(rest.x)>.58f || Mathf.Abs(rest.z)>.38f ||
                rest.y>.14f) throw new Exception("Released shoe unreachable "+rest);
            Debug.Log($"YAE GRIP PASS {checks} poses, {observed} frames, leg peak={maxMotion*1000:F1} mm");
            Object.Destroy(panelMesh);
            Object.Destroy(posed);
            return;
        }
        if(WrapGripStudy)
        {
            setBare(true);
            Step(165);
            CheckStockings(controller,camera,actor,stocking,setBare);
            Object.Destroy(panelMesh);
            Object.Destroy(posed);
            return;
        }
        if(FloorStudy)
        {
            Vector3 ThrowShoe(Vector2 direction)
            {
                var pixel=Grab("L")+direction*distance;
                Pointer(controller,pixel,true,false);
                Pointer(controller,pixel,false);
                var prop=Shoe("L").transform;
                float turn=0,peak=0;
                for(int j=0;j<112;j++)
                {
                    var last=prop.localRotation;
                    Step(1);
                    if(prop.parent!=stage) continue;
                    if(j>56) turn+=Quaternion.Angle(last,prop.localRotation);
                    peak=Mathf.Max(peak,prop.localPosition.y);
                }
                Debug.Log($"YAE IMPACT {direction} location={prop.localPosition:F3} rotation={prop.localEulerAngles:F1} peak={peak:F3} angle={turn:F1}");
                if(prop.parent!=stage) throw new Exception("Shoe did not release");
                var at=prop.localPosition;
                setBare(false);
                Step(130);
                RestoreCheck();
                return at;
            }
            var straight=ThrowShoe(Vector2.down);
            var sideways=ThrowShoe(new Vector2(1.4f,-1));
            float change=(straight-sideways).magnitude;
            Debug.Log($"YAE THROW sandal displacement={change*1000:F1} mm");
            if(change<.035f) throw new Exception("Sandal ignored the release direction");
            setBare(true);
            Step(165);
            CheckStockings(controller,camera,actor,stocking,setBare);
            Object.Destroy(panelMesh);
            Object.Destroy(posed);
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("-yaeStanceStudy"))
        {
            CheckStance();
            Object.Destroy(panelMesh);
            Object.Destroy(posed);
            return;
        }
        Shot("original");
        if(CheckKnitContact(camera,actor,stocking)>.0002f)
            throw new Exception("Stocking grip left the visible surface");
        var entry=camera.transform.position;
        var facing=camera.transform.rotation;
        var profile=new Vector3(.02f,.145f,.04f);
        camera.transform.position=root.TransformPoint(profile+new Vector3(-1,.07f,.12f).normalized*(.212f/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
        camera.transform.LookAt(root.TransformPoint(profile),root.up);
        Shot("profile");
        camera.transform.SetPositionAndRotation(entry,facing);

        CheckLegs(feet,body);
        CheckFit();
        foreach(string side in new[]{"L","R"})
        {
            CheckSlide(feet,Shoe(side),0);
            CheckSlide(stocking,Shoe(side),0);
        }
        Vector2 pull=Grab("L")+Vector2.down*distance*.39f;
        Pointer(controller,pull,true,false);
        Step(24);
        if(!feet.enabled) throw new Exception("Missing legs");
        if(!stocking.enabled) throw new Exception("Missing stocking during shoe drag");
        Shot("heel");
        Pointer(controller,pull,false);
        Step(55);
        RestoreCheck();
        pull=Grab("R")+Vector2.down*distance;
        Pointer(controller,pull,true,false);
        Step(26);
        controller.CancelPointer();
        Step(66);
        RestoreCheck();
        int samples=0;
        foreach(string first in new[]{"L","R"})
        {
            foreach(string side in new[]{first,first=="R" ? "L" : "R"})
            {
                var pixel=Grab(side);
                var prop=Shoe(side);
                var renderer=prop.GetComponent<Renderer>();
                for(int j=1;j<=36;j++)
                {
                    pull=pixel+Vector2.down*(distance*(j/36f));
                    Pointer(controller,pull,true,false);
                    Step(1);
                    if(first==side && renderer.enabled)
                    {
                        CheckSlide(feet,prop,j);
                        CheckSlide(stocking,prop,j);
                        samples++;
                    }
                    if(first=="L" && j==22) Shot(side+"-slide");
                    if(first==side && j==24)
                    {
                        CheckLegs(feet,body);
                        Waist("panel-"+side);
                    }
                    if(root.localPosition!=start || root.localRotation!=rotation)
                        throw new Exception("Premature hover or orbit");
                }
                if(first==side && first=="L") Shot("held");
                Pointer(controller,pull,false);
                for(int t=1;t<=90;t++)
                {
                    Step(1);
                    if(first==side && renderer.enabled)
                    {
                        CheckSlide(feet,prop,36+t);
                        CheckSlide(stocking,prop,36+t);
                        samples++;
                    }
                }
                if(!Parked(side) || !feet.enabled || !stocking.enabled) throw new Exception("Release failed");
                if(first==side)
                {
                    if(root.localPosition!=start || !body.sharedMesh.triangles.SequenceEqual(source))
                        throw new Exception("Single shoe changed the legs or height");
                    Shot(first+"-only");
                }
                else
                {
                    if(root.localPosition.y<=start.y || ShaderUtil.ShaderHasError(feet.sharedMaterial.shader))
                        throw new Exception("Missing hover after both sandals");
                    Shot("hover-"+first);
                    if(first=="R")
                    {
                        CheckFit();
                        var pos=camera.transform.position;
                        var rot=camera.transform.rotation;
                        CheckStockings(controller,camera,actor,stocking,setBare);
                        camera.transform.SetPositionAndRotation(pos,rot);
                        tracking=false;
                        Measure();
                    }
                }
            }
            setBare(false);
            var props=new[]{Shoe("L"),Shoe("R")};
            for(int j=0;j<128;j++)
            {
                Step(1);
                if(first!="L" || j%2!=0 || j>=100) continue;
                foreach(var prop in props)
                {
                    if(!prop.GetComponent<Renderer>().enabled) continue;
                    CheckSlide(feet,prop,j);
                    CheckSlide(stocking,prop,j);
                    samples++;
                }
            }
            RestoreCheck();
        }
        if(samples==0) throw new Exception("No detached sandals sampled");
        Debug.Log("YAE SLIDE "+samples+" poses, no foot or stocking intersections with sandals");
        var tap=Grab("R");
        Pointer(controller,tap,false);
        Step(25);
        Waist("panel-both");
        Step(85);
        if(!feet.enabled || !Parked("R")) throw new Exception("Sandal shortcut failed");
        setBare(false);
        Step(128);
        RestoreCheck();
        // Reverse the shortcut while the knees are rising, then again
        // during the transition to the floating idle.
        foreach(int delay in new[]{12,70})
        {
            setBare(true);
            Step(delay);
            setBare(false);
            Step(128);
            RestoreCheck();
        }
        Debug.Log($"YAE PANEL {panels} poses, no front panel intersections");
        Object.Destroy(panelMesh);
        Debug.Log($"YAE MOTION {observed} frames, maximum sampled displacement per 60Hz tick {maxMotion*1000:F2} mm");
        if(maxMotion>.025f) throw new Exception("Leg moved over 25 mm in one tick");
        Object.Destroy(posed);
    }

    static void CheckStockings(CameraController controller,Camera camera,StarRailWardrobeActor actor,
        SkinnedMeshRenderer fabric,Action<bool> setBare)
    {
        var root=actor.transform;
        var outfit=actor.Stockings;
        var wardrobe=outfit.wardrobe;
        int style=wardrobe.Index;
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var tick=typeof(StockingInteraction).GetMethod("TickStockings",flags);
        var height=typeof(Wardrobe).GetMethod("HemHeight",flags);
        var fitted=typeof(Wardrobe).GetProperty("Fitted",flags).GetValue(wardrobe);
        var rise=(Func<int,float>)Delegate.CreateDelegate(typeof(Func<int,float>),fitted,fitted.GetType().GetMethod("Rise",flags));
        var body=actor.fabricRenderers[0];
        var joint=Array.FindIndex(body.bones,b=>b && b.name=="+LegBagS L A51");
        var ring=body.bones[joint].Find("Anklet L").GetComponent<MeshFilter>();
        var chain=ring.sharedMesh.triangles;
        if(chain.Length==0 || chain.Length%3!=0) throw new Exception("Missing Yae anklet");
        void CheckRoll(int frame)
        {
            var toRoot=root.worldToLocalMatrix*ring.transform.localToWorldMatrix;
            var points=ring.sharedMesh.vertices;
            for(int i=0;i<points.Length;i++) points[i]=toRoot.MultiplyPoint3x4(points[i]);
            CheckClearance(fabric,"anklet",points,chain,frame,rise);
        }
        float Top(float side) => (float)height.Invoke(wardrobe,new object[]{side});
        void Step(int frames)
        {
            for(int i=0;i<frames;i++)
            {
                actor.Tick(1f/60);
                tick.Invoke(outfit,new object[]{1f/60,1f/60});
            }
        }
        void View(Vector3 focus,Vector3 dir,float size)
        {
            camera.transform.position=root.TransformPoint(focus+dir.normalized*(size/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)));
            camera.transform.LookAt(root.TransformPoint(focus),root.up);
        }
        void Shot(string name)
        {
            var pos=camera.transform.position;
            var rot=camera.transform.rotation;
            View(new Vector3(.015f,.17f,.04f),new Vector3(-.81f,.27f,1),.194f);
            Capture(camera,null,"wrap-"+name,1000,700);
            camera.transform.SetPositionAndRotation(pos,rot);
        }
        Vector2 Grab(int side)
        {
            View(new Vector3(.02f,.45f,.05f),new Vector3(.1f,.1f,1),.53f);
            camera.Render();
            var uv=new System.Collections.Generic.List<Vector4>();
            fabric.sharedMesh.GetUVs(2,uv);
            var mesh=new Mesh();
            fabric.BakeMesh(mesh,true);
            var points=mesh.vertices;
            Object.Destroy(mesh);
            float top=Top(side);
            // Start below the hanging trim on a full-length pair. For
            // subsequent grabs aim for the roll, including at the toe.
            float depth=top>.73f ? top-.66f : .022f;
            foreach(int i in Enumerable.Range(0,uv.Count).Where(i=>uv[i].w*side>.5f && uv[i].y<top && Mathf.Abs(top-uv[i].y-depth)<.022f)
                    .OrderBy(i=>Mathf.Abs(top-uv[i].y-depth)-uv[i].z*.22f).Take(200))
            {
                Vector2 pixel=camera.WorldToScreenPoint(root.TransformPoint(points[i]));
                var hit=outfit.Pick(pixel);
                if(!hit.hem || hit.bind.w*side<.5f) continue;
                Pointer(controller,pixel,true);
                if(!outfit.Held) throw new Exception("Hem not captured");
                return pixel;
            }
            throw new Exception($"Missing hem pick {side} {top}, visible={fabric.isVisible}");
        }
        Vector2 FindProp(Renderer prop)
        {
            string key=prop==ring.GetComponent<Renderer>() ? "anklet" :
                prop.name.StartsWith("Sandal") ? "sandalSide" : "foldedSide";
            var field=typeof(StockingSurface.Hit).GetField(key,flags);
            int side=prop.name.EndsWith("L") ? -1 : 1;
            bool Visible(Vector2 screen)
            {
                var hit=outfit.Pick(screen);
                return hit.hit && Convert.ToInt32(field.GetValue(hit))==(key=="anklet" ? 1 : side);
            }
            Vector2 at=camera.WorldToScreenPoint(prop.bounds.center);
            if(Visible(at)) return at;
            var mesh=prop.GetComponent<MeshFilter>().sharedMesh;
            var ids=mesh.triangles;
            var points=mesh.vertices;
            for(int i=0;i<ids.Length;i+=3*Mathf.Max(1,ids.Length/600))
            {
                var point=(points[ids[i]]+points[ids[i+1]]+points[ids[i+2]])/3;
                at=camera.WorldToScreenPoint(prop.transform.TransformPoint(point));
                if(Visible(at)) return at;
            }
            throw new Exception("Unreachable "+prop.name);
        }
        Vector3[] falling=null;
        void Pull(int side,float target,string name)
        {
            var start=Grab(side);
            Vector2 pixel=start;
            for(int j=1;j<=195;j++)
            {
                pixel+=Vector2.down*(camera.pixelHeight*(Top(side)>.22f ? .008f : .0022f));
                Pointer(controller,pixel,true,false);
                Step(1);
                float h=Top(side);
                if(h<=target) break;
            }
            Step(4);
            if(name=="flick")
            {
                for(int j=0;j<7;j++)
                {
                    pixel+=new Vector2(-.048f,-.006f)*camera.pixelHeight;
                    Pointer(controller,pixel,true,false);
                    Step(1);
                }
            }
            Shot(name+"-pull");
            if(side<0) CheckRoll(0);
            Pointer(controller,pixel,false);
            Step(27);
            if(FloorStudy && name=="both")
            {
                falling=root.Find("Footwear floor/Folded stocking R").GetComponent<MeshFilter>().sharedMesh.vertices;
                View(new Vector3(0,.105f,.06f),new Vector3(.1f,.56f,1),.37f);
                Capture(camera,null,"floor-throw-flight",1280,720);
            }
            Shot(name);
            Debug.Log($"YAE HEM {name} left={Top(-1)} right={Top(1)}");
        }
        if(WrapGripStudy)
        {
            var stage=root.Find("Footwear floor");
            var skin=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
            var toes=fabric.bones.Where(b=>b && b.name=="Hover forefoot")
                .OrderBy(b=>root.InverseTransformPoint(b.position).x).ToArray();
            Vector2 Foot(int i) => camera.WorldToScreenPoint(toes[i].position);
            Vector2 Outside(int i) => (Foot(i)-Foot(1-i)).normalized;
            float span=camera.pixelHeight;
            var cuffState=new MaterialPropertyBlock();
            var courses=new List<Vector4>();
            fabric.sharedMesh.GetUVs(2,courses);
            void CheckCuff(int side,string phase,float direction)
            {
                fabric.GetPropertyBlock(cuffState);
                var grip=cuffState.GetVector("_HoseHemGrip");
                float peak=0;
                for(int k=0;k<courses.Count;k++)
                    if(courses[k].w*side>.5f) peak=Mathf.Max(peak,rise(k));
                Debug.Log($"YAE GUIDE cuff {side} {phase} lead={grip.z*1000:F1} mm relief={peak*1000:F2} mm");
                if(!(peak>.00035f && peak<.003f)) throw new Exception("Cuff relief outside thin fabric range");
                if(direction==0 ? Mathf.Abs(grip.z)>.001f : grip.y*side<=0 || grip.z*direction<.012f)
                    throw new Exception($"Cuff did not lead or settle during {phase}: {grip}");
                if(!CuffStudy) return;
                // The raised leg sits higher than the same material course
                // on the other leg. Frame the actual posed ring on each side.
                var mesh=new Mesh();
                fabric.BakeMesh(mesh,true);
                var points=mesh.vertices;
                Object.Destroy(mesh);
                float ringHeight=Top(side);
                var ringPoints=Enumerable.Range(0,courses.Count)
                    .Where(k=>courses[k].w*side>.5f && Mathf.Abs(courses[k].y-ringHeight)<.012f).ToArray();
                if(ringPoints.Length==0) throw new Exception("No geometry near cuff");
                var center=ringPoints.Aggregate(Vector3.zero,(sum,k)=>sum+points[k])/ringPoints.Length;
                var pos=camera.transform.position;
                var rot=camera.transform.rotation;
                View(center,new Vector3(side*.40f,.09f,1),.125f);
                Capture(camera,null,$"cuff-{side}-{phase}",980,760);
                camera.transform.SetPositionAndRotation(pos,rot);
            }
            void Hold(Vector2 p,int frames)
            {
                for(int n=0;n<frames;n++)
                {
                    Pointer(controller,p,true,false);
                    Step(1);
                }
            }
            float DistanceToGrip(MeshFilter prop,Vector2 goal)
            {
                var points=prop.sharedMesh.vertices;
                return points.Min(p=>Vector2.Distance(goal,camera.WorldToScreenPoint(prop.transform.TransformPoint(p))))/span;
            }
            foreach(int side in new[]{-1,1})
            {
                float full=Top(side);
                int index=side<0 ? 0 : 1;
                var at=Grab(side);
                for(int j=0;j<150 && Top(side)>0;j++)
                {
                    at+=Vector2.down*span*.009f;
                    Hold(at,1);
                }
                if(Top(side)>0) throw new Exception("Hem stayed on until mouse-up "+Top(side));
                var loose=stage.Find(side<0 ? "Folded stocking L" : "Folded stocking R");
                var draw=loose.GetComponent<Renderer>();
                var cloth=loose.GetComponent<MeshFilter>();
                var up=Foot(index)+(Outside(index)*.25f+Vector2.up*.27f)*span;
                Hold(up,34);
                var error=DistanceToGrip(cloth,up);
                if(!draw.enabled || error>.018f || stage.InverseTransformPoint(draw.bounds.center).y<.15f)
                    throw new Exception($"Lost stocking while held {error} {draw.bounds.center}");
                Hold(Foot(1-index),25);
                if(!draw.enabled || Top(side)>0 || Top(-side)!=full) throw new Exception("Stocking chose wrong foot");
                var near=Foot(index)+Outside(index)*(.026f*span);
                float peak=0,previous=0;
                int overlap=0;
                for(int j=0;j<64;j++)
                {
                    Hold(near,1);
                    float h=Mathf.Max(0,Top(side));
                    if(h<previous || Top(-side)!=full) throw new Exception("Cuff reversed or moved wrong leg");
                    peak=Mathf.Max(peak,h-previous);
                    previous=h;
                    if(draw.enabled)
                    {
                        if(h>0) overlap++;
                        CheckSlide(skin,cloth,j);
                    }
                    if(side<0 && (j==13 || j==22)) Shot("guided-seat-"+j);
                }
                float seated=Top(side);
                Debug.Log($"YAE GUIDE side={side} grip={error*100:F2}% seat={seated:F4} overlap={overlap} frames");
                if(overlap<4 || peak>.01f || seated<.02f || seated>.045f || draw.enabled || !outfit.Held)
                    throw new Exception("Cuff did not stay on the toes while held");
                Vector2 finger=near;
                void Slide(float distance,int count,string phase=null)
                {
                    float lastHeight=Mathf.Max(0,Top(side));
                    for(int j=0;j<count;j++)
                    {
                        finger+=Vector2.up*(distance*span/count);
                        Hold(finger,1);
                        float h=Mathf.Max(0,Top(side));
                        peak=Mathf.Max(peak,Mathf.Abs(h-lastHeight));
                        if(Top(-side)!=full || (h-lastHeight)*Mathf.Sign(distance)<-.003f)
                            throw new Exception($"Wrong direction or side at {j}: {lastHeight} -> {h}");
                        if(side<0 && h>.035f && h<.26f) CheckRoll(j);
                        if(side<0 && j==10 && distance>.25f) Shot("guided-heel");
                        if(phase!=null && j==(distance>0 ? count-1 : count/2))
                            CheckCuff(side,phase,Mathf.Sign(distance));
                        lastHeight=h;
                    }
                    Hold(finger,16);
                }
                Slide(.33f,40,"lift");
                float calf=Top(side);
                Hold(finger,30);
                if(calf<.22f || calf>.52f || Mathf.Abs(Top(side)-calf)>.001f)
                    throw new Exception("Cuff drifted or overshot calf "+calf);
                CheckCuff(side,"held",1);
                Pointer(controller,finger,false);
                Step(32);
                if(Mathf.Abs(Top(side)-calf)>.001f || outfit.Held) throw new Exception("Release lost progress");
                CheckCuff(side,"rest",0);
                finger=Grab(side);
                Hold(finger,4);
                if(Mathf.Abs(Top(side)-calf)>.001f) throw new Exception("Regrab jumped");
                Slide(-.17f,24,"lower");
                float lower=Top(side);
                if(lower<=0 || lower>calf-.07f) throw new Exception("Could not reverse cuff "+lower);
                if(side<0)
                {
                    Slide(-.28f,34);
                    if(Top(side)>0 || !draw.enabled) throw new Exception("Reverse pull did not leave toe");
                    Hold(up,35);
                    if(DistanceToGrip(cloth,up)>.018f) throw new Exception("Reverse pull dropped cloth");
                    finger=Foot(index);
                    Hold(finger,3);
                    Pointer(controller,finger,false);
                    Step(40);
                    if(Mathf.Abs(Top(side)-seated)>.001f || draw.enabled)
                        throw new Exception("Quick release did not keep toe seated "+Top(side));
                    finger=Grab(side);
                }
                Slide(.90f,95);
                Pointer(controller,finger,false);
                Step(20);
                Debug.Log($"YAE GUIDE side={side} calf={calf:F4} reverse={lower:F4} top={Top(side):F4} peak={peak*1000:F1} mm");
                if(Top(side)!=full || peak>.035f) throw new Exception("Cuff did not return smoothly to full height");
            }

            var start=FindProp(ring.GetComponent<Renderer>());
            Pointer(controller,start,true);
            var high=start+span*(Outside(0)*.24f+Vector2.up*.19f);
            Hold(high,63);
            float gap=DistanceToGrip(ring,high);
            if(ring.transform.parent!=stage || gap>.023f) throw new Exception($"Anklet lost grip {gap}");
            Hold(Foot(1),28);
            if(ring.transform.parent!=stage) throw new Exception("Anklet chose wrong side");
            var anchor=(Vector2)camera.WorldToScreenPoint(body.bones[joint].position);
            var lastRing=ring.transform.position;
            float maxStep=0;
            for(int j=0;j<55;j++)
            {
                Hold(anchor,1);
                maxStep=Mathf.Max(maxStep,stage.InverseTransformVector(ring.transform.position-lastRing).magnitude);
                lastRing=ring.transform.position;
                CheckRoll(j);
            }
            if(ring.transform.parent!=body.bones[joint] || maxStep>.055f) throw new Exception("Anklet failed to refit "+maxStep);
            Pointer(controller,high,false);
            Step(15);
            if(ring.transform.parent!=body.bones[joint]) throw new Exception("Anklet detached on release");
            start=FindProp(ring.GetComponent<Renderer>());
            Pointer(controller,start,true);
            Hold(high,12);
            Hold(start,25);
            Pointer(controller,start,false);
            if(ring.transform.parent!=body.bones[joint]) throw new Exception("Could not reverse the opening clasp");

            // The planted toe is close to the floor. Pick up a fallen stocking
            // and keep the button down through the entire return in this pose.
            var pose=GameObject.Find("WardrobeCanvas").transform.Find("Wardrobe/Tools/Yae stance").GetComponent<Button>();
            pose.onClick.Invoke(); // Hover to seated
            pose.onClick.Invoke(); // Seated to standing
            Step(64);
            float original=Top(1);
            Pull(1,.0015f,"ground");
            Step(75);
            var ground=stage.Find("Folded stocking R").GetComponent<MeshFilter>();
            View(new Vector3(0,.12f,.04f),new Vector3(.04f,.47f,1),.47f);
            camera.Render();
            var pick=FindProp(ground.GetComponent<Renderer>());
            Pointer(controller,pick,true);
            Hold(pick+Vector2.up*span*.2f,32);
            if(Top(1)>0 || ground.sharedMesh.bounds.max.y<.12f) throw new Exception("Floor pickup failed");
            var tip=Foot(1);
            for(int j=0;j<32;j++)
            {
                Hold(tip,1);
                if(ground.GetComponent<Renderer>().enabled) CheckSlide(skin,ground,j);
                if(j==19 || j==22) Shot("guided-floor-"+j);
            }
            if(Top(1)<.02f || Top(1)>.045f) throw new Exception("Standing toe missed "+Top(1));
            Hold(tip+Vector2.up*span*.3f,32);
            float partial=Top(1);
            Pointer(controller,tip+Vector2.up*span*.3f,false);
            Step(32);
            if(partial<.15f || partial>original-.1f || Mathf.Abs(Top(1)-partial)>.001f)
                throw new Exception("Standing cuff did not stay at release "+partial);
            Debug.Log($"YAE GUIDE standing ground pickup stopped at {partial:F4}");

            // A shoe that's already on must give way and wait while the
            // stocking is paused on the instep, even on a quick release.
            Pull(1,.0015f,"under-shoe");
            Step(75);
            setBare(false);
            Step(150);
            var rightShoe=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Sandal R");
            if(rightShoe.transform.parent==stage || Top(1)>0) throw new Exception("Expected a worn shoe over bare skin");
            View(new Vector3(0,.12f,.04f),new Vector3(.04f,.47f,1),.47f);
            camera.Render();
            pick=FindProp(ground.GetComponent<Renderer>());
            Pointer(controller,pick,true);
            Hold(pick+Vector2.up*span*.2f,32);
            tip=Foot(1);
            Hold(tip,3);
            var instep=tip+Vector2.up*span*.055f;
            Hold(instep,4);
            Pointer(controller,instep,false);
            Step(160);
            float paused=Top(1);
            if(paused<.05f || paused>.15f || rightShoe.transform.parent!=stage)
                throw new Exception($"Shoe blocked or displaced the interrupted pull {paused:F4}");
            var grabbed=Grab(1);
            var hemGrip=typeof(StockingInteraction).GetField("hem",flags).GetValue(outfit);
            var handPixel=hemGrip.GetType().GetProperty("HandPixel");
            Vector2 Pin() => (Vector2)handPixel.GetValue(hemGrip);
            var initialPin=Pin();
            var resume=grabbed+Vector2.up*span*.32f;
            Hold(resume,35);
            float trackingError=Mathf.Abs((Pin()-initialPin).y-(resume-grabbed).y)/span;
            Debug.Log($"YAE GUIDE instep to calf pointer error {trackingError*100:F2}%");
            if(trackingError>.02f) throw new Exception("Regripped cuff ran ahead of the pointer");
            Pointer(controller,resume,false);
            Step(155);
            if(Top(1)<.21f || Top(1)>original-.1f || rightShoe.transform.parent==stage)
                throw new Exception($"Shoe did not return above the instep {Top(1):F4}");
            Debug.Log($"YAE GUIDE early release over worn shoe paused={paused:F4} resumed={Top(1):F4}");
            Debug.Log($"YAE WRAP PASS anklet gap={gap*100:F2}% peak={maxStep*1000:F1} mm");
            return;
        }
        if(FloorStudy)
        {
            // Aim through the underside of the actual posed forefoot.
            var sample=new Mesh();
            fabric.BakeMesh(sample,true);
            var vertices=sample.vertices;
            var uv=new List<Vector4>();
            fabric.sharedMesh.GetUVs(2,uv);
            Object.Destroy(sample);
            var fold=(StockingPatch)typeof(StockingInteraction).GetField("patch",flags).GetValue(outfit);
            foreach(int side in new[]{-1,1})
            {
                var sole=Enumerable.Range(0,uv.Count)
                    .Where(i=>side*uv[i].w>.5f && uv[i].y>.032f && uv[i].y<.048f)
                    .Select(i=>vertices[i]).ToArray();
                var center=sole.Aggregate(Vector3.zero,(a,p)=>a+p)/sole.Length;
                View(center,new Vector3(side*.18f,-.9f,.8f),.142f);
                camera.Render();
                Vector2 screen=camera.WorldToScreenPoint(root.TransformPoint(center));
                var hit=outfit.Pick(screen);
                if(!hit.cloth || hit.hem || side*hit.bind.w<.5f || hit.bind.y>.12f)
                    throw new Exception($"Sole missed {side}, chart={hit.bind}, cloth={hit.cloth}, part={hit.part?.renderer.name}");
                Pointer(controller,screen,true);
                var pull=screen+new Vector2(.12f*side,-.10f)*camera.pixelHeight;
                Pointer(controller,pull,true,false);
                Step(10);
                float lift=root.InverseTransformVector(fold.Pin-fold.Anchor).magnitude;
                Debug.Log($"YAE SOLE side={side} chart={hit.bind.y:F3} lift={lift*1000:F2} mm");
                if(!fold.Held || !(lift>.008f)) throw new Exception("Insufficient sole stretch");
                if(side<0) Capture(camera,null,"floor-throw-sole",1024,720);
                Pointer(controller,pull,false);
                Step(43);
                if(outfit.Held || fold.Active || outfit.Count!=0) throw new Exception("Sole did not relax");
            }
        }
        float other=Top(1);
        Pull(-1,.163f,"ankle");
        if(Top(-1)<.084f || Top(-1)>.20f || Top(1)!=other) throw new Exception("Ankle did not hold");
        Pull(-1,.11f,"heel");
        if(Top(-1)<.025f || Top(-1)>.126f || Top(1)!=other) throw new Exception("Heel did not hold");
        Pull(-1,.042f,"ball");
        if(Top(-1)<=0 || Top(-1)>.08f || Top(1)!=other) throw new Exception("Ball did not hold");
        // The shoe returns while one cuff is bunched around the forefoot.
        var shoe=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Sandal L");
        setBare(false);
        float last=Top(-1);
        for(int i=0;i<128;i++)
        {
            Step(1);
            float h=Top(-1);
            if(h<last || h-last>.035f || Top(1)!=other) throw new Exception($"Returning shoe moved cuff abruptly {last} -> {h}");
            if(h>last)
            {
                CheckRoll(i);
                CheckSlide(fabric,shoe,i,rise);
            }
            last=h;
        }
        if(last<.20f) throw new Exception("Cuff stayed under the returning shoe");
        Shot("reworn");
        setBare(true);
        Step(128);
        Pull(-1,.0015f,"one");
        if(Top(-1)>0 || Top(1)!=other || !fabric.enabled) throw new Exception("Independent removal failed");
        Pull(1,.0015f,"both");
        if(Top(1)>0 || fabric.enabled) throw new Exception("Last stocking did not release");
        if(FloorStudy)
        {
            Step(40);
            var floor=root.Find("Footwear floor");
            Renderer Item(string name) => floor.Find(name).GetComponent<Renderer>();
            void Snapshot(string name)
            {
                View(new Vector3(0,.085f,.06f),new Vector3(.1f,.56f,1),.37f);
                Capture(camera,null,"floor-throw-"+name,1280,720);
            }
            void Click(string name,bool drag=false)
            {
                var pick=Item(name);
                if(!pick.enabled || ShaderUtil.ShaderHasError(pick.sharedMaterial.shader))
                    throw new Exception("Missing or invalid "+name);
                Vector2 at=FindProp(pick);
                Pointer(controller,at,true);
                if(drag)
                {
                    var ankle=body.bones.First(b=>b && b.name=="Bip001 L Foot");
                    at=camera.WorldToScreenPoint(Vector3.Lerp(ankle.position,ankle.parent.position,.42f));
                    var leg=outfit.Pick(at);
                    if(!leg.hit || leg.part==null) throw new Exception($"Missed posed leg {at}");
                    Debug.Log($"FLOOR DROP {leg.part.renderer.name} {root.InverseTransformPoint(leg.world)}");
                    Pointer(controller,at,true,false);
                }
                Pointer(controller,at,false);
            }
            View(new Vector3(0,.065f,.06f),new Vector3(0,.165f,1),.37f);
            Capture(camera,null,"floor-throw-front",1280,720);
            View(new Vector3(0,.065f,.06f),new Vector3(0,1,.31f),.38f);
            Capture(camera,null,"floor-throw-above",1280,720);
            var stable=floor.position;
            var left=Item("Folded stocking L");
            var right=Item("Folded stocking R");
            var otherShoe=Item("Sandal R");
            var settled=right.GetComponent<MeshFilter>().sharedMesh.vertices;
            float changed=0;
            for(int i=0;i<settled.Length;i+=33)
                changed=Mathf.Max(changed,Mathf.Abs((settled[i]-settled[0]).magnitude-(falling[i]-falling[0]).magnitude));
            float drop=falling.Average(p=>p.y)-settled.Average(p=>p.y);
            Debug.Log($"YAE DRAPE descent={drop*1000:F1} mm shape change={changed*1000:F1} mm");
            if(drop<.035f || changed<.004f) throw new Exception("No cloth descent or deformation");
            View(root.InverseTransformPoint(left.bounds.center),new Vector3(.24f,.58f,1),.108f);
            Capture(camera,null,"floor-throw-detail",920,600);
            Snapshot("all");
            void Toss(Renderer prop,int side,string label)
            {
                View(new Vector3(0,.12f,.04f),new Vector3(.04f,.47f,1),.47f);
                var at=FindProp(prop);
                var before=floor.InverseTransformPoint(prop.bounds.center);
                Vector2 up=Vector2.up*camera.pixelHeight*.25f;
                Pointer(controller,at,true);
                for(int j=1;j<=16;j++)
                {
                    Pointer(controller,at+up*(j/16f),true,false);
                    Step(1);
                }
                Step(12);
                var high=floor.InverseTransformPoint(prop.bounds.center);
                if(!prop.enabled || high.y-before.y<.06f) throw new Exception($"Pickup failed for {label} {before:F3} -> {high:F3}");
                Capture(camera,null,"floor-throw-"+label+"-held",1280,720);
                var swing=Vector2.right*side*camera.pixelHeight*.116f;
                for(int j=1;j<=5;j++)
                {
                    Pointer(controller,at+up+swing*(j/5f),true,false);
                    Step(1);
                }
                var released=prop.transform.localRotation;
                var releasePoint=floor.InverseTransformPoint(prop.bounds.center);
                Pointer(controller,at+up+swing,false);
                float turn=0,travel=0;
                for(int j=0;j<118;j++)
                {
                    Step(1);
                    turn=Mathf.Max(turn,Quaternion.Angle(released,prop.transform.localRotation));
                    // A bounce can end right back at the original pickup point.
                    // Measure horizontal motion after letting go, excluding the lift.
                    var delta=floor.InverseTransformPoint(prop.bounds.center)-releasePoint;
                    travel=Mathf.Max(travel,new Vector2(delta.x,delta.z).magnitude);
                }
                var end=floor.InverseTransformPoint(prop.bounds.center);
                Debug.Log($"YAE PICKUP {label} start={before:F3} high={high:F3} end={end:F3} spin={turn:F0} degrees travel={travel*1000:F1} mm");
                if(!prop.enabled || prop.transform.parent!=floor || end.y>high.y-.055f ||
                    travel<.025f || (prop!=right && turn<12))
                    throw new Exception("Throw failed for "+label);
                Snapshot(label+"-rest");
            }
            void ToggleRing()
            {
                var tex=ring.sharedMesh;
                var points=tex.vertices;
                var triangles=tex.triangles;
                for(int k=0;k<triangles.Length;k+=3)
                {
                    var point=(points[triangles[k]]+points[triangles[k+1]]+points[triangles[k+2]])/3;
                    Vector2 p=camera.WorldToScreenPoint(ring.transform.TransformPoint(point));
                    var hit=outfit.Pick(p);
                    if(!hit.hit || hit.part!=null || (hit.world-ring.transform.TransformPoint(point)).magnitude>.012f) continue;
                    Pointer(controller,p,true);
                    Pointer(controller,p,false);
                    Step(48);
                    return;
                }
                throw new Exception("Anklet is unreachable");
            }
            ToggleRing();
            if(ring.transform.parent!=floor || Top(-1)>0 || shoe.transform.parent!=floor)
                throw new Exception("Removing anklet changed the rest of the outfit");
            Snapshot("anklet");
            Toss(ring.GetComponent<Renderer>(),1,"ring");
            ToggleRing();
            if(ring.transform.parent!=body.bones[joint]) throw new Exception("Failed to put anklet back on");
            CheckRoll(1);
            foreach(var prop in new[]{left,right,otherShoe,Item("Sandal L")})
            {
                var v=prop.GetComponent<MeshFilter>().sharedMesh.vertices;
                float low=v.Min(p=>floor.InverseTransformPoint(prop.transform.TransformPoint(p)).y);
                float high=v.Max(p=>floor.InverseTransformPoint(prop.transform.TransformPoint(p)).y);
                Debug.Log($"YAE LAND {prop.name} low={low*1000:F2} mm high={high*1000:F2} mm center={floor.InverseTransformPoint(prop.bounds.center):F3}");
                if((prop==left || prop==right) && high>.04f)
                    throw new Exception($"Stocking did not collapse flat {prop.name} {high}");
                if(low<0 || low>.003f || !prop.enabled || prop.transform.localScale!=Vector3.one)
                    throw new Exception($"Floor clearance {prop.name} {low}");
            }
            var atRest=right.bounds.center;
            Step(36);
            float drift=floor.InverseTransformVector(right.bounds.center-atRest).magnitude;
            Debug.Log($"YAE DRAPE drift={drift*1000:F3} mm");
            if(drift>.001f) throw new Exception("Cloth still creeping on the floor");
            Click("Folded stocking R");
            Step(110);
            Pull(1,.0015f,"flick");
            Step(76);
            float difference=floor.InverseTransformVector(right.bounds.center-atRest).magnitude;
            if(!right.enabled || difference<.028f) throw new Exception("Stocking ignored the release flick");
            Debug.Log($"YAE THROW stocking displacement={difference*1000:F1} mm");
            Snapshot("flick");
            Toss(right,-1,"cloth");
            Toss(Item("Sandal L"),1,"shoe");
            Click("Folded stocking L");
            Step(53);
            Snapshot("roll");
            Step(66);
            if(left.enabled || !right.enabled || Top(-1)!=other || Top(1)>0)
                throw new Exception($"Side mismatch after dressing L {Top(-1)} {Top(1)}");
            Snapshot("one");
            Click("Sandal L",true);
            Step(160);
            if(shoe.transform.parent==floor || !shoe.GetComponent<Renderer>().enabled ||
               otherShoe.transform.parent!=floor || Top(1)>0 || !right.enabled)
                throw new Exception($"Left shoe did not return independently L={shoe.transform.parent.name}, R={otherShoe.transform.parent.name}, right hem={Top(1)}, right visible={right.enabled}");
            if((floor.position-stable).magnitude>.0001f) throw new Exception("Floor floated");
            Snapshot("single");
            Click("Sandal R");
            Step(151);
            if(otherShoe.transform.parent==floor || Top(1)>0) throw new Exception("Shoe restored the stocking");
            Click("Folded stocking R");
            Step(315);
            if(!fabric.enabled || right.enabled || Top(1)!=other || Top(-1)!=other ||
               otherShoe.transform.parent==floor || shoe.transform.parent==floor)
                throw new Exception("Putting on a stocking under a worn shoe failed");
            Snapshot("restored");
            Debug.Log("YAE FLOOR PASS separate pickup, return under worn shoe, stable floor");
            return;
        }
        setBare(false);
        Step(128);
        if(fabric.enabled || Top(-1)>0 || Top(1)>0) throw new Exception("Returning shoes restored stockings");
        Shot("shoes-only");
        actor.SelectStyle(style);
        if(!fabric.enabled || Top(-1)!=other || Top(1)!=other) throw new Exception("Stockings not restored");
        actor.SelectStyle(-1);
        if(fabric.enabled) throw new Exception("Fabric still visible");
        actor.SelectStyle(style);
        if(!fabric.enabled) throw new Exception("Fabric not restored");
        Pull(-1,.01f,"blocked");
        if(Top(-1)<.20f || Top(-1)>.23f || Top(1)!=other || !fabric.enabled)
            throw new Exception("Shoe failed to stop the cuff");
    }

    static void CheckSlide(SkinnedMeshRenderer feet,MeshFilter prop,int frame,Func<int,float> rise=null)
    {
        var m=feet.transform.worldToLocalMatrix*prop.transform.localToWorldMatrix;
        var shoe=prop.sharedMesh.vertices.Select(m.MultiplyPoint3x4).ToArray();
        var floor=feet.transform.parent.Find("Footwear floor");
        float ground=feet.transform.InverseTransformPoint(floor.position).y;
        float clearance=shoe.Min(v=>v.y)-ground;
        if(clearance<0) throw new Exception($"{prop.name} below floor at frame {frame}, gap {clearance*1000} mm");
        CheckClearance(feet,prop.name,shoe,prop.sharedMesh.triangles,frame,rise);
    }

    // Intersect triangle edges in both directions in actor space. Index the
    // accessory by depth to avoid comparing every pair of triangles.
    static void CheckClearance(SkinnedMeshRenderer feet,string name,Vector3[] shoe,int[] tris,int frame,Func<int,float> rise,int[] subset=null)
    {
        bool Crosses(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f)
        {
            var x=e-d;
            var y=f-d;
            bool Cuts(Vector3 start,Vector3 end)
            {
                var ray=end-start;
                var h=Vector3.Cross(ray,y);
                float det=Vector3.Dot(x,h);
                if(Mathf.Abs(det)<1e-15f) return false;
                var offset=start-d;
                float u=Vector3.Dot(offset,h)/det;
                if(u<0 || u>1) return false;
                var q=Vector3.Cross(offset,x);
                float v=Vector3.Dot(ray,q)/det;
                float t=Vector3.Dot(y,q)/det;
                return v>=0 && u+v<=1 && t>0 && t<1;
            }
            return Cuts(a,b) || Cuts(b,c) || Cuts(c,a);
        }
        var bounds=new Bounds[tris.Length/3];
        var all=new Bounds(shoe[tris[0]],Vector3.zero);
        for(int j=0;j<tris.Length;j+=3)
        {
            var box=new Bounds(shoe[tris[j]],Vector3.zero);
            box.Encapsulate(shoe[tris[j+1]]);
            box.Encapsulate(shoe[tris[j+2]]);
            bounds[j/3]=box;
            all.Encapsulate(box);
        }
        var slices=new List<int>[32];
        float step=slices.Length/Mathf.Max(.000001f,all.size.z);
        int Slice(float z) => Mathf.Clamp(Mathf.FloorToInt((z-all.min.z)*step),0,slices.Length-1);
        for(int k=0;k<slices.Length;k++) slices[k]=new List<int>();
        for(int j=0;j<tris.Length;j+=3)
            for(int k=Slice(bounds[j/3].min.z);k<=Slice(bounds[j/3].max.z);k++) slices[k].Add(j);
        var baked=new Mesh();
        try
        {
            feet.BakeMesh(baked,true);
            var points=baked.vertices;
            if(rise!=null)
            {
                var normal=baked.normals;
                for(int i=0;i<points.Length;i++) points[i]+=normal[i]*rise(i);
            }
            var ids=subset ?? baked.triangles;
            for(int i=0;i<ids.Length;i+=3)
            {
                var a=points[ids[i]]; var b=points[ids[i+1]]; var c=points[ids[i+2]];
                var box=new Bounds(a,Vector3.zero);
                box.Encapsulate(b);
                box.Encapsulate(c);
                if(!box.Intersects(all)) continue;
                for(int k=Slice(box.min.z);k<=Slice(box.max.z);k++)
                foreach(int j in slices[k])
                {
                    if(!box.Intersects(bounds[j/3])) continue;
                    var d=shoe[tris[j]]; var e=shoe[tris[j+1]]; var f=shoe[tris[j+2]];
                    if(Crosses(a,b,c,d,e,f) || Crosses(d,e,f,a,b,c))
                        throw new Exception($"{name} crosses {feet.name} at sample {frame} triangle {j/3} {(a*1000).ToString("F1")}");
                }
            }
        }
        finally { Object.Destroy(baked); }
    }

    // Capture the same skinned surface seen by the game, in actor space.
    static void ExportLeg(SkinnedMeshRenderer feet)
    {
        using var file=new BinaryWriter(File.Create(ShapeStudy ? "Logs/YaeShape.bin" : "Logs/YaeLegStudy.bin"));
        void Vector(Vector3 v) { file.Write(v.x); file.Write(v.y); file.Write(v.z); }
        var baked=new Mesh();
        try
        {
            feet.BakeMesh(baked,true);
            var points=baked.vertices;
            var normals=baked.normals;
            var rest=feet.sharedMesh.vertices;
            var uv=new System.Collections.Generic.List<Vector3>();
            feet.sharedMesh.GetUVs(0,uv);
            var colors=feet.sharedMesh.colors32;
            var indices=feet.sharedMesh.triangles;
            file.Write(points.Length);
            for(int i=0;i<points.Length;i++)
            {
                Vector(points[i]); Vector(normals[i]); Vector(rest[i]); Vector(uv[i]);
                file.Write(colors[i].r); file.Write(colors[i].g); file.Write(colors[i].b);
            }
            file.Write(indices.Length);
            foreach(int i in indices) file.Write(i);
        }
        finally { Object.Destroy(baked); }
    }

    static void CaptureLighting(Camera camera,Transform root,Material skin)
    {
        var lighting=Object.FindObjectOfType<UIEvents>(true);
        var key=lighting.directionalLight.transform;
        var previous=key.rotation;
        var previousRim=lighting.characterLightCurrent.rimLightOn;
        var home=camera.transform.position;
        var orientation=camera.transform.rotation;
        void Frame(string name,Vector3 target,Vector3 direction,float extent,int width,int height)
        {
            float distance=extent/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            camera.transform.position=root.TransformPoint(target+direction.normalized*distance);
            camera.transform.LookAt(root.TransformPoint(target),root.up);
            Capture(camera,null,"YaeMiko-"+name,width,height);
        }
        void Portrait(string name) => Frame(name,new Vector3(0,.94f,.012f),new Vector3(.28f,.07f,1),1.025f,1080,1600);
        void Detail(string name) => Frame(name,new Vector3(.02f,.158f,.027f),new Vector3(-.88f,.34f,.79f),.176f,1360,1020);
        try
        {
            lighting.LerpCharacterLight(0);
            if(NprStudy)
            {
                lighting.OnRimSwitch(true);
                Detail("edges");
                lighting.OnRimSwitch(false);
                Detail("rim-off");
                lighting.OnRimSwitch(true);
                lighting.OnOutlineSwitch(false);
                try { Detail("ink-off"); }
                finally { lighting.OnOutlineSwitch(true); }
            }
            Portrait("day");
            Frame("outside",new Vector3(.01f,.47f,.014f),new Vector3(-.99f,.02f,.28f),.52f,960,1440);
            Detail("instep");
            lighting.LerpCharacterLight(1);
            Portrait("night");
            Detail("night-detail");
            lighting.LerpCharacterLight(0);
            key.rotation=Quaternion.LookRotation(root.TransformDirection(new Vector3(-.84f,-.48f,-.36f)));
            Frame("side-light",new Vector3(.01f,.162f,.032f),new Vector3(.55f,.43f,.98f),.194f,1440,1080);
            key.rotation=Quaternion.LookRotation(root.TransformDirection(new Vector3(-.85f,-.28f,.25f)));
            skin.SetFloat("_SkinScatter",0);
            Detail("scatter-off");
            skin.SetFloat("_SkinScatter",1);
            Detail("scatter-on");
        }
        finally
        {
            skin.SetFloat("_SkinScatter",1);
            lighting.LerpCharacterLight(0);
            if(NprStudy) lighting.OnRimSwitch(previousRim);
            key.rotation=previous;
            camera.transform.SetPositionAndRotation(home,orientation);
        }
    }

    static void CheckLegs(SkinnedMeshRenderer feet,SkinnedMeshRenderer body)
    {
        var mesh=feet.sharedMesh;
        if(!feet.sharedMaterial.IsKeywordEnabled("YAE_SKIN") || mesh.bounds.size.y<.77f)
            throw new Exception("Missing whole leg or skin shading");
        // Every directed edge must have a single opposite, except at the
        // two upper hems. Check indices so coincident seams also fail.
        var faces=mesh.triangles;
        var positions=mesh.vertices;
        var edges=new System.Collections.Generic.HashSet<(int,int)>();
        for(int i=0;i<faces.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            int a=faces[i+j],b=faces[i+(j+1)%3];
            if(positions[a].Equals(positions[b]) || !edges.Add((a,b)))
                throw new Exception($"Degenerate or duplicate Yae edge {a} to {b} at {positions[a]}");
        }
        foreach(var (a,b) in edges)
            if(!edges.Contains((b,a)) && Mathf.Min(positions[a].y,positions[b].y)<.84f)
                throw new Exception("Open Yae leg at "+positions[a]);
        var hem=edges.Where(e=>!edges.Contains((e.Item2,e.Item1))).Select(e=>e.Item1).ToArray();
        var pose=new Mesh();
        try
        {
            feet.BakeMesh(pose,true);
            var leg=pose.vertices;
            var legNormals=pose.normals;
            body.BakeMesh(pose,true);
            var toRoot=feet.transform.worldToLocalMatrix*body.transform.localToWorldMatrix;
            var src=pose.vertices;
            var srcNormals=pose.normals;
            var shorts=body.sharedMesh.triangles.Distinct()
                .Where(i=>{float y=toRoot.MultiplyPoint3x4(src[i]).y; return y>.80f && y<.96f;})
                .Select(i=>(point:toRoot.MultiplyPoint3x4(src[i]),normal:toRoot.MultiplyVector(srcNormals[i]))).ToArray();
            float gap=0, normalGap=0;
            foreach(int j in hem)
            {
                float closest=float.PositiveInfinity, angle=180;
                foreach(var s in shorts)
                {
                    float d=(s.point-leg[j]).sqrMagnitude;
                    if(d<closest) closest=d;
                    if(d<1e-10f) angle=Mathf.Min(angle,Vector3.Angle(legNormals[j],s.normal));
                }
                gap=Mathf.Max(gap,Mathf.Sqrt(closest));
                normalGap=Mathf.Max(normalGap,angle);
            }
            Debug.Log($"YAE HEM {hem.Length} vertices, max separation {gap*1000:F4} mm, normals {normalGap:F3} deg");
            if(gap>.0001f) throw new Exception("Gap at Yae shorts "+gap);
            if(normalGap>.1f) throw new Exception("Shading discontinuity at Yae shorts "+normalGap);
        }
        finally { Object.Destroy(pose); }
        Debug.Log($"YAE LEGS {positions.Length} vertices {faces.Length/3} faces, no open edges below shorts");
    }

    static Vector3[] CalfScales(SkinnedMeshRenderer body) =>
        body.bones.Where(b=>b && (b.name=="Bip001 R Calf" || b.name=="Bip001 L Calf")).Select(b=>b.localScale).ToArray();

    // Anchor the camera to the actor, so changing foot length never reframes a comparison.
    static void CaptureFootProfile(Camera camera,Transform root)
    {
        var home=camera.transform.position;
        var rotation=camera.transform.rotation;
        var near=camera.nearClipPlane;
        var far=camera.farClipPlane;
        void Shot(string view,Vector3 offset,float height,float halfHeight)
        {
            var center=new Vector3(.024f,height,.020f);
            var distance=halfHeight/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            camera.transform.position=root.TransformPoint(center+offset.normalized*distance);
            camera.transform.LookAt(root.TransformPoint(center),root.up);
            Capture(camera,null,"YaeMiko-"+view,960,720);
        }
        try
        {
            var focus=root.TransformPoint(new Vector3(.012f,.49f,.014f));
            var range=.545f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            camera.transform.position=focus+root.TransformVector(new Vector3(.42f,.06f,1).normalized*range);
            camera.transform.LookAt(focus,root.up);
            Capture(camera,null,"YaeMiko-legs",960,1440);
            Shot("profile",new Vector3(1,.06f,.13f),.121f,.154f);
            Shot("angle",new Vector3(.96f,.55f,.81f),.121f,.154f);
            Shot("sole",new Vector3(.12f,-.83f,-.56f),.084f,.14f);
            if(ShapeStudy)
            {
                // A fixed depth interval isolates the same foot from either side.
                // Keep the pose and framing independent of its changing bounds.
                var center=root.TransformPoint(new Vector3(.097f,.102f,.009f));
                var distance=.093f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
                var scale=root.TransformVector(Vector3.right).magnitude;
                camera.nearClipPlane=(distance-.065f)*scale;
                camera.farClipPlane=(distance+.065f)*scale;
                void Profile(string view, Vector3 direction)
                {
                    camera.transform.position=center+root.TransformVector(direction.normalized*distance);
                    camera.transform.LookAt(center,root.up);
                    Capture(camera,null,"YaeMiko-"+view,1120,840);
                }
                Profile("outer",new Vector3(1,.04f,-.09f));
                Profile("inner",new Vector3(-1,.04f,.09f));
                Profile("toes",new Vector3(1,.35f,.43f));
            }
        }
        finally
        {
            camera.nearClipPlane=near;
            camera.farClipPlane=far;
            camera.transform.SetPositionAndRotation(home,rotation);
        }
    }

    // Render across real Play Mode frames. Camera.Render within a single
    // update can reuse the previous frame's skinned vertex buffers.
    static void CaptureHover()
    {
        frame=Time.frameCount;
        var camera=Object.FindObjectOfType<CameraController>().GetComponent<Camera>();
        var actor=Object.FindObjectOfType<StarRailWardrobeActor>();
        var home=camera.transform.position;
        var rotation=camera.transform.rotation;
        var ground=actor.transform.parent.TransformPoint(position);
        if(previewFrame==45 && actor.transform.localPosition.y<=position.y)
            throw new Exception("Yae did not lift off during Play Mode capture");
        try
        {
            float close=Mathf.SmoothStep(0,1,(previewFrame-63)/70f);
            var focus=ground+Vector3.up*Mathf.Lerp(.94f,.345f,close);
            float distance=Mathf.Lerp(1.14f,.445f,close)/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            var orbit=Quaternion.AngleAxis(Mathf.SmoothStep(0,49,previewFrame/179f),Vector3.up);
            camera.transform.position=focus-orbit*camera.transform.forward*distance+Vector3.up*(.275f*close);
            camera.transform.LookAt(focus);
            Capture(camera,null,"hover-"+previewFrame.ToString("D3"),864,1152);
        }
        finally { camera.transform.SetPositionAndRotation(home,rotation); }
        if(++previewFrame==180)
        {
            Time.captureDeltaTime=previousStep;
            previewFrame=-1;
        }
    }

    static void CheckTakeoff(StarRailWardrobeActor actor)
    {
        var root=actor.transform;
        var feet=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
        var posed=new Mesh();
        var ground=root.parent.TransformPoint(position);
        // Measure one foot along its own forward axis, excluding the shin.
        var axis=Quaternion.AngleAxis(5,Vector3.up)*Vector3.forward;
        var flat=feet.sharedMesh.vertices.Where(p=>p.x>0 && p.y<feet.sharedMesh.bounds.min.y+.08f)
            .Select(p=>Vector3.Dot(p,axis)).ToArray();
        float flatSpan=flat.Max()-flat.Min();
        var min=float.PositiveInfinity;
        var low=float.PositiveInfinity;
        var high=float.NegativeInfinity;
        try
        {
            for(int i=0;i<180;i++)
            {
                if(i>0) actor.Tick(1f/30);
                // Keep positions in actor space. TransformPoint applies the wardrobe scale.
                feet.BakeMesh(posed,true);
                float gap=root.TransformPoint(posed.bounds.min).y-ground.y;
                min=Mathf.Min(min,gap);
                if(i>=42)
                {
                    low=Mathf.Min(low,gap);
                    high=Mathf.Max(high,gap);
                }
            }
            Debug.Log($"YAE TAKEOFF min={min:F5} hover={low:F5}..{high:F5} flatSpan={flatSpan:F5}");
            if(min<0 || low<.02f || high-low<.01f) throw new Exception("Invalid takeoff or hover clearance");
        }
        finally
        {
            Object.Destroy(posed);
        }
    }

    static void CheckForefeet(SkinnedMeshRenderer feet,string id)
    {
        var mesh=feet.sharedMesh;
        var atlas=feet.sharedMaterial.GetTexture("_ToeAtlas");
        var uv=mesh.uv.Where(t=>t.x>0).ToArray();
        var templates=new[]{"R","L"}.Select(side=>Resources.Load<Mesh>("Stockings/YaeForefoot"+side).uv).ToArray();
        if(!atlas || templates.Any(t=>t.Length<=253 || t.Take(253).Count(p=>p.y>.1f)!=50)
            || !uv.SequenceEqual(templates.SelectMany(t=>t)) || mesh.colors32.Count(c=>c.b==255)!=uv.Count(t=>t.y>.1f))
            throw new Exception("Lost toe or nail UVs on "+id);
        // Ignore split UV indices. Any open edge below the ankle is a gap.
        var v=mesh.vertices;
        var faces=mesh.triangles;
        float limit=mesh.bounds.min.y+.09f;
        var open=new System.Collections.Generic.HashSet<(Vector3Int,Vector3Int)>();
        for (int i=0;i<faces.Length;i+=3)
        for (int j=0;j<3;j++)
        {
            var a=v[faces[i+j]];
            var b=v[faces[i+(j+1)%3]];
            if (a.y>limit && b.y>limit) continue;
            var p=Vector3Int.RoundToInt(a*100000);
            var q=Vector3Int.RoundToInt(b*100000);
            if(!open.Remove((q,p))) open.Add((p,q));
        }
        if(open.Count>0) throw new Exception("Unclosed forefoot on "+id+" edges="+open.Count+" "+open.First());
    }

    static StockingSurface.Hit Probe(CameraController controller,SkinnedMeshRenderer r,Vector2 pixel)
    {
        var method=typeof(CameraController).GetMethod("PickActor",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var hit=(StockingSurface.Hit)method.Invoke(controller,new object[]{pixel});
        Debug.Log($"PICK {r.name} visible={r.isVisible} bounds={r.bounds} pixel={pixel} hit={hit.part?.renderer.name} cloth={hit.cloth} point={hit.world}");
        return hit;
    }

    static void Pointer(CameraController controller, Vector2 pixel, bool pressed, bool down=true)
    {
        var method=typeof(CameraController).GetMethod("ProcessPointer",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        method.Invoke(controller,new object[]{pixel,false,pressed && down,false,false,pressed,false,false,null,.016f,false});
    }

    static void Capture(Camera view, Canvas canvas,string name,int width,int height)
    {
        if(CuffStudy && !name.StartsWith("cuff-")) return;
        if(Environment.GetCommandLineArgs().Contains("-footwearCheckOnly") || (FloorStudy && !name.StartsWith("floor-"))) return;
        // Preserve the geometry study so material revisions can be compared
        // at the same pose, light and camera settings.
        if((ShapeStudy || SkinStudy || NprStudy) && !name.StartsWith("YaeMiko-",StringComparison.Ordinal)) return;
        var active=RenderTexture.active;
        var previous=view.targetTexture;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        var result=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=rt;
            if(canvas)
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=view;
                canvas.planeDistance=view.nearClipPlane+.02f;
                Canvas.ForceUpdateCanvases();
            }
            view.Render();
            RenderTexture.active=rt;
            result.ReadPixels(new Rect(0,0,width,height),0,0);
            result.Apply();
            var prefix=ShapeStudy ? "shape-" : NprStudy ? "npr-" : SkinStudy ? "skin-" : "footwear-";
            File.WriteAllBytes("Logs/"+prefix+name+".png",result.EncodeToPNG());
        }
        finally
        {
            if(canvas)
            {
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera=null;
            }
            view.targetTexture=previous;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(result);
        }
    }

    static void Finish(int code)
    {
        if(previewFrame>=0) Time.captureDeltaTime=previousStep;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        EditorApplication.Exit(code);
    }
}
