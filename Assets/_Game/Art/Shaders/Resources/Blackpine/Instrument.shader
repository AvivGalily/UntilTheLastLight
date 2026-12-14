Shader "Last Light/Field instruments"
{
    Properties
    {
        _Tach ("Engine dial",Float)=0
        _Level ("Reading",Range(0,1))=.22
        _Odometer ("Tenths of a kilometre", Float)=58371
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Tach,_Level,_Odometer;
            CBUFFER_END
            struct Varyings { float4 position:SV_POSITION;float2 local:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.local=p.xz*float2(2,-2);return o;
            }
            float Numeral(float2 p,int value)
            {
                if(any(abs(p)>.5))return 0;
                uint bits=value==0?63:value==1?6:value==2?91:value==3?79:value==4?102:
                    value==5?109:value==6?125:value==7?7:value==8?127:111;
                float2 a=abs(p);
                uint hor=a.y<.2?64:(p.y>0?1:8);
                uint ver=p.x>0?(p.y>0?2:4):(p.y>0?32:16);
                float y=min(a.y,abs(a.y-.41));
                float dx=(ver&bits)?abs(a.x-.315):1;
                float dy=(hor&bits)?y:1;
                return 1-smoothstep(.045,.13,min(max(dx,a.y-.4),max(dy,a.x-.285)));
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.local;
                float r=length(p);
                float a=atan2(p.x,p.y);
                float t=(a+2.31)/4.62;
                float scale=_Tach>.5?8:12;
                float slot=round(t*scale);
                float theta=slot*4.62/scale-2.31;
                float2 center=float2(sin(theta),cos(theta))*.593;
                half3 glow=lerp(half3(.91,.57,.255),half3(1,.086,.017),_Tach*smoothstep(.73,.78,t));
                half3 col=half3(.004,.006,.007)+.009*saturate(.4+p.y);
                float edge=1-smoothstep(.012,.032,abs(r-.925));
                float bezel=smoothstep(.887,.923,r)*(.56+.44*sin(2*a+.6))*(1-smoothstep(.958,1,r));
                col+=half3(.135,.15,.14)*bezel+half3(.023,.022,.019)*edge;
                float major=abs(t*scale-slot);
                float minor=abs(frac(t*scale*5+.5)-.5);
                float ticks=max((1-smoothstep(.017,.046,major))*step(.73,r),
                    (1-smoothstep(.05,.18,minor))*step(.806,r))*step(r,.86)*step(abs(a),2.33);
                col+=ticks*glow*.86;
                col+=glow*.32*(1-smoothstep(.004,.016,abs(r-.877)))*step(abs(a),2.32);
                if(slot>=0&&slot<=scale&&r<.695&&r>.49)
                {
                    float2 q=(p-center)/float2(.082,.121);
                    int val=(int)slot;
                    float number=val>=10?max(Numeral(q+float2(.47,0),1),Numeral(q-float2(.47,0),val-10)):Numeral(q,val);
                    col+=glow*number*.84;
                }
                float2 odo=(p-float2(0,-.451))/float2(.111,.142);
                if(abs(odo.x)<2.64&&abs(odo.y)<.68)
                {
                    int digit=(int)clamp(floor(odo.x+2.5),0,4);
                    int code=(int)((uint)floor(_Odometer/pow(10,4-digit))%10u);
                    col=_Tach>.5?half3(.014,.038,.025)+Numeral(float2(odo.x+2-digit,odo.y),code)*half3(.33,.81,.47):
                        half3(.035,.018,.006)+Numeral(float2(odo.x+2-digit,odo.y),code)*glow;
                }
                float angle=_Level*4.62-2.31;
                float2 axis=float2(sin(angle),cos(angle));
                float along=dot(p,axis);
                float needleWidth=abs(dot(p,float2(axis.y,-axis.x)));
                float needle=1-smoothstep(.005,.021,needleWidth+along*.012);
                col+=half3(1.45,.137,.023)*needle*step(-.15,along)*step(along,.80);
                col=lerp(half3(.084,.073,.054)*(.8+2*p.y),col,smoothstep(.074,.093,r));
                col+=half3(.03,.037,.034)*smoothstep(.3,.55,p.y-p.x*.14)*(1-smoothstep(.66,.916,r));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
