using System;
using UnityEngine;
using Object=UnityEngine.Object;

// The two viewers have different foot rigs and shoe fastenings. Loose cloth,
// flight, floor contact and the handoff to the toe are shared.
internal interface IStockingFloor
{
    Transform Floor { get; }
    float Forward { get; }
    bool MovingLegs { get; }
    float Support(Vector3 point);
    void ClearLegs(Vector3[] points);
    void HoldForStocking(int index,bool hold,bool pause=false);
    void ResumeShoe(int index);
    float ShoeTop(float side);
    bool Unshod(float side);
    Vector3 Contact(float side,float u,float height);
}

// The wardrobe still owns the fabric and damage. A compact bundle takes over
// at the toe, then hands the same stocking back to its skinned mesh on return.
internal sealed class YaeFoldedStockings : IDisposable
{
    static readonly int Transfer=Shader.PropertyToID("_Transfer");
    const int Columns=8, Courses=4;
    readonly Vector3[] pocket=new Vector3[(Columns+1)*(Courses+1)];

    sealed class Bundle
    {
        internal MeshRenderer draw;
        internal Material material;
        internal Mesh mesh;
        internal Vector3[] vertices;
        internal Vector4[] courses;
        internal int[] triangles;
        internal YaeLooseCloth cloth;
        internal YaeThrow grip;
        internal Vector3[] pickup;
        internal Vector3 pickupCenter;
        internal float time,lift,roll,unfold;
        internal bool returning,toeOnly;
        internal bool Loose => draw && draw.enabled && !returning;
        internal bool CanPick => Loose && cloth.Landed && !cloth.Held;

        internal void Upload()
        {
            // Surface derivatives jump at triangle boundaries on a tight bend.
            // Average the two neighbouring spans at the vertex so the satin
            // highlight and the change in opacity flow across the whole fold.
            const int last=YaeLooseCloth.Across, stride=last+1;
            int rows=vertices.Length/stride;
            for(int j=0,k=0;j<rows;j++)
            {
                int prev=j==0 ? 0 : stride, next=j==rows-1 ? 0 : stride;
                for(int i=0;i<=last;i++,k++)
                {
                    var u=vertices[i==last ? k : k+1]-vertices[i==0 ? k : k-1];
                    if(i==0 || i==last) u*=2;
                    var v=vertices[k+next]-vertices[k-prev];
                    var area=Vector3.Cross(u,v);
                    courses[k]=new Vector4(u.x,u.y,u.z,area.sqrMagnitude);
                }
            }
            mesh.vertices=vertices;
            mesh.SetUVs(1,courses);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }

    readonly Bundle[] pair={new Bundle(),new Bundle()};
    readonly IStockingFloor sandals;
    readonly int layer;
    Wardrobe wardrobe;
    HosieryStyle style;
    // The wardrobe changes Index before uploading the new property block.
    // Keep the outgoing index so the fold stays with the pair that was worn.
    int active = -1;
    YaeLooseCloth.Fold[][] saved;
    internal bool Active => active >= 0;
    int focus;

    internal YaeFoldedStockings(IStockingFloor sandals,int layer)
    {
        this.sandals=sandals;
        this.layer=layer;
    }

    void Create(int index)
    {
        var item=pair[index];
        Drape(item,index);
        item.cloth=new YaeLooseCloth(item.vertices);
        item.pickup=new Vector3[item.vertices.Length];
        var go=new GameObject(index==0 ? "Folded stocking L" : "Folded stocking R"){layer=layer};
        go.transform.SetParent(sandals.Floor,false);
        go.AddComponent<MeshFilter>().sharedMesh=item.mesh;
        item.material=new Material(Resources.Load<Shader>("Stockings/FoldedHose"));
        item.draw=go.AddComponent<MeshRenderer>();
        item.draw.sharedMaterial=item.material;
        item.draw.enabled=false;
    }

    // Share the worn fabric's colour, weave and gloss, including live edits.
    internal void Apply(Wardrobe owner,MaterialPropertyBlock block)
    {
        int next=owner?.Index ?? -1;
        bool changed=active!=next;
        if(changed && Active) saved[active]=Save();
        wardrobe=owner;
        style=owner?.Current;
        active=next;
        if(Active && saved==null) saved=new YaeLooseCloth.Fold[owner.styles.Length][];
        for(int i=0;i<2;i++)
        {
            var item=pair[i];
            if(changed) Reset(i);
            if(owner==null) continue;
            if(owner.HemOffsets[i]!=-1 && !item.returning)
            {
                if(item.draw && item.draw.enabled) Reset(i);
                continue;
            }
            if(!item.draw) Create(i);
            item.draw.SetPropertyBlock(block);
        }
        if(changed && Active) Restore(saved[active]);
    }

