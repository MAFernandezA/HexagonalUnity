namespace HexCombat {
    public enum TeamId {
        Team1,
        Team2
    }

    public enum BoardZone {
        Unknown,
        Team1,
        Neutral,
        Team2
    }

    public enum Role {
        Tank,
        Mdps,
        Rdps,
        Healer,
        Bard
    }

    public enum AttributeId {
        STR,
        DEX,
        INT,
        CHA,
        RES,
        HP
    }

    // Reglas V2. Las constantes de dados se reservan para las fórmulas históricas.
    public static class CombatRules {
        public const int WalkPerTurn = 2;
        public const int AbilityReserve = 1;
        public const int CloseRange = 1;
        public const int FarRange = 2;
        public const int MaxPlayerPieces = 5;
        public const int AverageDie = 6;
        public const int MaxDie = 10;
        // Dado de competencia del ejemplo de combate del manual.
        // Acciones pequeñas usan d4; acciones grandes, d12. El DM elige la magnitud.
        public const int CompetenceDieSides = 4;
        public const int SmallMagnitudeDieSides = 4;
        public const int LargeMagnitudeDieSides = 12;
        // Notas: 1d6 + modificador de rol. El seguimiento deja al Bardo en +8.
        public const int InitiativeDieSides = 6;
        // Fórmula recuperada del manual: CD_H = 10 + M + C.
        public const int SpellDifficultyBase = 10;
        // Balance: el d6 de Inspiración promedia 3.5 y Bendición daba +2.
        // Inspiración, la más alta, sube 20%. Bendición, la más baja, sube 50% y queda en +3.
        public const int BlessingSaveBonus = 3;
        // El DM elige el dado de Inspiración. Combate usa d6.
        public const int InspirationDieSides = 6;
        public const int InspirationImprovePercent = 20;
        // Criterio de DM para el d20: el 1 anula el resultado y el 20 lo duplica.
        public const int CriticalSuccessMultiplier = 2;
        // Duración centinela: el estado dura hasta que se limpia o se cumple su condición.
        public const int IndefiniteDuration = -1;
        public const int EventDuration = -2;
        // Vida mínima de un esbirro si la habilidad de invocación todavía no fija un valor.
        public const int MinimumMinionHealth = 1;
        // Resistencias de tipo. 0 significa que ese tipo no se amortigua.
        // El valor usa la misma fórmula logarítmica que RES y DES hasta que diseño fije otra.
        public static readonly string[] ResistanceTypeIds = {
            "fisico", "lacerante", "gelido", "fuego", "quimico",
            "magico", "psicologico", "divino", "natural"
        };
        public static readonly string[] ResistanceTypeNames = {
            "Fís", "Lac", "Gél", "Fue", "Quí",
            "Mág", "Psi", "Div", "Nat"
        };
        public static readonly int[] ResistanceSteps = { 0, 3, 5, 7, 8, 9 };

        public static int ResistanceIndex(string typeId) {
            if (string.IsNullOrEmpty(typeId))
                return -1;
            for (int i = 0; i < ResistanceTypeIds.Length; i++) {
                if (string.Equals(ResistanceTypeIds[i], typeId, System.StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        public static int NextResistance(int current) {
            for (int i = 0; i < ResistanceSteps.Length; i++) {
                if (ResistanceSteps[i] == current)
                    return ResistanceSteps[(i + 1) % ResistanceSteps.Length];
            }

            return ResistanceSteps[0];
        }

        public static int MagnitudeDieSides(bool largeAction) {
            return largeAction ? LargeMagnitudeDieSides : SmallMagnitudeDieSides;
        }

        public static int Initiative(Role role) {
            switch (role) {
                case Role.Bard: return 8;
                case Role.Tank: return 5;
                case Role.Mdps:
                case Role.Rdps: return 3;
                default: return 0;
            }
        }

        public static int RoleOrder(Role role) {
            switch (role) {
                case Role.Bard: return 0;
                case Role.Tank: return 1;
                case Role.Mdps: return 2;
                case Role.Rdps: return 3;
                default: return 4;
            }
        }

        public static AttributeId AttributeFor(string attribute, EffectTypeDefinition type) {
            if (!string.IsNullOrEmpty(attribute))
                return ParseAttribute(attribute);
            return type != null && type.BelongsToMagical ? AttributeId.INT : AttributeId.STR;
        }

        public static bool IsDamageRole(Role role) {
            return role == Role.Mdps || role == Role.Rdps;
        }

        public static AttributeId ParseAttribute(string raw) {
            switch (raw) {
                case "DEX": return AttributeId.DEX;
                case "INT": return AttributeId.INT;
                case "CHA": return AttributeId.CHA;
                case "RES": return AttributeId.RES;
                case "HP": return AttributeId.HP;
                default: return AttributeId.STR;
            }
        }

        public static void AssignStandardAttributes(int[] stats, Role role) {
            int str, dex, intel, cha, res;
            switch (role) {
                case Role.Tank:
                    str = 9; dex = 7; intel = 3; cha = 5; res = 8;
                    break;
                case Role.Healer:
                case Role.Bard:
                    str = 3; dex = 5; intel = 9; cha = 7; res = 8;
                    break;
                case Role.Rdps:
                    str = 3; dex = 8; intel = 9; cha = 7; res = 5;
                    break;
                default:
                    str = 8; dex = 9; intel = 7; cha = 5; res = 3;
                    break;
            }

            stats[(int)AttributeId.STR] = str;
            stats[(int)AttributeId.DEX] = dex;
            stats[(int)AttributeId.INT] = intel;
            stats[(int)AttributeId.CHA] = cha;
            stats[(int)AttributeId.RES] = res;
        }
    }
}
