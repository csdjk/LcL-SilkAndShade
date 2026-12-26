using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WuwaURP;

// Both the sandals and the single thorn anklet use the original materials.
// The actor, mirror, depth and ink passes all share one detachable renderer.
internal sealed partial class TideFootwear : IDisposable
{
    const int Magic = 0x46574B54; // TKWF
    const int Version = 2;
    readonly SkinnedMeshRenderer sandals;
    readonly Mesh sandalMesh;
    readonly WuwaCamera rig;
    readonly sbyte[] shoeFaces;
    readonly bool[] hiddenFaces;
    internal StockingSurface.Part Body { get; }

    internal bool Anklet { get; }
    public bool Bare => Removed == (Anklet ? 2 : 3);
    public bool Supported => sandals != null;
    internal SkinnedMeshRenderer Model => sandals;

    static Dictionary<int, HashSet<int>> ReadSandals(Mesh body)
    {
        var mask = Resources.Load<TextAsset>("Tide/KatixiyaFootwear");
        if (!mask) throw new InvalidDataException("Missing Tide footwear mask");
        using var reader = new BinaryReader(new MemoryStream(mask.bytes));
        if (reader.ReadInt32() != Magic || reader.ReadInt32() != Version || reader.ReadInt32() != body.vertexCount)
            throw new InvalidDataException("Tide footwear mask does not match " + body.name);
        int slotCount = reader.ReadInt32();
        var hidden = new Dictionary<int, HashSet<int>>();
        for (int s = 0; s < slotCount; s++)
        {
            int slot = reader.ReadInt32();
            int count = reader.ReadInt32();
            if (slot < 0 || slot >= body.subMeshCount)
                throw new InvalidDataException("Invalid Tide footwear slot " + slot);
            if (!hidden.TryAdd(slot, new HashSet<int>()))
                throw new InvalidDataException("Duplicate Tide footwear slot " + slot);
            var tris = body.GetTriangles(slot);
            for (int i = 0; i < count; i++)
            {
                int t = reader.ReadInt32();
                if (t < 0 || t * 3 + 2 >= tris.Length || tris.Length == 0)
                    throw new InvalidDataException("Tide footwear triangle out of range in slot " + slot);
                hidden[slot].Add(t);
            }
        }
        PrepareSkin(body, reader);
        if (reader.BaseStream.Position != reader.BaseStream.Length)
            throw new InvalidDataException("Unexpected Tide footwear mask length");
        if (hidden.Count == 0) throw new InvalidDataException("Empty Tide footwear mask");

        return hidden;
    }

    internal TideFootwear(SkinnedMeshRenderer actor, WuwaCamera rig, bool anklet)
    {
        this.rig = rig;
        Anklet = anklet;
        var body = actor.sharedMesh;
        if (!body || body.vertexCount == 0)
            throw new InvalidDataException("Invalid Tide body mesh");
        skinBones = actor.bones;
        var hidden = Anklet ? FindAnklet(body, skinBones) : ReadSandals(body);

        // Retain the original triangle order for picking. Only the skin has a
        // knit chart, so a strap can be tapped without stretching the strap.
        Body = new StockingSurface.Part(null, actor.transform, "body", actor);
        shoeFaces = new sbyte[Body.triangles.Length / 3];
        hiddenFaces = new bool[shoeFaces.Length];
        var shoeSlots = new List<int>[body.subMeshCount];
        // Removing later submeshes first keeps each original index start valid.
        for (int slot = body.subMeshCount - 1; slot >= 0; slot--)
        {
            if (!hidden.TryGetValue(slot, out var hide) || hide.Count == 0)
                continue;
            var tris = body.GetTriangles(slot);
            int first = (int)body.GetIndexStart(slot) / 3;
            var shoe = new List<int>(hide.Count * 3);
            var skin = new List<int>(tris.Length - hide.Count * 3);
            for (int t = 0; t < tris.Length / 3; t++)
            {
                bool isShoe = hide.Contains(t);
                if (isShoe)
                {
                    int side = Body.BindPosition(tris[t * 3]).x < 0 ? -1 : 1;
                    if (Body.BindPosition(tris[t * 3 + 1]).x * side <= 0 ||
                        Body.BindPosition(tris[t * 3 + 2]).x * side <= 0)
                        throw new InvalidDataException("Sandal triangle crosses the centre line");
                    shoeFaces[first + t] = (sbyte)side;
                }
                var target = isShoe ? shoe : skin;
                target.Add(tris[t * 3]);
                target.Add(tris[t * 3 + 1]);
                target.Add(tris[t * 3 + 2]);
            }
            if (shoe.Count == 0)
                throw new InvalidDataException("Tide footwear mask separates no triangles in slot " + slot);
            shoeSlots[slot] = shoe;
            body.SetTriangles(skin.ToArray(), slot, false);
        }
        body.RecalculateBounds();
        Vector3[] contact;
        sandalMesh = Anklet ? BuildAnklet(body,shoeSlots,out contact) : BuildSandals(body,shoeSlots,out contact);

        var go = new GameObject(Anklet ? "Fleurdelys anklet" : "Katixiya sandals");
        go.layer = actor.gameObject.layer;
        go.transform.SetParent(actor.transform, false);
        sandals = go.AddComponent<SkinnedMeshRenderer>();
        sandals.sharedMesh = sandalMesh;
        sandals.bones = skinBones;
        sandals.rootBone = actor.rootBone;
        sandals.sharedMaterials = actor.sharedMaterials;
        sandals.localBounds = actor.localBounds;
        sandals.quality = actor.quality;
        sandals.updateWhenOffscreen = actor.updateWhenOffscreen;
        sandals.forceMatrixRecalculationPerRender = actor.forceMatrixRecalculationPerRender;
        sandals.shadowCastingMode = actor.shadowCastingMode;
        sandals.receiveShadows = actor.receiveShadows;
        sandals.lightProbeUsage = actor.lightProbeUsage;
        sandals.reflectionProbeUsage = actor.reflectionProbeUsage;
        sandals.motionVectorGenerationMode = actor.motionVectorGenerationMode;
        sandals.allowOcclusionWhenDynamic = actor.allowOcclusionWhenDynamic;
        sandals.enabled = true;
        floor = new GameObject("Sandal contact").transform;
        floor.SetParent(go.transform, false);
        shoes = Anklet ? new[] { new Sandal(this,1,contact) }
            : new[] { new Sandal(this,-1,contact), new Sandal(this,1,contact) };
        if (rig) rig.footwear = sandals;
    }

