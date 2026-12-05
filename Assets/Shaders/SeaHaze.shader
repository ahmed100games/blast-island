// Animated sea: drifting ripple bands, soft glints, and a distance haze that melts into the sky horizon colour.
Shader "BlastIsland/SeaHaze" {
    Properties {
        _Deep ("Deep", Color) = (.07,.34,.44,1)
        _Shallow ("Shallow", Color) = (.20,.55,.60,1)
        _Haze ("Haze", Color) = (.74,.79,.72,1)
        _HazeStart ("Haze Start", Float) = 18
        _HazeEnd ("Haze End", Float) = 85
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Deep, _Shallow, _Haze; float _HazeStart, _HazeEnd;
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            fixed4 frag (v2f i) : SV_Target {
                float t = _Time.y;
                float2 p = i.wp.xz;
                float w = sin(p.x * .55 + t * .9) * .5 + sin(p.y * .70 - t * .7) * .5 + sin((p.x + p.y) * .30 + t * .5) * .5 + sin((p.x - p.y) * 1.3 - t * 1.4) * .25;
                w = w * .25 + .5;
                // glints: two crossing patterns at unrelated angles plus slow patches, so they read as sparkle on water instead of a tiled grid of dots
                float g1 = pow(saturate(sin(p.x * 2.1 + t * 1.7) * sin(p.y * 1.9 - t * 1.3)), 6);
                float g2 = pow(saturate(sin(p.x * 1.13 + p.y * .71 + t * .9) * sin(p.y * 1.47 - p.x * .53 - t * 1.1)), 8);
                float patch = sin(p.x * .37 + t * .21) * sin(p.y * .41 - t * .17) * .5 + .5;
                float glint = (g1 * .55 + g2 * .45) * (.22 + .55 * patch) * .3;
                float d = length(p);
                float shore = saturate((d - 34) / 14); // shallow turquoise hugging the island, deeper away
                fixed3 c = lerp(_Shallow.rgb, _Deep.rgb, shore);
                c *= .86 + w * .28; c += glint;
                float dist = length(_WorldSpaceCameraPos - i.wp);
                float h = saturate((dist - _HazeStart) / (_HazeEnd - _HazeStart));
                c = lerp(c, _Haze.rgb, h * h * (3 - 2 * h));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
