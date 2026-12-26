using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The captures contain material meshes in a posed stance, with no armature.
// Dimensions below are in the original capture space (metres, +Z forward).
internal sealed class StarRailRig
{
    readonly Transform root;
    readonly bool acheron;
    readonly List<Transform> joints = new List<Transform>();
    readonly Dictionary<int,Vector3> chartOffsets = new Dictionary<int,Vector3>();
    readonly float[] influence;
    readonly int pelvis, spine, chest, head;
    readonly Side[] sides = new Side[2];

    sealed class Side
    {
        public int thigh, calf, foot, shoulder, elbow, hand, breast, fringe, cuff, ornament, pendant;
        public int armTrim, legTrim, drop;
        public int[] mane, lockHair, train, hem, sleeve, ribbon;
        public Vector3 chart;
    }

    int Joint(string name, int parent, Vector3 point)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent < 0 ? root : joints[parent], false);
        t.position = root.TransformPoint(point);
        joints.Add(t);
        return joints.Count - 1;
    }

    int[] Chain(string key, int parent, Vector3 from, Vector3 to, int length)
    {
        var chain = new int[length];
        for (int i = 0; i < length; i++)
            chain[i] = parent = Joint(key + " A" + (i+1), parent, Vector3.Lerp(from, to, i/(float)length));
        return chain;
    }

    public StarRailRig(StarRailWardrobeActor actor, Vector3 neck)
    {
        root = actor.transform;
        acheron = actor.characterId == "HuangQuan";
        pelvis = Joint("Bip001 Pelvis", -1, Vector3.up * .89f);
        spine = Joint("Bip001 Spine1", pelvis, Vector3.up * 1.016f);
        chest = Joint("Bip001 Spine2", spine, Vector3.up * 1.128f);
        int collar = Joint("Bip001 Neck", chest, neck - Vector3.up * .06f);
        head = Joint("Bip001 Head", collar, neck);
        actor.head = joints[head];
        actor.chest = joints[chest];
        actor.idleArms = new Transform[4];
        actor.idleHair = new Transform[2];
        // Boot tops are measured in the same local chart as the cuff.
        actor.bootTops = acheron ? new Vector2(.511f, .636f) : new Vector2(.59f, .59f);
        for (int i = 0; i < 2; i++)
        {
            var s = sides[i] = new Side();
            int sign = i == 0 ? -1 : 1;
            string side = i == 0 ? " L" : " R";
            string prefix = "Bip001" + side + " ";
            Vector3 At(float x, float y, float z) => new Vector3(sign*x, y, z);
            Vector3 hip = acheron ? At(.082f,.902f,i==0 ? -.021f : .046f) : At(.083f,.883f,-.014f);
            Vector3 knee = acheron ? At(i==0 ? .075f : .093f,.556f,i==0 ? .015f : .126f)
                                   : At(i==0 ? .077f : .105f,.547f,i==0 ? .009f : -.012f);
            Vector3 ankle = acheron ? At(i==0 ? .084f : .147f,.107f,i==0 ? -.026f : .094f)
                                    : At(i==0 ? .103f : .156f,.106f,i==0 ? -.066f : -.129f);
            s.thigh = Joint(prefix+"Thigh", pelvis, hip);
            s.calf = Joint(prefix+"Calf", s.thigh, knee);
            s.foot = Joint(prefix+"Foot", s.calf, ankle);
            // Translate each leg into the shared cylindrical knitting chart.
            // Its inverse goes into the bindposes, preserving the original stance.
            s.chart = acheron ? (i==0 ? new Vector3(-.020f,.060f,-.015f) : new Vector3(.019f,.158f,.053f))
                              : (i==0 ? new Vector3(-.016f,.015f,-.012f) : new Vector3(.036f,.015f,-.027f));
            foreach (int id in new[]{s.thigh,s.calf,s.foot}) chartOffsets.Add(id,s.chart);
            Vector3 shoulder = At(.146f,acheron ? 1.325f : 1.28f,-.039f);
            Vector3 elbow = At(.215f,1.085f,i==0 ? -.096f : -.059f);
            Vector3 hand = At(.25f,.896f,i==0 ? -.073f : .004f);
            s.shoulder = Joint(prefix+"UpperArm",chest,shoulder);
            s.elbow = Joint(prefix+"Forearm",s.shoulder,elbow);
            s.hand = Joint(prefix+"Hand",s.elbow,hand);
            s.breast = Joint("+Breast"+side+" A01",chest,At(.055f,acheron ? 1.24f : 1.2f,.04f));
            s.mane = Chain("+HairB"+side,head,At(.052f,1.48f,-.124f),At(.102f,acheron ? .852f : .78f,acheron ? -.26f : -.16f),5);
            s.lockHair = Chain("+HairS"+side,head,At(.078f,1.49f,.019f),At(.094f,1.19f,.092f),3);
            s.fringe = Joint("+Fringe"+side,head,At(.041f,1.565f,.064f));
            s.ornament = Joint("+EardropS"+side,head,At(.083f,1.477f,-.034f));
            s.train = Chain("+SkirtS"+side,pelvis,At(.105f,.95f,-.089f),At(.22f,acheron ? .195f : .059f,-.215f),5);
            s.hem = Chain("+HemF"+side,pelvis,At(.078f,.958f,.071f),At(.14f,acheron ? .295f : .594f,.077f),3);
            s.sleeve = Chain("+SleeveB"+side,s.elbow,elbow,hand,2);
            s.cuff = Joint("+ForearmArmTwist"+side,s.elbow,hand+Vector3.up*.06f);
            s.ribbon = Chain("+BowknotS"+side,acheron ? pelvis : head,
                acheron ? At(.12f,.94f,-.09f) : At(.041f,1.55f,-.152f),
                acheron ? At(.242f,.33f,-.112f) : At(.091f,1.23f,-.19f),3);
            s.pendant = Joint("+PendantF"+side,spine,At(.078f,1.012f,.065f));
            s.armTrim = Joint("+ArmLetsS"+side,s.shoulder,At(.158f,acheron ? 1.29f : 1.21f,-.059f));
            s.legTrim = Joint("+LegBagS"+side,s.thigh,At(.082f,acheron && i==1 ? .786f : .563f,knee.z));
            s.drop = Joint("+LetF"+side,acheron ? s.ribbon[2] : s.hem[0],
                acheron ? At(.192f,.49f,-.064f) : At(.089f,.974f,.077f));
            actor.idleHair[i] = joints[s.mane[0]];
            actor.idleArms[2*i] = joints[s.shoulder];
            actor.idleArms[2*i+1] = joints[s.elbow];
        }
        influence = new float[joints.Count];
    }

    public Transform[] Bones => joints.ToArray();

    // Preserve UV islands: e.g. the thigh, boot trim and hanging panel can
    // touch at the same position while requiring different skin weights.
    static Bounds[] Islands(Vector3[] p, int[] triangles)
    {
        var parent = Enumerable.Range(0,p.Length).ToArray();
        int Root(int v)
        {
            while (parent[v] != v) v = parent[v] = parent[parent[v]];
            return v;
        }
        for (int i=0; i<triangles.Length; i+=3)
        {
            int a = Root(triangles[i]);
            parent[Root(triangles[i+1])] = a;
            parent[Root(triangles[i+2])] = a;
        }
        var bounds = p.Select(v=>new Bounds(v,Vector3.zero)).ToArray();
        for (int i=0; i<p.Length; i++) bounds[Root(i)].Encapsulate(p[i]);
        for (int i=0; i<p.Length; i++) bounds[i] = bounds[Root(i)];
        return bounds;
    }

    static float Ramp(float a, float b, float y) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,y));

    void Blend(int a, int b, float t, float amount = 1)
    {
        influence[a] += (1-t)*amount;
        influence[b] += t*amount;
    }

    void Bend(int parent, int[] chain, float y, float amount = 1)
    {
        float pivot = root.InverseTransformPoint(joints[chain[0]].position).y;
        float step = pivot - root.InverseTransformPoint(joints[chain[1]].position).y;
        float level = Mathf.Clamp((pivot-y)/step+.4f,0,chain.Length);
        int k = Mathf.Min((int)level,chain.Length-1);
        Blend(k==0 ? parent : chain[k-1],chain[k],level-k,amount);
    }

    void Drape(Vector3 p, bool front)
    {
        float right = Ramp(-.074f,.074f,p.x);
        for (int k=0;k<2;k++)
            Bend(pelvis,front ? sides[k].hem : sides[k].train,p.y,k==0 ? 1-right : right);
    }

    void Upper(Vector3 p, Side s, Bounds island)
    {
        float x = Mathf.Abs(p.x), y = p.y;
        if (island.min.y > 1.35f || y > 1.407f)
        {
            Blend(chest,head,Ramp(1.345f,1.408f,y));
            return;
        }
        float arm = Ramp(.12f,.175f,x) * Ramp(1.37f,1.285f,y);
        if (arm > 0)
        {
            if (y < .905f) Blend(s.elbow,s.hand,Ramp(.905f,.858f,y),arm);
            else if (y < 1.086f)
            {
                float cuff = Ramp(1.004f,.954f,y)*Ramp(.905f,.946f,y);
                float loose = (1-cuff)*Ramp(.905f,.974f,y)*.8f;
                influence[s.cuff] += arm*cuff;
                Bend(s.elbow,s.sleeve,y,arm*loose);
                influence[s.elbow] += arm*(1-cuff-loose);
            }
            else Blend(s.elbow,s.shoulder,Ramp(1.086f,1.168f,y),arm);
        }
        float body = 1-arm;
        float dx = (x-.055f)/.115f, dy = (y-(acheron ? 1.24f : 1.20f))/.117f;
        float soft = (1-Ramp(0,1,dx*dx+dy*dy))*Ramp(.018f,acheron ? .096f : .080f,p.z)*body;
        Blend(sides[0].breast,sides[1].breast,Ramp(-.065f,.065f,p.x),soft);
        body -= soft;
        if (island.size.y < .1f && island.center.y > .97f && island.center.y < 1.035f && p.z>.055f)
            influence[s.pendant] += body;
        else if (y<1.018f) Blend(pelvis,spine,Ramp(.945f,1.018f,y),body);
        else Blend(spine,chest,Ramp(1.018f,1.17f,y),body);
    }

    bool Bind(string part, ref Vector3 p, Bounds b)
    {
        float y = p.y;
        var s = sides[p.x<0 ? 0 : 1];
        if (part.StartsWith("Hair",StringComparison.Ordinal))
        {
            if (part=="Hair2" || b.min.y < .95f)
            {
                float right = Ramp(-.092f,.092f,p.x);
                Bend(head,sides[0].mane,y,1-right);
                Bend(head,sides[1].mane,y,right);
            }
            else if (y<1.445f && b.min.y<1.40f) Bend(head,s.lockHair,y);
            else if (p.z>.024f) Blend(head,s.fringe,Ramp(1.566f,1.46f,y));
            else influence[head]=1;
            return false;
        }
        if (part!="Body" && part!="Body2") { influence[head]=1; return false; }

        bool leg = part=="Body" && b.min.y>.4f && b.min.y<.72f && b.max.y>.83f &&
                   b.max.y<.92f && b.size.x>.11f && b.size.x<.17f && Mathf.Abs(b.center.x)<.115f;
        bool boot = b.max.y<.825f && Mathf.Abs(b.center.x)<.17f && b.size.x<.17f &&
                    (b.min.y<.55f || (acheron && b.center.x>0 && b.min.y<.76f));
        // The narrow metal fittings and lace caps sit above the skin. Their
        // own pivots inherit knee motion without joining the stocking grid.
        if (boot && part=="Body2" && b.min.y>.49f && b.size.y<.11f)
        {
            influence[s.legTrim]=1;
            return false;
        }
        // Jingliu's skin continues across a UV split onto the hip panel.
        // Bind both copies of the rim to the same thigh in the same chart.
        if (!acheron && part=="Body" && b.min.y>.81f && b.min.y<.84f &&
            b.max.y>1 && b.size.x>.26f && y<.899f)
        {
            influence[s.thigh]=1;
            p -= s.chart;
            return true;
        }
        if (leg || boot)
        {
            s = sides[b.center.x<0 ? 0 : 1];
            if (y<.29f) Blend(s.foot,s.calf,Ramp(.092f,.25f,y));
            else Blend(s.calf,s.thigh,Ramp(.446f,.642f,y));
            p -= s.chart;
            return leg;
        }

        if (Mathf.Abs(b.center.x)>.148f && b.min.y>1.12f && b.max.y<1.34f && b.size.x<.085f)
        {
            Blend(s.shoulder,s.armTrim,Ramp(acheron ? 1.31f : 1.22f,acheron ? 1.225f : 1.16f,y));
        }
        else if (acheron && part=="Body" && b.min.y>.36f && b.max.y<.46f && Mathf.Abs(b.center.x)>.15f)
            influence[s.drop]=1;
        else if (!acheron && part=="Body2" && b.min.y>.76f && b.min.y<.80f && b.min.z>.05f)
            Blend(s.hem[0],s.drop,Ramp(.959f,.883f,y));
        else if (part=="Body2" && b.min.y<.91f)
        {
            if (b.min.y<.56f || b.min.z<-.2f) Drape(p,acheron && b.max.z>.02f);
            else if (b.min.y<.78f || !acheron) Drape(p,b.center.z>-.05f);
            else Upper(p,s,b);
        }
        else if (acheron && part=="Body" && b.min.y<.46f)
        {
            if (b.size.y>.5f && b.min.x<-.16f) Bend(pelvis,sides[0].ribbon,y);
            else Drape(p,false);
        }
        else if (!acheron && part=="Body2" && b.max.y>1.56f && b.min.y<1.3f)
            Bend(head,s.ribbon,y);
        else if (b.min.y>1.345f && b.max.y<1.465f && b.size.x<.05f)
            Blend(head,s.ornament,Ramp(1.46f,1.397f,y));
        else Upper(p,s,b);
        return false;
    }

    // Coincident UV splits of the same panel must have the same motion.
    // Work in chart space so separate boot and skin surfaces stay separate.
    void Stitch(Vector3[] p, BoneWeight[] weights, Vector4[] chart)
    {
        var seams = new Dictionary<Vector3Int,List<int>>();
        for (int i=0;i<p.Length;i++)
        {
            if (chart[i].w!=0) continue;
            var key = Vector3Int.RoundToInt(p[i]*100000);
            if (!seams.TryGetValue(key,out var group)) seams[key]=group=new List<int>(2);
            group.Add(i);
        }
        foreach (var group in seams.Values)
        {
            if (group.Count<2) continue;
            Array.Clear(influence,0,influence.Length);
            foreach (int i in group)
            {
                var w=weights[i];
                influence[w.boneIndex0]+=w.weight0;
                influence[w.boneIndex1]+=w.weight1;
                influence[w.boneIndex2]+=w.weight2;
                influence[w.boneIndex3]+=w.weight3;
            }
            var mean=StockingSubdivision.NormalizeFour(influence);
            foreach (int i in group) weights[i]=mean;
        }
    }

    public Mesh Skin(Mesh mesh, string part)
    {
        var p = mesh.vertices;
        var triangles = mesh.triangles;
        var islands = Islands(p,triangles);
        var weights = new BoneWeight[p.Length];
        var chart = new Vector4[p.Length];
        for (int i=0; i<p.Length; i++)
        {
            Array.Clear(influence,0,influence.Length);
            float side = Mathf.Sign(p[i].x);
            if (Bind(part,ref p[i],islands[i])) chart[i].w = side;
            weights[i] = StockingSubdivision.NormalizeFour(influence);
        }
        Stitch(p,weights,chart);
        mesh.vertices = p;
        mesh.boneWeights = weights;
        mesh.bindposes = joints.Select((joint,i)=>joint.worldToLocalMatrix * root.localToWorldMatrix *
            Matrix4x4.Translate(chartOffsets.TryGetValue(i,out var delta) ? delta : Vector3.zero)).ToArray();
        if (part!="Body") return mesh;

        var main = new List<int>();
        var legs = new List<int>();
        for (int i=0; i<triangles.Length; i+=3)
        {
            float side = chart[triangles[i]].w;
            var target = side!=0 && chart[triangles[i+1]].w==side && chart[triangles[i+2]].w==side
                ? legs : main;
            target.Add(triangles[i]); target.Add(triangles[i+1]); target.Add(triangles[i+2]);
        }
        if (chart.Count(v=>v.w<0)<100 || chart.Count(v=>v.w>0)<100)
            throw new InvalidDataException(root.name+" could not isolate both leg surfaces");
        mesh.subMeshCount = 2;
        mesh.SetTriangles(main,0);
        mesh.SetTriangles(legs,1);
        var refined = StockingSubdivision.Create(mesh,chart,1);
        UnityEngine.Object.DestroyImmediate(mesh);
        return refined;
    }
}
