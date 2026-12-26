using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Each sandal is weighted to a disjoint set of joints. While it slips off,
// blend just those joints from the animated pose into a rigid shoe frame.
// The compact mesh below is for contact and picking only.
internal sealed partial class TideFootwear
{
    readonly Transform floor;
    readonly Transform[] skinBones;
    readonly Sandal[] shoes;
    YaeFloorPhysics physics;
    Sandal held;
    Camera eye;
    Vector2 pointer;
    float dragDistance, depth;
    YaeThrow hand;
    bool fromFloor, moved;

    Sandal For(float side) => side>0 ? shoes[shoes.Length-1] : Anklet ? null : shoes[0];
    internal int Removed => (For(-1)?.off == true ? 1 : 0) | (For(1).off ? 2 : 0);
    internal bool Held => held != null;
    internal Transform Floor => floor;
    internal float Support(Vector3 point) => physics?.Support(point) ?? 0;
    internal void WakeAt(Bounds area)
    {
        foreach (var shoe in shoes) shoe.prop?.WakeAt(area);
    }

    internal bool ClearForCloth(float side)
    {
        var shoe = For(side);
        return shoe == null || (shoe.off && shoe.phase >= .78f);
    }
    internal void Open(int side)
    {
        var shoe = For(side);
        if (shoe != null && !shoe.off) shoe.SetOff(true);
    }
    internal bool Worn(int side) => For(side)?.off == false;

