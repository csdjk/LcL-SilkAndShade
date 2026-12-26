using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// The wardrobe owns a private relief mesh on each actor. Preserve its
// vertex indices so the original fabric charts and hit tests remain valid.
internal sealed partial class Footwear : IDisposable
{
    readonly StockingSurface.Part body, ornaments;
    readonly StockingSurface surface;
    StockingSurface.Part footPart;
    readonly Transform root;
    readonly Vector3 home;
    readonly float cut, floor, size, turn;
    readonly Mesh left, right;
    readonly string actorId;
    bool Miko => actorId=="YaeMiko";
    float JoinHeight => hover.Join;
    readonly Texture2D atlas;
    readonly YaeHover hover;
    SkinnedMeshRenderer feet;
    Material skin;
    Material originalBody,joinedBody;
    Transform hiddenAnchor;
    Transform[] originalBones, hiddenBones;
    bool[] removed, hiddenTrim;
    int[][] trimmed;
    int[] lengths;
    int edgeShape;
    public bool Bare { get; private set; }
    // Keep the automatic take-off until the user picks a pose for this actor.
    internal enum Stance { Standing, Floating, Seated }
    Stance? chosenStance;
    internal bool CanFloat => Sandals!=null && actorId!="keQing2";
    internal Stance CurrentStance => chosenStance ?? (Miko && Sandals.RemovingBoth ? Stance.Floating : Stance.Standing);
    internal Stance NextStance => !CanFloat ? Stance.Standing : CurrentStance == Stance.Standing ? Stance.Floating :
        Miko && CurrentStance == Stance.Floating ? Stance.Seated : Stance.Standing;
    internal void ToggleStance() => chosenStance = NextStance;
    internal bool Hovering => hover!=null && (CurrentStance!=Stance.Standing || hover.Active || Sandals.Moving);
    internal YaeSandals Sandals { get; }
    public bool Supported => ornaments!=null || hover!=null || (cut>0 && left && right && atlas);

    public Footwear(StockingSurface surface,CharacterDrag character)
    {
        root=character.Root;
        this.surface=surface;
        home=root.localPosition;
        body=surface.body;
        var actor=root.GetComponent<StarRailWardrobeActor>();
        // In the actor's unscaled space: clear the uppermost shoe trim,
        // compensate heel height, then match foot length and stance.
        actorId=actor ? actor.characterId : root.name;
        switch (actorId)
        {
            case "keQing2":
                ornaments=surface.hair;
                (cut,floor,size,turn)=(.164f,.050f,.82f,4);
                break;
            case "YaeMiko": (cut,floor,size,turn)=(.193f,.073f,1,5); break;
            case "Raiden": (cut,floor,size,turn)=(.221f,.096f,1,6); break;
            case "Furina": (cut,floor,size,turn)=(.222f,.030f,.90f,6); break;
            case "HuangQuan": (cut,floor,size,turn)=(.179f,.044f,1,9); break;
            case "JinLiu": (cut,floor,size,turn)=(.185f,.044f,.98f,8); break;
        }
        if (Miko || ornaments!=null || actorId=="Raiden" || actorId=="Furina")
        {
            hover=new YaeHover(character,home,floor,actorId);
            Sandals=new YaeSandals(surface,root,hover);
            surface.fitted=new YaeStockings(surface,root,Sandals,hover);
            return;
        }
        if(cut<=0) return;
        left=Resources.Load<Mesh>("Stockings/YaeForefootL");
        right=Resources.Load<Mesh>("Stockings/YaeForefootR");
        atlas=Resources.Load<Texture2D>("Stockings/YaeToeAtlas");
        if (!Supported) Debug.LogWarning("Footwear unavailable. Run Tools/Silk and Shade/Bake local Yae forefeet.");
    }

    internal bool IsFoot(StockingSurface.Hit hit)
    {
        if (!Supported || !hit.hit) return false;
        if(Sandals!=null) return Sandals.Pick(hit)>=0 || (Bare && IsYaeFoot(hit));
        if (Bare) return hit.part==footPart && (ornaments==null || root.InverseTransformPoint(hit.world).y<cut);
        return (hit.part == body || hit.part == ornaments) &&
            root.InverseTransformPoint(hit.world).y < floor + .069f * size;
    }

    internal bool IsYaeFoot(StockingSurface.Hit hit) =>
        (hit.part==footPart || surface.fitted.IsCloth(hit.part)) && hit.center.y<cut;

