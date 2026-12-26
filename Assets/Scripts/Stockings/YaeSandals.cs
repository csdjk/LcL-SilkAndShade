using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Each sandal is extracted once from the costume atlas. The same renderer,
// sole and straps follow the foot from the first frame through the whole slide.
internal sealed partial class YaeSandals : IDisposable, IStockingFloor
{
    const float ReleaseHeel=.19f, ClearPoint=.75f;
    sealed class Shoe
    {
        internal Quaternion yaw, mount;
        internal YaeFloorPhysics.Prop prop;
        internal Vector3 impulse, pickup, origin;
        internal Quaternion pickupRotation;
        internal float alignment;
        internal bool fitting;
        internal bool Free => prop!=null && prop.Free;
        internal Transform foot;
        internal Mesh mesh;
        internal MeshRenderer draw;
        internal Vector3[] shape, open, buffer;
        internal int[] triangles;
        internal float progress, goal, velocity;
        internal float displayed=-1;
        // Hold the shoe clear during a stocking return, preserving the user's choice.
        internal bool dressing,waitForCuff;
        internal float Target => dressing || waitForCuff ? 1 : goal;
        internal bool On => progress==0 && Target==0;
        internal bool Off => progress==1 && Target==1;
    }

    // Raycast the currently deformed mesh, including the sole and side
    // ornament. Comparing world ray distances preserves occlusion.
    internal static bool Hit(MeshRenderer draw,Vector3[] buffer,int[] triangles,Ray world,ref float nearest)
    {
        if(!draw.enabled || !draw.bounds.IntersectRay(world)) return false;
        return Hit(draw.transform,buffer,triangles,world,ref nearest);
    }

    internal static bool Hit(Transform placement,Vector3[] buffer,int[] triangles,Ray world,ref float nearest)
    {
        var inverse=placement.worldToLocalMatrix;
        var origin=inverse.MultiplyPoint3x4(world.origin);
        var direction=inverse.MultiplyVector(world.direction);
        bool found=false;
        for(int j=0;j<triangles.Length;j+=3)
        {
            Vector3 a=buffer[triangles[j]];
            Vector3 e=buffer[triangles[j+1]]-a, f=buffer[triangles[j+2]]-a;
            Vector3 h=Vector3.Cross(direction,f);
            float det=Vector3.Dot(e,h);
            if(Mathf.Abs(det)<1e-10f) continue;
            Vector3 s=origin-a;
            float u=Vector3.Dot(s,h)/det;
            if(u<0 || u>1) continue;
            Vector3 q=Vector3.Cross(s,e);
            float v=Vector3.Dot(direction,q)/det;
            if(v<0 || u+v>1) continue;
            float d=Vector3.Dot(f,q)/det;
            if(d<0 || d>nearest) continue;
            nearest=d;
            found=true;
        }
        return found;
    }

    readonly Shoe[] shoes={new Shoe(),new Shoe()};
    readonly Transform root;
    internal readonly Transform Floor;
    Transform IStockingFloor.Floor => Floor;
    float IStockingFloor.Forward => 1;
    bool IStockingFloor.MovingLegs => false;
    float IStockingFloor.ShoeTop(float side) => surface.fitted.ShoeTop(side);
    bool IStockingFloor.Unshod(float side) => surface.fitted.Unshod(side);
    Vector3 IStockingFloor.Contact(float side,float u,float height) => surface.fitted.Contact(side,u,height);
    readonly StockingSurface surface;
    readonly YaeHover hover;
    readonly Material material;
    static readonly int Focus=Shader.PropertyToID("_SandalFocus");
    internal readonly YaeFloorPhysics Physics;
    internal YaeAnklet Anklet { get; private set; }
    YaePickup grip;
    Vector3 handle;
    int active=-1;
    float distance;
    Vector2 forward, outward;
    bool highlighted;
    internal bool Moving => Physics.Moving || Anklet?.Moving==true || active>=0 || !shoes[0].On || !shoes[1].On;
    internal bool Finished => shoes[0].Off && shoes[1].Off;
    internal bool Settled => active<0 && (shoes[0].On || shoes[0].Off) && (shoes[1].On || shoes[1].Off);
    // The mesh stays detached during the return to the shoe-fitting position.
    internal bool Detached(int index) => shoes[index].progress==1;
    internal const float WornPoint=27.1f;
    internal static float WornYaw(int index) => index==0 ? 11 : -17;
    internal bool RemovingBoth => shoes[0].goal==1 && shoes[1].goal==1;

