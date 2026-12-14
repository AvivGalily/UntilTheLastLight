using UnityEngine;
namespace Game
{
    public sealed class SkeletonPresentation:MonoBehaviour
    {
        public const uint RenderingLayer=4;
        public bool armoured;
        public Transform sword;
        public Transform pelvis,spine,neck,head,jaw;
        public Transform[] upperArms,forearms,thighs,shins,feet;
        public Transform[] fragments;
        public Vector3[] fragmentPositions;
        public Quaternion[] fragmentRotations;
        float lastClock,drive,stumble;
        GroundedLimb[] contacts;
        public void Flinch()=>stumble=1;
        public void Pose(float clock,float gait,float speed,float strike,float summoning,float emergence,float broken,float swordTime=-1,float recoil=0,float fire=0)
        {
            float dt=clock-lastClock;lastClock=clock;
            if(contacts==null)
            {
                contacts=new GroundedLimb[2];
                for(int i=0;i<2;i++)
                    contacts[i]=new GroundedLimb(transform,thighs[i],shins[i],feet[i],i*.5f,.105f*transform.lossyScale.y,
                        (armoured?.113f:.155f)*transform.lossyScale.y,Vector3.forward);
            }
            if(dt<0||clock==0||dt>.3f)
            {
                drive=stumble=0;foreach(var leg in contacts)leg.Reset();
            }
            drive=Mathf.Lerp(drive,Mathf.Clamp01(speed/2.65f),1-Mathf.Exp(-Mathf.Max(0,dt)*14));
            stumble=Mathf.Max(0,stumble-Mathf.Max(0,dt)*4);
            float hit=Mathf.Sin(stumble*Mathf.PI)*(1-broken);
            float wave=Mathf.Sin(gait*Mathf.PI*2),bounce=drive*(.026f*Mathf.Cos(gait*Mathf.PI*4)-.061f);
            float fall=Mathf.SmoothStep(0,1,broken);
            float shift=Mathf.Cos(gait*Mathf.PI*2)*drive;
            pelvis.localPosition=new Vector3(shift*.037f,.92f+bounce-.053f*hit-.056f*strike,.11f*strike-.077f*hit);
            pelvis.localRotation=Quaternion.Euler(fall*77,0,fall*13);
            pelvis.localPosition+=Vector3.down*.78f*fall;
            spine.localRotation=Quaternion.Euler(7+strike*12+Mathf.Sin(clock*.9f),Mathf.Sin(gait*Mathf.PI*2)*speed*2,0);
            neck.localRotation=Quaternion.Euler(-7-strike*8,Mathf.Sin(clock*.7f)*3,0);
            head.localRotation=Quaternion.Euler(-strike*10,0,Mathf.Sin(clock*.8f)*2);
            jaw.localRotation=Quaternion.Euler(6+strike*24+summoning*20,0,0);
            // The skull briefly fixes on the player while the shoulders
            // continue their gait. Leave the authored commitment/recoil intact.
            float lockOn=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*1.73f+gait*.23f)),7)*(1-fall)*(1-strike);
            head.localRotation*=Quaternion.Euler(-5*lockOn,0,(armoured?7:-13)*lockOn);
            jaw.localRotation*=Quaternion.Euler(lockOn*11+4*Mathf.Sin(clock*7.3f)*speed,0,0);
            for(int i=0;i<2;i++)
            {
                float side=i==0?1:-1,w=wave*side;
                upperArms[i].localRotation=Quaternion.Euler(w*speed*15-strike*(i==0?100:35)-summoning*115-emergence*130,0,side*(-8-summoning*22));
                forearms[i].localRotation=Quaternion.Euler(-18-Mathf.Max(0,w)*speed*12-strike*35-summoning*25,0,0);
                thighs[i].localRotation=Quaternion.Euler(-w*speed*18,0,side*3);
                shins[i].localRotation=Quaternion.Euler(Mathf.Max(0,-w)*speed*27,0,0);
                feet[i].localRotation=Quaternion.Euler(Mathf.Max(0,-w)*speed*-10,0,0);
            }
            if(broken<=0&&emergence<=0)
            {
                spine.localRotation*=Quaternion.Euler(drive*(armoured?5:12)-16*hit,drive*wave*11+hit*13,-shift*6);
                head.localRotation*=Quaternion.Euler(-drive*6,-drive*wave*9,hit*18+drive*(armoured?0:11));
                for(int i=0;i<2;i++)
                {
                    float side=i==0?1:-1;
                    float reach=drive*side*(armoured?3:17)*Mathf.Sin(clock*4.3f+.5f);
                    upperArms[i].localRotation*=Quaternion.Euler(-drive*(armoured?16:51)+hit*22+reach,side*drive*11,side*drive*9);
                    forearms[i].localRotation*=Quaternion.Euler(-drive*(16+8*side*wave),0,0);
                    contacts[i].Step(dt,gait,1.65f,Mathf.Max(1.35f,speed/1.65f),.57f,48,false);
                }
            }
            else foreach(var leg in contacts)leg.Reset();
            for(int i=0;i<fragments.Length;i++)
            {
                var offset=new Vector3(Mathf.Sin(i*13.1f)*.26f,Mathf.Abs(Mathf.Sin(i*7.7f))*.08f,Mathf.Cos(i*8.3f)*.22f)*fall;
                fragments[i].localPosition=fragmentPositions[i]+offset;
                fragments[i].localRotation=fragmentRotations[i]*Quaternion.Euler(Mathf.Sin(i)*fall*26,Mathf.Cos(i*2)*fall*28,Mathf.Sin(i*3)*fall*20);
            }
            if(armoured&&swordTime>=0&&broken==0)
            {
                float prepare=Mathf.SmoothStep(0,1,swordTime/.42f),cut=Mathf.SmoothStep(0,1,(swordTime-.42f)/.24f),recover=Mathf.SmoothStep(0,1,(swordTime-.66f)/.39f);
                float shoulder=Mathf.Lerp(-145*prepare,-12,cut),elbow=Mathf.Lerp(-18-47*prepare,-25,cut),cross=Mathf.Lerp(-30*prepare,28,cut);
                upperArms[1].localRotation=Quaternion.Euler(Mathf.Lerp(shoulder,0,recover),0,Mathf.Lerp(cross,8,recover));
                forearms[1].localRotation=Quaternion.Euler(Mathf.Lerp(elbow,-18,recover),0,0);
                spine.localRotation=Quaternion.Euler(7+cut*10*(1-recover),Mathf.Lerp(-25*prepare,23,cut)*(1-recover),0);
            }
            if(armoured&&broken==0)
            {
                jaw.localRotation*=Quaternion.Euler(fire*27,0,0);
                head.localRotation*=Quaternion.Euler(-fire*9,0,0);
                spine.localRotation=Quaternion.Slerp(spine.localRotation,Quaternion.Euler(-22,0,0),recoil);
                neck.localRotation=Quaternion.Slerp(neck.localRotation,Quaternion.Euler(12,0,0),recoil);
                for(int i=0;i<2;i++)upperArms[i].localRotation=Quaternion.Slerp(upperArms[i].localRotation,Quaternion.Euler(25,0,i==0?-18:18),recoil);
            }
        }
    }
}
