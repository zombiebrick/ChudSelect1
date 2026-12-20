using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // A miniature isolated stage. Keep the same marker alignment as the hand-held packet.
    sealed class RatPackHud
    {
        const int Layer = 29;
        readonly Camera view, camera;
        readonly bool restoreLayer;
        readonly Transform stage, pack, lid;
        readonly Quaternion lidRest;
        readonly Transform[] filters = new Transform[20];
        readonly Material print, cork;
        readonly RenderTexture image;
        GUIStyle countStyle;
        readonly string[] counts = new string[21];
        float nextFrame, flight, opacity=1, danger, refill;
        int lastCount=20;

        public RatPackHud(Camera view)
        {
            this.view=view;
            restoreLayer=(view.cullingMask & (1<<Layer))!=0;
            view.cullingMask &= ~(1<<Layer);
            stage=new GameObject("Packet • inventory stage").transform;
            stage.position=new Vector3(0,-128,0);
            pack=new GameObject("Pack pivot").transform;
            pack.SetParent(stage,false);
            var asset=Object.Instantiate(Resources.Load<GameObject>("packet"),pack,false).transform;
            var origin=asset.Find("Origin");
            var up=asset.Find("Top").position-origin.position;
            var front=asset.Find("Front").position-origin.position;
            asset.rotation=Quaternion.Inverse(Quaternion.LookRotation(front,up))*asset.rotation;
            asset.localScale/=up.magnitude;
            asset.position+=pack.position-origin.position;
            lid=asset.Find("Lid");
            lidRest=lid.rotation;
            print=new Material(Resources.Load<Shader>("RatPack"));
            print.mainTexture=Resources.Load<Texture2D>("PackPhoto");
            cork=new Material(print);
            cork.SetFloat("_FilterTip",1);
            int count=0;
            foreach (var r in asset.GetComponentsInChildren<MeshRenderer>())
            {
                r.gameObject.layer=Layer;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
                bool filter=r.name.StartsWith("Cylinder");
                r.sharedMaterial=filter?cork:print;
                if (filter) filters[count++]=r.transform;
            }
            Arrange(filters,asset,pack,count);
            for(int i=0;i<counts.Length;i++) counts[i]=i.ToString();
            camera=new GameObject("Packet camera").AddComponent<Camera>();
            camera.transform.SetParent(stage,false);
            camera.transform.localPosition=Vector3.forward*2;
            camera.transform.rotation=Quaternion.Euler(0,180,0);
            camera.cullingMask=1<<Layer;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            camera.allowHDR=false;
            camera.allowMSAA=false;
            camera.useOcclusionCulling=false;
            camera.orthographic=true;
            camera.orthographicSize=.382f;
            camera.nearClipPlane=1;
            camera.farClipPlane=3;
            image=new RenderTexture(320,400,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=image;
        }

        // Both cameras show the same three staggered rows, including partial packs.
        public static void Arrange(Transform[] tips,Transform asset,Transform pivot,int count)
        {
            for(int i=count;i<tips.Length;i++) tips[i]=Object.Instantiate(tips[0],asset,false);
            for(int i=0;i<tips.Length;i++)
            {
                int row=i<7?0:i<13?1:2;
                int col=i-(row==0?0:row==1?7:13);
                tips[i].localScale*=.74f;
                tips[i].position=pivot.TransformPoint((col-(row==1?2.5f:3))*.046f,.153f,(1-row)*.042f);
            }
        }

        static float Ease(float t) => SmoothStep(0,1,t);

        public void Sample(RatNicotine n)
        {
            float t=Time.time;
            float result=Max(n.Exhale,n.Misfire);
            float elapsed=RatNicotine.LightDuration-n.Drag;
            flight=n.Drag>0?Ease(elapsed/.155f):Ease(result/.34f);
            opacity=n.Drag>0?(elapsed<.165f?1:0):1-Ease((result-.24f)/.1f);
            danger=n.Withdrawal?.68f+.32f*Pow(Max(0,Cos(t*2*PI)),6):0;
            if(n.Pack>lastCount) refill=t;
            lastCount=n.Pack;
            camera.enabled=opacity>.001f && (flight>0 || t>=nextFrame || !image.IsCreated());
            if(!camera.enabled) return;
            nextFrame=t+.032f;
            float f=Sin(PI*flight);
            float pulse=Sin(PI*Clamp01((t-refill)/.68f));
            float open=Max(n.Withdrawal?1:pulse,Ease((Sin(t*1.23f)+.27f)*1.55f))*(1-flight);
            pack.localRotation=Quaternion.Euler(8+18*open+3*Sin(t*1.63f),
                -17+9*Sin(t*1.09f)+36*f, -8+3*Sin(t*1.9f)+24*f+danger*2*Sin(t*41));
            if(n.Drag>0) pack.localRotation=Quaternion.Slerp(pack.localRotation,Quaternion.Euler(10,6,-3),flight);
            lid.rotation=pack.rotation*Quaternion.AngleAxis(-116*open,Vector3.right)*lidRest;
            for(int i=0;i<filters.Length;i++)
            {
                bool visible=i<n.Pack;
                if(filters[i].gameObject.activeSelf!=visible) filters[i].gameObject.SetActive(visible);
            }
        }

        public void Draw(RatNicotine n,Rect home,Rect portrait)
        {
            if(opacity<=.001f || !image.IsCreated()) return;
            var prev=GUI.color;
            float t=Time.time;
            float arc=Sin(PI*flight);
            Vector2 start=home.center+new Vector2(danger*2*Sin(t*49),4*Sin(t*2)-3*danger);
            Vector2 end=portrait.center+Vector2.down*portrait.height*.045f;
            var center=Vector2.Lerp(start,end,flight)+Vector2.down*(arc*Min(118,portrait.height*.34f));
            float h=Lerp(Min(home.height,home.width*1.25f)*1.14f,portrait.height*.91f,flight)*(1+.21f*arc);
            Rect body=new Rect(center.x-h*.4f,center.y-h*.5f,h*.8f,h);
            var shadow=body;
            shadow.position+=new Vector2(3,6);
            GUI.color=new Color(.05f,.016f,.01f,opacity*.44f);
            GUI.DrawTexture(shadow,image);
            GUI.color=new Color(1,1-.45f*danger,1-.57f*danger,opacity);
            GUI.DrawTexture(body,image);
            if(flight<.23f)
            {
                if(countStyle==null)
                {
                    countStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                        fontStyle=FontStyle.Bold, fontSize=18, padding=new RectOffset()};
                    countStyle.normal.textColor=new Color(1,.955f,.83f);
                }
                float a=1-flight/.23f;
                Rect tag=new Rect(home.xMax-44,home.yMax-40,40,40);
                RatHud.Stamp(5,tag.x,tag.y,40,40,n.Withdrawal?new Color(.49f,.056f,.047f,a):new Color(.07f,.06f,.05f,a));
                RatHud.Stamp(6,tag.x,tag.y,40,40,new Color(.92f,.68f,.33f,a));
                GUI.color=new Color(1,1,1,a);
                GUI.Label(tag,counts[n.Pack],countStyle);
            }
            GUI.color=prev;
        }

        public void Dispose()
        {
            if(restoreLayer && view) view.cullingMask|=1<<Layer;
            if(camera)
            {
                camera.enabled=false;
                camera.targetTexture=null;
            }
            image.Release();
            Object.Destroy(image);
            Object.Destroy(print);
            Object.Destroy(cork);
            if(stage) Object.Destroy(stage.gameObject);
        }
    }
}
