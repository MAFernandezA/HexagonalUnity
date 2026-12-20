using System;
using System.Collections.Generic;

namespace HexCombat {
    // Resultado numérico de una tirada nDm. El combate usa el total;
    // las caras quedan disponibles para mostrar o repetir la tirada más adelante.
    public sealed class DiceRoll {
        public int Count;
        public int Sides;
        public int Total;
        public readonly List<int> Faces = new List<int>();

        public string Notation {
            get { return Count + "d" + Sides; }
        }

        // El manual trata 1 y 20 del d20 como fallo o acierto crítico.
        public bool IsNaturalOne {
            get { return Count == 1 && Sides == 20 && Total == 1; }
        }

        public bool IsNaturalTwenty {
            get { return Count == 1 && Sides == 20 && Total == 20; }
        }
    }

    public static class Dice {
        static readonly Random Random = new Random();

        // Tira n dados de m caras. Ejemplo: Roll(2, 6) es 2d6.
        public static DiceRoll Roll(int count, int sides) {
            if (count < 1)
                count = 1;
            if (sides < 2)
                sides = 2;

            var roll = new DiceRoll {
                Count = count,
                Sides = sides
            };

            for (int i = 0; i < count; i++) {
                int face = Random.Next(1, sides + 1);
                roll.Faces.Add(face);
                roll.Total += face;
            }

            return roll;
        }

        public static DiceRoll RollD20() {
            return Roll(1, 20);
        }

        // Lee notación nDm, por ejemplo "1d4" o "2d6".
        // Uso futuro: habilidades u objetos que declaren su propio dado.
        public static bool TryParse(string notation, out int count, out int sides) {
            count = 0;
            sides = 0;
            if (string.IsNullOrEmpty(notation))
                return false;

            string text = notation.Trim().ToLowerInvariant();
            int split = text.IndexOf('d');
            if (split <= 0 || split == text.Length - 1)
                return false;

            return int.TryParse(text.Substring(0, split), out count)
                && int.TryParse(text.Substring(split + 1), out sides)
                && count > 0
                && sides > 1;
        }

        public static DiceRoll Roll(string notation) {
            if (!TryParse(notation, out int count, out int sides))
                return Roll(1, 2);
            return Roll(count, sides);
        }

        // Ventaja del manual: 2d20 y se conserva el más alto.
        // Inspiración puede usar esta forma en lugar de sumar un dado.
        public static DiceRoll RollAdvantageD20() {
            return KeepHighest(RollD20(), RollD20());
        }

        // Desventaja del manual: 2d20 y se conserva el más bajo.
        // Reservado para Desmoralización cuando esa tirada entre en combate.
        public static DiceRoll RollDisadvantageD20() {
            return KeepLowest(RollD20(), RollD20());
        }

        static DiceRoll KeepHighest(DiceRoll left, DiceRoll right) {
            return left.Total >= right.Total ? left : right;
        }

        static DiceRoll KeepLowest(DiceRoll left, DiceRoll right) {
            return left.Total <= right.Total ? left : right;
        }
    }
}
