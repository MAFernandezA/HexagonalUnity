using System;

namespace HexCombat {
    // Resultado de una habilidad que ya incorporó d20 y, si aplica, competencia.
    public sealed class StrikeResult {
        public int Total;
        public int Attribute;
        public int SkillPower;
        public int D20;
        public bool Competent;
        public int CompetenceDie;
        public int Modifier;
        public int BlessingBonus;
        public int InspirationDie;
        public bool CriticalFailure;
        public bool CriticalSuccess;
    }

    // Resultado de una salvación al recibir daño o un estado.
    public sealed class SaveResult {
        public int Total;
        public int D20;
        public int Modifier;
        public bool Competent;
        public int CompetenceDie;
        public bool Success;
        public int DifficultyClass;
        public int BlessingBonus;
        public int InspirationDie;
        public bool CriticalFailure;
        public bool CriticalSuccess;
    }

    // Partes de la CD de hechizo: CD_H = 10 + M + C.
    public sealed class SpellDifficultyParts {
        public int AttributeModifier;
        public int CompetenceDie;
        public bool Competent;
        public int DifficultyClass;
    }

    public static class CombatMath {
        // Modificador del manual: se trunca (Atributo - 10) / 2.
        public static int Modifier(int attribute) {
            return (int)Math.Floor((attribute - 10) / 2.0);
        }

        // Competente si el atributo usado es el más alto, sin contar HP.
        public static bool IsCompetent(int[] attributes, AttributeId used) {
            int value = attributes[(int)used];
            for (int i = 0; i < attributes.Length; i++) {
                if (i == (int)AttributeId.HP)
                    continue;
                if (attributes[i] > value)
                    return false;
            }

            return true;
        }

        // Efectividad del manual: d20 / 10, de 10% a 200%.
        public static float Effectiveness(int d20) {
            int clamped = d20 < 1 ? 1 : d20 > 20 ? 20 : d20;
            return clamped / 10f;
        }

        // (Atributo + poder) * (d20 / 10) + modificador + dado de competencia.
        // El ejemplo del manual con STR 20, poder 10, d20 14 y d4 3 da 50,
        // porque el modificador de 20 es +5.
        public static int Strike(int attribute, int skillPower, int d20, bool competent, int competenceDie) {
            int scaled = (attribute + skillPower) * d20 / 10;
            if (!competent)
                return Math.Max(0, scaled);
            return Math.Max(0, scaled + Modifier(attribute) + competenceDie);
        }

        // Tirada real de una habilidad de combate.
        public static StrikeResult RollStrike(int[] attributes, AttributeId used, int skillPower) {
            return RollStrike(attributes, used, skillPower, CombatRules.CompetenceDieSides, false, 0);
        }

        // Misma tirada, con el dado de competencia que elija la magnitud de la acción.
        public static StrikeResult RollStrike(int[] attributes, AttributeId used, int skillPower, int competenceSides) {
            return RollStrike(attributes, used, skillPower, competenceSides, false, 0);
        }

        // Bendición e Inspiración se suman al resultado de la habilidad.
        // El d6 de Inspiración ya trae la mejora de balance.
        public static StrikeResult RollStrike(int[] attributes, AttributeId used, int skillPower, int competenceSides, bool inspired, int blessingBonus) {
            int attribute = attributes[(int)used];
            bool competent = used != AttributeId.HP && IsCompetent(attributes, used);
            DiceRoll d20 = Dice.RollD20();
            int competenceDie = competent ? Dice.Roll(1, competenceSides).Total : 0;
            int total = Strike(attribute, skillPower, d20.Total, competent, competenceDie);
            if (blessingBonus != 0)
                total = ApplyBlessing(total, blessingBonus);
            int inspirationDie = 0;
            if (inspired) {
                inspirationDie = ImproveInspiration(Dice.Roll(1, CombatRules.InspirationDieSides).Total);
                total = ApplyInspiration(total, inspirationDie);
            }
            total = ApplyCriticalStrike(total, d20.IsNaturalOne, d20.IsNaturalTwenty);

            return new StrikeResult {
                Total = total,
                Attribute = attribute,
                SkillPower = skillPower,
                D20 = d20.Total,
                Competent = competent,
                CompetenceDie = competenceDie,
                Modifier = competent ? Modifier(attribute) : 0,
                BlessingBonus = blessingBonus,
                InspirationDie = inspirationDie,
                CriticalFailure = d20.IsNaturalOne,
                CriticalSuccess = d20.IsNaturalTwenty
            };
        }