    internal YaeSandals(StockingSurface surface,Transform root,YaeHover hover)
    {
        this.surface=surface;
        this.root=root;
        Floor=new GameObject("Footwear floor").transform;
        Floor.SetParent(root,false);
        Physics=new YaeFloorPhysics(Floor);
        this.hover=hover;
        material=new Material(surface.body.renderer.sharedMaterials[surface.materialIndex]);
    }

    internal void BuildAnklet(int joint,Transform bone)
    {
        Anklet=new YaeAnklet(surface,joint,bone,Floor,material,Physics);
    }

    internal void PlaceFloor(Vector3 home)
    {
        // The actor turns with the display. Its vertical hover is independent of the floor.
        Floor.localPosition=Quaternion.Inverse(root.localRotation)*(home-root.localPosition)/root.localScale.y;
    }

    public float Support(Vector3 point) => Physics.Support(point);
    public void ClearLegs(Vector3[] points) => hover.ClearLegs(Floor,points);

    internal void Simulate(float dt)
    {
        Anklet?.Tick(dt);
        Physics.Tick(dt,Cloth);
    }

    internal YaeFloorPhysics.Prop ShoeProp(int index) => shoes[index].prop;
    internal YaeFoldedStockings Cloth => surface.fitted.Folded;

    float TargetDistance(int index,Camera camera,Vector2 pixel,bool ring,bool stocking)
    {
        float foot=hover.FootDistance(index,camera,pixel,stocking);
        return ring ? Mathf.Min(foot,Anklet.Distance(camera,pixel)) : foot;
    }

    internal bool NearFoot(int index,Camera camera,Vector2 pixel,float range,bool ring=false,bool stocking=false) =>
        TargetDistance(index,camera,pixel,ring,stocking)<=range;

    internal float CarryDepth(Camera camera)
    {
        float left=camera.WorldToScreenPoint(shoes[0].foot.position).z;
        float right=camera.WorldToScreenPoint(shoes[1].foot.position).z;
        return Mathf.Max(camera.nearClipPlane+.14f*root.lossyScale.y,Mathf.Min(left,right)-.25f*root.lossyScale.y);
    }

    internal bool InReach(int index,Camera camera,Vector2 pixel,bool ring,bool stocking)
    {
        float own=TargetDistance(index,camera,pixel,ring,stocking);
        float other=hover.FootDistance(1-index,camera,pixel);
        if(other<own && other<=1) return false;
        if(own<=1) return true;
        if(ring || stocking) return false;
        // A heel grip can leave the cursor just outside the foot even when
        // the shoe is underneath it. Check the carried mesh as well.
        Vector2 center=camera.WorldToScreenPoint(shoes[index].draw.bounds.center);
        return own<=1.75f && NearFoot(index,camera,center,.76f);
    }

    public void HoldForStocking(int index,bool hold,bool pause=false)
    {
        var shoe=shoes[index];
        shoe.dressing=hold;
        shoe.waitForCuff=pause && shoe.goal==0;
    }

    internal void SetCuff(float side,float height) => hover.SetCuff(side,height);

    public void ResumeShoe(int index) => shoes[index].waitForCuff=false;

    internal void Wear(int index)
    {
        ResumeShoe(index);
        shoes[index].prop.AwaitFitting();
        shoes[index].goal=0;
        Highlight(default);
    }

    internal bool TryPick(Ray ray,ref StockingSurface.Hit hit,bool onLeg)
    {
        float nearest=hit.hit ? Vector3.Distance(ray.origin,hit.world) : float.PositiveInfinity;
        int side=0;
        for(int i=0;i<2;i++)
        {
            var shoe=shoes[i];
            if(!shoe.dressing && !shoe.fitting && (shoe.On || shoe.Off) && Hit(shoe.draw,shoe.buffer,shoe.triangles,ray,ref nearest))
                side=i==0 ? -1 : 1;
        }
        int folded=surface.fitted.Folded.Pick(ray,ref nearest);
        if(Anklet!=null && Anklet.Pick(ray,ref nearest))
        {
            hit=new StockingSurface.Hit {hit=true,world=ray.GetPoint(nearest),anklet=true};
            return true;
        }
        if(folded!=0)
        {
            hit=new StockingSurface.Hit {hit=true,world=ray.GetPoint(nearest),foldedSide=folded};
            return true;
        }
        if(side==0)
        {
            // The material inside an open toe or between straps is also a
            // handle. A pull here must not start tearing the stocking.
            if(!onLeg || hit.hem) return false;
            side=Footwear.YaeLegSide(hit);
            if(hit.center.y>.114f || !shoes[side<0 ? 0 : 1].On) return false;
        }
        hit=new StockingSurface.Hit {hit=true,world=ray.GetPoint(nearest),sandalSide=side};
        return true;
    }

