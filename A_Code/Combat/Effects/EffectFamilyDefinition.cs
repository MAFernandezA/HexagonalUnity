using UnityEngine;

namespace HexCombat {
    [CreateAssetMenu(menuName = "HexCombat/Familia de efecto", fileName = "Familia")]
    public class EffectFamilyDefinition : ScriptableObject {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public bool usesMitigation;
        public AttributeId mitigationAttribute;
    }
}
