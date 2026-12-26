using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public static class EffectLibrary {
        static bool loaded;
        static readonly List<EffectFamilyDefinition> families = new List<EffectFamilyDefinition>();
        static readonly List<EffectTypeDefinition> types = new List<EffectTypeDefinition>();
        static readonly List<StatusEffectDefinition> statuses = new List<StatusEffectDefinition>();

        public static IReadOnlyList<EffectFamilyDefinition> Families {
            get {
                EnsureLoaded();
                return families;
            }
        }

        public static IReadOnlyList<EffectTypeDefinition> Types {
            get {
                EnsureLoaded();
                return types;
            }
        }

        public static IReadOnlyList<StatusEffectDefinition> Statuses {
            get {
                EnsureLoaded();
                return statuses;
            }
        }

        public static void EnsureLoaded() {
            if (loaded && types.Count > 0 && statuses.Count > 0)
                return;

            families.Clear();
            types.Clear();
            statuses.Clear();
            families.AddRange(Resources.LoadAll<EffectFamilyDefinition>("Effects"));
            types.AddRange(Resources.LoadAll<EffectTypeDefinition>("Effects"));
            statuses.AddRange(Resources.LoadAll<StatusEffectDefinition>("Effects"));
            loaded = types.Count > 0 && statuses.Count > 0;
            if (!loaded)
                Debug.LogError("No se encontraron los ScriptableObjects de efectos en Resources/Effects.");
        }

        public static EffectTypeDefinition FindType(string raw) {
            EnsureLoaded();
            for (int i = 0; i < types.Count; i++) {
                if (types[i] != null && types[i].Matches(raw))
                    return types[i];
            }

            return null;
        }

        public static StatusEffectDefinition FindStatus(string raw) {
            EnsureLoaded();
            for (int i = 0; i < statuses.Count; i++) {
                if (statuses[i] != null && statuses[i].Matches(raw))
                    return statuses[i];
            }

            return null;
        }

        public static void ColorsOf(string effectType, StatusEffectDefinition status, out Color fill, out Color border) {
            EffectTypeDefinition type = FindType(effectType);
            if (type != null) {
                EffectTypeDefinition resolved = type.ResolvedType;
                fill = resolved.fillColor;
                border = resolved.borderColor;
                return;
            }

            if (status != null && status.polarity == EffectPolarity.Positive) {
                fill = new Color(0.86f, 0.74f, 0.28f, 1f);
                border = new Color(0.68f, 0.56f, 0.16f, 1f);
                return;
            }

            fill = new Color(0.42f, 0.44f, 0.50f, 1f);
            border = new Color(0.28f, 0.30f, 0.36f, 1f);
        }

        public static EffectFamilyDefinition FindFamily(string raw) {
            EnsureLoaded();
            for (int i = 0; i < families.Count; i++) {
                if (families[i] != null && (families[i].id == raw || families[i].displayName == raw))
                    return families[i];
            }

            return null;
        }

        public static void Bind(AbilityDefinition ability) {
            if (ability == null)
                return;

            EnsureLoaded();
            ability.Effect = FindType(ability.effectType);
            EffectFamilyDefinition family = ability.Effect != null ? ability.Effect.ResolvedFamily : FindFamily(ability.family);
            if (family != null)
                ability.family = family.id;
        }

        public static void Bind(AbilityCatalogFile file) {
            if (file == null || file.classes == null)
                return;

            EnsureLoaded();
            if (file.states != null) {
                foreach (StateDesignDefinition design in file.states) {
                    if (design == null || string.IsNullOrEmpty(design.id) || FindStatus(design.id) != null)
                        continue;
                    // Definition data exists independently of a particular skill.
                    // Specific behavior is supplied by the ordered effect that applies it.
                    var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
                    definition.id = design.id;
                    definition.displayName = design.displayName;
                    definition.description = design.description;
                    definition.offensive = design.offensive;
                    definition.polarity = design.polarity == "Negativo" ? EffectPolarity.Negative
                        : design.polarity == "Positivo" ? EffectPolarity.Positive : EffectPolarity.Neutral;
                    statuses.Add(definition);
                }
            }
            for (int i = 0; i < file.classes.Length; i++) {
                ClassDefinition entry = file.classes[i];
                if (entry == null || entry.abilities == null)
                    continue;
                for (int a = 0; a < entry.abilities.Length; a++)
                    Bind(entry.abilities[a]);
            }
        }
    }
}
