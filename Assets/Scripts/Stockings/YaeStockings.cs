using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The skin remains intact under an independently skinned closed-toe stocking.
// TEXCOORD2 contains the same radial material coordinates used by the wardrobe.
internal sealed class YaeStockings : IDisposable
{
    internal const float Toe=.001f;
    internal const float ToePocket=.032f;
    readonly StockingSurface surface;
    readonly Transform root;
    readonly List<Vector4> chart=new List<Vector4>();
    readonly int[] first=new int[2];
    BarefootMesh builder=new BarefootMesh();
    int courses;
    Vector2 clearance;
    Wardrobe wardrobe;
    StockingPatch patch;
    StockingSurface.Part cloth;
    internal StockingSurface Fabric { get; private set; }
    SkinnedMeshRenderer renderer;
    Material material;
    Vector4 grip;
    bool worn=true;

    internal readonly YaeFoldedStockings Folded;
    readonly YaeHover rigFit;

    internal YaeStockings(StockingSurface surface,Transform root,YaeSandals sandals,YaeHover rigFit)
    {
        this.rigFit=rigFit;
        Folded=new YaeFoldedStockings(sandals,surface.body.renderer.gameObject.layer);
        this.surface=surface;
        this.root=root;
        surface.body.compactCuff=true;
    }

    // Keqing's original thigh material reaches the hip. Keep the cuff
    // behind the costume without rescaling the stitch spacing at the join.
    internal float FullTop => rigFit.Costume=="keQing2" ? .914f : .832f;
    internal float UpperLimit => FullTop+.012f;

    internal float ShoeTop(float side) => rigFit.Costume=="Furina" ? .234f :
        rigFit.Costume=="keQing2" ? .138f : rigFit.Costume=="Raiden" ? .166f :
        side<0 ? .217f : .18f;
    internal float Limit(float side) => Mathf.Lerp(ShoeTop(side), Toe, side<0 ? clearance.x : clearance.y);
    internal bool Unshod(float side) => (side<0 ? clearance.x : clearance.y)>=1;
    internal bool IsCloth(StockingSurface.Part part) => cloth!=null && part==cloth;
    internal void Bind(Wardrobe wardrobe,StockingPatch patch)
    {
        this.wardrobe=wardrobe;
        this.patch=patch;
        patch.ApplyBody();
    }

    internal void Build(int side,List<Transform> rig,int bone,List<int> rim,float floor,float turn,int seam)
    {
        var edge=surface.body.weights[rim[0]];
        joins[side<0 ? 0 : 1]=(edge.boneIndex0,edge.boneIndex1,seam);
        first[side<0 ? 0 : 1]=chart.Count;
        var leg=new YaeLegMesh();
        leg.Build(builder,root,rig,rigFit,bone,rim,surface,floor,turn,side,chart,seam);
        courses=leg.Courses;
    }

