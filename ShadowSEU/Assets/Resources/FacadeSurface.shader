Shader "ShadowSEU/FacadeSurface"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _Cull ("Cull", Float) = 2
        _Leaf ("Leaf bounce", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0

        fixed4 _Color;
        half _Leaf;

        struct Input
        {
            float3 worldPos;
        };

        float Hash(float3 p)
        {
            return frac(sin(dot(p, float3(17.73, 77.11, 33.17))) * 43758.5453);
        }

        float Grain(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float low = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
            float high = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
            return lerp(low, high, f.z);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos;
            float grain = .91 + .12 * Grain(p * 5.0) + .08 * Grain(p * 32.0)
                + .08 * Grain(p * .82);
            o.Albedo = _Color.rgb * grain;
            o.Smoothness = .15;
            o.Emission = _Color.rgb * _Leaf;
            o.Alpha = 1;
        }
        ENDCG
    }

    Fallback "Diffuse"
}