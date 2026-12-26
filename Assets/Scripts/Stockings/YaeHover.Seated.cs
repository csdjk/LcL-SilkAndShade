using UnityEngine;

internal sealed partial class YaeHover
{
    float seated;
    readonly Arm lap, cheek;
    readonly Transform[] fingers=new Transform[12];
    Quaternion headBind;

    void BindFingers()
    {
        headBind=Quaternion.Inverse(actor.Joint("Bip001 Head").rotation)*root.rotation;
        for(int i=0;i<4;i++)
        {
            string name="Bip001 R Finger"+(i+1);
            fingers[i*3]=actor.Joint(name);
            fingers[i*3+1]=actor.Joint(name+"1");
            fingers[i*3+2]=actor.Joint(name+"2");
        }
    }

    // Solve in model space. The shoulder follows the spine, the wrist follows
    // its contact, and the elbow stays on its own side of the bend plane.
    sealed class Arm
    {
        readonly Transform upper, elbow, hand, innerCuff, outerCuff;
        readonly Quaternion innerBind, outerBind, restElbow, inverseWrist;
        readonly Vector3 humerus, forearm, sleeve;
        readonly Quaternion upperBind, elbowBind, wristBind;

        internal Arm(CharacterDrag actor,string side)
        {
            string prefix="Bip001 "+side+" ";
            upper=actor.Joint(prefix+"UpperArm");
            elbow=actor.Joint(prefix+"Forearm");
            hand=actor.Joint(prefix+"Hand");
            innerCuff=actor.Joint("+ForearmArmTwist "+side+" A01");
            outerCuff=actor.Joint("+ForearmArmTwist "+side+" B01");
            innerBind=Quaternion.Inverse(elbow.rotation)*innerCuff.rotation;
            outerBind=Quaternion.Inverse(elbow.rotation)*outerCuff.rotation;
            var root=actor.Root;
            restElbow=Quaternion.Inverse(root.rotation)*elbow.rotation;
            inverseWrist=Quaternion.Inverse(hand.rotation)*root.rotation;
            Vector3 Local(Transform joint) => root.InverseTransformPoint(joint.position);
            humerus=Local(elbow)-Local(upper);
            forearm=Local(hand)-Local(elbow);
            var inverse=Quaternion.Inverse(root.rotation);
            upperBind=inverse*upper.rotation;
            sleeve=Local(actor.Joint("+SleeveB "+side+" A32"))-Local(actor.Joint("+SleeveB "+side+" A31"));
            elbowBind=Quaternion.Inverse(Quaternion.LookRotation(forearm,sleeve))*inverse*elbow.rotation;
            // The index-to-little-finger axis fixes the palm's roll.
            var fingers=Local(actor.Joint(prefix+"Finger2"))-Local(hand);
            var thumb=Local(actor.Joint(prefix+"Finger1"))-Local(actor.Joint(prefix+"Finger4"));
            wristBind=Quaternion.Inverse(Quaternion.LookRotation(fingers,thumb))*inverse*hand.rotation;
        }

        Vector3 Down => new Vector3(humerus.x<0 ? -.32f : .32f,-.25f,-1);
        internal void Hang(CharacterDrag actor)
        {
            var lower=actor.Root.InverseTransformVector(hand.position-elbow.position);
            var b=actor.Root.rotation*Quaternion.LookRotation(lower,Down)*elbowBind;
            actor.Turn(innerCuff,b*innerBind);
            actor.Turn(outerCuff,b*outerBind);
        }

        internal void Reach(CharacterDrag actor,float weight,Vector3 wrist,Vector3 pole,
            Vector3 fingers,Vector3 thumb,Vector3 drape)
        {
            if(weight<=0){ Hang(actor);return; }
            var root=actor.Root;
            Vector3 shoulder=root.InverseTransformPoint(upper.position);
            // Carry the wrist around the knee on the way up, keeping the
            // sleeve on the outside of the bend instead of rolling it over.
            float arc=4*weight*(1-weight);
            var sweep=humerus.x<0 ? new Vector3(-.105f,.096f,.194f) : new Vector3(.074f,.025f,.196f);
            wrist=Vector3.Lerp(shoulder+humerus+forearm,wrist,weight)+arc*sweep;
            pole=Vector3.Lerp(shoulder+humerus,pole,weight)+arc*(humerus.x<0
                ? new Vector3(-.04f,-.03f,0) : new Vector3(.095f,0,.035f));
            Vector3 axis=(wrist-shoulder).normalized;
            float d=Mathf.Clamp(Vector3.Distance(wrist,shoulder),Mathf.Abs(humerus.magnitude-forearm.magnitude)+.001f,
                humerus.magnitude+forearm.magnitude-.001f);
            float along=(d*d+humerus.sqrMagnitude-forearm.sqrMagnitude)/(2*d);
            float radius=Mathf.Sqrt(Mathf.Max(0,humerus.sqrMagnitude-along*along));
            var arm=axis*along+Vector3.ProjectOnPlane(pole-shoulder,axis).normalized*radius;
            var lower=d*axis-arm;
            var a=Quaternion.FromToRotation(humerus,arm)*upperBind;
            var b=Quaternion.LookRotation(lower,Vector3.Slerp(Down.normalized,drape.normalized,weight))*elbowBind;
            var c=Quaternion.LookRotation(fingers,thumb)*wristBind;
            var r=root.rotation;
            var target=Quaternion.Slerp(Quaternion.Inverse(r)*hand.rotation,c,weight);
            var twist=target*inverseWrist;
            var skin=Quaternion.FromToRotation(twist*forearm,lower)*twist*restElbow;
            actor.Turn(upper,r*a);
            actor.Turn(elbow,r*skin);
            actor.Turn(innerCuff,r*b*innerBind);
            actor.Turn(outerCuff,r*b*outerBind);
            actor.Turn(hand,r*target);
        }
    }

