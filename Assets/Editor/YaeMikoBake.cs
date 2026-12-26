using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class YaeMikoBake
{
    [MenuItem("Tools/Silk and Shade/Bake local Yae Miko")]
    public static void Run()
    {
        new GenshinWardrobeBake("YaeMiko").Bake();
        YaeForefootBake.Run();
    }
    public static void Validate() => new GenshinWardrobeBake("YaeMiko").Validate();
    internal static void SmoothedOutline(Mesh mesh) => GenshinWardrobeBake.SmoothedOutline(mesh);
}

public static class RaidenBake
{
    [MenuItem("Tools/Silk and Shade/Bake local Raiden Shogun")]
    public static void Run() => new GenshinWardrobeBake("Raiden").Bake();
}

public static class FurinaBake
{
    [MenuItem("Tools/Silk and Shade/Bake local Furina")]
    public static void Run() => new GenshinWardrobeBake("Furina").Bake();
}

internal sealed class GenshinWardrobeBake
{
    readonly string id, prefix, Root, Prefab, Generated;
    readonly bool paintedStockings;
    bool Furina => id == "Furina";
    // Furina's legs and hair share a single material slot.
    string LegAtlas => Furina ? "Hair" : "Body";
    int LegPart => Furina ? 5 : paintedStockings ? 4 : 1;
    Texture2D FaceIds => Furina
        ? AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Avatar_Tex_Face_Shadow.png")
        : Tex("FaceMap");

    internal GenshinWardrobeBake(string id)
    {
        this.id = id;
        paintedStockings = id == "Raiden";
        prefix = id == "YaeMiko" ? "Yae" : id;
        Root = "Assets/AssetsRaw/" + id + "/";
        Prefab = Root + "Resources/StarRail/Adapted/" + id + ".prefab";
        Generated = Root + "Generated/";
    }

    [Serializable] sealed class Parameters {public Part[] parts;}
    [Serializable] sealed class Part {public string part;public Scalar[] floats;public Tint[] colors;}
    [Serializable] sealed class Scalar {public string name;public float value;}
    [Serializable] sealed class Tint {public string name;public Color value;}

    // EffectHair is stored separately from the four standard atlas presets.
    internal const string EffectPrefix = "Avatar_Girl_Sword_Furina_Tex_EffectHair_";
    internal const string SpecularRamp = "Avatar_Tex_Specular_Ramp";
    [Serializable] sealed class EffectFile { public EffectProperties m_SavedProperties; }
    [Serializable] sealed class EffectProperties { public FloatEntry[] m_Floats; public ColorEntry[] m_Colors; }
    [Serializable] sealed class FloatEntry { public string Key; public float Value; }
    [Serializable] sealed class ColorEntry { public string Key; public Color Value; }

    Part ReadEffect()
    {
        var data=JsonUtility.FromJson<EffectFile>(File.ReadAllText(
            Root+"Materials/Avatar_Girl_Sword_Furina_Mat_Effect.json")).m_SavedProperties;
        return new Part {
            part="Effect",
            floats=data.m_Floats.Select(f=>new Scalar{name=f.Key,value=f.Value}).ToArray(),
            colors=data.m_Colors.Select(c=>new Tint{name=c.Key,value=c.Value}).ToArray()
        };
    }

