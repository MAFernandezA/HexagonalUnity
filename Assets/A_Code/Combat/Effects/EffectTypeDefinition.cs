using UnityEngine;

namespace HexCombat {
    [CreateAssetMenu(menuName = "HexCombat/Tipo de efecto", fileName = "Tipo")]
    public class EffectTypeDefinition : ScriptableObject {
        public string id;
        public string displayName;
        public string[] aliases;
        [TextArea] public string description;
        public EffectFamilyDefinition family;
        // Veneno se trata como Químico. Los derivados usan parent, no este campo.
        public EffectTypeDefinition countsAs;
        // Padre del tipo. Sangrado, Gélido y Fuego apuntan a Físico.
        public EffectTypeDefinition parent;
        // Segundo padre. Solo Químico lo usa, porque cuenta como Físico y como Mágico.
        public EffectTypeDefinition secondParent;
        public Color fillColor = Color.white;
        public Color borderColor = Color.gray;
        public bool passive;
        public bool blockedBySilence;
        public bool appliesBleed;
        public bool appliesPoison;

        // Tipo con el que se resuelve el daño. Veneno termina en Químico.
        public EffectTypeDefinition ResolvedType {
            get {
                EffectTypeDefinition current = this;
                int guard = 0;
                while (current.countsAs != null && guard < 4) {
                    current = current.countsAs;
                    guard += 1;
                }

                return current;
            }
        }

        public EffectFamilyDefinition ResolvedFamily {
            get {
                EffectTypeDefinition resolved = ResolvedType;
                if (resolved.family != null)
                    return resolved.family;
                if (countsAs != null && countsAs.family != null)
                    return countsAs.family;
                return family;
            }
        }

        public bool IsBlockedBySilence {
            get {
                if (blockedBySilence)
                    return true;
                return countsAs != null && countsAs.blockedBySilence;
            }
        }

        // La familia se hereda. Un derivado físico sigue siendo daño físico para RES.
        public bool BelongsToPhysical {
            get { return BelongsTo("fisico") || FamilyId == "physical"; }
        }

        public bool BelongsToMagical {
            get { return BelongsTo("magico") || FamilyId == "magical"; }
        }

        public string FamilyId {
            get {
                EffectFamilyDefinition resolved = ResolvedFamily;
                return resolved != null ? resolved.id : "";
            }
        }

        // La resistencia de tipo solo coincide con el tipo exacto, ya resuelto.
        // Sangrado no usa la resistencia de Físico, y Natural no usa la de Mágico.
        // Químico es la excepción y se resuelve en Combatant.ResistanceAgainst.
        public bool MatchesResistance(string resistanceTypeId) {
            if (string.IsNullOrEmpty(resistanceTypeId))
                return false;
            EffectTypeDefinition resolved = ResolvedType;
            return resolved.Matches(resistanceTypeId);
        }

        public bool BelongsTo(string typeId) {
            if (string.IsNullOrEmpty(typeId))
                return false;

            EffectTypeDefinition resolved = ResolvedType;
            if (resolved.Matches(typeId))
                return true;
            if (resolved.parent != null && resolved.parent.ResolvedType.Matches(typeId))
                return true;
            if (resolved.secondParent != null && resolved.secondParent.ResolvedType.Matches(typeId))
                return true;
            return false;
        }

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
