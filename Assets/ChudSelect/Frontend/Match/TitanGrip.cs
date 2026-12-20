using UnityEngine;

namespace ChudSelect.Frontend
{
    // Sample after FinishGuard so both the local shot and remote observers
    // follow the final animated hands. Never move the simulation root.
    internal static class TitanGrip
    {
        static bool CanDraw(BattleActor actor) =>
            actor.Knife && actor.KnifeHand && actor.KnifeAcross!=0 && actor.Knife.gameObject.activeInHierarchy;

        public static bool Ward(BattleActor actor) =>
            !actor.MetalGuard && !CanDraw(actor) && !actor.TitanBrace.HasValue;

        public static Vector3 Point(BattleActor actor,float strain)
        {
            strain=Mathf.Clamp(strain,-1,1);
            if(actor.MetalGuard)return actor.GuardPoint(strain);
            if(!CanDraw(actor))return actor.TitanBrace ?? actor.GuardPoint(strain);

            // SwingMotion normalizes the Blender Origin/Tip span onto local +Y.
            // Present the blade across the raised paws with its edge up. The
            // next SwingMotion.Sample owns the ordinary carry pose again.
            var hand=actor.KnifeHand.position;
            var body=actor.Body;
            float side=actor.KnifeAcross;
            var axis=(body.right*side+Vector3.up*(.62f+.07f*strain)+body.forward*.22f).normalized;
            actor.Knife.SetPositionAndRotation(hand,Quaternion.LookRotation(body.forward,axis));
            return actor.Knife.TransformPoint(-side*.072f,.54f+.04f*strain,0);
        }
    }
}