    internal int Pick(StockingSurface.Hit hit) => hit.sandalSide==0 ? -1 : hit.sandalSide<0 ? 0 : 1;

    internal bool Highlight(StockingSurface.Hit hit)
    {
        bool show=hit.anklet || Pick(hit)>=0;
        if(show || highlighted)
        {
            Vector4 focus=hit.world;
            focus.w=show ? 1/(root.lossyScale.y*root.lossyScale.y) : 0;
            material.SetVector(Focus,focus);
        }
        highlighted=show;
        return surface.fitted.Folded.Highlight(hit.foldedSide) || show;
    }

    internal void BuildShoe(int side,Transform foot,Transform[] bones,Vector3[] positions,Matrix4x4 toRoot,
        Color32[] colors,Vector4[] sourceTangents)
    {
        var body=surface.body;
        var shoe=shoes[side<0 ? 0 : 1];
        shoe.impulse=new Vector3(side*.15f,0,side<0 ? .2f : -.25f);
        shoe.yaw=Quaternion.Euler(0,side<0 ? 6 : -12,0);
        shoe.mount=Quaternion.Inverse(foot.rotation)*root.rotation*shoe.yaw;
        var inverse=Quaternion.Inverse(shoe.yaw);
        var ankle=root.InverseTransformPoint(foot.position);
        var lookup=new Dictionary<int,int>();
        var vertices=new List<Vector3>();
        var normals=new List<Vector3>();
        var tangents=new List<Vector4>();
        var uv=new List<Vector2>();
        var tint=new List<Color32>();
        var triangles=new List<int>();
        var loosen=new List<Vector3>();
        bool Belongs(int i)
        {
            if(positions[i].y>.12f || surface.bind[i].w!=0) return false;
            var joint=bones[body.weights[i].boneIndex0];
            return joint==foot || joint.IsChildOf(foot);
        }
        int Add(int i)
        {
            if(lookup.TryGetValue(i,out int index)) return index;
            index=vertices.Count;
            lookup.Add(i,index);
            var p=inverse*(positions[i]-ankle)-Pivot;
            var normal=inverse*toRoot.MultiplyVector(body.normals[i]).normalized;
            normals.Add(normal);
            int joint=body.weights[i].boneIndex0;
            var toActor=root.worldToLocalMatrix*bones[joint].localToWorldMatrix*body.poses[joint];
            var tangent=inverse*toActor.MultiplyVector(sourceTangents[i]).normalized;
            tangents.Add(new Vector4(tangent.x,tangent.y,tangent.z,sourceTangents[i].w));
            tint.Add(colors[i]);
            var tex=surface.uv[i];
            uv.Add(tex);
            // Fit the broad strap to the new instep even at rest. Raise the
            // original toe post above the closed pocket, keeping its braid.
            bool bridge=tex.x>.44f && tex.x<.55f && tex.y>.67f && tex.y<.71f;
            bool toeBand=tex.x>.93f && tex.y>.91f;
            Vector3 lift=Vector3.zero;
            if(bridge || toeBand)
            {
                lift=new Vector3(p.x*.61f,.016f,0)*Ease(0,.020f,p.y);
                if(bridge) lift.x+=Mathf.Sign(p.x)*.004f*Ease(.05f,.065f,-p.z)*Ease(.005f,.024f,p.y);
                if(toeBand && p.z>.005f) lift.y+=.017f;
            }
            else if(p.x*side>.020f && tex.x<.9f && ((tex.x<.2f && tex.y<.49f) || tex.y>.7f))
                lift.x=side*.012f*Ease(.005f,.027f,p.y);
            var fit=lift*.42f;
            if(toeBand && p.z>.005f) fit.y+=.008f;
            // Shorten the front platform without sliding the strap anchor.
            if(!toeBand && p.z>.003f) p.z=.003f+(p.z-.003f)*.59f;
            vertices.Add(p+fit);
            loosen.Add(lift-fit);
            return index;
        }
        var indices=body.triangles;
        for(int t=0;t<indices.Length;t+=3)
        {
            if(!Belongs(indices[t]) || !Belongs(indices[t+1]) || !Belongs(indices[t+2])) continue;
            triangles.Add(Add(indices[t]));
            triangles.Add(Add(indices[t+1]));
            triangles.Add(Add(indices[t+2]));
        }
        if(vertices.Count==0) throw new InvalidOperationException("Missing sandal on "+foot.name);
        var go=new GameObject(side<0 ? "Sandal L" : "Sandal R"){layer=body.renderer.gameObject.layer};
        shoe.foot=foot;
        go.transform.SetParent(foot,false);
        shoe.mesh=new Mesh {name=go.name};
        shoe.mesh.MarkDynamic();
        shoe.mesh.SetVertices(vertices);
        shoe.mesh.SetNormals(normals);
        shoe.mesh.SetTangents(tangents);
        shoe.mesh.SetColors(tint);
        shoe.mesh.SetUVs(0,uv);
        shoe.triangles=triangles.ToArray();
        shoe.mesh.SetTriangles(shoe.triangles,0);
        shoe.shape=vertices.ToArray();
        shoe.buffer=new Vector3[vertices.Count];
        shoe.open=loosen.ToArray();
        go.AddComponent<MeshFilter>().sharedMesh=shoe.mesh;
        shoe.draw=go.AddComponent<MeshRenderer>();
        shoe.draw.sharedMaterial=material;
    }

