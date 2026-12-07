Shader "Leaf/Headlamp Mist"
{
    Properties { _BeamColor ("Light Color", Color) = (0.83, 0.97, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half distanceAlongBeam : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half4 _BeamColor;

            Varyings vert(Vertex input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Varyings, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.distanceAlongBeam = input.uv.y;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 view = normalize(_WorldSpaceCameraPos.xyz - input.worldPosition);
                half facing = abs(dot(normalize(input.normal), view));
                half softEdge = smoothstep(0.0, 0.8, facing);
                half distanceFade = smoothstep(0.0, 0.10, input.distanceAlongBeam)
                    * (1.0 - smoothstep(0.15, 1.0, input.distanceAlongBeam));
                return half4(_BeamColor.rgb * (0.065 * distanceFade * softEdge), 0);
            }
            ENDCG
        }
    }
}
