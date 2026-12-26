using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class YaeSandals
{
    // Preserve every material island. Keqing's shoe trim is in the hair
    // renderer, Raiden's anklet in two slots, Furina's bows in the outfit.
    // The old feet share a material and some joints with the shoes. Split
    // along disconnected UV islands rather than cutting through a triangle.
    bool[] EmbeddedHose(Vector3[] positions,int[] triangles)
    {
        int[] parent=new int[positions.Length];
        for(int i=0;i<parent.Length;i++) parent[i]=i;
        int Root(int v)
        {
            while(parent[v]!=v) v=parent[v]=parent[parent[v]];
            return v;
        }
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=Root(triangles[i]);
            parent[Root(triangles[i+1])]=a;
            parent[Root(triangles[i+2])]=a;
        }
        var bounds=new Bounds[parent.Length];
        for(int i=0;i<parent.Length;i++) bounds[i]=new Bounds(positions[i],Vector3.zero);
        for(int i=0;i<parent.Length;i++) bounds[Root(i)].Encapsulate(positions[i]);
        var hose=new bool[parent.Length];
        for(int i=0;i<parent.Length;i++)
        {
            var b=bounds[Root(i)];
            // Keqing's instep goes up to the ankle. Raiden's toe cap
            // sits above the sole, below the strap and spans both toes.
            hose[i]=hover.Costume=="keQing2" ? b.max.y>.10f :
                b.min.y>.03f && b.max.y<.07f && b.size.z>.09f;
        }
        return hose;
    }

    bool[] hoseIslands;

    internal void BuildCostumeShoe(int side,Transform foot,Vector3[] positions,StockingSurface.Part trim)
    {
        var shoe=shoes[side<0 ? 0 : 1];
        shoe.foot=foot;
        shoe.yaw=hover.FootYaw(4,side);
        shoe.mount=Quaternion.Inverse(foot.rotation)*root.rotation*shoe.yaw;
        var ankle=root.InverseTransformPoint(foot.position);
        var rotation=Quaternion.Inverse(shoe.yaw);
        bool raiden=hover.Costume=="Raiden";
        bool boot=hover.Costume=="Furina";
        if(!boot && hoseIslands==null) hoseIslands=EmbeddedHose(positions,surface.body.triangles);

        Mesh Extract(bool accessory,out Material[] materials)
        {
            var mesh=new Mesh();
            var vertices=new List<Vector3>();
            var colors=new List<Color32>();
            var uv=new List<Vector2>();
            var normals=new List<Vector3>();
            var tangents=new List<Vector4>();
            var slots=new List<Material>();
            var indices=new List<List<int>>();
            void Add(StockingSurface.Part part,bool decoration)
            {
                var renderer=part.renderer;
                var source=renderer.sharedMesh;
                // Keqing's HairInteractive discards CPU data after upload. Bake its
                // two ornaments in the same bind pose used by the body sample.
                if(decoration)
                {
                    source=new Mesh();
                    renderer.BakeMesh(source);
                }
                var palette=renderer.bones;
                var tex=source.uv;
                var tint=source.colors32;
                var tangent=source.tangents;
                var toRoot=root.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
                var baked=decoration ? source.vertices : null;
                var bakedNormals=decoration ? source.normals : null;
                var map=new Dictionary<int,int>();
                int Vertex(int v)
                {
                    if(map.TryGetValue(v,out int n)) return n;
                    map.Add(v,n=vertices.Count);
                    var p=decoration ? toRoot.MultiplyPoint3x4(baked[v]) : positions[v];
                    if(decoration) p.x+=side*.004f;
                    vertices.Add(p);
                    uv.Add(tex[v]);
                    colors.Add(tint.Length==0 ? new Color32(255,255,255,255) : tint[v]);
                    normals.Add(toRoot.MultiplyVector(decoration ? bakedNormals[v] : part.normals[v]).normalized);
                    var t=tangent.Length==0 ? new Vector4(1,0,0,1) : tangent[v];
                    int joint=part.weights[v].boneIndex0;
                    var d=(decoration ? toRoot : root.worldToLocalMatrix*palette[joint].localToWorldMatrix*part.poses[joint]).MultiplyVector(t).normalized;
                    tangents.Add(new Vector4(d.x,d.y,d.z,t.w));
                    return n;
                }
                var sourceMaterials=renderer.sharedMaterials;
                int start=0;
                for(int s=0;s<source.subMeshCount;s++)
                {
                    int end=start+(int)source.GetIndexCount(s);
                    var faces=new List<int>();
                    if(raiden && (s!=surface.materialIndex)!=accessory) { start=end; continue; }
                    bool Belongs(int v)
                    {
                        var joint=palette[part.weights[v].boneIndex0];
                        if(decoration) return joint==foot;
                        if(positions[v].x*side<=0 || positions[v].y>.222f) return false;
                        if(!boot && hoseIslands[v]) return false;
                        if(trim!=null) return joint==foot || joint.IsChildOf(foot);
                        return surface.bind[v].w==0 && (joint==foot || joint==foot.parent || joint.IsChildOf(foot));
                    }
                    for(int j=start;j<end;j+=3)
                    {
                        var t=part.triangles;
                        if(!Belongs(t[j]) || !Belongs(t[j+1]) || !Belongs(t[j+2])) continue;
                        faces.Add(Vertex(t[j])); faces.Add(Vertex(t[j+1])); faces.Add(Vertex(t[j+2]));
                    }
                    start=end;
                    if(faces.Count==0) continue;
                    indices.Add(faces);
                    slots.Add(!decoration && s==surface.materialIndex ? material : sourceMaterials[s]);
                }
                if(decoration) UnityEngine.Object.Destroy(source);
            }
            Add(surface.body,false);
            if(trim!=null)
            {
                // The original back of the pump was painted onto the stocking.
                // Give the tassel a curved leather counter attached to the sole.
                int leather=0;
                float best=float.PositiveInfinity;
                for(int i=0;i<vertices.Count;i++)
                {
                    float d=(vertices[i]-new Vector3(side*.04f,.039f,.108f)).sqrMagnitude;
                    if(d<best) { best=d; leather=i; }
                }
                int first=vertices.Count;
                const int steps=18;
                for(int k=0;k<=steps;k++)
                {
                    float a=(2f*k/steps-1)*1.95f;
                    float x=Mathf.Sin(a), z=-Mathf.Cos(a);
                    float h=1-Mathf.Pow(Mathf.Abs(a)/1.95f,5);
                    for(int row=0;row<2;row++)
                    {
                        var offset=new Vector3((.021f+.004f*row)*x,
                            .0515f+row*(.004f+.041f*h)-ankle.y,
                            -.004f+.012f*row+(.026f+.004f*row)*z);
                        vertices.Add(ankle+shoe.yaw*offset);
                        normals.Add(shoe.yaw*new Vector3(x,0,z));
                        uv.Add(uv[leather]);
                        colors.Add(colors[leather]);
                        tangents.Add(tangents[leather]);
                    }
                    if(k==steps) break;
                    int n=first+2*k;
                    indices[0].AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});
                }
                Add(trim,true);
            }
            if(vertices.Count==0) throw new InvalidOperationException("Missing costume shoe or accessory on "+foot.name);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.subMeshCount=slots.Count;
            for(int i=0;i<slots.Count;i++) mesh.SetTriangles(indices[i],i);
            materials=slots.ToArray();
            return mesh;
        }
        if(raiden && side>0)
        {
            var jewel=Extract(true,out var jewelry);
            Anklet=new YaeAnklet(jewel,jewelry,foot.parent,Floor,Physics,surface.body.renderer.gameObject.layer);
        }
        var go=new GameObject(side<0 ? "Sandal L" : "Sandal R"){layer=surface.body.renderer.gameObject.layer};
        go.transform.SetParent(foot,false);
        var shell=shoe.mesh=Extract(false,out var parts);
        shell.name=go.name;
        shell.MarkDynamic();
        shoe.triangles=shell.triangles;
        shoe.shape=shell.vertices;
        var normal=shell.normals;
        var tangent=shell.tangents;
        shoe.open=new Vector3[shoe.shape.Length];
        shoe.buffer=new Vector3[shoe.shape.Length];
        shoe.origin=rotation*(shell.bounds.center-ankle);
        for(int i=0;i<shoe.shape.Length;i++)
        {
            var p=rotation*(shoe.shape[i]-ankle);
            if(boot)
            {
                // The cuff is capped on the authored model. Recess both fan
                // centres to the lining so the opening has depth when empty.
                var throat=side<0 ? new Vector2(-.165f,.057f) : new Vector2(.092f,-.028f);
                var vertex=shoe.shape[i];
                if(vertex.y>.184f && (new Vector2(vertex.x,vertex.z)-throat).sqrMagnitude<.000016f)
                {
                    p.y=.016f;
                    normal[i]=Vector3.up;
                }
                float collar=Ease(-.06f,.008f,p.y);
                p.x*=1.08f+.17f*collar;
                p.z*=1+.24f*collar;
                p.z-=.008f*collar;
                p.x-=side*.003f*collar;
            }
            else if(raiden)
            {
                // Raise the bridging strap; keep the platform rigid.
                p.y+=.005f*Ease(-.12f,-.095f,p.y)*Ease(-.02f,.032f,p.z);
            }
            float upper=Ease(-ankle.y+.016f,-ankle.y+.064f,p.y);
            var spread=new Vector3(p.x*.29f,.008f,Mathf.Min(0,p.z)*.5f)*upper;
            if(raiden)
            {
                float strap=Ease(.029f,.060f,p.y+ankle.y)*Ease(-.018f,.028f,p.z);
                spread=new Vector3(.12f*p.x,.020f,0)*strap;
            }
            shoe.shape[i]=p-shoe.origin;
            if(boot)
            {
                // Collapse the flexible upper towards the vamp as the heel lifts.
                float shaft=Mathf.Max(0,p.y+.035f);
                spread.y-=shaft*.30f;
                spread.z+=.46f*Mathf.Max(0,p.z)*Ease(-.044f,.042f,p.y)-.004f*upper;
            }
            shoe.open[i]=spread;
            normal[i]=rotation*normal[i];
            Vector3 d=rotation*(Vector3)tangent[i];
            tangent[i]=new Vector4(d.x,d.y,d.z,tangent[i].w);
        }
        shell.vertices=shoe.shape;
        shell.normals=normal;
        shell.tangents=tangent;
        shell.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh=shell;
        shoe.draw=go.AddComponent<MeshRenderer>();
        shoe.draw.sharedMaterials=parts;
        if(shoes[0].draw && shoes[1].draw) hoseIslands=null;
    }

    internal void ChangeOutfit(Material[] slots)
    {
        material.CopyPropertiesFromMaterial(slots[surface.materialIndex]);
        var parts=(Material[])slots.Clone();
        parts[surface.materialIndex]=material;
        foreach(var shoe in shoes) shoe.draw.sharedMaterials=parts;
    }
}
