using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    [Serializable]
    public class AbilityCatalogFile {
        public int schemaVersion;
        public string source;
        public ClassDefinition[] classes;
        public StateDesignDefinition[] states;
    }

    [Serializable]
    public class StateDesignDefinition {
        public string id;
        public string displayName;
        public string polarity;
        public bool offensive;
        public string description;
        public string reapplication;
        public string activation;
        public string designState;
    }

    [Serializable]
    public class AbilityEffectDefinition {
        public string id;
        public int order;
        public string kind;
        public string effectType;
        public string stateId;
        public string attribute;
        public bool hasBonus;
        public float bonus;
        public int duration;
        public string target;
        public string targetLabel;
        public string center;
        public int radius = -1;
        public string trigger;
        public string activation;
        public string condition;
        public string conditionText;
        public bool breakOnDamage;
        public string[] relatedIds;
        public string parameter;
        public string parameterLabel;
        public string operation;
        public bool hasValue;
        public float value;
        public string valueText;
        public string unit;
        public string designState;
        public string detail;
        public MinionDefinition minion;

        public bool AppliesTo(string abilityId) {
            if (relatedIds == null || relatedIds.Length == 0)
                return true;
            return Array.IndexOf(relatedIds, abilityId) >= 0;
        }
    }

    [Serializable]
    public class MinionDefinition {
        public string name;
        public Role role;
        public int health;
        public bool controlArea;
        public int[] attributes;
        public int[] resistances;
        public string[] abilityIds;
    }

    [Serializable]
    public class ClassDefinition {
        public string id;
        public string name;
        public string flavorName;
        public string role;
        public string parentId;
        public bool controlArea;
        public int specializationPicks;
        public string source;
        public AbilityDefinition[] abilities;
    }

    [Serializable]
    public class AbilityDefinition {
        public string id;
        public int level;
        public string name;
        public string description;
        public string effectType;
        public string family;
        public string attribute;
        public bool hasBonus;
        public float attributeBonus;
        public int actionCost;
        public string modality;
        public string cooldownUnit;
        public string durationLabel;
        public string targetLabel;
        public string activation;
        public string trigger;
        public string requiredState;
        public string restriction;
        public string conditionText;
        public string additionalCost;
        public string[] relatedIds;
        public string displacement;
        public string designState;
        public AbilityEffectDefinition[] effects;
        public int cooldown;
        public string replaces;
        public string target;
        public int range;
        [NonSerialized] public EffectTypeDefinition Effect;
        public int usesPerCombat;
        public int usesPerTurn;
        public int usesPerRound;
        public int trapTriggerRange;

        public bool IsDefined {
            get { return designState == "Definida"; }
        }

        public EffectFamilyDefinition FamilyDefinition {
            get { return Effect != null ? Effect.ResolvedFamily : EffectLibrary.FindFamily(family); }
        }

        public string FamilyId {
            get {
                EffectFamilyDefinition resolved = FamilyDefinition;
                return resolved != null ? resolved.id : family;
            }
        }

        public bool BlockedBySilence {
            get { return Effect != null && Effect.IsBlockedBySilence; }
        }

        public bool passive => modality == "passive";
    }

    public class AbilityCatalog {
        public readonly string Source;
        readonly Dictionary<string, ClassDefinition> byId = new Dictionary<string, ClassDefinition>();
        readonly Dictionary<string, AbilityDefinition> abilitiesById = new Dictionary<string, AbilityDefinition>();

        AbilityCatalog(AbilityCatalogFile file) {
            Source = file.source;
            if (file.classes == null)
                return;
            for (int i = 0; i < file.classes.Length; i++) {
                ClassDefinition entry = file.classes[i];
                if (entry != null && !string.IsNullOrEmpty(entry.id)) {
                    byId[entry.id] = entry;
                    if (entry.abilities != null)
                        foreach (AbilityDefinition ability in entry.abilities)
                            if (ability != null)
                                abilitiesById[ability.id] = ability;
                }
            }
        }

        public static AbilityCatalog Load() {
            TextAsset asset = Resources.Load<TextAsset>("ability_catalog");
            if (asset == null) {
                Debug.LogError("No está ability_catalog en Resources.");
                return new AbilityCatalog(new AbilityCatalogFile());
            }

            AbilityCatalogFile file = JsonUtility.FromJson<AbilityCatalogFile>(asset.text);
            if (file == null || file.schemaVersion != 2) {
                Debug.LogError("El catálogo requiere el esquema V2.");
                return new AbilityCatalog(new AbilityCatalogFile());
            }
            EffectLibrary.Bind(file);
            Prepare(file);
            return new AbilityCatalog(file);
        }

        public ClassDefinition Find(string id) {
            if (string.IsNullOrEmpty(id))
                return null;
            byId.TryGetValue(id, out ClassDefinition entry);
            return entry;
        }

        public AbilityDefinition FindAbility(string id) {
            if (string.IsNullOrEmpty(id))
                return null;
            abilitiesById.TryGetValue(id, out AbilityDefinition ability);
            return ability;
        }

        public string RootId(string classId) {
            ClassDefinition node = Find(classId);
            while (node != null && !string.IsNullOrEmpty(node.parentId))
                node = Find(node.parentId);
            return node != null ? node.id : classId;
        }

        public Role RoleOf(string classId) {
            ClassDefinition entry = Find(classId);
            if (entry == null)
                return Role.Mdps;
            switch (entry.role) {
                case "Tank": return Role.Tank;
                case "Rdps": return Role.Rdps;
                case "Healer": return Role.Healer;
                case "Bard": return Role.Bard;
                default: return Role.Mdps;
            }
        }

        public bool HasControlArea(string classId) {
            Role role = RoleOf(classId);
            ClassDefinition node = Find(classId);
            return role == Role.Tank || (role == Role.Mdps && node != null && node.controlArea);
        }

        public int CombatLevelOf(string classId) {
            int level = 5;
            ClassDefinition node = Find(classId);
            while (node != null) {
                if (node.abilities != null) {
                    for (int i = 0; i < node.abilities.Length; i++) {
                        if (node.abilities[i] != null && node.abilities[i].level > level)
                            level = node.abilities[i].level;
                    }
                }

                node = string.IsNullOrEmpty(node.parentId) ? null : Find(node.parentId);
            }

            return level;
        }

        public List<string> PlayableClassIds() {
            var ids = new List<string>();
            for (int i = 0; i < MatchSetup.PlayableClasses.Length; i++) {
                if (Find(MatchSetup.PlayableClasses[i]) != null)
                    ids.Add(MatchSetup.PlayableClasses[i]);
            }

            foreach (ClassDefinition entry in byId.Values) {
                if (entry != null && string.IsNullOrEmpty(entry.parentId) && !ids.Contains(entry.id))
                    ids.Add(entry.id);
            }
            int added = 1;
            while (added > 0) {
                added = 0;
                foreach (ClassDefinition entry in byId.Values) {
                    if (entry == null || string.IsNullOrEmpty(entry.parentId) || ids.Contains(entry.id))
                        continue;
                    if (!ids.Contains(entry.parentId))
                        continue;
                    if (entry.abilities == null || entry.abilities.Length == 0)
                        continue;
                    ids.Add(entry.id);
                    added += 1;
                }
            }

            return ids;
        }

        public List<ClassDefinition> Roots() {
            var roots = new List<ClassDefinition>();
            List<string> playable = PlayableClassIds();
            for (int i = 0; i < playable.Count; i++) {
                ClassDefinition entry = Find(playable[i]);
                if (entry != null && string.IsNullOrEmpty(entry.parentId))
                    roots.Add(entry);
            }

            return roots;
        }

        public List<ClassDefinition> Children(string parentId) {
            var children = new List<ClassDefinition>();
            if (string.IsNullOrEmpty(parentId))
                return children;

            foreach (ClassDefinition entry in byId.Values) {
                if (entry != null && entry.parentId == parentId)
                    children.Add(entry);
            }

            children.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
            return children;
        }

        public bool CanSelect(string classId) {
            return PlayableClassIds().Contains(classId);
        }

        public int Tier(string classId) {
            int tier = 0;
            ClassDefinition node = Find(classId);
            while (node != null && !string.IsNullOrEmpty(node.parentId)) {
                tier += 1;
                node = Find(node.parentId);
            }

            return tier;
        }

        // La clase base cubre los niveles 1 a 5, la especialización 6 a 10 y la subespecialización 11 a 15.
        // Cada nivel aporta una habilidad. Una mejora reemplaza a la anterior y no suma otra.
        public List<AbilityDefinition> KnownAbilities(string classId, int level) {
            var chain = new List<ClassDefinition>();
            ClassDefinition node = Find(classId);
            while (node != null) {
                chain.Add(node);
                node = string.IsNullOrEmpty(node.parentId) ? null : Find(node.parentId);
            }

            chain.Reverse();
            var known = new List<AbilityDefinition>();
            for (int i = 0; i < chain.Count; i++) {
                AbilityDefinition[] abilities = chain[i].abilities;
                if (abilities == null)
                    continue;
                for (int a = 0; a < abilities.Length; a++) {
                    AbilityDefinition ability = abilities[a];
                    if (ability == null || ability.level > level)
                        continue;
                    known.Add(ability);
                }
            }

            var replaced = new HashSet<string>();
            for (int i = 0; i < known.Count; i++) {
                if (!string.IsNullOrEmpty(known[i].replaces))
                    replaced.Add(known[i].replaces);
            }

            known.RemoveAll(ability => replaced.Contains(ability.id));
            known.Sort((a, b) => a.level.CompareTo(b.level));
            return known;
        }

        static void Prepare(AbilityCatalogFile file) {
            if (file == null || file.classes == null)
                return;

            for (int i = 0; i < file.classes.Length; i++) {
                ClassDefinition entry = file.classes[i];
                if (entry == null || entry.abilities == null)
                    continue;
                for (int a = 0; a < entry.abilities.Length; a++)
                    Prepare(entry.abilities[a]);
            }
        }

        static void Prepare(AbilityDefinition ability) {
            if (ability == null)
                return;
            if (ability.effects == null)
                ability.effects = Array.Empty<AbilityEffectDefinition>();
            Array.Sort(ability.effects, (a, b) => a.order.CompareTo(b.order));
        }
    }
}