        // Criterio de DM: un 1 anula el resultado y un 20 lo duplica.
        public static int ApplyCriticalStrike(int total, bool criticalFailure, bool criticalSuccess) {
            if (criticalFailure)
                return 0;
            if (criticalSuccess)
                return Math.Max(0, total * CombatRules.CriticalSuccessMultiplier);
            return Math.Max(0, total);
        }

        // La resistencia de tipo solo amortigua su propio tipo, ya resuelto.
        // Natural no amortigua Divino ni el padre Mágico. Físico no amortigua Sangrado.
        // Químico es la excepción: también cede si hay resistencia física y mágica a la vez.
        public static bool TypeResistanceApplies(EffectTypeDefinition damageType, string resistanceTypeId) {
            return damageType != null && damageType.MatchesResistance(resistanceTypeId);
        }

        public static bool FamilyMitigates(int resistanceStat) {
            if (resistanceStat <= 0)
                return false;
            return 0.2 * Math.Log(resistanceStat) - 0.4 > 0;
        }

        // Químico se amortigua con su resistencia propia, o con física y mágica juntas.
        // Si solo existe una de las dos familias, esa resistencia no basta.
        public static int ChemicalResistance(int chemical, int physical, int magical) {
            int dual = physical > 0 && magical > 0 ? Math.Min(physical, magical) : 0;
            return Math.Max(Math.Max(0, chemical), dual);
        }

        // Misma curva que RES y DES. Un valor 0 deja el daño intacto.
        public static int MitigateType(int amount, int resistanceStat) {
            return Mitigate(amount, resistanceStat);
        }

        // 0.2 * Ln(stat) - 0.4. RES mitiga físico; DEX mitiga mágico.
        public static int Mitigate(int amount, int resistanceStat) {
            if (amount <= 0)
                return 0;
            if (resistanceStat <= 0)
                return amount;

            double reduction = 0.2 * Math.Log(resistanceStat) - 0.4;
            if (reduction < 0)
                reduction = 0;
            if (reduction > 0.75)
                reduction = 0.75;
            return Math.Max(0, (int)Math.Round(amount * (1.0 - reduction)));
        }

        public static int PlayerHealth(int level, int resilience, int averageDie, int maxDie) {
            return level * (averageDie + resilience) + maxDie + resilience;
        }

        // Bolsa de vida enemiga del manual. Todavía no reparte esa vida en combate.
        // Uso futuro: encuentros con enemigos de nivel, no fichas de jugador.
        public static int EnemyHealthPool(int encounterLevel, int playerCount, int averageDie, int highestResilience) {
            return encounterLevel * Math.Max(1, playerCount) * (averageDie + highestResilience);
        }

        // Reparte la bolsa enemiga en partes iguales.
        // Uso futuro: cuando el DM coloque enemigos con la fórmula de encuentro.
        public static int SplitEnemyHealth(int pool, int enemyCount) {
            return pool / Math.Max(1, enemyCount);
        }

        // Tirada de competencia fuera de una habilidad: modificador + dado de magnitud.
        // Uso futuro: exploración, cerraduras, investigación y otras pruebas.
        public static int CompetenceCheck(int attribute, int competenceDie) {
            return Modifier(attribute) + competenceDie;
        }

        // Tira el dado de magnitud y suma el modificador.
        // Uso futuro: pruebas de exploración cuando esas acciones existan.
        public static int RollCompetenceCheck(int attribute, int competenceSides) {
            return CompetenceCheck(attribute, Dice.Roll(1, competenceSides).Total);
        }

        // Salvación del manual: d20 + modificador + competencia si el atributo es el principal.
        public static int SavingThrow(int d20, int attribute, bool competent, int competenceDie) {
            int total = d20 + Modifier(attribute);
            if (competent)
                total += competenceDie;
            return total;
        }

