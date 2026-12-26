using System;
using System.IO;
using UnityEngine;
using WuwaURP;

public static partial class TideInteractionSmoke
{
    static void CheckAnklet(Camera cam,WuwaCamera rig,Component outfit,SkinnedMeshRenderer model)
    {
        object Get(object o,string name) => o.GetType().GetProperty(name,Flags).GetValue(o);
        object Call(object o,string name,params object[] args) => o.GetType().GetMethod(name,Flags).Invoke(o,args);
        var gear=Get(outfit,"Footwear");
        var bits=typeof(StockingSurface.Hit).GetField("sandalSide",Flags);
        var initial=model.bones;
        var floor=(Transform)Get(gear,"Floor");
        var prop=floor.Find("Anklet L");
        var interaction=Get(outfit,"Interaction");
        Vector2 VisibleFoot(int side)
        {
            Vector2 center=cam.WorldToScreenPoint((side==1 ? rig.tide.leftFoot : rig.tide.rightFoot).position+Vector3.up*.04f);
            for (int r=0; r<=22; r++)
            for (int dx=-r; dx<=r; dx++)
            for (int dy=-r; dy<=r; dy++)
            {
                if(Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))!=r) continue;
                var pixel=center+new Vector2(dx,dy)*4;
                var leg=(StockingSurface.Hit)Call(interaction,"PickLeg",pixel);
                if(leg.bind.w*side>.5f && leg.bind.y<.18f) return pixel;
            }
            throw new InvalidDataException("No visible ankle on side "+side);
        }
        int Mask() => (int)Get(gear,"Removed");
        void Step(int count)
        {
            for(int i=0; i<count; i++)
            {
                Call(outfit,"Update");
                Call(outfit,"LateUpdate");
                rig.tide.AlignToWater(rig.actor.transform,Time.time);
                Call(outfit,"Solve",1f/60,Vector2.zero);
            }
        }
        var restore=new Pose(cam.transform.position,cam.transform.rotation);
        var axis=(Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized-Vector3.up*.29f).normalized;
        cam.transform.SetPositionAndRotation(floor.position+Vector3.up*.145f-axis*2.23f,Quaternion.LookRotation(axis));
        Vector2 Grab(bool loose)
        {
            var sample=new Mesh();
            try
            {
                model.BakeMesh(sample);
                var points=sample.vertices;
                for(int i=0; i<points.Length; i+=3)
                {
                    Vector2 pt=cam.WorldToScreenPoint(model.transform.TransformPoint(points[i]));
                    if(!cam.pixelRect.Contains(pt))continue;
                    var hit=(StockingSurface.Hit)Call(outfit,"PickGrip",pt,false);
                    if((int)bits.GetValue(hit)!=1) continue;
                    Call(gear,"Begin",1,cam,hit.world);
                    return pt;
                }
                throw new InvalidDataException("Cannot pick the "+(loose?"loose":"worn")+" anklet");
            }
            finally { UnityEngine.Object.DestroyImmediate(sample); }
        }
        void Move(Vector2 start,Vector2 end,int count)
        {
            for (int k=1; k<=count; k++)
            {
                var at=Vector2.Lerp(start,end,(float)k/count);
                Call(gear,"Drag",at,at-start); Step(1);
            }
        }
        void Tap(bool loose)
        {
            Grab(loose);
            Call(gear,"Release",true,false);
        }
        void Shot(string key) => Capture(cam,rig.sun,"pair-anklet-"+key);
        try
        {
            Shot("worn");
            var from=Grab(false);
            Move(from,from+Vector2.left*18,6);
            Call(outfit,"ResetMotion"); Step(32);
            if(Mask()!=0 || (bool)Get(gear,"Held")) throw new InvalidDataException("Clasp cancellation failed");
            Tap(false);
            Step(9);Shot("unlatched");
            Step(7);Shot("slide");
            Step(135);Shot("floor");
            if(Mask()!=2 || !(bool)Get(outfit,"Bare") || !prop || prop.localPosition.y<0 || prop.localPosition.y>.075f)
                throw new InvalidDataException("Anklet did not settle");
            var pose=new Pose(prop.localPosition,prop.localRotation);
            var memory=gear.GetType().GetNestedType("Memory",System.Reflection.BindingFlags.NonPublic);
            var saved=Activator.CreateInstance(memory,Flags,null,new object[]{gear},null);
            Tap(true);Step(42);
            if(Mask()!=0) throw new InvalidDataException("Tap did not restore the anklet");
            Call(gear,"Restore",saved);
            if(Quaternion.Angle(pose.rotation,prop.localRotation)>.20f || Vector3.Distance(prop.localPosition,pose.position)>.001f)
                throw new InvalidDataException("Anklet changed pose on return");
            Step(8);
            from=Grab(true);
            var end=(Vector2)cam.WorldToScreenPoint(floor.TransformPoint(new Vector3(-.27f,.28f,-.09f)));
            Move(from,end,35);Step(12);Shot("carry");
            Call(gear,"Release",false,false);
            Step(158);
            if(Mask()!=2 || Vector3.Distance(prop.localPosition,pose.position)<.1f)
                throw new InvalidDataException("Anklet did not move to a new position");
            from=Grab(true);
            Move(from,VisibleFoot(-1),32);
            Call(gear,"Release",false,false);Step(140);
            if(Mask()!=2 || (bool)Get(outfit,"Held"))throw new InvalidDataException("Anklet snapped to opposite foot");
            from=Grab(true);
            end=VisibleFoot(1);
            Move(from,end,34);
            Call(gear,"Release",false,false);Step(50);
            var bones=model.bones;
            for (int i=0; i<initial.Length; i++)
                if(initial[i]!=bones[i]) throw new InvalidDataException("Unrestored anklet binding");
            if(Mask()!=0 || (bool)Get(outfit,"Held"))throw new InvalidDataException("Anklet not fastened");
            Shot("restored");
            Debug.Log("[TideAnklet] PASS pick, cancel, unfasten, tap, restore, throw, wrong side, drag back, rebind");
        }
        finally { cam.transform.SetPositionAndRotation(restore.position,restore.rotation); }
    }

    static void CheckLooseCloth(Camera cam,WuwaCamera rig,Component outfit)
    {
        object Get(object target,string name) => target.GetType().GetProperty(name,Flags).GetValue(target);
        object Call(object target,string name,params object[] args) => target.GetType().GetMethod(name,Flags).Invoke(target,args);
        var actor = rig.actor;
        var interaction = Get(outfit,"Interaction");
        var cloth = Get(outfit,"Stockings");
        var wardrobe = (Wardrobe)interaction.GetType().GetField("wardrobe",Flags).GetValue(interaction);
        var folded = cloth.GetType().GetField("Folded",Flags).GetValue(cloth);
        var footwear = Get(outfit,"Footwear");
        var floor = (Transform)Get(cloth,"Floor");
        var begin = interaction.GetType().GetMethod("Begin",Flags,null,new[]{typeof(StockingSurface.Hit),typeof(Vector2)},null);
        var sides = typeof(StockingSurface.Hit).GetField("foldedSide",Flags);
        var id = "loose-"+actor.name.ToLowerInvariant()+"-";
        var loop = actor.GetComponent<Animation>();
        loop["Loop"].time = loop["Loop"].length*.21f;
        loop.Sample();
        actor.forceMatrixRecalculationPerRender = true;
        var view = Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
        Time.captureFramerate = 60;

        void Step(int frames)
        {
            for(int n=0;n<frames;n++)
            {
                Call(outfit,"Update");
                Call(outfit,"LateUpdate");
                rig.tide.AlignToWater(actor.transform,Time.time);
                Call(outfit,"Solve",1f/60,Vector2.zero);
            }
        }
        void Shot(string name) => Capture(cam,rig.sun,id+name);
        void Look(float y,float distance,float tilt)
        {
            var eye = (view-Vector3.up*tilt).normalized;
            var point = floor.position+Vector3.up*y;
            cam.transform.SetPositionAndRotation(point-eye*distance,Quaternion.LookRotation(eye));
        }
        StockingSurface.Hit Pick(Vector2 pixel) => (StockingSurface.Hit)Call(outfit,"Pick",pixel);
        float Height(int side) => (float)Call(wardrobe,"HemHeight",(float)side);
        MeshRenderer Bundle(int side) => (MeshRenderer)Call(folded,"Renderer",side<0?0:1);
        Transform Toe(int side) => side>0 ? rig.tide.leftToe : rig.tide.rightToe;
        Vector2 Handle(int side,bool loose)
        {
            var p = loose ? Bundle(side).bounds.center :
                (side>0 ? rig.tide.leftFoot : rig.tide.rightFoot).parent.position+Vector3.up*.072f;
            var center = (Vector2)cam.WorldToScreenPoint(p);
            int stride = Mathf.Max(2,cam.pixelHeight/(loose?320:144));
            for(int r=0;r<52;r++)
            for(int x=-r;x<=r;x++)
            for(int y=-r;y<=r;y++)
            {
                if(Mathf.Abs(x)!=r && Mathf.Abs(y)!=r)continue;
                var pt = center+new Vector2(x,y)*stride;
                if(!cam.pixelRect.Contains(pt)) continue;
                var hit = Pick(pt);
                if(loose ? (int)sides.GetValue(hit)==side : hit.hem && hit.cloth && hit.bind.w*side>.5f) return pt;
            }
            throw new InvalidDataException($"No {(loose?"fold":"cuff")} pick {side} at {center}, band={Height(side):F4}, screen={cam.pixelRect}");
        }
        void Remove(int side,bool quick,bool capture)
        {
            var pt = Handle(side,false);
            var hit = Pick(pt);
            begin.Invoke(interaction,new object[]{hit,pt});
            float other = Height(-side);
            Vector2 end = cam.WorldToScreenPoint(Toe(side).position-Vector3.up*.115f);
            int count = quick ? 4 : 54;
            for(int frame=1;frame<=count;frame++)
            {
                var current = Vector2.Lerp(pt,end,frame/(float)count);
                Pointer(current,pt,true);
                if(capture && frame==25)
                {
                    Shot("roll");
                    var pose = new Pose(cam.transform.position,cam.transform.rotation);
                    var ankle = (side>0 ? rig.tide.leftFoot : rig.tide.rightFoot);
                    var p = Vector3.Lerp(ankle.position,ankle.parent.position,.37f);
                    var dir = (Quaternion.AngleAxis(16,Vector3.up)*view-Vector3.up*.16f).normalized;
                    cam.transform.SetPositionAndRotation(p-dir*.95f,Quaternion.LookRotation(dir));
                    Shot("cuff");
                    cam.transform.SetPositionAndRotation(pose.position,pose.rotation);
                }
            }
            if(quick) Call(interaction,"Drag",end,false);
            else
            {
                Step(38);
                if(!(bool)Get(cloth,"Held"))
                    throw new InvalidDataException($"No handoff {side}, h={Height(side):F4} start={hit.bind} held={Get(outfit,"Held")}");
                Vector2 lift = cam.WorldToScreenPoint(floor.TransformPoint(new Vector3(side*.29f,.31f,-.16f)));
                for(int n=1; n<=24; n++)
                {
                    Vector2 pos=Vector2.Lerp(end,lift,n/24f);
                    Pointer(pos,pt,true);
                }
                if(capture) Shot("carry");
                Pointer(lift,pt,false);
            }
            Step(135);
            var mesh = Bundle(side);
            if(Height(side)>=0 || Height(-side)!=other || !mesh || !mesh.enabled || (bool)Get(outfit,"Held"))
                throw new InvalidDataException($"Failed to remove {side}, height={Height(side):F4} opposite={Height(-side):F4}");
            float gap = mesh.bounds.min.y-floor.position.y;
            if(gap<-.0002f || gap>.175f) throw new InvalidDataException("Loose cloth floor gap "+gap);
            Debug.Log($"[TideCloth] {id}dropped side={side} quick={quick} gap={gap*1000:F2}mm center={mesh.bounds.center:F4}");
        }

        Vector2 FootTarget(int side)
        {
            var toe=(Vector2)cam.WorldToScreenPoint(Toe(side).position);
            int stride=Mathf.Max(2,cam.pixelHeight/210);
            for(int r=0;r<=13;r++)
            for(int x=-r;x<=r;x++)
            for(int y=-r;y<=r;y++)
            {
                if(Mathf.Abs(x)!=r && Mathf.Abs(y)!=r) continue;
                var p=toe+new Vector2(x,y)*stride;
                var hit=(StockingSurface.Hit)Call(interaction,"PickLeg",p);
                if(hit.bind.w*side>.5f && hit.bind.y<.15f) return p;
            }
            throw new InvalidDataException("No visible foot on side "+side);
        }

        // Route the same press as ViewerWorld, including handoffs in either direction.
        void Pointer(Vector2 pt,Vector2 start,bool down,bool ui=false)
        {
            if((bool)Get(cloth,"Held")) Call(cloth,"Drag",pt,pt-start,true,down,ui);
            else Call(interaction,"Drag",pt,down);
            Step(1);
        }
        float PixelsPerMetre(int side)
        {
            var toe=Toe(side).position;
            return ((Vector2)cam.WorldToScreenPoint(toe+cam.transform.up)-(Vector2)cam.WorldToScreenPoint(toe)).magnitude;
        }
        Vector2 Seat(int side,bool capture)
        {
            var start=Handle(side,true);
            var target=FootTarget(side);
            float other=Height(-side);
            Call(cloth,"Begin",Pick(start));
            for(int i=1;i<=24;i++) Pointer(Vector2.Lerp(start,target,i/24f),start,true);
            for(int i=1;i<=60;i++)
            {
                Pointer(target,start,true);
                if(capture && i==12) Shot("seat");
                if(Height(-side)!=other || Height(side)>.065f)
                    throw new InvalidDataException($"Uncommanded lift {side} at {i}: {Height(side):F4}");
            }
            var h=Height(side);
            if(!(bool)Get(interaction,"Held") || Bundle(side).enabled || h<.02f || h>.065f)
                throw new InvalidDataException($"Cuff did not catch toes {side}: height={h:F4} from={start} to={target}");
            Step(25);
            if(Mathf.Abs(Height(side)-h)>.001f) throw new InvalidDataException("Cuff moved without a pointer");
            return target;
        }

        void Pickup(int side,bool wear,bool tap=false,bool capture=false)
        {
            if(wear && !tap)
            {
                var at=Seat(side,capture);
                var goal=at+Vector2.up*PixelsPerMetre(side);
                for(int i=1;i<=64;i++) Pointer(Vector2.Lerp(at,goal,i/64f),at,true);
                Pointer(goal,at,false);
            }
            else
            {
                var start=Handle(side,true);
                Call(cloth,"Begin",Pick(start));
                if(tap) Call(cloth,"Drag",start,Vector2.zero,false,false,false);
                else
                {
                    var goal=(Vector2)cam.WorldToScreenPoint(floor.TransformPoint(new Vector3(-side*.36f,.19f,-.19f)));
                    for(int i=1;i<=24;i++) Pointer(Vector2.Lerp(start,goal,i/24f),start,true);
                    Pointer(goal,start,false);
                }
            }
            Step(150);
            if(wear && (Height(side)<wardrobe.Current.Top-.0001f || Bundle(side).enabled || (bool)Get(outfit,"Held")))
                throw new InvalidDataException($"Failed to put back on {side}, h={Height(side)}");
        }

        // Test an empty pixel ten pixels outside the visible edge, not a
        // synthetic triangle hit. Only a fingertip should get that margin.
        void EdgePick(Transform prop, bool shoe)
        {
            var outside = new Vector2(float.NegativeInfinity,0);
            foreach(var v in prop.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector2 screen=cam.WorldToScreenPoint(prop.TransformPoint(v));
                if(screen.x>outside.x) outside=screen;
            }
            outside.x+=10;
            StockingSurface.Hit Query(Vector2 p,bool finger) =>
                (StockingSurface.Hit)Call(outfit,"PickGrip",p,finger);
            var near=Query(outside,true);
            if(!cam.pixelRect.Contains(outside) || Query(outside,false).hit ||
               Query(outside+Vector2.right*50,true).hit ||
               (int)(shoe ? typeof(StockingSurface.Hit).GetField("sandalSide",Flags) : sides).GetValue(near)!=1)
                throw new InvalidDataException($"Incorrect pickup margin shoe={shoe} at {outside}");
            Debug.Log($"[TideGrip] shoe={shoe} finger near, mouse clear, distant clear");
        }

        Step(5);
        for(int k=0;k<wardrobe.styles.Length;k++)
        {
            Call(outfit,"Select",k);
            if(!wardrobe.Current.HasHem) throw new InvalidDataException("Unreachable cuff on "+wardrobe.Current.title);
        }
        Call(outfit,"Select",2);
        Step(5);
        Look(.37f,2.95f,.2f);
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-tideCuff")>=0)
        {
            // Find a repeatable deep bend in each rig's own animation.
            var motion=loop["Loop"];
            var shin=rig.tide.leftFoot.parent;
            var ankle=rig.tide.leftFoot;
            float bend=-1, when=0;
            for (int i=0;i<120;i++)
            {
                motion.normalizedTime=i/120f;
                loop.Sample();
                float angle=Vector3.Angle(shin.position-shin.parent.position,ankle.position-shin.position);
                if(angle>bend) {bend=angle;when=motion.normalizedTime;}
            }
            motion.normalizedTime=when;
            loop.Sample();
            Step(6);
            var patch=interaction.GetType().GetField("patch",Flags).GetValue(interaction);
            float knee=(float)Call(patch,"KneeHeight",1f);
            var along=(shin.position-shin.parent.position).normalized;
            var side=Vector3.Cross(along,ankle.position-shin.position).normalized;
            if(Vector3.Dot(side,actor.transform.right)<0) side=-side;
            var focus=shin.position-along*.023f;
            var revision=Array.IndexOf(Environment.GetCommandLineArgs(),"-beforeDrape")>=0?"before-":"after-";
            void Profile(string key,float yaw)
            {
                var dir=Quaternion.AngleAxis(yaw,Vector3.up)*-side;
                cam.transform.SetPositionAndRotation(focus-dir*.92f,Quaternion.LookRotation(dir));
                Shot(revision+key);
            }
            void SetBand(float h)
            {
                Call(wardrobe,"SlideHem",1f,h);
                Step(4);
            }
            Debug.Log($"[TideCuff] bend={bend:F2} when={when:F4} knee={knee:F3} side={side:F3}");
            SetBand(knee+.067f);
            Profile("knee",0);
            Profile("inside",38);
            SetBand(knee-.064f);
            Profile("below",0);
            SetBand(knee+.003f);
            Profile("joint",0);
            Call(outfit,"Select",12);
            Step(5);
            Profile("trim",0);
            Call(outfit,"Select",10);
            SetBand(knee+.067f);
            Profile("net",0);
            Call(outfit,"Select",-1);
            Step(4);
            Profile("skin",0);
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-tideGuide")>=0)
        {
            for(int side=1;side>=-1;side-=2)
            {
                Look(.37f,2.95f,.2f);
                Remove(side,true,false);
                Look(.33f,3.60f,.26f);
                var target=Seat(side,side==1);
                var at=target;
                float rise=PixelsPerMetre(side),other=Height(-side);
                float toe=Height(side);
                string suffix=side==1 ? "-l" : "-r";
                Shot("toe"+suffix);
                float Pull(float metres,int count)
                {
                    float h=Height(side);
                    var first=at;
                    for(int i=1;i<=count;i++)
                    {
                        at=first+Vector2.up*(metres*rise*i/count);
                        Pointer(at,target,true);
                        float next=Height(side);
                        if(next<0 || (next-h)*Mathf.Sign(metres)<-.003f || Mathf.Abs(next-h)>.05f || Height(-side)!=other)
                            throw new InvalidDataException($"Cuff jumped at {i} {h:F4} -> {next:F4} pull={metres} side={side}");
                        h=next;
                    }
                    for(int j=0;j<30;j++) Pointer(at,target,true);
                    return Height(side);
                }
                float ankle=Pull(.09f,14);
                Shot("heel"+suffix);
                float calf=Pull(.21f,33);
                Shot("hold"+suffix);
                Pointer(at,target,false);
                Step(90);
                Shot("pause"+suffix);
                Debug.Log($"[TideGuide] guide side={side} toe={toe:F4} heel={ankle:F4} calf={calf:F4} rest={Height(side):F4}");
                if(ankle<toe+.023f || ankle>.235f || calf<.20f || calf>.49f || (bool)Get(outfit,"Held") || Mathf.Abs(Height(side)-calf)>.001f)
                    throw new InvalidDataException("Incorrect partial dressing");
                target=at=Handle(side,false);
                begin.Invoke(interaction,new object[]{Pick(at),at});
                for(int i=0;i<10;i++) Pointer(at,target,true);
                if(Mathf.Abs(Height(side)-calf)>.001f)throw new InvalidDataException("Re-grab jumped");
                float lowered=Pull(-.11f,16);
                Shot("reverse"+suffix);
                if(lowered>calf-.055f) throw new InvalidDataException("Cuff did not reverse");
                float thigh=Pull(.41f,48);
                Shot("thigh"+suffix);
                float full=Pull(.55f,38);
                Pointer(at,target,false);Step(60);
                Debug.Log($"[TideGuide] guide side={side} reversed={lowered:F4} thigh={thigh:F4} full={full:F4}");
                if(thigh<.47f || full<wardrobe.Current.Top-.001f || Height(-side)!=other || (bool)Get(outfit,"Held"))
                    throw new InvalidDataException("Incomplete user-controlled return");
            }
            Debug.Log("[TideGuide] PASS "+actor.name+" toe, heel, calf, pause, re-grab, reverse, full");
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-tideRegrab")>=0)
        {
            for(int side=1;side>=-1;side-=2)
            {
                Look(.37f,2.95f,.2f);
                Remove(side,true,false);
                Look(.33f,3.6f,.26f);
                var first=Handle(side,true);
                Call(cloth,"Begin",Pick(first));
                var target=FootTarget(side);
                // One input report includes the entire motion and button-up.
                Pointer(target,first,false);
                Step(62);
                float toe=Height(side);
                Debug.Log($"[TideGuide] guide quick up {actor.name} {side} toe={toe:F4}");
                if(toe<.025f || toe>.042f || Bundle(side).enabled || (bool)Get(outfit,"Held"))
                    throw new InvalidDataException("Release on arrival did not keep just the toe");
                bool gear=side>0 || !(bool)Get(footwear,"Anklet");
                if(gear)
                {
                    Call(footwear,"Toggle",side);
                    Step(70);
                    if((bool)Call(footwear,"Worn",side) || Mathf.Abs(Height(side)-toe)>.001f)
                        throw new InvalidDataException("Fastening closed over a paused toe");
                }
                Vector2 GrabAt(Vector2 center)
                {
                    for(int r=0;r<=22;r++)
                    for(int x=-r;x<=r;x++)
                    for(int y=-r;y<=r;y++)
                    {
                        if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))!=r) continue;
                        var pt=center+new Vector2(x,y)*2;
                        var hit=Pick(pt);
                        if(!hit.hem || hit.bind.w*side<.5f) continue;
                        begin.Invoke(interaction,new object[]{hit,pt});
                        return pt;
                    }
                    throw new InvalidDataException($"No grip on the paused toe {side}");
                }
                first=GrabAt(target);
                float px=PixelsPerMetre(side);
                var calf=first+Vector2.up*.28f*px;
                for(int j=1;j<=37;j++)Pointer(Vector2.Lerp(first,calf,j/37f),first,true);
                Pointer(calf,first,false);Step(110);
                float paused=Height(side);
                Debug.Log($"[TideGuide] guide regrab {actor.name} {side} h={paused:F4}");
                if(paused<.19f || paused>.52f || (gear && !(bool)Call(footwear,"Worn",side)))
                    throw new InvalidDataException("Could not pull above the fastening");
                Call(outfit,"Select",11);Step(4);
                Call(outfit,"Select",2);Step(15);
                if(Mathf.Abs(Height(side)-paused)>.001f || (bool)Get(outfit,"Held"))
                    throw new InvalidDataException("Style switch changed partial progress");
                first=Handle(side,false);
                begin.Invoke(interaction,new object[]{Pick(first),first});
                var off=target-Vector2.up*.14f*px;
                for(int j=1;j<=54;j++) Pointer(Vector2.Lerp(first,off,j/54f),first,true);
                Step(65);
                if(Height(side)>0 || !(bool)Get(cloth,"Held"))
                    throw new InvalidDataException($"Reverse pull failed to leave toe {side} height={Height(side):F4}");
                var away=off+Vector2.right*(side*.28f*px);
                for(int j=1;j<=22;j++) Pointer(Vector2.Lerp(off,away,j/22f),first,true);
                for(int j=1;j<=22;j++) Pointer(Vector2.Lerp(away,target,j/22f),first,true);
                for(int j=0;j<6;j++) Pointer(target,first,true);
                if(!(bool)Get(interaction,"Held")) throw new InvalidDataException("Did not recatch toe");
                Pointer(target,first,false);
                Call(outfit,"Select",11); Step(4);
                Call(outfit,"Select",2); Step(46);
                if(Height(side)<.02f || Height(side)>.065f || Bundle(side).enabled)
                    throw new InvalidDataException($"Switched during toe alignment {side} h={Height(side):F4}");
            }
            Debug.Log("[TideGuide] PASS "+actor.name+" early release, shoe delay, resume, reverse, catch, switch");
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-tideRepeat")>=0)
        {
            // Issue a second command before the returning fold reaches the
            // ankle. The first operation must not wait forever for the other.
            bool failure=false;
            void BeginReturn()
            {
                var start=Handle(1,true);
                Call(cloth,"Begin",Pick(start));
                Call(cloth,"Drag",start,Vector2.zero,false,false,false);
            }
            bool Fitted() => Mathf.Abs(Height(1)-wardrobe.Current.Top)<.0001f && !Bundle(1).enabled;
            Remove(1,true,false);
            BeginReturn(); Step(6);
            Call(footwear,"Toggle",1);
            Step(157);
            bool fast=Fitted() && (int)Get(footwear,"Removed")==0;
            Debug.Log($"[TideToggle] interrupted={fast} h={Height(1):F4} removed={Get(footwear,"Removed")}");
            if (!fast)
            {
                failure=true;
                Call(footwear,"Open",1);Step(145);
            }
            Remove(1,true,false);
            BeginReturn();Step(24);
            Call(outfit,"Select",11);Step(5);
            Call(outfit,"Select",2);Step(115);
            bool switched=Fitted();
            Debug.Log($"[TideToggle] switched={switched} h={Height(1):F4}");
            if(failure || !switched) throw new InvalidDataException("Return was interrupted by a fast shoe or style change");
            Remove(1,true,false);
            BeginReturn();Step(8);
            Call(cloth,"Save");
            if(!Fitted()) throw new InvalidDataException("Actor snapshot kept a partial return");
            Debug.Log($"[TideToggle] PASS {actor.name} fast toggle, style, actor snapshot");
            return;
        }
        Shot("start");
        Remove(1,false,true);
        if(footwear!=null && (int)Get(footwear,"Removed")!=2)
            throw new InvalidDataException("Dressing moved the wrong sandal");
        Remove(-1,true,false);
        Look(.13f,2.9f,.52f);
        Shot("pair");
        if((bool)Get(footwear,"Anklet")) EdgePick(Bundle(1).transform,false);
        var old=Bundle(1).bounds.center;
        Call(outfit,"Select",11);
        Step(3);
        if(Bundle(1).enabled || Bundle(-1).enabled) throw new InvalidDataException("Stale drape on style switch");
        Call(outfit,"Select",2);
        var restored=Bundle(1).bounds.center;
        if(!Bundle(1).enabled || Vector3.Distance(old,restored)>.002f)
            throw new InvalidDataException($"Lost fold position on style switch {old:F4} -> {restored:F4}");
        // A settled pile must not compress back to its release shape.
        // The pile on a shoe can still slide when its support moves.
        Step(6);
        var shift=Vector3.Distance(old,Bundle(1).bounds.center);
        Debug.Log($"[TideResume] {old:F4} -> {restored:F4} then {Bundle(1).bounds.center:F4} shift={shift*1000:F2}mm");
        if((bool)Get(footwear,"Anklet") && shift>.006f)
            throw new InvalidDataException("Settled fold jumped on resume "+shift);

        if(footwear!=null && !(bool)Get(footwear,"Anklet") &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-tideSupport")>=0)
        {
            // A free throw can land beside the shoe or at a rail. Start this
            // contact test from the same side-lying sandal and held fold.
            var shoe=floor.Find("Sandal B");
            var sandal=Call(footwear,"For",1f);
            var prop=sandal.GetType().GetField("prop",Flags).GetValue(sandal);
            shoe.localPosition=new Vector3(.29f,.06f,-.04f);
            shoe.localRotation=Quaternion.Euler(0,0,90);
            Call(prop,"Launch",Vector3.zero,Vector3.zero);
            var sheet=Call(folded,"Grab",1);
            var above=shoe.localPosition+Vector3.up*.30f;
            Call(sheet,"Release",above,1,Vector3.zero,true,-1f);
            Call(sheet,"Move",above);
            Step(90);
            Call(sheet,"Move",shoe.localPosition+Vector3.up*.085f);
            Step(36);
            Call(sheet,"LetGo",Vector3.zero);
            Step(135);
            var mesh=Bundle(1).GetComponent<MeshFilter>().sharedMesh;
            var points=mesh.vertices;
            var indices=new System.Collections.Generic.List<int>();
            for(int k=0;k<points.Length;k++)
            {
                float support=(float)Call(cloth,"Support",points[k]);
                if(support>.032f && Mathf.Abs(points[k].y-support)<.005f)
                    indices.Add(k);
            }
            if(indices.Count<8)
                throw new InvalidDataException($"Cloth at {mesh.bounds.center:F3} missed test sandal at {shoe.localPosition:F3}");
            Shot("supported");
            Call(footwear,"Toggle",1);
            Step(135);
            Shot("unsupported");
            var after=mesh.vertices;
            float loss=0;
            foreach(int k in indices) loss+=points[k].y-after[k].y;
            loss/=indices.Count;
            Debug.Log($"[TideSupport] supported={indices.Count} mean drop={loss*1000:F2}mm");
            if(loss<.012f || Height(1)>=0)
                throw new InvalidDataException("Suspended fold after shoe pickup");
            return;
        }
        Pickup(1,false);
        float travel=Vector3.Distance(old,Bundle(1).bounds.center);
        if(travel<.075f || Height(1)>=0) throw new InvalidDataException("Re-throw distance "+travel);
        Shot("throw");
        Pickup(1,true,false,true);
        if(Height(-1)>=0) throw new InvalidDataException("Dressed opposite side");
        // Dropping on the wrong side must leave the item loose. Use the
        // actual visible pickup point, then cancel another hand on it.
        var grip=Handle(-1,true);
        Call(cloth,"Begin",Pick(grip));
        var wrong=FootTarget(1);
        for(int t=1;t<=22;t++)
        {
            var p=Vector2.Lerp(grip,wrong,t/22f);
            Pointer(p,grip,true);
        }
        Pointer(wrong,grip,false);
        Step(95);
        if(Height(-1)>=0 || !Bundle(-1).enabled) throw new InvalidDataException("Fitted on the wrong side");
        grip=Handle(-1,true);
        Call(cloth,"Begin",Pick(grip));
        Call(outfit,"ResetMotion");
        Step(30);
        if((bool)Get(outfit,"Held") || !Bundle(-1).enabled) throw new InvalidDataException("Stuck grip after cancel");
        Pickup(-1,true,true);
        Shot("worn");
        if(footwear!=null) EdgePick(floor.Find((bool)Get(footwear,"Anklet") ? "Anklet L" : "Sandal B"),true);
        Call(outfit,"Select",11);
        Step(5);
        Look(.37f,2.95f,.2f);
        Remove(1,true,false);
        if(footwear!=null)
        {
            Call(footwear,"Toggle",1);
            Step(46);
        }
        Pickup(1,true,true);
        if(footwear!=null && (int)Get(footwear,"Removed")!=((bool)Get(footwear,"Anklet") ? 0 : 1))
            throw new InvalidDataException("Sandal did not clear & return around stocking");
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-allCloth") >= 0)
        {
            for (int i=0; i<wardrobe.styles.Length; i++)
            for (int side=-1; side<=1; side+=2)
            {
                Call(outfit,"Select",i);
                Step(3);
                Look(.37f,2.95f,.2f);
                Remove(side,true,false);
                Look(.13f,3.38f,.46f);
                Pickup(side,true);
                Debug.Log($"[TideStyle] {actor.name} {i} side={side} drag worn={Height(side):F4}");
            }
        }
        Debug.Log($"[TideCloth] PASS {actor.name} styles={wardrobe.styles.Length} throw={travel*1000:F1}mm");
    }
}
