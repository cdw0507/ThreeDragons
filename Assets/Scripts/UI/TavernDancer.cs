using UnityEngine;

namespace ThreeDragons.UI
{
    // Express joint rotations in the stage axes at bind time. FBX can give
    // every bone a different local basis, including a rotated armature root.
    internal sealed class TavernDancer
    {
        readonly struct Joint
        {
            public readonly Transform Bone;
            readonly Quaternion rest,basis;
            public Joint(Transform root, Transform bone)
            {
                Bone=bone;
                rest=bone.localRotation;
                basis=Quaternion.Inverse(root.rotation)*bone.rotation;
            }
            public void Bend(float x,float y,float z)
            {
                Bone.localRotation=rest*Quaternion.Inverse(basis)*Quaternion.Euler(x,y,z)*basis;
            }
        }

        public readonly Transform Root;
        public Transform Head=>head.Bone;
        readonly Joint hips,waist,chest,head;
        readonly Joint[] thigh=new Joint[2],shin=new Joint[2],foot=new Joint[2];
        readonly Vector3 restHip;
        readonly Joint[] arm=new Joint[2],elbow=new Joint[2],wrist=new Joint[2],hem=new Joint[2];
        readonly float[] side=new float[2];

        public TavernDancer(Transform parent,bool close,Material silk)
        {
            string resource="SilkDance/"+(close?"Close":"Room");
            Root=new GameObject("Silk dancer").transform;
            Root.SetParent(parent,false);
            var model=Object.Instantiate(Resources.Load<GameObject>(resource),Root,false);
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!silk.mainTexture)silk.mainTexture=Resources.Load<Texture2D>(resource);
            skin.sharedMaterial=silk;
            skin.updateWhenOffscreen=true;
            skin.quality=SkinQuality.Bone4;
            var bones=model.GetComponentsInChildren<Transform>();
            foreach(var t in bones)t.gameObject.layer=30;
            Transform Find(string name)=>System.Array.Find(bones,b=>b.name==name);
            // Both wrists are in front of the hips in the source A-pose.
            if(Root.InverseTransformPoint(Find("WristA").position).z>0)
                model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
            Joint Bind(string name)=>new Joint(Root,Find(name));
            hips=Bind("Hips"); restHip=hips.Bone.localPosition;
            waist=Bind("Waist"); chest=Bind("Chest"); head=Bind("Head");
            for(int i=0;i<2;i++){
                string suffix=i==0?"A":"B";
                thigh[i]=Bind("Thigh"+suffix);
                shin[i]=Bind("Shin"+suffix);
                foot[i]=Bind("Foot"+suffix);
                arm[i]=Bind("Arm"+suffix);
                elbow[i]=Bind("Elbow"+suffix);
                wrist[i]=Bind("Wrist"+suffix);
                hem[i]=Bind("Hem"+suffix);
                side[i]=Mathf.Sign(Root.InverseTransformPoint(elbow[i].Bone.position).x);
            }
        }

        public void Pose(float t,float finish,float affection)
        {
            float beat=t*Mathf.PI;
            float sway=Mathf.Sin(.72f*beat);
            float turn=Mathf.SmoothStep(0,1,(t-1.94f)/1.62f);
            float flare=Mathf.Sin(turn*Mathf.PI);
            Root.localRotation=Quaternion.Euler(0,360*turn+17*sway-22*finish,0);
            // Transfer weight between the feet and soften both knees on the downbeat.
            float shift=.044f*sway*(1-flare);
            float bend=5+4*Mathf.Cos(beat*1.44f);
            hips.Bone.localPosition=restHip+hips.Bone.parent.InverseTransformVector(
                Root.TransformVector(new Vector3(shift,-.74f*(1-Mathf.Cos(bend*Mathf.Deg2Rad)),0)));
            waist.Bend(2+3*Mathf.Sin(beat-.35f),-10*sway,7*sway);
            chest.Bend(-3+4*finish,-8*Mathf.Sin(.72f*beat-.65f),-4*Mathf.Sin(.72f*beat-.56f));
            head.Bend(10+3*Mathf.Cos(beat)-3*finish,-8*sway+20*finish+12*flare,
                -6*Mathf.Cos(.72f*beat)-5*finish*affection);
            for(int i=0;i<2;i++){
                float s=side[i];
                float rock=-shift*74;
                float step=flare*(s>0?11:1);
                thigh[i].Bend(bend+step,0,rock);
                shin[i].Bend(-2*bend-step*2,0,0);
                foot[i].Bend(bend-step,0,-rock);
                float wave=beat*.72f+s*1.38f;
                float lift=44+34*Mathf.Sin(wave)+5*Mathf.Cos(beat*1.6f);
                float arc=23+21*Mathf.Sin(wave-.85f)+flare*19;
                float curl=15*Mathf.Cos(wave-1.24f);
                arm[i].Bend(9+9*Mathf.Cos(wave),s*12,s*Mathf.Lerp(lift,s<0?67:9,finish));
                elbow[i].Bend(7+9*Mathf.Sin(wave),s*14,s*Mathf.Lerp(arc,s<0?52:24,finish));
                wrist[i].Bend(8*Mathf.Cos(wave),s*9,s*Mathf.Lerp(curl,s<0?21:-16,finish));
                hem[i].Bend(-4*flare,4*Mathf.Sin(.72f*beat-.9f)-12*flare,
                    s*(2+9*flare)+3*Mathf.Sin(.72f*beat-1.2f));
            }
        }
    }
}
