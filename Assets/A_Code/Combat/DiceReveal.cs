using System.Collections.Generic;

namespace HexCombat {
    // Una cara que el panel de dados baraja y luego revela.
    public sealed class DieFace {
        public string Label;
        public int Sides;
        public int Value;
        public bool CriticalFailure;
        public bool CriticalSuccess;
    }

    // Tirada visible de una habilidad o de una salvación.
    public sealed class DiceReveal {
        public string Title;
        public string Subtitle;
        // Si tiene equipo, solo ese lado ve el panel. El otro no debe conocer la tirada.
        public TeamId? OnlyTeam;
        public readonly List<DieFace> Faces = new List<DieFace>();

        public void Add(string label, int sides, int value, bool criticalFailure = false, bool criticalSuccess = false) {
            Faces.Add(new DieFace {
                Label = label,
                Sides = sides < 2 ? 2 : sides,
                Value = value,
                CriticalFailure = criticalFailure,
                CriticalSuccess = criticalSuccess
            });
        }
    }
}
