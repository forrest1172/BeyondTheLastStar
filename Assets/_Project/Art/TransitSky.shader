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

            #pragma target 3.5
            float4 _Discs[9], _Colours[9], _LightDir[9];

            half4 frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.ray);
                float band = exp(-6*abs(ray.y-ray.x*.36+.06*sin(12*ray.x)));
                float3 sky = float3(.002,.004,.013) + band*float3(.022,.035,.062);
                sky += (stars(ray,84) + stars(ray,202))*float3(.8,.92,1);
                [loop] for (int i=0; i<9; i++)
                {
                    float3 dir = _Discs[i].xyz;
                    float along = dot(dir,ray);
                    if (along <= 0 || _Discs[i].w <= 0) continue;
                    float3 closest = ray*along-dir;
                    float radius = max(.0014, _Discs[i].w);
                    float edge = length(closest)/radius;
                    float3 tint = _Colours[i].rgb;
                    if (_Colours[i].a == 0)
                    {
                        sky += tint*(4*saturate(2-edge)+.8*exp(-.4*edge)+.13*exp(-.075*edge));
                        continue;
                    }
                    if (edge > 1.24) continue;
                    bool moon = _Colours[i].a > 1.5;
                    if (!moon) sky += tint*.36*exp(-32*abs(edge-1));
                    if (edge < 1)
                    {
                        float3 n = closest/radius-ray*sqrt(saturate(1-edge*edge));
                        float latitude = n.y+.24*n.x+.015*sin(n.z*25+n.x*9)+_LightDir[i].w;
                        float belts = .5+.27*sin(latitude*29)+.13*sin(latitude*99)+.08*sin(latitude*217);
                        float light = saturate(dot(n,_LightDir[i].xyz));
                        float3 surface = moon ? tint*(.52+.32*hash(floor(n*18))) :
                            lerp(tint*.14,tint+.13,belts);
                        sky = surface*(.17+light) + pow(edge,14)*tint*(moon?.06:.25+light);
                    }
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
