using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HexCombat {
    public class CombatHud : MonoBehaviour {
        const float Gap = 8f;
        const bool ShowDicePanel = false;
        readonly List<HudButton> buttons = new List<HudButton>();
        readonly List<RectTransform> blockers = new List<RectTransform>();
        readonly List<RosterCard> cards = new List<RosterCard>();
        Font font;
        Sprite quad;
        Text turnText;
        Text hintText;
        Text logLine;
        RectTransform abilityRow;
        RectTransform passiveRow;
        RectTransform reactionRow;
        RectTransform turnRow;
        RectTransform teamOneList;
        RectTransform teamTwoList;
        RectTransform victoryPanel;
        Text victoryText;
        RectTransform canvasRoot;
        HudButton pauseButton;
        RectTransform tooltip;
        Text tooltipText;
        RectTransform trapTip;
        Text trapTipText;
        RectTransform dicePanel;
        Text diceTitle;
        Text diceSubtitle;
        Text diceStatus;
        readonly List<Text> diceValues = new List<Text>();
        readonly List<Text> diceLabels = new List<Text>();
        RectTransform statsHover;
        Combatant statsOwner;
        string shownKey = "";

        public bool BlocksBoard { get; private set; }

        public void Build() {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            quad = WhiteQuad();

            GameObject canvasObject = new GameObject("CombatHud");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = canvasObject.GetComponent<RectTransform>();
            canvasRoot = root;

            RectTransform turnPanel = Section(root, "Turno", new Color(0.08f, 0.10f, 0.14f, 1f), new Vector2(0f, 1f), new Vector2(0.46f, 1f), new Vector2(12f, -168f), new Vector2(-6f, -8f));
            Title(turnPanel, "Turno");
            turnText = Label(turnPanel, "TurnText", 20, TextAnchor.UpperLeft);
            turnText.rectTransform.offsetMin = new Vector2(12f, 36f);
            turnText.rectTransform.offsetMax = new Vector2(-12f, -32f);
            hintText = Label(turnPanel, "Hint", 15, TextAnchor.LowerLeft);
            hintText.rectTransform.offsetMin = new Vector2(12f, 8f);
            hintText.rectTransform.offsetMax = new Vector2(-12f, -118f);
            blockers.Add(turnPanel);

            RectTransform logPanel = Section(root, "Registro", new Color(0.08f, 0.10f, 0.14f, 1f), new Vector2(0.46f, 1f), new Vector2(1f, 1f), new Vector2(6f, -168f), new Vector2(-12f, -8f));
            Title(logPanel, "Registro");
            logLine = Label(logPanel, "Log", 16, TextAnchor.UpperLeft);
            logLine.rectTransform.offsetMin = new Vector2(12f, 8f);
            logLine.rectTransform.offsetMax = new Vector2(-12f, -32f);
            blockers.Add(logPanel);

            RectTransform teamOne = Section(root, "Team1", new Color(0.09f, 0.14f, 0.22f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(12f, 268f), new Vector2(312f, -180f));
            Title(teamOne, "Equipo 1 · Aventureros");
            teamOneList = Inner(teamOne, "Team1List");
            blockers.Add(teamOne);

            RectTransform teamTwo = Section(root, "Team2", new Color(0.22f, 0.10f, 0.10f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-312f, 268f), new Vector2(-12f, -180f));
            Title(teamTwo, "Equipo 2 · DM");
            teamTwoList = Inner(teamTwo, "Team2List");
            blockers.Add(teamTwo);

            RectTransform bottom = Section(root, "Bottom", new Color(0.07f, 0.08f, 0.11f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 256f));
            blockers.Add(bottom);

            RectTransform abilitySection = Section(bottom, "Habilidades", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -128f), new Vector2(-8f, -8f));
            Title(abilitySection, "Habilidades");
            abilityRow = Band(abilitySection, "AbilityRow", 8f, 8f, 78f);

            RectTransform passiveSection = Section(bottom, "Pasivas", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(0f, 0f), new Vector2(0.50f, 0f), new Vector2(8f, 72f), new Vector2(-4f, 120f));
            Title(passiveSection, "Pasivas");
            passiveRow = Band(passiveSection, "PassiveRow", 8f, 6f, 28f);

            RectTransform reactionSection = Section(bottom, "Reacciones", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(0.50f, 0f), new Vector2(1f, 0f), new Vector2(4f, 72f), new Vector2(-8f, 120f));
            Title(reactionSection, "Reacciones");
            reactionRow = Band(reactionSection, "ReactionRow", 8f, 6f, 28f);

            // Apoyo queda oculto mientras Bendición e Inspiración estén fuera.
            RectTransform turnSection = Section(bottom, "Acciones", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 8f), new Vector2(-8f, 64f));
            Title(turnSection, "Acciones de turno");
            turnRow = Band(turnSection, "TurnRow", 8f, 6f, 34f);

            victoryPanel = Section(root, "Victory", new Color(0.07f, 0.08f, 0.11f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            victoryPanel.pivot = new Vector2(0.5f, 0.5f);
            victoryPanel.sizeDelta = new Vector2(560f, 280f);
            victoryPanel.anchoredPosition = Vector2.zero;
            victoryText = Label(victoryPanel, "VictoryText", 28, TextAnchor.UpperCenter);
            victoryText.rectTransform.offsetMin = new Vector2(24f, 110f);
            victoryText.rectTransform.offsetMax = new Vector2(-24f, -24f);
            blockers.Add(victoryPanel);
            victoryPanel.gameObject.SetActive(false);

            pauseButton = Button(root, "Menú", new Vector2(0f, 0f), new Vector2(120f, 40f), () => {
                CombatSession session = CombatSession.Current;
                if (session != null)
                    session.OpenPause();
            }, new Color(0.18f, 0.20f, 0.24f, 1f));
            pauseButton.Rect.anchorMin = new Vector2(1f, 1f);
            pauseButton.Rect.anchorMax = new Vector2(1f, 1f);
            pauseButton.Rect.pivot = new Vector2(1f, 1f);
            pauseButton.Rect.anchoredPosition = new Vector2(-16f, -176f);
            blockers.Add(pauseButton.Rect);

            tooltip = Section(root, "Stats", new Color(0.05f, 0.06f, 0.09f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            tooltip.anchorMin = new Vector2(0.5f, 0.5f);
            tooltip.anchorMax = new Vector2(0.5f, 0.5f);
            tooltip.pivot = new Vector2(0f, 1f);
            tooltip.sizeDelta = new Vector2(300f, 230f);
            tooltipText = Label(tooltip, "StatsText", 16, TextAnchor.UpperLeft);
            tooltip.gameObject.SetActive(false);

            trapTip = Section(root, "TrapInfo", new Color(0.07f, 0.08f, 0.11f, 0.96f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            trapTip.anchorMin = new Vector2(0.5f, 0.5f);
            trapTip.anchorMax = new Vector2(0.5f, 0.5f);
            trapTip.pivot = new Vector2(0f, 1f);
            trapTip.sizeDelta = new Vector2(250f, 118f);
            trapTipText = Label(trapTip, "TrapText", 16, TextAnchor.UpperLeft);
            trapTipText.rectTransform.offsetMin = new Vector2(12f, 8f);
            trapTipText.rectTransform.offsetMax = new Vector2(-12f, -8f);
            Image trapImage = trapTip.GetComponent<Image>();
            if (trapImage != null)
                trapImage.raycastTarget = false;
            trapTip.gameObject.SetActive(false);

            dicePanel = Section(root, "Dice", new Color(0.06f, 0.07f, 0.10f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            dicePanel.pivot = new Vector2(0.5f, 0.5f);
            dicePanel.sizeDelta = new Vector2(300f, 230f);
            diceTitle = Label(dicePanel, "DiceTitle", 20, TextAnchor.UpperCenter);
            diceTitle.rectTransform.offsetMin = new Vector2(12f, 188f);
            diceTitle.rectTransform.offsetMax = new Vector2(-12f, -10f);
            diceSubtitle = Label(dicePanel, "DiceSubtitle", 15, TextAnchor.UpperCenter);
            diceSubtitle.rectTransform.offsetMin = new Vector2(12f, 160f);
            diceSubtitle.rectTransform.offsetMax = new Vector2(-12f, -42f);
            diceStatus = Label(dicePanel, "DiceStatus", 16, TextAnchor.LowerCenter);
            diceStatus.rectTransform.offsetMin = new Vector2(12f, 10f);
            diceStatus.rectTransform.offsetMax = new Vector2(-12f, -188f);
            Image diceImage = dicePanel.GetComponent<Image>();
            if (diceImage != null)
                diceImage.raycastTarget = false;
            dicePanel.gameObject.SetActive(false);
        }

        // Mientras las tiradas estén fuera de la presentación, el panel no se muestra ni detiene el combate.
        public IEnumerator PlayDice(IList<DiceReveal> reveals, TeamId viewer) {
            if (dicePanel == null || reveals == null || !ShowDicePanel)
                yield break;

            for (int i = 0; i < reveals.Count; i++) {
                DiceReveal reveal = reveals[i];
                if (reveal == null || reveal.Faces.Count == 0)
                    continue;
                if (reveal.OnlyTeam != null && reveal.OnlyTeam.Value != viewer)
                    continue;

                ShowDiceReveal(reveal);
                float elapsed = 0f;
                float nextShuffle = 0f;
                while (elapsed < 1f) {
                    if (elapsed >= nextShuffle) {
                        ShuffleDice(reveal);
                        nextShuffle += 0.06f;
                    }

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                RevealDice(reveal);
                yield return new WaitForSeconds(1f);
            }

            dicePanel.gameObject.SetActive(false);
        }

        void ShowDiceReveal(DiceReveal reveal) {
            dicePanel.SetAsLastSibling();
            dicePanel.gameObject.SetActive(true);
            diceTitle.text = reveal.Title;
            diceSubtitle.text = reveal.Subtitle;
            diceStatus.text = "Tirando...";
            EnsureDiceSlots(reveal.Faces.Count);
            PlaceDicePanel();
            for (int i = 0; i < diceValues.Count; i++) {
                bool used = i < reveal.Faces.Count;
                diceValues[i].transform.parent.gameObject.SetActive(used);
                if (!used)
                    continue;
                diceLabels[i].text = reveal.Faces[i].Label;
                diceValues[i].color = Color.white;
            }
        }

        void ShuffleDice(DiceReveal reveal) {
            for (int i = 0; i < reveal.Faces.Count && i < diceValues.Count; i++) {
                int sides = reveal.Faces[i].Sides;
                diceValues[i].text = UnityEngine.Random.Range(1, sides + 1).ToString();
            }
        }

        void RevealDice(DiceReveal reveal) {
            string status = "Resultado";
            for (int i = 0; i < reveal.Faces.Count && i < diceValues.Count; i++) {
                DieFace face = reveal.Faces[i];
                diceValues[i].text = face.Value.ToString();
                if (face.CriticalFailure) {
                    diceValues[i].color = new Color(1f, 0.45f, 0.38f, 1f);
                    status = "Fallo crítico";
                } else if (face.CriticalSuccess) {
                    diceValues[i].color = new Color(1f, 0.86f, 0.38f, 1f);
                    status = "Acierto crítico";
                }
            }

            diceStatus.text = status;
        }

        void EnsureDiceSlots(int count) {
            while (diceValues.Count < count) {
                int index = diceValues.Count;
                RectTransform slot = Panel(dicePanel, "Die" + index, new Color(0.14f, 0.16f, 0.22f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(96f, 96f);
                Text value = Label(slot, "Value", 34, TextAnchor.MiddleCenter);
                value.rectTransform.offsetMin = new Vector2(4f, 28f);
                value.rectTransform.offsetMax = new Vector2(-4f, -6f);
                Text label = Label(slot, "Label", 13, TextAnchor.LowerCenter);
                label.rectTransform.offsetMin = new Vector2(4f, 4f);
                label.rectTransform.offsetMax = new Vector2(-4f, -68f);
                diceValues.Add(value);
                diceLabels.Add(label);
            }

            float width = Mathf.Max(300f, 36f + count * 108f);
            dicePanel.sizeDelta = new Vector2(width, 230f);
            float start = -((count - 1) * 108f) * 0.5f;
            for (int i = 0; i < count; i++) {
                RectTransform slot = diceValues[i].transform.parent as RectTransform;
                slot.anchoredPosition = new Vector2(start + i * 108f, -10f);
            }
        }

        // El centro del tablero queda libre. Si ese hueco no alcanza, el panel va al centro de la pantalla.
        void PlaceDicePanel() {
            Rect canvas = canvasRoot.rect;
            float left = 328f;
            float right = canvas.width - 328f;
            float bottom = 272f;
            float top = canvas.height - 184f;
            float freeWidth = right - left;
            float freeHeight = top - bottom;
            Vector2 size = dicePanel.sizeDelta;
            if (freeWidth >= size.x + 16f && freeHeight >= size.y + 16f) {
                float x = (left + right) * 0.5f - canvas.width * 0.5f;
                float y = (bottom + top) * 0.5f - canvas.height * 0.5f;
                dicePanel.anchoredPosition = new Vector2(x, y);
                return;
            }

            dicePanel.anchoredPosition = Vector2.zero;
        }

        public void ShowTrapInfo(string text, Vector2 screen) {
            if (trapTip == null)
                return;

            trapTipText.text = text;
            trapTip.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, screen, null, out Vector2 local);
            trapTip.anchoredPosition = local + new Vector2(18f, -14f);
        }

        public void HideTrapInfo() {
            if (trapTip != null)
                trapTip.gameObject.SetActive(false);
        }

        void Update() {
            RefreshStatsTooltip();
            AnimateButtons();
        }

        public void Refresh(CombatSession session) {
            if (turnText == null)
                return;

            Combatant active = session.Turns.Active;
            string title = "Ronda " + session.Turns.Round;
            if (session.Winner == TeamId.Team1)
                title += "\nGana el Equipo 1";
            else if (session.Winner == TeamId.Team2)
                title += "\nGana el Equipo 2";
            else if (active == null)
                title += "\nSin ficha activa";
            else {
                title += "\nActúa " + active.DisplayName;
                title += "\nPM " + active.Movement.MovePoints + "   PA " + active.Movement.ActionPoints;
                if (!active.Movement.CanWalk())
                    title += "   Movimiento cerrado";
            }

            title += "\nControlas " + (session.LocalTeam == TeamId.Team1 ? "Equipo 1" : "Equipo 2")
                + (session.Multiplayer ? " · multijugador" : " · contra IA");
            turnText.text = title;

            if (session.WaitingReaction)
                hintText.text = "Elige una reacción disponible o pulsa Pasar.";
            else if (!string.IsNullOrEmpty(session.ArmedName))
                hintText.text = "Preparada: " + session.ArmedName + ". Clic izquierdo confirma el objetivo.";
            else
                hintText.text = "Clic derecho: ver camino. Soltar: mover. Clic en una ficha: seleccionarla.";

            logLine.text = session.RecentLog(5);
            ShowVictory(session);
            string key = session.ActionKey();
            if (key != shownKey) {
                shownKey = key;
                RebuildActions(session, active);
            }

            RebuildRoster(teamOneList, session, TeamId.Team1);
            RebuildRoster(teamTwoList, session, TeamId.Team2);
            RefreshButtonState(session);
        }

        public bool Hit(Vector2 screen, out HudButton button) {
            if (pauseButton != null && pauseButton.Rect != null
                && RectTransformUtility.RectangleContainsScreenPoint(pauseButton.Rect, screen, null)) {
                button = pauseButton;
                return true;
            }

            for (int i = buttons.Count - 1; i >= 0; i--) {
                if (buttons[i].Rect != null && RectTransformUtility.RectangleContainsScreenPoint(buttons[i].Rect, screen, null)) {
                    button = buttons[i];
                    return true;
                }
            }

            button = null;
            return false;
        }

        public Combatant CardAt(Vector2 screen) {
            for (int i = cards.Count - 1; i >= 0; i--) {
                if (cards[i].Rect != null && RectTransformUtility.RectangleContainsScreenPoint(cards[i].Rect, screen, null))
                    return cards[i].Fighter;
            }

            return null;
        }

        public bool Contains(Vector2 screen) {
            if (Hit(screen, out _))
                return true;
            for (int i = 0; i < blockers.Count; i++) {
                if (blockers[i] != null && blockers[i].gameObject.activeInHierarchy
                    && RectTransformUtility.RectangleContainsScreenPoint(blockers[i], screen, null))
                    return true;
            }

            return false;
        }

        void ShowVictory(CombatSession session) {
            if (victoryPanel == null)
                return;

            bool won = session.Winner != null;
            victoryPanel.gameObject.SetActive(won);
            if (!won)
                return;

            string team = session.Winner == TeamId.Team1 ? "Equipo 1 · Aventureros" : "Equipo 2 · DM";
            victoryText.text = "Victoria\nGana " + team;
        }

        void RebuildActions(CombatSession session, Combatant active) {
            buttons.Clear();
            Clear(abilityRow);
            Clear(passiveRow);
            Clear(reactionRow);
            Clear(turnRow);
            if (session.Winner != null) {
                ClearVictoryButtons();
                HudButton again = Button(victoryPanel, "Continuar", new Vector2(180f, 28f), new Vector2(200f, 56f), session.ContinueToMenu, new Color(0.22f, 0.42f, 0.30f, 1f));
                again.Rect.anchorMin = new Vector2(0f, 0f);
                again.Rect.anchorMax = new Vector2(0f, 0f);
                again.Rect.pivot = new Vector2(0f, 0f);
                return;
            }

            if (active == null)
                return;

            if (session.WaitingReaction) {
                FillReactions(session);
                return;
            }

            FillPassives(active);
            var reactions = new List<string>();
            foreach (AbilityDefinition ability in active.Known)
                if (ability.modality == "reaction")
                    reactions.Add(ability.name + (ability.IsDefined ? "" : " (pendiente)"));
            if (reactions.Count > 0 && active.Team == session.LocalTeam)
                Note(reactionRow, "Reacciones: " + string.Join(" · ", reactions));
            FillTurnActions(session, active);
            FillAbilities(session, active);
        }

        void FillAbilities(CombatSession session, Combatant active) {
            Canvas.ForceUpdateCanvases();
            if (active.Team != session.LocalTeam) {
                Note(abilityRow, "Tus habilidades aparecen cuando actúa tu equipo.");
                return;
            }

            var actions = new List<AbilityDefinition>();
            for (int i = 0; i < active.Known.Count; i++) {
                if (active.Known[i] != null && !active.Known[i].passive && active.Known[i].modality != "reaction")
                    actions.Add(active.Known[i]);
            }

            if (actions.Count == 0) {
                Note(abilityRow, "Esta ficha no tiene habilidades activas.");
                return;
            }

            float rowWidth = RowWidth(abilityRow);
            float width = (rowWidth - Gap * (actions.Count - 1)) / actions.Count;
            int fontSize = width < 118f ? 13 : 15;
            for (int i = 0; i < actions.Count; i++) {
                AbilityDefinition ability = actions[i];
                var plan = new AbilityPlan(active, ability);
                string availability = AbilityCaster.DesignProblem(ability) != null ? "Pendiente"
                    : active.CooldownOf(ability) > 0 ? "Espera " + active.CooldownOf(ability) : plan.Cost + " PA";
                string caption = ability.name + "\n" + RangeLabel(ability, plan.Range) + " · " + availability;
                float x = i * (width + Gap);
                HudButton button = Button(abilityRow, caption, new Vector2(x, 0f), new Vector2(width, 70f), () => session.Arm(active, ability), new Color(0.16f, 0.22f, 0.30f, 1f));
                button.Ability = ability;
                button.Owner = active;
                button.Caption.fontSize = fontSize;
            }
        }

        void FillPassives(Combatant active) {
            float x = 0f;
            int shown = 0;
            for (int i = 0; i < active.Known.Count; i++) {
                AbilityDefinition ability = active.Known[i];
                if (ability == null || !ability.passive)
                    continue;
                Text passive = Label(passiveRow, ability.name, 14, TextAnchor.MiddleLeft);
                RectTransform rect = passive.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(210f, 0f);
                rect.anchoredPosition = new Vector2(x, 0f);
                passive.text = ability.name + (ability.IsDefined ? "" : " · Pendiente");
                x += 218f;
                shown += 1;
            }

            if (shown == 0)
                Note(passiveRow, "Sin pasivas");
        }

        void FillReactions(CombatSession session) {
            IReadOnlyList<ReactionOption> options = session.ReactionOptions;
            float rowWidth = RowWidth(reactionRow);
            float width = (rowWidth - Gap * options.Count) / (options.Count + 1);
            for (int i = 0; i < options.Count; i++) {
                ReactionOption option = options[i];
                string caption = option.Ability.name + " · " + option.Target.DisplayName;
                HudButton button = Button(reactionRow, caption, new Vector2(i * (width + Gap), 0f), new Vector2(width, 28f), () => session.ChooseReaction(option), new Color(0.28f, 0.20f, 0.16f, 1f));
                button.Caption.fontSize = 13;
            }
            Button(reactionRow, "Pasar", new Vector2(options.Count * (width + Gap), 0f), new Vector2(width, 28f), session.PassReaction, new Color(0.20f, 0.28f, 0.38f, 1f));
        }

        void FillTurnActions(CombatSession session, Combatant active) {
            float right = 0f;
            if (active.Team == session.LocalTeam)
                PlaceRight(turnRow, "Terminar turno", 160f, ref right, session.RequestEndTurn, new Color(0.20f, 0.38f, 0.26f, 1f), null);
            else if (!session.Multiplayer)
                Note(turnRow, "Espera a que termine el turno rival");

            if (session.Multiplayer)
                PlaceRight(turnRow, "Cambiar de equipo", 180f, ref right, session.SwitchLocalTeam, new Color(0.28f, 0.24f, 0.16f, 1f), "team");
        }

        void RefreshButtonState(CombatSession session) {
            for (int i = 0; i < buttons.Count; i++) {
                HudButton button = buttons[i];
                if (button.Ability != null) {
                    bool armed = session.ArmedId == button.Ability.id && session.ArmedOwner == button.Owner;
                    button.BaseColor = armed ? new Color(0.72f, 0.56f, 0.16f, 1f)
                        : session.UnavailableReason(button.Owner, button.Ability) != null ? new Color(0.12f, 0.13f, 0.15f, 1f) : button.IdleColor;
                }
            }
        }

        void AnimateButtons() {
            MouseHover(out Vector2 screen);
            bool held = UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
            float step = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            AnimateButton(pauseButton, screen, held, step);
            for (int i = 0; i < buttons.Count; i++) {
                AnimateButton(buttons[i], screen, held, step);
            }
        }

        void AnimateButton(HudButton button, Vector2 screen, bool held, float step) {
                if (button == null || button.Rect == null || button.Image == null)
                    return;

                bool over = RectTransformUtility.RectangleContainsScreenPoint(button.Rect, screen, null);
                Color target = button.BaseColor;
                float scale = 1f;
                if (over && held) {
                    target = Color.Lerp(button.BaseColor, Color.black, 0.28f);
                    scale = 0.96f;
                } else if (over) {
                    target = Color.Lerp(button.BaseColor, Color.white, 0.22f);
                    scale = 1.03f;
                }

                button.Image.color = Color.Lerp(button.Image.color, target, step);
                button.Rect.localScale = Vector3.Lerp(button.Rect.localScale, new Vector3(scale, scale, 1f), step);
        }

        void RebuildRoster(RectTransform parent, CombatSession session, TeamId team) {
            for (int i = cards.Count - 1; i >= 0; i--) {
                if (cards[i].Team == team)
                    cards.RemoveAt(i);
            }

            if (team == TeamId.Team1)
                statsHover = null;

            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);

            int count = 0;
            IReadOnlyList<Combatant> roster = session.Turns.Roster;
            for (int i = 0; i < roster.Count; i++) {
                if (roster[i].Team == team)
                    count += 1;
            }

            Combatant selected = session.Selected != null ? session.Selected : session.Turns.Active;
            float cardHeight = count > 3 ? 118f : 148f;
            float y = -4f;
            for (int i = 0; i < roster.Count; i++) {
                Combatant fighter = roster[i];
                if (fighter.Team != team)
                    continue;

                bool chosen = selected == fighter;
                bool acting = session.Turns.Active == fighter;
                Color cardColor = chosen ? new Color(0.18f, 0.22f, 0.16f, 1f) : new Color(0.08f, 0.09f, 0.12f, 1f);
                RectTransform card = Panel(parent, fighter.DisplayName, cardColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, y - cardHeight), new Vector2(-4f, y));
                cards.Add(new RosterCard { Rect = card, Fighter = fighter, Team = team });
                Text text = Label(card, "Info", count > 3 ? 13 : 15, TextAnchor.UpperLeft);
                text.rectTransform.offsetMin = new Vector2(8f, 42f);
                text.rectTransform.offsetMax = new Vector2(-72f, -4f);
                string mark = "";
                if (chosen)
                    mark = "Elegida";
                if (acting)
                    mark += (mark.Length > 0 ? " · " : "") + "Turno";
                text.text = (mark.Length > 0 ? mark + "\n" : "")
                    + fighter.DisplayName + " · " + RoleName(fighter.CombatRole)
                    + "\nVida " + fighter.Health + "/" + fighter.MaxHealth
                    + "\nPM " + fighter.Movement.MovePoints + " · PA " + fighter.Movement.ActionPoints
                    + (fighter.CombatRole == Role.Tank ? " · PA def. " + fighter.Movement.DefensivePoints : "")
                    + StatusLine(fighter);
                if (chosen)
                    AddStatsHover(card, fighter);
                RectTransform barBack = Panel(card, "HpBack", new Color(0.12f, 0.14f, 0.16f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                barBack.pivot = new Vector2(0f, 0f);
                barBack.anchoredPosition = new Vector2(10f, 12f);
                barBack.sizeDelta = new Vector2(210f, 12f);
                RectTransform bar = Panel(card, "Hp", new Color(0.28f, 0.62f, 0.32f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                bar.pivot = new Vector2(0f, 0f);
                bar.anchoredPosition = new Vector2(10f, 12f);
                float width = fighter.MaxHealth <= 0 ? 0f : 210f * fighter.Health / fighter.MaxHealth;
                bar.sizeDelta = new Vector2(width, 12f);
                AddStatusChips(card, fighter);
                y -= cardHeight + 6f;
            }
        }

        static string StatusLine(Combatant fighter) {
            if (fighter.Statuses.Items.Count == 0)
                return "";

            string line = "\n";
            int limit = Mathf.Min(3, fighter.Statuses.Items.Count);
            for (int i = 0; i < limit; i++) {
                if (i > 0)
                    line += ", ";
                StatusInstance status = fighter.Statuses.Items[i];
                line += string.IsNullOrEmpty(status.Name) ? status.Kind : status.Name;
                line += status.Remaining > 0 ? " (" + status.Remaining + ")"
                    : status.Remaining == CombatRules.EventDuration ? " (evento)" : " (∞)";
            }

            if (fighter.Statuses.Items.Count > limit)
                line += "…";
            return line;
        }

        void AddStatusChips(RectTransform card, Combatant fighter) {
            float x = 10f;
            for (int i = 0; i < fighter.Statuses.Items.Count; i++) {
                StatusInstance status = fighter.Statuses.Items[i];
                EffectLibrary.ColorsOf(status.EffectType, status.Definition, out Color fill, out Color border);
                RectTransform edge = Panel(card, "Estado", border, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                edge.pivot = new Vector2(0f, 0f);
                edge.anchoredPosition = new Vector2(x, 28f);
                edge.sizeDelta = new Vector2(16f, 16f);
                RectTransform face = Panel(edge, "Color", fill, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
                face.offsetMin = new Vector2(2f, 2f);
                face.offsetMax = new Vector2(-2f, -2f);
                x += 18f;
                if (x > 180f)
                    break;
            }
        }

        void AddStatsHover(RectTransform card, Combatant fighter) {
            statsHover = Panel(card, "Ver stats", new Color(0.22f, 0.28f, 0.36f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            statsHover.pivot = new Vector2(1f, 0f);
            statsHover.anchorMin = new Vector2(1f, 0f);
            statsHover.anchorMax = new Vector2(1f, 0f);
            statsHover.anchoredPosition = new Vector2(-8f, 8f);
            statsHover.sizeDelta = new Vector2(64f, 22f);
            Text label = Label(statsHover, "StatsLabel", 13, TextAnchor.MiddleCenter);
            label.text = "Stats";
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            statsOwner = fighter;
        }

        void RefreshStatsTooltip() {
            if (tooltip == null)
                return;

            MouseHover(out Vector2 screen);
            bool show = statsHover != null && statsOwner != null
                && RectTransformUtility.RectangleContainsScreenPoint(statsHover, screen, null);
            tooltip.gameObject.SetActive(show);
            if (!show)
                return;

            tooltipText.text = DescribeStats(statsOwner);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, screen, null, out Vector2 local);
            tooltip.anchoredPosition = local + new Vector2(16f, -12f);
        }

        static void MouseHover(out Vector2 screen) {
            screen = Vector2.zero;
            if (UnityEngine.InputSystem.Mouse.current != null)
                screen = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
        }

        static string DescribeStats(Combatant fighter) {
            string text = fighter.DisplayName
                + "\nFUE " + fighter.Attributes[(int)AttributeId.STR]
                + "  DES " + fighter.Attributes[(int)AttributeId.DEX]
                + "  INT " + fighter.Attributes[(int)AttributeId.INT]
                + "\nCAR " + fighter.Attributes[(int)AttributeId.CHA]
                + "  RES " + fighter.Attributes[(int)AttributeId.RES]
                + "\nVida " + fighter.Health + "/" + fighter.MaxHealth
                + "\nResistencias";
            for (int i = 0; i < fighter.Resistances.Length; i++) {
                if (i % 3 == 0)
                    text += "\n";
                else
                    text += "  ";
                text += CombatRules.ResistanceTypeNames[i] + " " + fighter.Resistances[i];
            }

            return text;
        }

        HudButton PlaceRight(RectTransform parent, string caption, float width, ref float right, Action click, Color color, string utility) {
            HudButton button = Button(parent, caption, new Vector2(-right, 0f), new Vector2(width, 32f), click, color);
            button.Rect.anchorMin = new Vector2(1f, 0.5f);
            button.Rect.anchorMax = new Vector2(1f, 0.5f);
            button.Rect.pivot = new Vector2(1f, 0.5f);
            button.Rect.anchoredPosition = new Vector2(-right, 0f);
            button.Utility = utility;
            right += width + Gap;
            return button;
        }

        HudButton Button(RectTransform parent, string caption, Vector2 position, Vector2 size, Action click, Color color) {
            RectTransform rect = Panel(parent, caption, color, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Frame(rect);
            Text text = Label(rect, "Caption", 15, TextAnchor.MiddleCenter);
            text.text = caption;
            var button = new HudButton {
                Rect = rect,
                Click = click,
                Image = rect.GetComponent<Image>(),
                Caption = text,
                IdleColor = color,
                BaseColor = color
            };
            buttons.Add(button);
            return button;
        }

        void Note(RectTransform parent, string message) {
            Text text = Label(parent, "Note", 14, TextAnchor.MiddleLeft);
            text.text = message;
            text.color = new Color(0.82f, 0.84f, 0.88f, 1f);
        }

        RectTransform Section(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
            RectTransform rect = Panel(parent, name, color, anchorMin, anchorMax, offsetMin, offsetMax);
            Frame(rect);
            return rect;
        }

        static void Frame(RectTransform rect) {
            Outline outline = rect.gameObject.GetComponent<Outline>();
            if (outline == null)
                outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.42f, 0.48f, 0.58f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        RectTransform Inner(RectTransform parent, string name) {
            return Panel(parent, name, new Color(0f, 0f, 0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(6f, 6f), new Vector2(-6f, -30f));
        }

        RectTransform Band(RectTransform parent, string name, float left, float bottom, float height) {
            return Panel(parent, name, new Color(0f, 0f, 0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(left, bottom), new Vector2(-8f, bottom + height));
        }

        void Title(RectTransform parent, string caption) {
            Text title = Label(parent, "Title", 14, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.sizeDelta = new Vector2(0f, 24f);
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.rectTransform.offsetMin = new Vector2(10f, -24f);
            title.rectTransform.offsetMax = new Vector2(-8f, -2f);
            title.text = caption;
            title.color = new Color(0.78f, 0.82f, 0.88f, 1f);
        }

        static float RowWidth(RectTransform row) {
            float width = row != null ? row.rect.width : 0f;
            return width < 200f ? 1200f : width;
        }

        RectTransform Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            Image image = child.AddComponent<Image>();
            image.sprite = quad;
            image.color = color;
            image.raycastTarget = color.a > 0.01f;
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        Text Label(Transform parent, string name, int size, TextAnchor anchor) {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            Text text = child.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            Outline outline = child.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
            outline.effectDistance = new Vector2(1.1f, -1.1f);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 2f);
            rect.offsetMax = new Vector2(-8f, -2f);
            return text;
        }

        void ClearVictoryButtons() {
            if (victoryPanel == null)
                return;

            for (int i = victoryPanel.childCount - 1; i >= 0; i--) {
                Transform child = victoryPanel.GetChild(i);
                if (victoryText != null && child == victoryText.transform)
                    continue;
                Destroy(child.gameObject);
            }
        }

        static void Clear(RectTransform parent) {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        static string RangeLabel(AbilityDefinition ability, int range) {
            if (ability.target == "self")
                return "Uno mismo";
            if (range > CombatRules.FarRange)
                return range + " casillas";
            if (range == CombatRules.FarRange)
                return "Lejos";
            if (range <= 0)
                return "Sin objetivo";
            return "Cerca";
        }

        static string RoleName(Role role) {
            switch (role) {
                case Role.Tank: return "Tanque";
                case Role.Rdps: return "RDPS";
                case Role.Healer: return "Healer";
                case Role.Bard: return "Bardo";
                default: return "MDPS";
            }
        }

        static Sprite WhiteQuad() {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        }

        public class HudButton {
            public RectTransform Rect;
            public Action Click;
            public AbilityDefinition Ability;
            public Combatant Owner;
            public string Utility;
            public Image Image;
            public Text Caption;
            public Color IdleColor;
            public Color BaseColor;
        }

        class RosterCard {
            public RectTransform Rect;
            public Combatant Fighter;
            public TeamId Team;
        }
    }
}
