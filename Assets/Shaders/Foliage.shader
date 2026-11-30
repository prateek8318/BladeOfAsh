// Alpha-cut foliage cards (leaves, needles, grass, ivy): greyscale texture tinted between two
// colours by world position, soft wrapped light with sun shining through, and wind sway.
// Vertex colour: r = brightness (darker inside crowns), a = how far the vertex sways.
Shader "BladeOfAsh/Foliage"
{
    Properties
    {
        _Color ("Tint A", Color) = (0.4,0.55,0.2,1)
        _Color2 ("Tint B", Color) = (0.55,0.6,0.25,1)
        _MainTex ("Shade (A = cutout)", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.4
        _Wind ("Wind", Float) = 0.12
        _Through ("Light through", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Leaf vertex:vert alphatest:_Cutoff addshadow noforwardadd nolightmap
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _Color2;
        half _Wind, _Through;

        struct Input { float2 uv_MainTex; fixed4 color : COLOR; half vary; };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y * 1.6 + w.x * 0.35 + w.z * 0.3;
            float3 sway = float3(sin(t) + 0.4 * sin(t * 2.7 + w.y), 0, cos(t * 0.8) * 0.6) * _Wind * v.color.a;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, sway);
            o.vary = 0.5 + 0.5 * sin(w.x * 0.21 + sin(w.z * 0.17) * 2.0);
        }

        half4 LightingLeaf (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half wrap = saturate(dot(s.Normal, lightDir) * 0.6 + 0.4);
            half back = pow(saturate(dot(viewDir, -lightDir)), 3) * _Through;
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (wrap + back) * atten;
            c.a = s.Alpha;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = t.r * 1.15 * lerp(_Color.rgb, _Color2.rgb, IN.vary) * IN.color.r;
            o.Alpha = t.a;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/Diffuse"
}
