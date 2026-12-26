using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public partial class AbilityCaster {
        readonly List<AreaEffect> areas = new List<AreaEffect>();

        sealed class AreaEffect {
            public Combatant Source;
            public Combatant Anchor;
            public AbilityDefinition Ability;
            public AbilityEffectDefinition Effect;
            public int Amount;
            public int Radius;
            public int Remaining;
        }

        IEnumerator Execute(AbilityPlan plan, Combatant target, Vector3Int tile, PlacedTrap trap) {
            AbilityEffectDefinition[] effects = plan.Ability.effects;
            var merged = new HashSet<string>();
            for (int i = 0; i < effects.Length; i++) {
                AbilityEffectDefinition effect = effects[i];
                if (merged.Contains(effect.id) || effect.kind == "trap" || effect.kind == "modify")
                    continue;
                if (trap != null && effect.trigger != "trap")
                    continue;
                if (trap == null && effect.trigger == "trap")
                    continue;
                if (!ConditionMet(plan, effect, target))
                    continue;
                if (effect.kind == "summon") {
                    Summon?.Invoke(plan.Actor, effect.minion, tile);
                    continue;
                }
                double scaled = trap != null && trap.DamageValues.TryGetValue(effect.id, out int captured)
                    ? captured : plan.Scale(effect);
                // Conditional additive damage belongs to the same impact,
                // unlike instant and periodic components with distinct duration.
                if (effect.kind == "damage" && effect.duration == 0 && trap == null) {
                    for (int j = i + 1; j < effects.Length; j++) {
                        AbilityEffectDefinition extra = effects[j];
                        if (extra.kind == "damage" && extra.duration == 0 && !string.IsNullOrEmpty(extra.condition)
                            && extra.effectType == effect.effectType && extra.target == effect.target) {
                            merged.Add(extra.id);
                            if (ConditionMet(plan, extra, target))
                                scaled += plan.Scale(extra);
                        }
                    }
                }
                int amount = CombatMath.RoundAmount(scaled);
                if ((effect.kind == "damage" || effect.kind == "heal") && effect.duration != 0 && !string.IsNullOrEmpty(effect.center)) {
                    Combatant anchor = effect.center == "self" ? plan.Actor : target;
                    if (anchor != null) {
                        areas.Add(new AreaEffect { Source = plan.Actor, Anchor = anchor, Ability = plan.Ability,
                            Effect = effect, Amount = amount, Radius = AreaRadius(plan, effect, trap), Remaining = effect.duration });
                        log.Add(plan.Ability.name + " mantiene un área durante " + effect.duration + " turnos.");
                    }
                    continue;
                }

                List<Combatant> targets = Targets(plan, effect, target, tile, trap);
                if (effect.kind == "damage" && trap == null && target != null && plan.ExtraTargets > 0)
                    foreach (Combatant extra in ExtraTargets(plan, target))
                        if (!targets.Contains(extra)) targets.Add(extra);
                foreach (Combatant recipient in targets) {
                    if (recipient == null || (recipient.DefeatConfirmed && effect.kind != "revive"))
                        continue;
                    switch (effect.kind) {
                        case "damage":
                        case "heal":
                            if (effect.duration != 0)
                                ApplyState(plan.Actor, recipient, plan.Ability, effect, amount, effect.kind == "damage", effect.kind == "heal");
                            else if (effect.kind == "heal")
                                Heal(recipient, amount);
                            else {
                                int hits = trap != null ? 1 : plan.Hits;
                                for (int hit = 0; hit < hits; hit++)
                                    yield return Damage(plan.Actor, recipient, amount, EffectType(plan.Ability, effect));
                            }
                            break;
                        case "status":
                            if (effect.stateId == "execute" && effect.duration == 0)
                                ExecuteImmediately(plan.Actor, recipient);
                            else
                                ApplyState(plan.Actor, recipient, plan.Ability, effect, effect.hasValue ? CombatMath.RoundAmount(effect.value) : 0);
                            break;
                        case "resource":
                            ApplyResource(recipient, effect, false);
                            break;
                        case "cleanse":
                            recipient.NotifyEnded(recipient.Statuses.Cleanse(true, effect.parameter == "estados-negativos-no-ofensivos"));
                            break;
                        case "revive":
                            Revive?.Invoke(recipient, CombatMath.RoundAmount(effect.value));
                            break;
                        case "move":
                            if (ForcedMovement != null)
                                yield return ForcedMovement(recipient, DisplacementPath(plan.Actor, recipient, target, effect));
                            break;
                    }
                }
            }
        }

        bool ConditionMet(AbilityPlan plan, AbilityEffectDefinition effect, Combatant target) {
            return string.IsNullOrEmpty(effect.condition)
                || (effect.condition == "near" && target != null && plan.Actor != null
                    && plan.Actor.Cell != target.Cell && MoveValidator.SelectionDistance(board, plan.Actor, target.Cell) == 1);
        }

        bool IsFriendly(Combatant source, Combatant target, PlacedTrap trap) {
            return target.Team == (trap != null ? trap.OwnerTeam : source.Team);
        }

        int AreaRadius(AbilityPlan plan, AbilityEffectDefinition effect, PlacedTrap trap) {
            if (effect.center == "trap" && plan.Ability.modality == "trap")
                return trap != null ? trap.TriggerRange : plan.TrapRadius;
            return plan.AreaRadius >= 0 ? plan.AreaRadius : effect.radius;
        }

        List<Combatant> Targets(AbilityPlan plan, AbilityEffectDefinition effect, Combatant selected, Vector3Int cell, PlacedTrap trap) {
            var result = new List<Combatant>();
            if (effect.target == "self") {
                result.Add(plan.Actor);
                return result;
            }
            int radius = AreaRadius(plan, effect, trap);
            string centerKind = plan.AreaRadius >= 0 && string.IsNullOrEmpty(effect.center) ? "selected" : effect.center;
            bool area = radius >= 0 && !string.IsNullOrEmpty(centerKind);
            if (effect.target == "team" || area) {
                Vector3Int center = centerKind == "self" ? plan.Actor.Cell : centerKind == "trap" ? cell
                    : selected != null ? selected.Cell : cell;
                bool allies = effect.target == "allies" || effect.target == "team"
                    || (effect.target == "selected" && plan.Ability.target == "ally");
                foreach (Combatant fighter in roster) {
                    if (fighter.DefeatConfirmed || IsFriendly(plan.Actor, fighter, trap) != allies)
                        continue;
                    if (!area || HexCoordinates.Distance(center, fighter.Cell) <= radius)
                        result.Add(fighter);
                }
                return result;
            }
            if (selected != null && (trap == null || !IsFriendly(plan.Actor, selected, trap)))
                result.Add(selected);
            return result;
        }

        List<Combatant> ExtraTargets(AbilityPlan plan, Combatant target) {
            var valid = new List<Combatant>();
            foreach (Combatant fighter in roster)
                if (fighter.IsAlive && fighter != target && fighter.Team != plan.Actor.Team
                    && HexCoordinates.Distance(target.Cell, fighter.Cell) <= plan.ExtraTargetRadius)
                    valid.Add(fighter);
            valid.Sort((a, b) => {
                int byDistance = HexCoordinates.Distance(a.Cell, target.Cell).CompareTo(HexCoordinates.Distance(b.Cell, target.Cell));
                return byDistance != 0 ? byDistance : roster.IndexOf(a).CompareTo(roster.IndexOf(b));
            });
            if (valid.Count > plan.ExtraTargets)
                valid.RemoveRange(plan.ExtraTargets, valid.Count - plan.ExtraTargets);
            return valid;
        }

        void Heal(Combatant target, int amount) {
            int healed = target.ChangeHealth(Math.Max(0, amount));
            log.Add(target.DisplayName + " recupera " + healed + " de vida.");
        }

        IEnumerator Damage(Combatant source, Combatant target, int amount, string typeId, bool reflect = true) {
            if (target == null || target.DefeatConfirmed || amount <= 0)
                yield break;
            EffectTypeDefinition type = EffectLibrary.FindType(typeId);
            int resistance = target.ResistanceAgainst(type);
            StatusInstance shield = target.Statuses.FindRule(s => s.absorbsDamage);
            StatusInstance dodge = target.Statuses.FindRule(s => s.dodgesNextHit);
            StatusInstance guard = target.Statuses.Find("guard");
            int predicted = GuardedAmount(Math.Max(0, amount - (shield != null ? shield.Magnitude : 0)), guard);
            if (BeforeDamage != null && source != null && source.Team != target.Team && dodge == null
                && CombatMath.MitigateType(predicted, resistance) > 0)
                yield return BeforeDamage(source, target);

            int incoming = amount;
            if (shield != null && shield.Magnitude > 0 && target.Statuses.Contains(shield)) {
                int absorbed = Math.Min(amount, shield.Magnitude);
                shield.Magnitude -= absorbed;
                amount -= absorbed;
                log.Add(target.DisplayName + " absorbe " + absorbed + " con el escudo.");
                if (shield.Magnitude <= 0)
                    target.ConsumeStatus(shield);
            }
            if (dodge != null && amount > 0 && target.Statuses.Contains(dodge)) {
                target.ConsumeStatus(dodge);
                amount = 0;
            }
            if (guard != null && target.Statuses.Contains(guard) && amount > 0) {
                amount = GuardedAmount(amount, guard);
                if (guard.Definition != null && guard.Definition.consumedOnTrigger)
                    target.ConsumeStatus(guard);
            }
            int mitigated = CombatMath.MitigateType(amount, resistance);
            if (mitigated < amount)
                log.Add(target.DisplayName + " resiste " + typeId + " con " + resistance + ".");
            int before = target.Health;
            int lost = -target.ChangeHealth(-mitigated);
            var impact = new ImpactRecord { Source = source, SourceTeam = source != null ? source.Team : target.Team, Target = target, TargetTeam = target.Team,
                EffectType = typeId, Incoming = incoming, AfterMitigation = mitigated,
                HealthBefore = before, HealthAfter = target.Health, LifeLost = lost };
            CurrentAction?.Impacts.Add(impact);
            log.Add(target.DisplayName + " recibe " + mitigated + " de daño " + typeId + " (vida perdida: " + lost + ").");
            OnHit?.Invoke(source, target);

            if (!reflect || lost <= 0 || source == null || source == target || source.DefeatConfirmed)
                yield break;
            // Return effects use life actually lost, before later compensation.
            foreach (StatusInstance state in target.Statuses.Items) {
                if (state.Effect == null || state.Effect.parameter != "reflectDamage" || !state.Effect.hasValue)
                    continue;
                double fraction = state.Effect.unit == "Porción" ? state.Effect.value : state.Effect.value / 100.0;
                int returned = CombatMath.RoundAmount(lost * fraction);
                if (returned > 0)
                    yield return Damage(target, source, returned, typeId, false);
                break;
            }
        }

        static int GuardedAmount(int amount, StatusInstance guard) {
            if (guard == null || guard.Effect == null || !guard.Effect.hasValue || guard.Effect.value <= 0)
                return amount;
            int blocked = guard.Effect.unit == "Porción" ? CombatMath.RoundAmount(amount * guard.Effect.value)
                : guard.Effect.unit == "%" ? CombatMath.RoundAmount(amount * guard.Effect.value / 100.0)
                : guard.Magnitude;
            return Math.Max(0, amount - blocked);
        }

        void ExecuteImmediately(Combatant actor, Combatant target) {
            int before = target.Health;
            int lost = -target.ChangeHealth(-before);
            CurrentAction?.Impacts.Add(new ImpactRecord { Source = actor, SourceTeam = actor.Team, Target = target, TargetTeam = target.Team,
                Incoming = before, AfterMitigation = before, HealthBefore = before, HealthAfter = target.Health, LifeLost = lost });
            log.Add(target.DisplayName + " recibe Ejecución.");
        }

        void ApplyState(Combatant source, Combatant target, AbilityDefinition ability, AbilityEffectDefinition effect, int magnitude,
            bool periodicDamage = false, bool periodicHeal = false) {
            string id = string.IsNullOrEmpty(effect.stateId) ? (periodicDamage ? "dot" : periodicHeal ? "hot" : "") : effect.stateId;
            if (string.IsNullOrEmpty(id) || effect.duration == 0)
                return;
            StatusEffectDefinition definition = EffectLibrary.FindStatus(id);
            if (definition == null)
                return;
            var incoming = new StatusInstance {
                Name = definition.displayName, Kind = definition.id, Remaining = effect.duration, Magnitude = magnitude,
                EffectType = EffectType(ability, effect), Source = source, Definition = definition,
                SourceAbilityId = ability.id, EffectId = effect.id, Ability = ability, Effect = effect,
                PeriodicDamage = periodicDamage, PeriodicHeal = periodicHeal, BreakOnDamage = effect.breakOnDamage
            };
            StatusInstance previous = target.Statuses.Equivalent(incoming);
            StatusInstance applied = target.Statuses.Apply(incoming);
            if (applied != incoming)
                return;
            CurrentAction?.States.Add(new AppliedStateRecord { Source = source, Target = target, State = applied, Previous = previous });
            if (effect.parameter == "movement" && effect.operation == "Reducir")
                target.Movement.ReduceMovement(Math.Max(0, magnitude - (previous != null ? previous.Magnitude : 0)));
            if (id == "embelesado") {
                target.SetController(source);
                OnCharmed?.Invoke(target);
            }
            log.Add(target.DisplayName + " recibe " + definition.displayName + ".");
        }

        static void ApplyResource(Combatant target, AbilityEffectDefinition effect, bool reaction) {
            if (!effect.hasValue)
                return;
            int amount = CombatMath.RoundAmount(effect.value);
            if (effect.parameter == "movement") {
                if (effect.operation == "Sumar")
                    target.Movement.GrantMovement(amount, reaction);
                else if (effect.operation == "Reducir")
                    target.Movement.ReduceMovement(amount);
            }
        }

        Vector3Int[] DisplacementPath(Combatant actor, Combatant recipient, Combatant selected, AbilityEffectDefinition effect) {
            var path = new List<Vector3Int> { recipient.Cell };
            Vector3Int current = recipient.Cell;
            bool away = effect.parameterLabel.IndexOf("alejamiento", StringComparison.OrdinalIgnoreCase) >= 0;
            Vector3Int reference = away ? actor.Cell : selected != null ? selected.Cell : actor.Cell;
            for (int i = 0; i < effect.value; i++) {
                Vector3Int best = current;
                int distance = HexCoordinates.Distance(reference, current);
                foreach (Vector3Int neighbor in board.Neighbors(current)) {
                    if (!board.IsTileAvailable(neighbor) || path.Contains(neighbor))
                        continue;
                    int d = HexCoordinates.Distance(reference, neighbor);
                    if (away ? d > distance : d < distance) {
                        best = neighbor;
                        distance = d;
                    }
                }
                if (best == current) break;
                path.Add(best);
                current = best;
            }
            return path.ToArray();
        }

        public IEnumerator ApplyStartTurn(Combatant actor) {
            foreach (StatusInstance status in actor.Statuses.Periodics()) {
                if (!actor.Statuses.Contains(status) || actor.DefeatConfirmed)
                    continue;
                if (status.PeriodicHeal)
                    Heal(actor, status.Magnitude);
                else
                    yield return Damage(status.Source, actor, status.Magnitude, status.EffectType);
            }
            foreach (AreaEffect area in areas.ToArray()) {
                if (!areas.Contains(area) || area.Anchor == null || !area.Anchor.IsAlive)
                    continue;
                if (area.Effect.trigger == "sourceTurnStart") {
                    if (area.Source != actor) continue;
                    foreach (Combatant target in AreaVictims(area))
                        yield return ApplyAreaTick(area, target);
                } else if (AreaContains(area, actor)) {
                    yield return ApplyAreaTick(area, actor);
                }
            }
            foreach (AbilityDefinition passive in actor.Known) {
                if (!passive.passive || DesignProblem(passive) != null)
                    continue;
                var plan = new AbilityPlan(actor, passive);
                foreach (AbilityEffectDefinition effect in passive.effects) {
                    if (effect.trigger != "sourceTurnStart")
                        continue;
                    foreach (Combatant target in Targets(plan, effect, actor, actor.Cell, null)) {
                        int amount = CombatMath.RoundAmount(plan.Scale(effect));
                        if (effect.kind == "heal") Heal(target, amount);
                        else if (effect.kind == "damage") yield return Damage(actor, target, amount, EffectType(passive, effect));
                    }
                }
            }
        }

        bool AreaContains(AreaEffect area, Combatant target) {
            bool allies = area.Effect.target == "allies";
            return target.IsAlive && (target.Team == area.Source.Team) == allies
                && HexCoordinates.Distance(target.Cell, area.Anchor.Cell) <= area.Radius;
        }

        List<Combatant> AreaVictims(AreaEffect area) {
            return roster.FindAll(target => AreaContains(area, target));
        }

        IEnumerator ApplyAreaTick(AreaEffect area, Combatant target) {
            if (area.Effect.kind == "heal")
                Heal(target, area.Amount);
            else
                yield return Damage(area.Source, target, area.Amount, EffectType(area.Ability, area.Effect));
        }

        public void EndPieceTurn(Combatant actor) {
            for (int i = areas.Count - 1; i >= 0; i--) {
                AreaEffect area = areas[i];
                if (!area.Anchor.IsAlive || (actor == area.Anchor && area.Remaining > 0 && --area.Remaining == 0))
                    areas.RemoveAt(i);
            }
        }
    }
}