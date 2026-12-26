using UnityEngine;

// One artist-friendly calibration baseline with only small per-character
// adjustments. Stored in each renderer's property block, never as global
// state, so the Genshin materials and other characters are unaffected.
internal static class StarRailLookProfile
{
    internal static readonly int Look = Shader.PropertyToID("_SRLook");
    internal static readonly int Detail = Shader.PropertyToID("_SRLookDetail");

    internal static void Apply(Renderer renderer, string id, MaterialPropertyBlock block, float strength)
    {
        var mat = renderer.sharedMaterial;
        if (!mat || !mat.HasProperty(Look)) return;
        bool jingliu = id == "JinLiu";
        bool face = mat.shader.name == "LcL/StarRail/ToonFace";
        bool hair = !face && mat.HasProperty("_TOON_HAIR") && mat.GetFloat("_TOON_HAIR") > 0.5f;
        bool eyes = renderer.name == "Eye";
        Vector4 look, detail;
        if (face)
        {
            look = new Vector4(strength, jingliu ? 1.08f : 1.10f, .55f, .63f);
            detail = new Vector4(.76f,.43f,.89f,0);
        }
        else if (hair)
        {
            look = new Vector4(strength, jingliu ? .95f : 1.04f, jingliu ? .92f : 1.12f, .64f);
            detail = new Vector4(.95f,.88f,.94f, jingliu ? .92f : .95f);
            if (renderer.name == "Hair2") look.w = .62f;
        }
        else if (eyes)
        {
            look = new Vector4(strength,1f,.70f,.70f);
            detail = new Vector4(.40f,.45f,.80f,0);
        }
        else
        {
            look = new Vector4(strength, jingliu ? 1.09f : 1.11f, jingliu ? 1.17f : 1.32f, .70f);
            detail = new Vector4(.92f,.90f,.92f,0);
        }
        renderer.GetPropertyBlock(block);
        block.SetVector(Look,look);
        block.SetVector(Detail,detail);
        // The atlas encodes its own occlusion. Reduce the extra silhouette
        // shadow, and tint the existing depth rim without changing the stage.
        if (!face && !eyes)
        {
            block.SetFloat("_ES_RimShadowIntensity", Mathf.Lerp(mat.GetFloat("_ES_RimShadowIntensity"), .46f, strength));
            var edge = jingliu ? new Vector4(.54f,.83f,1.0f,1.32f) : new Vector4(.78f,.58f,1.0f,1.32f);
            block.SetVector("_ES_RimLightColor", Vector4.Lerp(mat.GetVector("_ES_RimLightColor"),edge,strength));
        }
        renderer.SetPropertyBlock(block);
        block.Clear();
    }
}
