using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Local cosmetic state. A champion supplies its own sockets, timing and palette.
    sealed class SwingMotion
    {
        readonly Transform root, chest, back, prop, head;
        readonly SocketArm arm;
        readonly LineRenderer[] ribbons=new LineRenderer[3];
        readonly Material trail;
        readonly System.Collections.Generic.List<Material> palette=new System.Collections.Generic.List<Material>();
        readonly System.Random random=new System.Random();
        readonly float handSide;
        int previous=-1,sequence;
        float linger,grip,follow;
        Vector3 from,hand,tip;
        Vector2 axis;
        public float Grip=>grip;
        public int Direction=>previous;

        public SwingMotion(Transform body,Transform[] bones,Transform chest,Transform back,Transform head,
            string side,string resource)
        {
            root=body;
            this.chest=chest;
            this.back=back;
            this.head=head;
            arm=new SocketArm(bones,side);
            handSide=Sign(Vector3.Dot(root.right,arm.palm.position-root.position));
            prop=new GameObject(resource+" • carry").transform;
            prop.SetParent(root,false);
            var mesh=Object.Instantiate(Resources.Load<GameObject>(resource),prop,false).transform;
            var origin=mesh.Find("Origin").position;
            var up=mesh.Find("Tip").position-origin;
            var front=mesh.Find("Face").position-origin;
            mesh.rotation=prop.rotation*Quaternion.Inverse(Quaternion.LookRotation(front,up))*mesh.rotation;
            mesh.localScale/=up.magnitude;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            foreach(var r in mesh.GetComponentsInChildren<MeshRenderer>())
            {
                var c=r.name.StartsWith("Ice")?new Color(.56f,.89f,1):
                    r.name.StartsWith("Wine")?new Color(.53f,.028f,.064f):
                    r.name.StartsWith("Ink")?new Color(.14f,.066f,.042f):new Color(1,.63f,.11f);
                var mat=new Material(shader){color=c};
                mat.SetFloat("_Metallic",.38f);
                mat.SetFloat("_Smoothness",.72f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",c.linear*.33f);
                r.sharedMaterial=mat;
                palette.Add(mat);
            }
            trail=CombatArt.Paint(Motif.Silk);
            for(int i=0;i<ribbons.Length;i++)
            {
                var r=ribbons[i]=new GameObject("Swing • arc").AddComponent<LineRenderer>();
                r.transform.SetParent(root,false);
                r.positionCount=36;
                r.useWorldSpace=true;
                r.sharedMaterial=trail;
                r.enabled=false;
            }
        }
        public void Reset()
        {
            sequence=0;
            previous=-1;
            linger=grip=follow=0;
            hand=Vector3.zero;
            tip=Vector3.up;
        }

        public void Sample(float dt,int serial,float phase,bool active,bool blocked,bool hidden,bool lit,float reach)
        {
            if(serial!=sequence)
            {
                sequence=serial;
                int next=random.Next(previous<0?4:3);
                if(previous>=0 && next>=previous) next++;
                previous=next;
                float tilt=next*PI*.5f+((float)random.NextDouble()-.5f)*.58f;
                axis=new Vector2(Cos(tilt),Sin(tilt));
                from=grip>.1f?hand:root.InverseTransformPoint(arm.palm.position);
                linger=.4f;
            }
            if(!active) linger=Max(0,linger-dt);
            if(blocked) linger=0;
            bool playing=active && !blocked;
            grip=MoveTowards(grip,linger>0?1:0,dt*(blocked?23:playing?17:6));
            var plane=new Vector3(axis.x,axis.y,0);
            float sweep=SmoothStep(0,1,InverseLerp(.14f,.8f,phase));
            float accent=Sin(sweep*PI);
            var center=new Vector3(.29f*handSide,1.30f,.68f);
            if(playing)
            {
                float lead=SmoothStep(0,1,phase/.23f);
                var target=center+plane*(sweep-.5f)*1.26f+Vector3.forward*(.38f*accent);
                hand=Vector3.Lerp(from,target,lead);
            }
            else hand=Vector3.Lerp(hand,center+new Vector3(.28f*handSide,-.25f,-.31f),1-Exp(-12*dt));
            var aim=(Vector3.forward*(.61f+accent)+plane*(sweep*2-1)+.18f*Vector3.up).normalized;
            tip=Vector3.Slerp(tip,playing?aim:new Vector3(.6f*handSide,.7f,.32f).normalized,1-Exp(-34*dt));
            follow=Lerp(follow,playing?(sweep-.5f)*axis.x:0,1-Exp(-26*dt));
            chest.rotation=Quaternion.AngleAxis(44*follow,root.up)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(12*follow,root.up)*head.rotation;
            arm.Reach(root.TransformPoint(hand),root.right*handSide-root.up,
                root.forward+root.up*.24f,grip);
            var along=(chest.position-back.position).normalized;
            var dorsal=Vector3.Cross(root.right,along).normalized;
            if(Vector3.Dot(dorsal,Vector3.up-root.forward)<0) dorsal=-dorsal;
            var rest=back.position+dorsal*.51f+root.right*handSide*.27f+along*.085f;
            var stowed=Quaternion.LookRotation(dorsal,along-root.right*handSide*.78f);
            var drawn=Quaternion.LookRotation(root.rotation*Vector3.Cross(tip,Vector3.right).normalized,root.rotation*tip);
            float g=SmoothStep(0,1,grip);
            var path=Vector3.Lerp(rest,arm.palm.position,g)+root.right*(handSide*.48f*Sin(PI*g));
            prop.SetPositionAndRotation(path,Quaternion.Slerp(stowed,drawn,g));
            prop.gameObject.SetActive(!hidden);
            for(int i=0;i<ribbons.Length;i++)
            {
                var r=ribbons[i];
                r.enabled=playing && phase>.14f;
                if(!r.enabled) continue;
                float f=Clamp01((phase-.14f)/.86f);
                float edge=SmoothStep(0,1,Clamp01(f*1.42f));
                float tail=SmoothStep(0,1,InverseLerp(.3f,1,f));
                r.widthMultiplier=(i==0?.48f:i==1?.12f:.07f)*Sin(PI*f);
                r.startColor=i==0?(lit?new Color(1,.13f,.025f):new Color(.16f,.71f,1)):new Color(1,.43f,.13f);
                r.endColor=i==0?Color.white:new Color(1,.85f,.22f);
                for(int j=0;j<36;j++)
                {
                    float a=Lerp(tail,edge,j/35f)*2.7f-1.35f;
                    var local=new Vector3(0,1.25f,0)+plane*Sin(a)*(1.85f+i*.16f)
                        +Vector3.forward*(.44f+Cos(a)*(reach-i*.19f))+
                        new Vector3(-axis.y,axis.x,0)*(.21f*Cos(2*a)+i*.092f);
                    r.SetPosition(j,root.TransformPoint(local));
                }
            }
        }
        public void Dispose()
        {
            foreach(var r in ribbons) if(r) Object.Destroy(r.gameObject);
            if(prop) Object.Destroy(prop.gameObject);
            foreach(var m in palette) Object.Destroy(m);
            Object.Destroy(trail);
        }
    }
}
