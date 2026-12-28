using UnityEngine;
namespace BeyondTheLastStar.Crew
{
    public enum CrewStyle {Captain, Engineer, Medic, Security, Crewmate}
    public sealed class CrewUniform : MonoBehaviour
    {
        [System.Serializable] public class Skin {public Mesh mesh;public Transform[] bones;}
        public SkinnedMeshRenderer uniform;
        public Skin[] skins;
        [SerializeField] CrewStyle style;
        public CrewStyle Style => style;
        public void SetStyle(CrewStyle next){
            int i=(int)next;
            if(skins==null||i<0||i>=skins.Length||!uniform)return;
            style=next;
            uniform.sharedMesh=skins[i].mesh;
            uniform.bones=skins[i].bones;
            uniform.localBounds=new Bounds(new Vector3(0,0,1),new Vector3(2.6f,3.4f,2.7f));
        }
        void Awake()=>SetStyle(style);
        void OnValidate(){if(Application.isPlaying)SetStyle(style);}
    }
}