        // El manual permite salvar si el atributo del efecto es el más alto del personaje.
        public static bool CanAttemptSave(int[] attributes, AttributeId effectAttribute) {
            return effectAttribute != AttributeId.HP && IsCompetent(attributes, effectAttribute);
        }

        // Tira la salvación y la compara con la CD.
        public static SaveResult RollSavingThrow(int[] attributes, AttributeId effectAttribute, int difficultyClass, int competenceSides) {
            return RollSavingThrow(attributes, effectAttribute, difficultyClass, competenceSides, 0, false);
        }

        // Bendición e Inspiración se suman antes de comparar con la CD.
        // Un 1 natural falla la salvación y un 20 natural la supera, como criterio de DM.
        public static SaveResult RollSavingThrow(int[] attributes, AttributeId effectAttribute, int difficultyClass, int competenceSides, int blessingBonus, bool inspired) {
            bool competent = CanAttemptSave(attributes, effectAttribute);
            DiceRoll d20 = Dice.RollD20();
            int competenceDie = competent ? Dice.Roll(1, competenceSides).Total : 0;
            int attribute = attributes[(int)effectAttribute];
            int total = SavingThrow(d20.Total, attribute, competent, competenceDie);
            if (blessingBonus != 0)
                total = ApplyBlessing(total, blessingBonus);
            int inspirationDie = 0;
            if (inspired) {
                inspirationDie = ImproveInspiration(Dice.Roll(1, CombatRules.InspirationDieSides).Total);
                total = ApplyInspiration(total, inspirationDie);
            }

            bool success = MeetsDifficulty(total, difficultyClass);
            if (d20.IsNaturalOne)
                success = false;
            else if (d20.IsNaturalTwenty)
                success = true;

            return new SaveResult {
                Total = total,
                D20 = d20.Total,
                Modifier = Modifier(attribute),
                Competent = competent,
                CompetenceDie = competenceDie,
                DifficultyClass = difficultyClass,
                BlessingBonus = blessingBonus,
                InspirationDie = inspirationDie,
                CriticalFailure = d20.IsNaturalOne,
                CriticalSuccess = d20.IsNaturalTwenty,
                Success = success
            };
        }

        // La salvación resiste si iguala o supera la Clase de Dificultad.
        public static bool MeetsDifficulty(int roll, int difficultyClass) {
            return roll >= difficultyClass;
        }

        // CD de hechizo recuperada del manual: CD_H = 10 + M + C.
        // C solo entra si el atributo de la habilidad es el más alto del lanzador.
        public static int SpellDifficulty(int attributeModifier, bool competent, int competenceDie) {
            int difficulty = CombatRules.SpellDifficultyBase + attributeModifier;
            if (competent)
                difficulty += competenceDie;
            return Math.Max(0, difficulty);
        }

        // Conserva la CD ya calculada por quien llama, por si una habilidad trae un valor fijo.
        public static int SpellDifficulty(int preparedDifficultyClass) {
            return Math.Max(0, preparedDifficultyClass);
        }

        // Tira la competencia del lanzador y arma la CD de su habilidad.
        public static SpellDifficultyParts ReadSpellDifficultyParts(int[] attributes, AttributeId used, int competenceSides) {
            bool competent = used != AttributeId.HP && IsCompetent(attributes, used);
            int competenceDie = competent ? Dice.Roll(1, competenceSides).Total : 0;
            int modifier = Modifier(attributes[(int)used]);
            return new SpellDifficultyParts {
                AttributeModifier = modifier,
                Competent = competent,
                CompetenceDie = competenceDie,
                DifficultyClass = SpellDifficulty(modifier, competent, competenceDie)
            };
        }

        // Inspiración: suma un dado extra a la tirada que se va a mejorar.
        public static int ApplyInspiration(int roll, int inspirationDie) {
            return roll + inspirationDie;
        }

        // El d6 de Inspiración era el aporte más alto. Sube un 20% y se redondea.
        public static int ImproveInspiration(int inspirationDie) {
            return (int)Math.Round(inspirationDie * (100 + CombatRules.InspirationImprovePercent) / 100.0);
        }

