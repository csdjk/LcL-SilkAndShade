using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class TideFootwear
{
    readonly List<(int id,Vector3 loop,Vector3 strap)>[] toeBands = {
        new List<(int,Vector3,Vector3)>(), new List<(int,Vector3,Vector3)>()
    };

    // The clasp and upper bands are closed in the imported model. Split the
    // fastenings on the private sandal mesh so their two lips can swing apart.
    // Original face order and all surface attributes remain intact when shut.
    Mesh BuildSandals(Mesh body, List<int>[] slots, out Vector3[] contact)
    {
        var positions = body.vertices;
        var normals = body.normals;
        contact = new Vector3[positions.Length];
        var source = new List<int>();
        var hinges = new List<int>();
        var loops = new List<int>();
        var map = new Dictionary<(int vertex,int wing),int>();
        var closed = new List<Vector3>();
        for (int slot=0; slot<slots.Length; slot++)
        {
            var faces = slots[slot];
            if (faces == null) continue;
            for (int f=0; f<faces.Count; f+=3)
            {
                var center = (positions[faces[f]]+positions[faces[f+1]]+positions[faces[f+2]])/3;
                bool sole = slot == (int)StarTide.KatixiyaPart.Down;
                bool loop = !sole && center.y < .039f;
                int wing = sole || loop ? 0 : (int)Mathf.Sign(center.x-Mathf.Sign(center.x)*.05f);
                for (int i=0; i<3; i++)
                {
                    int v = faces[f+i];
                    if (!map.TryGetValue((v,wing),out int k))
                    {
                        k = source.Count;
                        map.Add((v,wing),k);
                        source.Add(v);
                        hinges.Add(wing);
                        if (loop) loops.Add(k);
                        contact[v] = FittedPoint(positions[v],sole);
                        if (loop) contact[v] = ToeLoop(contact[v]);
                        closed.Add(contact[v]);
                    }
                    faces[f+i] = k;
                }
            }
        }
        var mesh = AttachmentMesh(body, slots, source, closed);
        var delta = new Vector3[source.Count];
        var tilt = new Vector3[source.Count];
        for (int side=-1; side<=1; side+=2)
        for (int frame=1; frame<=2; frame++)
        {
            float t = frame*.5f;
            for (int i=0; i<source.Count; i++)
            {
                Vector3 p = closed[i];
                int wing = hinges[i];
                delta[i] = tilt[i] = Vector3.zero;
                if (p.x*side < 0 || wing == 0) continue;
                var pivot = new Vector3(side*.050f+wing*.020f,.040f,p.z);
                var turn = Quaternion.AngleAxis(-wing*t*44,Vector3.forward);
                var q = pivot+turn*(p-pivot);
                // Give the short inside lip room to clear the arch as it opens.
                float lower = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.054f,.041f,p.y));
                q.x += wing*t*(.0035f*Mathf.InverseLerp(.035f,.06f,p.y)+.00245f*lower);
                // The long free ends fold forward over the side of the shoe.
                // The contact end of each band stays attached at the insole.
                if (p.y>.092f)
                {
                    float curl = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.092f,.139f,p.y));
                    var bend = Quaternion.AngleAxis(53*t*wing*curl,Vector3.up);
                    var elbow = pivot+turn*(Vector3.up*.052f);
                    q = elbow+bend*(q-elbow);
                    turn = bend*turn;
                }
                delta[i] = q-p;
                var n = normals[source[i]];
                tilt[i] = turn*n-n;
            }
            mesh.AddBlendShapeFrame(side<0 ? "Open A" : "Open B",t*100,delta,tilt,null);
        }
        // The narrow original loop fits a single toe. A continuous knit
        // pocket cannot pass through it. Spread the gold band over the full
        // toe box only while a covered foot occupies the shoe.
        for (int side=-1; side<=1; side+=2)
        {
            Array.Clear(delta,0,delta.Length);
            Array.Clear(tilt,0,tilt.Length);
            foreach (int i in loops)
            {
                Vector3 loop = closed[i];
                if (loop.x*side < 0) continue;
                var p = FittedPoint(positions[source[i]],false);
                float x = (p.x*side-.03335f)*4.20f;
                float over = Mathf.InverseLerp(.017f,.032f,p.y);
                float rise = .0042f+(p.z+.020f)*.42f-x*.085f;
                float width = .0495f + x;
                // Bow the outer wall around the knit before tapering into the arch.
                float clearance = Mathf.Lerp(.00195f,.00068f,Mathf.InverseLerp(.028f,.037f,p.y));
                width += clearance*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.024f,x));
                // Tuck both ends just inside the curved edge of the insole.
                float support = x>0 ? .07686f+(p.z+.019f)*.42f : .02175f-(p.z+.019f)*.19f;
                width = Mathf.Lerp(support,width,Mathf.InverseLerp(.016f,.025f,p.y));
                var band = new Vector3(side*width,p.y+rise*over,p.z);
                delta[i] = band-loop;
                toeBands[side<0 ? 0 : 1].Add((source[i],loop,band));
                var n = normals[source[i]];
                var stretched = new Vector3(n.x/4.20f+.085f*side*n.y,n.y,n.z-.42f*n.y);
                tilt[i] = stretched.normalized-n;
            }
            mesh.AddBlendShapeFrame(side<0 ? "Knit A" : "Knit B",100,delta,tilt,null);
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh AttachmentMesh(Mesh body,List<int>[] slots,List<int> source,List<Vector3> closed)
    {
        var normals = body.normals;
        T[] Copy<T>(T[] input)
        {
            if (input.Length == 0) return Array.Empty<T>();
            var output = new T[source.Count];
            for (int i=0; i<output.Length; i++) output[i] = input[source[i]];
            return output;
        }

        var mesh = new Mesh {
            name = body.name+" (footwear)", vertices = closed.ToArray(), normals = Copy(normals),
            tangents = Copy(body.tangents), colors = Copy(body.colors), uv = Copy(body.uv),
            uv2 = Copy(body.uv2), uv3 = Copy(body.uv3), uv4 = Copy(body.uv4),
            bindposes = body.bindposes, boneWeights = Copy(body.boneWeights),
            subMeshCount = slots.Length
        };
        for (int i=0; i<slots.Length; i++)
            if (slots[i] != null) mesh.SetTriangles(slots[i],i,false);

        return mesh;
    }

    static Vector3 ToeLoop(Vector3 p)
    {
        // Centre the narrow inner wall in the gap between the first two
        // toes. Taper its thickness only at the base, below the gold arch.
        float x = Mathf.Abs(p.x);
        float t = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.036f,.0395f,x))
                * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.028f,.034f,p.y));
        float wall = .03989f-.131f*(p.z+.016f);
        float gap = .04016f-.094f*(p.z+.016f);
        p.x = Mathf.Sign(p.x)*Mathf.Lerp(x,gap+.4f*(x-wall),t);
        return p;
    }

    static Vector3 FittedPoint(Vector3 p, bool sole)
    {
        // Recess the padded heel seat without moving the outsole or its
        // water contact. Leave a small allowance for the knit inside the bands.
        if (sole)
        {
            p.y -= .00265f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.026f,.052f,p.y))
                         *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.039f,.072f,p.z));
            // The inner lining compresses most under the ball and tapers
            // back toward the arch. Keep the water-facing sole fixed.
            p.y -= .00445f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.007f,.016f,p.y))
                         *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.047f,.009f,p.z));
            p.y -= .00125f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.014f,.024f,p.y))
                         *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.059f,.045f,p.z));
            p.y -= .00106f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.024f,.032f,p.y))
                         *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.062f,.051f,p.z));
        }
        else if (p.y<.039f)
        {
            p.x += .025f*(p.x-Mathf.Sign(p.x)*.0333f);
            p.y += Mathf.Lerp(-.0024f,.0021f,Mathf.InverseLerp(.017f,.029f,p.y));
            // The lower row is sewn into the recessed footbed. Seat the
            // loop and the wider band at the same depth through the blend.
            if (p.y < .020f) p.y = .0124f-(p.z+.019f)*.06f;
        }
        else
        {
            var r = new Vector3(p.x-Mathf.Sign(p.x)*.05f,0,p.z-.072f);
            float clasp = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.062f,.041f,p.y));
            float top = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.083f,.102f,p.y));
            p += r.normalized*(.0012f+.0012f*clasp+.00105f*top);
        }
        return p;
    }
}
