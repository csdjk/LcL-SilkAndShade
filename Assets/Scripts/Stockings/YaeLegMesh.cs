using System;
using System.Collections.Generic;
using UnityEngine;

// One open boundary under the shorts. The knee, ankle, instep and all five
// toe webs share vertices. Coordinates in the modelling frame are millimetres,
// with +X towards the little toe and +Z towards the tips.
internal sealed partial class YaeLegMesh
{
    internal const float Hem=.750f;
    internal const int Sides=24;
    readonly List<Vector3> points=new List<Vector3>();
    List<(int a,int b,int c,int d)> quads=new List<(int,int,int,int)>();
    List<int> top=new List<int>();
    int last;
    readonly int[] toeFaces=new int[6];

    int Point(Vector3 p)
    {
        points.Add(p);
        return points.Count-1;
    }

    void Strip(int[] from,int[] to)
    {
        for(int i=0;i<from.Length;i++)
        {
            int j=(i+1)%from.Length;
            quads.Add((from[i],to[i],to[j],from[j]));
        }
    }

    // Unlike a stack of horizontal ankle rings these sections turn through
    // the heel. Their two ends trace the Achilles/sole and the shin/instep.
    void Ring(Vector3 center,float width,float backY,float backZ,float frontY,float frontZ,
        float arch=0,float slope=0)
    {
        int start=points.Count;
        for(int i=0;i<Sides;i++)
        {
            float angle=i*(2*Mathf.PI/Sides);
            float x=-Mathf.Cos(angle), s=Mathf.Sin(angle), t=.5f+.5f*s;
            float z=Mathf.Lerp(backZ,frontZ,t);
            float y=Mathf.Lerp(backY,frontY,t)+arch*(1-x)*(1-t)*.5f-slope*x*t;
            Point(center+new Vector3(width*x,y,z));
        }
        if(start==0) for(int i=0;i<Sides;i++) top.Add(i);
        else Join(start);
        last=start;
    }

    void Join(int start)
    {
        for(int i=0;i<Sides;i++)
        {
            int j=(i+1)%Sides;
            quads.Add((last+i,start+i,start+j,last+j));
        }
    }

    void Leg(Vector3 hip,Vector3 knee,Vector3 slope,float width,float upper)
    {
        // Keep the knee over the original hinge. Follow the inner thigh
        // concavity, patella and the higher, slightly offset outer calf.
        void Thigh(float t,float rx,float rz,float outwards,float forward)
        {
            var p=Vector3.Lerp(knee,hip,t);
            p-=slope*(p.y-60);
            float scale=Mathf.Lerp(width,upper,t);
            Ring(p+new Vector3(outwards,0,forward),rx*scale,0,-rz*scale,0,rz*scale);
        }
        Thigh(.88f,72,77,1,1);
        Thigh(.70f,66,72,2,3);
        Thigh(.46f,56,62,1,3);
        Thigh(.26f,48,54,-2,4);
        Thigh(.13f,43,49,-4,4);
        Thigh(.06f,42,48,-5,4);
        Thigh(0,41,48,-5,3);

        void Shin(float t,float rx,float rz,float outwards,float forward)
        {
            var p=Vector3.up*Mathf.Lerp(60,knee.y,t);
            float scale=Mathf.Lerp(1,width,Ramp(.1f,.38f,t));
            Ring(p+new Vector3(outwards,0,forward),rx*scale,0,-rz*scale,0,rz*scale);
        }
        Shin(.95f,40,46,-4,1);
        Shin(.88f,39,45,-1,-4);
        Shin(.79f,41,48,3,-9);
        Shin(.70f,43,50,5,-12);
        Shin(.61f,42,49,5,-12);
        Shin(.50f,38,44,4,-10);
        Shin(.38f,32,38,2,-6);
        Shin(.25f,25,32,0,-3);
        Shin(.16f,21,28,-1,-1);
        Shin(.10f,19,26,-.5f,0);
    }

