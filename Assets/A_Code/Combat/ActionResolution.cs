using System;
using System.Collections.Generic;

namespace HexCombat {
    public sealed class ImpactRecord {
        public Combatant Source;
        public Combatant Target;
        public TeamId SourceTeam;
        public TeamId TargetTeam;
        public string EffectType;
        public int Incoming;
        public int AfterMitigation;
        public int HealthBefore;
        public int HealthAfter;
        public int LifeLost;
        public int Compensated;

        public int PendingLifeLoss => Math.Max(0, LifeLost - Compensated);
    }

    public sealed class AppliedStateRecord {
        public Combatant Source;
        public Combatant Target;
        public StatusInstance State;
        public StatusInstance Previous;
        public bool Compensated;

        public bool IsPending => !Compensated && Target != null && Target.Statuses.Contains(State);
    }

    public sealed class ActionResolution {
        public readonly Combatant Initiator;
        public readonly List<ImpactRecord> Impacts = new List<ImpactRecord>();
        public readonly List<AppliedStateRecord> States = new List<AppliedStateRecord>();

        public ActionResolution(Combatant initiator) {
            Initiator = initiator;
        }

        public int DamageTo(TeamId team) {
            int sum = 0;
            foreach (ImpactRecord impact in Impacts)
                if (impact.TargetTeam == team)
                    sum += impact.AfterMitigation;
            return sum;
        }

        public static TeamId? DetermineWinner(bool teamOneDefeated, bool teamTwoDefeated, ActionResolution action) {
            if (teamOneDefeated && teamTwoDefeated) {
                int oneDamage = action != null ? action.DamageTo(TeamId.Team1) : 0;
                int twoDamage = action != null ? action.DamageTo(TeamId.Team2) : 0;
                TeamId attacker = action != null ? action.AttackingTeam : TeamId.Team1;
                TeamId loser = oneDamage > twoDamage ? TeamId.Team1 : twoDamage > oneDamage ? TeamId.Team2 : attacker;
                return loser == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
            }
            if (teamTwoDefeated) return TeamId.Team1;
            if (teamOneDefeated) return TeamId.Team2;
            return null;
        }

        public TeamId AttackingTeam {
            get {
                foreach (ImpactRecord impact in Impacts)
                    if (impact.Source != null && impact.SourceTeam != impact.TargetTeam)
                        return impact.SourceTeam;
                return Initiator != null ? Initiator.Team : TeamId.Team1;
            }
        }
    }

    public sealed class ReactionOption {
        public Combatant Owner;
        public AbilityDefinition Ability;
        public Combatant Target;
        public ImpactRecord Impact;
        public AppliedStateRecord State;
        public bool BeforeDamage;
    }
}