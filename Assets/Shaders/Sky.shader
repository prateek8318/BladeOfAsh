// Painted sky: zenith-to-horizon gradient, glowing sun and two drifting cloud layers.
// The horizon colour is set to the fog colour so the land melts into the sky.
Shader "BladeOfAsh/Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.25,0.47,0.8,1)
        _Horizon ("Horizon", Color) = (0.8,0.82,0.84,1)
        _SunColor ("Sun", Color) = (1,0.93,0.78,1)
        _SunDir ("Direction to sun", Vector) = (0,1,0,0)
        _CloudTex ("Clouds", 2D) = "black" {}
        _Clouds ("Cloud cover", Range(0,1)) = 0.5
        _CloudColor ("Cloud colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _CloudTex;
            half4 _Top, _Horizon, _SunColor, _CloudColor;
            float4 _SunDir;
            half _Clouds;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half up = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Top.rgb, 1 - pow(1 - up, 3));
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunColor.rgb * (pow(s, 8) * 0.18 + pow(s, 90) * 0.35);
                float2 uv = d.xz / (up + 0.18);
                half n = tex2Dlod(_CloudTex, float4(uv * 0.16 + _Time.x * 0.05, 0, 0)).r * 0.65
                       + tex2Dlod(_CloudTex, float4(uv * 0.43 - _Time.x * 0.03, 0, 0)).r * 0.35;
                half cover = smoothstep(0.78 - _Clouds * 0.5, 1.02 - _Clouds * 0.4, n) * smoothstep(0.02, 0.22, d.y);
                half3 cloud = _CloudColor.rgb * (1.08 - n * 0.35) + _SunColor.rgb * pow(s, 6) * 0.25;
                c = lerp(c, cloud, cover * 0.9);
                c += _SunColor.rgb * smoothstep(0.9993, 0.9997, s) * (1 - cover) * 1.5;
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