    // Raise first, then cross. Interpolate absolute shin and shoe rotations
    // independently so the sandals never swing through the thighs.
    void Fold(int index,YaeSandals sandals,float lift,float cross,float sway)
    {
        var leg=legs[index];
        bool top=index==0;
        bool bare=sandals.Detached(index);
        var r=root.rotation;
        var shin=leg.calf.rotation;
        var foot=leg.foot.rotation;
        var thigh=top ? Quaternion.Euler(-97,19*cross,0) : Quaternion.Euler(-69,-cross,0);
        float pass=4*cross*(1-cross);
        var calf=top ? Quaternion.Euler(-29.5f-9*pass,8*cross,(24+1.1f*sway)*cross) :
            Quaternion.Euler(-12+8*pass,-4*cross,-13*cross);
        float point=top ? 47+1.8f*sway : 39-.9f*sway;
        var ankle=Quaternion.Euler(point-(bare ? 31 : YaeSandals.WornPoint),top ? 20 : -7,top ? 11 : -9);
        actor.Turn(leg.thigh,Quaternion.Slerp(leg.thigh.rotation,r*thigh*leg.thighBind,lift));
        actor.Turn(leg.calf,Quaternion.Slerp(shin,r*calf*leg.calfBind,lift));
        actor.Turn(leg.foot,Quaternion.Slerp(foot,r*ankle*leg.footBind,lift));
        if(bare)
        {
            leg.ankle.localRotation=Quaternion.Slerp(leg.ankle.localRotation,leg.rest*Quaternion.Euler(31,0,0),lift);
            leg.ball.localRotation=Quaternion.Slerp(leg.ball.localRotation,Quaternion.Euler(-17,0,0),lift);
        }

        // The two panels open over the knees before they overlap.
        Turn(leg.panel,(top ? -92 : -82)*lift,0);
        actor.Turn(leg.panel,Quaternion.AngleAxis((top ? 16 : 9)*cross,root.up)*leg.panel.rotation);
        if(top) leg.panel.position+=root.TransformVector(Vector3.up*(.014f*lift));
        Turn(leg.hem,(top ? 33 : 26)*lift,0);
        Turn(actor.Joint(top ? "+LetF L A51" : "+LetF R A51"),48*lift,0);
    }

