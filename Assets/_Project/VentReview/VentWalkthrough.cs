using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheLastStar.Simulation;

namespace BeyondTheLastStar.Vents
{
    // Free analogue motion inside the union of duct volumes. No player path or goal.
    public sealed class VentWalkthrough : MonoBehaviour
    {
        public VentNetwork net;
        public DuctAgent agent, body;
        public Camera view;
        public int entrance, botStart;
        public bool Inside { get; private set; }
        public Vector3 Position => Inside ? crawl : motor.Position;
        CrewMotor motor;
        Vector3 crawl, travelDirection;
        float yaw, pitch, climb;
        bool follow, third;
        Bounds[] spaces;
        int[] portals;
        void Start()
        {
            Begin();
            Cursor.lockState=CursorLockMode.Locked;
        }
        void OnDisable() => Cursor.lockState=CursorLockMode.None;
        public void Begin()
        {
            net.Load();
            agent.Place(botStart);
            foreach(var cover in net.covers) cover.SetActive(true);
            Inside=follow=third=false;
            body.gameObject.SetActive(false);
            motor=new CrewMotor{Position=net.Standing(entrance)};
            yaw=net.Graph.ports[entrance].side*90;
            pitch=18;
            spaces=new Bounds[net.Graph.links.Length];
            portals=new int[spaces.Length];
            for(int i=0;i<spaces.Length;i++){
                var edge=net.Graph.links[i];
                var p=net.Graph.nodes[edge.a].p;
                var q=net.Graph.nodes[edge.b].p;
                portals[i]=System.Array.FindIndex(net.Graph.ports,r=>r.node==edge.a||r.node==edge.b);
                // Space remaining on either side of the crouched body.
                var pad=new Vector3(.17f,.13f,.17f);
                spaces[i]=new Bounds();
                spaces[i].SetMinMax(Vector3.Min(p,q)-pad,Vector3.Max(p,q)+pad);
            }
        }
        bool Fits(Vector3 world)
        {
            var p=net.transform.InverseTransformPoint(world);
            for(int i=0;i<spaces.Length;i++){
                if(!spaces[i].Contains(p))continue;
                int id=portals[i];
                if(id>=0 && Vector3.Dot(net.Socket(id)-world,net.Inboard(id)) < (net.IsOpen(id)?.23f:.51f)) continue;
                return true;
            }
            return false;
        }
        public bool Enter(int id)
        {
            if(Inside||!net.IsOpen(id)||net.Nearest(motor.Position,1.94f)!=id)return false;
            travelDirection=-net.Inboard(id);
            crawl=net.Socket(id)+travelDirection*.56f;
            yaw=net.Graph.ports[id].side*90;
            climb=pitch=0;
            Inside=true;
            body.gameObject.SetActive(true);
            body.Pose(crawl,travelDirection,0);
            return true;
        }
        public int Nearby()
        {
            if(!Inside)return net.Nearest(motor.Position,1.94f);
            int best=-1;float distance=1.02f;
            for(int i=0;i<net.covers.Length;i++){
                float d=(net.Socket(i)-crawl).magnitude;
                if(d<distance){distance=d;best=i;}
            }
            return best;
        }
        public bool Leave(int id)
        {
            if(!Inside||Nearby()!=id||!net.IsOpen(id))return false;
            var p=net.Standing(id);
            if(Physics.CheckCapsule(p-Vector3.up*.55f,p+Vector3.up*.55f,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            motor=new CrewMotor{Position=p};
            yaw=-net.Graph.ports[id].side*90;pitch=0;
            body.gameObject.SetActive(false);Inside=false;
            return true;
        }
        public void Crawl(Vector3 delta)
        {
            if(!Inside)return;
            // Help a player settle onto a nearby deck when steering off a ladder.
            // Never choose a branch on their behalf.
            if(Mathf.Abs(delta.y)<.0001f && delta.sqrMagnitude>0){
                var local=net.transform.InverseTransformPoint(crawl);
                for(int i=0;i<spaces.Length;i++){
                    var box=spaces[i];
                    if(box.size.y>1 || Mathf.Abs(local.y-box.center.y)>.35f)continue;
                    var aligned=new Vector3(local.x,box.center.y,local.z);
                    if(!box.Contains(aligned))continue;
                    local.y=Mathf.MoveTowards(local.y,aligned.y,delta.magnitude*1.7f);
                    crawl=net.transform.TransformPoint(local);
                    break;
                }
            }
            Vector3 before=crawl;
            int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.035f));
            delta/=count;
            for(int i=0;i<count;i++){
                // Separate axes let the capsule slide against either wall at corners.
                for(int j=0;j<3;j++){
                    if(Mathf.Abs(delta[j])<.000001f)continue;
                    Vector3 p=crawl;p[j]+=delta[j];
                    if(j==1){
                        // Vertical input only moves the character in a ladder well.
                        var local=net.transform.InverseTransformPoint(p);
                        bool shaft=false;
                        for(int m=0;m<spaces.Length;m++)
                            if(spaces[m].size.y>1&&spaces[m].Contains(local)){shaft=true;break;}
                        if(!shaft)continue;
                    }
                    if(Fits(p))crawl=p;
                }
            }
            Vector3 step=crawl-before;
            if(step.sqrMagnitude>.0000001f){
                bool vertical=Mathf.Abs(step.y)>new Vector2(step.x,step.z).magnitude;
                if(vertical)travelDirection=step.y>0?Vector3.up:Vector3.down;
                else {
                    var flat=new Vector3(step.x,0,step.z).normalized;
                    var look=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    travelDirection=Vector3.Dot(flat,look)<-.5f?-flat:flat;
                }
            }
            body.Pose(crawl,travelDirection,Vector3.Dot(step,travelDirection));
        }
        void Update()
        {
            var key=Keyboard.current;var mouse=Mouse.current;if(key==null)return;
            if(key.escapeKey.wasPressedThisFrame)Cursor.lockState=CursorLockMode.None;
            if(mouse!=null&&mouse.leftButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;
            if(key.rKey.wasPressedThisFrame)Begin();
            if(key.nKey.wasPressedThisFrame&&!agent.busy)agent.Go(agent.current==botStart?4:botStart);
            if(key.tabKey.wasPressedThisFrame)follow=!follow;
            if(follow)return;
            if(mouse!=null&&Cursor.lockState==CursorLockMode.Locked){
                var d=mouse.delta.ReadValue();yaw+=d.x*.11f;pitch=Mathf.Clamp(pitch-d.y*.11f,-89,89);
            }
            if(key.cKey.wasPressedThisFrame)third=!third;
            var move=Vector2.ClampMagnitude(new Vector2(key.dKey.ReadValue()-key.aKey.ReadValue(),key.wKey.ReadValue()-key.sKey.ReadValue()),1);
            var rot=Quaternion.Euler(0,yaw,0);
            float dt=Mathf.Min(.05f,Time.deltaTime);
            int id=Nearby();
            if(id>=0){
                if(key.fKey.wasPressedThisFrame&&(!agent.busy||(id!=agent.trip.start&&id!=agent.trip.end))){
                    if(!Inside||!net.IsOpen(id)||Vector3.Distance(crawl,net.Socket(id))>.58f)net.SetOpen(id,!net.IsOpen(id));
                }
                if(key.eKey.wasPressedThisFrame){
                    if(Inside)Leave(id);else Enter(id);
                    return;
                }
            }
            if(!Inside)motor.Step(move,false,false,rot,Physics.gravity,dt);
            else{
                climb=key.spaceKey.ReadValue()-Mathf.Max(key.leftCtrlKey.ReadValue(),key.rightCtrlKey.ReadValue());
                var dir=rot*new Vector3(move.x,climb,move.y);
                Crawl(Vector3.ClampMagnitude(dir,1)*dt*(key.leftShiftKey.isPressed?1.55f:.86f));
            }
        }
        void Chase(Vector3 p,Vector3 f){
            var up=Mathf.Abs(f.y)>.8f?Vector3.forward:Vector3.up;
            var v=p-f*1.58f+up*.31f;
            if(Physics.Linecast(p,v,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))v=hit.point+hit.normal*.095f;
            view.transform.SetPositionAndRotation(v,Quaternion.LookRotation(p-v,up));
        }
        void LateUpdate()
        {
            body.Visible(Inside&&(third||follow));
            if(follow){
                if(agent.busy)Chase(agent.trip.position,agent.trip.forward);
                else{
                    var p=net.Standing(agent.current);var eye=p+net.Inboard(agent.current)*1.55f+Vector3.up*.47f;
                    view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(p-eye));
                }
            }else if(Inside&&third)Chase(crawl,travelDirection);
            else view.transform.SetPositionAndRotation(Inside?crawl: motor.Position+Vector3.up*.54f,Quaternion.Euler(pitch,yaw,0));
        }
    }
}
