using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public static class MoveValidator {
        public static bool IsInEnemyControl(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int cell) {
            if (actor.IgnoresControl)
                return false;

            for (int i = 0; i < roster.Count; i++) {
                Combatant other = roster[i];
                if (!other.IsAlive || other.Team == actor.Team || !other.ExertsControl)
                    continue;
                if (HexCoordinates.Distance(other.Cell, cell) > 0
                    && HexCoordinates.Distance(other.Cell, cell) <= other.ControlRadius)
                    return true;
            }

            return false;
        }

        public static bool SameTeamZone(HexBoard board, Combatant actor, Vector3Int cell) {
            HexTile origin = board.GetHexTile(actor.Cell);
            HexTile destination = board.GetHexTile(cell);
            if (origin == null || destination == null)
                return false;
            if (origin.zone == BoardZone.Unknown || origin.zone == BoardZone.Neutral)
                return false;

            BoardZone own = actor.Team == TeamId.Team1 ? BoardZone.Team1 : BoardZone.Team2;
            return origin.zone == own && destination.zone == own;
        }

        public static List<MoveChoice> Reachable(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor) {
            var results = new List<MoveChoice>();
            if (!actor.Movement.CanWalk())
                return results;

            int points = actor.Movement.WalkLeft;
            int current = actor.Movement.Current;
            var bestSpent = new Dictionary<Vector3Int, int>();
            var queue = new Queue<Step>();
            queue.Enqueue(new Step(actor.Cell, 0));
            bestSpent[actor.Cell] = 0;

            while (queue.Count > 0) {
                Step step = queue.Dequeue();
                if (step.Spent >= points)
                    continue;

                foreach (Vector3Int neighbor in board.Neighbors(step.Cell)) {
                    if (!board.IsTileAvailable(neighbor))
                        continue;

                    int spent = step.Spent + 1;
                    // Entrar o seguir dentro del área enemiga corta el paso.
                    // Quien empieza dentro solo ignora el área al salir de ella.
                    bool locked = IsInEnemyControl(board, roster, actor, neighbor);
                    int pointsAfter = current - spent;
                    if (locked && pointsAfter >= 1)
                        pointsAfter = 1;

                    if (bestSpent.TryGetValue(neighbor, out int previous) && previous <= spent)
                        continue;

                    bestSpent[neighbor] = spent;
                    results.Add(new MoveChoice {
                        Cell = neighbor,
                        PointsAfter = pointsAfter,
                        AbilityLocked = locked
                    });

                    if (!locked)
                        queue.Enqueue(new Step(neighbor, spent));
                }
            }

            AddZoneShortcuts(board, roster, actor, points, results, bestSpent);
            return results;
        }

        public static bool TryChoice(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int destination, out MoveChoice choice) {
            choice = default;
            List<MoveChoice> moves = Reachable(board, roster, actor);
            for (int i = 0; i < moves.Count; i++) {
                if (moves[i].Cell != destination)
                    continue;
                choice = moves[i];
                return true;
            }

            return false;
        }

        // Camino que se dibuja mientras se mantiene el clic derecho.
        // El atajo de zona no recorre casillas: la ficha salta en un solo paso.
        public static bool TryPath(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int destination, List<Vector3Int> path) {
            path.Clear();
            if (!TryChoice(board, roster, actor, destination, out _))
                return false;

            var parent = new Dictionary<Vector3Int, Vector3Int>();
            var spentAt = new Dictionary<Vector3Int, int>();
            var queue = new Queue<Step>();
            int points = actor.Movement.WalkLeft;
            queue.Enqueue(new Step(actor.Cell, 0));
            spentAt[actor.Cell] = 0;
            parent[actor.Cell] = actor.Cell;

            while (queue.Count > 0) {
                Step step = queue.Dequeue();
                if (step.Spent >= points)
                    continue;

                foreach (Vector3Int neighbor in board.Neighbors(step.Cell)) {
                    if (!board.IsTileAvailable(neighbor))
                        continue;

                    int spent = step.Spent + 1;
                    bool locked = IsInEnemyControl(board, roster, actor, neighbor);
                    if (spentAt.TryGetValue(neighbor, out int previous) && previous <= spent)
                        continue;

                    spentAt[neighbor] = spent;
                    parent[neighbor] = step.Cell;
                    if (!locked)
                        queue.Enqueue(new Step(neighbor, spent));
                }
            }

            if (parent.ContainsKey(destination)) {
                Vector3Int walk = destination;
                while (walk != actor.Cell) {
                    path.Add(walk);
                    walk = parent[walk];
                }

                path.Add(actor.Cell);
                path.Reverse();
                return path.Count >= 2;
            }

            path.Add(actor.Cell);
            path.Add(destination);
            return true;
        }

        static void AddZoneShortcuts(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, int points, List<MoveChoice> results, Dictionary<Vector3Int, int> bestSpent) {
            foreach (HexTile tile in board.Tiles) {
                if (!SameTeamZone(board, actor, tile.position) || !board.IsTileAvailable(tile.position))
                    continue;
                if (bestSpent.ContainsKey(tile.position))
                    continue;

                if (!actor.Movement.CanWalk())
                    continue;

                int pointsAfter = actor.Movement.Current - 1;
                // El atajo también se corta si la casilla de llegada sigue dentro del área enemiga.
                bool locked = IsInEnemyControl(board, roster, actor, tile.position);
                if (locked && pointsAfter >= 1)
                    pointsAfter = 1;

                results.Add(new MoveChoice {
                    Cell = tile.position,
                    PointsAfter = pointsAfter,
                    AbilityLocked = locked
                });
            }
        }

        public static bool InAbilityRange(HexBoard board, Combatant actor, Vector3Int cell, int range) {
            if (range <= 0)
                return cell == actor.Cell;
            if (HexCoordinates.Distance(actor.Cell, cell) <= range)
                return true;
            return range >= CombatRules.CloseRange && SameTeamZone(board, actor, cell);
        }

        struct Step {
            public readonly Vector3Int Cell;
            public readonly int Spent;

            public Step(Vector3Int cell, int spent) {
                Cell = cell;
                Spent = spent;
            }
        }
    }
}
