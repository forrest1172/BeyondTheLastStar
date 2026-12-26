Shader "BeyondTheLastStar/TransitSky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings vert(float3 vertex : POSITION)
            {
                Varyings output;
                output.clip = TransformObjectToHClip(vertex);
                output.ray = vertex - TransformWorldToObject(_WorldSpaceCameraPos);
                return output;
            }

            float hash(float3 p)
            {
                p = frac(p * float3(.1031,.1030,.0973));
                p += dot(p,p.yzx + 33.33);
                return frac((p.x+p.y)*p.z);
            }

            float stars(float3 d, float density)
            {
                float3 p = d*density;
                float seed = hash(floor(p));
                float core = saturate(1 - length(frac(p)-.5)*4.5);
                return step(.92,seed)*core*core*(.5+4*frac(seed*37));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.ray);
                float band = exp(-6*abs(ray.y-ray.x*.36+.06*sin(12*ray.x)));
                float3 sky = float3(.002,.004,.013) + band*float3(.022,.035,.062);
                sky += (stars(ray,84) + stars(ray,202))*float3(.8,.92,1);
                float3 origin = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 offset = float3(.084,.012,.31)-origin;
                float along = dot(offset,ray);
                float3 closest = ray*along-offset;
                float radius = .099;
                float edge = length(closest)/radius;
                if (along > 0)
                {
                    sky += float3(.06,.21,.33)*exp(-32*abs(edge-1));
                    if (edge < 1)
                    {
                        float3 n = closest/radius-ray*sqrt(saturate(1-edge*edge));
                        float latitude = n.y+.24*n.x+.015*sin(n.z*25+n.x*9);
                        float belts = .5+.27*sin(latitude*29)+.13*sin(latitude*99)+.08*sin(latitude*217);
                        float light = saturate(dot(n,normalize(float3(-.8,.55,-.24))));
                        float3 gas = lerp(float3(.02,.09,.19),float3(.36,.73,.78),belts);
                        sky = gas*(.025+light) + pow(edge,14)*float3(.08,.43,.7)*(.23+light);
                    }
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
