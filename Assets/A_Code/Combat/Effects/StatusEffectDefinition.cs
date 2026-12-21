using UnityEngine;

namespace HexCombat {
    public enum EffectPolarity {
        Negative,
        Positive,
        Neutral
    }

    [CreateAssetMenu(menuName = "HexCombat/Efecto de estado", fileName = "Estado")]
    public class StatusEffectDefinition : ScriptableObject {
        public string id;
        public string displayName;
        public string[] aliases;
        [TextArea] public string description;
        public EffectPolarity polarity;
        public bool offensive;
        public bool refreshOnReapply = true;
        public bool skipsTurn;
        public bool blocksSilencedAbilities;
        public bool closeRangeOnly;
        public bool blocksDamageAndHeal;
        public bool blocksStrengthAndDexterity;
        public bool forcesTargetToSource;
        public bool instantExecute;
        public bool improvesSavingThrows;
        public bool grantsInspiration;
        public bool absorbsDamage;
        public bool dodgesNextHit;
        public int damageReductionPercent;
        public int outgoingDamagePercent;
        // Porcentaje del daño recibido que vuelve a quien golpeó. Espinas y contragolpe lo usan.
        public int reflectDamagePercent;
        public bool periodicDamage;
        public bool periodicHeal;
        public bool consumedOnTrigger;

        public bool Matches(string raw) {
            if (string.IsNullOrEmpty(raw))
                return false;
            if (Same(id, raw) || Same(displayName, raw) || Same(name, raw))
                return true;
            if (aliases == null)
                return false;
            for (int i = 0; i < aliases.Length; i++) {
                if (Same(aliases[i], raw))
                    return true;
            }

            return false;
        }

        static bool Same(string left, string right) {
            return !string.IsNullOrEmpty(left)
                && string.Equals(left.Trim(), right.Trim(), System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