    // Tide unloads its rig when changing characters. Keep only the control
    // points, never references to the old renderer or its property block.
    internal YaeLooseCloth.Fold[][] SaveWardrobe()
    {
        CompleteReturns();
        if(Active) saved[active]=Save();
        return saved;
    }

    internal void RestoreWardrobe(YaeLooseCloth.Fold[][] memory)
    {
        if(memory==null) return;
        saved=memory;
        if(Active) Restore(saved[active]);
    }

    void Reset(int i,bool pauseShoe=false)
    {
        var item=pair[i];
        bool returning=item.returning;
        item.returning=item.toeOnly=false;
        if(returning) sandals.HoldForStocking(i,false,pauseShoe);
        item.time=item.roll=item.lift=item.unfold=0;
        if(!pauseShoe) item.grip=default;
        if(item.draw)
        {
            item.draw.enabled=false;
            item.material.SetFloat(Transfer,0);
        }
        if(focus==(i==0 ? -1 : 1)) Highlight(0);
    }

    internal void Begin(float side,Camera camera,Vector3 contact)
    {
        int i=side<0 ? 0 : 1;
        if(pair[i].returning) Reset(i);
        pair[i].grip.Begin(camera,sandals.Floor,contact);
    }

    internal void Sample(float side,Vector2 movement) => pair[side<0 ? 0 : 1].grip.Sample(movement);

    internal YaeLooseCloth Detach(int index,out YaeThrow history)
    {
        var item=pair[index];
        int side=index==0 ? -1 : 1;
        item.cloth.Release(Toe(side),side,Vector3.zero,true,sandals.Forward);
        item.unfold=1;
        item.draw.enabled=true;
        history=item.grip;
        return item.cloth;
    }

    internal YaePickup TakeOff(StockingInteraction outfit,Camera camera,int index,Vector2 pixel)
    {
        var cloth=Detach(index,out var history);
        return new YaePickup(outfit,camera,index,cloth,history,pixel);
    }

    internal MeshRenderer Renderer(int index) => pair[index].draw;

    internal YaeLooseCloth.Fold[] Save()
    {
        if(!pair[0].Loose && !pair[1].Loose) return null;
        var folds=new YaeLooseCloth.Fold[2];
        for(int i=0;i<2;i++)
            if(pair[i].Loose) folds[i]=new YaeLooseCloth.Fold(pair[i].cloth);
        return folds;
    }

    internal void Restore(YaeLooseCloth.Fold[] folds)
    {
        if(folds==null || wardrobe==null) return;
        for(int i=0;i<2;i++)
        {
            if(folds[i]==null || wardrobe.HemOffsets[i]!=-1) continue;
            var item=pair[i];
            folds[i].Restore(item.cloth);
            item.cloth.Write(item.vertices,sandals);
            item.Upload();
            item.draw.enabled=true;
        }
    }

    internal void WakeAt(Bounds region)
    {
        foreach(var item in pair)
            if(item.Loose && region.Intersects(item.cloth.Bounds))
                item.cloth.Wake();
    }

    internal void WakeAll()
    {
        foreach(var item in pair)
            if(item.Loose) item.cloth.Wake();
    }

    internal YaeLooseCloth Grab(int index)
    {
        WakeAll();
        return pair[index].cloth;
    }

    internal int Pick(Ray ray,ref float nearest)
    {
        int side=0;
        for(int i=0;i<2;i++)
        {
            var item=pair[i];
            if(item.CanPick &&
                YaeSandals.Hit(item.draw,item.vertices,item.triangles,ray,ref nearest)) side=i==0 ? -1 : 1;
        }
        return side;
    }

    internal void Consider(ref StockingSurface.FloorGrip grip)
    {
        for(int i=0;i<2;i++)
        {
            var item=pair[i];
            if(item.CanPick) grip.Consider(item.draw.transform,item.mesh,item.vertices,i==0 ? -1 : 1,false);
        }
    }

    internal bool Highlight(int side)
    {
        if(focus==side) return side!=0;
        if(focus!=0) pair[focus<0 ? 0 : 1].material.SetFloat("_Focus",0);
        focus=side;
        if(side!=0) pair[side<0 ? 0 : 1].material.SetFloat("_Focus",1);
        return side!=0;
    }

    internal bool Seating(float side) => pair[side<0 ? 0 : 1].toeOnly;

    internal bool Returning(int index) => pair[index].returning;