        // Desmoralización: resta un dado a la siguiente tirada.
        // Uso futuro: castigo o estado que perjudique salvación, ataque o habilidad.
        public static int ApplyDemoralization(int roll, int demoralizationDie) {
            return roll - demoralizationDie;
        }

        // Bendición mejora la habilidad y la salvación. El bono vive en CombatRules.BlessingSaveBonus.
        public static int ApplyBlessing(int total, int blessingBonus) {
            return total + blessingBonus;
        }

        // Vida propia del esbirro: el manual la calcula con el poder de la invocación,
        // no con la bolsa de vida del encuentro. Todavía no está asignada a una habilidad.
        public static int MinionHealth(int summonPower) {
            return Math.Max(CombatRules.MinimumMinionHealth, summonPower);
        }

        // Vida con la que vuelve un aliado resucitado.
        // Uso futuro: habilidades de resurrección. Todavía no está asignada a Levantamiento.
        public static int ReviveHealth(int maxHealth, int revivePower) {
            int health = revivePower > 0 ? revivePower : Math.Max(1, maxHealth / 2);
            if (health > maxHealth)
                health = maxHealth;
            return Math.Max(1, health);
        }

        // Iniciativa de las notas: 1d6 + modificador de rol.
        // El seguimiento conserva el bloque de equipo y el +8 del Bardo.
        public static int RollInitiative(Role role, out int die) {
            die = Dice.Roll(1, CombatRules.InitiativeDieSides).Total;
            return die + CombatRules.Initiative(role);
        }

        public static bool SelfCheck() {
            bool modifiers = Modifier(1) == -5
                && Modifier(9) == -1
                && Modifier(10) == 0
                && Modifier(12) == 1
                && Modifier(20) == 5;
            bool strike = Strike(20, 10, 14, true, 3) == 50;
            bool health = PlayerHealth(8, 14, 6, 10) == 184;
            bool save = SavingThrow(12, 18, true, 6) == 22;
            bool difficulty = MeetsDifficulty(22, 22) && !MeetsDifficulty(21, 22);
            bool enemyHealth = SplitEnemyHealth(EnemyHealthPool(10, 4, 8, 28), 2) == 720;
            bool competence = CompetenceCheck(20, 3) == 8;
            bool blessing = ApplyBlessing(22, CombatRules.BlessingSaveBonus) == 25
                && ImproveInspiration(5) == 6
                && ImproveInspiration(1) == 1;
            bool spellDc = SpellDifficulty(5, true, 3) == 18 && SpellDifficulty(4, false, 6) == 14;
            bool minion = MinionHealth(12) == 12;
            bool revive = ReviveHealth(40, 0) == 20;
            EffectTypeDefinition nature = EffectLibrary.FindType("natural");
            EffectTypeDefinition magic = EffectLibrary.FindType("magico");
            EffectTypeDefinition divine = EffectLibrary.FindType("divino");
            bool typed = nature != null && magic != null && divine != null
                && TypeResistanceApplies(nature, "natural")
                && !TypeResistanceApplies(nature, "magico")
                && !TypeResistanceApplies(nature, "divino")
                && !TypeResistanceApplies(magic, "natural")
                && nature.BelongsToMagical
                && !nature.BelongsToPhysical;
            EffectTypeDefinition chemical = EffectLibrary.FindType("quimico");
            EffectTypeDefinition poison = EffectLibrary.FindType("veneno");
            bool chemicalRule = chemical != null && poison != null
                && chemical.BelongsToPhysical && chemical.BelongsToMagical
                && poison.ResolvedType == chemical
                && ChemicalResistance(0, 5, 0) == 0
                && ChemicalResistance(0, 0, 5) == 0
                && ChemicalResistance(0, 5, 7) == 5
                && ChemicalResistance(8, 5, 7) == 8
                && FamilyMitigates(10)
                && !FamilyMitigates(1);
            return modifiers && strike && health && save && difficulty && enemyHealth && competence && blessing && spellDc && minion && revive && typed && chemicalRule;
        }
    }
}
