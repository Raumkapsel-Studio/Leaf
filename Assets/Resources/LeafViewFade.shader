Shader "Leaf/View Fade"
{
    Properties { _Opacity ("Opacity", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "Queue" = "Overlay+100" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            half _Opacity;

            Varyings vert(Vertex input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Varyings, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return half4(0, 0, 0, _Opacity); }
            ENDCG
        }
    }
}
