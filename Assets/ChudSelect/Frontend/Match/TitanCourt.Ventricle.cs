using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    sealed partial class TitanCourt
    {
        // The skinned claw itself grows red enamel. Only the relay is
        // instantiated from the two-mesh Ventricle export.
        Mesh relayMesh;
        Material organPaint;
        MeshRenderer relay;
        readonly MaterialPropertyBlock viscera=new MaterialPropertyBlock();

        static Mesh Anatomy(BinaryReader reader,string name)
        {
            int count=reader.ReadInt32(),length=reader.ReadInt32();
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var tags=new Vector2[count];
            var centers=new List<Vector3>(count);
            var faces=new int[length];
            Vector3 Read()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            for(int i=0;i<count;i++)
            {
                vertices[i]=Read();normals[i]=Read();
                tags[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                centers.Add(Read());
            }
            for(int i=0;i<length;i++)faces[i]=reader.ReadUInt16();
            var mesh=new Mesh{name=name,vertices=vertices,normals=normals,uv=tags,triangles=faces};
            mesh.SetUVs(1,centers);
            mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*(count>10000?46:16));
            mesh.UploadMeshData(true);
            return mesh;
        }

        void BuildBiomech()
        {
            using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Titan/Ventricle").bytes)))
            {
                if(reader.ReadUInt32()!=0x314e4556)throw new InvalidDataException("Unknown ventricle rig");
                int vertices=reader.ReadInt32(),indices=reader.ReadInt32();
                reader.BaseStream.Seek(vertices*44L+indices*2L,SeekOrigin.Current);
                relayMesh=Anatomy(reader,"Chuddle voltaic sac");
            }
            organPaint=new Material(Resources.Load<Shader>("Titan/Hemolymph"));
            organPaint.SetTexture("_Fibre",Resources.Load<Texture2D>("Titan/SystolePaint"));
            var obj=new GameObject("Blue relay");
            obj.transform.SetParent(claw,false);
            obj.AddComponent<MeshFilter>().sharedMesh=relayMesh;
            relay=obj.AddComponent<MeshRenderer>();
            relay.sharedMaterial=organPaint;
            relay.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Biomech(float beat,float mutation,float grow)
        {
            if(!b.SecondClaw && !relay)return;
            if(!relay)BuildBiomech();
            float age=b.FinaleAge;
            float drain=Clamp01(age/SharedBattle.DrainTicks);
            relay.enabled=b.SecondClaw && (b.BlueCellsVisible || age>=0) && drain<1;
            if(!relay.enabled)return;
            int cell=b.ActiveCell;
            var offset=new Vector3(b.BlueCellX(cell)-b.AimX,b.TineTop(1.5f)-b.AimY+.57f,b.BlueCellZ(cell)-b.AimZ);
            relay.transform.localPosition=new Vector3(29.98f,.14f,0)+Quaternion.Inverse(Quaternion.Euler(0,b.Side>0?180:0,-9))*offset;
            relay.transform.localRotation=Quaternion.Euler(0,0,cell==0?27:-9);
            relay.transform.localScale=Vector3.one*(1-Ease(SharedBattle.DrainTicks-28,SharedBattle.DrainTicks,age));
            viscera.SetVector("_Cycle",new Vector4(mutation,beat,b.HuntTick/60f,0));
            viscera.SetVector("_Fluid",new Vector4(b.CellHealth(cell),drain,0,grow));
            relay.SetPropertyBlock(viscera);
        }

        void DisposeBiomech()
        {
            if(relayMesh)Object.Destroy(relayMesh);
            if(organPaint)Object.Destroy(organPaint);
        }
    }
}