    static void Require(bool ok,string detail){if(!ok)throw new InvalidDataException(detail);}
    static Transform Bone(GameObject root,string name)
    {
        var found=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
        Require(found,"Missing authored bone "+name);
        return found;
    }
    Texture2D Tex(string id)
    {
        var folder=id==SpecularRamp || id.StartsWith(EffectPrefix,StringComparison.Ordinal) ? Root : Root+"Textures/";
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+id+".png");
        Require(t,"Missing texture "+id);return t;
    }

    Material MaterialFor(Part part,Shader body,Shader face)
    {
        bool isFace=part.part=="Face";
        bool effect=part.part=="Effect";
        string key=effect ? "Hair" : part.part=="Dress" ? "Body" : part.part;
        var material=new Material(isFace?face:body){name=prefix+"_"+part.part};
        var shader=material.shader;
        foreach(var f in part.floats)
        {
            int i=shader.FindPropertyIndex(f.name);
            if(i<0)continue;
            var type=shader.GetPropertyType(i);
            if(type==ShaderPropertyType.Float||type==ShaderPropertyType.Range)material.SetFloat(f.name,f.value);
        }
        foreach(var c in part.colors)
        {
            int i=shader.FindPropertyIndex(c.name);
            if(i<0)continue;
            var type=shader.GetPropertyType(i);
            if(type==ShaderPropertyType.Color)material.SetColor(c.name,c.value);
            else if(type==ShaderPropertyType.Vector)material.SetVector(c.name,(Vector4)c.value);
        }
        material.SetTexture("_MainTex",Tex(effect ? EffectPrefix+"Diffuse" : key+"_Diffuse"));
        material.SetTexture("_LightMapTex",isFace ? FaceIds : Tex(effect ? EffectPrefix+"Lightmap" : key+"_LightMap"));
        if(material.HasProperty("_MTMap"))material.SetTexture("_MTMap",Tex("MetalMap"));
        if(!isFace)material.SetTexture("_PackedShadowRampTex",Tex(key+"_Ramp"));
        if(isFace)
        {
            // Staged filenames are historical. The 1024 square grayscale
            // atlas contains the directional SDF, the 512 atlas holds IDs.
            material.SetTexture("_FaceMapTex",Tex("Face_LightMap"));
            material.SetFloat("_FaceMapSoftness",.028f);
            material.SetFloat("_FaceMapRotateOffset",-.055f);
            material.SetVector("_HeadForward",new Vector4(0,0,1,1));
        }
        else material.SetFloat("_WardrobePart",part.part==LegAtlas ? LegPart : key=="Hair" ? 3 : 2);
        if(part.part=="Dress")material.EnableKeyword("_BACK_FACE");
        else material.DisableKeyword("_BACK_FACE");
        if(material.HasProperty("_OutlineCorrectionWidth"))material.SetFloat("_OutlineCorrectionWidth",1);
        if(material.HasProperty("_LightIntensity"))material.SetFloat("_LightIntensity",.75f);
        if(Furina) TuneFurina(material,part.part);
        material=SaveGenerated(material,".mat");
        Debug.Log(prefix.ToUpperInvariant()+"_MATERIAL "+part.part+" "+material.shader.name+" diffuse="+material.GetTexture("_MainTex").name+" lightmap="+material.GetTexture("_LightMapTex").name);
        return material;
    }

    void TuneFurina(Material material,string part)
    {
        material.SetFloat("_OutlineCorrectionWidth",part=="Face" ? .78f : .88f);
        if(part=="Face")
        {
            material.SetFloat("_FaceMapSoftness",.04f);
            material.SetColor("_Color",new Color(1.038f,1.022f,1.036f));
            material.SetColor("_FirstShadowMultColor",new Color(.99f,.815f,.84f));
            material.SetColor("_CoolShadowMultColor",new Color(.92f,.815f,.91f));
            return;
        }

        material.SetTexture("_MTSpecularRamp",Tex(SpecularRamp));
        material.SetFloat("_MTShininess",8);
        material.SetColor("_MTMapDarkColor",new Color(.67f,.59f,.60f));
        material.SetColor("_MTMapLightColor",new Color(1.08f,1.04f,1.01f));
        material.SetColor("_MTSharpLayerColor",new Color(1,.96f,.88f));

        // Hair and Effect share a ramp, but only Hair also contains the hat,
        // shorts and legs. Keep its skin ID and the hosiery pass untouched.
        bool hair=part=="Hair" || part=="Effect";
        material.SetVector("_WardrobeFill",hair ? new Vector4(.005f,.007f,.013f,.23f)
                                               : new Vector4(.009f,.014f,.032f,.32f));
        material.SetColor("_Color",hair ? new Color(.985f,1.01f,1.04f) : new Color(1.07f,1.09f,1.12f));
        // Hair's third material ID includes both irises. Avoid clipping the
        // pale iris when raising the brightness of the jacket on Body.
        material.SetColor("_Color3",hair ? new Color(.98f,.97f,1) : new Color(1.09f,1.12f,1.14f));
        if(part=="Body") material.SetFloat("_EmissionScaler2",.73f);
        if(part=="Effect") material.SetColor("_EmissionColor_MHY",new Color(.94f,1.04f,1.11f));
    }

    T SaveGenerated<T>(T asset,string extension) where T : UnityEngine.Object
    {
        string path=Generated+asset.name+extension;
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old) { AssetDatabase.CreateAsset(asset,path); return asset; }
        EditorUtility.CopySerialized(asset,old);
        UnityEngine.Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(old);
        return old;
    }

    // The local rig has one set of diffuse maps. Bake the second fabric palette
    // once, retaining the original alpha, light maps and two-sided dress UVs.
    Texture2D WhiteFabric(string atlas)
    {
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false) { name="Furina_White_"+atlas };
        Require(tex.LoadImage(File.ReadAllBytes(Root+"Textures/"+atlas+"_Diffuse.png")) &&
                tex.width==1024 && tex.height==1024,"Unexpected Furina atlas "+atlas);
        bool accessories=atlas=="Hair";
        var pixels=tex.GetPixels32();
        for(int i=0;i<pixels.Length;i++)
        {
            // Pixel coordinates measured from the top left of the authored atlas.
            int x=i%1024, y=1023-i/1024;
            var c=pixels[i];
            if(c.b<=c.r || c.b<=c.g) continue;
            float pearl;
            if(accessories)
            {
                // The narrow straps occupy two islands alongside the gloves
                // and shorts. Leave the inlaid diamonds in their metal colour.
                bool strap=(x>=36 && x<284 && y>=822 && y<843) || (x>=960 && y>=887 && y<914);
                if(strap && c.g<=c.r && c.b<96)
                {
                    pixels[i]=new Color32((byte)(c.r+15),(byte)(c.g+32),(byte)(c.b+84),c.a);
                    continue;
                }
                bool shorts=x<325 && y>=838 && y<999 && c.b<95 && c.g>c.r;
                bool cuff=x<=114 && y>=694 && y<815 && c.b<110 && c.g>c.r;
                bool crown=x>=612 && y>=918 && c.b>c.r*2 && c.b<140;
                bool brim=x<194 && y<199 && c.b>c.r*2 && c.b<140 && (x-94)*(x-94)+(y-98)*(y-98)>1750;
                if(!(shorts || cuff || crown || brim)) continue;
                pearl=crown || brim ? 164+c.g*2 : 145+c.g*1.75f;
            }
            else
            {
                // The two vest panels share a narrow lining strip. Keep the
                // neighbouring lapels, gems and the dark collar in their own dyes.
                bool panel=(x>=300 && x<=624 && y>=525 && y<=698) ||
                    (x>=829 && y>=410 && y<=699) || (x<92 && y>=586 && y<670) ||
                    (x>=559 && x<=649 && y>=865);
                bool vest=panel && c.g>c.r && c.b<100 && c.b<1.66f*c.g;
                if(!vest) continue;
                pearl=124+c.g*1.92f;
            }
            // Keep cool shadows in the folds and ivory highlights on raised fabric.
            float t=Mathf.InverseLerp(150,250,pearl);
            pixels[i]=new Color32((byte)(142+99*t),(byte)(155+88*t),(byte)(196+56*t),c.a);
        }
        tex.SetPixels32(pixels);
        tex.Apply(true,true);
        return SaveGenerated(tex,".asset");
    }

    Material[] WhiteMaterials(Material[] source)
    {
        var originalHair=Tex("Hair_Diffuse");
        var originalBody=Tex("Body_Diffuse");
        var hair=WhiteFabric("Hair");
        var body=WhiteFabric("Body");
        return source.Select(original=>{
            var atlas=original.GetTexture("_MainTex");
            Require(atlas==originalHair || atlas==originalBody,"Unexpected Furina slot "+original.name);
            var variant=new Material(original) { name=original.name+"_White" };
            variant.SetTexture("_MainTex",atlas==originalHair ? hair : body);
            if(atlas==originalHair)
                variant.SetColor("_OutlineColor5",new Color(.32f,.37f,.55f));
            else
                variant.SetColor("_OutlineColor",new Color(.18f,.22f,.43f));
            return SaveGenerated(variant,".mat");
        }).ToArray();
    }

    static int LegSide(string name)
    {
        bool leg=name.Contains("Thigh")||name.Contains("Calf")||name.Contains("Foot")||name.Contains("Toe")||name.Contains("LegTwist")||name.Contains("Knee");
        if(!leg)return 0;
        return name.Contains(" L ")?-1:name.Contains(" R ")?1:0;
    }
    // Follow connected triangles down from both ankle rings. The foot and
    // calf have separate UV islands, and one ankle has its own atlas seam.
    // The sandal, sole and flower use the same bones but separate geometry.
    static HashSet<int> StockingFeet(Mesh mesh, int sub)
    {
        var v = mesh.vertices;
        var triangles = mesh.GetTriangles(sub);
        var feet = new HashSet<int>();
        foreach (int i in triangles)
            if (v[i].y > .12f && v[i].y < .19f && Mathf.Abs(v[i].x) < .13f)
                feet.Add(i);
        int previous;
        do
        {
            previous = feet.Count;
            for (int t=0;t<triangles.Length;t+=3)
            {
                int a=triangles[t], b=triangles[t+1], c=triangles[t+2];
                if (v[a].y>.21f || v[b].y>.21f || v[c].y>.21f) continue;
                if (!feet.Contains(a) && !feet.Contains(b) && !feet.Contains(c)) continue;
                feet.Add(a); feet.Add(b); feet.Add(c);
            }
        } while (previous != feet.Count);
        return feet;
    }

    internal static void SmoothedOutline(Mesh mesh)
    {
        var pos=mesh.vertices;var normal=mesh.normals;
        Require(normal.Length==pos.Length,"Source normals missing "+mesh.name);
        var groups=new Dictionary<Vector3Int,Vector3>();
        var keys=new Vector3Int[pos.Length];float units=100000f/Mathf.Max(.1f,mesh.bounds.size.magnitude);
        for(int i=0;i<pos.Length;i++)
        {
            var v=pos[i]*units;var k=new Vector3Int(Mathf.RoundToInt(v.x),Mathf.RoundToInt(v.y),Mathf.RoundToInt(v.z));
            keys[i]=k;groups.TryGetValue(k,out var sum);groups[k]=sum+normal[i];
        }
        var tangent=new Vector4[pos.Length];
        for(int i=0;i<pos.Length;i++)
        {
            var n=groups[keys[i]];
            n=n.sqrMagnitude>.00001f?n.normalized:normal[i].normalized;
            tangent[i]=new Vector4(n.x,n.y,n.z,1);
        }
        mesh.tangents=tangent;
    }

    // The authored fringe shares the head joint. Split only that influence in
    // the hair submesh, retaining the original binding of the side locks.
    void BindFringe(SkinnedMeshRenderer renderer, Mesh mesh, int hair)
    {
        var bones=renderer.bones.ToList();
        var poses=mesh.bindposes.ToList();
        int index=bones.FindIndex(b=>b && b.name=="Bip001 Head");
        Require(hair>=0 && index>=0,"Hair submesh/head not found");
        var head=bones[index];
        var bind=head.localToWorldMatrix*poses[index];
        int first=bones.Count;
        for(int side=-1;side<=1;side++)
        {
            var joint=new GameObject("+Fringe "+(side<0?"L":side>0?"R":"CF")+" A51").transform;
            joint.SetParent(head,false);
            joint.position=head.position+new Vector3(.062f*side,.171f,.078f);
            bones.Add(joint);
            poses.Add(joint.worldToLocalMatrix*bind);
        }
        var weights=mesh.boneWeights;
        var vertices=mesh.vertices;
        var count=new int[3];
        foreach(int i in mesh.GetTriangles(hair).Distinct())
        {
            var w=weights[i];
            if(w.boneIndex0!=index || w.weight2>0)continue;
            var p=bind.MultiplyPoint3x4(vertices[i])-head.position;
            // The fringe has several overlapping UV islands. Keep both sides
            // together by weighting in head space, fading out before the pins.
            float front=paintedStockings ? Mathf.InverseLerp(.088f,.142f,p.z) : Mathf.InverseLerp(.024f,.088f,p.z);
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.177f,.075f,p.y))
                      *Mathf.SmoothStep(0,1,front);
            if(blend<.005f)continue;
            int wing=p.x<0?0:2;
            float side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.066f,Mathf.Abs(p.x)));
            float amount=w.weight0*blend;
            w.weight0-=amount;
            w.boneIndex2=first+1; w.weight2=amount*(1-side);
            w.boneIndex3=first+wing; w.weight3=amount*side;
            if(w.weight2>.05f)count[1]++;
            if(w.weight3>.05f)count[wing]++;
            // Unity expects descending influence order, including on Bone2 devices.
            void Sort(ref int a,ref float av,ref int b,ref float bv)
            {
                if(av>=bv)return;
                int j=a;a=b;b=j;
                float k=av;av=bv;bv=k;
            }
            int a=w.boneIndex0,b=w.boneIndex1,c=w.boneIndex2,d=w.boneIndex3;
            float x=w.weight0,y=w.weight1,z=w.weight2,t=w.weight3;
            Sort(ref a,ref x,ref b,ref y);Sort(ref c,ref z,ref d,ref t);
            Sort(ref a,ref x,ref c,ref z);Sort(ref b,ref y,ref d,ref t);Sort(ref b,ref y,ref c,ref z);
            weights[i]=new BoneWeight{boneIndex0=a,weight0=x,boneIndex1=b,weight1=y,boneIndex2=c,weight2=z,boneIndex3=d,weight3=t};
        }
        Require(count.All(n=>n>15),"Missing fringe coverage "+string.Join(",",count));
        mesh.bindposes=poses.ToArray();
        mesh.boneWeights=weights;
        renderer.bones=bones.ToArray();
        Debug.Log(prefix.ToUpperInvariant()+"_FRINGE coverage="+string.Join(",",count));
    }

    Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Generated+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){old.Clear(false);old.indexFormat=mesh.indexFormat;EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }

    internal void Bake()
    {
        Directory.CreateDirectory(Generated);Directory.CreateDirectory(Path.GetDirectoryName(Prefab));
        AssetDatabase.Refresh();
        var maps = new List<string> { Root+"Textures/Face_LightMap.png" };
        if (Furina)
        {
            maps.Add(Root+"Avatar_Tex_Face_Shadow.png");
            var light = (TextureImporter)AssetImporter.GetAtPath(Root+EffectPrefix+"Lightmap.png");
            if (light.sRGBTexture) { light.sRGBTexture=false; light.SaveAndReimport(); }
        }
        if (id=="YaeMiko")
        {
            maps.Add("Assets/AssetsRaw/StarRail/CommonRaw/Actor/HuangQuan/Tex/Face/_FaceMap.tga");
            maps.Add("Assets/AssetsRaw/StarRail/CommonRaw/Actor/JinLiu/Tex/Face/FaceMap.tga");
        }
        foreach(var path in maps)
        {
            var map = AssetImporter.GetAtPath(path) as TextureImporter;
            if (map && (map.sRGBTexture || map.mipmapEnabled))
            {
                map.sRGBTexture=false;
                map.mipmapEnabled=false;
                map.SaveAndReimport();
            }
        }
        var importer=AssetImporter.GetAtPath(Root+id+".fbx") as ModelImporter;
        Require(importer,"FBX importer missing");
        if(Mathf.Abs(importer.globalScale-100f)>.01f)
        {
            // The downloaded FBX imports at 1/100 scale.
            importer.globalScale=100f;importer.SaveAndReimport();
        }
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+id+".fbx");
        var bodyShader=Shader.Find("LcL/ToonBody");
        var faceShader=Shader.Find("LcL/ToonFace");
        Require(source&&bodyShader&&faceShader,"Source model or project shader missing");
        Require(!ShaderUtil.ShaderHasError(bodyShader)&&!ShaderUtil.ShaderHasError(faceShader),id+" shader has compilation errors");
        var config=JsonUtility.FromJson<Parameters>(File.ReadAllText(Root+"MaterialParams.json"));
        var materials=config.parts.ToDictionary(p=>p.part,p=>MaterialFor(p,bodyShader,faceShader));

        if (Furina) materials.Add("Effect", MaterialFor(ReadEffect(),bodyShader,faceShader));
        var root=new GameObject(id);
        var model=UnityEngine.Object.Instantiate(source,root.transform,false);
        model.name="AuthoredRig";
        Texture2D diffuse=null,lightmap=null;
        try
        {
            foreach(var component in model.GetComponentsInChildren<Animator>(true))component.enabled=false;
            // The FBX includes opaque proxy volumes for the source engine's AO pass.
            foreach(var proxy in model.GetComponentsInChildren<MeshRenderer>(true))
                if (proxy.name.StartsWith("AO_Bip001 ", StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(proxy.GetComponent<MeshFilter>());
                    UnityEngine.Object.DestroyImmediate(proxy);
                }
            foreach(var effect in model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="EffectMesh" ||
                ((paintedStockings || Furina) && r.name=="EyeStar")))
                effect.gameObject.SetActive(false);
            var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.gameObject.activeSelf).ToArray();
            var body=renderers.Single(r=>r.name=="Body");
            // The padded animation bounds on Furina extend below both soles.
            var bounds=Furina ? body.sharedMesh.bounds : renderers[0].bounds;
            if (!Furina) foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Require(bounds.size.y>1.2f&&bounds.size.y<2.3f,"Unexpected normalized character height "+bounds.size.y);
            model.transform.localPosition-=Vector3.up*bounds.min.y;
            float height=bounds.size.y;
            diffuse=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            lightmap=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            diffuse.LoadImage(File.ReadAllBytes(Root+"Textures/"+LegAtlas+"_Diffuse.png"));
            lightmap.LoadImage(File.ReadAllBytes(Root+"Textures/"+LegAtlas+"_LightMap.png"));

            int legCount=0,sourceSkinCount=0;var skinBands=new int[5];
            foreach(var renderer in renderers)
            {
                var mesh=UnityEngine.Object.Instantiate(renderer.sharedMesh);
                mesh.name=prefix+"_"+renderer.name;
                var sourceNames=renderer.sharedMaterials.Select(m=>m?m.name:"").ToArray();
                var bound=sourceNames.Select(n=>materials[n.Substring(n.LastIndexOf('_')+1)]).ToArray();
                renderer.sharedMaterials=bound;
                SmoothedOutline(mesh);
                if(renderer==body)
                {
                    int sub=Array.FindIndex(sourceNames,n=>n.EndsWith("_"+LegAtlas));
                    Require(sub>=0&&mesh.boneWeights.Length==mesh.vertexCount,"Original body skinning is incomplete");
                    var feet=paintedStockings ? StockingFeet(mesh,sub) : null;
                    var allowed=new bool[mesh.vertexCount];foreach(int i in mesh.GetIndices(sub))allowed[i]=true;
                    // Express the bind mesh in the same units as the shared knee
                    // and cuff chart. Invert the scale in every bindpose so the
                    // skinned vertices, bones and original proportions stay put.
                    float scale=Furina ? 1f : .855f;
                    var vertices=mesh.vertices;
                    for(int i=0;i<vertices.Length;i++) vertices[i]*=scale;
                    mesh.vertices=vertices;
                    var inverse=Matrix4x4.Scale(Vector3.one/scale);
                    mesh.bindposes=mesh.bindposes.Select(m=>m*inverse).ToArray();
                    var weights=mesh.boneWeights;var chart=new List<Vector4>(mesh.vertexCount);
                    var sides=renderer.bones.Select(b=>b?LegSide(b.name):0).ToArray();
                    var uv=mesh.uv;
                    for(int i=0;i<mesh.vertexCount;i++)
                    {
                        var p=vertices[i];
                        float left=0,right=0;var w=weights[i];
                        void Add(int index,float value)
                        {
                            if(index<0||index>=sides.Length)return;
                            if(sides[index]<0)left+=value;else if(sides[index]>0)right+=value;
                        }
                        Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);
                        // The shoe, metal bands and several disconnected toe islands
                        // share the same slot and foot bones. Use the authored skin
                        // band here as well as for per-pixel shading and picking.
                        bool leg=allowed[i] && p.y<.831f && Mathf.Max(left,right)>.30f;
                        if (Furina)
                        {
                            // Follow the skin ID across all UV seams, including the small
                            // island behind the left pendant. Exclude the shoe and shorts.
                            leg = leg && p.y >= .125f && p.y <= .736f &&
                                lightmap.GetPixel((int)(uv[i].x*lightmap.width),(int)(uv[i].y*lightmap.height)).a >= .8f;
                        }
                        else if (paintedStockings)
                        {
                            // The last thigh ring blends into the pelvis. Include
                            // whole faces across the scalloped trim on this UV island.
                            bool hip=allowed[i] && p.y>.74f && p.y<.88f && uv[i].x>.70f
                                && uv[i].y>.37f && uv[i].y<.54f && Mathf.Abs(p.x)<.17f;
                            leg = hip || (leg && (p.y > .17f || feet.Contains(i)));
                        }
                        else if(leg && p.y<.14f)
                            leg=lightmap.GetPixelBilinear(uv[i].x,uv[i].y).a>=.8f;
                        chart.Add(leg ? new Vector4(p.x,p.y,p.z,Mathf.Sign(p.x)) : Vector4.zero);
                        if(leg)
                        {
                            legCount++;
                            var color=diffuse.GetPixelBilinear(uv[i].x,uv[i].y);
                            var lm=lightmap.GetPixelBilinear(uv[i].x,uv[i].y);
                            if(color.r>.65f&&color.g>.42f&&color.r>color.b+.012f&&color.r-color.b<.45f)
                            {sourceSkinCount++;skinBands[Mathf.Min(4,Mathf.FloorToInt(lm.a*5))]++;}
                        }
                    }
                    var refined=StockingSubdivision.Create(mesh,chart.ToArray(),sub);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh=refined;
                    mesh.name=prefix+"_Body";
                    BindFringe(renderer,mesh,Array.FindIndex(sourceNames,n=>n.EndsWith("_Hair")));
                    WriteSurface(mesh,lightmap);
                }
                renderer.sharedMesh=SaveMesh(mesh,mesh.name);
                renderer.quality=SkinQuality.Bone4;
                var local=renderer.localBounds;local.Expand(.08f);renderer.localBounds=local;
            }
            Require(legCount>100&&sourceSkinCount>40,"Leg cloth chart has inadequate source coverage");
            Debug.Log(prefix.ToUpperInvariant()+"_CHART legVertices="+legCount+" skinCandidates="+sourceSkinCount+" skinBands="+string.Join(",",skinBands));
            var actor=root.AddComponent<StarRailWardrobeActor>();
            if (paintedStockings)
            {
                // These two rails form the lower crossed panel. Keep its authored
                // pose, but do not inherit the cuff's interactive twist.
                var forearm=Bone(model,"Bip001 R Forearm");
                Bone(model,"+SleeveB R A31").SetParent(forearm,true);
                Bone(model,"+SleeveB R A41").SetParent(forearm,true);
            }
            if (Furina)
            {
                actor.longHair=renderers.Single(r=>r.name=="EffectHair");
                Require(actor.longHair.bones.Count(t=>t.name.StartsWith("+HairB "))==8,
                    "Missing long hair chains");
                actor.longHair.enabled=false;
                actor.whiteOutfit=WhiteMaterials(body.sharedMaterials);
            }
            actor.characterId=id;
            actor.authoredRig=true;actor.fabricShader=bodyShader;actor.fabricRenderers=new[]{body};
            actor.chest=Bone(model,"Bip001 Spine2");actor.head=Bone(model,"Bip001 Head");
            actor.stockingData=AssetDatabase.LoadAssetAtPath<TextAsset>(Generated+prefix+"Surface.bytes");
            actor.stockingSlot=Array.IndexOf(body.sharedMaterials,materials[LegAtlas]);
            Require(actor.stockingData && actor.stockingSlot>=0,"Missing cloth data for "+id);
            actor.idleHair=Furina
                ? new[]{Bone(model,"+HairS L B31"),Bone(model,"+HairS R B31"),Bone(model,"+HairF R B31")}
                : paintedStockings
                ? body.bones.Where(t=>t.name=="+HairB L B01" || t.name=="+HairS L A11" || t.name=="+HairS R B11").ToArray()
                : model.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("+Hair")&&(t.name.EndsWith("A51")||t.name.EndsWith("A61"))).ToArray();
            Require(actor.idleHair.Length>0,"Missing hair roots for "+id);
            root.layer=LayerMask.NameToLayer("Actor");
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=root.layer;
            var result=PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            Require(result,"Failed to create local character prefab");
            AssetDatabase.SaveAssets();
            Validate();
            StarRailWardrobeBake.RegisterActors(actor.characterId);
            AssetDatabase.Refresh();
            Debug.Log(prefix.ToUpperInvariant()+"_BAKE PASS height="+height+" skinnedRenderers="+renderers.Length+" authoredBones="+body.bones.Length+" hairJoints="+actor.idleHair.Length);
        }
        finally
        {
            if(diffuse)UnityEngine.Object.DestroyImmediate(diffuse);
            if(lightmap)UnityEngine.Object.DestroyImmediate(lightmap);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    void WriteSurface(Mesh mesh, Texture2D map)
    {
        var chart=new List<Vector4>(); mesh.GetUVs(2,chart);
        string path=Generated+prefix+"Surface.bytes";
        var indices=mesh.triangles;
        using(var writer=new BinaryWriter(File.Create(path)))
        {
            writer.Write(StockingSurface.Format);
            var pixels=map.GetPixels32();
            var bits=new byte[(pixels.Length+7)/8];
            int threshold=paintedStockings ? 51 : 204;
            for(int i=0;i<pixels.Length;i++)
                if(pixels[i].a>=threshold) bits[i>>3]|=(byte)(1<<(i&7));
            writer.Write(map.width);writer.Write(map.height);writer.Write(bits);
            writer.Write(mesh.vertexCount);writer.Write(indices.Length);
            // Outfit picking uses live skin weights rather than fixed triangle labels.
            writer.Write(new byte[indices.Length/3*2]);
            StockingGrid.Bake(writer,1,chart.ToArray(),indices);
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        Debug.Log(prefix.ToUpperInvariant()+"_GRID vertices="+mesh.vertexCount+" cloth="+chart.Count(v=>Mathf.Abs(v.w)==1));
    }

    internal void Validate()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        Require(prefab,id+" prefab missing");
        var root=UnityEngine.Object.Instantiate(prefab);
        try
        {
            var actor=root.GetComponent<StarRailWardrobeActor>();
            Require(actor&&actor.authoredRig&&actor.head&&actor.chest&&actor.fabricShader,"Authored actor adapter missing");
            Require(!root.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled && r.name.StartsWith("AO_Bip001 ", StringComparison.Ordinal)),
                "Source AO proxy visible on "+id);
            var body=actor.fabricRenderers.Single();
            Require(body.bones.Length>=100&&body.sharedMesh.boneWeights.Length==body.sharedMesh.vertexCount,"Original skin weights lost");
            var chart=new List<Vector4>();body.sharedMesh.GetUVs(2,chart);
            Require(chart.Count==body.sharedMesh.vertexCount&&chart.Count(x=>Mathf.Abs(x.w)>.5f)>100,"Fabric chart missing");
            var original=body.sharedMaterials;
            Require(original.Length==3&&original.All(m=>m&&m.shader.name=="LcL/ToonBody"),"Body material not using own Genshin shader");
            Require(root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="Face").Single().sharedMaterial.shader.name=="LcL/ToonFace","Face shader not retained");
            int index=Array.FindIndex(actor.Styles,s=>s.HasHem);
            Require(index>=0,"Wardrobe presets not loaded");
            var face=root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Face").sharedMaterial;
            Require(face.GetTexture("_FaceMapTex")==Tex("Face_LightMap") && FaceIds && face.GetTexture("_LightMapTex")==FaceIds,"Face maps reversed");
            Require(actor.stockingData && original[actor.stockingSlot].GetFloat("_WardrobePart")==LegPart,"Body atlas not bound to stocking solver");
            actor.BindSharedStage();
            var chest=actor.chest.localRotation;var head=actor.head.localRotation;
            for(int i=0;i<20;i++)actor.Tick(.05f);
            Require(Quaternion.Angle(chest,actor.chest.localRotation)>.05f,"Authored rig idle did not move");
            actor.ToggleIdle();
            Require(Quaternion.Angle(chest,actor.chest.localRotation)<.05f&&Quaternion.Angle(head,actor.head.localRotation)<.05f,"Original pose not restored");
            Debug.Log(prefix.ToUpperInvariant()+"_VALIDATE PASS bones="+body.bones.Length+" styles="+actor.Styles.Length);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
}
