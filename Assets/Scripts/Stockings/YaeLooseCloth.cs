using System.Collections.Generic;
using UnityEngine;

// A folded tube is simulated as a double sheet. The particles are samples of
// its material chart, not world-space destinations. The fine mesh rides the
// moving grid, retaining the sub-centimetre ripples between control points.
internal sealed class YaeLooseCloth
{
    internal const int Across=32, RowsPerFold=6;
    const int StepX=4, Width=Across/StepX+1, Stride=Across+1;
    const float Ground=.0009f, Gap=.0095f;
    internal const float Step=1f/90;

    struct Link
    {
        internal int a,b;
        internal float length, stiffness;
    }

    readonly Vector3[] rest, points, previous, offsets, detail, bands;
    readonly Link[] links;
    readonly Bounds[] strips;
    readonly float[] contact;
    readonly int rows;
    float age, still;
    internal bool Sleeping { get; private set; }
    internal bool Landed { get; private set; }
    internal Bounds Bounds { get; private set; }

    internal YaeLooseCloth(Vector3[] mesh)
    {
        rows=(mesh.Length/Stride-1)/RowsPerFold+1;
        int count=rows*Width;
        detail=(Vector3[])mesh.Clone();
        rest=new Vector3[count];
        points=new Vector3[count];
        previous=new Vector3[count];
        offsets=new Vector3[count];
        contact=new float[count];
        strips=new Bounds[rows-1];
        bands=new Vector3[rows*Stride];
        var constraints=new List<Link>(count*6);
        for(int j=0;j<rows;j++)
        for(int i=0;i<Width;i++)
        {
            int k=j*Width+i;
            rest[k]=detail[j*RowsPerFold*Stride+i*StepX];
            void Connect(int other,float stiffness)
            {
                constraints.Add(new Link {a=other,b=k,length=(rest[k]-rest[other]).magnitude,stiffness=stiffness});
            }
            if(i>0) Connect(k-1,.94f);
            if(j>0) Connect(k-Width,.96f);
            if(i>0 && j>0) Connect(k-Width-1,.53f);
            if(i<Width-1 && j>0) Connect(k-Width+1,.53f);
            if(i>1) Connect(k-2,.19f);
            if(j>1) Connect(k-2*Width,.15f);
        }
        links=constraints.ToArray();
    }

    Quaternion yaw;
    int pin=-1;
    Vector3 target,hand;
    bool returningInside;
    internal bool Held => pin>=0;
    internal Vector3 Pin => points[pin];

    internal void Grab(Vector3 contactPoint)
    {
        Wake();
        pin=0;
        for(int i=1;i<points.Length;i++)
            if((points[i]-contactPoint).sqrMagnitude<(points[pin]-contactPoint).sqrMagnitude) pin=i;
        hand=target=points[pin];
    }

    internal void Move(Vector3 contactPoint) => target=contactPoint;

    internal void LetGo(Vector3 velocity)
    {
        if(pin<0) return;
        for(int i=0;i<points.Length;i++)
        {
            var swing=Vector3.ClampMagnitude((points[i]-previous[i])/Step,2.7f);
            float weight=Mathf.Exp(-Mathf.Abs(i/Width-pin/Width)*.17f);
            previous[i]=points[i]-Step*Vector3.Lerp(swing*.68f,velocity,.40f+.60f*weight);
        }
        pin=-1;
        returningInside=Mathf.Abs(Bounds.center.x)+Bounds.extents.x>.575f ||
                        Mathf.Abs(Bounds.center.z)+Bounds.extents.z>.375f;
        Wake();
    }
    // Keep only the control grid when switching stages. Never retain renderers,
    // materials or references to a rig that has already been unloaded.
    internal sealed class Fold
    {
        readonly Vector3[] grid, prior;
        readonly Quaternion rotation;
        readonly bool landed, returning;
        readonly float age;
        internal Fold(YaeLooseCloth cloth)
        {
            grid=(Vector3[])cloth.points.Clone();
            prior=(Vector3[])cloth.previous.Clone();
            returning=cloth.returningInside;
            rotation=cloth.yaw;
            age=cloth.age;
            landed=cloth.Landed;
        }

