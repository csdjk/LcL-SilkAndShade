using System.Collections.Generic;
using UnityEngine;

// Cross sections run down the ankle, around the heel, then along the instep.
// All profile dimensions are millimetres. X points toward the little toe.
internal sealed class BarefootMesh
{
    const int Sides = 36;
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<BoneWeight> weights = new List<BoneWeight>();
    readonly List<int> indices = new List<int>();
    Vector3 origin, lateral, forward;
    int side, joint;
    float scale;
    readonly List<Vector3> atlasUV = new List<Vector3>();

    internal int Vertex(Vector3 position, BoneWeight weight, float blush, float occlusion,
        float nail = 0, float ink = 1, Vector3 uv = default)
    {
        int i = points.Count;
        points.Add(position);
        weights.Add(weight);
        atlasUV.Add(uv);
        colors.Add(new Color(blush,occlusion,nail,ink));
        return i;
    }

    int Point(float x, float y, float z, float blush, float ao, float nail = 0, float ink = 1)
    {
        var p = origin + scale * (lateral*x + Vector3.up*y + forward*z);
        return Vertex(p,new BoneWeight { boneIndex0 = joint, weight0 = 1 },blush,ao,nail,ink);
    }

    void Face(int a,int b,int c) => Face(a,b,c,side);

    internal void Face(int a,int b,int c,int side)
    {
        indices.Add(a);
        indices.Add(side > 0 ? b : c);
        indices.Add(side > 0 ? c : b);
    }

    void Join(int start, int count)
    {
        for (int i=0;i<count;i++)
        {
            int a=start+i,b=start+(i+1)%count;
            Face(a-count,b-count,a);
            Face(a,b-count,b);
        }
    }

    // Reuse the actual cut edge and its skin weights. The ankle can have many
    // more vertices than the foot, especially on subdivided fabric meshes.
    void Cuff(List<int> edge, Vector3[] vertices, BoneWeight[] skin, int ring)
    {
        var bounds = new Bounds(vertices[edge[0]],Vector3.zero);
        foreach (int v in edge) bounds.Encapsulate(vertices[v]);
        float Angle(int v)
        {
            Vector3 d = vertices[v]-bounds.center;
            float a = Mathf.Atan2(Vector3.Dot(d,forward)*.75f,Vector3.Dot(d,lateral));
            return a < 0 ? a + Mathf.PI*2 : a;
        }
        edge.Sort((a,b)=>Angle(a).CompareTo(Angle(b)));
        int start = points.Count;
        foreach (int v in edge)
        {
            int id=Vertex(vertices[v],skin[v],.17f,.82f,0,0);
            var d=vertices[v]-bounds.center;
            SetEdgeNormal(id,Vector3.ProjectOnPlane(d,Vector3.up)-.46f*forward*Vector3.Dot(d,forward));
        }
        int top=0,bottom=0;
        while(top<edge.Count || bottom<Sides)
        {
            int a = start+top%edge.Count, b = ring+bottom%Sides;
            float next = (bottom+1)*2*Mathf.PI/Sides;
            float upper = Angle(edge[(top+1)%edge.Count]) + (top+1==edge.Count ? 2*Mathf.PI : 0);
            if (bottom==Sides || (top<edge.Count && upper<next))
            {
                top++;
                Face(a,start+top%edge.Count,b);
            }
            else
            {
                bottom++;
                Face(a,ring+bottom%Sides,b);
            }
        }
    }

