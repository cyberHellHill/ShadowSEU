Shader "ShadowSEU/FountainSurface"
{
    Properties { _Reflection ("Planar reflection", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Geometry+12" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _Reflection;
            struct Interpolators
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
            };
            Interpolators vert(appdata_base input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.screen = ComputeScreenPos(output.position);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }
            fixed4 frag(Interpolators input) : SV_Target
            {
                float2 p = input.world.xz;
                float t = _Time.y;
                float2 ripple = float2(
                    sin(dot(p,float2(5.4,9.9))+t*2.4)+.50*sin(dot(p,float2(-21,7))-t*3.7),
                    sin(dot(p,float2(-7.3,14.4))-t*2.1)+.40*sin(dot(p,float2(15,24))+t*4.5));
                float2 local = p-float2(0,-76.812);
                float2 nozzle = float2(clamp(floor(local.x/2.45+2),0,3)*2.45-3.675, local.x < 0 ? 2.1 : -.7);
                float2 fromJet = local-nozzle;
                float distanceToJet = length(fromJet);
                ripple += normalize(fromJet+1e-4)*sin(distanceToJet*26-t*9)*exp(-distanceToJet*1.3)*.7;
                float3 n = normalize(float3(ripple.x*.065,1,ripple.y*.065));
                float3 view = normalize(_WorldSpaceCameraPos.xyz-input.world);
                float fresnel = .16 + .79*pow(1-saturate(dot(n,view)),4);
                float2 screen = input.screen.xy / input.screen.w;
                float3 reflected = tex2D(_Reflection,saturate(screen+ripple*.0034)).rgb;
                float3 water = lerp(float3(.024,.14,.117),float3(.032,.28,.224),
                    .5+.5*sin(dot(p,float2(3.4,5.1))+t*.7));
                float spec = pow(saturate(dot(n,normalize(view+_WorldSpaceLightPos0.xyz))),110);
                float sparkle = spec*.78 + pow(saturate(dot(n,normalize(view+_WorldSpaceLightPos0.xyz))),26)*.08;
                return fixed4(lerp(water,reflected,fresnel)+sparkle*float3(1,.93,.74),1);
            }
            ENDCG
        }
    }
}
