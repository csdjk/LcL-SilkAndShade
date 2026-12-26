using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class KeqingLegReview
{
    const string Key="Silk.KeqingLegReview";
    const string Prefix="Logs/KeqingLeg-after-";
    static int stage,frame;
    static int[] original;
    static Transform[] trim;
    static Vector3 position;
    static double deadline;
    static string error;

    static KeqingLegReview()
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
        deadline=EditorApplication.timeSinceStartup+150;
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
            if(EditorApplication.timeSinceStartup>deadline) throw new TimeoutException(Key);
            if(!Application.isPlaying || Time.frameCount<frame+8) return;
            frame=Time.frameCount;
            if(!Review()) return;
            if(error!=null) throw new Exception(error);
            Debug.Log("KEQING PASS "+Prefix);
            Finish(0);
        }
        catch(Exception e) { Debug.LogException(e); Finish(1); }
    }

    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        EditorApplication.Exit(code);
    }

    static bool Review()
    {
        var controller=Object.FindObjectOfType<CameraController>();
        var camera=controller.GetComponent<Camera>();
        camera.nearClipPlane=.012f;
        camera.fieldOfView=16;
        var root=controller.rotateObject.Find("keQing2");
        var body=root.Find("body").GetComponent<SkinnedMeshRenderer>();
        var Wear=FootwearSmoke.BindFootwear(controller);
        var animator=root.GetComponent<Animator>();
        if(animator) { animator.Play(0,0,.25f); animator.Update(0); }
        var hair=root.Find("hair").GetComponent<SkinnedMeshRenderer>();
        void Shot(string name,float y,float z,float yaw,float pitch,float height,int w=1000,int h=720,float x=0)
        {
            var focus=root.TransformPoint(new Vector3(x,y,z));
            float d=height*root.lossyScale.y*.5f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            camera.transform.position=focus+root.rotation*Quaternion.Euler(-pitch,yaw,0)*Vector3.forward*d;
            camera.transform.LookAt(focus,root.up);
            Capture(camera,name,w,h);
        }
        if(stage==0)
        {
            trim=hair.bones;
            original=body.sharedMesh.triangles;
            position=root.localPosition;
            Shot("original",.405f,.025f,15,6,.89f,700,1080);
            var joints=body.bones.Where(b=>b && (b.name.StartsWith("Thigh") || b.name.StartsWith("Knee") || b.name.StartsWith("Foot"))).ToArray();
            var pose=joints.Select(b=>(b.localPosition,b.localRotation,b.localScale)).ToArray();
            Wear(true);
            if(!pose.SequenceEqual(joints.Select(b=>(b.localPosition,b.localRotation,b.localScale))))
                throw new Exception("Changed original leg pose");
            stage++;
            return false;
        }
        var feet=root.Find("Bare feet").GetComponent<SkinnedMeshRenderer>();
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var fabric=(StockingInteraction)typeof(CameraController).GetField("fabric",flags).GetValue(controller);
        var pointer=typeof(CameraController).GetMethod("ProcessPointer",flags);
        void Pointer(Vector2 pixel,bool pressed,bool down=true)
            => pointer.Invoke(controller,new object[]{pixel,false,pressed && down,false,false,pressed,false,false,null,.016f,false});
        Vector2 Probe(Vector3 point,SkinnedMeshRenderer expected,bool cloth=false)
        {
            camera.transform.position=root.TransformPoint(point+new Vector3(0,.26f,.8f));
            camera.transform.LookAt(root.TransformPoint(point),root.up);
            camera.Render();
            Vector2 pixel=camera.WorldToScreenPoint(root.TransformPoint(point));
            var hit=fabric.Pick(pixel);
            if(hit.part?.renderer!=expected || (cloth && (!hit.cloth || !fabric.CanGrab(hit))))
                throw new Exception($"Missed {expected.name} at {point} got {hit.part?.renderer} cloth={hit.cloth}");
            Debug.Log($"KEQING hit {expected.name} point={root.InverseTransformPoint(hit.world):F4} cloth={hit.cloth}");
            return pixel;
        }
        void Tap(Vector2 pixel) { Pointer(pixel,true); Pointer(pixel,false); }
        var shin=new Vector3(.042f,.335f,0);
        var foot=new Vector3(.042f,.068f,.066f);
        if(stage==1)
        {
            if(!feet.enabled || hair.bones.SequenceEqual(trim) || ShaderUtil.ShaderHasError(feet.sharedMaterial.shader))
                throw new Exception("Invalid barefoot state");
            Shot("legs",.445f,.025f,15,6,.89f,700,1080);
            Shot("front",.124f,.044f,0,26,.271f);
            Shot("side",.129f,.046f,88,6,.214f);
            Shot("angle",.119f,.046f,53,29,.264f);
            Shot("back",.16f,0,161,9,.245f);
            Shot("detail",.066f,.077f,10,59,.126f,1180,800,.056f);
            Shot("profile",.452f,.02f,85,3,.92f,700,1080);
            Shot("rear",.452f,.02f,169,6,.92f,700,1080);
            Shot("stance",.816f,.02f,12,4,1.82f,720,1220);
            var lights=Object.FindObjectOfType<UIEvents>(true);
            var key=lights.directionalLight.transform;
            var saved=key.rotation;
            bool rim=lights.characterLightCurrent.rimLightOn;
            try
            {
                lights.OnRimSwitch(true);
                lights.LerpCharacterLight(1);
                Shot("night",.119f,.046f,53,29,.264f);
                lights.LerpCharacterLight(0);
                key.rotation=Quaternion.LookRotation(root.TransformDirection(new Vector3(-.85f,-.28f,.25f)));
                Shot("side-light",.119f,.046f,53,29,.264f);
            }
            finally
            {
                lights.LerpCharacterLight(0);
                lights.OnRimSwitch(rim);
                key.rotation=saved;
            }
            Geometry(feet,body,animator);
            Tap(Probe(shin,feet));
            if(!feet.enabled) throw new Exception("Shin toggled shoes");
            var pixel=Probe(foot,feet);
            var rotation=root.localRotation;
            Pointer(pixel,true);
            Pointer(pixel+Vector2.right*32,true,false);
            Pointer(pixel+Vector2.right*32,false);
            if(!feet.enabled || Quaternion.Angle(rotation,root.localRotation)<1) throw new Exception("Drag failed");
            controller.CancelPointer();
            root.localRotation=rotation;
            Tap(Probe(foot,feet));
            if(feet.enabled) throw new Exception("Foot tap failed");
            Tap(Probe(new Vector3(.042f,.03f,.066f),body));
            if(!feet.enabled) throw new Exception("Shoe tap failed");
            fabric.SelectStyle(Array.FindIndex(fabric.wardrobe.styles,s=>s.HasHem));
            stage++;
            return false;
        }
        if(stage==2)
        {
            var cuff=root.Find("Bare feet with stockings").GetComponent<SkinnedMeshRenderer>();
            if(!cuff.enabled || feet.enabled) throw new Exception("Failed to put on stockings");
            Shot("stockings",.445f,.025f,15,6,.89f,700,1080);
            Shot("cuff",.119f,.046f,53,29,.264f);
            CheckSeam(cuff.sharedMesh,body.sharedMesh,.164f);
            Probe(foot,cuff);
            var pixel=Probe(shin,body,true);
            Pointer(pixel,true);
            Pointer(pixel+Vector2.right*8,true,false);
            if(!fabric.Held) throw new Exception("Stocking drag failed");
            Pointer(pixel+Vector2.right*8,false);
            controller.CancelPointer();
            fabric.SelectStyle(0);
            Wear(true);
            if(!feet.enabled || cuff.enabled) throw new Exception("Reselect barefoot failed");
            Wear(false);
            stage++;
            return false;
        }
        if(feet.enabled || root.localPosition!=position || !body.sharedMesh.triangles.SequenceEqual(original) || !hair.bones.SequenceEqual(trim))
            throw new Exception("Failed to restore");
        Shot("restored",.405f,.025f,15,6,.89f,700,1080);
        Probe(shin,body,true);
        return true;
    }

    static int CheckSeam(Mesh mesh,Mesh body,float height)
    {
        var v=mesh.vertices;
        var triangles=mesh.triangles;
        var edges=new HashSet<(int,int)>();
        for(int i=0;i<triangles.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            int a=triangles[i+j],b=triangles[i+(j+1)%3];
            if(!edges.Remove((b,a)) && !edges.Add((a,b))) throw new Exception("Duplicate directed edge");
        }
        if(edges.Count==0 || edges.Any(e=>v[e.Item1].y<height-.0001f)) throw new Exception("Open seam below garment");
        var garment=body.vertices;
        var indices=body.triangles;
        var border=new Dictionary<(Vector3,Vector3),int>();
        foreach(var (a,b) in edges) border.Add((v[b],v[a]),b);
        var skin=mesh.boneWeights;
        var originalSkin=body.boneWeights;
        for(int i=0;i<indices.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            int a=indices[i+j],b=indices[i+(j+1)%3];
            if(!border.TryGetValue((garment[a],garment[b]),out int r)) continue;
            if(!skin[r].Equals(originalSkin[a])) throw new Exception("Mismatched seam bone weights");
            border.Remove((garment[a],garment[b]));
        }
        Debug.Log($"KEQING seam at {height:F3} matched {edges.Count-border.Count}/{edges.Count} edges");
        if(border.Count!=0) throw new Exception($"Unmatched garment edges {border.Count}: {border.First()}");
        return edges.Count;
    }

    internal static void Geometry(SkinnedMeshRenderer feet,SkinnedMeshRenderer body,Animator animator)
    {
        var mesh=feet.sharedMesh;
        var v=mesh.vertices;
        var triangles=mesh.triangles;
        var uv=new List<Vector3>();
        mesh.GetUVs(0,uv);
        var skin=feet.sharedMaterial;
        if(!skin.IsKeywordEnabled("YAE_SKIN") || skin.GetFloat("_SkinScatter")<=0 ||
           skin.GetTexture("_PackedShadowRampTex")!=body.sharedMaterial.GetTexture("_PackedShadowRampTex") ||
           skin.GetColor("_NailTint").a<=0 || uv.Count(p=>p.z>.9f)<100)
            throw new Exception("Invalid leg material or nails");
        int seams=CheckSeam(mesh,body.sharedMesh,.82f);
        var baked=new Mesh();
        var root=feet.transform.parent;
        float min=1,max=-1;
        for(int i=0;i<9;i++)
        {
            animator.Play(0,0,i/8f);
            animator.Update(0);
            feet.BakeMesh(baked);
            foreach(int side in new[]{-1,1})
            {
                float gap=baked.vertices.Where(p=>side*p.x>0).Min(p=>p.y)+root.localPosition.y;
                min=Mathf.Min(min,gap); max=Mathf.Max(max,gap);
            }
        }
        animator.Play(0,0,.25f);
        animator.Update(0);
        Object.Destroy(baked);
        Debug.Log($"KEQING mesh {v.Length} vertices {triangles.Length/3} faces open edges at garment={seams}, 9 idle samples both soles {1000*min:F3}..{1000*max:F3} mm");
        if(min<-.001f || max>.001f) throw new Exception("Lost ground contact");
        foreach(int side in new[]{-1,1})
        {
            var forward=Quaternion.AngleAxis(side*9,Vector3.up)*Vector3.forward;
            var foot=v.Where(p=>side*p.x>0 && p.y<.104f).ToArray();
            var heel=foot.OrderBy(p=>Vector3.Dot(p,forward)).First();
            var toe=foot.OrderByDescending(p=>Vector3.Dot(p,forward)).First();
            var delta=Vector3.ProjectOnPlane(toe-heel,Vector3.up);
            var axis=delta.normalized;
            var lateral=Vector3.Cross(Vector3.up,axis);
            var section=new List<Vector2>();
            for(int i=0;i<triangles.Length;i+=3)
            for(int j=0;j<3;j++)
            {
                var a=v[triangles[i+j]];
                var b=v[triangles[i+(j+1)%3]];
                if(a.x*side<=0 || a.y>.103f) continue;
                float da=Vector3.Dot(a-heel,axis)-.75f*delta.magnitude;
                float db=Vector3.Dot(b-heel,axis)-.75f*delta.magnitude;
                if(da*db>0 || da==db) continue;
                var p=Vector3.Lerp(a,b,da/(da-db));
                section.Add(new Vector2(Vector3.Dot(p,lateral),p.y)*1000);
            }
            float width=section.Max(p=>p.x)-section.Min(p=>p.x);
            float depth=section.Max(p=>p.y)-section.Min(p=>p.y);
            if(Mathf.Abs(delta.magnitude*1000-144)>2 || Mathf.Abs(width-52)>1.5f || Mathf.Abs(depth-22.5f)>1.5f)
                throw new Exception("Unexpected Keqing foot proportions");
            Debug.Log($"KEQING side {side} length {delta.magnitude*1000:F2} mm, section at 75% {width:F2} x {depth:F2} mm");
        }
    }

    static void Capture(Camera view,string name,int w,int h)
    {
        var active=RenderTexture.active;
        var previous=view.targetTexture;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var result=new Texture2D(w,h,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=rt;
            view.Render();
            RenderTexture.active=rt;
            result.ReadPixels(new Rect(0,0,w,h),0,0);
            result.Apply();
            File.WriteAllBytes(Prefix+name+".png",result.EncodeToPNG());
        }
        finally
        {
            view.targetTexture=previous;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(result);
        }
    }
}