    public void AddFoot(List<int> edge,Vector3[] vertices,BoneWeight[] skin,int bone,
        Vector3 ankle,float floor,float size,float turn,Mesh forefoot)
    {
        joint=bone;
        side=ankle.x>0 ? 1 : -1;
        scale=.001f*size;
        var cuff=new Bounds(vertices[edge[0]],Vector3.zero);
        foreach(int v in edge) cuff.Encapsulate(vertices[v]);
        // A high-heel rig can place the foot joint well behind the shin.
        // Limit that offset so it cannot pull a kink into the ankle.
        var axis=Vector3.MoveTowards(cuff.center,new Vector3(ankle.x,cuff.center.y,ankle.z),4*scale);
        origin=new Vector3(axis.x,floor,axis.z);
        var rotation=Quaternion.AngleAxis(turn*side,Vector3.up);
        lateral=rotation*Vector3.right*side;
        forward=rotation*Vector3.forward;
        int first=points.Count;
        void Section(float width,float backY,float backZ,float frontY,float frontZ,
                     float shift=0,float arch=0,float slope=0,float contact=0)
        {
            int start=points.Count;
            for(int i=0;i<Sides;i++)
            {
                float a=i*2*Mathf.PI/Sides, x=Mathf.Cos(a), s=Mathf.Sin(a);
                float t=.5f+.5f*s;
                float y=Mathf.Lerp(backY,frontY,t)+arch*(1-x)*(1-t)*.5f-slope*x*t;
                float z=Mathf.Lerp(backZ,frontZ,t);
                // The lateral malleolus sits a little lower than the medial one.
                float ankleY=Mathf.SmoothStep(0,1,1-Mathf.Abs(y-(63-6*x))/18);
                float relief=2.1f*ankleY*Mathf.Pow(Mathf.Abs(x),6);
                // Keep the instep high on the inner side, with a flatter outer edge.
                float instep=Mathf.SmoothStep(0,1,1-Mathf.Abs(z-74)/54);
                y+=instep*s*Mathf.Max(0,s)*(1-x)*2.4f;
                float sole=1-Mathf.SmoothStep(0,1,y/17);
                float heel=Mathf.Clamp01(-z/32);
                float blush=.075f+.47f*sole+.26f*heel+.29f*ankleY*x*x;
                Point(shift+(width+relief)*x,y,z,blush,1-.19f*sole-.09f*contact);
            }
            if (start!=first) Join(start,Sides);
        }

        // Match the posed leg in the foot's own frame. Carry the shin into
        // the narrow section above the malleoli, then widen into the heel.
        var center=origin;
        float rise=(cuff.center.y-floor)/scale;
        var rimBounds=new Bounds(Vector3.zero,Vector3.zero);
        foreach (int id in edge)
        {
            var d=(vertices[id]-cuff.center)/scale;
            rimBounds.Encapsulate(new Vector3(Vector3.Dot(d,lateral),0,Vector3.Dot(d,forward)));
        }
        float widthAtCuff=rimBounds.extents.x;
        float depthAtCuff=rimBounds.extents.z;
        var shin=new Vector3(cuff.center.x,floor,cuff.center.z)
            + scale*(rimBounds.center.x*lateral+rimBounds.center.z*forward);
        float neck=Mathf.Min(101,rise-13);
        int steps=Mathf.Max(2,Mathf.CeilToInt((rise-neck)/11));
        for(int i=steps;i>0;i--)
        {
            float t=(float)i/steps;
            float y=Mathf.Lerp(neck,rise-4,t);
            float blend=t*t*(2-t);
            origin=Vector3.Lerp(center,shin,t);
            float width=Mathf.Lerp(19.4f,widthAtCuff,blend);
            float depth=Mathf.Lerp(26.8f,depthAtCuff,blend);
            Section(width,y,-depth,y,depth,contact:i==steps ? 1 : 0);
        }
        origin=center;
        Section(19.4f,neck,-26.8f,neck,26.8f);
        Section(19.7f,90,-27,90,27.8f);
        Section(20.5f,80,-28,80,31);
        Section(21.3f,72,-29,73,36);
        Section(22.1f,64,-31,68,42);
        Section(23,56,-34,64,49);
        Section(23.6f,47,-37,60,56);
        Section(23.7f,37,-39,56.5f,63);
        Section(23.6f,27,-39,53,70);
        Section(23.4f,17,-36,50,77);
        Section(23,8,-30,47.5f,83);
        Section(22.6f,2,-22,45.5f,87);
        Section(22.2f,0,-12,44,90);
        Section(22,.3f,1,43,92,.8f,2,.8f);
        Section(22.4f,1.7f,15,42,95,1.7f,6,1.3f);
        Section(23,3,27,40.5f,99,2.3f,11,2);
        Section(24.5f,4,37,39,102,2.2f,14,2.4f);
        Section(26.1f,3.5f,47,37.5f,105,1.6f,12,2.5f);
        Section(27.8f,2,56,36,108,1,7,2.7f);
        int last=points.Count-Sides;
        // Use the regular instep tangents at the join. The long triangles
        // fanning out to the sparse original rim would bias area normals.
        for (int i=0;i<Sides;i++)
        {
            var across=points[last+(i+1)%Sides]-points[last+(i+Sides-1)%Sides];
            var along=points[last+i]-points[last+i-Sides];
            SetEdgeNormal(last+i,Vector3.Cross(across,along)*side);
        }
        Forefoot(last,forefoot);
        Cuff(edge,vertices,skin,first);
    }

