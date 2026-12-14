using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // Keep a separate shadow-only pass. A viewmodel cannot be used as the
    // player's torso, and the personal flashlight must not project its owner.
    public sealed partial class PlayerPresence
    {
        Material caster,propCaster;
        GameSession session;
        Transform lamp,axe,gun;
        FirstPersonArm lampArm,axeArm,gunArm;
        static readonly int Stride=Shader.PropertyToID("_Stride");
        static readonly int Carry=Shader.PropertyToID("_Carry");
        static readonly int LeftUpper=Shader.PropertyToID("_LeftUpper"),LeftLower=Shader.PropertyToID("_LeftLower");
        static readonly int RightUpper=Shader.PropertyToID("_RightUpper"),RightLower=Shader.PropertyToID("_RightLower");
        public void BindShadow(GameSession game)
        {
            if(caster||!bodyMorph||game.mechanicsTest)return;
            var shader=Resources.Load<Shader>("Blackpine/PlayerShade");
            if(!shader||!bodyMorph.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord2))return;
            session=game;caster=new Material(shader){name="Body and carried equipment"};
            propCaster=new Material(shader){name="Held props"};
            propCaster.SetVector(Carry,Vector4.zero);
            propCaster.SetVector(Stride,Vector4.zero);
            var materials=bodyMorph.sharedMaterials;
            for(int i=0;i<materials.Length;i++)materials[i]=caster;
            bodyMorph.sharedMaterials=materials;
            lamp=game.player.handLight;axe=game.axe.heldModel;gun=game.shotgun.heldModel;
            var parts=new List<Renderer>(bodyRenderers);
            FirstPersonArm Track(Transform item)
            {
                foreach(var filter in item.GetComponentsInChildren<MeshFilter>(true))
                {
                    var original=filter.GetComponent<MeshRenderer>();
                    if(!original||!filter.sharedMesh||!original.enabled||!original.sharedMaterial)continue;
                    if(filter.GetComponentInParent<FirstPersonArm>())continue;
                    var proxy=new GameObject("Carried silhouette",typeof(MeshFilter),typeof(MeshRenderer));
                    proxy.layer=bodyMorph.gameObject.layer;
                    proxy.transform.SetParent(filter.transform,false);
                    proxy.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                    var r=proxy.GetComponent<MeshRenderer>();
                    var slots=new Material[filter.sharedMesh.subMeshCount];
                    for(int n=0;n<slots.Length;n++)slots[n]=propCaster;
                    r.sharedMaterials=slots;
                    r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;r.receiveShadows=false;
                    r.renderingLayerMask=BodyShadowLayer;r.lightProbeUsage=LightProbeUsage.Off;
                    r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    parts.Add(r);
                }
                return item.GetComponentInChildren<FirstPersonArm>(true);
            }
            Track(lamp);
            lampArm=flashlightGrip.GetComponent<FirstPersonArm>();
            axeArm=Track(axe);gunArm=Track(gun);
            bodyRenderers=parts.ToArray();
            UpdateShadow();
        }
        // Align each section of the original arm to its tracked grip. The axis
        // scale is independent of thickness. The end of the hand cups the item.
        static Matrix4x4 Bone(Vector3 bindStart,Vector3 bindEnd,Vector3 start,Vector3 end,float width)
        {
            Vector3 axis=bindEnd-bindStart,target=end-start;
            Quaternion basis=Quaternion.LookRotation(axis,Vector3.forward);
            var toWorld=Quaternion.FromToRotation(axis,target)*basis;
            var scale=new Vector3(width,width,target.magnitude/axis.magnitude);
            return Matrix4x4.TRS(start,toWorld,scale)*Matrix4x4.Rotate(Quaternion.Inverse(basis))*Matrix4x4.Translate(-bindStart);
        }
        void PoseCarried(float side,Transform item,FirstPersonArm arm,float drop)
        {
            float scale=standingScale.y;
            var pivot=new Vector3(side*.197f,1.336f,.013f);
            var mid=new Vector3(side*.247f,1.071f,.029f);
            var palm=new Vector3(side*.253f,.816f,.121f);
            var shoulder=transform.TransformPoint(standingOffset+pivot*scale-Vector3.up*drop);
            var center=arm?arm.transform.TransformPoint(arm.wristOffset):item.position;
            if(arm)center+=arm.transform.TransformDirection(arm.handForward)*.078f;
            var elbow=MonsterPresentation.SolveJoint(shoulder,center,transform.TransformDirection(new Vector3(side*.49f,-1,-.18f)),.328f,.348f);
            caster.SetMatrix(side<0?LeftUpper:RightUpper,Bone(pivot,mid,shoulder,elbow,scale));
            caster.SetMatrix(side<0?LeftLower:RightLower,Bone(mid,palm,elbow,center,scale));
        }
        public void UpdateShadow()
        {
            if(!caster||!session)return;
            PlayerMotor p=session.player;
            bool arena=session.Finale?.Equipped==true;
            bool right=arena||session.Inventory.HasAxe||session.Inventory.ShotgunEquipped;
            float drop=(p.Crouching?.5f:p.Moving&&p.Grounded?(p.Sprinting?.15f:.11f):0)*standingScale.y;
            PoseCarried(-1,lamp,lampArm,drop);
            if(arena)PoseCarried(1,session.Finale.Prop,session.Finale.Hand,drop);
            else if(right)
            {
                bool longItem=session.Inventory.ShotgunEquipped;
                PoseCarried(1,longItem?gun:axe,longItem?gunArm:axeArm,drop);
            }
            var motion=p.Moving&&p.Grounded?p.LocalTravelDirection:Vector3.zero;
            var step=Mathf.Cos(p.GaitPhase*2*Mathf.PI);
            var travel=motion*step*(p.Crouching?.18f:p.Sprinting?.44f:.37f);
            if(!p.Crouching&&motion.sqrMagnitude>.01f)
                travel.z-=step*(p.Sprinting?.44f:.37f);
            var correction=transform.TransformDirection(travel);
            caster.SetVector(Stride,new Vector4(correction.x,correction.z,
                p.Crouching&&motion.sqrMagnitude>.01f?Mathf.Sin(p.GaitPhase*2*Mathf.PI)*.082f:0,0));
            caster.SetVector(Carry,new Vector4(arena?0:1,right?1:0,0,0));
        }
        void LateUpdate(){if(caster&&session.State.Running)UpdateShadow();}
        void OnDestroy(){if(caster)Destroy(caster);if(propCaster)Destroy(propCaster);}
    }
}
