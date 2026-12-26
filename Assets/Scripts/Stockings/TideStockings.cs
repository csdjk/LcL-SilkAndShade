using System;
using System.Collections.Generic;
using UnityEngine;
using WuwaURP;

// A Tide foot has its own continuous course chart on the body and toe bridge.
// Only the loose fabric lives in the water plane's frame.
internal sealed class TideStockings : IStockingFloor, IDisposable
{
    internal const float FullTop = .79f;
    internal const float Tucked = .65f;
    readonly WuwaCamera rig;
    readonly Camera eye;
    readonly TideFootwear shoes;
    readonly Transform[] tips, ankles, calves;
    readonly Vector3[] toe = new Vector3[2], ankle = new Vector3[2], knee = new Vector3[2];
    readonly bool[] restoreShoe = new bool[2];
    readonly ToePocket[] pockets = new ToePocket[2];
    internal readonly YaeFoldedStockings Folded;
    StockingInteraction interaction;
    Wardrobe wardrobe => interaction?.wardrobe;
    YaePickup pickup;

    internal bool Held => pickup != null;
    internal bool Covered(int side) => Folded.Active && wardrobe.HemHeight(side)>0;
    public Transform Floor { get; }
    public float Forward => -1;
    public bool MovingLegs => true;
    public float ShoeTop(float side) => .178f;
    public float Support(Vector3 point) => shoes.Support(point);
    public bool Unshod(float side) => shoes.ClearForCloth(side);
    internal float Limit(float side) => Unshod(side) ? YaeStockings.Toe : ShoeTop(side);

    internal TideStockings(WuwaCamera rig, Camera eye, TideFootwear shoes,
        Transform rightKnee, Transform leftKnee, Vector4[] chart)
    {
        this.rig = rig;
        this.eye = eye;
        this.shoes = shoes;
        Floor = shoes.Floor;
        var rest = rig.actor.sharedMesh.vertices;
        var cap = rig.toeFabric.sharedMesh.vertices;
        for(int i=0; i<2; i++)
            supports[i] = new Underfoot(shoes.Body,rest,chart,rig.toeFabric,cap,i==0 ? -1 : 1);
        rig.tide.stockings = this;
        var water = rig.tide;
        tips = new[] { water.rightToe, water.leftToe };
        ankles = new[] { water.rightFoot, water.leftFoot };
        calves = new[] { rightKnee, leftKnee };
        Folded = new YaeFoldedStockings(this, rig.actor.gameObject.layer);
        rig.looseCloth = Folded;
        Prepare();
    }

    // Sample support directions once in the bind pose. The extremes use
    // the actual toe joints (each toe can curl independently on Fleurdelys).
    // During playback only the candidate vertices are transformed.
    sealed class Underfoot
    {
        readonly StockingSurface.Part body;
        readonly int[] skin;
        readonly Transform joint;
        readonly Vector3[] cap;

        static int[] Supports(List<int> ids,Vector3[] points)
        {
            var selected = new HashSet<int>();
            for (int roll=-4; roll<=4; roll++)
            for (int pitch=0; pitch<14; pitch++)
            {
                float angle = pitch*.10f-.05f;
                var down = new Vector3(.08f*roll,Mathf.Cos(angle),Mathf.Sin(angle));
                float low = float.PositiveInfinity;
                int at = -1;
                foreach (int k in ids)
                {
                    float h = Vector3.Dot(points[k],down);
                    if (h < low) { low=h; at=k; }
                }
                if (at<0) throw new InvalidOperationException("Missing Tide support points");
                selected.Add(at);
            }
            var result = new int[selected.Count];
            selected.CopyTo(result);
            return result;
        }

        internal Underfoot(StockingSurface.Part part,Vector3[] rest,Vector4[] chart,
            SkinnedMeshRenderer fabric,Vector3[] vertices,int side)
        {
            body = part;
            var ids = new List<int>();
            for (int k=0; k<chart.Length; k++)
                if (chart[k].w*side>.5f && chart[k].y<.065f) ids.Add(k);
            skin = Supports(ids,rest);
            ids.Clear();
            for (int k=0; k<vertices.Length; k++)
                if (vertices[k].x*side>0) ids.Add(k);
            int bone = side>0 ? 0 : 1;
            joint = fabric.bones[bone];
            var bind = fabric.sharedMesh.bindposes[bone];
            cap = Array.ConvertAll(Supports(ids,vertices),k=>bind.MultiplyPoint3x4(vertices[k]));
        }

