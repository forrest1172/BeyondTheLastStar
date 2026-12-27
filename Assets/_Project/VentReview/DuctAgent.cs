using UnityEngine;
using System.Linq;
using System.Collections.Generic;
namespace BeyondTheLastStar.Vents
{
    public sealed class DuctAgent:MonoBehaviour
    {
        public VentNetwork network;
        public int current;
        public float speed=2.2f;
        public VentNetwork.Travel trip;
        public bool busy=>trip!=null;
        Dictionary<string,Transform> bones;
        Animator animator;
        float phase;
        void Awake(){
            animator=GetComponent<Animator>();
            bones=GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        }
        public void Place(int port){
            current=port;trip=null;transform.position=network.Standing(port)-Vector3.up*1.02f;
            transform.rotation=Quaternion.LookRotation(network.Inboard(port));
            if(animator){animator.enabled=true;animator.Rebind();}
        }
        public void Go(int port){
            if(busy||port==current)return;
            network.SetOpen(current,true);
            trip=new VentNetwork.Travel(network,current,port);
            if(animator)animator.enabled=false;
        }
        void Aim(string from,string to,Vector3 dir){
            var t=bones[from];t.rotation=Quaternion.FromToRotation(bones[to].position-t.position,dir)*t.rotation;
        }
        public void Tick(float dt){
            if(!busy)return;
            if(trip.AtExitCover)network.SetOpen(trip.end,true);
            trip.Advance(dt*speed);
            if(trip.Arrived){Place(trip.end);return;}
            Vector3 f=trip.forward;
            bool ladder=Mathf.Abs(f.y)>.8f;
            var along=ladder?Vector3.up:f;
            var face=ladder?(trip.position.x>0?Vector3.right:Vector3.left):Vector3.down;
            transform.position=trip.position;var hips=bones["Hips"];
            hips.rotation=Quaternion.LookRotation(face,along);
            hips.position=trip.position-along*.1f+(ladder?Vector3.zero:Vector3.down*.04f);
            phase+=dt*speed*6;
            foreach(var side in new[]{".L",".R"}){
                float w=Mathf.Sin(phase)*(side==".L"?1:-1);
                Aim("Thigh"+side,"Shin"+side,face*(.72f+.23f*w)-along*(.45f-.32f*w));
                Aim("Shin"+side,"Foot"+side,-along-face*.23f);
                Aim("UpperArm"+side,"Forearm"+side,face*.86f-along*(.28f+.52f*w));
                Aim("Forearm"+side,"Hand"+side,face*.7f+along*(.65f-.28f*w));
            }
            bones["Head"].rotation=Quaternion.LookRotation(Vector3.Lerp(face,along,ladder?.04f:.37f),along);

        }
        void LateUpdate()=>Tick(Time.deltaTime);
    }
}