    // Commit only the requested destination when changing style or actor.
    // A drag settles at the toe. A tap completes the full return.
    internal void CompleteReturns()
    {
        for(int i=0;i<2;i++)
        {
            var item=pair[i];
            if(!item.returning) continue;
            int side=i==0 ? -1 : 1;
            if(!item.toeOnly) wardrobe.SlideHem(side,style.Top);
            else if(sandals.Unshod(side)) wardrobe.SlideHem(side,YaeStockings.ToePocket);
            // If a clasp is still opening, keep the original loose fold in
            // the snapshot instead of moving the cuff through the strap.
            Reset(i,item.toeOnly);
            if(wardrobe.HemOffsets[i]==-1) item.draw.enabled=true;
        }
    }

    internal void Wear(int index,bool toeOnly)
    {
        var item=pair[index];
        if(!item.Loose || !(item.cloth.Held || item.cloth.Landed)) return;
        item.cloth.LetGo(Vector3.zero);
        Array.Copy(item.vertices,item.pickup,item.vertices.Length);
        item.pickupCenter=item.mesh.bounds.center;
        item.returning=true;
        item.toeOnly=toeOnly;
        WakeAll();
        sandals.HoldForStocking(index,true);
    }

    internal void Tick(float dt,float movingSide)
    {
        if(wardrobe==null || dt<=0) return;
        for(int i=0;i<2;i++)
        {
            var item=pair[i];
            int side=i==0 ? -1 : 1;
            // A shoe moved aside for dressing must not push a paused cuff
            // past the instep. Restore it once the user clears the opening.
            float height=wardrobe.HemHeight(side);
            if(!item.returning && movingSide!=side && (height<0 || height>=sandals.ShoeTop(side)))
                sandals.ResumeShoe(i);
            if(item.unfold>0)
            {
                item.unfold=Mathf.Max(0,item.unfold-dt/.1f);
                item.material.SetFloat(Transfer,Mathf.SmoothStep(0,1,item.unfold));
            }
            if(item.returning)
            {
                if(!sandals.Unshod(side)) continue;
                if(item.draw.enabled) Gather(item,side,dt);
                if(item.toeOnly)
                {
                    if(item.lift>.42f)
                        wardrobe.SlideHem(side,Mathf.SmoothStep(YaeStockings.Toe,YaeStockings.ToePocket,(item.lift-.42f)/.58f));
                    if(item.lift==1) Reset(i,true);
                    continue;
                }
                if(item.lift<.5f) continue;
                // A single click on a landed stocking still dresses it fully.
                float t=item.roll=Mathf.Min(1,item.roll+dt/1.12f);
                wardrobe.SlideHem(side,Mathf.Lerp(YaeStockings.Toe,style.Top,t*t*t*(4-3*t)));
                if(item.roll==1) Reset(i);
                continue;
            }
            if(wardrobe.HemOffsets[i]!=-1 || !item.draw) continue;
            if(!item.draw.enabled)
            {
                item.cloth.Release(Toe(side),side,item.grip.Impulse(1.1f),false,sandals.Forward);
                item.draw.enabled=true;
            }
            if(item.cloth.Sleeping) continue;
            var other=pair[1-i];
            var obstacle=other.Loose ? other.cloth : null;
            item.time+=dt;
            while(item.time>=YaeLooseCloth.Step)
            {
                item.cloth.Advance(sandals,obstacle);
                item.time-=YaeLooseCloth.Step;
            }
            item.cloth.Write(item.vertices,sandals);
            item.Upload();
        }
    }

    Vector3 Toe(int side) =>
        sandals.Floor.InverseTransformPoint(sandals.Contact(side,.5f,YaeStockings.Toe));