    void Foot(bool stocking)
    {
        void Section(float rx,float by,float bz,float fy,float fz,float shift=0,float arch=0,float slope=0)
            => Ring(Vector3.right*shift,rx,by,bz,fy,fz,arch,slope);

        Section(18.6f,91,-25.6f,91,26);
        Section(18.9f,79,-27,79,28.2f);
        Section(19.6f,68,-29.3f,69,32.6f);
        Section(20.3f,58,-31.2f,61.5f,37.6f);
        Section(20.9f,49,-32,55.4f,42.8f);
        Section(21.3f,39,-32,50.6f,47.7f);
        Section(21.6f,27,-31.5f,46.5f,52.3f);
        Section(21.8f,16,-30,42.9f,56.6f);
        Section(21.9f,7,-27,39.6f,60.7f);
        Section(22,1,-19,36.6f,64.5f,.2f);
        Section(22.1f,0,-8,33.9f,68.1f,.55f,.6f,.4f);
        Section(22.2f,0,4,31.6f,71.5f,1,1.8f,.9f);
        Section(22.5f,1,16,29.5f,74.6f,1.5f,3.6f,1.6f);
        Section(23,2,30,27.7f,77.5f,1.8f,5.3f,2);
        Section(24.1f,2,43,26.1f,80.3f,1.7f,5.6f,2.3f);
        Section(25.5f,1,56,24.7f,83.1f,1.35f,4.5f,2.4f);
        Section(27,.3f,68,23.5f,85.9f,.8f,2.5f,2.4f);
        Section(28.4f,0,78,22.3f,89,0,.4f,2.2f);
        HeelCourses();
        if(stocking) ToePocket();
        else
        {
            Toes();
            // The toe topology diverges below the last heel course. Rain
            // fades before this point, so keep a valid radial coordinate.
            var end=knit[knit.Count-1];
            end.y=0;
            while(knit.Count<points.Count) knit.Add(end);
        }
    }

    // The division lines are shared by neighbouring toes. Each toe starts
    // on eight edges of the same forefoot, including its two webs.
    static readonly float[] Edges={-28.5f,-13.5f,-1.7f,9.25f,19.4f,28.5f};
    static readonly float[] Roots={96.5f,103.5f,102,98.7f,94.4f,89.5f};
    // Dorsal profile, alternating shared edges and toe centres. The first
    // metatarsal sits higher so the second doesn't break its inner silhouette.
    static readonly float[] RootHeights={16.4f,18.8f,17.8f,17.4f,16.7f,16.8f,15.5f,15.6f,13.4f,13.3f,11.4f};
    static readonly float[] Tips={121,118.4f,114,108.5f,102};
    static readonly float[] Thickness={15.7f,13.5f,12.25f,11,9.8f};
    static float ToeBase(int toe) => 1.6f+.15f*toe;
    static bool FacesWeb(int toe,float lateral) => lateral<0 ? toe>0 : toe<4;

