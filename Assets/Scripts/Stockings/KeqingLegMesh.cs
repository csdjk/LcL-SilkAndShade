using System;
using System.Collections.Generic;
using UnityEngine;

// One open boundary at the garment. The knee, ankle, instep and all five
// toe webs share vertices. Coordinates in the modelling frame are millimetres,
// with +X towards the little toe and +Z towards the tips.
internal sealed class KeqingLegMesh
{
    // Scale the reference foot to Keqing's calf and ankle width.
    const float Scale=.94f;
    const int Sides=24;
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

    void Leg(Vector3 hip,Vector3 knee,Vector3 slope)
    {
        // Follow the thigh and calf axes in the foot frame. The
        // kneecap is slightly behind the rig's forward-offset IK hinge.
        void Section(Vector3 center,float width,float depth,float dx,float dz)
        {
            center-=slope*(center.y-60);
            Ring(center+new Vector3(dx,0,dz),width,0,-depth,0,depth);
        }
        void Thigh(float t,float rx,float rz,float dx,float dz)
            => Section(Vector3.Lerp(knee,hip,t),rx,rz,dx,dz);
        Thigh(.91f,70,76,1,0);
        Thigh(.76f,66,71,1,1);
        Thigh(.51f,56,61,1,1);
        Thigh(.28f,47,53,0,1);
        Thigh(.14f,43,49,-1,2);
        Thigh(.06f,42,48,-1,2);
        Thigh(0,41,47,-1,2);

        void Shin(float t,float rx,float rz,float dx,float dz)
        {
            var p=Vector3.up*Mathf.Lerp(60,knee.y,t);
            Ring(p+new Vector3(dx,0,dz),rx,0,-rz,0,rz);
        }
        Shin(.95f,40,46,0,0);
        Shin(.88f,39,45,1,-4);
        Shin(.79f,41,48,4,-10);
        Shin(.70f,43,50,5,-13);
        Shin(.61f,42,49,5,-13);
        Shin(.50f,38,44,4,-10);
        Shin(.38f,32,38,2,-6);
        Shin(.25f,25,32,0,-3);
        Shin(.16f,21,28,-1,-1);
        Shin(.10f,19,26,-.5f,0);
    }

    void Foot()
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
        Toes();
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
    // boundary uses the cubic boundary rule and is sewn to the garment last.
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
            else edges.Add(key,i=Point((points[a]+points[b]+center)*.25f));
            return i;
        }
        foreach(var (a,b,c,d) in quads)
        {
            Vector3 center=(points[a]+points[b]+points[c]+points[d])*.25f;
            int f=Point(center);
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

    public void Build(BarefootMesh mesh,StockingSurface surface,int foot,int calf,int thigh,
        List<int> rim,float floor,float turn,int side,bool stocking)
    {
        var body=surface.body;
        Vector3 Joint(int index) => body.poses[index].inverse.MultiplyPoint3x4(Vector3.zero);
        var ankle=Joint(foot);
        // Compensate the small upward displacement of the subdivided sole.
        var origin=new Vector3(ankle.x,floor-.00064f,ankle.z+.009f);
        var yaw=Quaternion.AngleAxis(turn*side,Vector3.up);
        var axis=yaw*Vector3.right*side;
        var front=yaw*Vector3.forward;
        const float unit=Scale*.001f;
        Vector3 Local(Vector3 v)
        {
            var d=(v-origin)/unit;
            return new Vector3(Vector3.Dot(d,axis),d.y,Vector3.Dot(d,front));
        }
        // Keep the actual jagged edge and its original BoneWeights. Both
        // meshes use BodySmooth bindposes, even if toggled mid-animation.
        Vector3 Rim(int v) => surface.bind[v];
        var unique=new HashSet<Vector3>();
        rim.RemoveAll(i=>!unique.Add(Rim(i)));
        var bounds=new Bounds(Local(Rim(rim[0])),Vector3.zero);
        foreach(int i in rim) bounds.Encapsulate(Local(Rim(i)));
        var hip=bounds.center;
        var knee=Local(Joint(calf)-Vector3.forward*.013f);
        var slope=new Vector3(knee.x,0,knee.z)/(knee.y-60);
        if(stocking)
        {
            var cuff=hip-slope*(hip.y-60);
            Ring(cuff*.66f+Vector3.up*(hip.y*.34f-7),19.7f,0,-28,0,28);
            Ring(Vector3.up*103,19,0,-26.6f,0,26.6f);
        }
        else Leg(hip,knee,slope);
        Foot();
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
            var pos=origin+unit*(p.x*axis+p.y*Vector3.up+p.z*front);
            float flex=Ramp(89+Ramp(-20,30,z)*27,34,y);
            var weight=y>140 ? Blend(calf,thigh,Ramp(knee.y-82,knee.y+90,y))
                : Blend(calf,foot,flex);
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
            float occlusion=1-.035f*malleolus-.07f*sole*(1-arch)-(stocking ? .07f*Ramp(hip.y-15,hip.y,y) : .19f*Ramp(hip.y-125,hip.y,y));
            // Keep a fine line against the dark edge of the body material
            // and leave the narrow gaps between toes open.
            float ink=.32f-.14f*Ramp(72,106,z)*Ramp(46,25,y);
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
        }
        foreach(var (a,b,c,d) in quads)
        {
            mesh.Face(ids[a],ids[b],ids[c],side);
            mesh.Face(ids[a],ids[c],ids[d],side);
        }

        // Merge the subdivided edge and the original contour in angular order.
        float Angle(Vector3 p)
        {
            var d=p-hip;
            float angle=Mathf.Atan2(d.z,-d.x);
            return angle<0 ? angle+2*Mathf.PI : angle;
        }
        rim.Sort((a,b)=>Angle(Local(Rim(a))).CompareTo(Angle(Local(Rim(b)))));
        top.Sort((a,b)=>Angle(points[a]).CompareTo(Angle(points[b])));
        int[] upper=new int[rim.Count];
        for(int i=0;i<rim.Count;i++)
        {
            int v=rim[i];
            upper[i]=mesh.Vertex(Rim(v),body.weights[v],.04f,stocking ? .9f : .71f,.12f,0);
        }
        int u=0,l=0;
        while(u<rim.Count || l<top.Count)
        {
            int a=upper[u%rim.Count],b=ids[top[l%top.Count]];
            float t=Angle(Local(Rim(rim[(u+1)%rim.Count])))+(u+1==rim.Count ? 2*Mathf.PI : 0);
            float s=Angle(points[top[(l+1)%top.Count]])+(l+1==top.Count ? 2*Mathf.PI : 0);
            if(l==top.Count || (u<rim.Count && t<s)) mesh.Face(a,b,upper[++u%rim.Count],side);
            else mesh.Face(a,b,ids[top[++l%top.Count]],side);
        }
    }
}
