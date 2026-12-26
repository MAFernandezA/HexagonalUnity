using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public class Combatant : MonoBehaviour {
        public HexPiece Piece;
        public TeamId Team;
        public TeamId OriginalTeam { get; private set; }
        public Role CombatRole;
        public string ClassId;
        public string DisplayName;
        public int Level = 1;
        public int Health;
        public int MaxHealth;
        public bool ExertsControl;
        public int ControlRadius = 1;
        public int BonusMovement;
        public bool IgnoresControl;
        public bool HasActed;
        public string SkipReason;
        public bool IsMinion;
        public Combatant Summoner;
        public Combatant Controller { get; private set; }
        public Combatant TurnOwner => Controller != null ? Controller : Summoner;
        public bool DefeatConfirmed { get; private set; }
        public int TurnNumber { get; private set; }
        public int RoundNumber { get; private set; } = 1;
        public Action<Combatant, StatusInstance> StatusEnded;
        public readonly int[] Attributes = new int[6];
        public readonly int[] Resistances = new int[CombatRules.ResistanceTypeIds.Length];
        public readonly MovementPoints Movement = new MovementPoints();
        public readonly StatusSet Statuses = new StatusSet();
        public readonly List<AbilityDefinition> Known = new List<AbilityDefinition>();

        readonly Dictionary<string, CooldownEntry> cooldowns = new Dictionary<string, CooldownEntry>();
        readonly Dictionary<string, int> combatUses = new Dictionary<string, int>();
        readonly Dictionary<string, int> turnUses = new Dictionary<string, int>();
        readonly Dictionary<string, int> roundUses = new Dictionary<string, int>();

        struct CooldownEntry {
            public int ReadyAt;
            public int Length;
            public bool Rounds;
        }

        public bool IsAlive => Health > 0 && !DefeatConfirmed;
        public Vector3Int Cell => Piece.Cell;

        public static Combatant Create(HexPiece piece, AbilityCatalog catalog, string classId, int level, TeamId team, int[] assignedStats, int[] assignedResistances = null) {
            Combatant combatant = piece.gameObject.AddComponent<Combatant>();
            combatant.Piece = piece;
            combatant.ClassId = classId;
            combatant.Level = level;
            combatant.Team = team;
            combatant.OriginalTeam = team;
            ClassDefinition definition = catalog.Find(classId);
            combatant.CombatRole = catalog.RoleOf(classId);
            combatant.DisplayName = definition != null ? definition.name : classId;
            combatant.ExertsControl = catalog.HasControlArea(classId);
            if (assignedStats != null && assignedStats.Length >= 5)
                Array.Copy(assignedStats, combatant.Attributes, 5);
            else
                CombatRules.AssignStandardAttributes(combatant.Attributes, combatant.CombatRole);
            combatant.Known.AddRange(catalog.KnownAbilities(classId, level));
            combatant.CopyResistances(assignedResistances);
            combatant.ReadPassives();
            combatant.ApplyPlayerHealth();
            return combatant;
        }

        // Summons use an explicit profile instead of inheriting a player's
        // entire set of abilities and statistics.
        public static Combatant CreateMinion(HexPiece piece, Combatant owner, MinionDefinition profile, AbilityCatalog catalog) {
            Combatant minion = piece.gameObject.AddComponent<Combatant>();
            minion.Piece = piece;
            minion.ClassId = owner.ClassId;
            minion.DisplayName = profile.name;
            minion.Level = owner.Level;
            minion.Team = owner.Team;
            minion.OriginalTeam = owner.OriginalTeam;
            minion.Summoner = owner;
            minion.IsMinion = true;
            minion.CombatRole = profile.role;
            minion.ExertsControl = profile.role == Role.Tank || profile.controlArea;
            if (profile.attributes != null)
                Array.Copy(profile.attributes, minion.Attributes, Math.Min(5, profile.attributes.Length));
            minion.CopyResistances(profile.resistances);
            if (profile.abilityIds != null) {
                foreach (string id in profile.abilityIds) {
                    AbilityDefinition ability = catalog.FindAbility(id);
                    if (ability != null)
                        minion.Known.Add(ability);
                }
            }
            minion.ReadPassives();
            minion.SetMaxHealth(profile.health);
            minion.BeginRound(owner.RoundNumber);
            return minion;
        }

        public void SetController(Combatant controller) {
            Controller = controller;
            Team = controller != null ? controller.Team : OriginalTeam;
        }

        public int ResistanceOf(EffectTypeDefinition damageType) {
            return damageType == null ? 0 : ResistanceById(damageType.ResolvedType.id);
        }

        public int ResistanceAgainst(EffectTypeDefinition damageType) {
            return CombatMath.SelectResistance(damageType, ResistanceById);
        }

        int ResistanceById(string typeId) {
            int index = CombatRules.ResistanceIndex(typeId);
            return index < 0 ? 0 : Resistances[index];
        }

        public void SetResistance(int index, int value) {
            if (index >= 0 && index < Resistances.Length)
                Resistances[index] = Mathf.Max(0, value);
        }

        void CopyResistances(int[] source) {
            if (source == null)
                return;
            for (int i = 0; i < Math.Min(source.Length, Resistances.Length); i++)
                SetResistance(i, source[i]);
        }

        public void ApplyPlayerHealth() {
            SetMaxHealth(CombatMath.PlayerHealth(Level, Attributes[(int)AttributeId.RES], CombatRules.AverageDie, CombatRules.MaxDie));
        }

        public void SetMaxHealth(int health) {
            MaxHealth = Mathf.Max(1, health);
            Health = MaxHealth;
            Attributes[(int)AttributeId.HP] = MaxHealth;
        }

        public void ReadPassives() {
            ControlRadius = 1;
            BonusMovement = 0;
            IgnoresControl = false;
            foreach (AbilityDefinition ability in Known) {
                if (!ability.passive || AbilityCaster.DesignProblem(ability) != null)
                    continue;
                foreach (AbilityEffectDefinition effect in ability.effects) {
                    if (effect.kind != "modify")
                        continue;
                    if (effect.parameter == "controlRadius" && effect.hasValue)
                        ControlRadius = Math.Max(1, (int)effect.value);
                    if (effect.parameter == "ignoreControl")
                        IgnoresControl = true;
                    if (effect.parameter == "movement" && effect.hasValue && effect.operation == "Sumar")
                        BonusMovement += (int)effect.value;
                }
            }
        }

        public int CooldownOf(AbilityDefinition ability) {
            if (!cooldowns.TryGetValue(ability.id, out CooldownEntry entry))
                return 0;
            int now = entry.Rounds ? RoundNumber : TurnNumber;
            return Math.Max(0, Math.Min(entry.Length, entry.ReadyAt - now));
        }

        public void StartCooldown(AbilityDefinition ability) {
            if (ability == null || ability.cooldown <= 0)
                return;
            bool rounds = ability.cooldownUnit == "round";
            int current = rounds ? RoundNumber : TurnNumber;
            cooldowns[ability.id] = new CooldownEntry {
                Rounds = rounds,
                Length = ability.cooldown,
                ReadyAt = current + ability.cooldown + 1
            };
        }

        public int UsesLeft(AbilityDefinition ability) {
            int left = int.MaxValue;
            if (ability.usesPerTurn > 0)
                left = Math.Min(left, ability.usesPerTurn - Count(turnUses, ability.id));
            if (ability.usesPerRound > 0)
                left = Math.Min(left, ability.usesPerRound - Count(roundUses, ability.id));
            if (ability.usesPerCombat > 0)
                left = Math.Min(left, ability.usesPerCombat - Count(combatUses, ability.id));
            return left;
        }

        public void RecordUse(AbilityDefinition ability) {
            if (ability.usesPerTurn > 0)
                Add(turnUses, ability.id);
            if (ability.usesPerRound > 0)
                Add(roundUses, ability.id);
            if (ability.usesPerCombat > 0)
                Add(combatUses, ability.id);
        }

        public void BeginRound(int round) {
            RoundNumber = round;
            HasActed = false;
            roundUses.Clear();
        }

        public void BeginTurn() {
            TurnNumber++;
            turnUses.Clear();
            HasActed = false;
            SkipReason = null;
            int reduced = 0;
            foreach (StatusInstance item in Statuses.Items) {
                if (item.Effect != null && item.Effect.parameter == "movement" && item.Effect.operation == "Reducir")
                    reduced += item.Magnitude;
            }
            Movement.BeginTurn(Math.Max(0, CombatRules.WalkPerTurn + BonusMovement - reduced));
        }

        public bool CanAct() {
            if (!IsAlive) {
                SkipReason = DisplayName + " está fuera de combate.";
                return false;
            }
            if (Statuses.HasRule(status => status.skipsTurn) || Statuses.Has("stun")) {
                SkipReason = DisplayName + " está aturdido y pierde el turno.";
                return false;
            }
            return true;
        }

        public void EndTurn() {
            HasActed = true;
            Movement.EndTurn();
            NotifyEnded(Statuses.EndTurn());
        }

        public void NotifyEnded(IEnumerable<StatusInstance> statuses) {
            foreach (StatusInstance status in statuses)
                StatusEnded?.Invoke(this, status);
        }

        public void ConsumeStatus(StatusInstance status) {
            if (Statuses.Remove(status))
                StatusEnded?.Invoke(this, status);
        }

        // The session confirms defeats only after the current action and its
        // defensive responses close; the cell remains occupied until then.
        public int ChangeHealth(int delta) {
            if (DefeatConfirmed)
                return 0;
            int before = Health;
            Health = Mathf.Clamp(Health + delta, 0, MaxHealth);
            int applied = Health - before;
            if (applied != 0)
                CombatSession.ShowHealthPopup(this, applied);
            if (applied < 0)
                NotifyEnded(Statuses.BreakOnHit());
            return applied;
        }

        public void ConfirmDefeat() {
            if (Health > 0 || DefeatConfirmed)
                return;
            DefeatConfirmed = true;
            Movement.EndTurn();
            Movement.BeginEnemyBlock(false);
            if (Piece != null)
                Piece.SetDefeated();
        }

        public bool Restore(int health) {
            if (!DefeatConfirmed)
                return false;
            DefeatConfirmed = false;
            Health = Mathf.Clamp(health, 1, MaxHealth);
            if (Piece != null)
                Piece.RestoreFromDefeat();
            return true;
        }

        static int Count(Dictionary<string, int> uses, string id) {
            uses.TryGetValue(id, out int value);
            return value;
        }

        static void Add(Dictionary<string, int> uses, string id) {
            uses[id] = Count(uses, id) + 1;
        }
    }
}
