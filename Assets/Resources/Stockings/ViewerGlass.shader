Shader "LcL/ViewerGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mask", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _ViewerFrostBackdrop;

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD1;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.screen = ComputeScreenPos(o.position);
                o.uv = v.uv;
                o.tint = v.tint;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                half3 scene = tex2D(_ViewerFrostBackdrop, uv).rgb;
                half luma = dot(scene, half3(.2126h, .7152h, .0722h));
                half3 frost = lerp(scene, luma.xxx, .24h) * .74h;
                frost *= min(1.0h, .26h / max(luma * .74h, .001h));
                half3 color = lerp(frost, i.tint.rgb, i.tint.a);
                half grain = frac(52.9829189 * frac(dot(i.position.xy, float2(.06711056, .00583715)))) - .5h;
                color += grain * .004h;
                half alpha = tex2D(_MainTex, i.uv).a * .94h;
                return half4(max(color, 0) * alpha, alpha);
            }
            ENDCG
        }
    }
}
