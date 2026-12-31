Shader "Custom/AlwaysOnTopHighlight_Final"
{
	Properties
	{
		_Color("主色", Color) = (1, 0.2, 0.2, 1)
		_MainTex("纹理", 2D) = "white" {}
		_FresnelColor("边缘光颜色", Color) = (1, 0.8, 0, 1)
		_FresnelPower("边缘光强度", Range(0.5, 5)) = 2.0
		_FresnelScale("边缘光缩放", Range(0, 1)) = 0.5
		_PulseSpeed("呼吸速度", Float) = 1.0
	}

		SubShader
		{
			// ---------- 关键：使用 Transparent 队列避免 HDRP 跳过绘制 ----------
			Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "HDRenderPipeline" }

			Pass
			{
			// 强制始终通过深度测试（不被遮挡）
			ZTest Always
			// 不写入深度（避免影响其他物体）
			ZWrite Off
			// 剔除背面（可改为 Off 显示双面）
			Cull Back
			// 关闭混合，确保完全不透明（若需要半透明可改为 Blend SrcAlpha OneMinusSrcAlpha）
			Blend Off

			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Vert
			#pragma fragment Frag

			// HDRP 基础库（必须包含）
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

			// ---------- 材质属性 ----------
			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float4 _MainTex_ST;
				float4 _FresnelColor;
				float  _FresnelPower;
				float  _FresnelScale;
				float  _PulseSpeed;
			CBUFFER_END

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			// ---------- 顶点输入 ----------
			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS   : NORMAL;
				float2 uv         : TEXCOORD0;
			};

			// ---------- 顶点输出 ----------
			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv         : TEXCOORD0;
				float3 normalWS   : TEXCOORD1;
				float3 viewDirWS  : TEXCOORD2;
			};

			// ---------- 顶点着色器 ----------
			Varyings Vert(Attributes input)
			{
				Varyings output;

				// 世界空间位置
				float3 positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(positionWS);
				// 世界空间法线
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				// UV 变换
				output.uv = TRANSFORM_TEX(input.uv, _MainTex);

				// 视角方向（从顶点指向摄像机）
				output.viewDirWS = normalize(_WorldSpaceCameraPos - positionWS);

				return output;
			}

			// ---------- 片元着色器 ----------
			float4 Frag(Varyings input) : SV_Target
			{
				// 采样纹理
				float4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

				// 基础颜色（强制 Alpha = 1 确保不透明）
				float4 baseColor = texColor * _Color;
				baseColor.a = 1.0;

				// ---------- 菲涅尔边缘光 ----------
				float3 normalWS = normalize(input.normalWS);
				float3 viewDir = normalize(input.viewDirWS);
				float fresnel = 1.0 - saturate(dot(normalWS, viewDir));
				fresnel = pow(fresnel, _FresnelPower);
				fresnel *= _FresnelScale;

				// 呼吸动画
				float pulse = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed);
				fresnel *= pulse;

				float4 fresnelColor = _FresnelColor * fresnel;
				fresnelColor.a = 1.0;

				// 最终颜色（叠加边缘光）
				float4 finalColor = baseColor + fresnelColor;
				finalColor.a = 1.0;   // 再次确保不透明

				return finalColor;
			}

			ENDHLSL
		}
		}

			// 回退（一般不会用到）
				FallBack "Hidden/InternalErrorShader"
}