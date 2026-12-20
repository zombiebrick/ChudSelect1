using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        const float Catch=.14f, BreakFree=.77f;
        BattleActor stagedAttack,stagedGuard;
        ClashImpact impact;
        GameObject wardFace;
        Material wardPaint;
        Vector3 worldEye;
        Quaternion worldLook;
        bool stageFrame,contactPlayed;
        public int BlockCues {get;private set;}

        static float Ramp(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));

        GameObject Panel(string label,Transform parent,string shader,out Material material)
        {
            var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name=label;
            panel.transform.SetParent(parent,false);
            var collider=panel.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            var surface=panel.GetComponent<MeshRenderer>();
            material=new Material(Resources.Load<Shader>(shader));
            surface.sharedMaterial=material;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows=false;
            surface.allowOcclusionWhenDynamic=false;
            return panel;
        }

        void RestoreStageFrame()
        {
            if(!stageFrame)return;
            stageFrame=false;
            if(lens)lens.transform.SetPositionAndRotation(worldEye,worldLook);
        }

        void EndStage()
        {
            RestoreStageFrame();
            previousGuardTime=2;
            if(wardFace)wardFace.SetActive(false);
            impact?.Reset();
            stagedGuard=stagedAttack=null;
            contactPlayed=false;
        }

        void OnDisable()=>EndStage();
        void ReleaseStage()
        {
            EndStage();
            impact?.Dispose();
            impact=null;
            if(wardFace)Destroy(wardFace);
            if(wardPaint)Destroy(wardPaint);
        }

        void ClashShot()
        {
            var me=battle.Me;
            BattleActor partner=null;
            if(me.ClashTicks>0 && battle.Winner<0)
                foreach(var a in actors)
                    if(a.Id==me.ClashPartner && a.State.ClashTicks>0 && a.State.ClashPartner==me.Id)partner=a;
            if(partner==null){EndStage();return;}
            var defender=me.Defending?own:partner;
            var attacker=me.Defending?partner:own;
            var span=Vector3.ProjectOnPlane(attacker.Position-defender.Position,Vector3.up);
            var axis=span.sqrMagnitude>.001f?span.normalized:defender.Body.forward;
            if(stagedAttack!=attacker || stagedGuard!=defender)
            {
                EndStage();
                if(!wardFace)
                {
                    wardFace=Panel("Clash ward",transform,"ClashWard",out wardPaint);
                    CombatArt.Bind(wardPaint);
                    impact=new ClashImpact(transform,0);
                }
                stagedAttack=attacker;
                stagedGuard=defender;
            }
            worldEye=lens.transform.position;
            worldLook=lens.transform.rotation;
            stageFrame=true;
            bool bite=attacker.Mouth!=null;
            bool heavy=!bite && attacker.State.Skill==1;
            float t=Clamp01(1-me.ClashTicks/(float)SharedBattle.ClashDuration);
            float press=Ramp(t,0,Catch);
            float release=Ramp(t,BreakFree,1);
            float weight=press*(1-release);
            float jolt=t<Catch?0:Exp(-27*(t-Catch))*Sin((t-Catch)*93);
            float strain=Sin(34*t)+.21f*Sin(107*t);
            var guard=defender.Body;
            var body=attacker.Body;
            guard.rotation=Quaternion.Slerp(guard.rotation,Quaternion.LookRotation(axis)
                *Quaternion.Euler(-3.5f-4*jolt+1.3f*strain,0,-2+strain),weight);
            body.rotation=Quaternion.Slerp(body.rotation,Quaternion.LookRotation(-axis),weight);
            var point=defender.GuardPoint(strain);
            wardFace.SetActive(!defender.MetalGuard);
            if(wardFace.activeSelf)
            {
                wardFace.transform.SetPositionAndRotation(point,Quaternion.LookRotation(axis)
                    *Quaternion.Euler(-4+4*jolt,0,0));
                wardFace.transform.localScale=Vector3.one*2.05f*Max(.001f,weight);
                wardPaint.SetFloat("_Beat",t);
            }

            // Only sample the end of the existing strike and its compressed bind.
            // Keep live animation underneath throughout and blend back on separation.
            float sample=t<Catch?Lerp(.336f,.4f,t/Catch):t<BreakFree?
                Lerp(.4f,.64f,InverseLerp(Catch,BreakFree,t)):Lerp(.64f,.84f,release);
            ClashMotion.Apply(body,bite,heavy,sample,weight);
            // Match the tooth socket or the striking face of the bell to the
            // live guard. Q loads the top of the guard, a sweep loads the front.
            var normal=(axis+Vector3.up*(bite?0:heavy?.56f:.12f)).normalized;
            var target=point+normal*(bite?.025f:.59f);
            if(!bite)ClashMotion.PitchTo(body,target,weight);
            var strike=bite?attacker.Mouth.position:ClashMotion.Bell(body);
            var correction=(target-strike)*weight;
            // Split the lateral step across both rigs. Only move the actor art,
            // never either simulated player, and unwind it before camera release.
            var brace=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(correction,Vector3.up)*.43f,.85f);
            body.position+=correction-brace;
            guard.position-=brace;
            point-=brace;
            if(wardFace.activeSelf)wardFace.transform.position=point;
            PanGuard(point,attacker,defender,t,FrontPrefs.Shake?jolt:0);
#if UNITY_EDITOR
            if(WorkshopInput!=null && t>=Catch && t<=BreakFree && !contactPlayed)
            {
                var contact=(bite?attacker.Mouth.position:ClashMotion.Bell(body))-normal*(bite?.025f:.59f);
                Debug.Log($"[GuardBind] {attacker.State.Champion} vs {defender.State.Champion} {heavy} gap={Vector3.Distance(contact,defender.GuardPoint(strain)):F4} delta={correction} height={point.y:F2}");
            }
#endif
            impact.Sample(t,point,axis,bite,heavy,defender.MetalGuard,lens.transform.position);
            if(!contactPlayed && t>=Catch){contactPlayed=true;BlockCues++;}
        }
    }
}