        internal void Restore(YaeLooseCloth cloth)
        {
            grid.CopyTo(cloth.points,0);
            prior.CopyTo(cloth.previous,0);
            cloth.yaw=rotation;
            cloth.pin=-1;
            cloth.returningInside=returning;
            cloth.Landed=landed;
            // A settled fold must not repeat the compression at toe release.
            cloth.age=age;
            cloth.Wake();
            cloth.UpdateBounds();
        }
    }

    internal void Release(Vector3 toe,int side,Vector3 impulse,bool held=false,float forward=1)
    {
        pin=-1;
        returningInside=Sleeping=Landed=false;
        still=age=0;
        float power=impulse.magnitude;
        yaw=Quaternion.Euler(0,side*33+impulse.x*60,0);
        var axis=yaw*Vector3.forward;
        var spin=Vector3.up*(impulse.x*3-side*1.1f);
        var launch=toe+(held ? new Vector3(0,.004f,.04f*forward) : new Vector3(side*.039f,.021f,.038f*forward));
        // Hand speed changes the release velocity. Gravity, contacts and
        // friction determine the eventual position of every fold.
        var velocity=new Vector3(side*(.78f+.25f*power)+.67f*impulse.x,
            .91f+.66f*power,-.62f+side*.33f+.82f*impulse.z);
        for(int k=0;k<points.Length;k++)
        {
            float v=(k/Width)/(float)(rows-1);
            var offset=yaw*rest[k];
            var trailing=Vector3.up*(.044f*v);
            points[k]=launch+(held ? offset*.32f+trailing*.35f : offset*.48f+trailing);
            var speed=velocity+Vector3.Cross(spin,offset)+axis*(.23f*(.5f-v));
            previous[k]=held ? points[k] : points[k]-Step*(speed+Vector3.up*(.26f*v));
        }
        if(held)
        {
            pin=points.Length-1-Width/2;
            hand=target=points[pin];
        }
        UpdateBounds();
    }

    internal void Wake() { still=0; Sleeping=false; }

