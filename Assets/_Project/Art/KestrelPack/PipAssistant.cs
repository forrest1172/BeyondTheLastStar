using UnityEngine;
namespace BeyondTheLastStar.Crew
{
    public sealed class PipAssistant : MonoBehaviour
    {
        public Transform followTarget;
        public Transform hover, sensor, left, right;
        public float hoverHeight=1.13f, followSpeed=2.5f;
        public bool gripping;
        public Transform[] pincers;
        public void Grip(bool close)=>gripping=close;
        void Update()
        {
            float t=Time.time*1.57f;
            if(followTarget){
                Vector3 goal=followTarget.position-followTarget.forward*1.4f+followTarget.right*.83f;
                transform.position=Vector3.MoveTowards(transform.position,goal,followSpeed*Time.deltaTime);
                Vector3 look=Vector3.ProjectOnPlane(followTarget.position-transform.position,Vector3.up);
                if(look.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(look),120*Time.deltaTime);
            }
            hover.position=transform.position+transform.up*(hoverHeight+.056f*Mathf.Cos(t));
            hover.localRotation=Quaternion.Euler(2*Mathf.Sin(t),8*Mathf.Sin(t),2*Mathf.Cos(t));
            sensor.localRotation=Quaternion.Euler(6*Mathf.Sin(2*t),0,14*Mathf.Cos(t));
            left.localRotation=Quaternion.Euler(8*Mathf.Sin(t*2),0,0);
            right.localRotation=Quaternion.Euler(-8*Mathf.Sin(t*2),0,0);
            for(int i=0;i<pincers.Length;i++){
                var q=Quaternion.Euler(0,(i%2==0?1:-1)*(gripping?22:5+5*Mathf.Cos(t*3)),0);
                pincers[i].localRotation=Quaternion.RotateTowards(pincers[i].localRotation,q,Time.deltaTime*100);
            }
        }
    }
}
