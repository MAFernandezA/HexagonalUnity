using UnityEngine;

namespace HexCombat {
    public static class MatchSetup {
        public const int MaxPerSide = 5;
        public static readonly string[] PlayableClasses = {
            "bandido", "druida", "luchador", "sacerdote", "hechicero", "bardo"
        };

        public static bool Ready;
        public static bool Multiplayer;
        public static TeamId StartingTeam = TeamId.Team1;
        public static TeamId LocalTeam = TeamId.Team1;
        public static int Team1Count = 1;
        public static int Team2Count = 1;
        public static string SceneName = "SampleScene";
        public static readonly string[] Team1Classes = { "luchador", "druida", "sacerdote", "bandido", "bardo" };
        public static readonly string[] Team2Classes = { "bandido", "luchador", "druida", "hechicero", "sacerdote" };
        // Manual: cada atributo recibe uno de estos valores, sin repetir.
        public static readonly int[] StandardAttributes = { 9, 8, 7, 5, 3 };
        static readonly int[][] Team1Stats = CreateStatSlots();
        static readonly int[][] Team2Stats = CreateStatSlots();
        static readonly int[][] Team1Resistances = CreateResistanceSlots();
        static readonly int[][] Team2Resistances = CreateResistanceSlots();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() {
            Ready = false;
            Multiplayer = false;
            StartingTeam = TeamId.Team1;
            LocalTeam = TeamId.Team1;
            Team1Count = 1;
            Team2Count = 1;
            SceneName = "SampleScene";
            Time.timeScale = 1f;
            ClearStats();
        }

        public static void UseDefaults() {
            Multiplayer = false;
            StartingTeam = TeamId.Team1;
            LocalTeam = TeamId.Team1;
            Team1Count = 1;
            Team2Count = 1;
            Team1Classes[0] = "luchador";
            Team2Classes[0] = "bandido";
            AssignRoleStats(TeamId.Team1, 0, Role.Tank);
            AssignRoleStats(TeamId.Team2, 0, Role.Mdps);
            Ready = true;
        }

        public static string ClassAt(TeamId team, int index) {
            string[] classes = team == TeamId.Team1 ? Team1Classes : Team2Classes;
            if (index < 0 || index >= classes.Length || string.IsNullOrEmpty(classes[index]))
                return team == TeamId.Team1 ? "luchador" : "bandido";
            return classes[index];
        }

        public static int[] CopyResistances(TeamId team, int index) {
            int[] source = ResistanceSlot(team, index);
            var copy = new int[source.Length];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = source[i];
            return copy;
        }

        public static void SetResistances(TeamId team, int index, int[] resistances) {
            if (resistances == null)
                return;
            int[] slot = ResistanceSlot(team, index);
            int count = resistances.Length < slot.Length ? resistances.Length : slot.Length;
            for (int i = 0; i < count; i++)
                slot[i] = resistances[i] < 0 ? 0 : resistances[i];
        }

        public static void CycleResistance(TeamId team, int index, int resistanceIndex) {
            int[] slot = ResistanceSlot(team, index);
            if (resistanceIndex < 0 || resistanceIndex >= slot.Length)
                return;
            slot[resistanceIndex] = CombatRules.NextResistance(slot[resistanceIndex]);
        }

        public static int[] CopyStats(TeamId team, int index) {
            int[] source = StatsSlot(team, index);
            var copy = new int[5];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = source[i];
            return copy;
        }

        public static int StatAt(TeamId team, int index, AttributeId attribute) {
            int slot = (int)attribute;
            if (slot < 0 || slot >= 5)
                return 0;
            return StatsSlot(team, index)[slot];
        }

        public static void AssignRoleStats(TeamId team, int index, Role role) {
            int[] stats = StatsSlot(team, index);
            CombatRules.AssignStandardAttributes(stats, role);
        }