        internal float Height(float coverage)
        {
            float low = float.PositiveInfinity;
            if (coverage<1)
                foreach (int id in skin) low = Mathf.Min(low,body.WorldVertex(id,false).y);
            if (coverage<=0) return low;
            var m = joint.localToWorldMatrix;
            float woven = float.PositiveInfinity;
            foreach (var v in cap)
                woven = Mathf.Min(woven,m.m10*v.x+m.m11*v.y+m.m12*v.z+m.m13);
            return coverage>=1 ? woven : Mathf.Lerp(low,woven,coverage);
        }
    }

    readonly Underfoot[] supports = new Underfoot[2];

    internal float SoleHeight(int side)
    {
        float hem = !Folded.Active ? 0 : wardrobe.HemHeight(side);
        return supports[side<0 ? 0 : 1].Height(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.008f,.026f,hem)));
    }

    internal void Bind(StockingInteraction owner) => interaction=owner;

    internal void Apply(MaterialPropertyBlock state) =>
        Folded.Apply(state != null ? wardrobe : null, state);

    internal YaeLooseCloth.Fold[][] Save() => Folded.SaveWardrobe();
    internal void Restore(YaeLooseCloth.Fold[][] memory) => Folded.RestoreWardrobe(memory);

    // A downward pull that reaches a fastened strap moves only that shoe
    // aside. When dressing an already shod foot, put it back over the fabric.
    internal bool PreparePull(float side, float target)
    {
        if (target >= ShoeTop(side) || Unshod(side)) return false;
        shoes.Open((int)Mathf.Sign(side));
        return true;
    }

    public void HoldForStocking(int i, bool hold, bool pause = false)
    {
        int side = i == 0 ? -1 : 1;
        if (hold && shoes.Worn(side))
        {
            restoreShoe[i] = true;
            shoes.Open(side);
        }
        if (!hold && !pause) ResumeShoe(i);
    }

    // Closing the clasp too soon would leave the moving cuff waiting
    // for an open shoe forever. Fulfil the request when the cuff clears.
    internal bool DeferFitting(int side)
    {
        int i = side < 0 ? 0 : 1;
        float height=!Folded.Active ? -1 : wardrobe.HemHeight(side);
        if (!Folded.Returning(i) && (height<0 || height>=ShoeTop(side))) return false;
        restoreShoe[i] = true;
        return true;
    }

    public void ResumeShoe(int i)
    {
        if (!restoreShoe[i]) return;
        restoreShoe[i] = false;
        int side = i == 0 ? -1 : 1;
        if (!shoes.Worn(side)) shoes.Toggle(side);
    }

    // Sample the same skinned toe envelope as the shader. Baking the lookup
    // once avoids searching all triangles for each of the 45 returning folds.
    sealed class ToePocket
    {
        const int Segments = 16, Rows = 10;
        const float Extent = .05f;
        readonly Vector3[] grid = new Vector3[Segments*(Rows+1)];
        readonly Transform joint;
        internal readonly Vector4 grip;

        internal ToePocket(SkinnedMeshRenderer bridge, int side)
        {
            var mesh = bridge.sharedMesh;
            var chart = new List<Vector4>();
            mesh.GetUVs(2, chart);
            int bone = side > 0 ? 0 : 1;
            joint = bridge.bones[bone];
            var bind = mesh.bindposes[bone];
            var rest = mesh.vertices;
            var best = new float[grid.Length];
            for (int i=0; i<best.Length; i++) best[i] = float.PositiveInfinity;
            float nearest=float.PositiveInfinity;
            for (int i=0; i<chart.Count; i++)
            {
                var point = chart[i];
                if (point.w*side < .5f) continue;
                float col = StockingDamage.U(point)*Segments;
                Vector3 local = bind.MultiplyPoint3x4(rest[i]);
                // The dorsal seam wraps at U=0. Start from the cap's actual
                // material coordinate so the pinch follows the same meridian.
                float score=Mathf.Abs(point.y-YaeStockings.ToePocket)+Mathf.Min(col,Segments-col)*.008f;
                if(score<nearest) { nearest=score; grip=point; }
                for (int x=0; x<Segments; x++)
                {
                    float dx = Mathf.Abs(col-x);
                    dx = Mathf.Min(dx, Segments-dx)*.007f;
                    for (int y=0; y<=Rows; y++)
                    {
                        float dy = (point.y-Extent*y/Rows)*1.65f;
                        float d = dx*dx+dy*dy;
                        int k = y*Segments+x;
                        if (d >= best[k]) continue;
                        best[k] = d;
                        grid[k] = local;
                    }
                }
            }
            if (float.IsInfinity(best[0])) throw new InvalidOperationException("Missing Tide toe coordinates");
        }

        internal Vector3 Sample(float u, float height)
        {
            float x = Mathf.Repeat(u,1)*Segments, y = Mathf.Clamp01(height/Extent)*Rows;
            int a = (int)x%Segments, b = (a+1)%Segments;
            int row = Mathf.Min((int)y,Rows-1);
            Vector3 Course(int r) => Vector3.Lerp(grid[r*Segments+a],grid[r*Segments+b],x-(int)x);
            return joint.TransformPoint(Vector3.Lerp(Course(row),Course(row+1),y-row));
        }
    }

    internal StockingSurface.Hit ToeGrip(int side)
    {
        var point=Contact(side,.5f,YaeStockings.ToePocket);
        var bind=pockets[side<0 ? 0 : 1].grip;
        bind.y=YaeStockings.ToePocket;
        return new StockingSurface.Hit {hit=true,hem=true,part=shoes.Body,world=point,bind=bind};
    }

    internal Vector3 ToePoint(float side, float u, float height)
    {
        int i = side < 0 ? 0 : 1;
        pockets[i] ??= new ToePocket(rig.toeFabric, i == 0 ? -1 : 1);
        return pockets[i].Sample(u,height);
    }

    // In the shared cloth convention 0.5 faces up. Tide's seam runs there.
    public Vector3 Contact(float side, float u, float height) => ToePoint(side,1.5f-u,height);

    internal void Prepare()
    {
        Vector3 origin = rig.actor.transform.position;
        origin.y = rig.tide.transform.position.y;
        Floor.position = origin;
        for (int i=0; i<2; i++)
        {
            var tip = Floor.InverseTransformPoint(tips[i].position);
            var joint = Floor.InverseTransformPoint(ankles[i].position);
            var leg = Floor.InverseTransformPoint(calves[i].position);
            tip += (tip-joint).normalized*.012f;
            // Idle motion can reach a resting pile even with no pointer
            // input. Only wake loose items close to the moving limb.
            if (toe[i]!=tip || ankle[i]!=joint) WakeAlong(tip,joint,.042f);
            if (ankle[i]!=joint || knee[i]!=leg) WakeAlong(joint,leg,.061f);
            toe[i] = tip;
            ankle[i] = joint;
            knee[i] = leg;
        }
    }

    void WakeAlong(Vector3 start, Vector3 end, float radius)
    {
        var area = new Bounds(start, Vector3.zero);
        area.Encapsulate(end);
        area.Expand(2*radius);
        Folded.WakeAt(area);
        shoes.WakeAt(area);
    }

    internal void GuardShoes(YaeFloorPhysics physics)
    {
        for (int i=0; i<2; i++)
        {
            physics.SetLeg(2*i,toe[i],ankle[i],.035f);
            physics.SetLeg(2*i+1,ankle[i],knee[i],.043f);
        }
    }

    public void ClearLegs(Vector3[] points)
    {
        for (int i=0; i<2; i++)
        {
            Clear(points,toe[i],ankle[i],.042f,.033f);
            Clear(points,ankle[i],knee[i],.034f,.061f);
        }
    }

    static void Clear(Vector3[] points, Vector3 a, Vector3 b, float start, float end)
    {
        var axis = b-a;
        float scale = 1/Mathf.Max(1e-7f,axis.sqrMagnitude);
        for (int j=0; j<points.Length; j++)
        {
            float t = Mathf.Clamp01(Vector3.Dot(points[j]-a,axis)*scale);
            var center = a+axis*t;
            var d = points[j]-center;
            float radius = Mathf.Lerp(start,end,t);
            if (d.sqrMagnitude < radius*radius) points[j] = center+d.normalized*radius;
        }
    }

    internal StockingSurface.Hit Pick(Ray ray, StockingSurface.Hit hit)
    {
        if (!Folded.Active) return hit;
        float distance = hit.hit ? Vector3.Distance(ray.origin, hit.world) : float.PositiveInfinity;
        int side = Folded.Pick(ray,ref distance);
        if (side == 0) return hit;
        return new StockingSurface.Hit { hit = true, foldedSide = side, world = ray.GetPoint(distance) };
    }

    internal void Begin(StockingSurface.Hit hit) => pickup=new YaePickup(interaction,eye,hit);

    internal void TakeOff(int i, Vector2 pixel) => pickup=Folded.TakeOff(interaction,eye,i,pixel);

    // Use only the toe pocket as the target. A throw over the knee should
    // stay in the hand. Resolve crossed feet against the visible leg.
    float ToeDistance(int i,Vector2 pixel)
    {
        var tip=tips[i].position;
        Vector2 start=eye.WorldToScreenPoint(tip);
        Vector2 end=eye.WorldToScreenPoint(Contact(i==0 ? -1 : 1,.5f,YaeStockings.ToePocket));
        var span=end-start;
        float t=Mathf.Clamp01(Vector2.Dot(pixel-start,span)/Mathf.Max(1,span.sqrMagnitude));
        Vector2 edge=eye.WorldToScreenPoint(tip+eye.transform.right*.046f);
        return Vector2.Distance(pixel,start+t*span)/Mathf.Max(16,Vector2.Distance(start,edge));
    }

    internal bool NearToe(int i,Vector2 pixel,float range) => ToeDistance(i,pixel)<=range;

    internal Vector4 LegAt(Vector2 pixel) => interaction.PickLeg(pixel).bind;

    internal bool CanCatch(int i,Vector2 pixel)
    {
        float distance=ToeDistance(i,pixel);
        if(distance>1) return false;
        var leg=LegAt(pixel);
        if(Mathf.Abs(leg.w)>.5f) return leg.y<.15f && (leg.w>0)==(i==1);
        return distance<=ToeDistance(1-i,pixel);
    }

    internal float CarryDepth(float z, float radius)
    {
        for (int i=0; i<2; i++)
        {
            z = Mathf.Min(z,eye.WorldToScreenPoint(tips[i].position).z-radius);
            z = Mathf.Min(z,eye.WorldToScreenPoint(ankles[i].position).z-radius);
            z = Mathf.Min(z,eye.WorldToScreenPoint(calves[i].position).z-radius);
        }
        return Mathf.Max(eye.nearClipPlane+radius,z);
    }

    internal void Drag(Vector2 pixel, Vector2 travel, bool moved, bool pressed, bool ui)
    {
        float dt=Time.captureDeltaTime>0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        pickup.Move(pixel,moved ? travel : Vector2.zero,0,ui,dt);
        if(!pressed) pickup.Release(pixel,ui);
        if(pickup.CaughtToe)
        {
            // CatchToe already began a hem pull on this press. The up event
            // can coincide with the catch, including a coalesced touch.
            if(!pressed) interaction.Drag(pixel,false);
            pickup=null;
        }
        else if(!pressed) pickup=null;
    }

    internal void Cancel()
    {
        pickup?.Drop(Vector3.zero);
        pickup=null;
        Folded.Highlight(0);
    }

    internal void UpdateContacts()
    {
        for (int i=0; i<2; i++)
        {
            var draw = Folded.Renderer(i);
            Vector3? point = null;
            if (draw && draw.enabled)
            {
                var bounds = draw.bounds;
                var p = bounds.center;
                p.y = bounds.min.y;
                point = p;
            }
            rig.tide.SetStocking(i == 0 ? -1 : 1,point);
        }
    }

    public void Dispose()
    {
        if (rig && rig.looseCloth == Folded) rig.looseCloth = null;
        Folded.Dispose();
        if (rig && rig.tide && rig.tide.stockings == this) rig.tide.stockings = null;
    }
}