    internal void Begin(int index,Camera camera,Vector3 contact,YaePickup owner)
    {
        active=index;
        grip=owner;
        handle=shoes[index].draw.transform.InverseTransformPoint(contact);
        var screen=camera.WorldToScreenPoint(contact);
        Vector2 Project(Vector3 axis) => camera.WorldToScreenPoint(contact+root.TransformVector(axis*.17f))-screen;
        distance=Mathf.Clamp(Project(Vector3.up).magnitude,56,Mathf.Min(260,camera.pixelHeight*.30f));
        forward=Project(shoes[index].yaw*Vector3.forward);
        if(Mathf.Abs(forward.x)<distance*.18f) forward=Vector2.down;
        else forward.Normalize();
        outward=Project(index==0 ? Vector3.left : Vector3.right);
        if(Mathf.Abs(outward.x)<distance*.35f) outward=Vector2.zero;
        else outward.Normalize();
        Highlight(default);
    }

    internal void Drag(Vector2 delta)
    {
        if(active<0) return;
        float travel=Mathf.Max(-delta.y,Mathf.Max(Vector2.Dot(delta,forward),Vector2.Dot(delta,outward)));
        float pull=Mathf.Clamp01(travel/distance);
        shoes[active].goal=ClearPoint*pull+(1-ClearPoint)*Ease(.79f,1,pull);
    }

    internal void End(bool cancel,Vector3 impulse)
    {
        if(active<0) return;
        var shoe=shoes[active];
        shoe.goal=(!cancel && shoe.goal>=ClearPoint*.52f) ? 1 : 0;
        if(shoe.goal==1) shoe.impulse=impulse;
        grip=null;
        active=-1;
    }

    internal void SetGoal(bool bare)
    {
        grip=null;
        active=-1;
        foreach(var shoe in shoes)
        {
            shoe.waitForCuff=false;
            if(bare && shoe.fitting)
            {
                shoe.fitting=false;
                shoe.prop.Launch(Vector3.zero,Vector3.zero);
            }
            if(bare && shoe.Free && shoe.goal==0) shoe.prop.LetGo(Vector3.zero);
            shoe.goal=bare ? 1 : 0;
        }
        Highlight(default);
    }

    static float Ease(float a,float b,float p) => Mathf.SmoothStep(0,1,(p-a)/(b-a));