    void Forefoot(int last,Mesh source)
    {
        var v=source.vertices;
        var uv=source.uv;
        var normals=source.normals;
        var faces=source.triangles;
        int start=points.Count;
        for (int i=0;i<v.Length;i++)
        {
            // Fit the entire original forefoot as one piece, including the
            // split UV vertices around the nails. Keep the ground plane fixed.
            var p=v[i]*.94f+Vector3.forward*6;
            float sole=1-Mathf.SmoothStep(0,1,p.y/15);
            float tip=Mathf.SmoothStep(0,1,(p.z-114)/38);
            var n=normals[i];
            float crease=tip*Mathf.Abs(n.x)*(1-Mathf.SmoothStep(0,1,Mathf.Abs(p.x)/30));
            int id=Point(p.x,p.y,p.z,.10f+.4f*sole+.32f*tip+.17f*crease,
                         1-.18f*sole-.16f*crease,uv[i].y>.1f ? 1 : 0,1-.85f*tip);
            // Fade the diffuse at the opening. Recalculate only the rim's
            // shading so both the new skin and the authored toes share it.
            atlasUV[id]=new Vector3(uv[i].x,uv[i].y,i<25 ? 0 : 1);
            if (i<15 || i==20) continue;
            if (i<25)
            {
                // Soften the old sandal contact line on the top of the foot.
                var crown=new Vector3(p.x/34,Mathf.Max(.1f,(p.y-13)/15),.26f);
                n=Vector3.Lerp(n,crown.normalized,.65f).normalized;
            }
            SetEdgeNormal(id,lateral*n.x+Vector3.up*n.y+forward*n.z);
        }
        for (int i=0;i<faces.Length;i+=3)
            Face(start+faces[i],start+faces[i+1],start+faces[i+2]);

        // Close the sole under the ball, then the small notch where the
        // original sandal strap passed between the first two toes.
        int pad=Point(2,.05f,108,.52f,.78f);
        int arch=Point(4,2.5f,73,.46f,.82f);
        for (int i=0;i<14;i++) Face(start+i+1,start+i,pad);
        Face(pad,start,arch);
        Face(start+14,pad,arch);
        Face(start+19,start+21,start+20);

        // Match landmarks on the irregular opening to the instep section.
        // Each arc fans out from its nearest landmark, sharing both ends.
        int[] rim={15,16,17,18,19,21,22,23,24,0,arch-start,14};
        int[] arcs={0,3,6,9,11,13,15,16,19,23,27,32,36};
        for (int k=0;k<rim.Length;k++)
        {
            int a=start+rim[k], b=start+rim[(k+1)%rim.Length];
            int middle=(arcs[k]+arcs[k+1])/2;
            for (int i=arcs[k];i<arcs[k+1];i++)
                Face(last+i,last+(i+1)%Sides,i<middle ? a : b);
            Face(a,last+middle,b);
        }
    }

    readonly List<(int index, Vector3 normal,float weight)> edgeNormals = new List<(int,Vector3,float)>();
    internal void SetEdgeNormal(int index,Vector3 normal,float weight=1) => edgeNormals.Add((index,normal.normalized,weight));

    // A single transform may need different bind spaces at two garment edges.
    readonly List<(int index,Matrix4x4 pose)> bindings=new List<(int,Matrix4x4)>();
    internal int AddBinding(List<Transform> rig,Transform bone,Matrix4x4 pose)
    {
        int index=rig.Count;
        bindings.Add((index,pose));
        rig.Add(bone);
        return index;
    }

    public Mesh Build(Transform root, Transform[] bones)
    {
        var poses = new Matrix4x4[bones.Length];
        for (int i=0;i<bones.Length;i++)
            if (bones[i]) poses[i]=bones[i].worldToLocalMatrix*root.localToWorldMatrix;
        foreach(var binding in bindings) poses[binding.index]=binding.pose;
        var mesh=new Mesh { name="Bare feet" };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetUVs(0,atlasUV);
        mesh.SetTriangles(indices,0);
        mesh.bindposes=poses;
        mesh.boneWeights=weights.ToArray();
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        foreach(var edge in edgeNormals)
            normals[edge.index]=edge.weight==1 ? edge.normal : Vector3.Lerp(normals[edge.index],edge.normal,edge.weight).normalized;
        mesh.normals=normals;
        return mesh;
    }
}
