using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class StarRailWardrobeBake
{
    const string Root = "Assets/AssetsRaw/StarRail/";
    const string Catalog = Root + "Resources/StarRail/";
    const string Sources = Root + "SourcePrefabs/";
    const string Generated = Root + "Generated/";
    static readonly string[] Ids = { "HuangQuan", "JinLiu" };

    [MenuItem("Tools/Silk and Shade/Bake local Star Rail wardrobe")]
    public static void Run()
    {
        if (!Directory.Exists(Root)) throw new InvalidOperationException("Import the local Star Rail resources first.");
        Directory.CreateDirectory(Generated);
        Directory.CreateDirectory(Catalog + "Adapted");
        Directory.CreateDirectory(Sources);
        AssetDatabase.Refresh();
        foreach (string id in Ids)
        {
            string sourcePath = Sources + id + ".prefab";
            if (!File.Exists(sourcePath)) sourcePath = Catalog + id + ".prefab";
            string modelPath = Root + "CommonRaw/Actor/" + id + "/" + id + ".fbx";
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (!importer) throw new InvalidDataException("Missing model: " + modelPath);
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (!source) throw new InvalidDataException("Missing prefab: " + sourcePath);
            Bake(source, id);
        }
        AssetDatabase.SaveAssets();
        Validate();
        foreach (string id in Ids)
        {
            // Keep only generated character prefabs in Resources.
            string oldPath = Catalog + id + ".prefab";
            if (File.Exists(oldPath) && !File.Exists(Sources + id + ".prefab"))
            {
                string error = AssetDatabase.MoveAsset(oldPath, Sources + id + ".prefab");
                if (!string.IsNullOrEmpty(error)) throw new InvalidDataException(error);
            }
        }
        RegisterActors(Ids);
        AssetDatabase.Refresh();
        AssetDatabase.SaveAssets();
        Debug.Log("STAR_RAIL_BAKE PASS");
    }

    [Serializable] sealed class Roster { public string[] ids; }

    // A bake owns only its own entries. Keep the ordering of other registered actors.
    internal static void RegisterActors(params string[] added)
    {
        const string path = Catalog + "Catalog.json";
        bool exists = File.Exists(path);
        var roster = exists ? JsonUtility.FromJson<Roster>(File.ReadAllText(path))
                            : new Roster { ids = Array.Empty<string>() };
        if (roster?.ids == null) throw new InvalidDataException("Invalid character catalog: " + path);
        // Recover the original lineup on a fresh checkout with local prefabs.
        var prior = exists ? roster.ids : Ids.Concat(new[] { "YaeMiko", "Raiden", "Furina" })
            .Where(id => Resources.Load<GameObject>("StarRail/Adapted/" + id));
        var ids = prior.Concat(added).Distinct(StringComparer.Ordinal).ToArray();
        foreach (string id in ids)
        {
            if (string.IsNullOrEmpty(id) || id == "Keqing" || !id.All(c => char.IsLetterOrDigit(c) || c == '_'))
                throw new InvalidDataException("Invalid character ID: " + id);
            var prefab = Resources.Load<GameObject>("StarRail/Adapted/" + id);
            if (!prefab || !prefab.TryGetComponent<StarRailWardrobeActor>(out var actor) || actor.characterId != id)
                throw new InvalidDataException("Missing or mismatched wardrobe actor: " + id);
        }
        if (exists && roster.ids.SequenceEqual(ids)) return;
        roster.ids = ids;
        Directory.CreateDirectory(Catalog);
        File.WriteAllText(path, JsonUtility.ToJson(roster));
    }

    static T Save<T>(T asset, string path) where T : UnityEngine.Object
    {
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old)
        {
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }
        // CopySerialized can retain the previous native vertex buffer when
        // the number of vertices changes. Replace all streams on the same GUID.
        if (asset is Mesh src && old is Mesh dst)
        {
            dst.Clear(false);
            dst.indexFormat = src.indexFormat;
            dst.vertices = src.vertices;
            dst.normals = src.normals;
            dst.tangents = src.tangents;
            dst.colors32 = src.colors32;
            dst.uv = src.uv;
            dst.uv2 = src.uv2;
            var chart = new List<Vector4>();
            src.GetUVs(2,chart);
            if (chart.Count>0) dst.SetUVs(2,chart);
            dst.bindposes = src.bindposes;
            dst.boneWeights = src.boneWeights;
            dst.subMeshCount = src.subMeshCount;
            for (int i=0; i<src.subMeshCount; i++) dst.SetTriangles(src.GetTriangles(i),i);
            dst.bounds = src.bounds;
        }
        else EditorUtility.CopySerialized(asset,old);
        EditorUtility.SetDirty(old);
        UnityEngine.Object.DestroyImmediate(asset);
        return old;
    }

    static TextAsset WriteSurface(Mesh mesh, string id)
    {
        var chart = new List<Vector4>();
        mesh.GetUVs(2,chart);
        var indices = mesh.triangles;
        if (chart.Count != mesh.vertexCount || indices.Any(i => i<0 || i>=chart.Count))
            throw new InvalidDataException($"{id} chart={chart.Count} vertices={mesh.vertexCount} maxIndex={indices.Max()}");
        string path = Generated + id + "Surface.bytes";
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(StockingSurface.Format);
            // Coverage is isolated by the leg submesh, with no shared atlas
            // pixels from boots, clasps or the coat to mask a second time.
            writer.Write(1); writer.Write(1); writer.Write((byte)1);
            writer.Write(mesh.vertexCount); writer.Write(indices.Length);
            writer.Write(new byte[indices.Length / 3 * 2]);
            StockingGrid.Bake(writer,1,chart.ToArray(),indices);
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        Debug.Log($"STAR_RAIL_SURFACE {id} left={chart.Count(v=>v.w<0)} right={chart.Count(v=>v.w>0)}");
        return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
    }

    static void Bake(GameObject source, string id)
    {
        var root = UnityEngine.Object.Instantiate(source);
        root.name = id;
        try
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var face = root.transform.Find("Face").GetComponent<MeshRenderer>().bounds;
            var actor = root.AddComponent<StarRailWardrobeActor>();
            actor.characterId = id;
            var rig = new StarRailRig(actor,root.transform.InverseTransformPoint(face.center)-Vector3.up*face.extents.y*1.05f);
            var bones = rig.Bones;
            foreach (var filter in filters)
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !filter.sharedMesh || filter.sharedMesh.subMeshCount!=1 ||
                    filter.transform.localToWorldMatrix != root.transform.localToWorldMatrix)
                    throw new InvalidDataException("Unexpected capture layout: "+id+"/"+filter.name);
                var bounds = filter.sharedMesh.bounds;
                var mesh = rig.Skin(UnityEngine.Object.Instantiate(filter.sharedMesh),filter.name);
                mesh.name = id + "_" + filter.name;
                var materials = renderer.sharedMaterials;
                var shadow = renderer.shadowCastingMode;
                bool receive = renderer.receiveShadows;
                var go = filter.gameObject;
                UnityEngine.Object.DestroyImmediate(renderer);
                UnityEngine.Object.DestroyImmediate(filter);
                var skin = go.AddComponent<SkinnedMeshRenderer>();
                if (go.name=="Body")
                {
                    var knit = new Material(Shader.Find("LcL/ToonBody")) { name = id + "_Knit" };
                    knit.SetFloat("_WardrobePart",1);
                    // Alpha in a Star Rail diffuse atlas is not an emission mask.
                    knit.SetFloat("_MainTexAlphaUse",0);
                    // Only the upper, partially boot-covered panel is visible on these rigs.
                    knit.SetFloat("_SpecMulti3",.16f);
                    knit.SetFloat("_Shininess3",12.5f);
                    knit.SetFloat("_OutlineWidth",.03f);
                    knit.SetFloat("_OutlineCorrectionWidth",1);
                    knit.SetTexture("_MainTex",materials[0].GetTexture("_BaseMap"));
                    actor.knitMaterial = Save(knit,Generated + knit.name + ".mat");
                    actor.fabricShader = actor.knitMaterial.shader;
                    actor.fabricRenderers = new[] {skin};
                    actor.stockingSlot = 1;
                    actor.stockingData = WriteSurface(mesh,id);
                    materials = new[] {materials[0], materials[0]};
                }
                skin.sharedMesh = Save(mesh,Generated + mesh.name + ".asset");
                skin.sharedMaterials = materials;
                skin.rootBone = root.transform;
                skin.bones = bones;
                skin.quality = SkinQuality.Bone4;
                skin.shadowCastingMode = shadow;
                skin.receiveShadows = receive;
                bounds.Expand(new Vector3(.48f,.16f,.62f));
                skin.localBounds = bounds;
            }
            if (!PrefabUtility.SaveAsPrefabAsset(root, Catalog + "Adapted/" + id + ".prefab"))
                throw new InvalidDataException("Failed to save " + id);
            Debug.Log($"STAR_RAIL_BAKE {id} parts={filters.Length} joints={bones.Length}");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [MenuItem("Tools/Silk and Shade/Validate local Star Rail wardrobe")]
    public static void Validate()
    {
        foreach (string id in Ids)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Catalog + "Adapted/" + id + ".prefab");
            if (!prefab) throw new InvalidDataException("Missing adapted prefab " + id);
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var adapter = instance.GetComponent<StarRailWardrobeActor>();
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (!adapter || !adapter.chest || !adapter.head || !adapter.fabricShader || ShaderUtil.ShaderHasError(adapter.fabricShader) || skins.Length < 5)
                    throw new InvalidDataException(id + " rig invalid");
                foreach (var skin in skins)
                {
                    if (skin.bones.Length < 40 || skin.sharedMesh.bindposes.Length != skin.bones.Length ||
                        skin.sharedMesh.vertexCount != skin.sharedMesh.boneWeights.Length)
                        throw new InvalidDataException(id + " invalid bone binding " + skin.name);
                    foreach (var w in skin.sharedMesh.boneWeights)
                        if (!(w.weight0 > 0) || Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1) > .001f)
                            throw new InvalidDataException(id + " invalid skin weights");
                    foreach (var mat in skin.sharedMaterials)
                        if (!mat || !mat.shader || ShaderUtil.ShaderHasError(mat.shader))
                            throw new InvalidDataException(id + " invalid shader " + skin.name);
                }
                if (adapter.Styles.Length == 0) throw new InvalidDataException("Wardrobe presets missing");
                if (!adapter.stockingData || !adapter.knitMaterial || adapter.fabricRenderers.Single().sharedMesh.subMeshCount != 2)
                    throw new InvalidDataException(id+" stocking surface not bound");
                var body = adapter.fabricRenderers.Single().sharedMesh;
                var chart = new List<Vector4>();
                body.GetUVs(2,chart);
                if (chart.Count != body.vertexCount || body.GetTriangles(1).Any(i=>i>=chart.Count || Mathf.Abs(chart[i].w)!=1))
                    throw new InvalidDataException(id+" fabric topology changed after serialization");
                adapter.BindSharedStage();
                Quaternion initial = adapter.chest.localRotation;
                for (int frame = 0; frame < 30; frame++) adapter.Tick(.05f);
                if (Quaternion.Angle(initial, adapter.chest.localRotation) <= .001f)
                    throw new InvalidDataException("Idle did not move");
                adapter.ToggleIdle();
                for (int frame=0; frame<16; frame++) adapter.Tick(1f/60);
                if (Quaternion.Angle(adapter.chest.localRotation, Quaternion.identity) > .001f)
                    throw new InvalidDataException("Rest pose did not reset");
                Debug.Log("STAR_RAIL_VALIDATE PASS " + id + " parts=" + skins.Length + " styles=" + adapter.Styles.Length);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
