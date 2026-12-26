using System.Collections.Generic;
using UnityEngine;

// Two local joints per foot let the ankle point down while the forefoot
// follows more gently. The renderer and the wardrobe picker share this rig.
internal sealed partial class YaeHover
{
    sealed class Leg
    {
        internal Transform thigh, calf, foot, ankle, ball, panel, hem;
        internal Quaternion rest;
        internal Vector3 neutral, fitShift, fitScale;
        internal float fit, toeBend;

        internal void Fit(float amount)
        {
            fit=amount;
            ankle.localPosition=neutral+fitShift*amount;
            ankle.localScale=Vector3.Lerp(Vector3.one,fitScale,amount);
        }
        internal Quaternion thighBind, calfBind, footBind;

        internal void Pose(float degrees, float roll, float yaw=0)
        {
            ankle.localRotation=rest*Quaternion.Euler(degrees,yaw,roll);
            ball.localRotation=Quaternion.AngleAxis(-degrees*Mathf.Lerp(.55f,toeBend,fit),Vector3.right);
        }
    }

    readonly Leg[] legs=new Leg[2];
    readonly Transform root;
    readonly CharacterDrag actor;
    readonly Vector3 home;
    readonly float soleHeight;
    float elapsed, transfer, planted;
    internal bool Active => transfer>0 || planted>0 || seated>0;

    internal readonly string Costume;
    internal bool Original => Costume=="YaeMiko";
    internal float Width => Costume=="keQing2" ? .82f : Costume=="Furina" ? .9f : 1;
    internal float Join => Costume=="Furina" ? .72f : YaeLegMesh.Hem;
    internal Vector3 Origin(Vector3 ankle,int side)
    {
        float offset=Costume=="keQing2" ? .004f : Costume=="Raiden" ? -.004f : Original ? -.005f : 0;
        return new Vector3(ankle.x+offset*side,soleHeight,ankle.z+(Original ? .005f : .002f));
    }
    internal Quaternion FootYaw(float turn,int side)
    {
        float angle=Costume=="Raiden" ? (side<0 ? 4 : -10) : Costume=="Furina" ? (side<0 ? 10 : 2) : turn*side;
        return Quaternion.AngleAxis(angle,Vector3.up);
    }
    internal float Point => Costume=="keQing2" ? 24 : Costume=="Raiden" ? 35 : Costume=="Furina" ? 17 : YaeSandals.WornPoint;
    internal float Yaw(int i) => Original ? YaeSandals.WornYaw(i) : 0;

    internal YaeHover(CharacterDrag actor, Vector3 home, float soleHeight,string costume)
    {
        this.actor=actor;
        root=actor.Root;
        this.home=home;
        this.soleHeight=soleHeight;
        Costume=costume;
        if(!Original) return;
        lap=new Arm(actor,"L");
        cheek=new Arm(actor,"R");
        BindFingers();
    }

    internal int Rig(int side,Transform foot,Vector3 origin,Quaternion yaw,List<Transform> bones)
    {
        var ankle=new GameObject("Hover ankle").transform;
        ankle.SetParent(foot,false);
        ankle.SetPositionAndRotation(root.TransformPoint(origin+Vector3.up*.052f),root.rotation*yaw);
        var ball=new GameObject("Hover forefoot").transform;
        ball.SetParent(ankle,false);
        ball.position=root.TransformPoint(origin+yaw*new Vector3(0,.014f,.084f));
        string front=side<0 ? "+HemF L " : "+HemF R ";
        Transform Find(string name) => bones.Find(b=>b && b.name==front+name) ??
            throw new System.InvalidOperationException("Missing "+front+name);
        legs[side>0 ? 1 : 0]=new Leg {
            panel=Original || Costume=="Raiden" ? Find("C01") : null,
            hem=Original ? Find("C02") : null,
            thigh=foot.parent.parent,calf=foot.parent,foot=foot,ankle=ankle,ball=ball,rest=ankle.localRotation,
            thighBind=Quaternion.Inverse(root.rotation)*foot.parent.parent.rotation,
            calfBind=Quaternion.Inverse(root.rotation)*foot.parent.rotation,
            footBind=Quaternion.Inverse(root.rotation)*foot.rotation
        };
        // The heel height and toe spring belong to the last of each shoe.
        // Both layers share this rig, including all intermediate poses.
        var leg=legs[side>0 ? 1 : 0];
        leg.neutral=ankle.localPosition;
        leg.fitScale=Vector3.one;
        leg.toeBend=.55f;
        Vector3 shift=Vector3.zero;
        if(Costume=="keQing2")
        {
            shift=new Vector3(-side*.002f,-.001f,.013f);
            leg.fitScale=new Vector3(.94f,.96f,.98f);
            leg.toeBend=.96f;
        }
        else if(Costume=="Raiden")
        {
            shift=new Vector3(side*.002f,-.017f,.019f);
            leg.fitScale=new Vector3(.92f,.95f,1.015f);
            leg.toeBend=1;
        }
        else if(Costume=="Furina")
        {
            shift=new Vector3(0,-.009f,.016f);
            leg.fitScale=new Vector3(.81f,.85f,.93f);
            leg.toeBend=.84f;
        }
        leg.fitShift=foot.InverseTransformVector(root.TransformVector(yaw*shift));
        int first=bones.Count;
        bones.Add(ankle);
        bones.Add(ball);
        return first;
    }