    // The source uses the bands themselves as part of the foot surface.
    // Close those small gaps on the private body before building the picker.
    // Both sides retain their own UVs but must skin to exactly the same point.
    static void PrepareSkin(Mesh mesh, BinaryReader reader)
    {
        var positions = mesh.vertices;
        var normals = mesh.normals;
        var weights = mesh.boneWeights;
        int count = reader.ReadInt32();
        if (count <= 0 || count > mesh.vertexCount / 2)
            throw new InvalidDataException("Invalid sandal seam count");
        for (int seam = 0; seam < count; seam++)
        {
            int size = reader.ReadInt32();
            int a = reader.ReadInt32(), b = reader.ReadInt32();
            if (size < 2 || (uint)a >= positions.Length || (uint)b >= positions.Length)
                throw new InvalidDataException("Invalid sandal seam pair");
            Vector3 point = (positions[a] + positions[b]) * .5f;
            Vector3 normal = (normals[a] + normals[b]).normalized;
            for (int i = 0; i < size; i++)
            {
                int index = i == 0 ? a : i == 1 ? b : reader.ReadInt32();
                if ((uint)index >= positions.Length) throw new InvalidDataException("Invalid sandal seam vertex");
                positions[index] = point;
                normals[index] = normal;
                weights[index] = weights[a];
            }
        }
        mesh.vertices = positions;
        mesh.normals = normals;
        mesh.boneWeights = weights;
        // Only the two skin islands with painted-on straps have UV overrides.
        var uv = mesh.uv;
        int patches = reader.ReadInt32();
        if (patches <= 0 || patches > uv.Length)
            throw new InvalidDataException("Invalid foot UV count");
        for (int i = 0; i < patches; i++)
        {
            int index = reader.ReadInt32();
            if ((uint)index >= uv.Length) throw new InvalidDataException("Invalid foot UV vertex");
            uv[index] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }
        mesh.uv = uv;
    }

    public void Dispose()
    {
        // During scene unload the child renderer can be gone before the
        // actor's OnDestroy. The separate simulation scene still belongs to us.
        physics?.Dispose();
        physics = null;
        Body.hiddenTriangles = null;
        if (rig && rig.footwear == sandals) rig.footwear = null;
        foreach (var shoe in shoes) ReleaseObject(shoe.mesh);
        ReleaseObject(sandalMesh);
        if (sandals)
        {
            sandals.enabled = false;
            ReleaseObject(sandals.gameObject);
        }
    }

    static void ReleaseObject(UnityEngine.Object obj)
    {
        if (!obj) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
        else UnityEngine.Object.DestroyImmediate(obj);
    }
}
