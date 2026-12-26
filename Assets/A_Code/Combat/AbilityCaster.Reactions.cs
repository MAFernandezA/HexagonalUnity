using System;
using System.Collections;
using System.Collections.Generic;

namespace HexCombat {
    public partial class AbilityCaster {
        public List<ReactionOption> BeforeDamageOptions(Combatant actor) {
            var options = new List<ReactionOption>();
            foreach (AbilityDefinition ability in actor.Known) {
                if (ability.modality != "reaction" || ability.trigger != "beforeDamage" || DesignProblem(ability) != null)
                    continue;
                if (CheckCommon(actor, ability, new AbilityPlan(actor, ability), false) == null)
                    options.Add(new ReactionOption { Owner = actor, Target = actor, Ability = ability, BeforeDamage = true });
            }
            return options;
        }

        public List<ReactionOption> DefenseOptions(Combatant tank, ActionResolution action) {
            var options = new List<ReactionOption>();
            if (action == null || !tank.IsAlive || tank.CombatRole != Role.Tank || tank.Movement.DefensivePoints <= 0)
                return options;
            foreach (AbilityDefinition ability in tank.Known) {
                if (ability.modality != "reaction" || ability.trigger != "afterImpact" || DesignProblem(ability) != null)
                    continue;
                var plan = new AbilityPlan(tank, ability);
                if (plan.Cost != 1 || CheckCommon(tank, ability, plan, true) != null)
                    continue;
                foreach (ImpactRecord impact in action.Impacts) {
                    if (impact.PendingLifeLoss <= 0 || impact.Source == null || impact.SourceTeam == tank.Team
                        || impact.Target.Team != tank.Team || impact.Target.DefeatConfirmed
                        || !DefenseInRange(plan, impact.Target))
                        continue;
                    AbilityEffectDefinition defense = DefenseEffect(ability);
                    if (defense != null && Compensation(impact, defense) > 0)
                        options.Add(new ReactionOption { Owner = tank, Ability = ability, Target = impact.Target, Impact = impact });
                }
                foreach (AppliedStateRecord state in action.States) {
                    if (!state.IsPending || state.Source == null || state.Source.Team == tank.Team
                        || state.Target.Team != tank.Team || !DefenseInRange(plan, state.Target))
                        continue;
                    if (StateDefenseEffect(ability, state) != null)
                        options.Add(new ReactionOption { Owner = tank, Ability = ability, Target = state.Target, State = state });
                }
            }
            return options;
        }

        bool DefenseInRange(AbilityPlan plan, Combatant target) {
            if (plan.Ability.target == "self")
                return target == plan.Actor;
            return MoveValidator.InAbilityRange(board, plan.Actor, target.Cell, plan.Range);
        }

        static AbilityEffectDefinition DefenseEffect(AbilityDefinition ability) {
            foreach (AbilityEffectDefinition effect in ability.effects)
                if (effect.parameter == "incomingDamage" && effect.hasValue && effect.value > 0
                    && (effect.operation == "Reducir" || effect.operation == "Absorber"
                        || effect.operation == "Redirigir" || effect.operation == "Interceptar"))
                    return effect;
            return null;
        }

        static int Compensation(ImpactRecord impact, AbilityEffectDefinition effect) {
            int requested = effect.unit == "Porción" ? CombatMath.RoundAmount(impact.LifeLost * effect.value)
                : effect.unit == "%" ? CombatMath.RoundAmount(impact.LifeLost * effect.value / 100.0)
                : CombatMath.RoundAmount(effect.value);
            return Math.Min(Math.Min(requested, impact.PendingLifeLoss), impact.Target.MaxHealth - impact.Target.Health);
        }

        static AbilityEffectDefinition StateDefenseEffect(AbilityDefinition ability, AppliedStateRecord state) {
            foreach (AbilityEffectDefinition effect in ability.effects)
                if (effect.kind == "cleanse" && (string.IsNullOrEmpty(effect.stateId) || effect.stateId == state.State.Kind))
                    return effect;
            return null;
        }

        public IEnumerator UseReaction(ReactionOption option) {
            if (option == null)
                yield break;
            Combatant owner = option.Owner;
            AbilityDefinition ability = option.Ability;
            var plan = new AbilityPlan(owner, ability);
            if (option.BeforeDamage) {
                if (!BeforeDamageOptions(owner).Exists(candidate => candidate.Ability == ability))
                    yield break;
                if (!owner.Movement.SpendAction(plan.Cost))
                    yield break;
                owner.RecordUse(ability);
                owner.StartCooldown(ability);
                foreach (AbilityEffectDefinition effect in ability.effects)
                    if (effect.kind == "resource")
                        ApplyResource(owner, effect, true);
                log.Add(owner.DisplayName + " reacciona con " + ability.name + ".");
            } else {
                // Re-evaluate eligibility after each preceding defense.
                if (!DefenseOptions(owner, CurrentAction).Exists(candidate =>
                    candidate.Ability == ability && candidate.Impact == option.Impact && candidate.State == option.State))
                    yield break;
                if (!owner.Movement.SpendDefense())
                    yield break;
                owner.RecordUse(ability);
                owner.StartCooldown(ability);
                if (option.Impact != null) {
                    AbilityEffectDefinition effect = DefenseEffect(ability);
                    ImpactRecord impact = option.Impact;
                    int amount = Compensation(impact, effect);
                    int restored = option.Target.ChangeHealth(amount);
                    impact.Compensated += restored;
                    log.Add(owner.DisplayName + " compensa " + restored + " puntos de " + option.Target.DisplayName + ".");
                    if (restored > 0 && owner != option.Target && (effect.operation == "Redirigir" || effect.operation == "Absorber" || effect.operation == "Interceptar"))
                        yield return Damage(impact.Source, owner, restored, EffectType(ability, effect));
                } else if (option.State != null) {
                    AppliedStateRecord state = option.State;
                    state.Target.ConsumeStatus(state.State);
                    if (state.Previous != null) {
                        state.Target.Statuses.Apply(state.Previous);
                        if (state.Previous.Kind == "embelesado") {
                            state.Target.SetController(state.Previous.Source);
                            OnCharmed?.Invoke(state.Target);
                        }
                    }
                    state.Compensated = true;
                    log.Add(owner.DisplayName + " compensa " + state.State.Name + ".");
                }
            }
        }
    }
}