using System.Collections.Generic;

namespace HexCombat {
    public class StatusInstance {
        public string Name;
        public string Kind;
        public int Remaining;
        public int Magnitude;
        public string EffectType;
        public string Family;
        public Combatant Source;
        public StatusEffectDefinition Definition;
        public string SourceAbilityId;
        public bool UntilSourceNextTurn;
        public bool StartsCooldownOnExpire;

        public bool Indefinite {
            get { return Remaining == CombatRules.IndefiniteDuration; }
        }
    }

    public class StatusSet {
        readonly List<StatusInstance> items = new List<StatusInstance>();

        public IReadOnlyList<StatusInstance> Items {
            get { return items; }
        }

        public bool Has(string kind) {
            return Find(kind) != null;
        }

        public StatusInstance Find(string kind) {
            for (int i = 0; i < items.Count; i++) {
                if (Matches(items[i], kind))
                    return items[i];
            }

            return null;
        }

        public StatusInstance FindRule(System.Func<StatusEffectDefinition, bool> rule) {
            if (rule == null)
                return null;
            for (int i = 0; i < items.Count; i++) {
                StatusEffectDefinition definition = DefinitionOf(items[i]);
                if (definition != null && rule(definition))
                    return items[i];
            }

            return null;
        }

        public bool HasRule(System.Func<StatusEffectDefinition, bool> rule) {
            return FindRule(rule) != null;
        }

        public void Apply(StatusInstance incoming) {
            if (incoming == null)
                return;
            if (incoming.Definition == null)
                incoming.Definition = EffectLibrary.FindStatus(incoming.Kind);

            for (int i = 0; i < items.Count; i++) {
                if (items[i].Name != incoming.Name)
                    continue;
                bool refresh = incoming.Definition == null || incoming.Definition.refreshOnReapply;
                if (!refresh)
                    return;
                items[i].Remaining = incoming.Remaining;
                items[i].Magnitude = incoming.Magnitude;
                items[i].Source = incoming.Source;
                items[i].Definition = incoming.Definition;
                items[i].Kind = incoming.Kind;
                items[i].SourceAbilityId = incoming.SourceAbilityId;
                items[i].UntilSourceNextTurn = incoming.UntilSourceNextTurn;
                items[i].StartsCooldownOnExpire = incoming.StartsCooldownOnExpire;
                items[i].EffectType = incoming.EffectType;
                items[i].Family = incoming.Family;
                return;
            }

            items.Add(incoming);
        }

        public void Remove(string kind) {
            items.RemoveAll(item => Matches(item, kind));
        }

        public void Remove(StatusInstance item) {
            if (item != null)
                items.Remove(item);
        }

        // Quita efectos negativos. Si skipOffensive es verdadero, deja los ofensivos.
        public List<StatusInstance> Cleanse(bool negativeOnly, bool skipOffensive) {
            var removed = new List<StatusInstance>();
            for (int i = items.Count - 1; i >= 0; i--) {
                StatusInstance item = items[i];
                StatusEffectDefinition definition = DefinitionOf(item);
                if (negativeOnly && (definition == null || definition.polarity != EffectPolarity.Negative))
                    continue;
                if (skipOffensive && definition != null && definition.offensive)
                    continue;
                removed.Add(item);
                items.RemoveAt(i);
            }

            return removed;
        }

        // "Hasta tu siguiente turno": se disipa cuando el origen vuelve a actuar.
        public List<StatusInstance> ExpireFromSource(Combatant source) {
            var expired = new List<StatusInstance>();
            if (source == null)
                return expired;

            for (int i = items.Count - 1; i >= 0; i--) {
                StatusInstance item = items[i];
                if (!item.UntilSourceNextTurn || item.Source != source)
                    continue;
                expired.Add(item);
                items.RemoveAt(i);
            }

            return expired;
        }

        public int TickDots(System.Action<StatusInstance> onDot) {
            return TickDots(onDot, null);
        }

        public int TickDots(System.Action<StatusInstance> onDot, System.Action<StatusInstance> onExpire) {
            int expired = 0;
            for (int i = items.Count - 1; i >= 0; i--) {
                StatusInstance item = items[i];
                StatusEffectDefinition definition = DefinitionOf(item);
                if (item.Kind == "dot" || item.Kind == "hot"
                    || (definition != null && (definition.periodicDamage || definition.periodicHeal)))
                    onDot(item);
                if (item.Indefinite || item.UntilSourceNextTurn || item.Remaining <= 0)
                    continue;
                item.Remaining -= 1;
                if (item.Remaining <= 0) {
                    items.RemoveAt(i);
                    expired += 1;
                    if (onExpire != null)
                        onExpire(item);
                }
            }

            return expired;
        }

        static bool Matches(StatusInstance item, string kind) {
            if (item == null || string.IsNullOrEmpty(kind))
                return false;
            if (item.Kind == kind)
                return true;
            StatusEffectDefinition definition = DefinitionOf(item);
            return definition != null && definition.Matches(kind);
        }

        static StatusEffectDefinition DefinitionOf(StatusInstance item) {
            if (item == null)
                return null;
            if (item.Definition == null)
                item.Definition = EffectLibrary.FindStatus(item.Kind);
            return item.Definition;
        }
    }
}
