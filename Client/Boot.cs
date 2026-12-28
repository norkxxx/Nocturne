using UnityEngine;
namespace Nocturne
{
    public sealed partial class Tailor
    {
        void Boot(JointMap map,bool left,Quaternion pose)
        {
            var side=left?"l":"r";
            var ankle=map.Get(side+"foot");
            var toe=map.Get(side+"toe");
            var shin=map.Get(side+"calf");
            if (!ankle) { incomplete=true; return; }
            Vector3 up=shin?(shin.position-ankle.position).normalized:pose*Vector3.up;
            Quaternion frame=pose;
            float size=1;
            if (toe)
            {
                var span=toe.position-ankle.position;
                var right=Vector3.Cross(up,span).normalized;
                if (right.sqrMagnitude>.8f && span.magnitude>.04f)
                {
                    Vector3 forward=Quaternion.AngleAxis(-18,right)*span.normalized;
                    frame=Quaternion.LookRotation(forward,Vector3.Cross(forward,right));
                    size=Mathf.Clamp(span.magnitude/.155f,.9f,1.12f);
                }
            }
            var pos=ankle.position+frame*Vector3.up*(.045f*size);
            Add(Gallery.Add("boot",ankle,ankle.InverseTransformPoint(pos),Quaternion.Inverse(ankle.rotation)*frame,
                new Vector3(left?-size:size,size*.89f,size),map.Layer));
        }
    }
}
