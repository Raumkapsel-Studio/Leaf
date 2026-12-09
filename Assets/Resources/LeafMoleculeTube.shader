Shader "Leaf/Molecule Tube"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.79, 0.14, 1)
        _MainTex ("Flow Texture", 2D) = "white" {}
        _ScrollSpeed ("Scroll Speed", Float) = 7.2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _LeafSpotOrigin;
            float4 _LeafSpotDirection;
            float4 _LeafSpotShape;
            half4 _LeafSpotColor;
            UNITY_INSTANCING_BUFFER_START(Tube)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _ScrollSpeed)
            UNITY_INSTANCING_BUFFER_END(Tube)

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Vertex input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Varyings, output);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 fromLamp = input.worldPosition - _LeafSpotOrigin.xyz;
                float distance = max(length(fromLamp), 0.001);
                float angle = dot(fromLamp / distance, _LeafSpotDirection.xyz);
                float cone = saturate((angle - _LeafSpotDirection.w) /
                    max(0.001, _LeafSpotShape.x - _LeafSpotDirection.w));
                float rangeFade = 1.0 - smoothstep(0.45, 1.0, distance * _LeafSpotOrigin.w);
                half illumination = cone * cone * rangeFade * saturate(_LeafSpotShape.y * 0.2);
                half4 color = UNITY_ACCESS_INSTANCED_PROP(Tube, _Color);
                float travel = _Time.x * UNITY_ACCESS_INSTANCED_PROP(Tube, _ScrollSpeed);
                float2 uv = float2(input.uv.x + travel, input.uv.y + input.uv.x * 0.8 - travel * 0.85);
                half4 pattern = tex2D(_MainTex, uv);
                half mask = dot(pattern.rgb, half3(0.299, 0.587, 0.114)) * pattern.a;
                half pulse = 0.84 + 0.16 * sin((input.uv.x * 1.5 + travel) * 6.283185);
                half opacity = 0.44 * mask * pulse * color.a * lerp(0.20, 1.0, illumination);
                half3 tint = color.rgb * lerp(half3(1, 1, 1), _LeafSpotColor.rgb, illumination);
                return half4(tint * opacity, opacity);
            }
            ENDCG
        }
    }
}
