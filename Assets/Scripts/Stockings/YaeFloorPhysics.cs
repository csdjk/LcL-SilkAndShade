using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Physics runs in metres relative to the display floor. The real scene can
// turn, zoom or float without imparting fictitious impulses to loose items.
internal sealed class YaeFloorPhysics : IDisposable
{
    const float Step=1f/120, Width=.58f, Depth=.38f;
    readonly List<Prop> props=new List<Prop>(3);
    readonly Scene scene;
    readonly PhysicsScene physics;
    readonly PhysicMaterial finish;
    readonly List<Collider> rails=new List<Collider>(4);
    float time;
    internal bool Moving { get; private set; }

    internal YaeFloorPhysics(Transform floor)
    {
        scene=SceneManager.CreateScene("Footwear "+floor.GetInstanceID(),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        physics=scene.GetPhysicsScene();
        finish=new PhysicMaterial("Footwear contact")
        {
            staticFriction=.65f,dynamicFriction=.48f,bounciness=.28f,
            bounceCombine=PhysicMaterialCombine.Maximum
        };
        var stage=Proxy("Stage");
        BoxCollider Box(Vector3 center,Vector3 size)
        {
            var box=stage.AddComponent<BoxCollider>();
            box.center=center;
            box.size=size;
            Contact(box);
            return box;
        }
        Box(Vector3.down*.05f,new Vector3(12,.1f,12));
        // Keep throws recoverable just inside the viewer's usable floor.
        for(int sign=-1;sign<=1;sign+=2)
        {
            rails.Add(Box(new Vector3(sign*(Width+.04f),1.5f,0),new Vector3(.08f,3.2f,2)));
            rails.Add(Box(new Vector3(0,1.5f,sign*(Depth+.04f)),new Vector3(2,3.2f,.08f)));
        }
    }

    GameObject Proxy(string name)
    {
        var go=new GameObject(name);
        SceneManager.MoveGameObjectToScene(go,scene);
        return go;
    }

    void Contact(Collider c)
    {
        c.contactOffset=.00065f;
        c.sharedMaterial=finish;
    }

    // Optional moving obstacles for viewers where the stage animation
    // crosses a loose prop. They belong to this isolated physics scene.
    CapsuleCollider[] legs;
    internal void SetLeg(int index,Vector3 start,Vector3 end,float radius)
    {
        legs ??= new CapsuleCollider[4];
        var capsule=legs[index];
        if(!capsule)
        {
            var go=Proxy("Lower leg contact");
            var rigid=go.AddComponent<Rigidbody>();
            rigid.isKinematic=true;
            rigid.useGravity=false;
            capsule=legs[index]=go.AddComponent<CapsuleCollider>();
            capsule.radius=radius;
            Contact(capsule);
        }
        var span=end-start;
        capsule.height=span.magnitude+2*radius;
        var body=capsule.attachedRigidbody;
        body.position=(start+end)*.5f;
        body.rotation=Quaternion.FromToRotation(Vector3.up,span);
    }

    internal sealed class Prop
    {
        readonly Transform display;
        readonly Rigidbody body;
        readonly Collider[] colliders;
        readonly Vector3[] shape;
        readonly float contactSkin;
        readonly List<Collider> rails;
        bool outside;
        Vector3 localGrip, target;
        Bounds bounds;
        internal bool Held { get; private set; }
        internal bool Free {get; private set;}
        internal Vector3 ContactPoint {get; private set;}

        internal Prop(YaeFloorPhysics world,Transform display,Vector3[] shape,bool ring)
        {
            this.display=display;
            this.shape=shape;
            rails=world.rails;
            contactSkin=ring ? .0038f : 0;
            var go=world.Proxy(display.name);
            go.SetActive(false);
            if(ring)
            {
                // Rounded contacts follow the actual cord and pendant. Leave
                // the centre open so a sandal can catch the edge of the loop.
                var beads=new List<Vector3>();
                const float radius=.0047f;
                foreach(var point in shape)
                {
                    bool covered=false;
                    foreach(var bead in beads)
                        if((bead-point).sqrMagnitude<radius*radius*2) { covered=true; break; }
                    if(covered) continue;
                    beads.Add(point);
                    var ball=go.AddComponent<SphereCollider>();
                    ball.center=point;
                    ball.radius=radius;
                    world.Contact(ball);
                }
            }
            else
            {
                // Cook the hull only once, after the strap is clear of the foot.
                var hull=go.AddComponent<MeshCollider>();
                hull.convex=true;
                hull.sharedMesh=display.GetComponent<MeshFilter>().sharedMesh;
                world.Contact(hull);
            }
            colliders=go.GetComponents<Collider>();
            body=go.AddComponent<Rigidbody>();
            body.mass=ring ? .055f : .21f;
            body.maxAngularVelocity=38;
            body.angularDrag=ring ? 1.55f : .98f;
            body.drag=.28f;
            body.solverIterations=12;
            body.solverVelocityIterations=5;
            body.sleepThreshold=.0012f;
            world.props.Add(this);
        }

        internal void Launch(Vector3 velocity,Vector3 spin)
        {
            Free=true;
            body.maxAngularVelocity=38;
            body.transform.SetPositionAndRotation(display.localPosition,display.localRotation);
            body.gameObject.SetActive(true);
            body.position=display.localPosition;
            body.rotation=display.localRotation;
            body.velocity=velocity;
            body.angularVelocity=spin;
            body.WakeUp();
        }

        internal void WakeAt(Bounds area)
        {
            if(Free && body && body.IsSleeping() && bounds.Intersects(area)) body.WakeUp();
        }

        internal void Retrieve(YaeFoldedStockings cloth=null)
        {
            // A sleeping sheet can be lying on the shoe even when neither
            // has moved. Removing that support bypasses the next Sync.
            if(Free) cloth?.WakeAt(bounds);
            if(outside) PassRails(false);
            Held=false;
            Free=false;
            body.gameObject.SetActive(false);
        }

        internal void Grab(Vector3 point)
        {
            localGrip=Quaternion.Inverse(display.localRotation)*(point-display.localPosition);
            target=point;
            Held=true;
            body.maxAngularVelocity=14;
            body.WakeUp();
        }

        internal void Move(Vector3 point)
        {
            target=point;
            if(!outside && (Mathf.Abs(point.x)>.48f || Mathf.Abs(point.z)>.28f))
                PassRails(true);
        }

        // The edge keeps thrown props within reach. A hand can carry a
        // prop beyond it. Ease it back inside on release, without warping.
        void PassRails(bool pass)
        {
            outside=pass;
            foreach(var wall in rails)
            foreach(var part in colliders) Physics.IgnoreCollision(part,wall,pass);
        }

        internal void LetGo(Vector3 velocity)
        {
            Held=false;
            // The local physics scene can unload before the camera receives
            // its final cancellation on shutdown.
            if(!Free || !body) return;
            body.maxAngularVelocity=38;
            body.velocity=Vector3.ClampMagnitude(velocity+.18f*body.velocity,2.35f);
            var arm=body.rotation*(localGrip-body.centerOfMass);
            body.angularVelocity=Vector3.ClampMagnitude(body.angularVelocity*.55f+
                Vector3.Cross(arm,velocity)/Mathf.Max(.003f,arm.sqrMagnitude),27);
            body.WakeUp();
        }

        internal void AwaitFitting()
        {
            // Keep a carried shoe at its release point while the leg lowers.
            Held=false;
            body.Sleep();
        }

        internal bool Awake => Free && body && (Held || outside || !body.IsSleeping());

        internal void Constrain()
        {
            if(!Free) return;
            if(outside && !Held)
            {
                var b=colliders[0].bounds;
                for(int i=1;i<colliders.Length;i++) b.Encapsulate(colliders[i].bounds);
                if(Mathf.Abs(b.center.x)+b.extents.x<Width && Mathf.Abs(b.center.z)+b.extents.z<Depth)
                    PassRails(false);
                else
                {
                    var v=body.velocity;
                    var pull=Vector3.ClampMagnitude(new Vector3(
                        Mathf.Clamp(b.center.x,-.41f,.41f)-b.center.x,0,
                        Mathf.Clamp(b.center.z,-.21f,.21f)-b.center.z)*9,2.4f);
                    pull.y=v.y;
                    body.velocity=Vector3.MoveTowards(v,pull,Step*24);
                }
            }
            if(!Held) return;
            // A damped spring acts at the picked point. The free end is
            // allowed to swing under gravity instead of following rigidly.
            var point=body.position+body.rotation*localGrip;
            var arm=point-body.worldCenterOfMass;
            var error=target-point;
            var drive=Vector3.ClampMagnitude(error*43,2.45f)-body.GetPointVelocity(point);
            var impulse=drive*(.64f/(1+arm.sqrMagnitude*240));
            // The hand can already be far past the toes when the strap
            // clears. Limit acceleration as well as speed at the hand-off.
            impulse=Vector3.ClampMagnitude(impulse,.36f);
            body.AddForceAtPosition(impulse,point,ForceMode.VelocityChange);
            body.angularVelocity*=.87f;
        }

        internal void Sync(YaeFoldedStockings cloth)
        {
            if(!Free) return;
            var rotation=body.rotation;
            var position=body.position;
            float bottom=float.PositiveInfinity;
            for(int i=0;i<shape.Length;i++) bottom=Mathf.Min(bottom,(rotation*shape[i]).y);
            position.y=Mathf.Max(position.y-contactSkin,.0006f-bottom);
            ContactPoint=position+Vector3.up*bottom;
            bool moved=(display.localPosition-position).sqrMagnitude>1e-10f || display.localRotation!=rotation;
            display.localRotation=rotation;
            display.localPosition=position;
            if(!moved || cloth==null) return;
            if(bounds.size!=Vector3.zero) cloth.WakeAt(bounds);
            bounds=colliders[0].bounds;
            for(int i=1;i<colliders.Length;i++) bounds.Encapsulate(colliders[i].bounds);
            cloth.WakeAt(bounds);
        }

        internal float Surface(Vector3 p)
        {
            if(!Free || Held || p.y<bounds.min.y-.02f || p.y>bounds.max.y+.035f ||
               Mathf.Abs(p.x-bounds.center.x)>bounds.extents.x || Mathf.Abs(p.z-bounds.center.z)>bounds.extents.z) return 0;
            float height=bounds.max.y+.01f;
            var ray=new Ray(new Vector3(p.x,height,p.z),Vector3.down);
            float support=0;
            foreach(var c in colliders)
                if(c.Raycast(ray,out var hit,height)) support=Mathf.Max(support,hit.point.y);
            // A descending shoe must not teleport cloth already beneath it.
            return support<=p.y+.033f ? support : 0;
        }
    }

    internal void Tick(float dt,YaeFoldedStockings cloth)
    {
        if(dt<=0) return;
        Moving=false;
        foreach(var p in props) Moving|=p.Awake;
        if(!Moving) return;
        time+=Mathf.Min(.05f,dt);
        while(time>=Step)
        {
            foreach(var p in props) p.Constrain();
            physics.Simulate(Step);
            time-=Step;
        }
        foreach(var p in props) p.Sync(cloth);
    }

    internal float Support(Vector3 point)
    {
        float h=0;
        foreach(var prop in props) h=Mathf.Max(h,prop.Surface(point));
        return h;
    }

    public void Dispose()
    {
        if(scene.isLoaded && Application.isPlaying) SceneManager.UnloadSceneAsync(scene);
        Object.Destroy(finish);
    }
}
