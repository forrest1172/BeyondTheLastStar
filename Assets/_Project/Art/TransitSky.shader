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

            float grain(float3 p)
            {
                float3 a = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                float4 v = float4(hash(a), hash(a+float3(1,0,0)), hash(a+float3(0,1,0)), hash(a+float3(1,1,0)));
                a.z++;
                float4 w = float4(hash(a), hash(a+float3(1,0,0)), hash(a+float3(0,1,0)), hash(a+float3(1,1,0)));
                v = lerp(v,w,f.z);
                return lerp(lerp(v.x,v.y,f.x),lerp(v.z,v.w,f.x),f.y);
            }

            float clouds(float3 p)
            {
                return .54*grain(p)+.27*grain(p*2.13+5)+.13*grain(p*4.4)+.06*grain(p*9.2);
            }

            float3 galaxy(float3 ray)
            {
                float dust = clouds(ray*7);
                float y = ray.y-.38*ray.x+.21*(dust-.5);
                float band = exp(-10*abs(y));
                float mist = clouds(ray*24+dust);
                float3 ink = lerp(float3(.019,.042,.088),float3(.086,.064,.091),dust);
                float lane = smoothstep(.009,.064,abs(y+.14*(mist-.47)));
                float core = pow(saturate(dot(ray,normalize(float3(-.55,-.19,1)))),8);
                float veil = (.16+.84*lane)*smoothstep(.18,.76,mist);
                float3 sky = float3(.002,.005,.013)+band*ink*veil;
                sky += band*band*float3(.22,.17,.145)*core*veil*dust;
                sky += stars(ray,84)*float3(.84,.78,.68)+stars(ray,202)*float3(.54,.69,.92);
                sky += band*stars(ray,380)*float3(.55,.63,.8)*(.45+lane);
                return sky;
            }

            #pragma target 3.5
            float _BodyCount, _Phenomenon;
            float4 _Worlds[29];
            float4 _Discs[29], _Colours[29], _LightDir[29];

            half4 frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.ray);
                float3 sky = galaxy(ray);
                if (_Phenomenon > 1.5)
                {
                    float radius = length(ray-normalize(float3(-.43,.18,1)));
                    if (radius < .42)
                    {
                        float dust = clouds(ray*18);
                        float shell = abs(radius-.18-.12*dust);
                        float gas = clouds(ray*60+dust);
                        sky += .55*lerp(float3(.15,.72,1),float3(1,.13,.24),gas)*gas*
                            (exp(-95*shell)+.34*exp(-23*shell));
                    }
                }
                else if (_Phenomenon > .5)
                {
                    float wave = ray.y-.18+.13*sin(ray.x*8+ray.z*3);
                    float veil = exp(-8*abs(wave)) * smoothstep(-.1,.06,wave);
                    sky += .42*veil*lerp(float3(.02,.9,.56),float3(.46,.08,.98),saturate(wave*4))*
                        clouds(float3(ray.x*76,ray.y*3,ray.z*76));
                }
                [loop] for (int i=0; i<(int)_BodyCount; i++)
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
                    float4 world = _Worlds[i];
                    if (edge > (world.y > 0 ? 2.4 : 1.24)) continue;
                    float3 axis = normalize(float3(sin(world.z),cos(world.z),.32));
                    bool moon = world.x >= 5;
                    float seed = _LightDir[i].w;
                    float3 sun = _LightDir[i].xyz;
                    if (world.x == 2 || world.x == 3) tint = float3(.14,.52,.94);
                    if (world.x == 5) tint = float3(.58,.85,1);
                    if (!moon) sky += tint*.36*exp(-32*abs(edge-1));
                    if (edge < 1)
                    {
                        float3 n = closest/radius-ray*sqrt(saturate(1-edge*edge));
                        float latitude = dot(n,axis);
                        float3 p = n*4+seed*93;
                        float h = clouds(p);
                        float detail = clouds(p*5);
                        float light = saturate(dot(n,sun));
                        float3 stone = lerp(float3(.095,.07,.065),float3(.71,.54,.39),seed)*(.2+h+detail*.52);
                        float3 surface = stone;
                        if (world.x == 4)
                        {
                            float phase = latitude+.1*(h-.5)+seed;
                            float belts = .5+.27*sin(phase*29)+.13*sin(phase*99)+.08*sin(phase*217);
                            surface = lerp(tint*.16,tint+.22,belts)*(.65+.65*detail);
                        }
                        else if (world.x == 2 || world.x == 3)
                        {
                            float coast = .5+(world.w-.5)*.5;
                            float land = smoothstep(coast-.008,coast+.008,h);
                            float3 ocean = lerp(float3(.005,.036,.18),float3(.02,.45,.57),smoothstep(coast-.17,coast,h));
                            surface = lerp(ocean,lerp(float3(.08,.24,.09),float3(.6,.43,.21),detail),land);
                            surface += pow(saturate(dot(reflect(-sun,n),-ray)),64)*(1-land)*.8;
                            float cloud = clouds(p*2+float3(h,latitude*5,1));
                            surface = lerp(surface,float3(.85,.94,1),smoothstep(.52,.69,cloud)*.84);
                            surface = lerp(surface,float3(.83,.94,1),smoothstep(.85,1,abs(latitude)+.1*h));
                        }
                        else if (world.x == 5)
                        {
                            float crack = smoothstep(.005,.04,abs(h+.13*detail-.55));
                            surface = lerp(float3(.04,.24,.37),float3(.67,.89,1),crack)*(.48+detail);
                        }
                        else surface *= .55+smoothstep(.29,.66,h+.12*detail);
                        sky = surface*(.13+light) + pow(edge,14)*tint*(moon?.06:.19+light);
                    }
                    // Intersect the equatorial plane in units of the body radius.
                    float denom = dot(ray,axis);
                    if (world.y > 0 && abs(denom) > .001)
                    {
                        float t = dot(dir,axis)/denom;
                        float3 q = (ray*t-dir)/radius;
                        float r = length(q);
                        float front = along-radius*sqrt(saturate(1-edge*edge));
                        if (t > 0 && (edge > 1 || t < front) && r > 1.32 && r < 2.28)
                        {
                            float bands = grain(float3(r*66,seed,0));
                            float gap = smoothstep(.025,.04,abs(r-1.94));
                            float shadow = dot(q,sun)<0 ? smoothstep(.94,1.06,length(cross(q,sun))) : 1;
                            float3 rock = lerp(float3(.23,.16,.13),float3(.94,.77,.54),bands);
                            rock *= (.21+.79*shadow)*(.62+.38*grain(q*210));
                            sky = lerp(sky,rock,gap*(.34+.53*bands));
                        }
                    }
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
