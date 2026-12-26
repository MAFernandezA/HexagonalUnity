using System;
using System.Collections.Generic;

namespace HexCombat {
    // A cast inherits explicit modifications from passives and prepared states.
    // This plan is computed for validation, highlighting and resolution alike.
    public sealed class AbilityPlan {
        public readonly Combatant Actor;
        public readonly AbilityDefinition Ability;
        public int Cost;
        public int Range;
        public int Hits = 1;
        public int ExtraTargets;
        public int ExtraTargetRadius = 1;
        public int AreaRadius = -1;
        public int TrapRadius;
        public bool ArmImmediately;
        public float TrapScaleBonus;
        public float TrapDamageBonus;
        public readonly List<AbilityDefinition> LimitedPassives = new List<AbilityDefinition>();
        public readonly List<StatusInstance> Preparations = new List<StatusInstance>();

        public AbilityPlan(Combatant actor, AbilityDefinition ability) {
            Actor = actor;
            Ability = ability;
            Cost = ability.actionCost;
            Range = ability.range;
            TrapRadius = ability.trapTriggerRange;

            foreach (AbilityDefinition passive in actor.Known) {
                if (!passive.passive || AbilityCaster.DesignProblem(passive) != null || actor.UsesLeft(passive) <= 0)
                    continue;
                bool used = false;
                foreach (AbilityEffectDefinition effect in passive.effects) {
                    if (effect.kind == "modify" && effect.AppliesTo(ability.id))
                        used |= Apply(effect);
                }
                if (used && passive.usesPerTurn + passive.usesPerRound + passive.usesPerCombat > 0)
                    LimitedPassives.Add(passive);
            }

            foreach (StatusInstance state in actor.Statuses.Items) {
                if (state.Remaining != CombatRules.EventDuration || state.Ability == null || state.Ability.effects == null)
                    continue;
                bool used = false;
                foreach (AbilityEffectDefinition effect in state.Ability.effects)
                    if (effect.kind == "modify" && effect.trigger == "linkedUse" && effect.AppliesTo(ability.id))
                        used |= Apply(effect);
                if (used)
                    Preparations.Add(state);
            }
        }

        bool Apply(AbilityEffectDefinition effect) {
            switch (effect.parameter) {
                case "actionCost":
                    if (!effect.hasValue) return false;
                    Cost = Math.Max(0, (int)effect.value);
                    return true;
                case "range":
                case "trapRange":
                    if (effect.parameter == "trapRange" && Ability.modality != "trap") return false;
                    Range = effect.valueText == "Largo" ? CombatRules.FarRange
                        : effect.valueText == "Corto" ? CombatRules.CloseRange
                        : effect.hasValue ? (int)effect.value : Range;
                    return true;
                case "hitCount":
                    if (!effect.hasValue) return false;
                    Hits = Math.Max(1, (int)effect.value);
                    return true;
                case "extraTargets":
                    if (!effect.hasValue) return false;
                    ExtraTargets += Math.Max(0, (int)effect.value);
                    ExtraTargetRadius = Math.Max(1, effect.radius);
                    return true;
                case "areaRadius":
                    if (!effect.hasValue) return false;
                    AreaRadius = Math.Max(0, (int)effect.value);
                    return true;
                case "trapArm":
                    if (Ability.modality != "trap") return false;
                    ArmImmediately = effect.valueText == "Inmediato";
                    return ArmImmediately;
                case "trapRadius":
                    if (Ability.modality != "trap" || !effect.hasValue) return false;
                    TrapRadius = Math.Max(1, (int)effect.value);
                    return true;
                case "trapScale":
                    if (Ability.modality != "trap" || !effect.hasValue) return false;
                    TrapScaleBonus += effect.value * Actor.Attributes[(int)CombatRules.ParseAttribute(effect.unit)];
                    return true;
                case "trapDamage":
                    if (Ability.modality != "trap" || !effect.hasValue) return false;
                    TrapDamageBonus += effect.value;
                    return true;
                default:
                    return false;
            }
        }

        public double Scale(AbilityEffectDefinition effect) {
            string typeName = string.IsNullOrEmpty(effect.effectType) ? Ability.effectType : effect.effectType;
            EffectTypeDefinition type = EffectLibrary.FindType(typeName);
            string raw = string.IsNullOrEmpty(effect.attribute) ? Ability.attribute : effect.attribute;
            AttributeId attribute = CombatRules.AttributeFor(raw, type);
            float bonus = effect.hasBonus ? effect.bonus : Ability.hasBonus ? Ability.attributeBonus : 1f;
            return CombatMath.Scale(Actor.Attributes[(int)attribute], bonus);
        }

        public void CommitLinkedUses() {
            foreach (AbilityDefinition passive in LimitedPassives)
                Actor.RecordUse(passive);
            foreach (StatusInstance preparation in Preparations)
                Actor.ConsumeStatus(preparation);
        }
    }
}