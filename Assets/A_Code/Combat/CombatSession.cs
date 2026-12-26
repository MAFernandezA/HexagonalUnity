using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace HexCombat {
    public class CombatSession : MonoBehaviour {
        public static CombatSession Current { get; private set; }
        public static bool IsRunning {
            get { return Current != null; }
        }

        public TurnManager Turns { get; private set; }
        public HexBoard Board { get; private set; }
        public Combatant ArmedOwner { get; private set; }
        public AbilityDefinition Armed { get; private set; }
        public TeamId? Winner { get; private set; }
        public TeamId LocalTeam {
            get { return reactionViewer ?? MatchSetup.LocalTeam; }
        }
        static readonly Color ControlMoveColor = BoardLook.ControlHighlight;
        public Combatant Selected { get; private set; }
        public bool Multiplayer {
            get { return MatchSetup.Multiplayer; }
        }

        public string ArmedId {
            get { return Armed != null ? Armed.id : ""; }
        }

        public string ArmedName {
            get { return Armed != null ? Armed.name : ""; }
        }

        AbilityCaster caster;
        AbilityCatalog catalog;
        CombatHud hud;
        CombatPause pause;
        TrapMarkers trapMarkers;
        TargetArrows targetArrows;
        FloatingCombatText healthPopups;
        Combatant actionTarget;
        GameObject piecePrefab;
        readonly List<Combatant> fighters = new List<Combatant>();
        readonly CombatLog log = new CombatLog();
        bool aiBusy;
        bool resolving;
        TeamId? reactionViewer;
        readonly List<ReactionOption> reactionOptions = new List<ReactionOption>();
        ReactionOption reactionDecision;
        bool decisionMade;
        int reactionVersion;
        public bool WaitingReaction => reactionOptions.Count > 0;
        public IReadOnlyList<ReactionOption> ReactionOptions => reactionOptions;
        MoveChoice previewChoice;
        bool previewHasChoice;
        bool movePreview;
        Vector3Int previewTile = new Vector3Int(int.MinValue, 0, 0);
        LineRenderer movePath;
        readonly List<Vector3Int> previewPath = new List<Vector3Int>();

        public void Begin(HexBoard board, GameObject prefab) {
            Current = this;
            Board = board;
            piecePrefab = prefab;
            Turns = new TurnManager();
            catalog = AbilityCatalog.Load();
            if (!CombatMath.SelfCheck())
                Debug.LogError("Las fórmulas no reproducen las reglas de V2.");
            if (!MatchSetup.Ready)
                MatchSetup.UseDefaults();
            if (prefab == null || !SpawnSides(prefab)) {
                Debug.LogError("No se pudieron colocar las fichas de combate.");
                return;
            }

            caster = new AbilityCaster(board, fighters, log);
            caster.BeforeDamage = OpenBeforeDamage;
            caster.ForcedMovement = MoveForced;
            caster.Summon = SummonMinion;
            caster.Revive = Revive;
            caster.OnCharmed = Turns.QueueFollower;
            caster.OnHit = OnCombatHit;
            caster.OnTrapChanged = RefreshTrapMarkers;
            foreach (Combatant fighter in fighters)
                fighter.StatusEnded = OnStatusEnded;

            GameAudio.Ensure().PlayCombatMusic();
            hud = gameObject.AddComponent<CombatHud>();
            hud.Build();
            pause = gameObject.AddComponent<CombatPause>();
            pause.Build(this);
            trapMarkers = gameObject.AddComponent<TrapMarkers>();
            targetArrows = gameObject.AddComponent<TargetArrows>();
            healthPopups = gameObject.AddComponent<FloatingCombatText>();
            healthPopups.Build();
            BuildMovePath();
            Turns.PieceTurnScheduled += OnPieceTurnScheduled;
            Turns.PieceTurnStarted += OnPieceTurnStarted;
            Turns.PieceTurnSkipped += OnPieceTurnSkipped;
            Turns.PieceTurnEnded += OnPieceTurnEnded;
            Turns.BlockEnded += caster.ArmTeamTraps;
            log.Add(MatchSetup.Multiplayer ? "Multijugador local." : "Contra la IA.");
            log.Add("Empieza " + TeamLabel(MatchSetup.StartingTeam) + ". Controlas " + TeamLabel(LocalTeam) + ".");
            StartCoroutine(StartBattleNextFrame());
        }

        void OnDestroy() {
            if (Current == this)
                Current = null;
        }

        public static void ShowHealthPopup(Combatant fighter, int applied) {
            if (Current != null && Current.healthPopups != null)
                Current.healthPopups.Show(fighter, applied);
        }

        public string RecentLog(int count) {
            return log.Recent(count, LocalTeam);
        }

        public string ActionKey() {
            Combatant active = Turns != null ? Turns.Active : null;
            string key = (active != null ? active.GetHashCode().ToString() : "0") + "/" + ArmedId
                + "/" + Turns.Round + "/" + LocalTeam + "/" + Winner + "/" + reactionVersion + "/" + resolving;
            if (active != null) {
                key += "/" + active.Movement.MovePoints + "/" + active.Movement.ActionPoints;
                foreach (AbilityDefinition ability in active.Known)
                    key += "/" + active.CooldownOf(ability) + "/" + active.UsesLeft(ability);
                foreach (StatusInstance status in active.Statuses.Items)
                    key += "/" + status.Kind + "/" + status.Remaining;
            }
            return key;
        }

        public string UnavailableReason(Combatant actor, AbilityDefinition ability) {
            return caster.UnavailableReason(actor, ability, Turns.Active == actor && !aiBusy && !resolving);
        }

        public void ChooseReaction(ReactionOption option) {
            if (!WaitingReaction || !reactionOptions.Contains(option))
                return;
            reactionDecision = option;
            decisionMade = true;
        }

        public void PassReaction() {
            if (WaitingReaction) {
                reactionDecision = null;
                decisionMade = true;
            }
        }

        IEnumerator WaitForReaction(List<ReactionOption> options) {
            if (options.Count == 0)
                yield break;
            Combatant owner = options[0].Owner;
            if (!MatchSetup.Multiplayer && owner.Team != MatchSetup.LocalTeam) {
                yield return caster.UseReaction(options[0]);
                yield break;
            }

            reactionViewer = owner.Team;
            reactionOptions.Clear();
            reactionOptions.AddRange(options);
            reactionDecision = null;
            decisionMade = false;
            reactionVersion++;
            Refresh();
            while (!decisionMade)
                yield return null;
            ReactionOption chosen = reactionDecision;
            reactionOptions.Clear();
            reactionViewer = null;
            reactionVersion++;
            Refresh();
            if (chosen != null)
                yield return caster.UseReaction(chosen);
        }

        IEnumerator OpenBeforeDamage(Combatant source, Combatant target) {
            if (target != Turns.Active || !target.IsAlive || source.Team == target.Team)
                yield break;
            yield return WaitForReaction(caster.BeforeDamageOptions(target));
        }

        IEnumerator CloseAction() {
            ActionResolution action = caster.CurrentAction;
            // Snapshot the roles/order, but reevaluate eligibility and the
            // remaining impact after each response.
            var candidates = new List<Combatant>(fighters);
            candidates.Sort(Turns.CompareOrder);
            foreach (Combatant tank in candidates) {
                if (tank == null || !tank.IsAlive || tank.CombatRole != Role.Tank)
                    continue;
                yield return WaitForReaction(caster.DefenseOptions(tank, action));
            }
            ConfirmDefeats();
            CheckWinner(action);
            caster.EndAction();
            Refresh();
        }

        void ConfirmDefeats() {
            bool changed;
            do {
                changed = false;
                foreach (Combatant fighter in fighters) {
                    if (fighter.IsMinion && fighter.Summoner != null && !fighter.Summoner.IsAlive && fighter.IsAlive)
                        fighter.ChangeHealth(-fighter.Health);
                    if (fighter.Health <= 0 && !fighter.DefeatConfirmed) {
                        fighter.ConfirmDefeat();
                        changed = true;
                    }
                }
            } while (changed);

            foreach (Combatant fighter in fighters) {
                if (fighter.Controller != null && !fighter.Controller.IsAlive) {
                    StatusInstance charm = fighter.Statuses.Find("embelesado");
                    if (charm != null)
                        fighter.ConsumeStatus(charm);
                    else
                        fighter.SetController(null);
                }
            }

            for (int i = fighters.Count - 1; i >= 0; i--) {
                Combatant fighter = fighters[i];
                if (!fighter.IsMinion || !fighter.DefeatConfirmed)
                    continue;
                caster.RemoveTrapsOf(fighter);
                fighters.RemoveAt(i);
                if (Selected == fighter) Selected = null;
                Destroy(fighter.gameObject);
            }
        }

        public void Arm(Combatant owner, AbilityDefinition ability) {
            if (Winner != null || caster == null || owner == null || owner.Team != LocalTeam || resolving || aiBusy)
                return;
            bool ownTurn = Turns.Active == owner;
            string reason = caster.UnavailableReason(owner, ability, ownTurn);
            if (reason != null) {
                log.Add(reason);
                Refresh();
                return;
            }

            if (ability.target == "self") {
                Armed = null;
                ArmedOwner = null;
                StartCoroutine(CastThenAfter(owner, ability, owner, owner.Cell, ownTurn));
                return;
            }
            if (Armed == ability && ArmedOwner == owner) {
                Armed = null;
                ArmedOwner = null;
            } else {
                Armed = ability;
                ArmedOwner = owner;
                if (ability.modality == "trap")
                    log.AddFor(owner.Team, ability.name + ": " + ability.description);
                else
                    log.Add(ability.name + ": " + ability.description);
            }
            Refresh();
        }

        public void RequestEndTurn() {
            if (Winner != null || Turns.Active == null || Turns.Active.Team != LocalTeam || aiBusy || resolving)
                return;
            Armed = null;
            ArmedOwner = null;
            Turns.EndPieceTurn();
        }



        void Update() {
            if (Turns == null || hud == null)
                return;
            if (pause != null && pause.IsOpen) {
                hud.HideTrapInfo();
                return;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;
            Vector2 screen = mouse.position.ReadValue();
            RefreshTrapHover(screen);
            if (Winner != null) {
                CancelMovePreview();
                if (mouse.leftButton.wasPressedThisFrame && hud.Hit(screen, out CombatHud.HudButton victoryButton))
                    victoryButton.Click();
                return;
            }
            if (WaitingReaction) {
                if (mouse.leftButton.wasPressedThisFrame && hud.Hit(screen, out CombatHud.HudButton reactionButton))
                    reactionButton.Click();
                return;
            }
            if (Turns.Active == null || resolving || aiBusy) {
                CancelMovePreview();
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame) {
                if (hud.Hit(screen, out CombatHud.HudButton button)) {
                    button.Click();
                    return;
                }
                Combatant card = hud.CardAt(screen);
                if (card != null) {
                    if (Armed != null && ArmedOwner != null && Armed.target != "tile")
                        ConfirmSelected(card, card.Cell);
                    else
                        Select(card);
                    return;
                }
                if (!hud.Contains(screen) && Armed != null && ArmedOwner != null && ArmedOwner.Team == LocalTeam)
                    ConfirmTarget();
                else if (!hud.Contains(screen) && Armed == null) {
                    Combatant clicked = CombatantUnderCursor();
                    if (clicked != null) Select(clicked);
                }
            }
            if (mouse.rightButton.wasPressedThisFrame && !hud.Contains(screen) && Turns.Active.Team == LocalTeam) {
                Armed = null;
                ArmedOwner = null;
                movePreview = true;
                previewTile = new Vector3Int(int.MinValue, 0, 0);
                UpdateMovePreview();
            } else if (movePreview) {
                if (Winner != null || Turns.Active == null || Turns.Active.Team != LocalTeam)
                    CancelMovePreview();
                else if (mouse.rightButton.isPressed)
                    UpdateMovePreview();
                else
                    FinishMovePreview(screen);
            }
        }

        public void OpenPause() {
            if (pause != null)
                pause.OpenPause();
        }

        public void ContinueToMenu() {
            Time.timeScale = 1f;
            MatchSetup.Ready = false;
            GameAudio.Ensure().PlayMenuMusic();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }

        IEnumerator StartBattleNextFrame() {
            yield return null;
            Turns.StartBattle(fighters, MatchSetup.StartingTeam);
            Refresh();
        }

        void OnPieceTurnScheduled(Combatant actor) {
            Armed = null;
            ArmedOwner = null;
            CancelMovePreview();
            Selected = actor;
            StartCoroutine(ResolveTurnStart(actor));
        }

        IEnumerator ResolveTurnStart(Combatant actor) {
            resolving = true;
            // Yield between skipped turns as well as between ordinary turns.
            yield return null;
            caster.BeginAction(actor);
            yield return caster.ApplyStartTurn(actor);
            yield return CloseAction();
            resolving = false;
            if (Winner == null)
                Turns.CompleteTurnStart(actor);
        }

        void OnPieceTurnStarted(Combatant actor) {
            log.Add("Turno de " + actor.DisplayName + ".");
            Refresh();
            if (!MatchSetup.Multiplayer && actor.Team != LocalTeam && Winner == null)
                StartCoroutine(RunAi(actor));
        }

        void OnPieceTurnEnded(Combatant actor) {
            caster.EndPieceTurn(actor);
            CheckWinner(null);
        }

        void OnPieceTurnSkipped(Combatant actor) {
            if (!string.IsNullOrEmpty(actor.SkipReason))
                log.Add(actor.SkipReason);
            Refresh();
        }

        IEnumerator RunAi(Combatant actor) {
            aiBusy = true;
            yield return new WaitForSeconds(0.5f);
            var used = new HashSet<string>();
            // Preparations are independent of ordinary PA.
            foreach (AbilityDefinition ability in actor.Known) {
                if (Winner != null || Turns.Active != actor || !actor.IsAlive)
                    break;
                if (ability.target != "self" || ability.modality != "active" || ability.actionCost != 0
                    || caster.UnavailableReason(actor, ability, true) != null)
                    continue;
                yield return ResolveCast(actor, ability, actor, actor.Cell, true, cast => { if (cast) used.Add(ability.id); });
            }
            if (Winner == null && Turns.Active == actor && actor.IsAlive)
                yield return TryEnemyCast(actor, used);

            Combatant foe = NearestEnemy(actor);
            if (Winner == null && Turns.Active == actor && actor.IsAlive && foe != null) {
                MoveChoice? best = null;
                int bestDistance = HexCoordinates.Distance(actor.Cell, foe.Cell);
                foreach (MoveChoice move in MoveValidator.Reachable(Board, fighters, actor)) {
                    int distance = HexCoordinates.Distance(move.Cell, foe.Cell);
                    if (distance < bestDistance || (distance == bestDistance && best.HasValue && move.Cost < best.Value.Cost)) {
                        bestDistance = distance;
                        best = move;
                    }
                }
                if (best.HasValue) {
                    resolving = true;
                    caster.BeginAction(actor);
                    yield return MoveAndTraps(actor, best.Value);
                    yield return CloseAction();
                    resolving = false;
                }
            }
            if (Winner == null && Turns.Active == actor && actor.IsAlive)
                yield return TryEnemyCast(actor, used);
            aiBusy = false;
            if (Winner == null && Turns.Active == actor)
                Turns.EndPieceTurn();
            else
                Refresh();
        }

        void ConfirmTarget() {
            if (Armed == null || ArmedOwner == null)
                return;
            Vector3Int tile = TileUnderCursor();
            Combatant clicked = CombatantUnderCursor();
            if (Armed.target == "defeatedAlly")
                clicked = fighters.Find(f => f.DefeatConfirmed && f.Cell == tile && f.Team == ArmedOwner.Team);
            ConfirmSelected(clicked, tile);
        }

        void ConfirmSelected(Combatant target, Vector3Int tile) {
            if (Armed == null || ArmedOwner == null || resolving)
                return;
            Combatant owner = ArmedOwner;
            AbilityDefinition ability = Armed;
            bool ownTurn = Turns.Active == owner;
            if (ability.target == "tile")
                StartCoroutine(CastThenAfter(owner, ability, null, tile, ownTurn));
            else if (target != null)
                StartCoroutine(CastThenAfter(owner, ability, target, target.Cell, ownTurn));
            else {
                log.Add("Ese clic no tiene un objetivo.");
                Refresh();
            }
        }

        void UpdateMovePreview() {
            Combatant actor = Turns.Active;
            Vector3Int tile = TileUnderCursor();
            if (tile == previewTile)
                return;
            previewTile = tile;
            previewHasChoice = actor != null && MoveValidator.TryChoice(Board, fighters, actor, tile, out previewChoice);
            previewPath.Clear();
            if (!previewHasChoice) {
                HideMovePath();
                return;
            }
            previewPath.AddRange(previewChoice.Path);
            ShowMovePath(previewPath);
        }

        void FinishMovePreview(Vector2 screen) {
            Combatant actor = Turns.Active;
            Vector3Int tile = TileUnderCursor();
            bool releasedOnHud = hud != null && hud.Contains(screen);
            MoveChoice choice = previewChoice;
            bool valid = previewHasChoice && previewChoice.Cell == tile;
            if (!valid && actor != null)
                valid = MoveValidator.TryChoice(Board, fighters, actor, tile, out choice);
            CancelMovePreview();
            if (releasedOnHud || actor == null || actor.Team != LocalTeam || !valid
                || !MoveValidator.IsValidChoice(Board, fighters, actor, choice))
                return;
            StartCoroutine(MoveThenAfter(actor, choice));
        }

        void CancelMovePreview() {
            movePreview = false;
            previewHasChoice = false;
            previewPath.Clear();
            previewTile = new Vector3Int(int.MinValue, 0, 0);
            HideMovePath();
        }

        void BuildMovePath() {
            GameObject pathObject = new GameObject("MovePath");
            pathObject.transform.SetParent(transform, false);
            movePath = pathObject.AddComponent<LineRenderer>();
            movePath.useWorldSpace = true;
            movePath.positionCount = 0;
            movePath.numCapVertices = 4;
            movePath.numCornerVertices = 4;
            movePath.sortingOrder = -8;
            movePath.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            movePath.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
                movePath.material = new Material(shader);
            movePath.startColor = BoardLook.PathLine;
            movePath.endColor = BoardLook.PathLine;
            float width = 0.08f;
            if (Board != null) {
                foreach (HexTile tile in Board.Tiles) {
                    foreach (Vector3Int neighbor in Board.Neighbors(tile.position)) {
                        float step = Vector3.Distance(Board.tilemap.CellToWorld(tile.position), Board.tilemap.CellToWorld(neighbor));
                        if (step > 0f)
                            width = step * 0.16f;
                        break;
                    }

                    break;
                }
            }

            movePath.startWidth = width;
            movePath.endWidth = width;
            movePath.enabled = false;
        }

        void ShowMovePath(List<Vector3Int> path) {
            if (movePath == null || Board == null || path == null || path.Count < 2) {
                HideMovePath();
                return;
            }

            movePath.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++) {
                Vector3 world = Board.tilemap.CellToWorld(path[i]);
                world.z = -0.4f;
                movePath.SetPosition(i, world);
            }

            movePath.enabled = true;
        }

        void HideMovePath() {
            if (movePath == null)
                return;
            movePath.positionCount = 0;
            movePath.enabled = false;
        }

        IEnumerator MoveForced(Combatant actor, Vector3Int[] path) {
            if (path == null || path.Length < 2 || path[0] != actor.Cell)
                yield break;
            for (int i = 1; i < path.Length; i++) {
                if (!actor.IsAlive || !Board.IsTileAvailable(path[i]) || HexCoordinates.Distance(actor.Cell, path[i]) != 1)
                    break;
                actor.Piece.MoveTo(path[i]);
                yield return caster.TriggerTraps(actor);
                if (MoveValidator.IsInEnemyControl(Board, fighters, actor, path[i]))
                    actor.Movement.CloseMovement();
            }
            Refresh();
        }

        IEnumerator MoveAndTraps(Combatant actor, MoveChoice choice) {
            if (!MoveValidator.IsValidChoice(Board, fighters, actor, choice))
                yield break;
            if (choice.Shortcut && !actor.Movement.SpendMove(1))
                yield break;
            // Execute the exact previewed path. A trap may interrupt the route.
            for (int i = 1; i < choice.Path.Length; i++) {
                Vector3Int step = choice.Path[i];
                if (!actor.IsAlive || actor.Statuses.Has("stun") || actor.Statuses.Has("paralyze")
                    || !Board.IsTileAvailable(step) || HexCoordinates.Distance(actor.Cell, step) != 1
                    || !MoveValidator.ApproachAllowed(actor, actor.Cell, step))
                    break;
                if (!choice.Shortcut && !actor.Movement.SpendMove(1))
                    break;
                actor.Piece.MoveTo(step);
                bool controlled = MoveValidator.IsInEnemyControl(Board, fighters, actor, step);
                if (controlled)
                    actor.Movement.CloseMovement();
                yield return caster.TriggerTraps(actor);
                if (controlled) break;
            }
            log.Add(actor.DisplayName + " se mueve. PM " + actor.Movement.MovePoints + " · PA " + actor.Movement.ActionPoints + ".");
            Refresh();
        }

        IEnumerator MoveThenAfter(Combatant actor, MoveChoice choice) {
            resolving = true;
            caster.BeginAction(actor);
            yield return MoveAndTraps(actor, choice);
            yield return CloseAction();
            resolving = false;
            AfterAction(actor);
        }

        IEnumerator CastThenAfter(Combatant actor, AbilityDefinition ability, Combatant target, Vector3Int tile, bool ownTurn) {
            bool cast = false;
            yield return ResolveCast(actor, ability, target, tile, ownTurn, value => cast = value);
            if (cast) AfterAction(actor);
            else Refresh();
        }

        IEnumerator ResolveCast(Combatant actor, AbilityDefinition ability, Combatant target, Vector3Int tile, bool ownTurn, Action<bool> completed) {
            resolving = true;
            caster.BeginAction(actor);
            ShowActionArrow(actor, ability, target);
            bool cast = false;
            yield return caster.TryCast(actor, ability, target, tile, ownTurn, value => cast = value);
            ClearActionArrow();
            if (cast) {
                Armed = null;
                ArmedOwner = null;
                yield return CloseAction();
            } else {
                caster.EndAction();
            }
            resolving = false;
            Refresh();
            completed?.Invoke(cast);
        }

        void ShowActionArrow(Combatant actor, AbilityDefinition ability, Combatant target) {
            ClearActionArrow();
            if (actor == null || ability == null || target == null || target == actor)
                return;
            if (ability.target != "enemy" && ability.target != "ally")
                return;
            if (caster.TargetBlock(actor, ability, target) != null)
                return;

            actionTarget = target;
            if (targetArrows != null)
                targetArrows.ShowPrimary(actor, target, HexStep());
        }

        void ClearActionArrow() {
            actionTarget = null;
            if (targetArrows != null)
                targetArrows.Clear();
        }

        void OnCombatHit(Combatant source, Combatant victim) {
            if (actionTarget == null || victim == null || victim == actionTarget || source == null)
                return;
            if (targetArrows != null)
                targetArrows.ShowConsequence(source, victim, HexStep());
        }

        float HexStep() {
            if (Board == null || Board.tilemap == null)
                return 1f;

            foreach (HexTile tile in Board.Tiles) {
                foreach (Vector3Int neighbor in Board.Neighbors(tile.position)) {
                    float step = Vector3.Distance(Board.tilemap.CellToWorld(tile.position), Board.tilemap.CellToWorld(neighbor));
                    if (step > 0f)
                        return step;
                }
            }

            return 1f;
        }



        void AfterAction(Combatant actor) {
            Refresh();
            if (Winner != null || Turns.Active != actor || aiBusy)
                return;
            if (!actor.IsAlive || (!MoveValidator.CanWalk(actor) && actor.Movement.ActionPoints == 0 && !HasFreeAbility(actor)))
                Turns.EndPieceTurn();
        }

        bool HasFreeAbility(Combatant actor) {
            foreach (AbilityDefinition ability in actor.Known) {
                if (ability.passive || ability.modality == "reaction")
                    continue;
                if (new AbilityPlan(actor, ability).Cost == 0 && caster.UnavailableReason(actor, ability, true) == null)
                    return true;
            }
            return false;
        }

        void CheckWinner(ActionResolution action) {
            if (Winner != null)
                return;
            bool oneLost = Turns.CountLiving(TeamId.Team1) == 0;
            bool twoLost = Turns.CountLiving(TeamId.Team2) == 0;
            Winner = ActionResolution.DetermineWinner(oneLost, twoLost, action);
            if (Winner != null) {
                Turns.Stop();
                log.Add("Victoria. Gana " + TeamLabel(Winner.Value) + ".");
            }
        }

        public void Select(Combatant fighter) {
            if (fighter == null)
                return;
            Selected = fighter;
            Refresh();
        }

        void Refresh() {
            RefreshVisuals();
            RefreshHighlights();
            RefreshTrapMarkers();
            if (hud != null)
                hud.Refresh(this);
        }

        void RefreshVisuals() {
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (!fighter.IsAlive)
                    continue;
                string root = catalog != null ? catalog.RootId(fighter.ClassId) : fighter.ClassId;
                fighter.Piece.SetColor(PieceColors.For(root, fighter.Team, Turns.Active == fighter));
            }
        }

        void RefreshHighlights() {
            if (fighters.Count == 0)
                return;
            var cells = new List<Vector3Int>();
            var controlCells = new List<Vector3Int>();
            Combatant active = Turns.Active;
            if (!resolving && Armed != null && ArmedOwner != null && ArmedOwner.Team == LocalTeam && Armed.target != "self") {
                if (Armed.target == "tile") {
                    foreach (HexTile tile in Board.Tiles)
                        if (caster.IsValidTile(ArmedOwner, Armed, tile.position))
                            cells.Add(tile.position);
                } else {
                    foreach (Combatant fighter in fighters)
                        if (caster.TargetBlock(ArmedOwner, Armed, fighter) == null)
                            cells.Add(fighter.Cell);
                }
            } else if (!resolving && active != null && active.Team == LocalTeam) {
                foreach (MoveChoice move in MoveValidator.Reachable(Board, fighters, active)) {
                    cells.Add(move.Cell);
                    if (move.AbilityLocked)
                        controlCells.Add(move.Cell);
                }
            }

            Tilemap highlights = ClearHighlightMaps();
            if (cells.Count == 0)
                return;
            Tile highlightTile = fighters[0].Piece.highlightTile;
            SetHighlightVisible(highlights, true);
            if (highlights != null && highlightTile != null) {
                highlights.color = Color.white;
                foreach (Vector3Int cell in cells) {
                    highlights.SetTile(cell, highlightTile);
                    highlights.SetTileFlags(cell, TileFlags.None);
                    highlights.SetColor(cell, controlCells.Contains(cell) ? ControlMoveColor : BoardLook.MoveHighlight);
                }
            } else {
                fighters[0].Piece.ShowHighlights(cells);
            }
        }

        Tilemap ClearHighlightMaps() {
            Tilemap boardMap = Board != null ? Board.tilemap : null;
            Tilemap pieceHighlights = null;
            Tilemap[] maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            for (int i = 0; i < maps.Length; i++) {
                Tilemap map = maps[i];
                if (map == null || map == boardMap)
                    continue;
                if (map.name == "PieceHiglight")
                    pieceHighlights = map;
                ClearMap(map);
                SetHighlightVisible(map, false);
            }

            for (int i = 0; i < fighters.Count; i++) {
                if (fighters[i].Piece != null)
                    fighters[i].Piece.ClearHighlights();
            }

            return pieceHighlights != null ? pieceHighlights : HighlightMap("PieceHiglight");
        }

        void ClearMap(Tilemap highlights) {
            if (highlights == null)
                return;

            highlights.ClearAllTiles();
            BoundsInt bounds = highlights.cellBounds;
            foreach (Vector3Int cell in bounds.allPositionsWithin) {
                highlights.SetTile(cell, null);
                highlights.SetColor(cell, Color.white);
            }
            if (Board != null) {
                foreach (HexTile tile in Board.Tiles) {
                    highlights.SetTile(tile.position, null);
                    highlights.SetColor(tile.position, Color.white);
                }
            }

            highlights.RefreshAllTiles();
        }

        static void SetHighlightVisible(Tilemap highlights, bool visible) {
            if (highlights == null)
                return;

            highlights.gameObject.SetActive(visible);
            TilemapRenderer renderer = highlights.GetComponent<TilemapRenderer>();
            if (renderer != null)
                renderer.enabled = visible;
        }

        static Tilemap HighlightMap(string objectName) {
            Tilemap[] maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            for (int i = 0; i < maps.Length; i++) {
                if (maps[i] != null && maps[i].name == objectName)
                    return maps[i];
            }

            GameObject tilemapObject = GameObject.Find(objectName);
            return tilemapObject != null ? tilemapObject.GetComponent<Tilemap>() : null;
        }

        public void SwitchLocalTeam() {
            if (!MatchSetup.Multiplayer || Winner != null || resolving)
                return;
            MatchSetup.LocalTeam = LocalTeam == TeamId.Team1 ? TeamId.Team2 : TeamId.Team1;
            Armed = null;
            ArmedOwner = null;
            log.Add("Ahora controlas " + TeamLabel(LocalTeam) + ".");
            Refresh();
        }

        bool SpawnSides(GameObject prefab) {
            var tiles = new List<HexTile>();
            foreach (HexTile tile in Board.Tiles)
                tiles.Add(tile);
            tiles.Sort(CompareTiles);
            int leftCount = Mathf.Clamp(MatchSetup.Team1Count, 1, MatchSetup.MaxPerSide);
            int rightCount = Mathf.Clamp(MatchSetup.Team2Count, 1, MatchSetup.MaxPerSide);
            if (tiles.Count < leftCount + rightCount)
                return false;

            for (int i = 0; i < leftCount; i++) {
                string classId = MatchSetup.ClassAt(TeamId.Team1, i);
                fighters.Add(Spawn(prefab, classId, catalog.CombatLevelOf(classId), TeamId.Team1, i, tiles[i].position));
            }
            for (int i = 0; i < rightCount; i++) {
                string classId = MatchSetup.ClassAt(TeamId.Team2, i);
                fighters.Add(Spawn(prefab, classId, catalog.CombatLevelOf(classId), TeamId.Team2, i, tiles[tiles.Count - 1 - i].position));
            }

            NameDuplicates();
            ApplyEnemyHealth(leftCount);
            return true;
        }

        // El Equipo 2 usa la bolsa de vida enemiga del manual y la reparte entre sus fichas.
        void ApplyEnemyHealth(int playerCount) {
            int highestResilience = 0;
            int enemyCount = 0;
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (fighter.Team != TeamId.Team2)
                    continue;
                enemyCount += 1;
                highestResilience = Mathf.Max(highestResilience, fighter.Attributes[(int)AttributeId.RES]);
            }

            if (enemyCount == 0)
                return;

            int pool = CombatMath.EnemyHealthPool(EncounterLevel(), playerCount, CombatRules.AverageDie, highestResilience);
            int each = CombatMath.SplitEnemyHealth(pool, enemyCount);
            for (int i = 0; i < fighters.Count; i++) {
                if (fighters[i].Team == TeamId.Team2)
                    fighters[i].SetMaxHealth(each);
            }

            log.Add("Vida enemiga: " + pool + " repartida entre " + enemyCount + ".");
        }

        Combatant Spawn(GameObject prefab, string classId, int level, TeamId team, int slot, Vector3Int cell) {
            GameObject instance = Instantiate(prefab, Board.tilemap.CellToWorld(cell), Quaternion.identity);
            HexPiece piece = instance.GetComponent<HexPiece>();
            piece.Initialize(cell, Board);
            int[] stats = MatchSetup.HasStandardStats(team, slot) ? MatchSetup.CopyStats(team, slot) : null;
            int[] resistances = MatchSetup.Ready ? MatchSetup.CopyResistances(team, slot) : null;
            return Combatant.Create(piece, catalog, classId, level, team, stats, resistances);
        }

        void NameDuplicates() {
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                int seen = 0;
                int total = 0;
                for (int j = 0; j < fighters.Count; j++) {
                    if (fighters[j].Team != fighter.Team || fighters[j].ClassId != fighter.ClassId)
                        continue;
                    total += 1;
                    if (j <= i)
                        seen += 1;
                }

                if (total > 1)
                    fighter.DisplayName = fighter.DisplayName + " " + seen;
            }
        }

        static int CompareTiles(HexTile a, HexTile b) {
            int byX = a.position.x.CompareTo(b.position.x);
            if (byX != 0)
                return byX;
            return a.position.y.CompareTo(b.position.y);
        }

        static string TeamLabel(TeamId team) {
            return team == TeamId.Team1 ? "Equipo 1 · Aventureros" : "Equipo 2 · DM";
        }

        void OnStatusEnded(Combatant holder, StatusInstance status) {
            if (status != null && status.Kind == "embelesado")
                holder.SetController(null);
        }



        int EncounterLevel() {
            int level = 5;
            for (int i = 0; i < fighters.Count; i++) {
                if (fighters[i].Team == TeamId.Team1)
                    level = Mathf.Max(level, fighters[i].Level);
            }

            return level;
        }

        void RefreshTrapMarkers() {
            if (trapMarkers == null || caster == null)
                return;
            trapMarkers.Sync(Board, caster.Traps, trap => caster.TrapVisibleTo(trap, LocalTeam));
        }

        void RefreshTrapHover(Vector2 screen) {
            if (hud == null)
                return;
            if (hud.Contains(screen) || caster == null) {
                hud.HideTrapInfo();
                return;
            }

            PlacedTrap trap = VisibleTrapAt(TileExactlyUnderCursor());
            if (trap == null) {
                hud.HideTrapInfo();
                return;
            }

            hud.ShowTrapInfo(DescribeTrap(trap), screen);
        }

        PlacedTrap VisibleTrapAt(Vector3Int cell) {
            if (caster == null)
                return null;
            for (int i = 0; i < caster.Traps.Count; i++) {
                PlacedTrap trap = caster.Traps[i];
                if (trap.Cell == cell && caster.TrapVisibleTo(trap, LocalTeam))
                    return trap;
            }

            return null;
        }

        static string DescribeTrap(PlacedTrap trap) {
            string info = trap.Ability.name + "\nTipo: " + trap.EffectType
                + "\n" + (trap.Armed ? "Armada" : "Por armar")
                + "\nRadio: " + trap.TriggerRange + " casillas"
                + (trap.Area ? " · área" : " · activador")
                + "\nCasilla: " + trap.Cell + "\nFuente: " + trap.Owner.DisplayName;
            foreach (AbilityEffectDefinition effect in trap.Ability.effects) {
                if (trap.DamageValues.TryGetValue(effect.id, out int damage))
                    info += "\nDaño: " + damage;
                if (!string.IsNullOrEmpty(effect.stateId)) {
                    StatusEffectDefinition state = EffectLibrary.FindStatus(effect.stateId);
                    info += "\n" + (state != null ? state.displayName : effect.stateId) + " · " + effect.duration + " turnos";
                }
            }
            return info;
        }











        // Vida propia del esbirro, calculada con el poder de la invocación.
        // Todavía no está asignada a Compañero Animal ni a Invocador de Esbirros.
        public Combatant SummonMinion(Combatant owner, MinionDefinition profile, Vector3Int cell) {
            if (owner == null || !owner.IsAlive || profile == null || piecePrefab == null || !Board.IsTileAvailable(cell))
                return null;
            GameObject instance = Instantiate(piecePrefab, Board.tilemap.CellToWorld(cell), Quaternion.identity);
            HexPiece piece = instance.GetComponent<HexPiece>();
            piece.Initialize(cell, Board);
            Combatant minion = Combatant.CreateMinion(piece, owner, profile, catalog);
            minion.StatusEnded = OnStatusEnded;
            fighters.Add(minion);
            Turns.QueueFollower(minion);
            log.Add(minion.DisplayName + " entra con " + minion.MaxHealth + " de vida propia.");
            Refresh();
            return minion;
        }

        // Resurrección escalable. Todavía no está asignada a Levantamiento ni a otra habilidad.
        public bool Revive(Combatant target, int revivePower) {
            if (target == null || !target.DefeatConfirmed || revivePower <= 0 || !Board.IsTileAvailable(target.Cell))
                return false;
            if (!target.Restore(revivePower))
                return false;
            log.Add(target.DisplayName + " vuelve con " + target.Health + " de vida.");
            Refresh();
            return true;
        }

        IEnumerator TryEnemyCast(Combatant actor, HashSet<string> used) {
            foreach (AbilityDefinition ability in actor.Known) {
                if (used.Contains(ability.id) || caster.UnavailableReason(actor, ability, true) != null)
                    continue;
                if (ability.target == "self")
                    continue;
                Combatant target = null;
                Vector3Int tile = actor.Cell;
                if (ability.target == "tile") {
                    Combatant foe = NearestEnemy(actor);
                    if (foe == null) continue;
                    int bestDistance = int.MaxValue;
                    foreach (HexTile candidate in Board.Tiles) {
                        if (!caster.IsValidTile(actor, ability, candidate.position)) continue;
                        int distance = HexCoordinates.Distance(foe.Cell, candidate.position);
                        if (distance < bestDistance) {
                            bestDistance = distance;
                            tile = candidate.position;
                        }
                    }
                    if (bestDistance == int.MaxValue) continue;
                } else {
                    foreach (Combatant other in fighters) {
                        if (caster.TargetBlock(actor, ability, other) != null) continue;
                        if (ability.target == "ally" && other.Health >= other.MaxHealth) continue;
                        if (target == null || (ability.target == "ally"
                            ? (double)other.Health / other.MaxHealth < (double)target.Health / target.MaxHealth
                            : HexCoordinates.Distance(actor.Cell, other.Cell) < HexCoordinates.Distance(actor.Cell, target.Cell)))
                            target = other;
                    }
                    if (target == null) continue;
                    tile = target.Cell;
                }
                bool cast = false;
                yield return ResolveCast(actor, ability, target, tile, true, value => cast = value);
                if (cast) {
                    used.Add(ability.id);
                    yield break;
                }
            }
        }

        Combatant NearestEnemy(Combatant actor) {
            Combatant best = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < fighters.Count; i++) {
                Combatant other = fighters[i];
                if (!other.IsAlive || other.Team == actor.Team)
                    continue;
                int distance = HexCoordinates.Distance(actor.Cell, other.Cell);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = other;
                }
            }

            return best;
        }

        Combatant CombatantUnderCursor() {
            var hits = new List<Collider2D>();
            int count = BoardInput.OverlapMouse(hits);
            for (int i = 0; i < count; i++) {
                Combatant combatant = hits[i].GetComponent<Combatant>();
                if (combatant != null)
                    return combatant;
            }

            Vector3Int tile = TileUnderCursor();
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (fighter.IsAlive && fighter.Cell == tile)
                    return fighter;
            }

            return null;
        }

        Vector3Int TileExactlyUnderCursor() {
            var hits = new List<Collider2D>();
            int count = BoardInput.OverlapMouse(hits);
            for (int i = 0; i < count; i++) {
                HexTile tile = hits[i].GetComponent<HexTile>();
                if (tile != null && Board.GetHexTile(tile.position) != null)
                    return tile.position;
            }

            if (!BoardInput.TryGetMouseWorld(out Vector3 world))
                return new Vector3Int(int.MinValue, 0, 0);

            Vector3Int cell = Board.tilemap.WorldToCell(world);
            cell.z = 0;
            if (Board.GetHexTile(cell) != null)
                return cell;

            return new Vector3Int(int.MinValue, 0, 0);
        }

        Vector3Int TileUnderCursor() {
            var hits = new List<Collider2D>();
            int count = BoardInput.OverlapMouse(hits);
            for (int i = 0; i < count; i++) {
                HexTile tile = hits[i].GetComponent<HexTile>();
                if (tile != null && Board.GetHexTile(tile.position) != null)
                    return tile.position;
            }

            if (!BoardInput.TryGetMouseWorld(out Vector3 world))
                return new Vector3Int(int.MinValue, 0, 0);

            Vector3Int cell = Board.tilemap.WorldToCell(world);
            cell.z = 0;
            if (Board.GetHexTile(cell) != null)
                return cell;

            return NearestBoardTile(world);
        }

        Vector3Int NearestBoardTile(Vector3 world) {
            HexTile best = null;
            float bestDistance = float.MaxValue;
            foreach (HexTile tile in Board.Tiles) {
                float distance = (tile.transform.position - world).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;
                bestDistance = distance;
                best = tile;
            }

            return best != null ? best.position : new Vector3Int(int.MinValue, 0, 0);
        }
    }
}
