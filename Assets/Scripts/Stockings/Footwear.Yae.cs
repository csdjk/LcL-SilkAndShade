using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Footwear
{
    // Prepare after the wardrobe has its own mesh and material block, before
    // the first rendered frame. The leg topology never changes with a shoe.
    internal void InstallYaeLegs()
    {
        if (Sandals==null) return;
        Prepare();
        if(ornaments!=null) PrepareKeqingTrim();
        var mesh=body.renderer.sharedMesh;
        for(int slot=0;slot<trimmed.Length;slot++)
        {
            if(trimmed[slot]==null) continue;
            mesh.SetTriangles(trimmed[slot],slot,false);
        }
        body.hiddenTriangles=removed;
        body.renderer.SetBlendShapeWeight(edgeShape,100);
        surface.fitted.Attach(feet);
        var slots=body.renderer.sharedMaterials;
        originalBody=slots[surface.materialIndex];
        joinedBody=new Material(originalBody);
        joinedBody.SetFloat("_JoinedSkinTop",surface.fitted.UpperLimit);
        slots[surface.materialIndex]=joinedBody;
        body.renderer.sharedMaterials=slots;
        Sandals.Tick(0);
    }

    // The separate knit ends at the welded ring. Continue its courses on
    // the original upper thigh, sharing the same coordinates with picking.
    void ExtendStockingChart(Mesh mesh,Transform[] bones,Vector3[] offsets)
    {
        var chart=(Vector4[])surface.bind.Clone();
        if(actorId=="Furina")
        {
            // Keep the hanging gems outside the new leg as it widens below the band.
            var trim=new HashSet<int>(mesh.GetTriangles(1));
            for(int joint=0;joint<bones.Length;joint++)
            {
                if(!bones[joint] || !bones[joint].name.EndsWith(" Thigh")) continue;
                body.FitRigidTrim(joint,i=>{
                    var p=body.BindPosition(i);
                    if(!trim.Contains(i) || p.y<.64f || p.y>.735f) return Vector3.zero;
                    float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.735f,.665f,p.y));
                    return Vector3.right*(Mathf.Sign(p.x)*.013f*drop);
                });
            }
        }
        // Raiden's high side slits expose a longer span above the seam.
        float courseScale=actorId=="Raiden" ? .82f : 1;
        for(int i=0;i<chart.Length;i++)
        {
            var v=chart[i];
            // Furina's baked chart stops at her leg ribbons.
            if(actorId=="Furina" && v.w==0)
            {
                var p=body.BindPosition(i);
                // Only the upper strip of the diffuse atlas is leg skin.
                if(p.y<JoinHeight || p.y>.81f || surface.uv[i].y<.94f ||
                   !bones[body.weights[i].boneIndex0].name.EndsWith(" Thigh")) continue;
                v=new Vector4(p.x,p.y,p.z,Mathf.Sign(p.x));
            }
            if(Mathf.Abs(v.w)!=1 || v.y<JoinHeight) continue;
            v.y=YaeLegMesh.Hem+(v.y+offsets[i].y-JoinHeight)*courseScale;
            chart[i]=v;
        }
        mesh.SetUVs(2,chart);
        surface.upperChart=chart;
    }

    // The white and blue outfits share the same cut. Keep a private copy
    // of the active material so the join never changes either source asset.
    internal void ChangeOutfit(Material[] slots)
    {
        Sandals.ChangeOutfit(slots);
        var bodySlot=surface.materialIndex;
        joinedBody.CopyPropertiesFromMaterial(slots[bodySlot]);
        joinedBody.SetFloat("_JoinedSkinTop",surface.fitted.UpperLimit);
        slots[bodySlot]=joinedBody;
        body.renderer.sharedMaterials=slots;
    }

    // A crossed leg can extend across the centre line. The bind-pose side
    // stays with the picked triangle through the entire change of pose.
    internal bool IsReturnTarget(int index,StockingSurface.Hit hit) =>
        hit.hit && (hit.sandalSide!=0 ? Sandals.Pick(hit)==index :
            (hit.part==footPart || surface.fitted.IsCloth(hit.part)) && (YaeLegSide(hit)<0 ? 0 : 1)==index);

    // Stocking coordinates wrap around the leg, so use the chart's side
    // marker even where the stored course extends across X = 0.
    internal static int YaeLegSide(StockingSurface.Hit hit) =>
        (hit.bind.w!=0 ? hit.bind.w : hit.center.x)<0 ? -1 : 1;

    // Keep the chain on its own joint and allow the rolled fabric to pass
    // underneath, including at the front of the ankle when the heel lifts.
    int FitYaeAnklet(Transform[] bones,Vector3[] vertices)
    {
        int joint=Array.FindIndex(bones,b=>b && b.name=="+LegBagS L A51");
        var foot=Array.Find(bones,b=>b && b.name=="Bip001 L Foot");
        if(joint<0 || !foot) throw new InvalidOperationException("Missing Yae ankle rig");
        var center=root.InverseTransformPoint(foot.position)+new Vector3(.005f,0,.005f);
        var toBind=(root.worldToLocalMatrix*bones[joint].localToWorldMatrix*body.poses[joint]).inverse;
        body.FitRigidTrim(joint,i=>{
            var radial=Vector3.ProjectOnPlane(vertices[i]-center,Vector3.up).normalized;
            return toBind.MultiplyVector(new Vector3(.008f*radial.x,.003f,.011f*radial.z+.003f));
        });
        return joint;
    }
}
