using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    public static class MoveValidator {
        public static bool IsInEnemyControl(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int cell) {
            if (actor.IgnoresControl)
                return false;
            foreach (Combatant other in roster) {
                if (!other.IsAlive || other.Team == actor.Team || !other.ExertsControl)
                    continue;
                int distance = HexCoordinates.Distance(other.Cell, cell);
                if (distance > 0 && distance <= other.ControlRadius)
                    return true;
            }
            return false;
        }

        public static bool SameTeamZone(HexBoard board, Combatant actor, Vector3Int cell) {
            HexTile origin = board.GetHexTile(actor.Cell);
            HexTile destination = board.GetHexTile(cell);
            if (origin == null || destination == null)
                return false;
            BoardZone own = actor.Team == TeamId.Team1 ? BoardZone.Team1 : BoardZone.Team2;
            return origin.zone == own && destination.zone == own;
        }

        public static int SelectionDistance(HexBoard board, Combatant actor, Vector3Int cell) {
            if (actor.Cell == cell)
                return 0;
            return SameTeamZone(board, actor, cell) ? 1 : HexCoordinates.Distance(actor.Cell, cell);
        }

        public static bool InAbilityRange(HexBoard board, Combatant actor, Vector3Int cell, int range) {
            if (range < 0)
                return false;
            int distance = SelectionDistance(board, actor, cell);
            return range == 0 ? distance == 0 : distance > 0 && distance <= range;
        }

        public static bool CanWalk(Combatant actor) {
            return actor != null && actor.IsAlive && actor.Movement.CanWalk()
                && !actor.Statuses.Has("stun") && !actor.Statuses.HasRule(s => s.skipsTurn)
                && !actor.Statuses.Has("paralyze") && !actor.Statuses.HasRule(s => s.closeRangeOnly);
        }

        public static bool ApproachAllowed(Combatant actor, Vector3Int from, Vector3Int to) {
            StatusInstance taunt = actor.Statuses.FindRule(s => s.forcesTargetToSource) ?? actor.Statuses.Find("taunt");
            Combatant source = taunt != null ? taunt.Source : null;
            return source == null || !source.IsAlive || source.Team == actor.Team
                || HexCoordinates.Distance(to, source.Cell) < HexCoordinates.Distance(from, source.Cell);
        }

        public static List<MoveChoice> Reachable(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor) {
            var choices = new Dictionary<Vector3Int, MoveChoice>();
            if (!CanWalk(actor))
                return new List<MoveChoice>();
            Search(board, roster, actor, actor.Movement.MovePoints, false, choices);
            // A shortcut is a walkable path within the actor's own zone,
            // priced once. It cannot enter enemy control, even at its endpoint.
            if (SameTeamZone(board, actor, actor.Cell))
                Search(board, roster, actor, int.MaxValue, true, choices);
            return new List<MoveChoice>(choices.Values);
        }

        static void Search(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, int maximum, bool shortcut,
            Dictionary<Vector3Int, MoveChoice> choices) {
            var parents = new Dictionary<Vector3Int, Vector3Int> { [actor.Cell] = actor.Cell };
            var distances = new Dictionary<Vector3Int, int> { [actor.Cell] = 0 };
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(actor.Cell);
            while (queue.Count > 0) {
                Vector3Int cell = queue.Dequeue();
                int steps = distances[cell] + 1;
                if (steps > maximum)
                    continue;
                foreach (Vector3Int neighbor in board.Neighbors(cell)) {
                    if (parents.ContainsKey(neighbor) || !board.IsTileAvailable(neighbor)
                        || !ApproachAllowed(actor, cell, neighbor))
                        continue;
                    bool locked = IsInEnemyControl(board, roster, actor, neighbor);
                    if (shortcut && (locked || !SameTeamZone(board, actor, neighbor)))
                        continue;
                    parents[neighbor] = cell;
                    distances[neighbor] = steps;
                    int cost = shortcut ? 1 : steps;
                    if (actor.Movement.CanSpendMove(cost)) {
                        MoveChoice old;
                        if (!choices.TryGetValue(neighbor, out old) || cost < old.Cost) {
                            choices[neighbor] = new MoveChoice {
                                Cell = neighbor,
                                Path = Reconstruct(parents, actor.Cell, neighbor),
                                Cost = cost,
                                AbilityLocked = locked,
                                Shortcut = shortcut
                            };
                        }
                    }
                    if (!locked)
                        queue.Enqueue(neighbor);
                }
            }
        }

        static Vector3Int[] Reconstruct(Dictionary<Vector3Int, Vector3Int> parents, Vector3Int start, Vector3Int destination) {
            var path = new List<Vector3Int>();
            Vector3Int cell = destination;
            while (cell != start) {
                path.Add(cell);
                cell = parents[cell];
            }
            path.Add(start);
            path.Reverse();
            return path.ToArray();
        }

        public static bool TryChoice(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int destination, out MoveChoice choice) {
            foreach (MoveChoice candidate in Reachable(board, roster, actor)) {
                if (candidate.Cell == destination) {
                    choice = candidate;
                    return true;
                }
            }
            choice = default;
            return false;
        }

        public static bool IsValidChoice(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, MoveChoice choice) {
            if (!CanWalk(actor) || choice.Path == null || choice.Path.Length < 2 || choice.Path[0] != actor.Cell
                || choice.Path[choice.Path.Length - 1] != choice.Cell || !actor.Movement.CanSpendMove(choice.Cost))
                return false;
            if (choice.Cost != (choice.Shortcut ? 1 : choice.Path.Length - 1))
                return false;
            for (int i = 1; i < choice.Path.Length; i++) {
                Vector3Int step = choice.Path[i];
                if (!board.IsTileAvailable(step) || HexCoordinates.Distance(choice.Path[i - 1], step) != 1
                    || !ApproachAllowed(actor, choice.Path[i - 1], step))
                    return false;
                bool controlled = IsInEnemyControl(board, roster, actor, step);
                if ((choice.Shortcut && (!SameTeamZone(board, actor, step) || controlled))
                    || (controlled && i < choice.Path.Length - 1))
                    return false;
            }
            return true;
        }

        public static bool TryPath(HexBoard board, IReadOnlyList<Combatant> roster, Combatant actor, Vector3Int destination, List<Vector3Int> path) {
            path.Clear();
            if (!TryChoice(board, roster, actor, destination, out MoveChoice choice))
                return false;
            path.AddRange(choice.Path);
            return true;
        }
    }
}