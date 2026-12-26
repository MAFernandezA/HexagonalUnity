using System;
using System.Collections.Generic;

namespace HexCombat {
    public class TurnManager {
        public int Round { get; private set; } = 1;
        public TeamId ActiveTeam { get; private set; }
        public Combatant Active { get; private set; }
        public event Action<int> RoundStarted;
        public event Action<TeamId> BlockStarted;
        public event Action<TeamId> BlockEnded;
        public event Action<Combatant> PieceTurnScheduled;
        public event Action<Combatant> PieceTurnStarted;
        public event Action<Combatant> PieceTurnSkipped;
        public event Action<Combatant> PieceTurnEnded;

        List<Combatant> roster = new List<Combatant>();
        readonly List<Combatant> queue = new List<Combatant>();
        int index;
        bool starting;
        bool stopped;
        TeamId startingTeam = TeamId.Team1;

        public IReadOnlyList<Combatant> Roster => roster;
        public IReadOnlyList<Combatant> Queue => queue;

        public void StartBattle(List<Combatant> fighters, TeamId firstTeam) {
            roster = fighters;
            stopped = false;
            Round = 1;
            startingTeam = firstTeam;
            StartRound();
            BeginTeam(firstTeam);
        }

        void StartRound() {
            foreach (Combatant fighter in roster)
                fighter.BeginRound(Round);
            RoundStarted?.Invoke(Round);
        }

        void BeginTeam(TeamId team) {
            ActiveTeam = team;
            foreach (Combatant fighter in roster)
                fighter.Movement.BeginEnemyBlock(fighter.IsAlive && fighter.Team != team && fighter.CombatRole == Role.Tank);

            queue.Clear();
            var ordered = new List<Combatant>();
            foreach (Combatant fighter in roster)
                if (fighter.IsAlive && !fighter.HasActed && fighter.Team == team)
                    ordered.Add(fighter);
            ordered.Sort(CompareOrder);
            foreach (Combatant fighter in ordered) {
                if (fighter.TurnOwner == null || !ordered.Contains(fighter.TurnOwner))
                    AddTree(fighter, ordered);
            }
            foreach (Combatant fighter in ordered)
                AddTree(fighter, ordered);
            index = 0;
            BlockStarted?.Invoke(team);
            ActivateCurrent();
        }

        void AddTree(Combatant fighter, List<Combatant> ordered) {
            if (queue.Contains(fighter))
                return;
            queue.Add(fighter);
            foreach (Combatant follower in ordered)
                if (follower.TurnOwner == fighter)
                    AddTree(follower, ordered);
        }

        // New followers join immediately after their owner in the current block.
        public void QueueFollower(Combatant follower) {
            if (follower == null || follower.HasActed || follower.Team != ActiveTeam || follower.TurnOwner == null)
                return;
            int ownerIndex = queue.IndexOf(follower.TurnOwner);
            if (ownerIndex < index)
                return;
            int oldIndex = queue.IndexOf(follower);
            if (oldIndex >= 0) {
                if (oldIndex <= index)
                    return;
                queue.RemoveAt(oldIndex);
                ownerIndex = queue.IndexOf(follower.TurnOwner);
            }
            int at = ownerIndex + 1;
            while (at < queue.Count && queue[at] != null && queue[at].TurnOwner == follower.TurnOwner)
                at++;
            queue.Insert(at, follower);
        }

        void ActivateCurrent() {
            if (stopped)
                return;
            while (index < queue.Count && (queue[index] == null || !queue[index].IsAlive || queue[index].HasActed || queue[index].Team != ActiveTeam))
                index++;
            if (index >= queue.Count) {
                BlockEnded?.Invoke(ActiveTeam);
                if (CountLiving(TeamId.Team1) == 0 || CountLiving(TeamId.Team2) == 0) {
                    Active = null;
                    return;
                }
                TeamId next = ActiveTeam == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
                if (next == startingTeam) {
                    Round++;
                    StartRound();
                }
                BeginTeam(next);
                return;
            }
            Active = queue[index];
            starting = true;
            Active.BeginTurn();
            PieceTurnScheduled?.Invoke(Active);
        }

        // Start-of-turn effects are resolved asynchronously by the session.
        public void CompleteTurnStart(Combatant actor) {
            if (!starting || Active != actor)
                return;
            starting = false;
            if (!actor.CanAct()) {
                PieceTurnSkipped?.Invoke(actor);
                EndPieceTurn();
                return;
            }
            PieceTurnStarted?.Invoke(actor);
        }

        public void EndPieceTurn() {
            if (stopped || starting || index >= queue.Count)
                return;
            if (Active != null) {
                Combatant ended = Active;
                ended.EndTurn();
                PieceTurnEnded?.Invoke(ended);
            }
            index++;
            ActivateCurrent();
        }

        public void Stop() {
            stopped = true;
            starting = false;
            Active = null;
        }

        public int CountLiving(TeamId team) {
            int count = 0;
            foreach (Combatant fighter in roster)
                if (fighter.IsAlive && fighter.Team == team)
                    count++;
            return count;
        }

        public int CompareOrder(Combatant a, Combatant b) {
            int byRole = CombatRules.RoleOrder(a.CombatRole).CompareTo(CombatRules.RoleOrder(b.CombatRole));
            return byRole != 0 ? byRole : roster.IndexOf(a).CompareTo(roster.IndexOf(b));
        }
    }
}