    internal void Advance(IStockingFloor sandals,YaeLooseCloth other)
    {
        if(Sleeping) return;
        age+=Step;
        if(Held) hand=Vector3.MoveTowards(hand,target,Step*3.65f);
        else if(returningInside)
        {
            // Bring the whole sheet back across the stage edge. Clamping
            // every stitch on release would flatten it into a vertical line.
            var center=Bounds.center;
            var shift=Vector3.ClampMagnitude(new Vector3(
                Mathf.Clamp(center.x,-.36f,.36f)-center.x,0,
                Mathf.Clamp(center.z,-.16f,.16f)-center.z),Step*2.4f);
            returningInside=shift.sqrMagnitude>0;
            for(int i=0;i<points.Length;i++)
            {
                points[i]+=shift;
                previous[i]+=shift;
            }
        }
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i];
            var travel=Vector3.ClampMagnitude((p-previous[i])*.989f,.048f);
            previous[i]=p;
            travel.y-=9.81f*Step*Step;
            points[i]=p+travel;
        }
        // Release the initial compression over the first few centimetres.
        float slack=Mathf.SmoothStep(.49f,1,age/.18f);
        for(int pass=0;pass<4;pass++)
        {
            for(int l=0;l<links.Length;l++)
            {
                var link=links[(pass&1)==0 ? l : links.Length-1-l];
                var delta=points[link.b]-points[link.a];
                float length=delta.magnitude;
                if(length<1e-6f) continue;
                var correction=delta*(.5f*link.stiffness*(1-slack*link.length/length));
                points[link.a]+=correction;
                points[link.b]-=correction;
            }
            if(pass==1 || pass==3)
            {
                UpdateBounds();
                Separate(this);
                if(other!=null && Bounds.Intersects(other.Bounds)) Separate(other);
            }
            if(pin>=0)
            {
                // A small pad spreads the pinch over adjacent stitches,
                // leaving the rest of the fabric free to trail and fold.
                var correction=hand-points[pin];
                points[pin]=hand;
                if(pin%Width>0) points[pin-1]+=correction*.68f;
                if(pin%Width<Width-1) points[pin+1]+=correction*.68f;
            }
            if(pass==3 && (pin>=0 || sandals.MovingLegs)) sandals.ClearLegs(points);
            for(int i=0;i<points.Length;i++)
            {
                if(!Held && !returningInside)
                {
                    points[i].x=Mathf.Clamp(points[i].x,-.575f,.575f);
                    points[i].z=Mathf.Clamp(points[i].z,-.375f,.375f);
                }
                var p=points[i];
                float floor=Ground+sandals.Support(p);
                contact[i]=floor;
                if(p.y<floor) points[i].y=floor;
            }
        }

        float speed=0;
        for(int i=0;i<points.Length;i++)
        {
            var delta=points[i]-previous[i];
            if(points[i].y<=contact[i]+.00015f)
            {
                Landed=true;
                delta.y=0;
                delta*=.42f;
                previous[i]=points[i]-delta;
            }
            speed+=delta.sqrMagnitude;
        }
        // Count sustained rest, not time since release. A lifted support or
        // another falling sheet can wake a settled pile again.
        still=!Held && !returningInside && Landed && speed/points.Length<.00055f*.00055f ? still+Step : 0;
        Sleeping=still>.15f;
    }

    void UpdateBounds()
    {
        var all=new Bounds(points[0],Vector3.zero);
        for(int j=0;j<strips.Length;j++)
        {
            int k=j*Width;
            var b=new Bounds(points[k],Vector3.zero);
            for(int i=1;i<Width*2;i++) b.Encapsulate(points[k+i]);
            b.Expand(2*Gap);
            strips[j]=b;
            all.Encapsulate(b);
        }
        Bounds=all;
    }

    // Each long edge is a capsule. Projecting the contact onto the edge
    // keeps one lap from slipping between the widely spaced rows of another.
    void Separate(YaeLooseCloth other)
    {
        bool self=other==this;
        for(int b=0;b<other.strips.Length;b++)
        {
            var strip=other.strips[b];
            for(int i=0;i<points.Length;i++)
            {
                int row=i/Width;
                if(self && row>=b-1 && row<=b+2) continue;
                if(!strip.Contains(points[i])) continue;
                for(int j=b*Width;j<(b+1)*Width;j++)
                {
                    int k=j+Width;
                    var edge=other.points[k]-other.points[j];
                    var from=points[i]-other.points[j];
                    float u=Mathf.Clamp01(Vector3.Dot(from,edge)/Mathf.Max(1e-10f,edge.sqrMagnitude));
                    var delta=from-edge*u;
                    float d=delta.sqrMagnitude;
                    if(d>=Gap*Gap || d<=1e-12f) continue;
                    float w=1-u;
                    var shift=delta*((Gap/Mathf.Sqrt(d)-1)/(self ? 1+u*u+w*w : 1));
                    points[i]+=shift;
                    if(!self) continue;
                    points[j]-=w*shift;
                    points[k]-=u*shift;
                }
            }
        }
    }

    // Interpolate displacements, not positions, to leave the weave and
    // rolled edges intact. Smooth tangents prevent hard lines at the grid.
    static Vector3 Sample(Vector3[] source,int first,int stride,int count,int index,float t)
    {
        int k=first+index*stride;
        var a=source[index==0 ? k : k-stride];
        var b=source[k];
        var c=source[k+stride];
        var d=source[index+2<count ? k+2*stride : k+stride];
        return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
    }

    internal void Write(Vector3[] mesh,IStockingFloor sandals)
    {
        for(int k=0;k<points.Length;k++) offsets[k]=points[k]-yaw*rest[k];
        for(int j=0;j<rows;j++)
        for(int x=0;x<Stride;x++)
        {
            int col=Mathf.Min(Width-2,x/StepX);
            bands[j*Stride+x]=Sample(offsets,j*Width,1,Width,col,(float)x/StepX-col);
        }
        for(int k=0;k<mesh.Length;k++)
        {
            int x=k%Stride,y=k/Stride;
            int row=Mathf.Min(rows-2,y/RowsPerFold);
            var p=yaw*detail[k]+Sample(bands,x,Stride,rows,row,(float)y/RowsPerFold-row);
            p.y=Mathf.Max(Ground+sandals.Support(p),p.y);
            mesh[k]=p;
        }
    }
}
