using UnityEngine;
namespace Game
{
    // Imported shoulder/elbow/wrist weights preserve the grip's anatomy.
    // No mesh vertex is stretched or sheared toward the camera.
    public sealed class FirstPersonArm:MonoBehaviour
    {
        public Camera eyes;
        public Transform bodyFrame;
        public Vector3 bodyAnchor=new Vector3(.32f,-.32f,.10f);
        public Vector3 forearmAxis=Vector3.forward;
        public Transform upper,lower,wrist,lowerTwist;
        public Vector3 wristOffset,elbowPole;
        public Vector3 handForward=Vector3.forward;
        public Quaternion upperRest,lowerRest,wristRest,wristRotation,lowerTwistRest;
        public Vector3 upperPosition,lowerPosition,wristPosition;
        public float upperLength,lowerLength;
        public Vector3 ForearmEnd=>bodyFrame?bodyFrame.TransformPoint(bodyAnchor):eyes?eyes.transform.TransformPoint(bodyAnchor):Vector3.zero;
        public void Bind()
        {
            upperRest=upper.localRotation;lowerRest=lower.localRotation;wristRest=wrist.localRotation;
            upperPosition=upper.localPosition;lowerPosition=lower.localPosition;wristPosition=wrist.localPosition;
            upperLength=Vector3.Distance(upper.position,lower.position);lowerLength=Vector3.Distance(lower.position,wrist.position);
            wristOffset=transform.InverseTransformPoint(wrist.position);wristRotation=Quaternion.Inverse(transform.rotation)*wrist.rotation;
            Vector3 knuckles=Vector3.zero;int count=0;string side=wrist.name.EndsWith(".L")?".L":".R";
            foreach(var bone in GetComponentsInChildren<Transform>(true))if(bone.name=="lowerarm02"+side)lowerTwist=bone;
            if(lowerTwist)lowerTwistRest=lowerTwist.localRotation;
            foreach(var bone in GetComponentsInChildren<Transform>(true))
                if(bone.name.StartsWith("finger")&&bone.name.Contains("-1.")&&!bone.name.StartsWith("finger1-")&&bone.name.EndsWith(side)){knuckles+=bone.position;count++;}
            if(count>0)handForward=transform.InverseTransformDirection(knuckles/count-wrist.position).normalized;
            elbowPole=new Vector3(bodyAnchor.x*1.3f,-.60f,.21f);
        }
        public void Pose()
        {
            if(!eyes||!upper||!lower||!wrist)return;
            upper.localPosition=upperPosition;lower.localPosition=lowerPosition;wrist.localPosition=wristPosition;
            upper.localRotation=upperRest;lower.localRotation=lowerRest;wrist.localRotation=wristRest;
            if(lowerTwist)lowerTwist.localRotation=lowerTwistRest;
            Vector3 target=transform.TransformPoint(wristOffset),shoulder=ForearmEnd,line=target-shoulder;
            float reach=upperLength+lowerLength-.003f;
            // The shoulder can follow a large swing; bone lengths never change.
            if(line.magnitude>reach)shoulder+=line.normalized*(line.magnitude-reach);
            upper.position=shoulder;line=target-shoulder;
            float distance=Mathf.Clamp(line.magnitude,.02f,reach);Vector3 direction=line.normalized;
            float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
            // The elbow has one free degree of freedom on its reach circle.
            // Choose the point nearest the hand axis with a downward bias.
            Vector3 palm=transform.TransformDirection(handForward).normalized;
            Vector3 down=eyes.transform.TransformDirection(new Vector3(Mathf.Sign(bodyAnchor.x)*.35f,-1,-.2f));
            Vector3 pole=Vector3.ProjectOnPlane(down*.42f-palm,direction);
            if(pole.sqrMagnitude<.0001f)pole=Vector3.ProjectOnPlane(eyes.transform.right,direction);
            Vector3 elbow=shoulder+direction*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
            // Let the concealed shoulder follow the action before the wrist
            // buckles. Keep the palm locked and both bone lengths invariant.
            Vector3 axis=Vector3.RotateTowards(palm,(target-elbow).normalized,32*Mathf.Deg2Rad,0);
            elbow=target-axis*lowerLength;
            shoulder=elbow+(shoulder-elbow).normalized*upperLength;
            upper.position=shoulder;
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(wrist.position-lower.position,target-lower.position)*lower.rotation;
            Quaternion gripRotation=transform.rotation*wristRotation;
            AlignWrist(lower,lowerTwist,wrist,target,gripRotation);
        }
        public static void AlignWrist(Transform lower,Transform twist,Transform wrist,Vector3 target,Quaternion gripRotation)
        {
            // Swing-twist decomposition avoids switching reference axes during
            // a turn. Rotate about the whole forearm line, then its distal half.
            Vector3 axis=(target-lower.position).normalized;
            Quaternion delta=gripRotation*Quaternion.Inverse(wrist.rotation);
            float sin=Vector3.Dot(axis,new Vector3(delta.x,delta.y,delta.z));
            float roll=Mathf.DeltaAngle(0,2*Mathf.Atan2(sin,delta.w)*Mathf.Rad2Deg);
            lower.rotation=Quaternion.AngleAxis(roll*(twist?.45f:1),axis)*lower.rotation;
            if(twist)twist.rotation=Quaternion.AngleAxis(roll*.55f,(target-twist.position).normalized)*twist.rotation;
            wrist.rotation=gripRotation;
        }
        void LateUpdate(){Pose();}
    }
}
