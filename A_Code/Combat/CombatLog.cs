using System.Collections.Generic;

namespace HexCombat {
    // Registro de combate. En PvP algunas líneas solo las ve el equipo indicado.
    public class CombatLog {
        readonly List<Line> lines = new List<Line>();

        public void Add(string text) {
            lines.Add(new Line { Text = text, TeamOnly = false });
        }

        public void AddFor(TeamId team, string text) {
            lines.Add(new Line { Text = text, TeamOnly = true, Team = team });
        }

        public string Recent(int count, TeamId viewer) {
            var visible = new List<string>();
            for (int i = 0; i < lines.Count; i++) {
                Line line = lines[i];
                if (line.TeamOnly && line.Team != viewer)
                    continue;
                visible.Add(line.Text);
            }

            if (visible.Count == 0)
                return "";

            int start = visible.Count > count ? visible.Count - count : 0;
            return string.Join("\n", visible.GetRange(start, visible.Count - start));
        }

        struct Line {
            public string Text;
            public bool TeamOnly;
            public TeamId Team;
        }
    }
}
