using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

internal sealed partial class TideFootwear
{
    const int ThornSlot = (int)StarTide.KatixiyaPart.Down;
    const string ThornJoint = "Bip001_L_Calf";

    // Only the rigid ornament is attached to this auxiliary shin joint.
    // The skin under it is continuous and belongs to the Up material.
    static Dictionary<int, HashSet<int>> FindAnklet(Mesh body,Transform[] bones)
    {
        int joint = Array.FindIndex(bones,b => b.name == ThornJoint);
        if (joint < 0) throw new InvalidDataException("Missing Fleurdelys anklet joint");
        var weight = body.boneWeights;
        var tris = body.GetTriangles(ThornSlot);
        var faces = new HashSet<int>();
        for (int t=0; t<tris.Length; t+=3)
        {
            int count = 0;
            for (int i=0; i<3; i++)
            {
                var w = weight[tris[t+i]];
                if (w.boneIndex0 == joint && w.weight0 > .9999f) count++;
            }
            if (count == 3) faces.Add(t/3);
            else if (count != 0) throw new InvalidDataException("Anklet shares triangles with the skirt");
        }
        if (faces.Count == 0) throw new InvalidDataException("Missing thorn anklet");
        return new Dictionary<int, HashSet<int>> { [ThornSlot] = faces };
    }

    Mesh BuildAnklet(Mesh body, List<int>[] slots, out Vector3[] contact)
    {
        // The clasp is on the inner side. Bend two leaves around a common
        // outer spine and keep that spine continuous as the clasp opens.
        var points = body.vertices;
        var normals = body.normals;
        var faces = slots[ThornSlot];
        var source = new List<int>();
        var closed = new List<Vector3>();
        var hinge = new List<float>();
        var map = new Dictionary<(int vertex,int wing),int>();
        contact = new Vector3[points.Length];
        var pivot = new Vector3(.119f,0,.064f);
        for (int t=0; t<faces.Count; t+=3)
        {
            float sum = points[faces[t]].z+points[faces[t+1]].z+points[faces[t+2]].z;
            int wing = sum > 3*pivot.z ? 1 : -1;
            for (int j=0; j<3; j++)
            {
                int v = faces[t+j];
                var p = points[v];
                if (!map.TryGetValue((v,wing),out int k))
                {
                    k = source.Count;
                    map.Add((v,wing),k);
                    source.Add(v);
                    // Allow for the thickness of the fabric and for the
                    // different twist weights of the ankle and the ornament.
                    p += new Vector3(p.x-.085f,0,p.z-pivot.z).normalized*.00165f;
                    Body.SetSandalPoint(v,p);
                    contact[v] = p;
                    closed.Add(p);
                    hinge.Add(wing * 48 * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.117f,.087f,p.x)));
                }
                faces[t+j] = k;
            }
        }
        var mesh = AttachmentMesh(body,slots,source,closed);
        var delta = new Vector3[source.Count];
        var tilt = new Vector3[source.Count];
        for (int step=1; step<=2; step++)
        {
            for (int i=0; i<delta.Length; i++)
            {
                var turn = Quaternion.AngleAxis(hinge[i]*step*.5f,Vector3.up);
                var n = normals[source[i]];
                delta[i] = pivot + turn*(closed[i]-pivot) - closed[i];
                tilt[i] = turn*n-n;
            }
            mesh.AddBlendShapeFrame("Release clasp",step*50,delta,tilt,null);
        }
        mesh.RecalculateBounds();
        return mesh;
    }
}
