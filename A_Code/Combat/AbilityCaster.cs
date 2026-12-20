using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public class PlacedTrap {
        public Vector3Int Cell;
        public Combatant Owner;
        public AbilityDefinition Ability;
        public int Damage;
        public int DifficultyClass;
        public string EffectType;
        public string Family;
        public int TriggerRange;
        public bool Area;
    }

    public class AbilityCaster {
        public readonly List<PlacedTrap> Traps = new List<PlacedTrap>();
        public bool Multiplayer;
        readonly HexBoard board;
        readonly List<Combatant> roster;
        readonly CombatLog log;
        readonly Action<Combatant, MoveChoice> move;
        bool hideRoll;

        public AbilityCaster(HexBoard board, List<Combatant> roster, CombatLog log, Action<Combatant, MoveChoice> move) {
            this.board = board;
            this.roster = roster;
            this.log = log;
            this.move = move;
        }

        public int ApplyPeriodic(Combatant target, StatusInstance status) {
            if (target == null || !target.IsAlive)
                return 0;

            StatusEffectDefinition periodic = status.Definition != null ? status.Definition : EffectLibrary.FindStatus(status.Kind);
            if (status.Kind == "hot" || (periodic != null && periodic.periodicHeal)) {
                target.ChangeHealth(status.Magnitude);
                log.Add(target.DisplayName + " recupera " + status.Magnitude + " por " + status.Name + ".");
                return status.Magnitude;
            }

            int taken = Incoming(target, status.Magnitude, status.Family, null, status.EffectType);
            target.ChangeHealth(-taken);
            log.Add(status.Name + " inflige " + taken + " a " + target.DisplayName + ".");
            return taken;
        }

        public string UnavailableReason(Combatant actor, AbilityDefinition ability, bool ownTurn) {
            if (actor == null || ability == null || ability.passive)
                return "Esa habilidad no se activa.";
            if (!actor.IsAlive)
                return actor.DisplayName + " está fuera de combate.";
            if (actor.Statuses.HasRule(status => status.skipsTurn) || actor.Statuses.Has("stun"))
                return actor.DisplayName + " está aturdido.";
            if (!ownTurn && !ability.usableAnyTime)
                return "Solo durante el turno de la ficha.";
            if (actor.CooldownOf(ability) > 0)
                return ability.name + " se reutiliza en " + actor.CooldownOf(ability) + " turnos.";
            if (actor.UsesLeft(ability) <= 0)
                return ability.name + " ya no tiene usos en este combate.";
            if (ownTurn && ability.spendsMovement && actor.Movement.Current <= 0)
                return "No quedan puntos de movimiento.";
            if (IsSilenced(actor, ability))
                return "Silencio bloquea habilidades Psicológicas y Divinas.";
            if ((actor.Statuses.HasRule(status => status.closeRangeOnly) || actor.Statuses.Has("paralyze"))
                && ability.range > CombatRules.CloseRange)
                return "Parálisis: solo habilidades de rango cercano.";
            if ((actor.Statuses.HasRule(status => status.blocksDamageAndHeal) || actor.Statuses.Has("blind"))
                && (ability.baseDamage > 0 || ability.baseHeal > 0))
                return "Ceguera: no puede dañar ni sanar.";
            if (actor.Statuses.HasRule(status => status.blocksStrengthAndDexterity) || actor.Statuses.Has("incapacitate")) {
                AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
                if (attribute == AttributeId.STR || attribute == AttributeId.DEX)
                    return "Incapacitado: no puede usar Fuerza ni Destreza.";
            }

            return null;
        }

        public bool TryCast(Combatant actor, AbilityDefinition ability, Combatant target, Vector3Int tile, bool ownTurn) {
            string reason = UnavailableReason(actor, ability, ownTurn);
            if (reason != null) {
                log.Add(reason);
                return false;
            }

            if (ability.placesTrap || ability.HasStatus("trap"))
                return PlaceTrap(actor, ability, tile, ownTurn);

            if (ability.target == "self" || ability.target == "none")
                target = actor;

            if (ability.target == "enemy" || ability.target == "ally") {
                if (target == null) {
                    log.Add("Elige un objetivo para " + ability.name + ".");
                    return false;
                }

                string targetReason = TargetReason(actor, ability, target);
                if (targetReason != null) {
                    log.Add(targetReason);
                    return false;
                }
            }

            if (ability.name == "Carga")
                StepCloser(actor, target);

            int damagePower = 0;
            int healPower = 0;
            bool failed = false;
            if (ability.baseDamage > 0)
                damagePower = Power(actor, ability, ability.baseDamage, out failed);
            if (!failed && ability.baseHeal > 0)
                healPower = Power(actor, ability, ability.baseHeal, out failed);
            if (ability.baseDamage <= 0 && ability.baseHeal <= 0)
                failed = LogAbilityRoll(actor, ability);

            if (failed) {
                log.Add(ability.name + " falla por un 1 natural.");
                FinishCast(actor, ability, ownTurn);
                return true;
            }

            bool hostile = target != null && target != actor && target.Team != actor.Team;
            bool resisted = hostile && TryResist(actor, target, ability);
            if (resisted) {
                FinishCast(actor, ability, ownTurn);
                return true;
            }

            if (ability.baseDamage > 0 && target != null && target != actor && ability.timing != "periodic")
                Deal(actor, target, ability, damagePower);
            else if (ability.timing == "periodic" && ability.baseDamage > 0 && target != null)
                ApplyOverTime(target, actor, ability, damagePower, "dot");

            if (ability.timing == "hybrid" && ability.baseDamage > 0 && target != null)
                ApplyOverTime(target, actor, ability, Math.Max(1, damagePower / 2), "dot");

            // El registro de una ficha derrotada no recibe más efectos del entorno.
            if (target != null && target != actor && !target.IsAlive) {
                ApplySelfBuff(actor, ability);
                FinishCast(actor, ability, ownTurn);
                return true;
            }

            if (ability.baseHeal > 0 && target != null && ability.timing != "periodic") {
                target.ChangeHealth(healPower);
                log.Add(actor.DisplayName + " sana " + healPower + " a " + target.DisplayName + ".");
                if (target != actor && ability.description.ToLowerInvariant().Contains("y a ti")) {
                    actor.ChangeHealth(healPower);
                    log.Add(actor.DisplayName + " también se sana " + healPower + ".");
                }
            } else if (ability.timing == "periodic" && ability.baseHeal > 0 && target != null) {
                ApplyOverTime(target, actor, ability, healPower, "hot");
            }

            if (ability.cleanses)
                Cleanse(target != null ? target : actor, ability);
            ApplyTags(actor, target, ability);
            ApplySelfBuff(actor, ability);
            FinishCast(actor, ability, ownTurn);
            ApplyGrantedStates(actor, target, ability);
            return true;
        }

        public void TriggerTraps(Combatant mover) {
            for (int i = Traps.Count - 1; i >= 0; i--) {
                PlacedTrap trap = Traps[i];
                if (trap.Owner == null || !trap.Owner.IsAlive || trap.Owner.Team == mover.Team)
                    continue;
                if (HexCoordinates.Distance(trap.Cell, mover.Cell) > trap.TriggerRange)
                    continue;

                ResolveTrap(trap, mover);
                Traps.RemoveAt(i);
            }
        }

        public void ExpireSourceTurns(Combatant source) {
            for (int i = 0; i < roster.Count; i++) {
                List<StatusInstance> expired = roster[i].Statuses.ExpireFromSource(source);
                for (int e = 0; e < expired.Count; e++) {
                    roster[i].NotifyStatusEnded(expired[e]);
                    log.Add(expired[e].Name + " se disipa en " + roster[i].DisplayName + ".");
                }
            }
        }

        public bool TrapVisibleTo(PlacedTrap trap, TeamId viewer) {
            if (trap == null || trap.Owner == null)
                return false;
            if (!Multiplayer)
                return true;
            return trap.Owner.Team == viewer;
        }

        public void Cleanse(Combatant target, AbilityDefinition ability) {
            if (target == null)
                return;

            bool skipOffensive = ability != null && ability.cleanseSkipOffensive;
            List<StatusInstance> removed = target.Statuses.Cleanse(true, skipOffensive);
            for (int i = 0; i < removed.Count; i++)
                target.NotifyStatusEnded(removed[i]);
            log.Add(target.DisplayName + " limpia " + removed.Count + " efectos negativos.");
        }

        bool PlaceTrap(Combatant actor, AbilityDefinition ability, Vector3Int tile, bool ownTurn) {
            int range = TrapPlaceRange(actor, ability);
            bool hasTile = board.GetHexTile(tile) != null;
            int distance = HexCoordinates.Distance(actor.Cell, tile);
            if (!hasTile || distance > range) {
                LogPlacement(actor, "La trampa tiene que caer en una casilla al alcance.");
                return false;
            }

            for (int i = 0; i < Traps.Count; i++) {
                if (Traps[i].Cell == tile) {
                    LogPlacement(actor, "Esa casilla ya tiene una trampa.");
                    return false;
                }
            }

            bool failed = false;
            hideRoll = Multiplayer;
            int damage = ability.baseDamage > 0 ? Power(actor, ability, ability.baseDamage, out failed) : 0;
            if (ability.baseDamage <= 0)
                failed = LogAbilityRoll(actor, ability);
            hideRoll = false;
            if (failed) {
                LogPlacement(actor, ability.name + " falla por un 1 natural.");
                FinishCast(actor, ability, ownTurn);
                if (Multiplayer)
                    LogSkippedTurn(actor);
                return true;
            }

            AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
            SpellDifficultyParts difficulty = CombatMath.ReadSpellDifficultyParts(actor.Attributes, attribute, CombatRules.CompetenceDieSides);
            Traps.Add(new PlacedTrap {
                Cell = tile,
                Owner = actor,
                Ability = ability,
                Damage = damage,
                DifficultyClass = difficulty.DifficultyClass,
                EffectType = ability.effectType,
                Family = ability.FamilyId,
                TriggerRange = TrapTriggerRange(actor, ability),
                Area = ability.trapArea
            });

            if (Multiplayer) {
                log.AddFor(actor.Team, actor.DisplayName + " asigna " + ability.name + " a la casilla.");
                TeamId other = actor.Team == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
                log.AddFor(other, actor.DisplayName + " saltó el turno.");
            } else {
                log.Add(actor.DisplayName + " coloca " + ability.name + ".");
            }

            FinishCast(actor, ability, ownTurn);
            return true;
        }

        void ResolveTrap(PlacedTrap trap, Combatant mover) {
            AbilityDefinition ability = trap.Ability;
            var victims = new List<Combatant>();
            if (trap.Area) {
                for (int i = 0; i < roster.Count; i++) {
                    Combatant other = roster[i];
                    if (!other.IsAlive)
                        continue;
                    if (HexCoordinates.Distance(trap.Cell, other.Cell) <= trap.TriggerRange)
                        victims.Add(other);
                }
            } else {
                victims.Add(mover);
            }

            for (int i = 0; i < victims.Count; i++) {
                Combatant victim = victims[i];
                if (ability != null && TryResist(trap.Owner, victim, ability, trap.DifficultyClass))
                    continue;

                int taken = Incoming(victim, trap.Damage, trap.Family, ability, trap.EffectType);
                victim.ChangeHealth(-taken);
                log.Add("La trampa de " + trap.Owner.DisplayName + " inflige " + taken + " a " + victim.DisplayName + ".");
                if (ability != null)
                    ApplyTags(trap.Owner, victim, ability);
            }
        }

        bool TryResist(Combatant actor, Combatant target, AbilityDefinition ability) {
            AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
            SpellDifficultyParts difficulty = CombatMath.ReadSpellDifficultyParts(actor.Attributes, attribute, CombatRules.CompetenceDieSides);
            return TryResist(actor, target, ability, difficulty.DifficultyClass);
        }

        bool TryResist(Combatant actor, Combatant target, AbilityDefinition ability, int difficultyClass) {
            if (target == null || ability == null)
                return false;
            if (ability.baseDamage <= 0 && (ability.statuses == null || ability.statuses.Length == 0) && !ability.placesTrap)
                return false;

            AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
            if (!CombatMath.CanAttemptSave(target.Attributes, attribute))
                return false;

            bool inspired = target.HasInspiration;
            int blessing = target.HasBlessing ? CombatRules.BlessingSaveBonus : 0;
            SaveResult save = CombatMath.RollSavingThrow(
                target.Attributes,
                attribute,
                difficultyClass,
                CombatRules.CompetenceDieSides,
                blessing,
                inspired);
            log.Add(DescribeSave(target, ability, save));
            return save.Success;
        }

        void FinishCast(Combatant actor, AbilityDefinition ability, bool ownTurn) {
            actor.RecordUse(ability);
            actor.StartCooldown(ability);
            if (ownTurn && ability.spendsMovement)
                actor.Movement.SpendAll();
            SpendSupport(actor);
        }

        // La siguiente habilidad gasta Bendición e Inspiración.
        void SpendSupport(Combatant actor) {
            if (actor == null)
                return;
            bool blessing = actor.ConsumeBlessing();
            bool inspiration = actor.ConsumeInspiration();
            if (blessing)
                log.Add(actor.DisplayName + " gasta Bendición.");
            if (inspiration)
                log.Add(actor.DisplayName + " gasta Inspiración.");
        }

        void StepCloser(Combatant actor, Combatant target) {
            if (target == null || !actor.Movement.CanWalk())
                return;

            Vector3Int best = actor.Cell;
            int bestDistance = HexCoordinates.Distance(actor.Cell, target.Cell);
            foreach (Vector3Int neighbor in board.Neighbors(actor.Cell)) {
                if (!board.IsTileAvailable(neighbor))
                    continue;
                int distance = HexCoordinates.Distance(neighbor, target.Cell);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = neighbor;
                }
            }

            if (best == actor.Cell)
                return;

            bool locked = MoveValidator.IsInEnemyControl(board, roster, actor, best);
            int pointsAfter = actor.Movement.Current - 1;
            if (locked && pointsAfter >= 1)
                pointsAfter = 1;

            move(actor, new MoveChoice { Cell = best, PointsAfter = pointsAfter, AbilityLocked = locked });
        }

        void Deal(Combatant actor, Combatant target, AbilityDefinition ability, int amount) {
            int taken = Incoming(target, amount, ability.FamilyId, ability, ability.effectType);
            target.ChangeHealth(-taken);
            log.Add(actor.DisplayName + " usa " + ability.name + " (" + ability.effectType + "): " + taken + " a " + target.DisplayName + ".");
            if (!target.IsAlive || !ability.HasStatus("push"))
                return;

            Vector3Int landing = PushCell(actor.Cell, target.Cell);
            if (landing == target.Cell) {
                float bonus = ability.modifier > 0f ? ability.modifier : 0.5f;
                int extra = Incoming(target, (int)Math.Round(taken * bonus), ability.FamilyId, ability, ability.effectType);
                target.ChangeHealth(-extra);
                log.Add("Sin espacio para empujar. Daño adicional: " + extra + ".");
                return;
            }

            target.Piece.MoveTo(landing);
            log.Add(target.DisplayName + " retrocede una casilla.");
            TriggerTraps(target);
        }

        Vector3Int PushCell(Vector3Int from, Vector3Int target) {
            Vector3Int best = target;
            int bestDistance = HexCoordinates.Distance(from, target);
            foreach (Vector3Int neighbor in board.Neighbors(target)) {
                if (!board.IsTileAvailable(neighbor))
                    continue;
                int distance = HexCoordinates.Distance(from, neighbor);
                if (distance > bestDistance) {
                    bestDistance = distance;
                    best = neighbor;
                }
            }

            return best;
        }

        void ApplyTags(Combatant actor, Combatant target, AbilityDefinition ability) {
            if (target == null || ability.statuses == null)
                return;

            int turns = DurationOf(ability);
            for (int i = 0; i < ability.statuses.Length; i++) {
                string status = ability.statuses[i];
                if (status == "push" || status == "trap")
                    continue;
                StatusEffectDefinition definition = EffectLibrary.FindStatus(status);
                target.Statuses.Apply(new StatusInstance {
                    Name = ability.name + ":" + status,
                    Kind = definition != null ? definition.id : status,
                    Remaining = turns,
                    Magnitude = 0,
                    EffectType = ability.effectType,
                    Family = ability.FamilyId,
                    Source = actor,
                    Definition = definition,
                    SourceAbilityId = ability.id,
                    UntilSourceNextTurn = ability.untilSourceNextTurn,
                    StartsCooldownOnExpire = ability.cooldownStartsOnExpire
                });
                string label = definition != null ? definition.displayName : status;
                log.Add(target.DisplayName + " recibe " + label + DurationLabel(ability, turns) + ".");
                if (definition != null && definition.instantExecute && target.IsAlive) {
                    target.ChangeHealth(-target.Health);
                    log.Add(target.DisplayName + " queda en 0 de vida por Ejecución.");
                }
            }
        }

        void ApplySelfBuff(Combatant actor, AbilityDefinition ability) {
            if (ability.target != "self" || ability.baseDamage > 0 || ability.baseHeal > 0 || ability.cleanses)
                return;

            string description = ability.description.ToLowerInvariant();
            int turns = DurationOf(ability);
            if (description.Contains("esquiv")) {
                ApplyKind(actor, ability, "dodge", turns, 0);
                log.Add(actor.DisplayName + " esquivará el siguiente ataque.");
            } else if (description.Contains("bloque") || description.Contains("reduces el daño")) {
                ApplyKind(actor, ability, "guard", turns, 50);
                log.Add(actor.DisplayName + " reduce el siguiente daño a la mitad.");
            } else if (description.Contains("aumenta") && description.Contains("daño")) {
                int percent = ability.modifier > 0f ? (int)Math.Round(ability.modifier * 100f) : 25;
                ApplyKind(actor, ability, "damageUp", turns, percent);
                log.Add(actor.DisplayName + " gana +" + percent + "% de daño por " + turns + " turnos.");
            } else {
                log.Add(actor.DisplayName + " usa " + ability.name + ". " + ability.description);
            }
        }

        void ApplyGrantedStates(Combatant actor, Combatant target, AbilityDefinition ability) {
            Combatant receiver = target != null ? target : actor;
            if (ability.grantsInspiration)
                receiver.GrantInspiration();
            if (ability.appliesBlessing)
                receiver.GrantBlessing();
        }

        static void ApplyKind(Combatant actor, AbilityDefinition ability, string kind, int turns, int magnitude) {
            StatusEffectDefinition definition = EffectLibrary.FindStatus(kind);
            actor.Statuses.Apply(new StatusInstance {
                Name = ability.name,
                Kind = definition != null ? definition.id : kind,
                Remaining = turns,
                Magnitude = magnitude,
                EffectType = ability.effectType,
                Family = ability.FamilyId,
                Source = actor,
                Definition = definition,
                SourceAbilityId = ability.id,
                UntilSourceNextTurn = ability.untilSourceNextTurn,
                StartsCooldownOnExpire = ability.cooldownStartsOnExpire
            });
        }

        void ApplyOverTime(Combatant target, Combatant source, AbilityDefinition ability, int magnitude, string kind) {
            int turns = ability.duration > 0 ? ability.duration : 2;
            if (kind == "dot" && ability.Effect != null) {
                if (ability.Effect.appliesBleed)
                    kind = "bleed";
                else if (ability.Effect.appliesPoison)
                    kind = "poison";
            }

            StatusEffectDefinition definition = EffectLibrary.FindStatus(kind);
            target.Statuses.Apply(new StatusInstance {
                Name = ability.name,
                Kind = definition != null ? definition.id : kind,
                Remaining = turns,
                Magnitude = Math.Max(1, magnitude),
                EffectType = ability.effectType,
                Family = ability.FamilyId,
                Source = source,
                Definition = definition,
                SourceAbilityId = ability.id,
                UntilSourceNextTurn = ability.untilSourceNextTurn,
                StartsCooldownOnExpire = ability.cooldownStartsOnExpire
            });
            log.Add(ability.name + " queda activo por " + turns + " turnos.");
        }

        int Power(Combatant actor, AbilityDefinition ability, int skillPower, out bool failed) {
            AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
            bool inspired = actor.HasInspiration;
            int blessing = actor.HasBlessing ? CombatRules.BlessingSaveBonus : 0;
            StrikeResult roll = CombatMath.RollStrike(actor.Attributes, attribute, skillPower, CombatRules.CompetenceDieSides, inspired, blessing);
            failed = roll.CriticalFailure;
            int power = roll.Total;
            LogRoll(actor, DescribeRoll(ability.name, roll));

            StatusInstance bonus = actor.Statuses.FindRule(status => status.outgoingDamagePercent != 0);
            if (bonus == null)
                bonus = actor.Statuses.Find("damageUp");
            if (bonus != null && ability.baseDamage > 0) {
                int percent = bonus.Magnitude;
                if (percent == 0 && bonus.Definition != null)
                    percent = bonus.Definition.outgoingDamagePercent;
                power = power * (100 + percent) / 100;
            }

            return Math.Max(0, power);
        }

        bool LogAbilityRoll(Combatant actor, AbilityDefinition ability) {
            AttributeId attribute = CombatRules.ParseAttribute(ability.attribute);
            bool inspired = actor.HasInspiration;
            int blessing = actor.HasBlessing ? CombatRules.BlessingSaveBonus : 0;
            StrikeResult roll = CombatMath.RollStrike(actor.Attributes, attribute, 0, CombatRules.CompetenceDieSides, inspired, blessing);
            LogRoll(actor, DescribeRoll(ability.name, roll));
            return roll.CriticalFailure;
        }

        // En PvP la tirada y el aviso de la trampa solo los ve el equipo que la coloca.
        void LogRoll(Combatant actor, string text) {
            if (hideRoll && Multiplayer && actor != null)
                log.AddFor(actor.Team, text);
            else
                log.Add(text);
        }

        void LogPlacement(Combatant actor, string text) {
            if (Multiplayer && actor != null)
                log.AddFor(actor.Team, text);
            else
                log.Add(text);
        }

        void LogSkippedTurn(Combatant actor) {
            TeamId other = actor.Team == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
            log.AddFor(other, actor.DisplayName + " saltó el turno.");
        }

        static string DescribeRoll(string abilityName, StrikeResult roll) {
            string text = abilityName + ": d20=" + roll.D20
                + ", efectividad " + CombatMath.Effectiveness(roll.D20).ToString("0.0");
            if (roll.Competent)
                text += ", competencia d" + CombatRules.CompetenceDieSides + "=" + roll.CompetenceDie
                    + ", modificador " + roll.Modifier;
            if (roll.BlessingBonus != 0)
                text += ", bendición +" + roll.BlessingBonus;
            if (roll.InspirationDie != 0)
                text += ", inspiración +" + roll.InspirationDie;
            if (roll.CriticalFailure)
                text += ", fallo crítico";
            else if (roll.CriticalSuccess)
                text += ", acierto crítico";
            return text + ", resultado " + roll.Total + ".";
        }

        static string DescribeSave(Combatant target, AbilityDefinition ability, SaveResult save) {
            string text = target.DisplayName + " salva contra " + ability.name
                + ": d20=" + save.D20 + ", modificador " + save.Modifier;
            if (save.Competent)
                text += ", competencia " + save.CompetenceDie;
            if (save.BlessingBonus != 0)
                text += ", bendición +" + save.BlessingBonus;
            if (save.InspirationDie != 0)
                text += ", inspiración +" + save.InspirationDie;
            if (save.CriticalFailure)
                text += ", fallo crítico";
            else if (save.CriticalSuccess)
                text += ", acierto crítico";
            text += ", total " + save.Total + " contra CD " + save.DifficultyClass;
            return text + (save.Success ? ". Resiste el efecto." : ". No resiste.");
        }

        int Incoming(Combatant defender, int amount, string family, AbilityDefinition ability) {
            string effectType = ability != null ? ability.effectType : null;
            return Incoming(defender, amount, family, ability, effectType);
        }

        int Incoming(Combatant defender, int amount, string family, AbilityDefinition ability, string effectType) {
            if (amount <= 0)
                return 0;

            StatusInstance shield = defender.Statuses.FindRule(status => status.absorbsDamage);
            if (shield != null && shield.Magnitude > 0) {
                int absorbed = Math.Min(amount, shield.Magnitude);
                shield.Magnitude -= absorbed;
                amount -= absorbed;
                log.Add(defender.DisplayName + " absorbe " + absorbed + " con el escudo.");
                if (shield.Magnitude <= 0)
                    defender.Statuses.Remove(shield);
                if (amount <= 0)
                    return 0;
            }

            StatusInstance dodge = defender.Statuses.FindRule(status => status.dodgesNextHit);
            if (dodge == null)
                dodge = defender.Statuses.Find("dodge");
            if (dodge != null) {
                defender.Statuses.Remove(dodge);
                return 0;
            }

            StatusInstance guard = defender.Statuses.FindRule(status => status.damageReductionPercent > 0);
            if (guard == null)
                guard = defender.Statuses.Find("guard");
            if (guard != null) {
                int percent = guard.Magnitude > 0 ? guard.Magnitude : guard.Definition != null ? guard.Definition.damageReductionPercent : 50;
                amount = amount * (100 - percent) / 100;
                if (guard.Definition == null || guard.Definition.consumedOnTrigger)
                    defender.Statuses.Remove(guard);
            }

            EffectTypeDefinition type = ability != null && ability.Effect != null
                ? ability.Effect
                : EffectLibrary.FindType(effectType);
            amount = MitigateFamily(defender, amount, family, type);
            return MitigateExactType(defender, amount, type);
        }

        // RES mitiga lo físico y DES mitiga lo mágico. Los derivados heredan esa familia.
        // Químico pertenece a las dos, así que recibe ambas mitigaciones de familia.
        int MitigateFamily(Combatant defender, int amount, string family, EffectTypeDefinition type) {
            bool physical = type != null ? type.BelongsToPhysical : family == "physical";
            bool magical = type != null ? type.BelongsToMagical : family == "magical";
            if (!physical && !magical) {
                EffectFamilyDefinition resolved = EffectLibrary.FindFamily(family);
                if (resolved != null && resolved.usesMitigation)
                    return CombatMath.Mitigate(amount, defender.Attributes[(int)resolved.mitigationAttribute]);
                return amount;
            }

            if (physical)
                amount = CombatMath.Mitigate(amount, defender.Attributes[(int)AttributeId.RES]);
            if (magical)
                amount = CombatMath.Mitigate(amount, defender.Attributes[(int)AttributeId.DEX]);
            return amount;
        }

        // La resistencia de tipo no sube al padre ni baja a un derivado.
        int MitigateExactType(Combatant defender, int amount, EffectTypeDefinition type) {
            if (type == null || amount <= 0)
                return amount;

            int resistance = defender.ResistanceOf(type);
            if (resistance <= 0)
                return amount;

            int mitigated = CombatMath.MitigateType(amount, resistance);
            if (mitigated < amount)
                log.Add(defender.DisplayName + " amortigua " + type.ResolvedType.displayName + " con resistencia " + resistance + ".");
            return mitigated;
        }

        string TargetReason(Combatant actor, AbilityDefinition ability, Combatant target) {
            if (!target.IsAlive)
                return "El objetivo ya no puede recibir la habilidad.";
            bool enemy = ability.target == "enemy";
            if (enemy && target.Team == actor.Team)
                return "Esa habilidad pide un enemigo.";
            if (!enemy && target.Team != actor.Team)
                return "Esa habilidad pide un aliado.";

            StatusInstance taunt = actor.Statuses.FindRule(status => status.forcesTargetToSource);
            if (taunt == null)
                taunt = actor.Statuses.Find("taunt");
            if (enemy && taunt != null && taunt.Source != null && taunt.Source != target)
                return "Provocado: debe actuar contra " + taunt.Source.DisplayName + ".";
            int range = ability.name == "Carga" ? ability.range + 1 : Math.Max(0, ability.range);
            if (!MoveValidator.InAbilityRange(board, actor, target.Cell, range))
                return "Fuera de alcance.";
            return null;
        }

        static bool IsSilenced(Combatant actor, AbilityDefinition ability) {
            if (!actor.Statuses.HasRule(status => status.blocksSilencedAbilities) && !actor.Statuses.Has("silence"))
                return false;
            if (ability.BlockedBySilence)
                return true;
            if (ability.Effect != null)
                return false;
            string effect = ability.effectType != null ? ability.effectType.ToLowerInvariant() : "";
            return effect.Contains("psicol") || effect.Contains("divin");
        }

        static int DurationOf(AbilityDefinition ability) {
            if (ability.untilSourceNextTurn)
                return 1;
            if (ability.indefinite)
                return CombatRules.IndefiniteDuration;
            return ability.duration > 0 ? ability.duration : 1;
        }

        static string DurationLabel(AbilityDefinition ability, int turns) {
            if (ability.untilSourceNextTurn)
                return " hasta el siguiente turno del origen";
            if (ability.indefinite || turns == CombatRules.IndefiniteDuration)
                return " de forma indefinida";
            return " (" + turns + " turnos)";
        }

        int TrapPlaceRange(Combatant actor, AbilityDefinition ability) {
            if (HasPassive(actor, "maestro trampero"))
                return CombatRules.FarRange;
            return Math.Max(1, ability.range);
        }

        int TrapTriggerRange(Combatant actor, AbilityDefinition ability) {
            if (HasPassive(actor, "mecanismo sensible"))
                return CombatRules.FarRange;
            return ability.trapTriggerRange > 0 ? ability.trapTriggerRange : CombatRules.CloseRange;
        }

        static bool HasPassive(Combatant actor, string name) {
            for (int i = 0; i < actor.Known.Count; i++) {
                AbilityDefinition ability = actor.Known[i];
                if (ability.passive && ability.name.ToLowerInvariant().Contains(name))
                    return true;
            }

            return false;
        }
    }
}
