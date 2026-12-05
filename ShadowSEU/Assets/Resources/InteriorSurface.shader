Shader "ShadowSEU/InteriorSurface"
{
    Properties
    {
        _Color ("Base color", Color) = (1,1,1,1)
        _Finish ("Finish", Float) = 0
        _Glow ("Glow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        fixed4 _Color;
        half _Finish, _Glow;
        struct Input { float3 worldPos; };
        float grain(float3 p)
        {
            return frac(sin(dot(floor(p),float3(12.9898,78.233,37.719)))*43758.5453);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float plaster=.96+.08*grain(p*61);
            float wood=.94+.060*sin(p.x*52+1.9*sin(p.z*2.4)+sin(p.y*15))+.07*grain(p*float3(96,37,8));
            float yarn=.91+.12*grain(p*268)+.03*sin(p.x*580)*sin(p.y*520);
            float woodWeight=1-saturate(abs(_Finish-1));
            float fabricWeight=1-saturate(abs(_Finish-2));
            o.Albedo=_Color.rgb*lerp(lerp(plaster,wood,woodWeight),yarn,fabricWeight);
            o.Smoothness=lerp(.20,.39,woodWeight)*(1-.66*fabricWeight);
            o.Emission=_Color.rgb*(.055 + _Glow);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}