    internal void Tick(float dt,bool posing=false)
    {
        for(int i=0;i<shoes.Length;i++)
        {
            var shoe=shoes[i];
            // Align a returning sandal even while the hover pose is lowering.
            // The same transform then continues the fitted part of the slide.
            if(shoe.Free && shoe.Target==0)
            {
                shoe.pickup=shoe.draw.transform.localPosition;
                shoe.pickupRotation=shoe.draw.transform.localRotation;
                shoe.alignment=0;
                shoe.fitting=true;
                shoe.prop.Retrieve();
                Cloth.WakeAll();
            }
            if(shoe.fitting) shoe.alignment=Mathf.Min(1,shoe.alignment+Mathf.Min(dt,.05f)/.36f);
            if(posing && !shoe.fitting) continue;
            if(!posing && shoe.progress!=shoe.Target && dt>0)
            {
                float time=i==active ? .075f : .13f;
                // A small change of progress swings the whole leg during
                // lift-off. Keep that arc slower than the free sandal slide.
                float speed=Mathf.Lerp(1.2f,2.05f,Ease(.29f,.5f,shoe.progress));
                speed=Mathf.Lerp(speed,.87f,Ease(.68f,.79f,shoe.progress));
                shoe.progress=Mathf.Clamp01(Mathf.SmoothDamp(shoe.progress,shoe.Target,ref shoe.velocity,time,speed,Mathf.Min(dt,.05f)));
                if(shoe.fitting && shoe.alignment<1) shoe.progress=Mathf.Max(ClearPoint,shoe.progress);
                if(Mathf.Abs(shoe.progress-shoe.Target)<.001f)
                {
                    shoe.progress=shoe.Target;
                    shoe.velocity=0;
                }
            }
            float p=shoe.progress;
            float clear=Ease(.46f,.73f,p);
            float opening=Ease(0,ReleaseHeel,p);
            float bend=29*Ease(0,.36f,p)-(29-hover.FreeBend)*Ease(.7f,1,p);
            if(hover.Costume=="Furina") bend+=13*Ease(.15f,.40f,p)*(1-Ease(.56f,.77f,p));
            float point=Mathf.Lerp(hover.Point,hover.Original ? 23 : hover.Point,opening);
            if(hover.Costume=="Furina") point+=30*Ease(.255f,.38f,p);
            if(!posing) hover.Lift(i,bend,Mathf.Lerp(point,hover.FreePoint,clear),hover.Yaw(i)*(1-clear),1-Ease(.23f,.61f,p));
            if(shoe.displayed==p && !shoe.fitting) continue;
            shoe.displayed=p;
            if(!shoe.Free) Slide(shoe,i,p,clear,opening);
        }
        surface.fitted.SetClearance(new Vector2(Ease(.62f,1,shoes[0].progress),Ease(.62f,1,shoes[1].progress)));
    }

    static readonly Vector3 Pivot=new Vector3(0,-.105f,.085f);