    void Turn(Transform bone,float pitch,float inward)
    {
        var delta=Quaternion.AngleAxis(inward,root.forward)
                 *Quaternion.AngleAxis(pitch,root.right);
        actor.Turn(bone,delta*bone.rotation);
    }

    // Raise the corresponding front panel ahead of the knee. The garment
    // solver adds its own swing on top and restores this layer with the leg.
    void ClearThigh(Leg leg,float bend)
    {
        if(!leg.panel) return;
        float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,12,bend));
        if(weight==0) return;
        // Raiden's embroidered front flap has a single hinge per side.
        // Its longer lever only needs part of the thigh rotation.
        Turn(leg.panel,-(leg.hem ? .84f : .71f)*bend*weight,0);
        // The lower edge hangs back down past the thigh.
        if(leg.hem) Turn(leg.hem,.29f*bend*weight,0);
    }

    internal const float RestBend=13, RestPoint=26;
    internal float FreeBend => Original ? RestBend : 0;
    internal float FreePoint => Costume=="Raiden" ? 49 : Costume=="Furina" ? 15 : RestPoint;

    // A boot or a pump holds the supporting heel above the floor. Keep the
    // free toes pointed until the other shoe clears. Lift only the ankle
    // that the moving cuff is passing, including during a toe-first return.
    float cuffSide, cuffTarget;
    Vector2 cuffLift;
    internal void SetCuff(float side,float height)
    {
        cuffSide=side;
        cuffTarget=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.37f,height));
    }

    // Use the posed joints, including the extra ankle and toe rotations.
    // A ray through a shoe in the hand would otherwise miss the foot behind it.
    internal float FootDistance(int index,Camera camera,Vector2 pixel,bool toesOnly=false)
    {
        var leg=legs[index];
        var heel=toesOnly ? leg.ball.position : leg.ankle.TransformPoint(0,-.021f,-.009f);
        var tip=leg.ball.TransformPoint(0,.002f,.031f);
        Vector2 a=camera.WorldToScreenPoint(heel), b=camera.WorldToScreenPoint(tip);
        var line=b-a;
        float t=Mathf.Clamp01(Vector2.Dot(pixel-a,line)/Mathf.Max(1,line.sqrMagnitude));
        var center=Vector3.Lerp(heel,tip,t);
        float radius=toesOnly ? .045f : .063f;
        Vector2 edge=camera.WorldToScreenPoint(center+camera.transform.right*(radius*root.lossyScale.y));
        Vector2 projected=camera.WorldToScreenPoint(center);
        return (pixel-projected).magnitude/Mathf.Max(16,(edge-projected).magnitude);
    }

    // A picked stitch may already be on the camera side while the tail
    // is swinging past a foot. Resolve the loose sheet against both legs.
    internal void ClearLegs(Transform floor,Vector3[] points)
    {
        foreach(var leg in legs)
        {
            var heel=floor.InverseTransformPoint(leg.ankle.TransformPoint(0,-.017f,0));
            var tip=floor.InverseTransformPoint(leg.ball.TransformPoint(0,.002f,.023f));
            var knee=floor.InverseTransformPoint(leg.calf.position);
            PushOut(heel,tip,.043f);
            PushOut(heel,knee,.046f);
        }

        void PushOut(Vector3 a,Vector3 b,float radius)
        {
            var axis=b-a;
            var projection=axis/Mathf.Max(axis.sqrMagnitude,1e-6f);
            for(int i=0;i<points.Length;i++)
            {
                var p=points[i]-a;
                var delta=p-axis*Mathf.Clamp01(Vector3.Dot(p,projection));
                float d=delta.sqrMagnitude;
                if(d<radius*radius && d>1e-12f) points[i]+=delta*(radius/Mathf.Sqrt(d)-1);
            }
        }
    }

    // Counter-rotate the foot so the sandal initially rises level. The
    // replacement ankle is free to point while the original shoe slides off.
    internal void Lift(int i,float bend,float point,float yaw,float fit)
    {
        var leg=legs[i];
        float pinch=Mathf.SmoothStep(0,1,cuffLift[i]);
        bend=Mathf.Max(bend,15*pinch);
        point=Mathf.Lerp(point,Mathf.Max(point,10),pinch);
        float open=Original ? 0 : (i==0 ? -1 : 1)*Mathf.Min(3.4f,bend*.15f);
        if(bend!=0)
        {
            Turn(leg.thigh,-bend,open);
            Turn(leg.calf,2*bend,0);
            Turn(leg.foot,-bend,-open);
        }
        ClearThigh(leg,bend);
        if(!Original) leg.Fit(fit);
        leg.Pose(point,0,yaw);
    }

    // The neutral pose of each leg is the endpoint of its own shoe slide.
    // Return to it before changing footwear, even when a switch is reversed.
    internal bool Tick(float dt,bool idle,YaeSandals sandals,Footwear.Stance stance)
    {
        if(!Original)
        {
            for(int i=0;i<2;i++)
            {
                float target=stance==Footwear.Stance.Standing && transfer==0 && sandals.Detached(i) && cuffSide==(i==0 ? -1 : 1) ? cuffTarget : 0;
                cuffLift[i]=Mathf.MoveTowards(cuffLift[i],target,Mathf.Min(dt,.05f)/.32f);
            }
        }
        bool floating=stance!=Footwear.Stance.Standing;
        bool rise=floating && sandals.Settled;
        bool stand=!floating && sandals.Finished;
        if(Original && seated<=0)
        {
            lap.Hang(actor);
            cheek.Hang(actor);
            Sleeves(0,0);
        }
        if(!Active && !rise && !stand) return false;
        float step=Mathf.Min(dt,.05f);
        if(transfer==0 && seated==0) elapsed=1.15f;
        if(idle) elapsed+=step;
        transfer=Mathf.MoveTowards(transfer,rise?1:0,step/.72f);
        planted=Mathf.MoveTowards(planted,stand?1:0,step/.72f);
        seated=Mathf.MoveTowards(seated,rise && stance==Footwear.Stance.Seated ? 1 : 0,step/1.42f);
        float air=Mathf.SmoothStep(0,1,transfer);
        float ground=Mathf.SmoothStep(0,1,planted);
        float neutral=1-air-ground;
        float phase=elapsed*1.65f;
        float breath=Mathf.Sin(phase);
        float follow=Mathf.Sin(phase-.60f);

        void Swing(int index,float thigh,float hip,float calf,float shin,float point,float lean)
        {
            var leg=legs[index];
            bool free=sandals.Detached(index);
            float bend=free ? FreeBend*neutral : 0;
            float pinch=free && !Original ? Mathf.SmoothStep(0,1,cuffLift[index])*(1-air) : 0;
            bend+=15*pinch;
            float open=(index==0 ? -1 : 1)*2.25f*pinch;
            float pitch=thigh*air-bend;
            Turn(leg.thigh,pitch,hip*air+open);
            ClearThigh(leg,-pitch);
            Turn(leg.calf,calf*air+2*bend,shin*air);
            if(free)
            {
                if(bend!=0) Turn(leg.foot,-bend,-open);
                leg.Pose(FreePoint*neutral+point*air+10*pinch*ground,lean*air);
            }
            else
            {
                // Rotate the whole shoe and foot together. The ankle must
                // keep its fitted angle inside the strap.
                Turn(leg.foot,(point-Point)*air,lean*air);
                leg.Pose(Point,0,Yaw(index));
            }
        }
        Swing(0,-2,2.7f,2,2.4f,31.5f+1.7f*follow,-3);
        Swing(1,-9-.7f*breath,-2.4f,18+1.2f*follow,-3.2f,26-1.6f*follow,4);
        float platform=sandals.Detached(0) && sandals.Detached(1) ? soleHeight : 0;
        float lift=(.112f+.012f*breath-platform)*air-(soleHeight-.001f)*ground;
        if(seated>0) lift=Sit(sandals,lift,breath,follow);
        else if(Original) {lap.Hang(actor);cheek.Hang(actor);Sleeves(0,0);}
        root.localPosition=home+Vector3.up*(lift*root.localScale.y);
        return true;
    }

    internal void Dispose()
    {
        foreach(var leg in legs)
            if (leg?.ankle) Object.Destroy(leg.ankle.gameObject);
    }
}
