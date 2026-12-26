using UnityEngine;

internal sealed partial class Footwear
{
    void PrepareKeqingTrim()
    {
        // Only the shoe ornaments in HairInteractive follow the foot joints.
        // Collapse those two bindings and exclude their triangles from picking.
        originalBones=ornaments.renderer.bones;
        hiddenBones=(Transform[])originalBones.Clone();
        hiddenAnchor=new GameObject("Hidden shoe trim").transform;
        hiddenAnchor.SetParent(root,false);
        hiddenAnchor.localScale=Vector3.zero;
        for(int i=0;i<hiddenBones.Length;i++)
            if(hiddenBones[i] && (hiddenBones[i].name=="FootL" || hiddenBones[i].name=="FootR"))
                hiddenBones[i]=hiddenAnchor;
        hiddenTrim=new bool[ornaments.triangles.Length/3];
        for(int i=0;i<hiddenTrim.Length;i++)
            hiddenTrim[i]=hiddenBones[ornaments.weights[ornaments.triangles[i*3]].boneIndex0]==hiddenAnchor;
        ornaments.renderer.bones=hiddenBones;
        ornaments.hiddenTriangles=hiddenTrim;
    }

}
