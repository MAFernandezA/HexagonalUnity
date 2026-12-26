using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public sealed class PlacedTrap {
        public Vector3Int Cell;
        public Combatant Owner;
        public AbilityDefinition Ability;
        public AbilityPlan Plan;
        public int TriggerRange;
        public bool Area;
        public bool Armed;
        public bool Triggered;
        public TeamId? RevealedTo;
        public TeamId OwnerTeam;
        public readonly Dictionary<string, int> DamageValues = new Dictionary<string, int>();
        public string EffectType => Ability.effectType;
    }

    public partial class AbilityCaster {
        public readonly List<PlacedTrap> Traps = new List<PlacedTrap>();

        void PlaceTrap(AbilityPlan plan, Vector3Int cell) {
            var trap = new PlacedTrap { Cell = cell, Owner = plan.Actor, OwnerTeam = plan.Actor.Team,
                Ability = plan.Ability, Plan = plan, Armed = plan.ArmImmediately, TriggerRange = Math.Max(0, plan.TrapRadius) };
            foreach (AbilityEffectDefinition effect in plan.Ability.effects) {
                if (effect.center == "trap" && effect.radius >= 0)
                    trap.Area = true;
                if (effect.kind == "damage")
                    trap.DamageValues[effect.id] = CombatMath.RoundAmount(plan.Scale(effect) + plan.TrapScaleBonus + plan.TrapDamageBonus);
            }
            Traps.Add(trap);
            log.AddFor(trap.OwnerTeam, plan.Actor.DisplayName + " coloca " + plan.Ability.name + (trap.Armed ? " armada." : " sin armar."));
            OnTrapChanged?.Invoke();
        }

        public void ArmTeamTraps(TeamId team) {
            foreach (PlacedTrap trap in Traps)
                if (trap.OwnerTeam == team && !trap.Triggered)
                    trap.Armed = true;
            OnTrapChanged?.Invoke();
        }

        public bool TrapVisibleTo(PlacedTrap trap, TeamId viewer) {
            return trap != null && (trap.OwnerTeam == viewer || trap.RevealedTo == viewer);
        }

        public IEnumerator TriggerTraps(Combatant mover) {
            foreach (PlacedTrap trap in Traps.ToArray()) {
                if (!mover.IsAlive || trap.Triggered || !trap.Armed || trap.OwnerTeam == mover.Team
                    || HexCoordinates.Distance(trap.Cell, mover.Cell) > trap.TriggerRange)
                    continue;
                trap.Triggered = true;
                trap.RevealedTo = mover.Team;
                log.Add(trap.Ability.name + " se activa. " + trap.Owner.DisplayName + ", radio " + trap.TriggerRange + ".");
                OnTrapChanged?.Invoke();
                yield return Execute(trap.Plan, mover, trap.Cell, trap);
                Traps.Remove(trap);
                OnTrapChanged?.Invoke();
            }
        }

        public void RemoveTrapsOf(Combatant owner) {
            if (Traps.RemoveAll(trap => trap.Owner == owner) > 0)
                OnTrapChanged?.Invoke();
        }
    }
}