        public static void SetStats(TeamId team, int index, int[] stats) {
            if (stats == null || stats.Length < 5)
                return;
            int[] slot = StatsSlot(team, index);
            for (int i = 0; i < 5; i++)
                slot[i] = stats[i];
        }

        // Cambia un atributo al siguiente valor del arreglo estándar y se lo intercambia
        // a quien ya tenía ese valor, para que no se repita.
        public static void CycleStat(TeamId team, int index, AttributeId attribute) {
            int[] stats = StatsSlot(team, index);
            int slot = (int)attribute;
            if (slot < 0 || slot >= 5)
                return;

            int current = stats[slot];
            int next = NextStandard(current);
            for (int i = 0; i < stats.Length; i++) {
                if (i != slot && stats[i] == next)
                    stats[i] = current;
            }

            stats[slot] = next;
        }

        public static bool HasStandardStats(TeamId team, int index) {
            int[] stats = StatsSlot(team, index);
            for (int i = 0; i < StandardAttributes.Length; i++) {
                bool found = false;
                for (int s = 0; s < stats.Length; s++) {
                    if (stats[s] == StandardAttributes[i])
                        found = true;
                }

                if (!found)
                    return false;
            }

            return true;
        }

        static int[] StatsSlot(TeamId team, int index) {
            int[][] slots = team == TeamId.Team1 ? Team1Stats : Team2Stats;
            if (index < 0 || index >= slots.Length)
                return slots[0];
            return slots[index];
        }

        static int NextStandard(int current) {
            for (int i = 0; i < StandardAttributes.Length; i++) {
                if (StandardAttributes[i] == current)
                    return StandardAttributes[(i + 1) % StandardAttributes.Length];
            }

            return StandardAttributes[0];
        }

        static int[][] CreateStatSlots() {
            var slots = new int[MaxPerSide][];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new int[5];
            return slots;
        }

        static int[][] CreateResistanceSlots() {
            var slots = new int[MaxPerSide][];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new int[CombatRules.ResistanceTypeIds.Length];
            return slots;
        }

        static int[] ResistanceSlot(TeamId team, int index) {
            int[][] slots = team == TeamId.Team1 ? Team1Resistances : Team2Resistances;
            if (index < 0 || index >= slots.Length)
                return slots[0];
            return slots[index];
        }

        static void ClearStats() {
            for (int i = 0; i < MaxPerSide; i++) {
                for (int a = 0; a < 5; a++) {
                    Team1Stats[i][a] = 0;
                    Team2Stats[i][a] = 0;
                }

                for (int r = 0; r < Team1Resistances[i].Length; r++) {
                    Team1Resistances[i][r] = 0;
                    Team2Resistances[i][r] = 0;
                }
            }
        }
    }

    public static class PieceColors {
        public static UnityEngine.Color For(string rootClassId, TeamId team, bool active) {
            UnityEngine.Color color = ClassColor(rootClassId);
            if (team == TeamId.Team2)
                color = UnityEngine.Color.Lerp(color, new UnityEngine.Color(0.18f, 0.05f, 0.08f), 0.42f);
            if (active)
                color = UnityEngine.Color.Lerp(color, UnityEngine.Color.white, 0.38f);
            return color;
        }

        static UnityEngine.Color ClassColor(string rootClassId) {
            switch (rootClassId) {
                case "bandido": return new UnityEngine.Color(0.72f, 0.38f, 0.82f);
                case "druida": return new UnityEngine.Color(0.32f, 0.74f, 0.36f);
                case "luchador": return new UnityEngine.Color(0.90f, 0.48f, 0.20f);
                case "sacerdote": return new UnityEngine.Color(0.93f, 0.82f, 0.32f);
                case "hechicero": return new UnityEngine.Color(0.32f, 0.52f, 0.95f);
                case "bardo": return new UnityEngine.Color(0.90f, 0.38f, 0.58f);
                default: return new UnityEngine.Color(0.75f, 0.75f, 0.75f);
            }
        }
    }
}
