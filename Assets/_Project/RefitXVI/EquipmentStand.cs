using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheLastStar.Crew;
namespace BeyondTheLastStar.Refit
{
    // Local inspection stand. No network messages or gameplay state changes.
    public sealed class EquipmentStand : MonoBehaviour
    {
        public CrewUniform crew;
        public GameObject[] props;
        public Light beam;
        public Animator machine;
        public Animator actor;
        int slot;
        InputAction next,fire,reload,light,spin,printAction;
        InputAction[] roles;
        InputAction Bind(string key) => new InputAction(binding:"<Keyboard>/"+key);
        void Awake()
        {
            next=Bind("q");fire=Bind("space");reload=Bind("r");
            light=Bind("f");spin=Bind("e");printAction=Bind("p");
            roles=new InputAction[5];
            for(int i=0;i<5;i++)roles[i]=Bind((i+1).ToString());
            foreach(var a in roles)a.Enable();
            foreach(var a in new[]{next,fire,reload,light,spin,printAction})a.Enable();
            Equip(0);
        }
        void Equip(int i)
        {
            slot=i;
            for(int j=0;j<props.Length;j++)props[j].SetActive(j==i);
            actor.Play(props[slot].name+"_Raise",0,0);
        }
        void Update()
        {
            for(int i=0;i<roles.Length;i++)if(roles[i].WasPressedThisFrame())crew.SetStyle((CrewStyle)i);
            if(next.WasPressedThisFrame())Equip((slot+1)%3);
            if(light.WasPressedThisFrame()){if(slot!=2){Equip(2);beam.enabled=true;}else beam.enabled=!beam.enabled;}
            if(slot<2&&fire.WasPressedThisFrame())actor.Play(props[slot].name+"_Fire",0,0);
            if(slot<2&&reload.WasPressedThisFrame())actor.Play(props[slot].name+"_Reload",0,0);
            if(spin.IsPressed())actor.transform.Rotate(0,70*Time.deltaTime,0);
            if(printAction.WasPressedThisFrame())machine.speed=machine.speed==0?1:0;
        }
        void OnDestroy()
        {
            if(roles==null)return;
            foreach(var a in roles)a.Dispose();
            foreach(var a in new[]{next,fire,reload,light,spin,printAction})a.Dispose();
        }
    }
}
