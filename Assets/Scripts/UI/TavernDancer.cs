using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.UI
{
    // Express joint rotations in the stage axes at bind time. FBX can give
    // every bone a different local basis, including a rotated armature root.
    public sealed class TavernDancer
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
        readonly Quaternion[] relaxed=new Quaternion[2];
        readonly float[] side=new float[2];

        public enum Costume { Officer, GuardF, Scholar, ScholarF, Merchant, MerchantF, Citizen, CitizenF, Patrol }
        public readonly Costume Outfit;
        public static Costume ForOfficer(GameState state,Officer officer)
        {
            bool female=MarriageSystem.IsFemaleOfficer(officer.id);
            if(CouncilBook.Civil(state,officer))return female?Costume.ScholarF:Costume.Scholar;
            return female?Costume.GuardF:Costume.Officer;
        }
        public static Costume ForLocal(bool merchant,bool female)
        {
            if(merchant)return female?Costume.MerchantF:Costume.Merchant;
            return female?Costume.CitizenF:Costume.Citizen;
        }

        static readonly Color[] RobeDyes={
            Color.clear,new Color(.18f,.69f,.61f,1),new Color(.51f,.41f,.74f,1),
            new Color(.54f,.67f,.83f,1),new Color(.63f,.32f,.36f,1)
        };

        // The first five materials tint the original armour. All tailored meshes share one atlas.
        public static TavernDancer Figure(Transform parent,Material[] pool,Costume outfit,int index,int layer=30)
        {
            int slot=outfit==Costume.Officer?index%5:5;
            if(!pool[slot])pool[slot]=Uniform(slot);
            var figure=new TavernDancer(parent,false,pool[slot],true,layer,outfit);
            if(slot==5 && outfit!=Costume.Patrol && index%RobeDyes.Length!=0){
                var dye=new MaterialPropertyBlock();
                dye.SetVector("_RobeDye",RobeDyes[index%RobeDyes.Length]);
                figure.Root.GetComponentInChildren<SkinnedMeshRenderer>().SetPropertyBlock(dye);
            }
            return figure;
        }

        public TavernDancer(Transform parent,bool close,Material silk,bool officer=false,int layer=30,Costume outfit=Costume.Officer)
        {
            Outfit=outfit;
            string resource="SilkDance/"+(officer?outfit.ToString():close?"Close":"Room");
            Root=new GameObject(officer?outfit.ToString():"Silk dancer").transform;
            Root.SetParent(parent,false);
            Root.gameObject.layer=layer;
            var model=Object.Instantiate(Resources.Load<GameObject>(resource),Root,false);
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!silk.mainTexture)silk.mainTexture=Resources.Load<Texture2D>(officer && outfit!=Costume.Officer?"SilkDance/Town":resource);
            skin.sharedMaterial=silk;
            skin.updateWhenOffscreen=true;
            skin.quality=SkinQuality.Bone4;
            var bones=model.GetComponentsInChildren<Transform>();
            foreach(var t in bones)t.gameObject.layer=layer;
            Transform Find(string name)=>System.Array.Find(bones,b=>b.name==name);
            // Both wrists are in front of the hips in the source A-pose.
            if(Root.InverseTransformPoint(Find(officer?"FootA":"WristA").position).z*(officer?-1:1)>0)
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
                relaxed[i]=wrist[i].Bone.localRotation;
                if(!officer)hem[i]=Bind("Hem"+suffix);
                side[i]=Mathf.Sign(Root.InverseTransformPoint(elbow[i].Bone.position).x);
            }
        }

        // Solve both segments from the bind pose so the cup follows the hand,
        // even when a target is just outside the reach of the forearm.
        Vector3 Reach(int i,Vector3 target)
        {
            arm[i].Bend(0,0,0);
            elbow[i].Bend(0,0,0);
            wrist[i].Bend(0,0,0);
            Transform shoulder=arm[i].Bone, joint=elbow[i].Bone, hand=wrist[i].Bone;
            Vector3 fingers=hand.InverseTransformDirection(Root.TransformDirection(
                new Vector3(side[i]*.38f,-.89f,-.26f)));
            Vector3 a=Root.InverseTransformPoint(shoulder.position);
            Vector3 b=Root.InverseTransformPoint(joint.position);
            Vector3 c=Root.InverseTransformPoint(hand.position);
            float upper=(a-b).magnitude, lower=(b-c).magnitude;
            Vector3 dir=(target-a).normalized;
            float length=Mathf.Clamp((target-a).magnitude,Mathf.Abs(upper-lower)+.002f,upper+lower-.002f);
            float along=(length*length+upper*upper-lower*lower)/(2*length);
            Vector3 pole=Vector3.ProjectOnPlane(new Vector3(side[i]*.48f,-1,.16f),dir).normalized;
            Vector3 bend=a+dir*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            shoulder.rotation=Quaternion.FromToRotation(joint.position-shoulder.position,
                Root.TransformVector(bend-a))*shoulder.rotation;
            Vector3 forearm=a+dir*length-bend;
            joint.rotation=Quaternion.FromToRotation(hand.position-joint.position,
                Root.TransformVector(forearm))*joint.rotation;
            Vector3 palm=Root.TransformDirection(new Vector3(-side[i]*.68f,.17f,-.58f));
            hand.rotation=Quaternion.FromToRotation(hand.TransformDirection(fingers),palm)*hand.rotation;
            return Root.InverseTransformPoint(hand.position);
        }

        // The room and city share one skinned mesh, with cloth colours per uniform.
        public static Material Uniform(int index)
        {
            var mat=new Material(Resources.Load<Shader>("SilkDance/Silk"));
            Color[] colors={Color.clear,new Color(.19f,.67f,.93f),new Color(.1f,.75f,.54f),
                new Color(.7f,.45f,.85f),new Color(.99f,.69f,.23f)};
            mat.SetColor("_Sash",colors[index%colors.Length]);
            return mat;
        }

        public void OfficerPose(float t,float step,float seat=0,float sip=0,bool play=false,bool read=false,Transform cup=null)
        {
            hips.Bone.localPosition=restHip+hips.Bone.parent.InverseTransformVector(
                Root.TransformVector(new Vector3(0,-.425f*seat+.022f*Mathf.Abs(step),.06f*seat)));
            waist.Bend(-4*seat-3*step,0,step*2);
            chest.Bend(1.3f*Mathf.Sin(t*2),step*6,0);
            head.Bend(read?-21:7*sip-2,-step*5,0);
            for(int i=0;i<2;i++){
                float s=side[i],stride=step*s;
                float lift=Mathf.Max(0,-stride)*15;
                thigh[i].Bend(86*seat+stride*22,0,-s*4);
                shin[i].Bend(-86*seat-lift,0,0);
                foot[i].Bend(lift*.4f,0,0);
                var hand=new Vector3(.34f*s,1.01f,-.105f+.21f*stride);
                if(play)hand=new Vector3(.245f*s,1.29f,-.43f+.055f*Mathf.Sin(t*6+s));
                else if(read)hand=new Vector3(.213f*s,1.13f-.16f*seat,-.402f);
                else hand=Vector3.Lerp(hand,new Vector3(.275f*s,.85f,-.398f),seat);
                if(s>0)hand=Vector3.Lerp(hand,new Vector3(.126f,1.177f,-.29f),sip);
                var wristPoint=Reach(i,hand);
                if(!play && !read)
                    wrist[i].Bone.localRotation=Quaternion.Slerp(wrist[i].Bone.localRotation,relaxed[i],(1-seat)*(1-sip));
                if(s>0 && cup){
                    cup.localScale=Vector3.one*.63f;
                    cup.localPosition=wristPoint+new Vector3(-.052f,-.024f,-.056f);
                    cup.localRotation=Quaternion.Euler(sip*36,0,0);
                }
            }
        }

        public void CarryItem(GameState state,Officer o)
        {
            var mount=Root.GetComponent<CarriedWeapon>()??Root.gameObject.AddComponent<CarriedWeapon>();
            mount.Watch(state,o.id);
        }

        public void Combat(float time,float stride,float wind,float strike,float kick,float hit,
            Transform weapon,Transform paired,bool bow)
        {
            OfficerPose(time,stride);
            waist.Bend(6*strike-12*hit,wind*18-strike*19,-5*kick);
            chest.Bend(5*strike-7*hit,12*wind-16*strike,0);
            head.Bend(-4+hit*8,0,0);
            for(int i=0;i<2;i++){
                bool lead=side[i]>0;
                if(lead && kick>0){
                    thigh[i].Bend(92*kick,0,0);
                    shin[i].Bend(-18*kick,0,0);
                }
                var p=new Vector3(side[i]*.255f,1.26f,-.28f);
                if(lead || paired){
                    p.y+=wind*.42f-.13f*strike+.05f*Mathf.Sin(time*3);
                    p.z+=wind*.37f-strike*.34f;
                }else if(bow)p.z+=wind*.24f;
                var grip=Reach(i,p);
                Transform hand=lead?weapon:paired;
                if(!hand)continue;
                hand.localPosition=grip+new Vector3(-side[i]*.045f,-.036f,-.058f);
                hand.localRotation=Quaternion.AngleAxis(bow?-10:-29+wind*63-strike*68,Vector3.right)*
                    Quaternion.AngleAxis(90,Vector3.up);
            }
        }

        public Vector3 Toast(float t,float lift,float sip,float look)
        {
            chest.Bend(-4*lift-4*look,4-7*look,0);
            head.Bend(8-12*sip+3*Mathf.Sin(t*2),-4+6*look,-4*look);
            Reach(1,new Vector3(.22f,1.05f,-.25f));
            Vector3 hand=Vector3.Lerp(new Vector3(-.24f,1.045f,-.235f),
                new Vector3(-.152f,1.30f,-.39f),lift);
            hand=Vector3.Lerp(hand,new Vector3(-.095f,1.398f,-.153f),sip);
            return Root.TransformPoint(Reach(0,hand)+new Vector3(.056f,.037f,-.047f));
        }

        public void Carry(float stride,float bow,Transform tray)
        {
            float step=Mathf.Sin(stride);
            hips.Bone.localPosition=restHip+hips.Bone.parent.InverseTransformVector(
                Root.TransformVector(Vector3.up*(.016f*Mathf.Abs(step))));
            waist.Bend(-9*bow,0,1.8f*step);
            head.Bend(9+5*bow,3*step,0);
            for(int i=0;i<2;i++){
                float s=side[i];
                thigh[i].Bend(s*step*11,0,0);
                shin[i].Bend(-Mathf.Max(0,s*step)*12,0,0);
                hem[i].Bend(s*step*6,0,0);
                Reach(i,new Vector3(s*.19f,1.135f-.12f*bow,-.34f));
            }
            tray.localPosition=new Vector3(0,1.18f-.12f*bow,-.414f);
        }

        public void Pose(float t,float finish,float affection)
        {
            float beat=t*Mathf.PI*.68f;
            float sway=Mathf.Sin(.72f*beat);
            float turn=Mathf.SmoothStep(0,1,(t-1.25f)/2.85f);
            float flare=Mathf.Sin(turn*Mathf.PI);
            Root.localRotation=Quaternion.Euler(0,360*turn+12*sway-16*finish,0);
            // Transfer weight between the feet and soften both knees on the downbeat.
            float shift=.044f*sway*(1-flare);
            float bend=5+4*Mathf.Cos(beat*1.44f);
            hips.Bone.localPosition=restHip+hips.Bone.parent.InverseTransformVector(
                Root.TransformVector(new Vector3(shift,-.74f*(1-Mathf.Cos(bend*Mathf.Deg2Rad)),0)));
            waist.Bend(2+3*Mathf.Sin(beat-.35f),-10*sway,5*sway);
            chest.Bend(-3+4*finish,-8*Mathf.Sin(.72f*beat-.65f),-4*Mathf.Sin(.72f*beat-.56f));
            head.Bend(10+3*Mathf.Cos(beat)-3*finish,-8*sway+16*finish+9*flare,
                -6*Mathf.Cos(.72f*beat)-5*finish*affection);
            for(int i=0;i<2;i++){
                float s=side[i];
                float rock=-shift*74;
                float step=flare*(s>0?11:1);
                thigh[i].Bend(bend+step,0,rock);
                shin[i].Bend(-2*bend-step*2,0,0);
                foot[i].Bend(bend-step,0,-rock);
                // Keep the upper arm below horizontal. Lead with the elbow,
                // then let the forearm and wrist follow in a slower arc.
                float wave=beat*.64f+s*1.32f;
                float lift=18+10*Mathf.Sin(wave);
                float arc=30+19*Mathf.Sin(wave-.66f);
                float curl=12*Mathf.Sin(wave-1.21f);
                arm[i].Bend(6+3*Mathf.Cos(wave),s*6,s*Mathf.Lerp(lift,s<0?23:12,finish));
                elbow[i].Bend(13+6*Mathf.Sin(wave),s*15,s*Mathf.Lerp(arc,s<0?39:21,finish));
                wrist[i].Bend(7*Mathf.Cos(wave),s*7,s*Mathf.Lerp(curl,s<0?9:-8,finish));
                hem[i].Bend(-4*flare,4*Mathf.Sin(.72f*beat-.9f)-12*flare,
                    s*(2+9*flare)+3*Mathf.Sin(.72f*beat-1.2f));
            }
        }
    }
}