    public void SetBare(bool value)
    {
        if (Sandals!=null)
        {
            Sandals.SetGoal(value);
            return;
        }
        if (!Supported || value==Bare) return;
        if (!feet) Prepare();
        var mesh=body.renderer.sharedMesh;
        int start=0;
        for(int i=0;i<lengths.Length;i++)
        {
            if(trimmed[i]!=null)
            {
                if (value) mesh.SetTriangles(trimmed[i],i,false);
                else mesh.SetTriangles(body.triangles,start,lengths[i],i,false);
            }
            start+=lengths[i];
        }
        body.hiddenTriangles=value ? removed : null;
        body.renderer.SetBlendShapeWeight(edgeShape,value ? 100 : 0);
        root.localPosition=home-Vector3.up*(value ? floor*root.localScale.y : 0);
        feet.enabled=value;
        Bare=value;
    }

    internal void Tick(float dt,bool idle)
    {
        if (Sandals==null || !root) return;
        bool posing=hover.Tick(dt,idle,Sandals,CurrentStance);
        Sandals.PlaceFloor(home);
        Sandals.Tick(dt,posing);
        Sandals.Simulate(dt);
        Bare=Sandals.Finished;
    }

    void Prepare()
    {
        var renderer=body.renderer;
        var mesh=renderer.sharedMesh;
        var bones=renderer.bones;
        var vertices=new Vector3[mesh.vertexCount];
        var toRoot=root.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
        body.BeginSample(hover!=null);
        for(int i=0;i<vertices.Length;i++)
        {
            body.Skin(i);
            vertices[i]=toRoot.MultiplyPoint3x4(body.positions[i]);
        }

        // Yae's body atlas also contains hair, hands, ornaments and the skirt.
        // Only the leg chart below the shorts and the original shoes are replaced.
        int anklet=!Miko ? -1 : FitYaeAnklet(bones,vertices);
        if(Miko) Sandals.BuildAnklet(anklet,bones[anklet]);
        bool Keep(int v) => hover==null ? vertices[v].y>=cut :
            Mathf.Abs(surface.bind[v].w)==1 ? surface.bind[v].y>=JoinHeight :
            body.weights[v].boneIndex0!=anklet && (Miko ? vertices[v].y>=cut : !ShoePiece(v));
        bool ShoePiece(int v)
        {
            if(vertices[v].y>=cut) return false;
            string name=bones[body.weights[v].boneIndex0].name;
            return name.EndsWith(" Foot") || name.EndsWith(" Toe0") || name.EndsWith(" Calf");
        }
        var edge=new HashSet<int>();
        int[] ids=body.triangles;
        removed=new bool[ids.Length/3];
        trimmed=new int[mesh.subMeshCount][];
        lengths=new int[mesh.subMeshCount];
        int start=0;
        for(int slot=0;slot<lengths.Length;slot++)
        {
            int count=lengths[slot]=(int)mesh.GetIndexCount(slot);
            var keep=new List<int>(count);
            for(int t=start;t<start+count;t+=3)
            {
                int a=ids[t], b=ids[t+1], c=ids[t+2];
                bool A=Keep(a),B=Keep(b),C=Keep(c);
                if(A && B && C)
                {
                    keep.Add(a); keep.Add(b); keep.Add(c);
                    continue;
                }
                removed[t/3]=true;
                if(hover!=null && !Miko && Mathf.Abs(surface.bind[a].w)!=1) continue;
                if(A) edge.Add(a);
                if(B) edge.Add(b);
                if(C) edge.Add(c);
            }
            if(keep.Count<count) trimmed[slot]=keep.ToArray();
            start+=count;
        }
        // Joined rigs meet the original thigh. The other actors keep
        // their original calf and only need an ankle seam.
        var offsets=new Vector3[vertices.Length];
        foreach(int v in edge)
        {
            if(hover!=null)
            {
                offsets[v]=Vector3.up*(JoinHeight-surface.bind[v].y);
                continue;
            }
            int joint=body.weights[v].boneIndex0;
            var bindToRoot=root.worldToLocalMatrix*bones[joint].localToWorldMatrix*body.poses[joint];
            var delta=Vector3.up*Mathf.Max(cut-vertices[v].y,-.012f);
            offsets[v]=bindToRoot.inverse.MultiplyVector(delta);
            vertices[v]+=delta;
        }
        edgeShape=mesh.blendShapeCount;
        mesh.AddBlendShapeFrame(hover==null ? "Bare ankles" : "Shorts hem",100,offsets,null,null);
        if(hover!=null) ExtendStockingChart(mesh,bones,offsets);
        var builder=new BarefootMesh();
        var skinChart=hover!=null ? new List<Vector4>() : null;
        var rig=hover==null ? null : new List<Transform>(bones);
        var colors=Miko ? mesh.colors32 : null;
        var tangents=Miko ? mesh.tangents : null;
        foreach(int side in new[]{-1,1})
        {
            int bone=Array.FindIndex(bones,b=>b && (b.name==(side>0?"FootL":"FootR") ||
                b.name==(side>0?"Bip001 R Foot":"Bip001 L Foot")));
            var rim=new List<int>();
            foreach(int v in edge) if(vertices[v].x*side>0) rim.Add(v);
            if (bone<0 || rim.Count<3) throw new InvalidOperationException("Missing ankle on "+root.name);
            var ankle=root.InverseTransformPoint(bones[bone].position);
            if (hover!=null)
            {
                int seam=rig.Count;
                new YaeLegMesh().Build(builder,root,rig,hover,bone,rim,surface,floor,turn,side,skinChart);
                surface.fitted.Build(side,rig,bone,rim,floor,turn,seam);
                if(Miko) Sandals.BuildShoe(side,bones[bone],bones,vertices,toRoot,colors,tangents);
                else Sandals.BuildCostumeShoe(side,bones[bone],vertices,ornaments);
            }
            else
                builder.AddFoot(rim,vertices,body.weights,bone,ankle,floor,size,turn,side>0 ? left : right);
        }
        if (rig!=null)
        {
            body.ApplyBindNormals();
            bones=rig.ToArray();
        }

        var go=new GameObject("Bare feet") { layer=renderer.gameObject.layer };
        go.transform.SetParent(root,false);
        feet=go.AddComponent<SkinnedMeshRenderer>();
        feet.rootBone=root;
        feet.bones=bones;
        feet.sharedMesh=builder.Build(root,bones);
        if(skinChart!=null) feet.sharedMesh.SetUVs(2,skinChart);
        feet.localBounds=feet.sharedMesh.bounds;
        if (hover!=null)
        {
            // The shin, ankle and ball overlap on the instep. Keep all of
            // their influences even when the global skinning limit is lower.
            feet.quality=SkinQuality.Bone4;
            var bounds=feet.localBounds;
            bounds.Encapsulate(bounds.min-Vector3.up*.11f);
            feet.localBounds=bounds;
        }
        skin=new Material(Resources.Load<Shader>("Stockings/Barefoot"));
        if (hover!=null) BindBodySkin(renderer);
        else skin.SetTexture("_ToeAtlas",atlas);
        feet.sharedMaterial=skin;
        footPart=surface.AddFeet(root,feet);
    }