    // Each shoe projects beyond its toe. Only separate the two tips as
    // they pass one another, fading out continuously when both are loose.
    internal float ToeClearance()
    {
        var water = rig.tide;
        float gap = Vector3.Distance(water.leftToe.position,water.rightToe.position);
        float worn = 1-Mathf.Min(For(1).phase,For(-1).phase);
        return .0066f*worn*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.062f,.108f,gap));
    }

    internal float Opening(int side)
    {
        float p = For(side).phase;
        return Mathf.SmoothStep(0,1,p/.24f)*Mathf.SmoothStep(0,1,(1-p)/.29f);
    }

    // Loose items are stored in stage coordinates. Returning to the actor
    // should not throw the shoes again or exchange left and right.
    internal readonly struct Memory
    {
        internal readonly int removed;
        internal readonly Pose? first, second;

        internal Memory(TideFootwear source)
        {
            removed = source.Removed;
            first = source.For(-1)?.LoosePose;
            second = source.For(1).LoosePose;
        }
    }

    sealed class Sandal
    {
        readonly TideFootwear owner;
        readonly Transform ankle;
        readonly Matrix4x4 ankleBind;
        readonly Vector3 center;
        readonly int[] faces, triangles;
        readonly Vector3[] shape;
        readonly List<(int id, Transform source, Transform copy, Vector3 offset, Quaternion rotation)> joints = new();
        internal readonly Mesh mesh;
        internal readonly Transform display;
        internal readonly int side;
        internal YaeFloorPhysics.Prop prop;
        internal bool off;
        internal float pull;
        internal Vector3 impulse;
        internal float phase;
        bool separated, returning;
        float openWeight, fitWeight = -1;
        Vector3 pickup;
        Quaternion pickupRotation;

        internal Sandal(TideFootwear owner, int side, Vector3[] contact)
        {
            this.owner = owner;
            this.side = side;
            display = new GameObject(owner.Anklet ? "Anklet L" : side < 0 ? "Sandal A" : "Sandal B").transform;
            display.SetParent(owner.floor, false);
            var body = owner.Body;
            var indices = new List<int>();
            var selection = new List<int>();
            var points = new List<Vector3>();
            var remap = new Dictionary<int,int>();
            var used = new HashSet<int>();
            for (int f = 0; f < owner.shoeFaces.Length; f++)
            {
                if (owner.shoeFaces[f] != side) continue;
                selection.Add(f);
                for (int k = 0; k < 3; k++)
                {
                    int original = body.triangles[3*f + k];
                    if (!remap.TryGetValue(original, out int local))
                    {
                        local = points.Count;
                        remap.Add(original,local);
                        points.Add(contact[original]);
                        BoneWeight w = body.weights[original];
                        used.Add(w.boneIndex0);
                        if (w.weight1 > 0) used.Add(w.boneIndex1);
                        if (w.weight2 > 0) used.Add(w.boneIndex2);
                        if (w.weight3 > 0) used.Add(w.boneIndex3);
                    }
                    indices.Add(local);
                }
            }
            if (points.Count == 0) throw new InvalidDataException("Empty sandal on side " + side);
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            center = bounds.center;
            faces = selection.ToArray();
            triangles = indices.ToArray();
            shape = points.ToArray();
            for (int i = 0; i < shape.Length; i++) shape[i] -= center;
            mesh = new Mesh { name = display.name + " contact", vertices = shape, triangles = triangles };
            display.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            foreach (int id in used)
            {
                var source = owner.skinBones[id];
                var bind = body.poses[id].inverse;
                if (bind.m03 * side <= 0) throw new InvalidDataException("Sandal joint crosses sides: " + source.name);
                var copy = new GameObject(source.name + " grip").transform;
                copy.SetParent(display, false);
                joints.Add((id, source, copy, (Vector3)bind.GetColumn(3) - center, bind.rotation));
                if (owner.Anklet ? source.name == ThornJoint : source.name.EndsWith("Foot", StringComparison.Ordinal))
                {
                    ankle = source;
                    ankleBind = body.poses[id];
                }
            }
            if (!ankle) throw new InvalidDataException("Missing sandal ankle joint");
        }

        internal Vector3 WornCenter => ankle.TransformPoint(ankleBind.MultiplyPoint3x4(center));

        internal Pose? LoosePose => prop != null && prop.Free
            ? new Pose(display.localPosition,display.localRotation) : (Pose?)null;

        internal bool Hit(Ray ray, ref float distance)
        {
            if (prop == null || !prop.Free) return false;
            var local = new Ray(display.InverseTransformPoint(ray.origin), display.InverseTransformVector(ray.direction));
            return mesh.bounds.IntersectRay(local) && YaeSandals.Hit(display,shape,triangles,ray,ref distance);
        }

        internal void Consider(ref StockingSurface.FloorGrip grip)
        {
            if (prop != null && prop.Free) grip.Consider(display,mesh,shape,side,true);
        }

        internal void ConsiderClasp(ref StockingSurface.FloorGrip grip)
        {
            if (off || separated) return;
            var placement = ankle.localToWorldMatrix*ankleBind*Matrix4x4.Translate(center);
            grip.Consider(placement,mesh,shape,side,true);
        }

        void Separate(bool value)
        {
            if (separated == value) return;
            separated = value;
            foreach (var joint in joints) owner.skinBones[joint.id] = value ? joint.copy : joint.source;
            owner.sandals.bones = owner.skinBones;
            foreach (int face in faces) owner.hiddenFaces[face] = value;
            owner.Body.hiddenTriangles = value || owner.For(-side)?.separated == true ? owner.hiddenFaces : null;
        }

        internal void SetOff(bool remove)
        {
            if (!remove && owner.rig.tide.stockings.DeferFitting(side)) return;
            off = remove;
            if (!remove) impulse = Vector3.zero;
            pull = remove ? 1 : 0;
            if (!remove && prop != null && prop.Free)
            {
                pickup = display.localPosition;
                pickupRotation = display.localRotation;
                returning = true;
                prop.Retrieve(owner.rig.looseCloth);
            }
        }

        internal void FitBand(bool covered)
        {
            // Even the bare toe loop needs a little give as it slips past
            // the widest part of the toe. The full knit uses the wide band.
            // The two toe joints point at slightly different angles.
            float give = side < 0 ? .0225f : .014f;
            float fit = covered ? Mathf.SmoothStep(1,0,Mathf.InverseLerp(.43f,.68f,phase))
                : give*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.205f,.285f,phase))
                      *Mathf.SmoothStep(1,0,Mathf.InverseLerp(.327f,.432f,phase));
            if (fitWeight == fit) return;
            fitWeight = fit;
            int i = side<0 ? 0 : 1;
            owner.sandals.SetBlendShapeWeight(2+i,100*fit);
            // A drag must land on the visible band, even when
            // the player chose a style that spans all five toes.
            if (fit == 0 || fit == 1)
                foreach (var p in owner.toeBands[i]) owner.Body.SetSandalPoint(p.id,fit==1 ? p.strap : p.loop);
        }

        void OpenBands(float weight)
        {
            if (openWeight == weight) return;
            openWeight = weight;
            owner.sandals.SetBlendShapeWeight(owner.Anklet || side<0 ? 0 : 1,weight*100);
        }

        internal void Tick(float dt, Pose? saved = null)
        {
            if (prop != null && prop.Free) return;
            phase = Mathf.MoveTowards(phase,pull,dt / (returning ? .48f : .46f));
            Separate(phase > 0);
            if (!separated)
            {
                OpenBands(0);
                returning = false;
                return;
            }

            var floor = owner.floor;
            var foot = floor.InverseTransformPoint(WornCenter);
            var worn = Quaternion.Inverse(floor.rotation) * ankle.rotation * ankleBind.rotation;
            float Ease(float start, float end) =>
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start,end,phase));
            float slide, swing;
            Vector3 exit, leave;
            Quaternion tilt, turn;
            if (owner.Anklet)
            {
                // Slide sideways through the open inner clasp. Do not lower
                // a closed ring over the heel, or lift the supporting foot.
                OpenBands(Ease(0,.25f)*(1-Ease(.65f,.92f)));
                slide = Ease(.24f,.66f);
                swing = Ease(.66f,1);
                tilt = Quaternion.identity;
                exit = foot + worn*(Vector3.right*(.114f*slide));
                leave = foot + new Vector3(.165f,-.040f,-.065f);
                leave.y = Mathf.Max(.064f,leave.y);
                turn = Quaternion.Euler(8,-25,12);
            }
            else
            {
                float open = Ease(0,.30f)*(1-Ease(.63f,.92f));
                OpenBands(open);
                // Lower the heel around the toe ring and slide that loop off the
                // end of the toe. A pure downward translation would cut the ring
                // through the foot and jam the raised arch against the ball.
                slide = Ease(.21f,.43f);
                float clear = Ease(.40f,.67f);
                swing = Ease(.64f,1);
                var pivot = new Vector3(side*.0333f,.023f,-.02f)-center;
                float pitch = Mathf.Asin(Mathf.Clamp((worn*Vector3.forward).y,-1,1))*Mathf.Rad2Deg;
                tilt = Quaternion.AngleAxis(18*slide + Mathf.Max(9,pitch-18)*clear,Vector3.right);
                // On a steeply pointed foot the late travel must level out
                // before reaching the water, or the heel rebounds into the arch.
                var heading = Quaternion.AngleAxis(Mathf.Max(0,pitch-27)*Ease(.495f,.67f),Vector3.right);
                var shift = Vector3.back*(.034f*slide) + heading*new Vector3(0,-.048f*clear,-.133f*clear);
                exit = foot + worn*(shift + pivot - tilt*pivot);
                leave = foot+new Vector3(side*.16f,-.074f,-.18f);
                leave.y = Mathf.Max(mesh.bounds.extents.y+.028f,leave.y);
                turn = Quaternion.Euler(-6,-side*18,side*7);
            }
            if (saved.HasValue)
            {
                display.localPosition = saved.Value.position;
                display.localRotation = saved.Value.rotation;
            }
            else
            {
                Vector3 end = returning ? pickup : leave;
                var rotation = Quaternion.Slerp(worn*tilt,returning ? pickupRotation : turn,swing);
                var pos = Vector3.Lerp(exit,end,swing);
                float arc = 4*swing*(1-swing);
                pos += arc * new Vector3(0,returning ? .070f : .016f, returning ? -.11f : -.018f);
                if (slide>0)
                {
                    // Rest on the lowest point of the tilted outsole. A fixed
                    // box height sinks the toe as the angle of the foot changes.
                    var up = Quaternion.Inverse(rotation)*Vector3.up;
                    float bottom = 0;
                    for (int i=0; i<shape.Length; i++)
                        bottom = Mathf.Min(bottom,Vector3.Dot(up,shape[i]));
                    pos.y = Mathf.Max(pos.y,-bottom+.001f);
                }
                display.localPosition = pos;
                display.localRotation = rotation;
            }
            // Express the animated pose in the worn frame, not the departing
            // frame. Otherwise blending the joints cancels the early motion.
            float rigid = Ease(.42f,.68f);
            var inverse = Quaternion.Inverse(worn);
            var worldToWorn = inverse * Quaternion.Inverse(floor.rotation);
            foreach (var joint in joints)
            {
                var source = inverse * (floor.InverseTransformPoint(joint.source.position)-foot);
                joint.copy.localPosition = Vector3.Lerp(source,joint.offset,rigid);
                joint.copy.localRotation = Quaternion.Slerp(worldToWorn*joint.source.rotation,joint.rotation,rigid);
            }
            if (phase < 1) return;
            owner.physics ??= new YaeFloorPhysics(floor);
            prop ??= new YaeFloorPhysics.Prop(owner.physics,display,shape,owner.Anklet);
            if (saved.HasValue) prop.Launch(Vector3.zero,Vector3.zero);
            else prop.Launch(new Vector3(side*.17f,.18f,-.03f) + impulse, new Vector3(.3f,side*.72f,0));
            returning = false;
            impulse = Vector3.zero;
            if (owner.held == this) prop.Grab(display.localPosition);
        }
    }

    internal void Tick(float dt, TideStockings stockings)
    {
        foreach (var shoe in shoes)
        {
            shoe.Tick(Mathf.Min(dt,.05f));
            if (!Anklet) shoe.FitBand(stockings.Covered(shoe.side));
        }
        if (held != null && moved && held.prop != null && held.prop.Held)
        {
            var screen = new Vector3(pointer.x,pointer.y,stockings.CarryDepth(depth,.172f));
            var target = floor.InverseTransformPoint(eye.ScreenToWorldPoint(screen));
            target = Vector3.ClampMagnitude(target,2.4f);
            target.y = Mathf.Max(.055f,target.y);
            held.prop.Move(target);
        }
        if (physics != null && (For(-1)?.prop?.Free == true || For(1).prop?.Free == true))
        {
            stockings.GuardShoes(physics);
            physics.Tick(dt,stockings.Folded);
        }
        foreach (var shoe in shoes)
        {
            Vector3? contact = shoe.prop != null && shoe.prop.Free
                ? floor.TransformPoint(shoe.prop.ContactPoint) : (Vector3?)null;
            rig.tide.SetSandal(shoe.side,Anklet ? 0 : shoe.phase,contact);
        }
    }

    internal StockingSurface.Hit Pick(Ray ray, StockingSurface.Hit hit)
    {
        if (hit.hit && hit.part == Body && !hit.hem) hit.sandalSide = shoeFaces[hit.triangle / 3];
        float distance = hit.hit ? Vector3.Distance(ray.origin,hit.world) : float.PositiveInfinity;
        foreach (var shoe in shoes)
            if (shoe.Hit(ray,ref distance))
                hit = new StockingSurface.Hit { hit = true, sandalSide = shoe.side, world = ray.GetPoint(distance) };
        return hit;
    }

    internal void Consider(ref StockingSurface.FloorGrip grip)
    {
        foreach (var shoe in shoes) shoe.Consider(ref grip);
    }

    // The fitted chain is only a few pixels wide at the home camera.
    // Keep the extra grip inside the visible side of the ankle.
    internal StockingSurface.Hit ClaspGrip(Camera camera,Vector2 pixel,float radius,StockingSurface.Hit hit)
    {
        if (!Anklet || hit.hem || hit.Pickup ||
            (hit.hit && (hit.bind.w<.5f || hit.bind.y<.052f || hit.bind.y>.19f))) return hit;
        var grip = new StockingSurface.FloorGrip(camera,pixel,radius);
        For(1).ConsiderClasp(ref grip);
        if (!grip.best.hit) return hit;
        if (hit.hit && Vector3.Dot(grip.best.world-hit.world,camera.transform.forward)>.012f) return hit;
        return grip.best;
    }

    internal void SetRemoved(int mask)
    {
        Cancel();
        foreach (var shoe in shoes) shoe.SetOff((mask & (shoe.side < 0 ? 1 : 2)) != 0);
    }

    internal void Restore(Memory saved)
    {
        SetRemoved(saved.removed);
        foreach (var shoe in shoes)
            if (shoe.off) shoe.Tick(1, shoe.side<0 ? saved.first : saved.second);
    }

    internal void Toggle(int side)
    {
        var shoe = For(side);
        if (shoe != null) shoe.SetOff(!shoe.off);
    }

    internal void Begin(int side, Camera camera, Vector3 point)
    {
        held = For(side) ?? throw new InvalidOperationException("No item on this side");
        eye = camera;
        fromFloor = held.prop != null && held.prop.Free;
        moved = false;
        var start = eye.WorldToScreenPoint(point);
        depth = start.z;
        dragDistance = Mathf.Clamp((eye.WorldToScreenPoint(point + floor.up * .13f) - start).magnitude,
            44, Mathf.Min(242,eye.pixelHeight*.30f));
        hand.Begin(eye,floor,point);
        if (fromFloor) held.prop.Grab(floor.InverseTransformPoint(point));
    }

    internal void Drag(Vector2 pixel, Vector2 travel)
    {
        if (held == null) return;
        pointer = pixel;
        moved = true;
        hand.Sample(travel);
        if (!fromFloor && (held.prop == null || !held.prop.Free))
        {
            float slide = Mathf.Max(-travel.y, .88f * Mathf.Abs(travel.x));
            held.pull = Mathf.Clamp01(slide / dragDistance);
        }
    }

    bool AtFoot()
    {
        // Resolve an actual visible leg before using a projected radius.
        // The nearer projected bone may belong to the rear ankle.
        var leg = rig.tide.stockings.LegAt(pointer);
        if (Mathf.Abs(leg.w)>.5f) return leg.w*held.side>0 && leg.y<.205f;
        var point = held.WornCenter;
        Vector2 center = eye.WorldToScreenPoint(point);
        Vector2 edge = eye.WorldToScreenPoint(point + eye.transform.right*.091f);
        float radius = Mathf.Max(20,Vector2.Distance(center,edge));
        var otherSide = For(-held.side);
        if (otherSide == null)
        {
            Vector2 opposite = eye.WorldToScreenPoint(rig.tide.rightFoot.position);
            return Vector2.Distance(pointer,center) <= Mathf.Min(radius,Vector2.Distance(pointer,opposite));
        }
        Vector2 other = eye.WorldToScreenPoint(otherSide.WornCenter);
        return Vector2.Distance(pointer,center) <= Mathf.Min(radius,Vector2.Distance(pointer,other));
    }

    internal void Release(bool tap, bool cancel)
    {
        if (held == null) return;
        var shoe = held;
        bool carry = shoe.prop != null && shoe.prop.Held;
        var impulse = moved && !cancel ? hand.Impulse(.13f) : Vector3.zero;
        if (carry) shoe.prop.LetGo(impulse * 1.48f);
        if (cancel) shoe.SetOff(fromFloor);
        else if (tap) shoe.SetOff(!shoe.off);
        else if (carry) shoe.SetOff(!AtFoot());
        else
        {
            bool remove = moved && shoe.pull >= .43f;
            shoe.SetOff(remove);
            if (remove) shoe.impulse = impulse * .65f;
        }
        held = null;
        eye = null;
    }

    internal void Cancel() => Release(false,true);
}
