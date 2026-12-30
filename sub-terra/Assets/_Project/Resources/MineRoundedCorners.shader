Shader "SubTerra/MineRoundedCorners"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Light mask", 2D) = "white" {}
        _NormalMap ("Normal map", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CornerMap ("Exposed corners", 2D) = "black" {}
        _CornerRadius ("Corner radius in cells", Range(0,0.15)) = 0.065
        _UseLighting ("Use 2D lights", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        HLSLINCLUDE
        #pragma target 3.0
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        TEXTURE2D(_CornerMap);
        SAMPLER(sampler_CornerMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _CornerBounds;
            float4x4 _WorldToCell;
            float _CornerRadius;
            float _UseLighting;
        CBUFFER_END
        float2 CellPosition(float3 positionOS)
        {
            return mul(_WorldToCell, float4(TransformObjectToWorld(positionOS), 1)).xy;
        }
        // 색과 노멀 패스가 같은 모서리를 잘라야 잘린 자리에 노멀(빛 테두리)이 남지 않는다.
        float ClipCorner(float2 cell)
        {
            float2 index = floor(cell);
            float2 uv = (index - _CornerBounds.xy + 0.5) / _CornerBounds.zw;
            half4 corners = SAMPLE_TEXTURE2D(_CornerMap, sampler_CornerMap, uv);
            if (any(uv < 0) || any(uv > 1)) corners = 0;
            float2 p = frac(cell);
            float2 edge = min(p, 1 - p);
            half enabled = p.y < 0.5 ? (p.x < 0.5 ? corners.r : corners.g)
                : (p.x < 0.5 ? corners.b : corners.a);
            float coverage = 1;
            if (enabled > 0.5 && all(edge < _CornerRadius))
            {
                float distanceToArc = length(edge - _CornerRadius);
                coverage = saturate((_CornerRadius - distanceToArc) / max(fwidth(distanceToArc), 0.0001) + 0.5);
                clip(coverage - 0.001);
            }
            return coverage;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; float2 cell : TEXCOORD4; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.cell = CellPosition(input.positionOS);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float coverage = ClipCorner(input.cell);
                half4 color = _UseLighting > 0.5 ? CommonLitFragment(input, input.color)
                    : input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                color.a *= coverage;
                return color;
            }
            ENDHLSL
        }
        // B-231: 노멀맵을 쓰는 Light2D가 읽는 노멀 버퍼. URP Sprite-Lit-Default의 같은 패스에 모서리 clip만 더했다.
        Pass
        {
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; float2 cell : TEXCOORD4; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"
            Varyings NormalsVert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.cell = CellPosition(input.positionOS);
                return o;
            }
            half4 NormalsFrag(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                float coverage = ClipCorner(input.cell);
                half4 normal = CommonNormalsFragment(input, input.color);
                normal.a *= coverage;
                return normal;
            }
            ENDHLSL
        }
    }
}