    // Unfold from the actual held or landed shape onto a patch of the
    // moving toe pocket. Keep the hem leading and the other folds trailing.
    void Gather(Bundle item,int side,float dt)
    {
        item.lift=Mathf.Min(1,item.lift+dt/(item.toeOnly ? .36f : .46f));
        if(item.lift==1)
        {
            item.draw.enabled=false;
            return;
        }
        Vector3 Sample(float u,float height) =>
            sandals.Floor.InverseTransformPoint(sandals.Contact(side,u,height));
        var across=(Sample(.75f,.014f)-Sample(.25f,.014f)).normalized;
        var up=(Sample(.5f,.014f)-Sample(0,.014f)).normalized;
        var forward=Vector3.Cross(across,up).normalized;
        if(forward.z*sandals.Forward<0) forward=-forward;
        float top=Mathf.Clamp(wardrobe.HemHeight(side)+.008f,.014f,.029f);
        for(int y=0;y<=Courses;y++)
        for(int x=0;x<=Columns;x++)
        {
            float u=(float)x/Columns, v=(float)y/Courses;
            float angle=(u-.5f)*Mathf.PI;
            var radial=up*Mathf.Cos(angle)+across*Mathf.Sin(angle);
            var point=Sample(.25f+.5f*u,Mathf.Lerp(.002f,top,v));
            // Turn the cloth down at the sides and round the leading edge
            // over the moving seam rather than laying a flat strip on top.
            float lip=4*v*(1-v);
            pocket[y*(Columns+1)+x]=point+radial*(.0032f+.003f*lip)+forward*(.004f*(1-v));
        }
        const int stride=YaeLooseCloth.Across+1;
        int lastRow=item.vertices.Length/stride-1;
        // Bring the trailing edge to the foot before the last folds relax.
        // A shrinking arc leaves space for the raised lip of the fitted cuff.
        float t=item.lift;
        float travel=Mathf.SmoothStep(0,1,t/.76f);
        var arc=new Vector3(0,.036f,.061f*sandals.Forward)*(4*travel*(1-travel));
        float slack=(1-Mathf.SmoothStep(0,1,t))*travel;
        for(int k=0;k<item.vertices.Length;k++)
        {
            float v=(k/stride)/(float)lastRow;
            float x=(k%stride)*(float)Columns/YaeLooseCloth.Across, y=v*Courses;
            int col=Mathf.Min(Columns-1,(int)x), row=Mathf.Min(Courses-1,(int)y);
            int a=row*(Columns+1)+col, b=a+Columns+1;
            var toe=Vector3.Lerp(Vector3.Lerp(pocket[a],pocket[a+1],x-col),
                                 Vector3.Lerp(pocket[b],pocket[b+1],x-col),y-row);
            // Move the whole bundle together. Only the folds lag behind,
            // so a long pickup path cannot pull one corner into a spike.
            float f=Mathf.SmoothStep(0,1,t/(.76f-.055f*v));
            float ripple=.5f+.5f*Mathf.Cos(19*v-4*t);
            var p=Vector3.Lerp(item.pickupCenter,toe,travel)+arc;
            p+=(item.pickup[k]-item.pickupCenter)*(1-f);
            p+=(up+forward)*((.009f+.009f*ripple)*slack);
            p.y=Mathf.Max(.0009f,p.y);
            item.vertices[k]=p;
        }
        if(item.lift>.7f) item.material.SetFloat(Transfer,Mathf.SmoothStep(0,1,(item.lift-.7f)/.3f));
        item.Upload();
    }