    void Toes()
    {
        int start=points.Count;
        for(int i=0;i<Sides;i++)
        {
            int k=Math.Min(i,Sides-i);
            int j=Mathf.Clamp(k-1,0,10);
            int l=j/2,r=(j+1)/2;
            float x=(Edges[l]+Edges[r])*.5f;
            float z=(Roots[l]+Roots[r])*.5f;
            float y=k==0 || k==12 ? 9 : i<12 ? RootHeights[j] : 1.6f+.0015f*x*x;
            if(k==1 || k==11)
            {
                x*=.965f;
                y=Mathf.Lerp(9,y,.72f);
            }
            Point(new Vector3(x,y,z));
        }
        Join(start);
        int prev=start;
        for(int toe=0;toe<5;toe++)
        {
            toeFaces[toe]=quads.Count;
            int a=start+1+toe*2,b=start+Sides-1-toe*2;
            int next=toe==4 ? start+12 : Point((points[a+2]+points[b-2])*.5f+Vector3.forward*.85f);
            int[] loop={prev,a,a+1,a+2,next,b-2,b-1,b};
            prev=next;
            float x=(Edges[toe]+Edges[toe+1])*.5f;
            float rx=(Edges[toe+1]-Edges[toe])*.52f;

            // Follow the slanted web at each root. Shape the pad and the
            // nail side separately so the tip rounds off without curling up.
            void Digit(float t,float width,float pad,float crown,float webInset=0)
            {
                var ring=new int[8];
                for(int i=0;i<8;i++)
                {
                    float angle=i*(Mathf.PI/4);
                    float lateral=-Mathf.Cos(angle);
                    float z=Mathf.Lerp(Roots[toe],Roots[toe+1],.5f+.5f*lateral);
                    float radius=rx*(FacesWeb(toe,lateral) ? width-webInset : width);
                    float px=x+t*ToeDrift(toe)+radius*lateral;
                    float py=ToeBase(toe)+Thickness[toe]*Mathf.Lerp(pad,crown,.5f+.5f*Mathf.Sin(angle));
                    ring[i]=Point(new Vector3(px,py,Mathf.Lerp(z,Tips[toe],t)));
                }
                Strip(loop,ring);
                loop=ring;
            }
            // Inset only the sides facing another toe. This keeps the web
            // rings apart without denting either outside contour.
            Digit(.18f,1.035f,.08f,toe==0 ? 1.055f : 1.09f,.135f);
            Digit(.36f,1,.065f,toe==0 ? .985f : 1.015f,.018f);
            Digit(.56f,1,-.012f,.935f);
            Digit(.75f,.97f,-.025f,toe==0 ? .89f : .86f);
            Digit(.91f,.82f-.015f*toe,.055f,.76f);
            Digit(1,.40f,.215f,.59f);
            int cap=Point((points[loop[0]]+points[loop[4]])*.5f+Vector3.forward*.6f);
            for(int i=0;i<8;i+=2)
                quads.Add((loop[i],cap,loop[(i+2)%8],loop[(i+1)%8]));
        }
        toeFaces[5]=quads.Count;
    }

    static float ToeDrift(int toe) => toe==0 ? .65f : .78f-.4f*toe;

    // Catmull-Clark, twice, on the small quad cage. The single open
    // boundary uses the cubic boundary rule and is sewn to the shorts last.
    void Subdivide()
    {
        int count=points.Count;
        var valence=new int[count];
        var sum=new Vector3[count];
        var edges=new Dictionary<(int,int),int>(quads.Count*2+top.Count);
        var refined=new List<(int,int,int,int)>(quads.Count*4);
        (int,int) Key(int a,int b) => a<b ? (a,b) : (b,a);
        int Mid(int a,int b,Vector3 center)
        {
            var key=Key(a,b);
            sum[a]+=points[b]+center;
            valence[a]++;
            if(edges.TryGetValue(key,out int i)) points[i]+=center*.25f;
            else
            {
                edges.Add(key,i=Point((points[a]+points[b]+center)*.25f));
                knit.Add((knit[a]+knit[b])*.5f);
            }
            return i;
        }
        foreach(var (a,b,c,d) in quads)
        {
            Vector3 center=(points[a]+points[b]+points[c]+points[d])*.25f;
            int f=Point(center);
            knit.Add((knit[a]+knit[b]+knit[c]+knit[d])*.25f);
            int ab=Mid(a,b,center),bc=Mid(b,c,center),cd=Mid(c,d,center),da=Mid(d,a,center);
            refined.Add((a,ab,f,da));
            refined.Add((b,bc,f,ab));
            refined.Add((c,cd,f,bc));
            refined.Add((d,da,f,cd));
        }
        var rim=new List<int>(top.Count*2);
        for(int i=0;i<top.Count;i++)
        {
            int a=top[i],b=top[(i+1)%top.Count],c=top[(i+top.Count-1)%top.Count];
            int mid=edges[Key(a,b)];
            points[mid]=(points[a]+points[b])*.5f;
            sum[a]=(6*points[a]+points[b]+points[c])*.125f;
            valence[a]=0;
            rim.Add(a);
            rim.Add(mid);
        }
        for(int i=0;i<count;i++)
        {
            float n=valence[i];
            points[i]=n==0 ? sum[i] : points[i]*(1-2/n)+sum[i]/(n*n);
        }
        top=rim;
        quads=refined;
        for(int i=0;i<toeFaces.Length;i++) toeFaces[i]*=4;
    }

