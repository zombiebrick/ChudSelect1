using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Additive, render-only guard layer. Restore the sampled channels before each
    // rig advances so a paused clip or multiple camera passes cannot accumulate it.
    internal sealed class GuardPose
    {
        readonly Transform root;
        readonly string hero;
        readonly Transform[] changed=new Transform[18];
        readonly Quaternion[] turns=new Quaternion[18];
        readonly Vector3[] offsets=new Vector3[18];
        int saved;
        Transform upper,head,left,right,leftEnd,rightEnd,earL,earR;
        Transform catLeft,catRight,book,bookHand,folioL,folioR;
        Transform mace,bell;
        float weight,kick,strain,drive,pressure,breath;

        public GuardPose(Transform actor,string champion)
        {
            root=actor;
            hero=champion;
            if(hero!="pickle")Bind();
        }

        void Bind()
        {
            var all=root.GetComponentsInChildren<Transform>(true);
            System.Func<string,Transform> Find=name=>System.Array.Find(all,x=>x.name==name);
            switch(hero)
            {
                case "rat":
                    left=Find("ForeL");right=Find("ForeR");
                    leftEnd=Find("ForeLPaw");rightEnd=Find("ForeRPaw");
                    earL=Find("EarL");earR=Find("EarR");
                    upper=Find("Spine2");head=Find("Head");
                    break;
                case "zombiebrick":
                    left=Find("ArmL");right=Find("ArmR");
                    leftEnd=Find("HandL");rightEnd=Find("HandR");
                    head=Find("Head");upper=Find("Chest");
                    break;
                case "burger":
                    left=Find("Arm-1");right=Find("Arm1");
                    leftEnd=Find("Fist-1");rightEnd=Find("Fist1");
                    head=Find("Head");
                    break;
                case "crab":
                    left=Find("Arm-1");right=Find("Arm1");
                    leftEnd=Find("Fist-1");rightEnd=Find("Fist1");
                    catLeft=Find("CatArmL");catRight=Find("CatArmR");
                    book=Find("Tome");bookHand=leftEnd;
                    folioL=Find("FolioL");folioR=Find("FolioR");
                    head=Find("Head");
                    break;
                case "kaiser":
                    left=Find("Arm-1");right=Find("Arm1");
                    leftEnd=Find("Hand-1");rightEnd=Find("Hand1");
                    mace=Find("Mace");bell=Find("Bell");
                    head=Find("Helm");upper=Find("Chest");
                    break;
                case "pickle":
                    // Heartwood is created on first transformation, not at spawn.
                    left=Find("Left bough");right=Find("Right bough");
                    leftEnd=Find("Left maul");rightEnd=Find("Right maul");
                    head=Find("Crown");
                    break;
            }
        }

        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public void Advance(float strength,float t,float clock)
        {
            weight=strength;
            float since=Max(0,t-.14f);
            kick=Sin(49*since)*Exp(-16*since);
            pressure=Ramp(.14f,.24f,t)*(1-Ramp(.36f,.63f,t));
            strain=Ramp(.17f,.27f,t)*(1-Ramp(.68f,.78f,t))*(Sin(41*t)+.33f*Sin(87*t));
            drive=Ramp(.63f,.77f,t)*(1-Ramp(.78f,.97f,t));
            breath=Sin(clock*4.3f);
        }

        void Save(Transform joint)
        {
            changed[saved]=joint;
            turns[saved]=joint.localRotation;
            offsets[saved++]=joint.localPosition;
        }

        public void Restore()
        {
            while(saved>0)
            {
                var joint=changed[--saved];
                if(!joint)continue;
                joint.localPosition=offsets[saved];
                joint.localRotation=turns[saved];
            }
        }

        void Tilt(Transform joint,float pitch,float yaw=0,float roll=0)
        {
            if(!joint)return;
            Save(joint);
            var basis=root.rotation;
            joint.rotation=basis*Quaternion.Euler(pitch*weight,yaw*weight,roll*weight)*
                Quaternion.Inverse(basis)*joint.rotation;
        }

        void Lift(Transform arm,Transform hand,float reach,float rise,float narrow)
        {
            if(!arm || !hand || !arm.gameObject.activeInHierarchy)return;
            var from=hand.position-arm.position;
            if(from.sqrMagnitude<.00001f)return;
            float side=Sign(Vector3.Dot(arm.position-root.position,root.right));
            var to=root.forward*reach+Vector3.up*rise-root.right*(side*narrow);
            Save(arm);
            arm.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,to),weight)*arm.rotation;
        }

        // Use the exposed section of the actual animated shaft. The Guard take
        // solves both palms together. Do not rotate either wrist a second time.
        public Vector3 Contact(float slide)
        {
            if(mace && bell && leftEnd && rightEnd)
            {
                var shaft=(bell.position-mace.position).normalized;
                var between=Vector3.Lerp(leftEnd.position,rightEnd.position,.5f+.06f*slide);
                return mace.position+Vector3.Project(between-mace.position,shaft)+root.forward*.075f;
            }
            // Daniel and Heartwood brace a projecting ward between the two hands.
            if(leftEnd && rightEnd && leftEnd.gameObject.activeInHierarchy)
                return Vector3.Lerp(leftEnd.position,rightEnd.position,.5f+.05f*slide)+root.forward*.24f;
            return root.position+Vector3.up*1.38f+root.forward*1.13f;
        }

        // A descending claw bears on the upper surface of a single brace.
        // Read the posed book in either form, including when the human is hidden.
        public Vector3? TitanBrace()
        {
            // Kacper can have the tome in flight when the guard begins.
            if(hero=="crab" && book && book.gameObject.activeInHierarchy &&
               (book.position-root.position).sqrMagnitude<9f &&
               folioL && folioR && folioL.gameObject.activeInHierarchy && folioR.gameObject.activeInHierarchy)
                return (folioL.position+folioR.position)*.5f+Vector3.up*.06f;
            if(!rightEnd || !rightEnd.gameObject.activeInHierarchy)return null;
            if(hero=="burger")return rightEnd.position+Vector3.up*.10f+root.forward*.05f;
            if(hero=="pickle")return rightEnd.position+Vector3.up*.17f;
            return null;
        }

        public void Apply(bool sword)
        {
            Restore();
            if(weight<=0 || sword || !root.gameObject.activeInHierarchy)return;
            float reach=.96f-.18f*pressure-.16f*kick+.21f*drive;
            float lift=.028f*breath+.054f*strain-.16f*kick-.11f*pressure+.15f*drive;
            if(hero=="pickle" && !left)Bind();
            switch(hero)
            {
                case "rat":
                    Tilt(upper,7-6*kick+4*drive,4*strain);
                    Lift(left,leftEnd,reach,.19f+lift,.28f);
                    Lift(right,rightEnd,reach,.03f+lift,.29f);
                    Tilt(earL,-22-17*kick,0,-13);Tilt(earR,-22-17*kick,0,13);
                    break;
                case "burger":
                    Lift(left,leftEnd,reach,-.21f+lift,.35f);
                    Lift(right,rightEnd,reach,.07f+lift,.54f);
                    break;
                case "crab":
                    var before=bookHand?bookHand.position:Vector3.zero;
                    Lift(left,leftEnd,reach,-.17f+lift,.32f);
                    Lift(right,rightEnd,reach,.1f+lift,.37f);
                    Tilt(catLeft,-46+lift*18,0,-18);
                    Tilt(catRight,-46+lift*18,0,18);
                    if(book)
                    {
                        Tilt(book,-28+lift*12,0,strain*2);
                        if(bookHand && bookHand.gameObject.activeInHierarchy)book.position+=bookHand.position-before;
                    }
                    break;
                case "kaiser":return;
                case "pickle":
                    Lift(left,leftEnd,reach,.08f+lift,.47f);
                    Lift(right,rightEnd,reach,-.19f+lift,.39f);
                    break;
            }
            Tilt(head,7-12*kick+4*pressure-6*drive,3*strain,2*breath);
        }
    }
}


