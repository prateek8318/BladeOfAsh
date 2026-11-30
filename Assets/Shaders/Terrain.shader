// Rolling ground: grass (or snow) on the flats blending into bare rock on the slopes.
Shader "BladeOfAsh/Terrain"
{
    Properties
    {
        _Color ("Grass A", Color) = (0.4,0.5,0.22,1)
        _Color2 ("Grass B", Color) = (0.55,0.52,0.3,1)
        _RockColor ("Rock", Color) = (0.6,0.56,0.5,1)
        _MainTex ("Ground", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _RockTex;
        fixed4 _Color, _Color2, _RockColor;
        struct Input { float3 worldPos; float3 worldNormal; };

        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            fixed g = tex2D(_MainTex, p / 4.5).r;
            fixed macro = tex2D(_MainTex, p / 47.0).r;
            float3 an = abs(IN.worldNormal);
            float2 side = an.x > an.z ? IN.worldPos.zy : IN.worldPos.xy; // project along the face, not across it
            float2 rp = an.y > 0.8 ? p : side;
            fixed rock = tex2D(_RockTex, rp / 13.0).r * 0.6 + tex2D(_RockTex, rp / 4.1).r * 0.4;
            half slope = saturate((0.80 - IN.worldNormal.y + (macro - 0.5) * 0.3) * 5.0);
            fixed3 grass = lerp(_Color.rgb, _Color2.rgb, saturate(macro * 2.2 - 0.6)) * (0.5 + g * 0.62);
            o.Albedo = lerp(grass, _RockColor.rgb * (0.35 + rock * 1.1), slope);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
