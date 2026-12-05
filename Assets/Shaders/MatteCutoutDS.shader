// Matte double-sided alpha-cutout shader for foliage (leaf cards need both faces).
Shader "BlastIsland/MatteCutoutDS" {
    Properties {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGBA)", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.4
    }
    SubShader {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert addshadow alphatest:_Cutoff
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float3 worldNormal; };
        void surf (Input IN, inout SurfaceOutput o) {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float dn = normalize(IN.worldNormal).y; // darker undersides so a canopy is not one flat mass
            o.Albedo = c.rgb * lerp(0.52f, 1.0f, saturate(dn * 0.5f + 0.5f));
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/Diffuse"
}
