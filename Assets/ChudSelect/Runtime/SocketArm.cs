using UnityEngine;
namespace ChudSelect
{
    sealed class SocketArm
    {
        public readonly Transform palm;
        readonly Transform upper, shin, paw;

        public SocketArm(Transform[] bones, string side)
        {
            upper = System.Array.Find(bones,b => b.name == "Fore"+side);
            shin = System.Array.Find(bones,b => b.name == "Fore"+side+"Shin");
            paw = System.Array.Find(bones,b => b.name == "Fore"+side+"Paw");
            palm = System.Array.Find(bones,b => b.name == "SocketPalm"+side);
        }

        // Solve against the socket, keeping both segment lengths constant.
        public void Reach(Vector3 goal, Vector3 pole, Vector3 direction, float weight)
        {
            if (weight <= 0) return;
            var hand = palm.position - paw.position;
            var orientation = Quaternion.FromToRotation(hand, direction) * paw.rotation;
            var delta = goal - direction.normalized*hand.magnitude - upper.position;
            float a = Vector3.Distance(upper.position,shin.position);
            float b = Vector3.Distance(shin.position,paw.position);
            float reach = a + b - .006f;
            var axis = delta.normalized;
            upper.position += axis * (Mathf.Clamp(delta.magnitude-reach,0,.17f)*weight);
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.001f, reach);
            float x = (a*a - b*b + d*d) / (2*d);
            var elbow = axis*x + Vector3.ProjectOnPlane(pole,axis).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            var wrist = upper.position + axis*d;
            var start = upper.rotation;
            var mid = shin.localRotation;
            var end = paw.rotation;
            upper.rotation = Quaternion.FromToRotation(shin.position-upper.position,elbow)*start;
            shin.rotation = Quaternion.FromToRotation(paw.position-shin.position,wrist-shin.position)*shin.rotation;
            upper.rotation = Quaternion.Slerp(start,upper.rotation,weight);
            shin.localRotation = Quaternion.Slerp(mid,shin.localRotation,weight);
            paw.rotation = Quaternion.Slerp(end,orientation,weight);
        }
    }

}