    void Slide(Shoe shoe,int index,float p,float clear,float opening)
    {
        float peel=Ease(ReleaseHeel,.5f,p);
        float slide=Ease(.23f,.76f,p);
        const float release=.895f;
        bool carrying=index==active && p>=ClearPoint;
        float fall=carrying || shoe.fitting ? 0 : Ease(ClearPoint,1,Mathf.Min(release,p));
        float side=index==0 ? -1 : 1;
        var rotation=Quaternion.Euler(-19*peel-13*clear+32*fall,side*12*clear,side*9*clear*(1-fall));
        Vector3 offset=new Vector3(-side*.005f+side*.052f*clear,-.003f*opening-.009f*peel-.022f*clear,.166f*slide);
        offset.x+=side*.0015f*Ease(.29f,.44f,p)*(1-clear);
        Vector3 pivot=Pivot+offset;
        if(!hover.Original)
        {
            // Clear a closed counter before pulling the toe box forwards.
            float lift=Ease(.25f,.52f,p);
            pivot=shoe.origin+new Vector3(side*.055f*clear,-.095f*lift-.009f*clear,.186f*Ease(.23f,.76f,p));
            rotation=Quaternion.Euler(-10*peel-13*clear+23*fall,side*12*clear,side*9*clear*(1-fall));
            if(hover.Costume=="Furina")
            {
                // Open the boot around the ankle, tip it down and carry the
                // opening along the instep. Restore the cuff after the toes.
                float draw=Ease(.235f,.603f,p);
                pivot=shoe.origin+new Vector3(side*.055f*clear,-.222f*Ease(.23f,.54f,p),.094f*draw+.099f*clear);
                rotation=Quaternion.Euler(18*draw-31*clear+13*fall,side*12*clear,side*9*clear*(1-fall));
            }
            if(hover.Costume=="Raiden")
            {
                // Slide the open platform forward along the forefoot before
                // letting it fall; otherwise the V strap cuts across the toes.
                pivot=shoe.origin+new Vector3(side*.055f*clear,-.062f*Ease(.245f,.462f,p)-.025f*clear,.184f*Ease(.16f,.72f,p));
                rotation=Quaternion.Euler(-24*Ease(.18f,.40f,p)+24*fall,side*12*clear,side*9*clear*(1-fall));
            }
        }
        var prop=shoe.draw.transform;
        var parent=p>ClearPoint || carrying || shoe.fitting ? Floor : shoe.foot;
        if(prop.parent!=parent) prop.SetParent(parent,false);
        if(parent==Floor)
        {
            rotation=shoe.mount*rotation;
            pivot=shoe.mount*pivot;
            // Continue from the actual raised foot. Transfer the rigid mesh
            // to a floor-space pose only after the toes clear the strap.
            var from=Floor.InverseTransformPoint(shoe.foot.TransformPoint(pivot));
            var start=Quaternion.Inverse(Floor.rotation)*shoe.foot.rotation*rotation;
            // Only the clearance arc belongs to the rig. Past the outer
            // ankle, gravity and contact impulses take over completely.
            var exit=index==0 ? new Vector3(-.289f,0,.175f) : new Vector3(.322f,0,-.018f);
            rotation=Quaternion.Slerp(start,Quaternion.Euler(0,index==0 ? -51 : -13,0),fall);
            pivot=Vector3.Lerp(from,exit,fall);
            pivot.y=from.y*(1-fall*fall);
            if(shoe.fitting)
            {
                float f=Ease(0,1,shoe.alignment);
                rotation=Quaternion.Slerp(shoe.pickupRotation,start,f);
                pivot=Vector3.Lerp(shoe.pickup,from,f)+Vector3.up*(.15f*f*(1-f));
                if(shoe.alignment==1 && p<=ClearPoint) shoe.fitting=false;
            }
        }
        float floor=float.PositiveInfinity;
        float flex=opening*(1-Ease(.54f,.75f,p));
        for(int i=0;i<shoe.shape.Length;i++)
        {
            var v=shoe.buffer[i]=shoe.shape[i]+shoe.open[i]*flex;
            floor=Mathf.Min(floor,(rotation*v).y);
        }
        shoe.mesh.vertices=shoe.buffer;
        if(parent==Floor)
        {
            pivot.y=Mathf.Max(.001f-floor,pivot.y+(.001f-floor)*fall*fall);
        }
        else
        {
            pivot.y=Mathf.Max(pivot.y,.005f-root.InverseTransformPoint(parent.position).y-floor);
            rotation=shoe.mount*rotation;
            pivot=shoe.mount*pivot;
        }
        prop.localRotation=rotation;
        prop.localPosition=pivot;
        if(carrying || (p>=release && shoe.Target==1 && !shoe.fitting))
        {
            if(shoe.prop==null) shoe.prop=new YaeFloorPhysics.Prop(Physics,prop,shoe.buffer,false);
            if(carrying)
            {
                // The platform has cleared the toes. Transfer the very same
                // local grip to the rigid body without applying a throw.
                shoe.prop.Launch(Vector3.zero,Vector3.zero);
                grip.Carry(shoe.prop,pivot+rotation*handle);
                grip=null;
                active=-1;
                shoe.goal=1;
                return;
            }
            var hand=shoe.impulse;
            float force=hand.magnitude;
            var velocity=new Vector3(side*.47f+.95f*hand.x,.76f+.54f*force,side<0 ? -.21f : -.34f);
            velocity.z+=hand.z*.92f;
            var spin=new Vector3(-3-6*hand.z,-side*3+7*hand.x,-side*(4.4f+7*force));
            shoe.prop.Launch(velocity,spin);
        }
    }

    public void Dispose()
    {
        Physics.Dispose();
        Anklet?.Dispose();
        Object.Destroy(material);
        if(Floor) Object.Destroy(Floor.gameObject);
        foreach(var shoe in shoes)
        {
            if(shoe.draw) Object.Destroy(shoe.draw.gameObject);
            if(shoe.mesh) Object.Destroy(shoe.mesh);
        }
    }
}
