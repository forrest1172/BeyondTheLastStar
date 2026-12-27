using UnityEngine;
namespace Kestrel.Crew {
    [DisallowMultipleComponent]
    public sealed class EvaOutfit : MonoBehaviour {
        [SerializeField] SkinnedMeshRenderer uniform;
        [SerializeField] SkinnedMeshRenderer suit;
        [SerializeField] bool equipped;
        public bool Equipped => equipped;
        public void Configure(SkinnedMeshRenderer a, SkinnedMeshRenderer b) {
            uniform=a; suit=b; SetEquipped(false);
        }
        void Awake() => SetEquipped(equipped);
        void OnValidate() => SetEquipped(equipped);
        [ContextMenu("Swap EVA outfit")]
        public void Toggle() => SetEquipped(!equipped);
        public void SetEquipped(bool value) {
            equipped=value;
            if (uniform) uniform.enabled=!value;
            if (suit) suit.enabled=value;
        }
    }
}