    // Fit once in bind space. Both meshes already share the same toe joints.
    // A rounded support under each stitch follows the exposed toe surfaces
    // while bridging the narrow gaps that a taut sheet cannot enter.
    void FitToePocket(Mesh mesh,Vector3[] p,Vector3[] normal,Vector3[] skin)
    {
        const float start=.028f, end=.015f;
        const float cell=.007f, radius=.0034f, slack=.0026f, clearance=.00044f;
        var pocket=new List<int>();
        for(int i=0;i<p.Length;i++)
            if(chart[i].y<start) pocket.Add(i);
        var bounds=new Bounds(p[pocket[0]],Vector3.zero);
        foreach(int i in pocket) bounds.Encapsulate(p[i]);
        bounds.Expand(2*cell);
        var grid=new Dictionary<Vector3Int,List<Vector3>>();
        foreach(var v in skin)
        {
            if(!bounds.Contains(v)) continue;
            var key=Vector3Int.FloorToInt(v/cell);
            if(!grid.TryGetValue(key,out var bin)) grid.Add(key,bin=new List<Vector3>());
            bin.Add(v);
        }

        // The tangential penalty is the height of a paraboloid of radius
        // 'radius' at its apex. A larger radius spans a wider web.
        float Support(Vector3 point,Vector3 n)
        {
            var key=Vector3Int.FloorToInt(point/cell);
            float support=-cell;
            for(int x=-1;x<=1;x++)
            for(int y=-1;y<=1;y++)
            for(int z=-1;z<=1;z++)
            {
                if(!grid.TryGetValue(key+new Vector3Int(x,y,z),out var bin)) continue;
                foreach(var v in bin)
                {
                    var d=v-point;
                    if(d.sqrMagnitude>cell*cell) continue;
                    float height=Vector3.Dot(d,n);
                    float lateralSq=d.sqrMagnitude-height*height;
                    support=Mathf.Max(support,height-lateralSq/(2*radius));
                }
            }
            return support;
        }

        var offset=new Vector3[p.Length];
        var limit=new float[p.Length];
        foreach(int i in pocket)
        {
            float fit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,chart[i].y));
            limit[i]=fit*(Support(p[i],normal[i])+clearance);
            offset[i]=normal[i]*Mathf.Max(-slack,limit[i]);
        }

        // Relax displacement along the mesh, preserving each contact as a
        // lower bound. This also smooths across the curved closing seam.
        var triangles=mesh.triangles;
        var links=new List<(int from,int to)>(pocket.Count*6);
        var count=new int[p.Length];
        for(int j=0;j<triangles.Length;j++)
        {
            int i=triangles[j];
            if(chart[i].y>=start) continue;
            // The toe pocket is closed. Each incident edge goes out once.
            links.Add((i,triangles[j%3==2 ? j-2 : j+1]));
            count[i]++;
        }
        var sum=new Vector3[p.Length];
        for(int pass=0;pass<7;pass++)
        {
            foreach(var (i,j) in links) sum[i]+=offset[j];
            foreach(int i in pocket)
            {
                var v=Vector3.Lerp(offset[i],sum[i]/count[i],.76f);
                offset[i]=v+normal[i]*Mathf.Max(0,limit[i]-Vector3.Dot(v,normal[i]));
                sum[i]=Vector3.zero;
            }
        }

        // A larger air gap scatters light across neighbouring toes. Store
        // excess clearance in millimetres, filtered over the adjacent stitches.
        var colors=mesh.colors32;
        float Gap(int i) => Mathf.Clamp01((Vector3.Dot(offset[i],normal[i])-limit[i])*1000);
        var adjacentGap=new float[p.Length];
        foreach(var (i,j) in links) adjacentGap[i]+=Gap(j);
        foreach(int i in pocket)
        {
            float gap=Mathf.Lerp(Gap(i),adjacentGap[i]/count[i],.56f);
            colors[i].r=(byte)Mathf.RoundToInt(255*gap);
            p[i]+=offset[i];
        }
        mesh.colors32=colors;
    }

    // The upper leg is drawn by the body material. Include its triangles only
    // in the cloth solver, welding the common row to the closed stocking.
    // A body hit still uses the original pick tree and maps to the same face.
    readonly Dictionary<int,int> upperFaces=new Dictionary<int,int>();
    readonly (int thigh,int pelvis,int seam)[] joins=new (int,int,int)[2];

    internal void JoinThigh(ref int[] indices,ref Vector3[] vertices,ref Vector3[] normals,
        ref BoneWeight[] weights,Matrix4x4[] poses)
    {
        var body=surface.body;
        var coord=surface.upperChart;
        var nodes=new Dictionary<Vector4,int>();
        for(int i=0;i<chart.Count;i++)
            if(chart[i].y==YaeLegMesh.Hem) nodes[chart[i]]=i;
        int firstUpper=chart.Count;
        var source=new List<int>();
        var faces=new List<int>();
        int Vertex(int v)
        {
            var p=coord[v];
            if(nodes.TryGetValue(p,out int i)) return i;
            nodes.Add(p,chart.Count);
            source.Add(v);
            chart.Add(p);
            return chart.Count-1;
        }

        var ids=body.triangles;
        for(int t=0;t<ids.Length;t+=3)
        {
            if(body.hiddenTriangles[t/3]) continue;
            int a=ids[t], b=ids[t+1], c=ids[t+2];
            var p=coord[a]; var q=coord[b]; var r=coord[c];
            if(Mathf.Abs(p.w)!=1 || p.w!=q.w || p.w!=r.w ||
               Mathf.Min(p.y,Mathf.Min(q.y,r.y))<YaeLegMesh.Hem ||
               Mathf.Max(p.y,Mathf.Max(q.y,r.y))>UpperLimit) continue;
            if(!surface.IsCloth((surface.uv[a]+surface.uv[b]+surface.uv[c])/3,(p.y+q.y+r.y)/3)) continue;
            int x=Vertex(a), y=Vertex(b), z=Vertex(c);
            if(x==y || y==z || x==z) continue;
            upperFaces.Add(t,indices.Length+faces.Count);
            faces.Add(x); faces.Add(y); faces.Add(z);
        }
        if(faces.Count==0) throw new InvalidOperationException("No thigh fabric on "+rigFit.Costume);
        int start=indices.Length;
        Array.Resize(ref indices,start+faces.Count);
        faces.CopyTo(indices,start);
        Array.Resize(ref vertices,chart.Count);
        Array.Resize(ref normals,chart.Count);
        Array.Resize(ref weights,chart.Count);
        for(int side=0;side<2;side++)
        {
            // Use the same thigh frame and secondary pelvis binding as YaeLegMesh.
            var (thigh,pelvis,seam)=joins[side];
            var toRoot=poses[thigh].inverse*body.poses[thigh];
            for(int k=0;k<source.Count;k++)
            {
                int i=firstUpper+k, v=source[k];
                if((chart[i].w<0 ? 0 : 1)!=side) continue;
                var w=body.weights[v];
                if(w.boneIndex0==pelvis) w.boneIndex0=seam;
                if(w.boneIndex1==pelvis) w.boneIndex1=seam;
                vertices[i]=toRoot.MultiplyPoint3x4(body.BindPosition(v));
                normals[i]=toRoot.MultiplyVector(body.BindNormal(v)).normalized;
                weights[i]=w;
            }
        }
    }

    // Across the fixed edge the fabric can slide down, but a lateral tug
    // should lose its leverage before it reaches the hip or the leg ribbon.
    internal float PullFreedom(float height)
    {
        float freedom=Mathf.SmoothStep(0,1,(FullTop-height)/.036f);
        if(rigFit.Costume=="Furina")
        {
            float distance=Mathf.Abs(height-.774f)-.010f;
            freedom*=Mathf.SmoothStep(0,1,distance/.022f);
        }
        return freedom;
    }

    internal void MapUpperHit(ref StockingSurface.Hit hit)
    {
        if(!upperFaces.TryGetValue(hit.triangle,out int t)) return;
        hit.triangle=t;
        hit.part=cloth;
    }

    internal void Attach(SkinnedMeshRenderer skin)
    {
        var go=new GameObject("Fitted stockings") { layer=skin.gameObject.layer };
        go.transform.SetParent(root,false);
        var bones=skin.bones;
        var mesh=builder.Build(root,bones);
        builder=null;
        mesh.name=go.name;
        mesh.bindposes=skin.sharedMesh.bindposes;
        if(mesh.vertexCount!=chart.Count) throw new InvalidOperationException("Stocking chart is incomplete");
        mesh.SetUVs(2,chart);
        var p=mesh.vertices;
        var normal=mesh.normals;
        var uv=mesh.uv;
        int thigh=Array.FindIndex(surface.bind,v=>v.w!=0 && v.y>.51f && v.y<.60f);
        for(int i=0;i<p.Length;i++)
        {
            // Give the fabric a small clearance. Both layers use identical
            // weights from the hip to the instep, including the bent toe joint.
            float h=chart[i].y;
            float air=Mathf.Lerp(.00042f,.00072f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.072f,.145f,h)));
            p[i]+=normal[i]*(air*Mathf.Clamp01((YaeLegMesh.Hem-h)/.012f));
            uv[i]=surface.uv[thigh];
        }
        FitToePocket(mesh,p,normal,skin.sharedMesh.vertices);
        mesh.vertices=p;
        mesh.uv=uv;
        mesh.RecalculateNormals();
        var fittedNormals=mesh.normals;
        // Refitting the toe pocket must not overwrite the thigh's shading.
        for(int i=0;i<p.Length;i++)
            if(chart[i].y>.60f) fittedNormals[i]=normal[i];
        mesh.normals=fittedNormals;
        mesh.RecalculateBounds();
        renderer=go.AddComponent<SkinnedMeshRenderer>();
        renderer.enabled=false;
        renderer.quality=skin.quality;
        renderer.rootBone=root;
        renderer.bones=bones;
        renderer.sharedMesh=mesh;
        renderer.localBounds=skin.localBounds;
        material=new Material(surface.body.renderer.sharedMaterials[surface.materialIndex]);
        // Draw over the foot while retaining depth writes for the outline
        // and for the moving cuff. All other courses stay fully opaque.
        material.renderQueue=skin.sharedMaterial.renderQueue+1;
        material.SetFloat("_CullMode",(float)CullMode.Back);
        material.SetFloat("_FabricSource",(float)BlendMode.One);
        material.SetFloat("_FabricBlend",(float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_FittedHose",1);
        material.SetFloat("_OutlineType",1);
        material.SetColor("_OutlineColor2",material.GetColor("_OutlineColor3"));
        renderer.sharedMaterial=material;
        cloth=surface.AddFeet(root,renderer,this);
        Fabric=new StockingSurface(surface,cloth,chart.ToArray());
    }

    // The whole stocking stays on the same rig. A returning shoe gently
    // advances a partially rolled cuff rather than cutting away the fabric.
    internal void SetClearance(Vector2 value)
    {
        if(clearance.Equals(value)) return;
        clearance=value;
        wardrobe.StopAtShoe();
        if(worn) patch.SetHemState(wardrobe.HemOffsets,grip);
    }

    void Refresh()
    {
        if(renderer && wardrobe!=null)
            renderer.enabled=worn && (wardrobe.HemHeight(-1)>0 || wardrobe.HemHeight(1)>0);
    }

    internal void Apply(MaterialPropertyBlock state)
    {
        worn=state!=null;
        if(!renderer) return;
        if(worn) grip=state.GetVector("_HoseHemGrip");
        Folded.Apply(worn ? wardrobe : null,state);
        renderer.SetPropertyBlock(state);
        Refresh();
    }

    internal Vector4 Chart(int triangle,Vector3 bary)
    {
        var ids=cloth.triangles;
        return chart[ids[triangle]]*bary.x + chart[ids[triangle+1]]*bary.y + chart[ids[triangle+2]]*bary.z;
    }

    internal bool Covered(int triangle,Vector3 bary)
    {
        var p=Chart(triangle,bary);
        float hem=wardrobe.Current.LocalHem(p.w,StockingDamage.U(p),wardrobe.HemOffsets,grip);
        return hem>0 && p.y<=hem;
    }

    // Periodic in the knit's circumference. The folds travel with the
    // material instead of sliding around as the leg or camera moves.
    static float Wave(float phase) => Mathf.SmoothStep(0,1,2*Mathf.Abs(Mathf.Repeat(phase,1)-.5f));

    internal static float Drape(float u,float side,float top,float ring)
    {
        if(ring<=.18f || top-ring<=.016f) return 0;
        float slack=Mathf.SmoothStep(0,1,(ring-.18f)/.10f)*Mathf.SmoothStep(0,1,(top-ring-.016f)/.116f);
        return slack*(.009f*(Wave(u+.18f*side+.55f*ring)-.5f)
                     +.004f*(Wave(3*u-.25f*side+ring)-.5f));
    }

    // Match HoseSoftCuff in Stocking.hlsl. One fine lip and two tapered
    // folds share the slack. The pinch stretches out the cloth and sends
    // the creases diagonally towards its shoulders.
    internal static float Profile(float y,float u,float side,float hem,float gather,float arc,float tension)
    {
        float depth=hem-y;
        if(depth<=0 || depth>=.062f) return 0;
        float heel=1-Mathf.SmoothStep(0,1,(hem-.085f)/.12f);
        float load=arc*tension;
        float shoulder=4*load*(1-arc);
        float a=Wave(2*u+.17f*side+.76f*hem);
        float b=Wave(3*u-.11f*side-.61f*hem);
        float d=depth*(1+.46f*heel);
        float lip=(.00046f+.00064f*gather+.0014f*load)*HosieryStyle.HemBell(d-.005f,.0056f);
        float first=.010f+.012f*a+.005f*b+.010f*shoulder;
        float second=.026f+.015f*b-.004f*a+.009f*shoulder;
        float fold=(.00052f+.00138f*b+.0006f*shoulder)*HosieryStyle.HemBell(d-first,.008f+.003f*a)
                  +(.00112f-.00091f*a)*HosieryStyle.HemBell(d-second,.0085f);
        float tip=Mathf.SmoothStep(0,1,y/.026f);
        return tip*(1-.49f*heel)*Mathf.SmoothStep(0,1,depth/.004f)
            *(lip+gather*(1-.78f*load)*fold);
    }

    internal float Rise(int vertex)
    {
        var p=chart[vertex];
        float ring=wardrobe.HemHeight(p.w);
        if(ring<0 || Mathf.Abs(ring-p.y)>.083f+Mathf.Abs(grip.z)) return 0;
        float u=StockingDamage.U(p);
        float arc=HosieryStyle.HemArc(p.w,u,grip);
        float top=wardrobe.Current.Top;
        float hem=ring+Drape(u,p.w,top,ring)+grip.z*arc;
        float gather=Mathf.SmoothStep(0,1,(top-ring)/.24f);
        return Profile(p.y,u,p.w,hem,gather,arc,grip.w);
    }

    // Control vertices keep their indices through subdivision. Follow the
    // selected meridian in the posed mesh, including the turn under the heel.
    internal Vector3 Contact(float side,float u,float height) => Contact(side,u,height,out _);

    internal StockingSurface.Hit ToeGrip(float side)
    {
        var point=Contact(side,.5f,ToePocket,out var bind);
        return new StockingSurface.Hit {hit=true,hem=true,part=cloth,world=point,bind=bind};
    }

    Vector3 Contact(float side,float u,float height,out Vector4 bind)
    {
        const int n=YaeLegMesh.Sides;
        int column=(Mathf.RoundToInt((.25f+side*(u-.5f))*n)+n)%n;
        int a=first[side<0 ? 0 : 1]+column;
        for(int j=1;j<courses-1 && chart[a+n].y>height;j++) a+=n;
        cloth.BeginSample(false);
        cloth.Skin(a,false);
        cloth.Skin(a+n,false);
        float t=Mathf.Clamp((height-chart[a].y)/(chart[a+n].y-chart[a].y),-1.5f,1.5f);
        bind=Vector4.LerpUnclamped(chart[a],chart[a+n],t);
        return root.TransformPoint(Vector3.LerpUnclamped(cloth.positions[a],cloth.positions[a+n],t));
    }

    public void Dispose()
    {
        Folded.Dispose();
        if(!renderer) return;
        Object.Destroy(renderer.sharedMesh);
        Object.Destroy(material);
        Object.Destroy(renderer.gameObject);
    }
}