    float Sit(YaeSandals sandals,float height,float breath,float sway)
    {
        float Phase(float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,seated));
        float lift=Phase(0,.84f), cross=Phase(.32f,1), lean=Phase(.1f,.94f);
        void Tilt(string bone,Vector3 euler,float blend)
        {
            var joint=actor.Joint(bone);
            var r=root.rotation;
            actor.Turn(joint,r*Quaternion.Euler(euler*blend)*Quaternion.Inverse(r)*joint.rotation);
        }
        // Stagger the hip sockets in depth. Keep the chest turned towards
        // the viewer while the upper shin passes in front of the lower knee.
        Tilt("Bip001 Pelvis",new Vector3(0,30,0),cross);
        Tilt("Bip001 Spine",new Vector3(0,-30,0),cross);
        Tilt("+PelvisTwist CF A01",new Vector3(-25*lift,18*cross,0),1);
        Fold(0,sandals,lift,cross,sway);
        Fold(1,sandals,lift,cross,sway);
        Tilt("+SkirtS R B51",new Vector3(6,-6,13),lift);
        Tilt("+SkirtS L B51",new Vector3(11,4,-15),lift);
        Tilt("+SkirtS R B52",new Vector3(-2,4,-18),lift);
        Tilt("+SkirtS L B52",new Vector3(-8,3,24),lift);
        var sidePanel=actor.Joint("+SkirtS L B51");
        sidePanel.position+=root.TransformVector(new Vector3(-.022f,0,-.004f)*lift);
        Tilt("Bip001 Spine1",new Vector3(16,4,-9),lean);
        Tilt("Bip001 Spine2",new Vector3(6+.5f*breath,-5,-2),lean);
        Tilt("Bip001 Neck",new Vector3(6,1,-2),lean);
        Tilt("Bip001 Head",new Vector3(-19,7,-3),lean);
        Tilt("Bip001 R Clavicle",new Vector3(-12,-21,-5),lean);
        Tilt("Bip001 L Clavicle",new Vector3(-7,10,2),lean);
        Tilt("+HairS R A61",new Vector3(33,1,8),Phase(.30f,.91f));
        Tilt("+HairS R A62",new Vector3(13,-3,0),Phase(.34f,.92f));
        lap.Reach(actor,Phase(.05f,.90f),new Vector3(-.026f,1.199f,.386f),
            new Vector3(-.23f,1.19f,.25f),new Vector3(.75f,-.362f,.52f),new Vector3(.58f,.04f,-.75f),
            new Vector3(-1,-.68f,.74f));
        Tilt("Bip001 L Finger0",new Vector3(0,-3,11),Phase(.48f,.8f));
        var innerAxis=root.rotation*Quaternion.LookRotation(new Vector3(.75f,-.362f,.52f),new Vector3(.58f,.04f,-.75f))*Vector3.up;
        void Relax(string finger,int degrees)
        {
            var bone=actor.Joint("Bip001 L Finger"+finger);
            actor.Turn(bone,Quaternion.AngleAxis(degrees*Phase(.49f,.84f),innerAxis)*bone.rotation);
        }
        Relax("1",16);
        Relax("2",11);
        Relax("3",9);
        Relax("4",9);
        var pivot=actor.Joint("Bip001 Head");
        var head=root.InverseTransformPoint(pivot.position);
        var frame=Quaternion.Inverse(root.rotation)*pivot.rotation*headBind;
        var palm=frame*Quaternion.LookRotation(new Vector3(-.6f,.79f,-.29f),new Vector3(-.22f,0,1));
        cheek.Reach(actor,Phase(.17f,1),head+frame*new Vector3(.095f,-.087f,.101f),
            new Vector3(.098f,1.154f,.290f),palm*Vector3.forward,palm*Vector3.up,
            new Vector3(1,-.12f,-.21f));
        float curl=Phase(.49f,.92f);
        var axis=root.rotation*palm*Vector3.up;
        void Bend(Transform t,float angle)
        {
            actor.Turn(t,Quaternion.AngleAxis(-angle*curl,axis)*t.rotation);
        }
        for(int i=0;i<4;i++)
        {
            Bend(fingers[i*3],i==0 ? 66 : 55+i*2);
            Bend(fingers[i*3+1],45);
            Bend(fingers[i*3+2],14+i);
        }
        var thumbFrame=root.rotation*palm;
        void Thumb(string name,Vector3 angles)
        {
            var bone=actor.Joint("Bip001 R Finger0"+name);
            var bend=Quaternion.Euler(angles*curl);
            actor.Turn(bone,thumbFrame*bend*Quaternion.Inverse(thumbFrame)*bone.rotation);
            thumbFrame*=bend;
        }
        Thumb("",new Vector3(-8,-7,13));
        Thumb("1",new Vector3(68,-5,18));
        Thumb("2",new Vector3(30,-10,6));
        var sleeve=actor.Joint("+ForearmArmTwist L B01");
        actor.Save(sleeve);
        sleeve.position+=root.TransformVector(new Vector3(-.025f,.016f,-.012f)*Phase(.44f,.86f));
        Sleeves(Phase(.05f,.90f),Phase(.17f,1));
        // Leave a band of air between the lower sandal and the reflected train.
        return Mathf.Lerp(height,-.060f+.012f*breath,Phase(.06f,1));
    }
    void Sleeves(float left,float right)
    {
        void Drape(string parent,string tip,Vector3 rest,Vector3 direction,float blend)
        {
            var from=actor.Joint(parent);
            var goal=Vector3.Slerp(rest,direction,blend);
            var delta=Quaternion.FromToRotation(actor.Joint(tip).position-from.position,root.TransformDirection(goal));
            actor.Turn(from,delta*from.rotation);
        }
        Drape("+SleeveB R A31","+SleeveB R A32",new Vector3(.52f,-.65f,-1),new Vector3(.48f,-1,-.32f),right);
        Drape("+SleeveB R A41","+SleeveB R A42",new Vector3(.24f,-.65f,-1),new Vector3(.66f,-1,-.29f),right);
        Drape("+SleeveB L A31","+SleeveB L A32",new Vector3(-.52f,-.65f,-1),new Vector3(-.23f,-1,.32f),left);
        Drape("+SleeveB L A41","+SleeveB L A42",new Vector3(-.24f,-.65f,-1),new Vector3(-.58f,-1,.32f),left);
    }
}
