using System;
using UnityEngine;

namespace HexCombat {
    // Ordinary actions, movement and enemy-block defensive actions are independent.
    public class MovementPoints {
        public int MovePoints { get; private set; }
        public int ActionPoints { get; private set; }
        public int DefensivePoints { get; private set; }
        public bool AbilityLocked { get; private set; }
        int reactionMovement;

        public void BeginTurn(int movement, int actions = CombatRules.AbilityReserve) {
            MovePoints = Math.Max(0, movement);
            ActionPoints = Math.Max(0, actions);
            AbilityLocked = false;
            reactionMovement = 0;
        }

        public void BeginEnemyBlock(bool canDefend) {
            DefensivePoints = canDefend ? 1 : 0;
        }

        public bool CanWalk() {
            return MovePoints > 0 && (!AbilityLocked || reactionMovement > 0);
        }

        public bool CanSpendMove(int cost) {
            return cost > 0 && CanWalk() && cost <= MovePoints
                && (!AbilityLocked || cost <= reactionMovement);
        }

        public bool SpendMove(int cost) {
            if (!CanSpendMove(cost))
                return false;
            MovePoints -= cost;
            reactionMovement = Math.Max(0, reactionMovement - cost);
            return true;
        }

        public bool SpendAction(int cost) {
            if (cost < 0 || cost > ActionPoints)
                return false;
            ActionPoints -= cost;
            if (cost > 0)
                CloseMovement();
            return true;
        }

        public bool SpendDefense() {
            if (DefensivePoints <= 0)
                return false;
            DefensivePoints--;
            return true;
        }

        public void CloseMovement() {
            MovePoints = 0;
            reactionMovement = 0;
            AbilityLocked = true;
        }

        public void GrantMovement(int amount, bool allowAfterAction = false) {
            if (amount <= 0)
                return;
            if (AbilityLocked && !allowAfterAction)
                return;
            MovePoints += amount;
            if (allowAfterAction)
                reactionMovement += amount;
        }

        public void ReduceMovement(int amount) {
            MovePoints = Math.Max(0, MovePoints - Math.Max(0, amount));
            reactionMovement = Math.Min(MovePoints, reactionMovement);
        }

        public void EndTurn() {
            ActionPoints = 0;
            CloseMovement();
        }
    }

    public struct MoveChoice {
        public Vector3Int Cell;
        public Vector3Int[] Path;
        public int Cost;
        public bool AbilityLocked;
        public bool Shortcut;
    }
}