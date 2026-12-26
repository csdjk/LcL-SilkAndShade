using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Extract both authored forefeet before the wardrobe bake modifies the body.
public static class YaeForefootBake
{
    const string Source = "Assets/AssetsRaw/YaeMiko/";
    const string Output = "Assets/Resources/Stockings/";

    [MenuItem("Tools/Silk and Shade/Bake local Yae forefeet")]
    public static void Run()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source+"YaeMiko.fbx");
        if (!model) throw new FileNotFoundException(Source+"YaeMiko.fbx");
        var body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body").sharedMesh;
        var left = Extract(body,1);
        var right = Extract(body,-1);
        var atlas = ReadAtlas();
        WardrobeBake.Save(left,Output+"YaeForefootL.asset");
        WardrobeBake.Save(right,Output+"YaeForefootR.asset");
        WardrobeBake.Save(atlas,Output+"YaeToeAtlas.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("YAE FOREFOOT PASS 2 x (203 skin + 50 nail source vertices, 337 source faces, 25 open edges)");
    }

    static Texture2D ReadAtlas()
    {
        var source = new Texture2D(2,2);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(Source+"Textures/Body_Diffuse.png")))
                throw new InvalidDataException("Unreadable Yae body diffuse");
            // The two UV islands fit inside this single 3/16 square of the atlas.
            int unit = source.width/16;
            if (source.height!=source.width || unit*16!=source.width)
                throw new InvalidDataException("Unexpected Yae atlas dimensions");
            var atlas = new Texture2D(3*unit,3*unit,TextureFormat.RGB24,true) {
                name="YaeToeAtlas", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            };
            atlas.SetPixels(source.GetPixels(9*unit,0,3*unit,3*unit));
            atlas.Apply();
            return atlas;
        }
        finally { Object.DestroyImmediate(source); }
    }

    static Mesh Extract(Mesh source,int side)
    {
        var v=source.vertices;
        var uv=source.uv;
        var n=source.normals;
        var yaw=Quaternion.AngleAxis(-6.589f,Vector3.up);
        Vector3 Orient(Vector3 p) => yaw * new Vector3(side*p.x,p.y,p.z);
        bool Selected(int i)
        {
            if (side*v[i].x<=0 || v[i].y<.018f || v[i].y>.047f || v[i].z<.024f) return false;
            var t=uv[i];
            return (t.x>.646f && t.x<.741f && t.y>.008f && t.y<.042f) ||
                   (t.x>.575f && t.x<.601f && t.y>.113f && t.y<.176f);
        }

        // Match coincident UV seams for the boundary walk only. Keep the
        // original indices, normals and separate nail charts in the mesh.
        var seam=new Dictionary<Vector3Int,int>();
        var edges=new HashSet<(int,int)>();
        int Representative(int i)
        {
            var key=Vector3Int.RoundToInt(v[i]*50000);
            if (!seam.TryGetValue(key,out int j)) seam[key]=j=i;
            return j;
        }
        void Edge(int a,int b)
        {
            a=Representative(a);
            b=Representative(b);
            if (!edges.Remove((b,a)) && !edges.Add((a,b)))
                throw new InvalidDataException("Non-manifold toe seam");
        }
        var faces=new List<int>();
        var triangles=source.GetTriangles(1);
        for (int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if (!(Selected(a) && Selected(b) && Selected(c))) continue;
            if (side<0) (b,c)=(c,b);
            faces.Add(a); faces.Add(b); faces.Add(c);
            Edge(a,b); Edge(b,c); Edge(c,a);
        }
        var ids=faces.Distinct().ToArray();
        if (faces.Count!=337*3 || ids.Length!=253 || ids.Count(i=>uv[i].y>.1f)!=50 || edges.Count!=25)
            throw new InvalidDataException("Yae forefoot geometry changed. Check the Body UV islands and sandal rim.");

        // First 25 entries follow the sandal opening from the inner arch.
        var next=edges.ToDictionary(e=>e.Item1,e=>e.Item2);
        int first=next.Keys.OrderBy(i=>v[i].z).First(), current=first;
        var rim=new List<int>();
        do { rim.Add(current); current=next[current]; } while(current!=first);
        if (rim.Count!=25 || v[rim[20]].y>.034f || v[rim[14]].x*side<.06f)
            throw new InvalidDataException("Unexpected Yae sandal opening");
        var order=rim.Concat(ids.Except(rim)).ToArray();
        var map=order.Select((id,index)=>(id,index)).ToDictionary(p=>p.id,p=>p.index);
        var pivot=new Vector3(side*.042f,ids.Min(i=>v[i].y),.073f);
        var mesh=new Mesh {
            name=side>0 ? "YaeForefootL" : "YaeForefootR",
            vertices=order.Select(i=>Orient(v[i]-pivot)*1100 + Vector3.forward*125).ToArray(),
            normals=order.Select(i=>Orient(n[i])).ToArray(),
            uv=order.Select(i=>uv[i]).ToArray(),
            triangles=faces.Select(i=>map[i]).ToArray()
        };
        RoundTips(mesh);
        return mesh;
    }

    // Interpolate the authored tangent planes once, only beyond the sandal
    // opening. Keep all original vertices, including both sides of UV seams.
    static void RoundTips(Mesh mesh)
    {
        var positions=mesh.vertices.ToList();
        var normals=mesh.normals.ToList();
        var uv=mesh.uv.ToList();
        var input=mesh.triangles;
        var faces=new List<int>();
        var midpoints=new Dictionary<(int,int),int>();
        int Midpoint(int a,int b)
        {
            if (a>b) (a,b)=(b,a);
            if (midpoints.TryGetValue((a,b),out int id)) return id;
            var delta=positions[b]-positions[a];
            var offset=(Vector3.Project(delta,normals[b])-Vector3.Project(delta,normals[a]))*.125f;
            var p=(positions[a]+positions[b])*.5f+offset;
            p.y=Mathf.Max(0,p.y);
            id=positions.Count;
            positions.Add(p);
            normals.Add((normals[a]+normals[b]).normalized);
            uv.Add((uv[a]+uv[b])*.5f);
            midpoints.Add((a,b),id);
            return id;
        }
        void Triangle(int a,int b,int c)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
        }
        const float tip=138;
        for(int i=0;i<input.Length;i+=3)
        {
            int a=input[i],b=input[i+1],c=input[i+2];
            bool A=positions[a].z>tip,B=positions[b].z>tip,C=positions[c].z>tip;
            if(!A && !B && !C) { Triangle(a,b,c); continue; }
            // Split an edge if either endpoint lies in the tip region.
            // With only one tip vertex, leave the opposite edge intact.
            if(!A && !C) (a,b,c)=(b,c,a);
            else if(!A && !B) (a,b,c)=(c,a,b);
            int ab=Midpoint(a,b),ca=Midpoint(c,a);
            Triangle(a,ab,ca);
            if(positions[b].z<=tip && positions[c].z<=tip)
            {
                Triangle(ab,b,c); Triangle(ab,c,ca);
                continue;
            }
            int bc=Midpoint(b,c);
            Triangle(b,bc,ab); Triangle(c,ca,bc); Triangle(ab,bc,ca);
        }
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(faces,0);
    }
}
