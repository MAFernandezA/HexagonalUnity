using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public class Combatant : MonoBehaviour {
        public HexPiece Piece;
        public TeamId Team;
        public Role CombatRole;
        public string ClassId;
        public string DisplayName;
        public int Level = 1;
        public int Health;
        public int MaxHealth;
        public int InitiativeDie;
        public int InitiativeScore;
        public bool ExertsControl;
        public int ControlRadius = 1;
        public int BonusMovement;
        public bool IgnoresControl;
        public bool HasActed;
        public string SkipReason;
        public bool IsMinion;
        public Combatant Summoner;
        public Func<StatusInstance, int> ResolvePeriodic;
        public Action<Combatant, StatusInstance> StatusEnded;
        public readonly int[] Attributes = new int[6];
        // Resistencia específica de cada tipo de daño. El índice sigue CombatRules.ResistanceTypeIds.
        public readonly int[] Resistances = new int[CombatRules.ResistanceTypeIds.Length];
        public readonly MovementPoints Movement = new MovementPoints();
        public readonly StatusSet Statuses = new StatusSet();
        public readonly List<AbilityDefinition> Known = new List<AbilityDefinition>();
        readonly Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        readonly Dictionary<string, int> combatUses = new Dictionary<string, int>();
        readonly Dictionary<string, int> turnUses = new Dictionary<string, int>();
        readonly Dictionary<string, int> roundUses = new Dictionary<string, int>();
        readonly Dictionary<string, AbilityDefinition> delayedCooldowns = new Dictionary<string, AbilityDefinition>();
        public bool IsAlive {
            get { return Health > 0; }
        }

        public Vector3Int Cell {
            get { return Piece.Cell; }
        }

        public int Initiative {
            get { return InitiativeScore > 0 ? InitiativeScore : CombatRules.Initiative(CombatRole); }
        }

        public static Combatant Create(HexPiece piece, AbilityCatalog catalog, string classId, int level, TeamId team, int[] assignedStats) {
            return Create(piece, catalog, classId, level, team, assignedStats, null);
        }

        public static Combatant Create(HexPiece piece, AbilityCatalog catalog, string classId, int level, TeamId team, int[] assignedStats, int[] assignedResistances) {
            Combatant combatant = piece.gameObject.AddComponent<Combatant>();
            combatant.Piece = piece;
            combatant.ClassId = classId;
            combatant.Level = level;
            combatant.Team = team;
            ClassDefinition definition = catalog.Find(classId);
            combatant.CombatRole = catalog.RoleOf(classId);
            combatant.DisplayName = definition != null ? definition.name : classId;
            // Tanques y MDPS ejercen área de control, como las unidades melé de Civilization VI.
            combatant.ExertsControl = catalog.HasControlArea(classId);
            if (assignedStats != null && assignedStats.Length >= 5)
                CopyStats(combatant.Attributes, assignedStats);
            else
                CombatRules.AssignStandardAttributes(combatant.Attributes, combatant.CombatRole);
            combatant.Known.AddRange(catalog.KnownAbilities(classId, level));
            combatant.CopyResistances(assignedResistances);
            combatant.ReadPassives();
            combatant.ApplyPlayerHealth();
            return combatant;
        }

        public int ResistanceOf(EffectTypeDefinition damageType) {
            if (damageType == null)
                return 0;
            EffectTypeDefinition resolved = damageType.ResolvedType;
            int index = CombatRules.ResistanceIndex(resolved.id);
            if (index < 0)
                return 0;
            return Resistances[index];
        }

        // Los demás tipos usan solo su resistencia. Químico también usa física y mágica juntas.
        public int ResistanceAgainst(EffectTypeDefinition damageType) {
            if (damageType == null)
                return 0;

            EffectTypeDefinition resolved = damageType.ResolvedType;
            if (resolved != null && resolved.Matches("quimico")) {
                return CombatMath.ChemicalResistance(
                    ResistanceById("quimico"),
                    ResistanceById("fisico"),
                    ResistanceById("magico"));
            }

            return ResistanceOf(damageType);
        }

        int ResistanceById(string typeId) {
            int index = CombatRules.ResistanceIndex(typeId);
            if (index < 0)
                return 0;
            return Resistances[index];
        }

        public void SetResistance(int index, int value) {
            if (index < 0 || index >= Resistances.Length)
                return;
            Resistances[index] = Mathf.Max(0, value);
        }

        void CopyResistances(int[] source) {
            for (int i = 0; i < Resistances.Length; i++)
                Resistances[i] = 0;
            if (source == null)
                return;
            int count = Mathf.Min(source.Length, Resistances.Length);
            for (int i = 0; i < count; i++)
                Resistances[i] = Mathf.Max(0, source[i]);
        }

        public void RollInitiative() {
            InitiativeScore = CombatMath.RollInitiative(CombatRole, out InitiativeDie);
        }

        public void ApplyPlayerHealth() {
            int resilience = Attributes[(int)AttributeId.RES];
            MaxHealth = CombatMath.PlayerHealth(Level, resilience, CombatRules.AverageDie, CombatRules.MaxDie);
            Health = MaxHealth;
            Attributes[(int)AttributeId.HP] = MaxHealth;
        }

        public void SetMaxHealth(int health) {
            MaxHealth = Mathf.Max(1, health);
            Health = MaxHealth;
            Attributes[(int)AttributeId.HP] = MaxHealth;
        }

        static void CopyStats(int[] destination, int[] source) {
            for (int i = 0; i < 5; i++)
                destination[i] = source[i];
        }

        void ReadPassives() {
            for (int i = 0; i < Known.Count; i++) {
                AbilityDefinition ability = Known[i];
                if (!ability.passive)
                    continue;
                string text = (ability.name + " " + ability.description).ToLowerInvariant();
                if (text.Contains("área de control") && text.Contains("2"))
                    ControlRadius = 2;
                if (text.Contains("ignoras zonas de control"))
                    IgnoresControl = true;
                if (text.Contains("punto de movimiento adicional"))
                    BonusMovement += 1;
            }
        }

        public int CooldownOf(AbilityDefinition ability) {
            cooldowns.TryGetValue(ability.id, out int remaining);
            return remaining;
        }

        public void StartCooldown(AbilityDefinition ability) {
            if (ability == null || ability.cooldown <= 0)
                return;
            if (ability.cooldownStartsOnExpire) {
                delayedCooldowns[ability.id] = ability;
                return;
            }

            cooldowns[ability.id] = ability.cooldown;
        }

        public void StartDelayedCooldown(string abilityId) {
            if (string.IsNullOrEmpty(abilityId) || !delayedCooldowns.TryGetValue(abilityId, out AbilityDefinition ability))
                return;
            delayedCooldowns.Remove(abilityId);
            if (ability.cooldown > 0)
                cooldowns[ability.id] = ability.cooldown;
        }

        public bool HasInspiration {
            get { return Statuses.Has("inspiracion") || Statuses.HasRule(status => status.grantsInspiration); }
        }

        public bool HasBlessing {
            get { return Statuses.Has("bendicion") || Statuses.HasRule(status => status.improvesSavingThrows); }
        }

        public bool GrantInspiration() {
            if (HasInspiration)
                return false;
            ApplyNamedStatus("Inspiración", "inspiracion", CombatRules.IndefiniteDuration);
            return true;
        }

        public bool ConsumeInspiration() {
            if (!HasInspiration)
                return false;
            Statuses.Remove("inspiracion");
            StatusInstance granted = Statuses.FindRule(status => status.grantsInspiration);
            if (granted != null)
                Statuses.Remove(granted);
            return true;
        }

        public bool PassInspiration(Combatant receiver) {
            if (receiver == null || !HasInspiration || receiver.HasInspiration)
                return false;
            ConsumeInspiration();
            receiver.GrantInspiration();
            return true;
        }

        public void GrantBlessing() {
            ApplyNamedStatus("Bendición", "bendicion", CombatRules.IndefiniteDuration);
        }

        public bool ConsumeBlessing() {
            if (!HasBlessing)
                return false;
            Statuses.Remove("bendicion");
            StatusInstance granted = Statuses.FindRule(status => status.improvesSavingThrows);
            if (granted != null)
                Statuses.Remove(granted);
            return true;
        }

        public int UsesLeft(AbilityDefinition ability) {
            if (ability == null)
                return 0;
            if (ability.usesPerTurn > 0)
                return ability.usesPerTurn - Count(turnUses, ability.id);
            if (ability.usesPerRound > 0)
                return ability.usesPerRound - Count(roundUses, ability.id);
            if (ability.usesPerCombat > 0)
                return ability.usesPerCombat - Count(combatUses, ability.id);
            return int.MaxValue;
        }

        public void RecordUse(AbilityDefinition ability) {
            if (ability == null)
                return;
            if (ability.usesPerTurn > 0)
                Add(turnUses, ability.id);
            if (ability.usesPerRound > 0)
                Add(roundUses, ability.id);
            if (ability.usesPerCombat > 0)
                Add(combatUses, ability.id);
        }

        public void ResetTurnUses() {
            turnUses.Clear();
        }

        public void ResetRoundUses() {
            roundUses.Clear();
        }

        public void NotifyStatusEnded(StatusInstance status) {
            if (StatusEnded != null)
                StatusEnded(this, status);
        }

        public bool BeginTurn() {
            TickCooldowns();
            ResetTurnUses();
            SkipReason = null;
            Statuses.TickDots(item => {
                if (ResolvePeriodic != null)
                    ResolvePeriodic(item);
            }, NotifyStatusEnded);
            if (!IsAlive) {
                SkipReason = DisplayName + " ya no puede actuar.";
                return false;
            }

            if (Statuses.HasRule(status => status.skipsTurn) || Statuses.Has("stun")) {
                SkipReason = DisplayName + " está aturdido y pierde el turno.";
                return false;
            }

            int walk = CombatRules.WalkPerTurn + BonusMovement;
            Movement.Reset(walk + CombatRules.AbilityReserve, walk);
            HasActed = false;
            return true;
        }

        public void EndTurn() {
            HasActed = true;
            Movement.SpendAll();
        }

        public void ChangeHealth(int delta) {
            int before = Health;
            Health = Mathf.Clamp(Health + delta, 0, MaxHealth);
            int applied = Health - before;
            if (applied != 0)
                CombatSession.ShowHealthPopup(this, applied);
            if (!IsAlive)
                Piece.SetDefeated();
        }

        void ApplyNamedStatus(string name, string kind, int remaining) {
            StatusEffectDefinition definition = EffectLibrary.FindStatus(kind);
            Statuses.Apply(new StatusInstance {
                Name = name,
                Kind = definition != null ? definition.id : kind,
                Remaining = remaining,
                Magnitude = 0,
                Source = this,
                Definition = definition
            });
        }

        static int Count(Dictionary<string, int> uses, string id) {
            uses.TryGetValue(id, out int value);
            return value;
        }

        static void Add(Dictionary<string, int> uses, string id) {
            uses[id] = Count(uses, id) + 1;
        }

        void TickCooldowns() {
            if (cooldowns.Count == 0)
                return;
            var keys = new List<string>(cooldowns.Keys);
            for (int i = 0; i < keys.Count; i++) {
                int remaining = cooldowns[keys[i]] - 1;
                if (remaining <= 0)
                    cooldowns.Remove(keys[i]);
                else
                    cooldowns[keys[i]] = remaining;
            }
        }
    }
}
