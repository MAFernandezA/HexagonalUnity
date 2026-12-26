using System;
using System.Collections.Generic;

namespace HexCombat {
    public class StatusInstance {
        public string Name;
        public string Kind;
        public int Remaining;
        public int Magnitude;
        public string EffectType;
        public Combatant Source;
        public StatusEffectDefinition Definition;
        public string SourceAbilityId;
        public string EffectId;
        public AbilityDefinition Ability;
        public AbilityEffectDefinition Effect;
        public bool PeriodicDamage;
        public bool PeriodicHeal;
        public bool BreakOnDamage;

        public bool Indefinite => Remaining == CombatRules.IndefiniteDuration || Remaining == CombatRules.EventDuration;
        public bool Periodic => PeriodicDamage || PeriodicHeal;
    }

    public class StatusSet {
        readonly List<StatusInstance> items = new List<StatusInstance>();
        public IReadOnlyList<StatusInstance> Items => items;

        public bool Has(string kind) => Find(kind) != null;

        public StatusInstance Find(string kind) {
            foreach (StatusInstance item in items)
                if (Matches(item, kind))
                    return item;
            return null;
        }

        public StatusInstance FindRule(Func<StatusEffectDefinition, bool> rule) {
            foreach (StatusInstance item in items)
                if (item.Definition != null && rule(item.Definition))
                    return item;
            return null;
        }

        public bool HasRule(Func<StatusEffectDefinition, bool> rule) => FindRule(rule) != null;

        public StatusInstance Equivalent(StatusInstance incoming) {
            foreach (StatusInstance existing in items) {
                bool same = incoming.Periodic || existing.Periodic
                    ? incoming.Periodic && existing.Periodic
                        && existing.SourceAbilityId == incoming.SourceAbilityId && existing.EffectId == incoming.EffectId
                    : string.Equals(existing.Kind, incoming.Kind, StringComparison.OrdinalIgnoreCase);
                if (same)
                    return existing;
            }
            return null;
        }

        // Controls share their state identity. Periodics have independent
        // counters for each originating ability/effect.
        public StatusInstance Apply(StatusInstance incoming) {
            if (incoming == null || incoming.Remaining == 0)
                return null;
            if (incoming.Definition == null)
                incoming.Definition = EffectLibrary.FindStatus(incoming.Kind);
            StatusInstance existing = Equivalent(incoming);
            if (existing != null) {
                if (incoming.Definition != null && !incoming.Definition.refreshOnReapply)
                    return existing;
                items[items.IndexOf(existing)] = incoming;
                return incoming;
            }
            items.Add(incoming);
            return incoming;
        }

        public bool Contains(StatusInstance item) => items.Contains(item);
        public bool Remove(StatusInstance item) => item != null && items.Remove(item);
        public void Remove(string kind) => items.RemoveAll(item => Matches(item, kind));

        public List<StatusInstance> Periodics() {
            return items.FindAll(item => item.Periodic);
        }

        public List<StatusInstance> BreakOnHit() {
            return RemoveWhere(item => item.BreakOnDamage);
        }

        public List<StatusInstance> EndTurn() {
            var expired = new List<StatusInstance>();
            for (int i = items.Count - 1; i >= 0; i--) {
                StatusInstance item = items[i];
                if (item.Remaining <= 0)
                    continue;
                item.Remaining--;
                if (item.Remaining == 0) {
                    expired.Add(item);
                    items.RemoveAt(i);
                }
            }
            return expired;
        }

        public List<StatusInstance> Cleanse(bool negativeOnly, bool skipOffensive) {
            return RemoveWhere(item => {
                StatusEffectDefinition definition = item.Definition;
                if (negativeOnly && (definition == null || definition.polarity != EffectPolarity.Negative))
                    return false;
                return !skipOffensive || definition == null || !definition.offensive;
            });
        }

        List<StatusInstance> RemoveWhere(Predicate<StatusInstance> predicate) {
            var removed = items.FindAll(predicate);
            items.RemoveAll(predicate);
            return removed;
        }

        static bool Matches(StatusInstance item, string kind) {
            if (item == null || string.IsNullOrEmpty(kind))
                return false;
            return string.Equals(item.Kind, kind, StringComparison.OrdinalIgnoreCase)
                || (item.Definition != null && item.Definition.Matches(kind));
        }
    }
}
