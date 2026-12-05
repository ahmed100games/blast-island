// Hazy tropical sky: warm pale horizon band blending up into deeper blue. Horizon colour matches the fog.
Shader "BlastIsland/SkyGradient" {
    Properties {
        _Horizon ("Horizon", Color) = (.72,.78,.74,1)
        _Zenith ("Zenith", Color) = (.30,.52,.86,1)
        _Below ("Below", Color) = (.72,.78,.74,1)
        _Power ("Power", Float) = .55
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Horizon, _Zenith, _Below; float _Power;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target {
                float h = normalize(i.dir).y;
                fixed4 up = lerp(_Horizon, _Zenith, pow(saturate(h), _Power));
                return h >= 0 ? up : lerp(_Horizon, _Below, saturate(-h * 4));
            }
            ENDCG
        }
    }
}