    // A stocking collapses to two touching layers. Sweep that doubled cloth from
    // the rounded toe to the elastic, turning it back over itself at each crease.
    // Each section gives a centre (mm) and the horizontal vector to its edge.
    static void Drape(Bundle item,int index)
    {
        var path=index==0 ? new (float x,float y,float z,float width,float skew)[] {
            (12, .6f,112,  9,  0), (12, 1,106, 25,  1), ( 9, 1, 87, 34,  5),
            ( 1, .6f, 52, 32, 10), (-9, 2, 29, 26,  8), (-18,1,  5, 32, -8),
            (-9, 1,-31, 41,  7), ( 2, 1,-70, 43, 19), ( 8, 4,-90, 42, 21),
            (11, 9,-82, 43, 23), (14,10,-54, 49, 26), (17, 7,-20, 43, 22),
            (13, 8, 12, 40, 16), ( 1,10, 32, 37, 11), (-3,14, 37, 40,  9),
            (-4,17, 29, 43,  6), (-6,15,  6, 49, -3), (-9,17,-19, 51,-23),
            (-7,17,-30, 52,-28), (-5,14,-32, 50,-29)
        } : new (float x,float y,float z,float width,float skew)[] {
            (-21, .6f, 85,  8,  0), (-20,1,79, 24,  3), (-16, 1, 60, 33, 11),
            ( -2,  1, 39, 33, 16), ( 11, 2, 15, 29, 10), (17, 1,-14, 32, -6),
            (  3,  1,-56, 41,-13), (-10, 2,-84, 43,-18), (-13, 7,-87, 42,-18),
            (-14, 10,-66, 48,-17), ( -7, 8,-28, 46,-15), ( 3, 9,  4, 44, -4),
            (  8,  7, 32, 43,  8), (  1,12, 42, 44, 13), (-7,15, 28, 46, 15),
            (-12, 16, -4, 42, 10), ( -6,15,-37, 38,  1), ( 3,19,-49, 42, -8),
            (  9, 23,-30, 43, -9), ( 11,22, -6, 40,-10), ( 4,19, 20, 45,-17),
            ( -4, 16, 44, 50,-23), ( -5,13, 52, 51,-25), (-6,11, 52, 50,-25)
        };
        const int across=YaeLooseCloth.Across, steps=YaeLooseCloth.RowsPerFold;
        int last=(path.Length-1)*steps, stride=across+1;
        var vertices=item.vertices=new Vector3[(last+1)*stride];
        var colors=new Color[vertices.Length];
        var uv=new Vector2[vertices.Length];
        var triangles=item.triangles=new int[last*across*6];
        Vector3 Point(int j,float u)
        {
            var p=path[Mathf.Clamp(j,0,path.Length-1)];
            return new Vector3(p.x+p.width*u,p.y,p.z+p.skew*u);
        }

        // A bend can be much shorter than the adjoining straight runs.
        // Space courses by relaxed length, leaving a little material in
        // each tight turn. Keep these UVs fixed as the simulation stretches.
        var length=new float[path.Length];
        for(int j=1;j<path.Length;j++)
            length[j]=length[j-1]+Vector3.Distance(Point(j,0),Point(j-1,0));
        int k=0;
        for(int j=0;j<=last;j++)
        {
            float v=j/(float)last;
            int row=j/steps;
            float t=j%steps/(float)steps;
            float along=Mathf.Lerp(length[row],length[Mathf.Min(row+1,path.Length-1)],t);
            float course=Mathf.Lerp(along/length[path.Length-1],v,.25f);
            float cuff=Mathf.SmoothStep(0,1,Mathf.InverseLerp(last-3*steps,last-2*steps,j));
            for(int i=0;i<=across;i++)
            {
                float u=2f*i/across-1;
                Vector3 a=Point(row-1,u), b=Point(row,u), c=Point(row+1,u), d=Point(row+2,u);
                Vector3 p=b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
                // Shared ripples in floor space let the upper laps follow the
                // cloth below. The unsupported edges fall lower under gravity.
                float phase=index*2.7f;
                float skew=Mathf.Sin(p.z*.049f+phase);
                p.x+=3.6f*skew+2.1f*Mathf.Sin(p.z*.128f+u*2.2f);
                p.z+=5.1f*Mathf.Sin(p.x*.082f+phase)+.12f*p.x*skew;
                float crease=Mathf.Sin(.129f*p.x+.052f*p.z+1.45f*skew+phase);
                float gathers=Mathf.Sin(.176f*p.z-.067f*p.x+1.2f*Mathf.Sin(.064f*p.x));
                float wave=.5f+.5f*Mathf.Sin(.061f*p.x-.052f*p.z+phase);
                float ridge=wave*(3+4*crease)+2.4f*gathers;
                float fine=Mathf.Sin(.27f*p.x+.135f*p.z+skew*2+phase);
                float edge=u*u*u*u;
                float lift=(Mathf.Max(0,3+ridge)+.9f*(1+fine)*wave)*Mathf.SmoothStep(.22f,1,v*3);
                float curl=cuff*(2.4f*crease-2.1f*edge);
                p.y=Mathf.Max(.15f,(p.y+lift+curl)*(1-.68f*edge));
                p.z+=cuff*(3.7f*crease+6*u*u);
                int at=j*stride+i;
                vertices[at]=p*.001f;
                float shade=Mathf.Clamp01(.68f+.017f*p.y+.10f*crease+.06f*gathers+.04f*fine);
                colors[at]=new Color(shade,cuff,0,edge);
                uv[at]=new Vector2(u*.5f+.5f,course);
                if(i==0 || j==0) continue;
                int prev=at-stride;
                triangles[k++]=prev-1; triangles[k++]=prev; triangles[k++]=at-1;
                triangles[k++]=prev; triangles[k++]=at; triangles[k++]=at-1;
            }
        }
        // Each centred sample spans two columns of a half circumference.
        // V is a fraction of the current stocking's material height.
        item.courses=new Vector4[vertices.Length];
        for(int j=0;j<=last;j++)
        {
            float dv=uv[Mathf.Min(last,j+1)*stride].y-uv[Mathf.Max(0,j-1)*stride].y;
            for(int i=0;i<=across;i++) colors[j*stride+i].b=dv/across;
        }
        item.mesh=new Mesh { name="Draped stocking",vertices=vertices,colors=colors,uv=uv,triangles=triangles };
        item.mesh.MarkDynamic();
    }

    public void Dispose()
    {
        foreach(var item in pair)
        {
            if(item.material) Object.Destroy(item.material);
            if(item.draw) Object.Destroy(item.draw.gameObject);
            if(item.mesh) Object.Destroy(item.mesh);
        }
    }
}
