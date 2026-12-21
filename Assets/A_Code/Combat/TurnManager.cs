using System;
using System.Collections.Generic;

namespace HexCombat {
    public class TurnManager {
        public int Round = 1;
        public TeamId ActiveTeam;
        public Combatant Active;
        public event Action<Combatant> PieceTurnStarted;
        public event Action<Combatant> PieceTurnSkipped;

        readonly List<Combatant> roster = new List<Combatant>();
        readonly List<Combatant> queue = new List<Combatant>();
        int index;
        TeamId startingTeam = TeamId.Team1;

        public IReadOnlyList<Combatant> Roster {
            get { return roster; }
        }

        public IReadOnlyList<Combatant> Queue {
            get { return queue; }
        }

        public void StartBattle(List<Combatant> fighters, TeamId firstTeam) {
            roster.Clear();
            roster.AddRange(fighters);
            Round = 1;
            startingTeam = firstTeam;
            BeginTeam(firstTeam);
        }

        public void EndPieceTurn() {
            if (Active != null)
                Active.EndTurn();
            index += 1;
            ActivateCurrent();
        }

        public bool CanTankTakeEarlierTurn() {
            Combatant tank = LaterTank();
            return Active != null
                && tank != null
                && CombatRules.IsDamageRole(Active.CombatRole)
                && Active.Movement.Current == Active.Movement.Max
                && !Active.Movement.AbilityLocked;
        }

        public void TankTakesEarlierTurn() {
            if (!CanTankTakeEarlierTurn())
                return;

            Combatant damage = Active;
            Combatant tank = LaterTank();
            int damageIndex = index;
            int tankIndex = queue.IndexOf(tank);
            queue[damageIndex] = tank;
            queue[tankIndex] = damage;
            damage.Movement.SpendAll();
            damage.HasActed = false;
            Active = tank;
            if (tank.BeginTurn())
                PieceTurnStarted?.Invoke(tank);
        }

        Combatant LaterTank() {
            for (int i = index + 1; i < queue.Count; i++) {
                Combatant candidate = queue[i];
                if (candidate.IsAlive && !candidate.HasActed && candidate.CombatRole == Role.Tank)
                    return candidate;
            }

            return null;
        }

        void BeginTeam(TeamId team) {
            ActiveTeam = team;
            queue.Clear();
            for (int i = 0; i < roster.Count; i++) {
                Combatant fighter = roster[i];
                if (fighter.IsAlive && fighter.Team == team)
                    queue.Add(fighter);
            }

            RollTeamInitiative();
            queue.Sort(CompareInitiative);
            index = 0;
            ActivateCurrent();
        }

        // Cada bloque de equipo tira 1d6 + rol. Si hay empate, se repite la tirada.
        void RollTeamInitiative() {
            for (int i = 0; i < queue.Count; i++)
                queue[i].RollInitiative();

            for (int attempt = 0; attempt < 8; attempt++) {
                bool tied = false;
                for (int i = 0; i < queue.Count; i++) {
                    if (!HasTie(queue[i]))
                        continue;
                    queue[i].RollInitiative();
                    tied = true;
                }

                if (!tied)
                    return;
            }
        }

        bool HasTie(Combatant fighter) {
            int matches = 0;
            for (int i = 0; i < queue.Count; i++) {
                if (queue[i].InitiativeScore == fighter.InitiativeScore)
                    matches += 1;
            }

            return matches > 1;
        }

        void ActivateCurrent() {
            while (index < queue.Count && !queue[index].IsAlive)
                index += 1;

            if (index >= queue.Count) {
                TeamId next = ActiveTeam == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
                if (CountLiving(TeamId.Team1) == 0 || CountLiving(TeamId.Team2) == 0) {
                    Active = null;
                    return;
                }

                if (next == startingTeam)
                    Round += 1;
                BeginTeam(next);
                return;
            }

            Active = queue[index];
            if (!Active.BeginTurn()) {
                PieceTurnSkipped?.Invoke(Active);
                EndPieceTurn();
                return;
            }

            PieceTurnStarted?.Invoke(Active);
        }

        public int CountLiving(TeamId team) {
            int count = 0;
            for (int i = 0; i < roster.Count; i++) {
                if (roster[i].IsAlive && roster[i].Team == team)
                    count += 1;
            }

            return count;
        }

        static int CompareInitiative(Combatant a, Combatant b) {
            int byScore = b.Initiative.CompareTo(a.Initiative);
            if (byScore != 0)
                return byScore;
            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.Ordinal);
        }
    }
}
