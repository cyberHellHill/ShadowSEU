Shader "ShadowSEU/FountainSpray"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Sample { float4 position : SV_POSITION; float3 world : TEXCOORD0; fixed opacity : TEXCOORD1; };
            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; };
            Sample vert(Input vertex)
            {
                Sample o;
                o.position = UnityObjectToClipPos(vertex.vertex);
                o.world = mul(unity_ObjectToWorld,vertex.vertex).xyz;
                o.opacity = vertex.color.a;
                return o;
            }
            fixed4 frag(Sample i) : SV_Target
            {
                float sparkle = pow(.5+.5*sin(dot(i.world,float3(53,79,35))+_Time.y*19),4);
                return fixed4(lerp(float3(.40,.67,.63),float3(.99,1,.97),sparkle), (.24+.54*sparkle)*i.opacity);
            }
            ENDCG
        }
    }
}
