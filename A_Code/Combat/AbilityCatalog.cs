using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    [Serializable]
    public class AbilityCatalogFile {
        public string source;
        public ClassDefinition[] classes;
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
        public float attributeBonus;
        public float modifier;
        public string modifierText;
        public float healAmp;
        public int duration;
        public int cooldown;
        public bool passive;
        public bool spendsMovement;
        public bool usableAnyTime;
        public string replaces;
        public string[] statuses;
        public string timing;
        public string target;
        public int range;
        public int baseDamage;
        public int baseHeal;
        [NonSerialized] public EffectTypeDefinition Effect;
        [NonSerialized] public int usesPerCombat;
        [NonSerialized] public int usesPerTurn;
        [NonSerialized] public int usesPerRound;
        [NonSerialized] public bool cleanses;
        [NonSerialized] public bool cleanseSkipOffensive;
        [NonSerialized] public bool untilSourceNextTurn;
        [NonSerialized] public bool indefinite;
        [NonSerialized] public bool cooldownStartsOnExpire;
        [NonSerialized] public bool grantsInspiration;
        [NonSerialized] public bool appliesBlessing;
        [NonSerialized] public bool placesTrap;
        [NonSerialized] public bool trapArea;
        [NonSerialized] public int trapTriggerRange;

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

        public bool HasStatus(string status) {
            if (statuses == null)
                return false;
            for (int i = 0; i < statuses.Length; i++) {
                if (statuses[i] == status)
                    return true;
            }

            return false;
        }
    }

    public class AbilityCatalog {
        public readonly string Source;
        readonly Dictionary<string, ClassDefinition> byId = new Dictionary<string, ClassDefinition>();

        AbilityCatalog(AbilityCatalogFile file) {
            Source = file.source;
            if (file.classes == null)
                return;
            for (int i = 0; i < file.classes.Length; i++) {
                ClassDefinition entry = file.classes[i];
                if (entry != null && !string.IsNullOrEmpty(entry.id))
                    byId[entry.id] = entry;
            }
        }

        public static AbilityCatalog Load() {
            TextAsset asset = Resources.Load<TextAsset>("ability_catalog");
            if (asset == null) {
                Debug.LogError("No está ability_catalog en Resources.");
                return new AbilityCatalog(new AbilityCatalogFile());
            }

            AbilityCatalogFile file = JsonUtility.FromJson<AbilityCatalogFile>(asset.text);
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
            // En Civilization VI las unidades melé ejercen zona de control en las casillas adyacentes.
            Role role = RoleOf(classId);
            if (role == Role.Tank || role == Role.Mdps)
                return true;

            ClassDefinition node = Find(classId);
            while (node != null) {
                if (node.controlArea)
                    return true;
                if (string.IsNullOrEmpty(node.parentId))
                    break;
                node = Find(node.parentId);
            }

            return false;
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
                string target = ReplacementTarget(known[i], known);
                if (!string.IsNullOrEmpty(target))
                    replaced.Add(NormalizeName(target));
            }

            known.RemoveAll(ability => replaced.Contains(NormalizeName(ability.name)));
            known.Sort((a, b) => a.level.CompareTo(b.level));
            return known;
        }

        static string ReplacementTarget(AbilityDefinition ability, List<AbilityDefinition> known) {
            string named = MatchAbilityName(ability.replaces, known);
            if (named != null)
                return named;

            named = MatchAbilityName(DescriptionReplacement(ability.description), known);
            if (named != null)
                return named;

            string numberedBase = NumberedBase(ability.name);
            if (numberedBase == null)
                return null;

            AbilityDefinition best = null;
            string baseName = NormalizeName(numberedBase);
            for (int i = 0; i < known.Count; i++) {
                AbilityDefinition candidate = known[i];
                if (candidate == ability || candidate.level >= ability.level)
                    continue;
                string candidateBase = NumberedBase(candidate.name) ?? candidate.name;
                if (NormalizeName(candidateBase) != baseName)
                    continue;
                if (best == null || candidate.level > best.level)
                    best = candidate;
            }

            return best != null ? best.name : null;
        }

        static string MatchAbilityName(string text, List<AbilityDefinition> known) {
            string wanted = NormalizeName(text);
            if (wanted.Length == 0)
                return null;

            for (int i = 0; i < known.Count; i++) {
                if (NormalizeName(known[i].name) == wanted)
                    return known[i].name;
            }

            return null;
        }

        static string DescriptionReplacement(string description) {
            if (string.IsNullOrEmpty(description))
                return null;

            string lower = description.ToLowerInvariant();
            int index = lower.IndexOf("reemplaza");
            if (index < 0)
                return null;

            string tail = description.Substring(index + "reemplaza".Length).Trim();
            int cut = tail.IndexOf('.');
            if (cut >= 0)
                tail = tail.Substring(0, cut);
            return tail.Trim();
        }

        static string NumberedBase(string name) {
            if (string.IsNullOrEmpty(name))
                return null;

            string trimmed = name.Trim();
            int split = trimmed.LastIndexOf(' ');
            if (split <= 0 || split == trimmed.Length - 1)
                return null;

            string suffix = trimmed.Substring(split + 1);
            for (int i = 0; i < suffix.Length; i++) {
                if (!char.IsDigit(suffix[i]))
                    return null;
            }

            return trimmed.Substring(0, split);
        }

        static string NormalizeName(string text) {
            if (string.IsNullOrEmpty(text))
                return "";

            string lower = text.Trim().ToLowerInvariant();
            return lower
                .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                .Replace("ü", "u");
        }

        // Completa usos, limpieza, duración y trampas a partir del texto ya cargado.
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

            string text = ((ability.name ?? "") + " " + (ability.description ?? "")).ToLowerInvariant();
            ability.placesTrap = ability.HasStatus("trap") && !ability.passive;
            ability.trapArea = text.Contains("alrededor");
            ability.trapTriggerRange = text.Contains("lejano") ? CombatRules.FarRange : CombatRules.CloseRange;
            ability.untilSourceNextTurn = text.Contains("hasta tu siguiente turno");
            ability.indefinite = !ability.untilSourceNextTurn && ability.duration <= 0 && text.Contains("mientras");
            ability.cooldownStartsOnExpire = ability.indefinite && ability.cooldown > 0;
            ability.cleanses = text.Contains("elimina") && text.Contains("efecto");
            ability.cleanseSkipOffensive = text.Contains("no ofensiv");
            ability.grantsInspiration = text.Contains("inspir");
            ability.appliesBlessing = text.Contains("bendici") && text.Contains("salv");
            ability.usesPerTurn = text.Contains("una vez por turno") ? 1 : 0;
            ability.usesPerRound = text.Contains("una vez por ciclo") ? 1 : 0;
            ability.usesPerCombat = text.Contains("solo se puede utilizar una vez") && ability.usesPerTurn == 0 && ability.usesPerRound == 0 ? 1 : 0;

            if (ability.HasStatus("trap") && !ability.passive) {
                ability.placesTrap = true;
                ability.target = "tile";
                if (ability.range <= 0)
                    ability.range = CombatRules.CloseRange;
            }

            if (ability.cleanses) {
                ability.target = "self";
                ability.baseDamage = 0;
                ability.baseHeal = 0;
                ability.range = 0;
                ability.spendsMovement = false;
            }
        }
    }
}
