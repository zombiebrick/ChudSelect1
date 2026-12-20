using UnityEngine;

// Ground preview shared by cone abilities. Positions are in simulation XZ space.
namespace ChudSelect
{
    public sealed class CastSector
    {
        readonly LineRenderer edge;
        readonly Material material;
        const int Segments=48;
        public CastSector(Transform owner)
        {
            edge=new GameObject("Cast sector").AddComponent<LineRenderer>();
            edge.transform.SetParent(owner,false);
            edge.sharedMaterial=material=CombatArt.Paint(Motif.Border);
            edge.positionCount=Segments+2;
            edge.loop=true;
            edge.alignment=LineAlignment.TransformZ;
            edge.useWorldSpace=true;
            edge.enabled=false;
            edge.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Show(bool visible,Vector2 center,Vector2 forward,float radius,float cosine,bool friendly,bool windup,float ground=0)
        {
            edge.enabled=visible;
            if(!visible) return;
            edge.transform.rotation=Quaternion.Euler(90,0,0);
            material.color=friendly?(windup?new Color(.72f,1,.46f):new Color(.24f,.88f,.58f)):new Color(1,.18f,.12f);
            edge.widthMultiplier=windup?.095f:.031f;
            var origin=new Vector3(center.x,ground+.055f,center.y);
            float yaw=Mathf.Atan2(forward.x,forward.y);
            float half=Mathf.Acos(cosine);
            edge.SetPosition(0,origin);
            for(int j=0;j<=Segments;j++)
            {
                float a=yaw+half*(2f*j/Segments-1);
                edge.SetPosition(j+1,origin+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius);
            }
        }
        public void Dispose()
        {
            if(edge) Object.Destroy(edge.gameObject);
            Object.Destroy(material);
        }
    }
}
