// Matte double-sided opaque shader for scanned nature assets (single-sided scan geometry).
Shader "BlastIsland/MatteDS" {
    Properties {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Mottle ("Ground Mottle", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert addshadow
        sampler2D _MainTex;
        fixed4 _Color;
        float _Mottle;
        struct Input { float2 uv_MainTex; float3 worldNormal; float3 worldPos; };
        float h21 (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float vnoise (float2 p) {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(h21(i), h21(i + float2(1,0)), f.x), lerp(h21(i + float2(0,1)), h21(i + float2(1,1)), f.x), f.y);
        }
        void surf (Input IN, inout SurfaceOutput o) {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // flat arena floor: broad patches of lighter and darker grass so it stops reading as one even green
            if (_Mottle > 0.001) {
                float m = vnoise(IN.worldPos.xz * 0.11) * 0.65 + vnoise(IN.worldPos.xz * 0.42) * 0.35;
                c.rgb *= lerp(1.0, lerp(0.70, 1.14, m), _Mottle);
            }
            float dn = normalize(IN.worldNormal).y; // darker undersides so a canopy is not one flat mass
            o.Albedo = c.rgb * lerp(0.52f, 1.0f, saturate(dn * 0.5f + 0.5f));
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Diffuse"
}