    static float Ramp(float a,float b,float x) => Mathf.SmoothStep(0,1,(x-a)/(b-a));
    static float Peak(float x,float radius) => Ramp(radius,0,Mathf.Abs(x));

    static BoneWeight Blend(int a,int b,float t)
    {
        if(t>.5f) { (a,b)=(b,a); t=1-t; }
        return new BoneWeight { boneIndex0=a,weight0=1-t,boneIndex1=b,weight1=t };
    }

    // Per-vertex coordinates for a soft, rounded nail bed on the actual skin
    // surface. The back of each toe is excluded using the third coordinate.
    static Vector3 Nail(Vector3 p,int j)
    {
        if(j<0) return new Vector3(0,-4,0);
        float x=(Edges[j]+Edges[j+1])*.5f+.8f*ToeDrift(j);
        float w=(Edges[j+1]-Edges[j])*.305f;
        float h=j==0 ? 4.05f : 3.52f-.38f*j;
        float height=(p.y-ToeBase(j))/Thickness[j];
        return new Vector3((p.x-x)/w,(p.z-Tips[j]+1.52f*h)/h,Ramp(.41f,.7f,height));
    }

    public void Build(BarefootMesh mesh,Transform root,List<Transform> bones,YaeHover hover,
        int foot,List<int> rim,StockingSurface surface,float floor,float turn,int side,
        List<Vector4> chart,int existingSeam=-1)
    {
        var ankle=bones[foot];
        int calf=bones.IndexOf(ankle.parent), thigh=bones.IndexOf(ankle.parent.parent);
        if(calf<0 || thigh<0) throw new InvalidOperationException("Incomplete Yae leg rig");
        Vector3 origin=root.InverseTransformPoint(ankle.position);
        origin=hover.Origin(origin,side);
        var yaw=hover.FootYaw(turn,side);
        var axis=yaw*Vector3.right*side;
        var front=yaw*Vector3.forward;
        Vector3 Local(Vector3 v)
        {
            var d=(v-origin)*1000;
            return new Vector3(Vector3.Dot(d,axis),d.y,Vector3.Dot(d,front));
        }
        // Express the original hem in the thigh's frame, including its second
        // (pelvis) influence. Both sides of the cut then have identical joint
        // matrices, also after the thigh rotates relative to the pelvis.
        var body=surface.body;
        var toRoot=root.worldToLocalMatrix*bones[thigh].localToWorldMatrix*body.poses[thigh];
        int pelvis=body.weights[rim[0]].boneIndex1;
        bool stocking=existingSeam>=0;
        int seam=stocking ? existingSeam : mesh.AddBinding(bones,bones[pelvis],body.poses[pelvis]*toRoot.inverse);
        Vector3 HemPoint(int i)
        {
            var p=surface.bind[i];
            return toRoot.MultiplyPoint3x4(new Vector3(p.x,hover.Join,p.z));
        }
        var bounds=new Bounds(Local(HemPoint(rim[0])),Vector3.zero);
        foreach(int i in rim) bounds.Encapsulate(Local(HemPoint(i)));
        var hip=bounds.center;
        var kneeRoot=root.InverseTransformPoint(bones[calf].position);
        var knee=Local(kneeRoot);
        // Blend both meshes towards the same tapered thigh at the join.
        // Work in the character frame so the two legs can have different axes.
        var center=origin+.001f*(hip.x*axis+hip.y*Vector3.up+hip.z*front);
        var up=(center-kneeRoot).normalized;
        float normalStart=hip.y-155*hover.Width;
        float shadowStart=hip.y-180*hover.Width;
        Vector3 ThighNormal(Vector3 pos) => Vector3.ProjectOnPlane(pos-center,up).normalized-.075f*up;
        void FitNormal(int vertex,Vector3 position,float height)
        {
            if(height>normalStart)
                mesh.SetEdgeNormal(vertex,ThighNormal(position),Ramp(normalStart,hip.y,height));
        }
        if(!stocking)
        {
            var fromRoot=toRoot.inverse;
            for(int i=0;i<surface.upperChart.Length;i++)
            {
                var v=surface.upperChart[i];
                if(v.w!=side || v.y<Hem || v.y>Hem+.05f) continue;
                var pos=v.y==Hem ? HemPoint(i) : toRoot.MultiplyPoint3x4(body.BindPosition(i));
                var target=fromRoot.MultiplyVector(ThighNormal(pos)).normalized;
                body.SetBindNormal(i,Vector3.Lerp(body.BindNormal(i),target,Ramp(Hem+.05f,Hem+.008f,v.y)).normalized);
            }
        }
        int bend=stocking ? seam+1 : hover.Rig(side,ankle,origin,yaw,bones);
        var slope=new Vector3(knee.x,0,knee.z)/(knee.y-60);
        float hipWidth=hover.Original ? 1 : Mathf.Clamp(bounds.extents.x/74f,.73f,1.04f);
        Leg(hip,knee,slope,hover.Width,hipWidth);
        StartCourses(side,hip.y,knee.y);
        Foot(stocking);
        Subdivide();
        Subdivide();

        // Assign the nail coordinate frame by topology. Spatial nearest-toe
        // tests interpolate across adjacent digits and can leave red slivers.
        var digit=new int[points.Count];
        for(int j=0;j<5;j++)
        for(int k=toeFaces[j];k<toeFaces[j+1];k++)
        {
            var (a,b,c,d)=quads[k];
            digit[a]=digit[b]=digit[c]=digit[d]=j+1;
        }
        var ids=new int[points.Count];
        for(int i=0;i<points.Count;i++)
        {
            var p=points[i];
            float x=p.x,y=p.y,z=p.z;
            // Carry the calf axis through the ankle even on the bent leg.
            // Blend its tangent into the instep over the last 40 mm.
            p+=slope*(y-60)*Ramp(43,83,y);
            float malleolus=Peak(y-62+6*x/20,21)*Peak(z+1,26)*Ramp(10,19,Mathf.Abs(x));
            p.x+=Mathf.Sign(x)*1.65f*malleolus;
            float dorsal=Peak(z-56,45)*Ramp(17,41,y)*Ramp(90,61,y);
            p.y+=dorsal*(.35f-.85f*x/24);
            float kneeCap=Peak(y-knee.y,51)*Ramp(8,46,p.z-knee.z);
            p.z+=2.2f*kneeCap;
            points[i]=p;
            float width=Mathf.Lerp(hover.Width,1,Ramp(62,101,y));
            var pos=origin+.001f*(p.x*axis*width+p.y*Vector3.up+p.z*front);
            // A longer blend on the front of the ankle avoids a crease when
            // pointing. Let the Achilles stay with the shin a little longer.
            float flex=Ramp(89+Ramp(-20,30,z)*27,34,y);
            float ball=Ramp(49,115,z);
            var weight=y>140 ? Blend(calf,thigh,Ramp(knee.y-82,knee.y+90,y))
                : Blend(calf,bend,flex);
            if(y<=140 && ball>0)
            {
                // The metatarsal and ankle bends overlap on the dorsal curve.
                // Keep all three influences continuous through that overlap.
                weight=Blend(bend,bend+1,ball);
                weight.weight0*=flex;
                weight.weight1*=flex;
                weight.boneIndex2=calf;
                weight.weight2=1-flex;
            }
            chart.Add(knit[i]);
            if(stocking)
            {
                ids[i]=mesh.Vertex(pos,weight,0,0,1,93f/255);
                FitNormal(ids[i],pos,y);
                continue;
            }
            float sole=Ramp(18,1,y),heel=Peak(z+29,26)*Ramp(65,19,y);
            float tips=Ramp(82,116,z)*Ramp(30,13,y);
            // Paint a single lighter sweep along the inner arch. Keep the
            // ball and heel in the warm shadow family even when backlit.
            float arch=Ramp(.16f,.6f,sole*Peak(z-33+.27f*x,48)*Ramp(24,-10,x));
            float pad=sole*Peak(z-80+.24f*x,21);
            // Separate local flush from optical thickness. Let the thinner
            // shin and toe tips pass more light without tinting the whole leg.
            float kneeFlush=Peak(y-knee.y,74)*Ramp(-18,36,p.z-knee.z);
            float warmth=.04f+.24f*kneeFlush+.16f*kneeCap+.28f*malleolus
                +.22f*sole+.20f*heel+.20f*tips+.16f*pad-.17f*arch;
            float thin=.16f+.14f*kneeFlush+.37f*Ramp(365,83,y)+.16f*malleolus+.41f*tips;
            // The exposed upper thigh uses .71 occlusion. Ease into that
            // value before the weld instead of stepping from .85 in one row.
            float thighShade=.29f*Ramp(shadowStart,hip.y,y);
            float occlusion=1-.035f*malleolus-.07f*sole*(1-arch)-thighShade;
            // Match the original hand's 102/255 width. Preserve a finer line
            // between the toes without closing the narrow gaps in the mesh.
            float ink=.40f-.14f*Ramp(72,106,z)*Ramp(46,25,y);
            if(digit[i]>0)
            {
                int j=digit[i]-1;
                float across=(p.x-Edges[j])/(Edges[j+1]-Edges[j]);
                if(FacesWeb(j,across-.5f))
                {
                    float web=Ramp(.2f,.5f,Mathf.Abs(across-.5f));
                    float rootZ=Mathf.Lerp(Roots[j],Roots[j+1],across);
                    ink*=1-.50f*web*Ramp(Tips[j],rootZ,z);
                    occlusion-=.12f*web*Peak(y-ToeBase(j)-.5f*Thickness[j],.65f*Thickness[j]);
                }
            }
            ids[i]=mesh.Vertex(pos,weight,warmth,occlusion,thin,ink,Nail(p,digit[i]-1));
            FitNormal(ids[i],pos,y);
        }
        foreach(var (a,b,c,d) in quads)
        {
            mesh.Face(ids[a],ids[b],ids[c],side);
            mesh.Face(ids[a],ids[c],ids[d],side);
        }

        // The original hem has a different number of vertices on each side.
        // Walk both contours once, preserving the original skin weights.
        float Angle(Vector3 p)
        {
            var d=p-hip;
            float angle=Mathf.Atan2(d.z,-d.x);
            return angle<0 ? angle+2*Mathf.PI : angle;
        }
        // The shorts split their UVs on the inner thigh. A duplicate rim
        // point there would create a zero-area triangle on the new surface.
        var unique=new HashSet<Vector4>();
        rim.RemoveAll(i=>!unique.Add(surface.bind[i]));
        rim.Sort((a,b)=>Angle(Local(HemPoint(a))).CompareTo(Angle(Local(HemPoint(b)))));
        top.Sort((a,b)=>Angle(points[a]).CompareTo(Angle(points[b])));
        int[] upper=new int[rim.Count];
        for(int i=0;i<rim.Count;i++)
        {
            int v=rim[i];
            var w=body.weights[v];
            if(w.boneIndex0!=thigh || w.boneIndex1!=pelvis || w.weight2!=0)
                throw new InvalidOperationException("Unexpected Yae shorts binding");
            w.boneIndex1=seam;
            var coord=surface.bind[v];
            coord.y=Hem;
            chart.Add(coord);
            if(stocking)
                upper[i]=mesh.Vertex(HemPoint(v),w,0,0,1,93f/255);
            else
            {
                // Keep the same rim width when lowering the cuff exposes skin.
                upper[i]=mesh.Vertex(HemPoint(v),w,.04f,.71f,.12f,93f/255);
            }
            // The skin and fabric both meet the same original thigh.
            mesh.SetEdgeNormal(upper[i],toRoot.MultiplyVector(body.BindNormal(v)));
        }
        int u=0,l=0;
        while(u<rim.Count || l<top.Count)
        {
            int a=upper[u%rim.Count],b=ids[top[l%top.Count]];
            float t=Angle(Local(HemPoint(rim[(u+1)%rim.Count])))+(u+1==rim.Count ? 2*Mathf.PI : 0);
            float s=Angle(points[top[(l+1)%top.Count]])+(l+1==top.Count ? 2*Mathf.PI : 0);
            if(l==top.Count || (u<rim.Count && t<s)) mesh.Face(a,b,upper[++u%rim.Count],side);
            else mesh.Face(a,b,ids[top[++l%top.Count]],side);
        }
    }
}
