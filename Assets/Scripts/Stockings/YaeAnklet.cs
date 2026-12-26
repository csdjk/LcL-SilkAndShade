using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Use the original rigid jewellery, including the tassel and the two cords.
// Split the inside of the loops at a clasp so the cord can leave the ankle
// sideways without having to pass through the foot or the platform shoe.
internal sealed class YaeAnklet : IDisposable
{
    readonly Transform bone, floor;
    readonly MeshRenderer draw;
    readonly Mesh mesh;
    readonly Vector3 pivot;
    readonly Quaternion mount;
    readonly float scale;
    readonly Vector3[] closed, open, flat, vertices;
    readonly int[] triangles;
    readonly YaeFloorPhysics physics;
    internal YaeFloorPhysics.Prop Prop {get; private set;}
    Vector3 pickup, impulse;
    Quaternion pickupRotation;
    float progress, goal;
    YaePickup grip;
    int handle;
    internal bool Detached => progress==1;
    internal bool Moving => progress!=goal;

    internal YaeAnklet(StockingSurface surface,int joint,Transform bone,Transform floor,Material material,YaeFloorPhysics physics)
    {
        this.bone=bone;
        this.floor=floor;
        this.physics=physics;
        var body=surface.body;
        var source=body.renderer.sharedMesh;
        var points=source.vertices;
        var tint=source.colors32;
        var tangents=source.tangents;
        var bind=floor.worldToLocalMatrix*bone.localToWorldMatrix*body.poses[joint];
        var bounds=new Bounds();
        int count=0;
        for(int i=0;i<points.Length;i++)
        {
            if(body.weights[i].boneIndex0!=joint) continue;
            points[i]=bind.MultiplyPoint3x4(points[i]);
            if(count++==0) bounds.center=points[i];
            bounds.Encapsulate(points[i]);
        }
        if(count==0) throw new InvalidOperationException("Missing anklet vertices");
        Vector3 center=bounds.center;
        pivot=bone.InverseTransformPoint(floor.TransformPoint(center));
        mount=Quaternion.Inverse(bone.rotation)*floor.rotation;
        scale=floor.lossyScale.y/bone.lossyScale.y;
        var map=new Dictionary<int,int>();
        var shape=new List<Vector3>();
        var opened=new List<Vector3>();
        var uv=new List<Vector2>();
        var normal=new List<Vector3>();
        var tangent=new List<Vector4>();
        var colors=new List<Color32>();
        var indices=new List<int>();
        void Add(int i,float branch)
        {
            Vector3 v=points[i]-center;
            // Share all indices except the small seam on the inner radius.
            float end=v.x>0 && Mathf.Abs(v.z)<.022f ? branch : Mathf.Sign(v.z);
            int key=end>0 ? i : ~i;
            if(!map.TryGetValue(key,out int id))
            {
                id=shape.Count;
                map.Add(key,id);
                shape.Add(v);
                float loose=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.023f,.036f,v.x));
                opened.Add(v+new Vector3(.012f,0,end*.054f)*loose);
                uv.Add(surface.uv[i]);
                colors.Add(tint[i]);
                normal.Add(bind.MultiplyVector(body.normals[i]).normalized);
                var t=bind.MultiplyVector(tangents[i]).normalized;
                tangent.Add(new Vector4(t.x,t.y,t.z,tangents[i].w));
            }
            indices.Add(id);
        }
        var ids=body.triangles;
        for(int t=0;t<ids.Length;t+=3)
        {
            int a=ids[t],b=ids[t+1],c=ids[t+2];
            if(body.weights[a].boneIndex0!=joint || body.weights[b].boneIndex0!=joint || body.weights[c].boneIndex0!=joint) continue;
            float end=Mathf.Sign(points[a].z+points[b].z+points[c].z-3*center.z);
            Add(a,end); Add(b,end); Add(c,end);
        }
        if(indices.Count==0) throw new InvalidOperationException("Missing anklet triangles");
        closed=shape.ToArray();
        open=opened.ToArray();
        triangles=indices.ToArray();
        flat=new Vector3[closed.Length];
        vertices=new Vector3[closed.Length];
        for(int i=0;i<closed.Length;i++)
        {
            var v=closed[i];
            // Spread the pendant out beyond the loop as the cord goes slack.
            float drop=Mathf.Max(0,-v.y-.012f);
            flat[i]=new Vector3(v.x-drop*.81f,.001f+(v.y+bounds.extents.y)*.24f,v.z+drop*.35f);
        }
        mesh=new Mesh {name="Yae anklet"};
        mesh.MarkDynamic();
        mesh.vertices=closed;
        mesh.SetUVs(0,uv);
        mesh.SetColors(colors);
        mesh.SetNormals(normal);
        mesh.SetTangents(tangent);
        mesh.triangles=triangles;
        var go=new GameObject("Anklet L"){layer=body.renderer.gameObject.layer};
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        draw=go.AddComponent<MeshRenderer>();
        draw.sharedMaterial=material;
        Attach();
    }

    internal int Index {get;}
    internal YaeAnklet(Mesh jewel,Material[] materials,Transform bone,Transform floor,YaeFloorPhysics physics,int layer)
    {
        Index=1;
        this.bone=bone;
        this.floor=floor;
        this.physics=physics;
        mesh=jewel;
        var center=jewel.bounds.center;
        pivot=bone.InverseTransformPoint(floor.TransformPoint(center));
        mount=Quaternion.Inverse(bone.rotation)*floor.rotation;
        scale=floor.lossyScale.y/bone.lossyScale.y;
        closed=jewel.vertices;
        for(int i=0;i<closed.Length;i++) closed[i]-=center;
        open=flat=closed;
        triangles=mesh.triangles;
        vertices=new Vector3[closed.Length];
        var go=new GameObject("Anklet R"){layer=layer};
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        draw=go.AddComponent<MeshRenderer>();
        draw.sharedMaterials=materials;
        Attach();
    }

    void Attach()
    {
        var t=draw.transform;
        t.SetParent(bone,false);
        t.localPosition=pivot;
        t.localRotation=mount;
        t.localScale=Vector3.one*scale;
        Array.Copy(closed,vertices,closed.Length);
        mesh.vertices=vertices;
        mesh.RecalculateBounds();
    }

    internal bool Pick(Ray ray,ref float nearest)
    {
        if(Moving) return false;
        if(YaeSandals.Hit(draw,vertices,triangles,ray,ref nearest)) return true;
        // A few millimetres of tolerance on the thin braid at full-body
        // zoom. Test the actual cord so the leg inside stays draggable.
        if(!Detached)
        {
            var bounds=draw.bounds;
            float margin=.004f*floor.lossyScale.y;
            bounds.Expand(2*margin);
            if(!bounds.IntersectRay(ray)) return false;
            var matrix=draw.transform.localToWorldMatrix;
            bool found=false;
            foreach(var point in vertices)
            {
                var offset=matrix.MultiplyPoint3x4(point)-ray.origin;
                float along=Vector3.Dot(offset,ray.direction);
                if(along<0 || along>nearest || (offset-ray.direction*along).sqrMagnitude>margin*margin) continue;
                nearest=along;
                found=true;
            }
            return found;
        }
        // Picking through the empty centre is useful when seen edge-on.
        if(!draw.bounds.IntersectRay(ray,out float distance) || distance>=nearest) return false;
        nearest=distance;
        return true;
    }

    internal float Distance(Camera camera,Vector2 pixel)
    {
        var anchor=bone.TransformPoint(pivot);
        Vector2 center=camera.WorldToScreenPoint(anchor);
        Vector2 edge=camera.WorldToScreenPoint(anchor+camera.transform.right*(.063f*floor.lossyScale.y));
        return (pixel-center).magnitude/Mathf.Max(16,(edge-center).magnitude);
    }

    internal void Begin(YaePickup owner,Vector3 contact)
    {
        // Keep hold of the same stitch as the clasp opens and the cord relaxes.
        var local=draw.transform.InverseTransformPoint(floor.TransformPoint(contact));
        handle=0;
        for(int i=1;i<closed.Length;i++)
            if((closed[i]-local).sqrMagnitude<(closed[handle]-local).sqrMagnitude) handle=i;
        grip=owner;
        goal=1;
    }

    internal void Cancel()
    {
        grip=null;
        goal=0;
    }

    internal void Remove(Vector3 velocity)
    {
        grip=null;
        impulse=velocity;
        goal=1;
    }

    internal void Wear()
    {
        pickup=draw.transform.localPosition;
        pickupRotation=draw.transform.localRotation;
        Prop.Retrieve();
        goal=0;
    }

    internal void Tick(float dt)
    {
        if(!Moving) return;
        progress=Mathf.MoveTowards(progress,goal,dt/(goal==0 && progress>.72f ? 1.06f : .65f));
        if(progress==0) { Attach(); return; }
        var t=draw.transform;
        if(t.parent!=floor)
        {
            t.SetParent(floor,false);
            t.localScale=Vector3.one;
        }
        float phase=Mathf.Min(1,progress/.72f);
        float gap=Mathf.SmoothStep(0,1,phase/.21f)*(1-Mathf.SmoothStep(0,1,(phase-.59f)/.34f));
        float clear=Mathf.SmoothStep(0,1,(phase-.19f)/.41f);
        float close=Mathf.SmoothStep(0,1,(phase-.55f)/.45f);
        Vector3 start=floor.InverseTransformPoint(bone.TransformPoint(pivot));
        float side=Index==0 ? -1 : 1;
        var from=start+new Vector3(side*.132f,.025f,.033f)*clear;
        var turn=Quaternion.Inverse(floor.rotation)*bone.rotation*mount;
        t.localRotation=Quaternion.Slerp(turn,Quaternion.Euler(26,24,-35),close);
        t.localPosition=Vector3.Lerp(from,start+new Vector3(side*.13f,.024f,.12f),close);
        for(int i=0;i<vertices.Length;i++)
            vertices[i]=Vector3.Lerp(Vector3.Lerp(closed[i],open[i],gap),flat[i],close);
        if(goal==0 && phase==1)
        {
            float f=Mathf.SmoothStep(0,1,(progress-.72f)/.28f);
            t.localPosition=Vector3.Lerp(t.localPosition,pickup,f)+new Vector3(0,.18f,.24f)*(f*(1-f));
            t.localRotation=Quaternion.Slerp(t.localRotation,pickupRotation,f);
        }
        else if(goal==1 && phase==1)
        {
            progress=1;
            if(Prop==null) Prop=new YaeFloorPhysics.Prop(physics,t,flat,true);
            if(grip!=null)
            {
                Prop.Launch(Vector3.zero,Vector3.zero);
                grip.Carry(Prop,t.localPosition+t.localRotation*flat[handle]);
                grip=null;
            }
            else Prop.Launch(new Vector3(side*.08f,.30f,.48f)+impulse*.72f,
                    new Vector3(14,7,8)+Vector3.Cross(Vector3.up,impulse)*14);
        }
        mesh.vertices=vertices;
        mesh.RecalculateBounds();
    }

    public void Dispose()
    {
        Object.Destroy(draw.gameObject);
        Object.Destroy(mesh);
    }
}
