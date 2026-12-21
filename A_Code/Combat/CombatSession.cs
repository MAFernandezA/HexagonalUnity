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
            get { return MatchSetup.LocalTeam; }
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
        int seenRound = 1;
        bool movePreview;
        Vector3Int previewTile = new Vector3Int(int.MinValue, 0, 0);
        LineRenderer movePath;
        readonly List<Vector3Int> previewPath = new List<Vector3Int>();

        public void Begin(HexBoard board, GameObject prefab) {
            Current = this;
            Board = board;
            piecePrefab = prefab;
            Turns = new TurnManager();
            if (!CombatMath.SelfCheck())
                Debug.LogError("Las fórmulas no reproducen los ejemplos del manual.");

            catalog = AbilityCatalog.Load();
            if (!MatchSetup.Ready)
                MatchSetup.UseDefaults();
            if (prefab == null || !SpawnSides(prefab)) {
                Debug.LogError("No se pudieron colocar las fichas de combate.");
                return;
            }

            caster = new AbilityCaster(board, fighters, log, MoveAndTraps);
            caster.Multiplayer = MatchSetup.Multiplayer;
            caster.ShowDice = ShowDice;
            caster.OnHit = OnCombatHit;
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                fighter.ResolvePeriodic = status => caster.ApplyPeriodic(fighter, status);
                fighter.StatusEnded = OnStatusEnded;
            }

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
            Turns.PieceTurnStarted += OnPieceTurnStarted;
            Turns.PieceTurnSkipped += OnPieceTurnSkipped;
            log.Add(MatchSetup.Multiplayer
                ? "Multijugador local. Cambiar de equipo controla el otro lado."
                : "Contra la IA. Las habilidades tiran d20.");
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
            string key = (active != null ? active.GetHashCode().ToString() : "0") + "/" + ArmedId + "/" + (Turns != null ? Turns.Round : 0)
                + "/" + LocalTeam + "/" + Multiplayer + "/" + Winner;
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (fighter.Team != LocalTeam)
                    continue;
                key += "/" + fighter.HasInspiration + fighter.HasBlessing;
            }

            return key;
        }

        public void AppendReactions(List<Combatant> owners, List<AbilityDefinition> abilities) {
            if (Turns.Active == null || Turns.Active.Team == LocalTeam || Winner != null)
                return;

            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (!fighter.IsAlive || fighter.Team != LocalTeam)
                    continue;
                for (int a = 0; a < fighter.Known.Count; a++) {
                    AbilityDefinition ability = fighter.Known[a];
                    if (ability.passive || !ability.usableAnyTime)
                        continue;
                    if (caster.UnavailableReason(fighter, ability, false) != null)
                        continue;
                    owners.Add(fighter);
                    abilities.Add(ability);
                }
            }
        }

        public void Arm(Combatant owner, AbilityDefinition ability) {
            if (Winner != null || caster == null || owner == null || owner.Team != LocalTeam)
                return;

            bool ownTurn = Turns.Active == owner && !aiBusy;
            string reason = caster.UnavailableReason(owner, ability, ownTurn);
            if (reason != null) {
                log.Add(reason);
                Refresh();
                return;
            }

            if (ability.target == "self" || ability.target == "none") {
                Armed = null;
                ArmedOwner = null;
                StartCoroutine(CastThenAfter(owner, ability, owner, owner.Cell, ownTurn));
                return;
            }

            if (Armed == ability && ArmedOwner == owner) {
                Armed = null;
                ArmedOwner = null;
            } else {
                if (ability.HasStatus("trap") && !ability.passive) {
                    ability.placesTrap = true;
                    ability.target = "tile";
                }

                Armed = ability;
                ArmedOwner = owner;
                string armedText = ability.name + ": " + ability.description;
                if (MatchSetup.Multiplayer && (ability.placesTrap || ability.HasStatus("trap")))
                    log.AddFor(owner.Team, armedText);
                else
                    log.Add(armedText);
            }

            Refresh();
        }

        public void RequestEndTurn() {
            if (Winner != null || Turns.Active == null || Turns.Active.Team != LocalTeam || aiBusy)
                return;
            Armed = null;
            Turns.EndPieceTurn();
        }

        public void RequestSwap() {
            if (Winner != null || Turns.Active == null || Turns.Active.Team != LocalTeam || !Turns.CanTankTakeEarlierTurn())
                return;
            Turns.TankTakesEarlierTurn();
            log.Add("El tanque toma el turno anterior.");
            Refresh();
        }

        void Update() {
            if (Turns == null || hud == null)
                return;

            if (pause != null && pause.IsOpen) {
                if (hud != null)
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

            if (Turns.Active == null) {
                CancelMovePreview();
                return;
            }

            if (resolving) {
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
                    Select(card);
                    return;
                }

                if (!hud.Contains(screen) && Armed != null && ArmedOwner != null && ArmedOwner.Team == LocalTeam && !aiBusy)
                    ConfirmTarget();
                else if (!hud.Contains(screen) && Armed == null) {
                    Combatant clicked = CombatantUnderCursor();
                    if (clicked != null)
                        Select(clicked);
                }
            }

            if (mouse.rightButton.wasPressedThisFrame && !hud.Contains(screen) && !aiBusy && Turns.Active.Team == LocalTeam) {
                Armed = null;
                ArmedOwner = null;
                movePreview = true;
                previewTile = new Vector3Int(int.MinValue, 0, 0);
                UpdateMovePreview();
            } else if (movePreview) {
                if (Winner != null || aiBusy || Turns.Active == null || Turns.Active.Team != LocalTeam)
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

        void OnPieceTurnStarted(Combatant actor) {
            Armed = null;
            ArmedOwner = null;
            CancelMovePreview();
            if (Turns.Round != seenRound) {
                seenRound = Turns.Round;
                ResetRoundUses();
            }

            Selected = actor;
            caster.ExpireSourceTurns(actor);
            log.Add("Turno de " + actor.DisplayName + ". Iniciativa " + actor.InitiativeScore
                + " (d6=" + actor.InitiativeDie + " + " + CombatRules.Initiative(actor.CombatRole) + ").");
            Refresh();
            if (!MatchSetup.Multiplayer && actor.Team != LocalTeam && Winner == null)
                StartCoroutine(RunAi(actor));
        }

        void OnPieceTurnSkipped(Combatant actor) {
            if (!string.IsNullOrEmpty(actor.SkipReason))
                log.Add(actor.SkipReason);
            CheckWinner();
            Refresh();
        }

        IEnumerator RunAi(Combatant actor) {
            aiBusy = true;
            yield return new WaitForSeconds(0.9f);
            aiBusy = false;
            if (Turns.Active != actor || Winner != null || !actor.IsAlive)
                yield break;

            resolving = true;
            Combatant foe = NearestEnemy(actor);
            if (foe != null) {
                bool cast = false;
                yield return TryEnemyCast(actor, foe, value => cast = value);
                if (cast)
                    foe = NearestEnemy(actor);
            }

            if (foe != null && foe.IsAlive) {
                List<MoveChoice> moves = MoveValidator.Reachable(Board, fighters, actor);
                MoveChoice best = default;
                int bestDistance = HexCoordinates.Distance(actor.Cell, foe.Cell);
                bool found = false;
                for (int i = 0; i < moves.Count; i++) {
                    if (moves[i].AbilityLocked)
                        continue;
                    int distance = HexCoordinates.Distance(moves[i].Cell, foe.Cell);
                    if (distance < bestDistance) {
                        bestDistance = distance;
                        best = moves[i];
                        found = true;
                    }
                }

                if (found)
                    yield return MoveAndTraps(actor, best);
            }

            if (Winner == null && Turns.Active == actor && foe != null && foe.IsAlive) {
                bool cast = false;
                yield return TryEnemyCast(actor, foe, value => cast = value);
            }

            resolving = false;
            CheckWinner();
            if (Winner == null && Turns.Active == actor)
                Turns.EndPieceTurn();
            else
                Refresh();
        }

        void ConfirmTarget() {
            if (Armed == null || ArmedOwner == null)
                return;

            Combatant clicked = CombatantUnderCursor();
            Vector3Int tile = TileUnderCursor();
            bool ownTurn = Turns.Active == ArmedOwner;
            bool trap = Armed.placesTrap || Armed.HasStatus("trap") || Armed.target == "tile";
            Combatant owner = ArmedOwner;
            AbilityDefinition ability = Armed;
            if (trap) {
                StartCoroutine(CastThenAfter(owner, ability, null, tile, ownTurn));
            } else if (clicked != null) {
                StartCoroutine(CastThenAfter(owner, ability, clicked, clicked.Cell, ownTurn));
            } else {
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
            if (actor == null || !MoveValidator.TryPath(Board, fighters, actor, tile, previewPath)) {
                HideMovePath();
                return;
            }

            ShowMovePath(previewPath);
        }

        void FinishMovePreview(Vector2 screen) {
            Combatant actor = Turns.Active;
            Vector3Int tile = TileUnderCursor();
            bool releasedOnHud = hud != null && hud.Contains(screen);
            CancelMovePreview();
            if (releasedOnHud || actor == null || actor.Team != LocalTeam)
                return;

            if (!MoveValidator.TryChoice(Board, fighters, actor, tile, out MoveChoice choice))
                return;

            StartCoroutine(MoveThenAfter(actor, choice));
        }

        void CancelMovePreview() {
            movePreview = false;
            previewTile = new Vector3Int(int.MinValue, 0, 0);
            previewPath.Clear();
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

        void ApplyMove(Combatant actor, MoveChoice choice) {
            actor.Piece.MoveTo(choice.Cell);
            actor.Movement.Apply(choice.PointsAfter, choice.AbilityLocked);
            log.Add(actor.DisplayName + " se mueve. PM " + actor.Movement.MovePoints + " · PA " + actor.Movement.ActionPoints + ".");
            if (choice.AbilityLocked && actor.Movement.Current > 0)
                log.Add("Entró en un Área de Control: le queda " + actor.Movement.Current + " punto, solo para una habilidad.");
            else if (choice.AbilityLocked)
                log.Add("Entró en un Área de Control.");
        }

        IEnumerator MoveAndTraps(Combatant actor, MoveChoice choice) {
            ApplyMove(actor, choice);
            yield return caster.TriggerTraps(actor);
            CheckWinner();
            Refresh();
        }

        IEnumerator MoveThenAfter(Combatant actor, MoveChoice choice) {
            resolving = true;
            yield return MoveAndTraps(actor, choice);
            resolving = false;
            AfterAction(actor);
        }

        IEnumerator CastThenAfter(Combatant actor, AbilityDefinition ability, Combatant target, Vector3Int tile, bool ownTurn) {
            resolving = true;
            ShowActionArrow(actor, ability, target);
            bool cast = false;
            yield return caster.TryCast(actor, ability, target, tile, ownTurn, value => cast = value);
            ClearActionArrow();
            resolving = false;
            if (cast) {
                Armed = null;
                ArmedOwner = null;
                AfterAction(actor);
            } else {
                Refresh();
            }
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

        IEnumerator ShowDice(IList<DiceReveal> reveals) {
            if (hud == null)
                yield break;
            yield return hud.PlayDice(reveals, LocalTeam);
            Refresh();
        }

        void AfterAction(Combatant actor) {
            CheckWinner();
            Refresh();
            if (Winner != null || Turns.Active != actor || aiBusy)
                return;
            if (actor.Movement.AbilityLocked && actor.Movement.Current > 0)
                return;
            if (actor.Movement.Current > 0)
                return;
            if (HasFreeAbility(actor))
                return;
            Turns.EndPieceTurn();
        }

        bool HasFreeAbility(Combatant actor) {
            for (int i = 0; i < actor.Known.Count; i++) {
                AbilityDefinition ability = actor.Known[i];
                if (ability.passive || ability.spendsMovement)
                    continue;
                if (caster.UnavailableReason(actor, ability, true) == null)
                    return true;
            }

            return false;
        }

        void CheckWinner() {
            if (Winner != null)
                return;

            if (Turns.CountLiving(TeamId.Team2) == 0)
                Winner = TeamId.Team1;
            else if (Turns.CountLiving(TeamId.Team1) == 0)
                Winner = TeamId.Team2;

            if (Winner != null)
                log.Add("Victoria. Gana " + TeamLabel(Winner.Value) + ".");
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
            if (Armed != null && ArmedOwner != null && ArmedOwner.Team == LocalTeam && Armed.target != "self") {
                bool trap = Armed.placesTrap || Armed.HasStatus("trap");
                int range = trap && HasPassive(ArmedOwner, "maestro trampero")
                    ? CombatRules.FarRange
                    : Mathf.Max(1, Armed.range);
                foreach (HexTile tile in Board.Tiles) {
                    bool inRange = trap
                        ? HexCoordinates.Distance(ArmedOwner.Cell, tile.position) <= range
                        : MoveValidator.InAbilityRange(Board, ArmedOwner, tile.position, range);
                    if (inRange)
                        cells.Add(tile.position);
                }
            } else if (active != null && active.Team == LocalTeam) {
                List<MoveChoice> moves = MoveValidator.Reachable(Board, fighters, active);
                for (int i = 0; i < moves.Count; i++) {
                    cells.Add(moves[i].Cell);
                    if (MoveValidator.IsInEnemyControl(Board, fighters, active, moves[i].Cell))
                        controlCells.Add(moves[i].Cell);
                }
            }

            Tilemap highlights = ClearHighlightMaps();
            if (cells.Count == 0)
                return;

            Tile highlightTile = fighters[0].Piece.highlightTile;
            SetHighlightVisible(highlights, true);
            if (highlights != null && highlightTile != null) {
                highlights.color = Color.white;
                for (int i = 0; i < cells.Count; i++) {
                    Vector3Int cell = cells[i];
                    highlights.SetTile(cell, highlightTile);
                    // El tile trae LockColor; hay que soltarlo para pintar el área de control.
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
            if (!MatchSetup.Multiplayer || Winner != null)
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
            if (status == null || !status.StartsCooldownOnExpire || status.Source == null)
                return;
            status.Source.StartDelayedCooldown(status.SourceAbilityId);
        }

        void ResetRoundUses() {
            for (int i = 0; i < fighters.Count; i++)
                fighters[i].ResetRoundUses();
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
            string name = trap.Ability != null && !string.IsNullOrEmpty(trap.Ability.name)
                ? trap.Ability.name
                : "Trampa";
            EffectTypeDefinition type = EffectLibrary.FindType(trap.EffectType);
            string damage = type != null && !string.IsNullOrEmpty(type.displayName)
                ? type.displayName
                : (string.IsNullOrEmpty(trap.EffectType) ? "Sin tipo" : trap.EffectType);
            string radius = trap.TriggerRange <= 1 ? "1 casilla" : trap.TriggerRange + " casillas";
            if (trap.Area)
                radius += " alrededor";
            string source = trap.Owner != null ? trap.Owner.DisplayName : "Desconocida";
            return name
                + "\nDaño: " + damage
                + "\nRadio: " + radius
                + "\nFuente: " + source;
        }

        static bool HasPassive(Combatant actor, string name) {
            for (int i = 0; i < actor.Known.Count; i++) {
                AbilityDefinition ability = actor.Known[i];
                if (ability.passive && ability.name.ToLowerInvariant().Contains(name))
                    return true;
            }

            return false;
        }

        public void GrantInspirationToActive() {
            Combatant active = Turns != null ? Turns.Active : null;
            if (active == null || active.Team != LocalTeam)
                return;
            if (!active.GrantInspiration())
                log.Add(active.DisplayName + " ya tiene Inspiración.");
            else
                log.Add(active.DisplayName + " recibe Inspiración.");
            Refresh();
        }

        public void PassInspirationToActive() {
            Combatant active = Turns != null ? Turns.Active : null;
            Combatant holder = LocalInspirationHolder();
            if (active == null || holder == null || holder == active)
                return;
            if (!holder.PassInspiration(active))
                return;
            log.Add(holder.DisplayName + " pasa Inspiración a " + active.DisplayName + ".");
            Refresh();
        }

        public void GrantBlessingToActive() {
            Combatant active = Turns != null ? Turns.Active : null;
            if (active == null || active.Team != LocalTeam)
                return;
            active.GrantBlessing();
            log.Add(active.DisplayName + " recibe Bendición.");
            Refresh();
        }

        public Combatant LocalInspirationHolder() {
            for (int i = 0; i < fighters.Count; i++) {
                Combatant fighter = fighters[i];
                if (fighter.IsAlive && fighter.Team == LocalTeam && fighter.HasInspiration)
                    return fighter;
            }

            return null;
        }

        // Vida propia del esbirro, calculada con el poder de la invocación.
        // Todavía no está asignada a Compañero Animal ni a Invocador de Esbirros.
        public Combatant SummonMinion(Combatant owner, int summonPower, Vector3Int cell) {
            if (owner == null || piecePrefab == null || Board == null || Board.GetHexTile(cell) == null)
                return null;
            if (!Board.IsTileAvailable(cell))
                return null;

            GameObject instance = Instantiate(piecePrefab, Board.tilemap.CellToWorld(cell), Quaternion.identity);
            HexPiece piece = instance.GetComponent<HexPiece>();
            piece.Initialize(cell, Board);
            Combatant minion = Combatant.Create(piece, catalog, owner.ClassId, owner.Level, owner.Team, owner.Attributes);
            minion.IsMinion = true;
            minion.Summoner = owner;
            minion.DisplayName = "Esbirro de " + owner.DisplayName;
            minion.SetMaxHealth(CombatMath.MinionHealth(summonPower));
            minion.ResolvePeriodic = status => caster.ApplyPeriodic(minion, status);
            minion.StatusEnded = OnStatusEnded;
            fighters.Add(minion);
            log.Add(minion.DisplayName + " entra con " + minion.MaxHealth + " de vida propia.");
            Refresh();
            return minion;
        }

        // Resurrección escalable. Todavía no está asignada a Levantamiento ni a otra habilidad.
        public bool Revive(Combatant target, int revivePower) {
            if (target == null || target.IsAlive)
                return false;

            if (Board != null && !Board.IsTileAvailable(target.Cell))
                return false;

            int health = CombatMath.ReviveHealth(target.MaxHealth, revivePower);
            target.Health = health;
            target.Attributes[(int)AttributeId.HP] = health;
            if (target.Piece != null)
                target.Piece.RestoreFromDefeat();
            log.Add(target.DisplayName + " vuelve con " + health + " de vida.");
            Refresh();
            return true;
        }

        IEnumerator TryEnemyCast(Combatant actor, Combatant foe, Action<bool> completed) {
            for (int i = 0; i < actor.Known.Count; i++) {
                AbilityDefinition ability = actor.Known[i];
                if (ability.passive || ability.target != "enemy")
                    continue;
                if (caster.UnavailableReason(actor, ability, true) != null)
                    continue;
                int range = ability.name == "Carga" ? ability.range + 1 : ability.range;
                if (!MoveValidator.InAbilityRange(Board, actor, foe.Cell, range))
                    continue;
                bool cast = false;
                ShowActionArrow(actor, ability, foe);
                yield return caster.TryCast(actor, ability, foe, foe.Cell, true, value => cast = value);
                ClearActionArrow();
                if (cast) {
                    if (completed != null)
                        completed(true);
                    yield break;
                }
            }

            if (completed != null)
                completed(false);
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
