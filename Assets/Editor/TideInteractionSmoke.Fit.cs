using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using WuwaURP;

public static partial class TideInteractionSmoke
{
    // Keep the loop, camera, resolution and light fixed across material revisions.
    static void FitStudy(Camera cam, WuwaCamera rig, Component outfit, SkinnedMeshRenderer shoes)
    {
        var actor = rig.actor;
        var tr = actor.transform;
        var loop = actor.GetComponent<Animation>();
        var args = Environment.GetCommandLineArgs();
        bool cycle = Array.IndexOf(args,"-tideCycle")>=0;
        bool sweep = shoes && Array.IndexOf(args,"-motionSweep")>=0;
        bool ring = actor.name == "Fleurdelys";
        int substeps = Array.IndexOf(args,"-subframes")>=0 ? 2 : 1;
        var label = Array.IndexOf(args, "-beforeDrape") >= 0 ? "before-" : "after-";
        if (cycle) label = "pair-" + label;
        var id = label + actor.name.ToLowerInvariant();
        var type = outfit.GetType();
        object Call(string key, params object[] fields) => type.GetMethod(key, Flags).Invoke(outfit, fields);
        var chart = new List<Vector4>();
        actor.sharedMesh.GetUVs(4, chart);
        var toes = tr.Find("Woven toes").GetComponent<SkinnedMeshRenderer>();
        var vertices = shoes.sharedMesh.vertices;
        var toe = rig.tide.leftToe;
        var other = rig.tide.rightToe;
        var ankle = rig.tide.leftFoot;
        var axis = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        void View(Vector3 point, float range, float yaw, float tilt)
        {
            var dir = (Quaternion.AngleAxis(yaw, Vector3.up) * axis - tilt * Vector3.up).normalized;
            cam.transform.SetPositionAndRotation(point - dir * range, Quaternion.LookRotation(dir));
        }
        void Shot(string name) { if(!sweep) Capture(cam,rig.sun,id+"-"+name); }
        void Step()
        {
            Call("LateUpdate");
            rig.tide.AlignToWater(tr,Time.time);
            Call("Solve",1f/(60*substeps),Vector2.zero);
        }
        loop["Loop"].time = loop["Loop"].length * .21f;
        loop.Sample();
        actor.forceMatrixRecalculationPerRender = true;
        toes.forceMatrixRecalculationPerRender = true;
        Shader.SetGlobalFloat("_WardrobeRain",0);
        if (shoes && Array.IndexOf(args,"-bareSandal")>=0)
        {
            // The bare model uses the separate toe loop rather than the band.
            Call("Select",-1);
            for(int i=0; i<5; i++) Step();
            id = "bare-"+actor.name.ToLowerInvariant()+(substeps>1?"-120":"");
            Record(1,.21f);
            if(!ring)
            {
                id += "-right";
                Record(-1,.21f);
            }
            return;
        }
        Call("Select",2);
        for(int i=0; i<5; i++) Step();
        var calf = Vector3.Lerp(ankle.position,ankle.parent.position,.55f);
        var foot = (toe.position+other.position)*.5f;
        Debug.Log($"[TideDrape] {actor.name} scale={tr.lossyScale:F4} root={tr.position:F4} rot={tr.eulerAngles} toe={tr.InverseTransformPoint(toe.position):F4} ankle={tr.InverseTransformPoint(ankle.position):F4} floor={rig.tide.transform.position:F4} lens={cam.fieldOfView} camera={cam.transform.position:F3} axis={axis:F3}");
        View(calf, .95f, 12, .085f);
        Shot("plain");
        if (!sweep && label.EndsWith("after-",StringComparison.Ordinal))
        {
            Shader.SetGlobalVector("_RainDrops",new Vector4(0,1,0,.65f));
            Shader.SetGlobalVector("_RainSurface",new Vector4(1,1,1,0));
            Shader.SetGlobalFloat("_WardrobeRain",1);
            Shot("wet");
            Shader.SetGlobalFloat("_WardrobeRain",0);
        }
        View(foot+Vector3.up*.057f,1.5f,27,.31f);
        Shot("arch");
        if(Array.IndexOf(args,"-edgeStudy")>=0)
        {
            View(toe.position+Vector3.up*.014f,.55f,61,.23f);
            id = "pair-depth-"+actor.name.ToLowerInvariant();
            var ink = typeof(WuwaCamera).GetField("outline",Flags);
            bool outline = (bool)ink.GetValue(rig);
            Shot("edge");
            ink.SetValue(rig,false);
            Shot("edge-no-ink");
            var body=actor.sharedMesh;
            var source=body.GetTriangles(3);
            try
            {
                body.SetTriangles(Array.Empty<int>(),3,false);
                Shot("edge-layer");
            }
            finally
            {
                body.SetTriangles(source,3,false);
                ink.SetValue(rig,outline);
            }
            toes.enabled=false;
            Shot("edge-skin");
            toes.enabled=true;
            return;
        }
        if (cycle)
        {
            View(ankle.position + Vector3.up*.052f,.65f,44,.11f);
            Shot("clasp");
            View(toe.position + Vector3.up*.014f,.55f,61,.23f);
            Shot("tip");
        }
        Call("Select",11);
        Step();
        View((ankle.parent.position + rig.tide.rightFoot.parent.position)*.5f+Vector3.up*.074f,2.07f,7,.12f);
        Shot("hem");
        Call("Select",10);
        Step();
        View(calf, 1.35f, 12, .085f);
        Shot("net");
        if (cycle)
        {
            View(foot+Vector3.up*.055f,1.58f,82,.26f);
            Shot("openwork");
        }
        Call("Select",2);
        Step();
        if (sweep)
        {
            for (int k=0; k<6; k++)
            {
                id = "walk-"+k+"-"+actor.name.ToLowerInvariant()+(substeps>1?"-120":"");
                Record(!ring && k%2==0 ? -1 : 1,k*.162f);
            }
        }
        else Record(1,.21f);

        void Record(int side,float start)
        {
            var samples = new Mesh();
            try
            {
                // Store the metric samples for this editor study only. Use the real
                // skinned surface and the original triangle partition in each frame.
                using var data = new BinaryWriter(File.Create(Path.Combine(Output,id+"-fit.bin")));
                int[] Groups(SkinnedMeshRenderer target,int[] indices,int channel)
                {
                    var mesh = target.sharedMesh;
                    var rest = mesh.vertices;
                    var uv = new List<Vector4>();
                    mesh.GetUVs(channel,uv);
                    if (target==actor) indices=indices.Where((k,n) => {
                        var first = n - n%3;
                        for(int j=0;j<3;j++)
                        {
                            var v = chart[indices[first+j]];
                            if(Mathf.Abs(v.w)<.5f || v.y>.26f) return false;
                        }
                        return true;
                    }).ToArray();
                    var ids=indices.Distinct().ToArray();
                    var map=new int[rest.Length];
                    data.Write(ids.Length); data.Write(indices.Length);
                    for(int i=0;i<ids.Length;i++)
                    {
                        var k=ids[i]; map[k]=i;
                        var q=uv.Count>k ? uv[k] : Vector4.zero;
                        data.Write(k);
                        data.Write(rest[k].x);data.Write(rest[k].y);data.Write(rest[k].z);
                        data.Write(q.x);data.Write(q.y);data.Write(q.z);data.Write(q.w);
                    }
                    foreach(var k in indices) data.Write(map[k]);
                    return ids;
                }
                var points = new List<Vector3>(actor.sharedMesh.vertexCount);
                void Positions(SkinnedMeshRenderer target,int[] ids)
                {
                    target.BakeMesh(samples);
                    samples.GetVertices(points);
                    var basis=tr.worldToLocalMatrix*target.transform.localToWorldMatrix;
                    foreach(var k in ids)
                    {
                        var p=basis.MultiplyPoint3x4(points[k]);
                        data.Write(p.x);data.Write(p.y);data.Write(p.z);
                    }
                }
                var skin=Groups(actor,actor.sharedMesh.GetTriangles(3),4);
                var tips=Groups(toes,toes.sharedMesh.triangles,2);
                var bands=Groups(shoes,shoes.sharedMesh.triangles,4);
                {
                    var w=shoes.sharedMesh.boneWeights;
                    var poses=shoes.sharedMesh.bindposes;
                    var bones=shoes.bones;
                    foreach(var g in bands.Where(k=>vertices[k].x>0).GroupBy(k=>w[k].boneIndex0))
                    {
                        var basis=poses[g.Key].inverse;
                        Debug.Log($"[TideJoint] {g.Key} {bones[g.Key].name} n={g.Count()} bind={basis.GetColumn(3):F5} rot={basis.rotation.eulerAngles} p={tr.InverseTransformPoint(bones[g.Key].position):F4}");
                    }
                    for(int slot=0;slot<shoes.sharedMesh.subMeshCount;slot++)
                    {
                        var ids=shoes.sharedMesh.GetTriangles(slot).Distinct().ToArray();
                        if(ids.Length==0)continue;
                        Debug.Log($"[TideSlot] {slot} size={ids.Length} y={ids.Min(k=>vertices[k].y):F4}..{ids.Max(k=>vertices[k].y):F4}");
                        data.Write(ids.Length);
                        foreach(var k in ids)data.Write(k);
                    }
                }
                var fw=type.GetProperty("Footwear",Flags).GetValue(outfit);
                int last=cycle ? Mathf.RoundToInt(loop["Loop"].length*24) : 75*substeps;
                for(int frame=0;frame<=last;frame++)
                {
                    Call("Update");
                    if(cycle || sweep)
                    {
                        loop["Loop"].time = cycle ? frame/24f : Mathf.Repeat(start*loop["Loop"].length+frame/(60f*substeps),loop["Loop"].length);
                        loop.Sample();
                    }
                    if(!cycle && (frame==1 || frame==44*substeps+1)) fw.GetType().GetMethod("Toggle",Flags).Invoke(fw,new object[]{side});
                    if(frame!=0 || cycle || sweep)Step();
                    data.Write(frame);data.Write(tr.position.y-rig.tide.transform.position.y);
                    Positions(actor,skin);
                    Positions(toes,tips);
                    Positions(shoes,bands);
                    if(!cycle && substeps==1 && (frame==0 || frame==6 || frame==12 || frame==18 || frame==61))
                    {
                        View((toe.position+other.position)*.5f+Vector3.up*.018f,1.94f,52,.32f);
                        Shot("fit-"+frame);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(samples); }
        }
    }
}