    void BindBodySkin(SkinnedMeshRenderer renderer)
    {
        // Bind the actual body atlas, including its warm/cool skin rows.
        var source=renderer.sharedMaterials[surface.materialIndex];
        skin.EnableKeyword("YAE_SKIN");
        skin.SetTexture("_PackedShadowRampTex",source.GetTexture("_PackedShadowRampTex"));
        skin.SetFloat("_LightArea",source.GetFloat("_LightArea"));
        skin.SetFloat("_ShadowRampWidth",source.GetFloat("_ShadowRampWidth"));
        skin.SetColor("_OutlineColor",source.GetColor("_OutlineColor2")*source.GetColor("_Color2"));
        skin.SetFloat("_OutlineWidth",source.GetFloat("_OutlineWidth"));
        skin.SetFloat("_OutlineCorrectionWidth",source.GetFloat("_OutlineCorrectionWidth"));
        skin.SetFloat("_Scale",source.GetFloat("_Scale"));
        skin.SetVector("_OutlineWidthAdjustZs",source.GetVector("_OutlineWidthAdjustZs"));
        skin.SetVector("_OutlineWidthAdjustScales",source.GetVector("_OutlineWidthAdjustScales"));
        skin.SetColor("_NailTint",new Color(.99f,.728f,.759f,.72f));
    }

    public void Dispose()
    {
        if (Sandals==null && Bare && body.renderer && (ornaments==null || ornaments.renderer)) SetBare(false);
        surface.fitted?.Dispose();
        Sandals?.Dispose();
        if(joinedBody)
        {
            if(body.renderer)
            {
                var slots=body.renderer.sharedMaterials;
                if(slots[surface.materialIndex]==joinedBody)
                {
                    slots[surface.materialIndex]=originalBody;
                    body.renderer.sharedMaterials=slots;
                }
            }
            Object.Destroy(joinedBody);
        }
        if (!feet) return;
        if(ornaments!=null && ornaments.renderer) ornaments.renderer.bones=originalBones;
        hover?.Dispose();
        Object.Destroy(feet.sharedMesh);
        Object.Destroy(feet.gameObject);
        Object.Destroy(skin);
        if (hiddenAnchor) Object.Destroy(hiddenAnchor.gameObject);
    }
}
