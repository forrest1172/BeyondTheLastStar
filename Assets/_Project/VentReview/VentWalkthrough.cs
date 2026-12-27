using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheLastStar.Simulation;

namespace BeyondTheLastStar.Vents
{
    public sealed class VentWalkthrough:MonoBehaviour
    {
        public VentNetwork net;
        public DuctAgent agent;
        public Camera view;
        public int entrance,destination,botStart;
        CrewMotor motor;
        float yaw,pitch;
        int near=-1;
        bool follow;
        VentNetwork.Travel path;
        Quaternion orientation;
        public VentNetwork.Travel Current => path;
        public void Begin(){
            net.Load();agent.Place(botStart);foreach(var cover in net.covers)cover.SetActive(true);
            motor=new CrewMotor{Position=net.Standing(entrance)};
            yaw=net.Graph.ports[entrance].side*90;pitch=18;
            path=null;follow=false;near=entrance;
        }
        void Start(){Begin();Cursor.lockState=CursorLockMode.Locked;}
        void OnDisable(){Cursor.lockState=CursorLockMode.None;}
        int Choice(int dir,int skip){
            int n=net.covers.Length,i=destination;
            do{i=(i+n+dir)%n;}while(i==skip);
            return i;
        }
        public void Enter(int start,int goal){
            if(!net.IsOpen(start)||start==goal)return;
            path=new VentNetwork.Travel(net,start,goal);near=-1;
            orientation=Quaternion.LookRotation(path.forward);
        }
        public void Leave(int p){
            motor=new CrewMotor{Position=net.Standing(p)};
            yaw=-net.Graph.ports[p].side*90;pitch=0;path=null;near=p;
        }
        void Update(){
            var key=Keyboard.current;var mouse=Mouse.current;if(key==null)return;
            if(key.escapeKey.wasPressedThisFrame)Cursor.lockState=CursorLockMode.None;
            if(mouse!=null&&mouse.leftButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;
            if(key.rKey.wasPressedThisFrame)Begin();
            if(key.nKey.wasPressedThisFrame&&!agent.busy){
                agent.Go(agent.current==destination?entrance:destination);follow=agent.busy;
            }
            if(key.tabKey.wasPressedThisFrame)follow=!follow;
            if(follow)return;
            if(path==null){
                if(mouse!=null&&Cursor.lockState==CursorLockMode.Locked){
                    var d=mouse.delta.ReadValue();yaw+=d.x*.11f;pitch=Mathf.Clamp(pitch-d.y*.11f,-83,83);}
                var move=new Vector2(key.dKey.ReadValue()-key.aKey.ReadValue(),key.wKey.ReadValue()-key.sKey.ReadValue());
                motor.Step(Vector2.ClampMagnitude(move,1),false,false,Quaternion.Euler(0,yaw,0),Physics.gravity,Mathf.Min(.04f,Time.deltaTime));
                near=net.Nearest(motor.Position,1.94f);
                if(key.rightArrowKey.wasPressedThisFrame||destination==near)destination=Choice(1,near);
                if(key.leftArrowKey.wasPressedThisFrame)destination=Choice(-1,near);
                if(near>=0){
                    if(key.fKey.wasPressedThisFrame&&(!agent.busy||(near!=agent.trip.start&&near!=agent.trip.end)))net.SetOpen(near,!net.IsOpen(near));
                    if(key.eKey.wasPressedThisFrame)Enter(near,destination);
                }
            }else{
                if(path.AtExitCover&&key.fKey.wasPressedThisFrame)net.SetOpen(path.end,true);
                if(key.eKey.wasPressedThisFrame&&(path.Arrived||path.AtStart)){
                    Leave(path.Arrived?path.end:path.start);return;
                }
                path.Advance((key.wKey.ReadValue()-key.sKey.ReadValue())*(key.leftShiftKey.isPressed?4:1.75f)*Time.deltaTime);
                var up=Mathf.Abs(path.forward.y)>.9f?(path.position.x<0?Vector3.left:Vector3.right):Vector3.up;
                orientation=Quaternion.Slerp(orientation,Quaternion.LookRotation(path.forward,up),Time.deltaTime*10);
            }
        }
        void LateUpdate(){
            if(follow){
                if(agent.busy){
                    var t=agent.trip;var up=Mathf.Abs(t.forward.y)>.8f?Vector3.forward:Vector3.up;
                    var v=t.position-t.forward*1.46f+up*.29f;
                    if(Physics.Linecast(t.position,v,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))v=hit.point+hit.normal*.1f;
                    view.transform.SetPositionAndRotation(v,Quaternion.LookRotation(t.position-v,up));
                }else{
                    var p=net.Standing(agent.current);var eye=p+net.Inboard(agent.current)*1.55f+Vector3.up*.47f;
                    view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(p-eye));
                }
            }else if(path!=null)view.transform.SetPositionAndRotation(path.position,orientation);
            else view.transform.SetPositionAndRotation(motor.Position+Vector3.up*.54f,Quaternion.Euler(pitch,yaw,0));
        }
        void OnGUI(){
            if(net.Graph==null)return;
            string title=follow?"NPC     /     "+net.Graph.ports[agent.busy?agent.trip.end:agent.current].label:
              path!=null?"IN DUCT     /     "+net.Graph.ports[path.end].label:
              (near<0?"ON FOOT":net.Graph.ports[near].label)+"     >     "+net.Graph.ports[destination].label;
            string keys=follow?"Tab   Return to player":path!=null?
              (path.Arrived?"E   Exit":path.AtExitCover&&!net.IsOpen(path.end)?"F   Release exit cover": "W   Advance     S   Reverse     Shift   Fast"+(path.AtStart?"     E   Exit":"")):
              "WASD   Walk     Arrows   Destination     N   Send NPC     Tab   Watch NPC"+(near<0?"":net.IsOpen(near)?"     E   Enter     F   Refit":"     F   Remove cover");
            GUI.Box(new Rect(12,12,Mathf.Min(850,Screen.width-24),59),"");
            GUI.Label(new Rect(25,18,850,23),title);
            GUI.Label(new Rect(25,41,850,25),keys);
        }
    }
}

