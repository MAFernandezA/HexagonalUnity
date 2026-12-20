namespace HexCombat {
    public class MovementPoints {
        public int Max;
        public int Current;
        public int WalkLeft;
        public bool AbilityLocked;

        public void Reset(int points, int walkPoints) {
            Max = points;
            Current = points;
            WalkLeft = walkPoints;
            AbilityLocked = false;
        }

        public bool CanWalk() {
            return !AbilityLocked && WalkLeft > 0 && Current > CombatRules.AbilityReserve;
        }

        public void Apply(int pointsAfter, bool abilityLocked) {
            int spent = Current - pointsAfter;
            Current = pointsAfter < 0 ? 0 : pointsAfter;
            WalkLeft -= spent;
            if (WalkLeft < 0)
                WalkLeft = 0;
            if (abilityLocked) {
                AbilityLocked = true;
                WalkLeft = 0;
            }
        }

        public void SpendAll() {
            Current = 0;
            WalkLeft = 0;
            AbilityLocked = false;
        }
    }

    public struct MoveChoice {
        public UnityEngine.Vector3Int Cell;
        public int PointsAfter;
        public bool AbilityLocked;
    }
}
