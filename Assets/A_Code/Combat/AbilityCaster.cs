using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    // Shared validation and orchestration entry point for the ordered catalogue.
    public partial class AbilityCaster {
        readonly HexBoard board;
        readonly List<Combatant> roster;
        readonly CombatLog log;

        public ActionResolution CurrentAction { get; private set; }
        public Func<Combatant, Combatant, IEnumerator> BeforeDamage;
        public Func<Combatant, Vector3Int[], IEnumerator> ForcedMovement;
        public Func<Combatant, MinionDefinition, Vector3Int, Combatant> Summon;
        public Func<Combatant, int, bool> Revive;
        public Action<Combatant> OnCharmed;
        public Action<Combatant, Combatant> OnHit;
        public Action OnTrapChanged;

        public AbilityCaster(HexBoard board, List<Combatant> roster, CombatLog log) {
            this.board = board;
            this.roster = roster;
            this.log = log;
        }

        public ActionResolution BeginAction(Combatant initiator) {
            if (CurrentAction != null)
                throw new InvalidOperationException("Ya se está resolviendo una acción.");
            CurrentAction = new ActionResolution(initiator);
            return CurrentAction;
        }

        public void EndAction() {
            CurrentAction = null;
        }

        // Incomplete designs remain visible, with a reason, without generic fallback attacks.
        public static string DesignProblem(AbilityDefinition ability) {
            if (ability == null || !ability.IsDefined)
                return "Diseño pendiente de completar.";
            if (ability.actionCost < 0 || ability.range < 0 || ability.cooldown < 0 || ability.effects == null || ability.effects.Length == 0)
                return "Faltan parámetros de diseño.";
            if (ability.modality != "active" && ability.modality != "passive" && ability.modality != "reaction" && ability.modality != "trap")
                return "Modalidad pendiente de resolución.";
            if (!string.IsNullOrEmpty(ability.additionalCost))
                return "Coste adicional pendiente de resolución.";
            foreach (AbilityEffectDefinition e in ability.effects) {
                if (e.designState != "Definida" || e.duration == -3)
                    return "Hay efectos pendientes de diseño.";
                if ((!string.IsNullOrEmpty(e.conditionText) && string.IsNullOrEmpty(e.condition))
                    || (!string.IsNullOrEmpty(e.condition) && e.condition != "near"))
                    return "Condición aún sin resolver.";
                if (!SupportedActivation(ability, e))
                    return "Evento de activación pendiente de resolución.";
                switch (e.kind) {
                    case "damage":
                    case "heal":
                        if (EffectLibrary.FindType(EffectType(ability, e)) == null)
                            return "Tipo de efecto pendiente.";
                        break;
                    case "trap":
                        break;
                    case "status":
                        if (string.IsNullOrEmpty(e.stateId) || EffectLibrary.FindStatus(e.stateId) == null)
                            return "Estado sin definición.";
                        if (!SupportedStateParameter(ability, e))
                            return "Parámetro de estado pendiente de resolución.";
                        break;
                    case "resource":
                        if (e.parameter != "movement" || (e.operation != "Sumar" && e.operation != "Reducir") || !e.hasValue)
                            return "Recurso sin operación definida.";
                        break;
                    case "move":
                        if (e.parameter != "enemigo-alejamiento" && e.parameter != "lanzador-avance-extra")
                            return "Desplazamiento pendiente de resolución.";
                        if (!e.hasValue)
                            return "Falta la magnitud del efecto.";
                        break;
                    case "modify":
                        if (!SupportedModification(e))
                            return "Modificación pendiente de resolución.";
                        break;
                    case "summon":
                        if (e.minion == null || e.minion.health <= 0 || e.minion.attributes == null || e.minion.attributes.Length < 5)
                            return "Invocación sin perfil definido.";
                        break;
                    case "revive":
                        if (!e.hasValue || e.value <= 0)
                            return "Vida de resurrección pendiente.";
                        break;
                    case "cleanse":
                        break;
                    default:
                        return "Efecto sin resolución.";
                }
            }
            return null;
        }

        static bool SupportedActivation(AbilityDefinition ability, AbilityEffectDefinition effect) {
            switch (ability.modality) {
                case "passive":
                    return effect.kind == "modify" && (effect.trigger == "always" || effect.trigger == "linkedUse")
                        || (effect.kind == "damage" || effect.kind == "heal") && effect.trigger == "sourceTurnStart";
                case "trap":
                    return effect.kind == "trap" ? effect.trigger == "use" : effect.trigger == "trap";
                case "reaction":
                    if (ability.trigger == "beforeDamage")
                        return effect.kind == "resource" && effect.trigger == "beforeDamage";
                    return ability.trigger == "afterImpact" && effect.trigger == "afterImpact"
                        && (effect.kind == "cleanse" || effect.parameter == "incomingDamage");
                case "active":
                    return effect.trigger == "use"
                        || (effect.trigger == "linkedUse" && (effect.kind == "status" || effect.kind == "modify"))
                        || ((effect.trigger == "turnStart" || effect.trigger == "sourceTurnStart")
                            && (effect.kind == "damage" || effect.kind == "heal"));
                default:
                    return false;
            }
        }

        static bool SupportedStateParameter(AbilityDefinition ability, AbilityEffectDefinition effect) {
            if (string.IsNullOrEmpty(effect.parameter))
                return true;
            if (!effect.hasValue)
                return false;
            if (effect.parameter == "movement")
                return effect.operation == "Reducir";
            if (effect.parameter == "reflectDamage")
                return effect.unit == "%" || effect.unit == "Porción";
            if (effect.parameter == "incomingDamage")
                return ability.trigger == "afterImpact" || effect.stateId == "guard";
            return false;
        }

        static bool SupportedModification(AbilityEffectDefinition effect) {
            switch (effect.parameter) {
                case "trapArm":
                case "trapRange":
                case "range":
                case "ignoreControl":
                    return true;
                case "controlRadius":
                case "movement":
                case "trapScale":
                case "trapRadius":
                case "trapDamage":
                case "actionCost":
                case "hitCount":
                case "extraTargets":
                case "areaRadius":
                case "incomingDamage":
                    return effect.hasValue;
                default:
                    return false;
            }
        }

        public string UnavailableReason(Combatant actor, AbilityDefinition ability, bool ownTurn) {
            string reason = DesignProblem(ability);
            if (reason != null)
                return reason;
            if (actor == null || !actor.IsAlive)
                return "La ficha está fuera de combate.";
            if (!actor.Known.Contains(ability))
                return "La ficha no conoce esa habilidad.";
            if (ability.passive)
                return "Es una habilidad pasiva.";
            if (ability.modality == "reaction")
                return "Solo se activa durante su ventana de reacción.";
            if (!ownTurn)
                return "Solo durante el turno de la ficha.";
            return CheckCommon(actor, ability, new AbilityPlan(actor, ability), false);
        }

        string CheckCommon(Combatant actor, AbilityDefinition ability, AbilityPlan plan, bool defense) {
            if (actor == null || !actor.IsAlive || actor.Statuses.Has("stun") || actor.Statuses.HasRule(s => s.skipsTurn))
                return "La ficha no puede actuar.";
            if (actor.CooldownOf(ability) > 0)
                return ability.name + " se reutiliza en " + actor.CooldownOf(ability) + " " + (ability.cooldownUnit == "round" ? "rondas." : "turnos.");
            if (actor.UsesLeft(ability) <= 0)
                return "No quedan usos.";
            if (!string.IsNullOrEmpty(ability.requiredState) && !actor.Statuses.Has(ability.requiredState))
                return "Requiere " + ability.requiredState + ".";
            if (defense ? actor.Movement.DefensivePoints <= 0 : plan.Cost > actor.Movement.ActionPoints)
                return "No queda PA disponible.";
            if ((actor.Statuses.Has("silence") || actor.Statuses.HasRule(s => s.blocksSilencedAbilities)) && ability.BlockedBySilence)
                return "Silencio bloquea habilidades Psicológicas y Divinas.";
            if ((actor.Statuses.Has("paralyze") || actor.Statuses.HasRule(s => s.closeRangeOnly)) && plan.Range > CombatRules.CloseRange)
                return "Parálisis: solo alcance cercano.";
            foreach (AbilityEffectDefinition effect in ability.effects) {
                if ((effect.kind == "damage" || effect.kind == "heal") &&
                    (actor.Statuses.Has("blind") || actor.Statuses.HasRule(s => s.blocksDamageAndHeal)))
                    return "Ceguera: no puede dañar ni sanar.";
                string raw = string.IsNullOrEmpty(effect.attribute) ? ability.attribute : effect.attribute;
                if (!string.IsNullOrEmpty(raw) || effect.kind == "damage" || effect.kind == "heal") {
                    AttributeId attribute = CombatRules.AttributeFor(raw, EffectLibrary.FindType(EffectType(ability, effect)));
                    if ((attribute == AttributeId.STR || attribute == AttributeId.DEX) &&
                        (actor.Statuses.Has("incapacitate") || actor.Statuses.HasRule(s => s.blocksStrengthAndDexterity)))
                        return "Incapacidad: no puede usar Fuerza ni Destreza.";
                }
            }
            return null;
        }

        public string TargetBlock(Combatant actor, AbilityDefinition ability, Combatant target) {
            if (actor == null || ability == null)
                return "Sin habilidad.";
            return TargetReason(new AbilityPlan(actor, ability), target);
        }

        string TargetReason(AbilityPlan plan, Combatant target) {
            AbilityDefinition ability = plan.Ability;
            Combatant actor = plan.Actor;
            if (target == null)
                return "Elige un objetivo.";
            if (ability.target == "defeatedAlly") {
                if (!target.DefeatConfirmed || target.Team != actor.Team || !board.IsTileAvailable(target.Cell))
                    return "La ficha debe estar derrotada y su casilla libre.";
            } else if (!target.IsAlive) {
                return "El objetivo está fuera de combate.";
            }
            if (ability.target == "enemy" && target.Team == actor.Team)
                return "Elige un enemigo.";
            if ((ability.target == "ally" || ability.target == "defeatedAlly") && target.Team != actor.Team)
                return "Elige un aliado.";
            if (ability.targetLabel == "Aliado y propio" && target == actor)
                return "Elige otro aliado.";
            bool selfAllowed = target == actor && ability.targetLabel == "Propio o aliado";
            if (ability.target != "self" && !selfAllowed && !MoveValidator.InAbilityRange(board, actor, target.Cell, plan.Range))
                return "Fuera de alcance.";
            if (!ProvocationAllows(plan, target, target.Cell))
                return "Provocado: el efecto ofensivo debe incluir al provocador.";
            return null;
        }

        bool ProvocationAllows(AbilityPlan plan, Combatant selected, Vector3Int tile) {
            if (plan.Cost <= 0)
                return true;
            StatusInstance taunt = plan.Actor.Statuses.FindRule(s => s.forcesTargetToSource) ?? plan.Actor.Statuses.Find("taunt");
            if (taunt == null || taunt.Source == null || !taunt.Source.IsAlive || taunt.Source.Team == plan.Actor.Team)
                return true;
            bool offensive = false;
            foreach (AbilityEffectDefinition effect in plan.Ability.effects) {
                StatusEffectDefinition state = EffectLibrary.FindStatus(effect.stateId);
                if (effect.kind != "damage" && (state == null || !state.offensive))
                    continue;
                offensive = true;
                if (Targets(plan, effect, selected, tile, null).Contains(taunt.Source))
                    return true;
            }
            if (plan.ExtraTargets > 0 && selected != null && ExtraTargets(plan, selected).Contains(taunt.Source))
                return true;
            return !offensive;
        }

        public bool IsValidTile(Combatant actor, AbilityDefinition ability, Vector3Int tile) {
            if (actor == null || ability == null || board.GetHexTile(tile) == null)
                return false;
            var plan = new AbilityPlan(actor, ability);
            if (HexCoordinates.Distance(actor.Cell, tile) > plan.Range)
                return false;
            if (ability.modality == "trap") {
                if (tile != actor.Cell && !board.IsTileAvailable(tile))
                    return false;
                foreach (PlacedTrap trap in Traps)
                    if (trap.Cell == tile && !trap.Triggered)
                        return false;
                return ProvocationAllows(plan, null, tile);
            }
            return board.IsTileAvailable(tile);
        }

        public IEnumerator TryCast(Combatant actor, AbilityDefinition ability, Combatant target, Vector3Int tile, bool ownTurn, Action<bool> completed) {
            string reason = UnavailableReason(actor, ability, ownTurn);
            if (reason != null) {
                log.Add(reason);
                completed?.Invoke(false);
                yield break;
            }
            var plan = new AbilityPlan(actor, ability);
            if (ability.target == "self")
                target = actor;
            reason = ability.target == "tile"
                ? (IsValidTile(actor, ability, tile) ? null : "Casilla inválida o fuera de alcance.")
                : TargetReason(plan, target);
            if (reason != null || !actor.Movement.SpendAction(plan.Cost)) {
                log.Add(reason ?? "No queda PA.");
                completed?.Invoke(false);
                yield break;
            }

            actor.RecordUse(ability);
            actor.StartCooldown(ability);
            plan.CommitLinkedUses();
            if (ability.modality == "trap") {
                PlaceTrap(plan, tile);
            } else {
                log.Add(actor.DisplayName + " usa " + ability.name + ".");
                yield return Execute(plan, target, tile, null);
            }
            completed?.Invoke(true);
        }

        static string EffectType(AbilityDefinition ability, AbilityEffectDefinition effect) {
            return string.IsNullOrEmpty(effect.effectType) ? ability.effectType : effect.effectType;
        }
    }
}