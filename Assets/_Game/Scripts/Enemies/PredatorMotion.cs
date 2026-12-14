using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    // Plant in world space, release in gait order and sample the floor only on
    // touchdown. Turns use the velocity of the individual socket, not the root.
    sealed class GroundedLimb
    {
        readonly Transform root,upper,lower,ankle;
        readonly Vector3 rest,pole;
        readonly Quaternion footRotation;
        readonly float a,b,offset,clearance,lift;
        readonly int mask;
        Vector3 plant,home,start,end,current;
        float progress,lastPhase;
        bool moving,initialized;
        public GroundedLimb(Transform owner,Transform hip,Transform knee,Transform foot,float phase,float sole,float height,Vector3 bend)
        {
            root=owner;upper=hip;lower=knee;ankle=foot;
            rest=root.InverseTransformPoint(foot.position);
            pole=bend.sqrMagnitude>.00001f?bend:root.InverseTransformVector(knee.position-hip.position);
            a=(hip.position-knee.position).magnitude;b=(foot.position-knee.position).magnitude;
            footRotation=Quaternion.Inverse(root.rotation)*foot.rotation;
            offset=phase;clearance=sole;lift=height;
            mask=LayerMask.GetMask("WorldSolid","LightBlocker");
        }
        Vector3 Ground(Vector3 p)
        {
            if(Physics.Raycast(p+Vector3.up*.43f,Vector3.down,out var hit,1.17f,mask,QueryTriggerInteraction.Ignore)
                &&hit.normal.y>.6f&&Mathf.Abs(hit.point.y-root.position.y)<.4f)p.y=hit.point.y+clearance;
            return p;
        }
        public void Reset(){initialized=false;}
        public void Step(float dt,float cycle,float stride,float cadence,float swing,float toeRoll,bool wide,float weight=1)
        {
            Vector3 restNow=root.TransformPoint(rest);
            if(!initialized||dt<=0||dt>.24f||(restNow-home).sqrMagnitude>1)
            {
                home=restNow;current=plant=Ground(home);initialized=true;moving=false;
            }
            Vector3 velocity=Vector3.ProjectOnPlane(restNow-home,Vector3.up)/Mathf.Max(dt,.001f);
            home=restNow;
            float t=Mathf.Repeat(cycle+offset,1);
            float error=Vector3.Distance(home,plant);
            bool walking=velocity.sqrMagnitude>.004f;
            bool release=t<lastPhase;lastPhase=t;
            float limit=wide?.59f:.37f;
            float rate=Mathf.Max(1.25f,cadence)/swing;
            if(!moving&&((walking&&release)||error>limit||(!walking&&error>.075f)))
            {
                moving=true;start=current;progress=0;
                float reach=Mathf.Min(limit,stride*(1-swing)*.44f);
                float lead=(1/rate)+(1-swing)*.42f/Mathf.Max(1.25f,cadence);
                end=Ground(home+Vector3.ClampMagnitude(velocity*lead,reach+stride*swing));
            }
            float arc=0;
            if(moving)
            {
                progress=Mathf.Min(1,progress+dt*rate);
                if(!walking)end=Vector3.Lerp(end,Ground(home),Mathf.Min(1,dt*20));
                float u=progress*progress*(3-2*progress);
                arc=4*u*(1-u);
                current=Vector3.Lerp(start,end,u)+Vector3.up*(arc*lift*Mathf.Clamp((end-start).magnitude/.38f,.29f,1));
                if(progress>=1){plant=current=end;moving=false;}
            }
            Vector3 target=current,delta=target-upper.position;
            if(wide&&Physics.SphereCast(upper.position,.025f,delta.normalized,out var hit,delta.magnitude,mask,QueryTriggerInteraction.Ignore)
                &&hit.normal.y<.55f)target=hit.point+hit.normal*.044f;
            Vector3 axis=target-upper.position;
            target=upper.position+Vector3.ClampMagnitude(axis,a+b-.002f);
            Vector3 joint=MonsterPresentation.SolveJoint(upper.position,target,root.TransformDirection(pole),a,b);
            var desiredFoot=Quaternion.AngleAxis(arc*toeRoll*(1.2f-2*progress),root.right)*root.rotation*footRotation;
            var animated=ankle.rotation;
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(lower.position-upper.position,joint-upper.position),weight)*upper.rotation;
            lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(ankle.position-lower.position,target-lower.position),weight)*lower.rotation;
            ankle.rotation=Quaternion.Slerp(animated,desiredFoot,weight);
        }
    }

    // Additive pose, evaluated once after the playable mixer. Never moves the
    // collider, navigation root or the player's damage and attack timers.
    sealed class PredatorMotion
    {
        public enum Species { Wolf,Cinder,Amphibian }
        readonly Transform root,body,chest,head,neck,jaw,tail,tip,left,right;
        readonly GroundedLimb[] legs;
        readonly Species kind;
        Vector3 previous;
        float rotation,lean,pace,elapsed,shudder,cycle,yaw,pitch;
        bool started;
        public float Phase=>cycle;
        public PredatorMotion(Transform actor,Animator animator,Species species)
        {
            root=actor;kind=species;
            var joints=new Dictionary<string,Transform>();
            foreach(var t in animator.GetComponentsInChildren<Transform>(true))joints[t.name]=t;
            Transform Bone(string name)=>joints.TryGetValue(name,out var bone)?bone:null;
            bool wolf=kind==Species.Wolf;
            body=Bone(wolf?"b_Hip":kind==Species.Cinder?"Root":"Pelvis");
            chest=Bone(wolf?"b_Spine02":"Spine");
            head=Bone(wolf?"b_Head":"Head");neck=Bone(wolf?"b_Neck":"Neck");
            jaw=Bone(wolf?"b_Jaw":"Jaw");tail=Bone(wolf?"b_Tail01":"Tail");tip=Bone(wolf?"b_Tail03":"TailTip");
            left=Bone("UpperArm_L");right=Bone("UpperArm_R");
            legs=new GroundedLimb[wolf?4:kind==Species.Cinder?6:0];
            void Add(int index,string top,string mid,string end,float offset,float sole,float lift,Vector3 pole)
            {
                var a=Bone(top);var b=Bone(mid);var c=Bone(end);
                if(a&&b&&c)legs[index]=new GroundedLimb(root,a,b,c,offset,sole,lift,pole);
            }
            for(int side=0;side<2;side++)
            {
                if(wolf)
                {
                    string prefix=side==0?"b_Left":"b_Right";
                    Add(side,prefix+"UpperArm",prefix+"ForeArm",prefix+"Hand01",side*.5f,.104f,.145f,Vector3.back);
                    Add(side+2,prefix+"Leg01",prefix+"Leg02",prefix+"Foot01",side*.5f+.56f,.205f,.123f,Vector3.forward);
                }
                if(kind==Species.Cinder)for(int n=0;n<3;n++)
                {
                    string prefix="Leg_"+(side==0?-1:1)+"_"+n+"_";
                    Add(side*3+n,prefix+"0",prefix+"1",prefix+"2",side*.5f+n*.43f,.218f,.147f,Vector3.zero);
                }
            }
        }
        public void Impact()=>shudder=1;
        public void Advance(float dt,float speed,float stride,Vector3? gaze)
        {
            var p=root.position;float heading=root.eulerAngles.y;
            if(!started||dt<=0||(previous-p).sqrMagnitude>4)
            {
                previous=p;rotation=heading;started=true;lean=pace=elapsed=yaw=pitch=cycle=shudder=0;
                foreach(var l in legs)l?.Reset();
            }
            float turn=Mathf.DeltaAngle(rotation,heading);
            float blend=1-Mathf.Exp(-dt*10);
            lean=Mathf.Lerp(lean,Mathf.Clamp(turn/Mathf.Max(.001f,dt*170),-1,1),blend);
            pace=Mathf.Lerp(pace,Mathf.Clamp01(speed/2.3f),blend);
            elapsed+=dt;shudder=Mathf.Max(0,shudder-dt*2.65f);
            cycle=Mathf.Repeat(cycle+(speed*dt+Mathf.Abs(turn)*.0045f)/stride,1);
            rotation=heading;previous=p;
            Vector3 aim=gaze.HasValue&&head?root.InverseTransformDirection(gaze.Value-head.position).normalized:Vector3.forward;
            yaw=Mathf.Lerp(yaw,Mathf.Clamp(Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,-26,26),blend);
            pitch=Mathf.Lerp(pitch,Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(aim.y,-1,1))*Mathf.Rad2Deg,-19,18),blend);
        }
        void Rotate(Transform joint,float x,float y,float z)
        {
            if(joint)joint.rotation=root.rotation*Quaternion.Euler(x,y,z)*Quaternion.Inverse(root.rotation)*joint.rotation;
        }
        public void Pose(float dt,float speed,float locomotion,float idle,float load,float howl=0)
        {
            if(!body||!head)return;
            bool wolf=kind==Species.Wolf;
            float a=cycle*6.283185f,u=Mathf.Sin(a),v=Mathf.Cos(2*a);
            float breath=Mathf.Sin(elapsed*(wolf?3.8f:2.7f))+.22f*Mathf.Sin(elapsed*7.3f);
            float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(elapsed*2.32f+.8f)),13)*idle;
            float kick=Mathf.Sin((1-shudder)*8)*shudder;
            float move=pace*locomotion;
            float live=Mathf.Clamp01(locomotion+idle);
            float dip=(wolf?.064f:.032f)*move;
            float track=wolf?Mathf.Max(-8,pitch):pitch;
            body.position+=root.up*(breath*.011f*live-dip*(.7f+.6f*v)-.06f*load-.047f*kick)-root.forward*(kick*.071f);
            Rotate(body,5*kick,0,-lean*move*6);
            Rotate(chest,breath*1.35f*live-kick*12,-u*5*move,lean*-5+u*3*move);
            Rotate(neck,track*.35f*live+v*3*move-14*howl+(wolf?15:5)*move,yaw*.38f*live+lean*6,-6*twitch);
            Rotate(head,(track*.54f+breath*1.3f+(wolf?5:0))*live-8*twitch-13*kick-12*howl,
                yaw*.53f*live+u*2*move+kick*14+4*twitch,-lean*5+twitch*10+7*kick);
            Rotate(jaw,(3+3*breath)*live+howl*21+kick*8,0,0);
            Rotate(tail,(wolf?11:0)*live+3*v*move,-lean*24+Mathf.Sin(a-.85f)*11*move+breath*6,0);
            Rotate(tip,4*u*move,-lean*16+Mathf.Sin(a-1.9f)*16*move+Mathf.Sin(elapsed*3)*7,0);
            if(kind==Species.Amphibian)
            {
                Rotate(left,8*u*move,3*breath*live,3*breath*live-8*load);
                Rotate(right,-8*u*move,-3*breath*live,-3*breath*live+8*load);
            }
            if(live<.03f){foreach(var l in legs)l?.Reset();return;}
            float stride=wolf?1.46f:1.22f;
            foreach(var leg in legs)leg?.Step(dt,cycle,stride,Mathf.Max(1.4f,speed/stride),wolf?.62f:.46f,wolf?44:27,!wolf,live);
        }
    }
}
