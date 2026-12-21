using System;
using System.Collections.Generic;
using HexCombat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Selección de clases, equipos y mapa. Se mantiene como pantalla de depuración.
public class DebugMatchSetup : MonoBehaviour {
    public System.Action Back;
    readonly List<MenuButton> buttons = new List<MenuButton>();
    readonly List<ClassSlot> classSlots = new List<ClassSlot>();
    bool classMenuOpen;
    TeamId classMenuTeam;
    int classMenuSlot;
    RectTransform classMenuRect;
    readonly string[] team1 = { "luchador", "druida", "sacerdote", "bandido", "bardo" };
    readonly string[] team2 = { "bandido", "luchador", "druida", "hechicero", "sacerdote" };
    readonly int[][] team1Stats = CreateStats();
    readonly int[][] team2Stats = CreateStats();
    readonly int[][] team1Resistances = CreateResistances();
    readonly int[][] team2Resistances = CreateResistances();
    readonly AttributeId[] attributes = {
        AttributeId.STR, AttributeId.DEX, AttributeId.INT, AttributeId.CHA, AttributeId.RES
    };
    readonly string[] attributeNames = { "FUE", "DES", "INT", "CAR", "RES" };
    AbilityCatalog catalog;
    Font font;
    Sprite quad;
    RectTransform root;
    Text summary;
    bool multiplayer;
    TeamId startingTeam = TeamId.Team1;
    TeamId localTeam = TeamId.Team1;
    int team1Count = 1;
    int team2Count = 1;
    string sceneName = "SampleScene";

    void Start() {
        GameAudio.Ensure();
        catalog = AbilityCatalog.Load();
        ResetStatsFromClasses();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        quad = WhiteQuad();
        BuildCanvas();
        Rebuild();
    }

    void Update() {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        bool left = mouse.leftButton.wasPressedThisFrame;
        bool right = mouse.rightButton.wasPressedThisFrame;
        if (!left && !right)
            return;

        Vector2 screen = mouse.position.ReadValue();
        if (right) {
            ClassSlot slot = ClassSlotAt(screen);
            if (slot != null) {
                OpenClassMenu(slot.Team, slot.Slot);
                return;
            }
        }

        if (!left)
            return;

        for (int i = buttons.Count - 1; i >= 0; i--) {
            if (!RectTransformUtility.RectangleContainsScreenPoint(buttons[i].Rect, screen, null))
                continue;
            GameAudio.Ensure().PlayClick();
            buttons[i].Click();
            return;
        }

        if (classMenuOpen)
            CloseClassMenu();
    }

    void BuildCanvas() {
        var canvasObject = new GameObject("MenuCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasObject.GetComponent<RectTransform>();

        Panel(root, "Backdrop", new Color(0.07f, 0.08f, 0.11f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Text title = Label(root, "Title", 36, TextAnchor.UpperLeft);
        Place(title.rectTransform, new Vector2(48f, -36f), new Vector2(900f, 48f));
        title.text = "Depuración de partida";
        summary = Label(root, "Summary", 18, TextAnchor.UpperLeft);
        Place(summary.rectTransform, new Vector2(48f, -88f), new Vector2(1700f, 120f));
    }

    void Rebuild() {
        for (int i = root.childCount - 1; i >= 0; i--) {
            Transform child = root.GetChild(i);
            if (child.name == "Backdrop" || child.name == "Title" || child.name == "Summary")
                continue;
            DestroyImmediate(child.gameObject);
        }

        buttons.Clear();
        classSlots.Clear();
        classMenuRect = null;
        float y = -224f;
        AddChoice("Modo: contra IA", new Vector2(48f, y), !multiplayer, () => { multiplayer = false; Rebuild(); });
        AddChoice("Modo: multijugador", new Vector2(520f, y), multiplayer, () => { multiplayer = true; Rebuild(); });
        y -= 70f;
        AddChoice("Empieza Equipo 1 · Aventureros", new Vector2(48f, y), startingTeam == TeamId.Team1, () => { startingTeam = TeamId.Team1; Rebuild(); });
        AddChoice("Empieza Equipo 2 · DM", new Vector2(520f, y), startingTeam == TeamId.Team2, () => { startingTeam = TeamId.Team2; Rebuild(); });
        y -= 70f;
        AddChoice("Tu lado: Equipo 1", new Vector2(48f, y), localTeam == TeamId.Team1, () => { localTeam = TeamId.Team1; Rebuild(); });
        AddChoice("Tu lado: Equipo 2", new Vector2(520f, y), localTeam == TeamId.Team2, () => { localTeam = TeamId.Team2; Rebuild(); });
        y -= 78f;
        AddCount("Aventureros", team1Count, new Vector2(48f, y), delta => { team1Count = ClampCount(team1Count + delta); Rebuild(); });
        AddCount("DM", team2Count, new Vector2(520f, y), delta => { team2Count = ClampCount(team2Count + delta); Rebuild(); });
        y -= 78f;
        AddSlots(TeamId.Team1, team1, team1Count, 48f, y);
        AddSlots(TeamId.Team2, team2, team2Count, 980f, y);

        AddButton("Volver al inicio", new Vector2(48f, -980f), new Vector2(240f, 56f), GoBack, new Color(0.20f, 0.22f, 0.26f, 1f));
        AddButton("Empezar combate", new Vector2(304f, -980f), new Vector2(240f, 56f), StartMatch, new Color(0.22f, 0.42f, 0.30f, 1f));
        AddMapChoice("Mapa clásico", new Vector2(560f, -980f), "SampleScene");
        AddMapChoice("Mapa llanura", new Vector2(780f, -980f), "MapLlanura");
        AddMapChoice("Mapa paso", new Vector2(1000f, -980f), "MapPaso");
        summary.text = "Pantalla temporal de depuración. Más adelante la sustituirá el flujo comercial de partida.\n";
        summary.text += multiplayer
            ? "Multijugador local. En combate, Cambiar de equipo te deja depurar los dos lados.\nEl DM ocupa el Equipo 2. Máximo 5 fichas por lado."
            : "La IA juega el lado que no controlas. El lado inicial abre la ronda.\nEl DM ocupa el Equipo 2. Máximo 5 fichas por lado.";
        summary.text += "\nCada ficha reparte FUE, DES, INT, CAR y RES con 9, 8, 7, 5 y 3. Clic en un atributo cambia su valor.";
        summary.text += "\nLas resistencias de tipo empiezan en 0. Clic en una resistencia la sube. Cada una amortigua su tipo. Químico también cede si hay resistencia física y mágica a la vez.";
        summary.text += "\nClic o clic derecho en una clase abre el árbol: base, especialización y subespecialización.";
        if (classMenuOpen)
            DrawClassMenu();
    }

    void AddSlots(TeamId team, string[] classes, int count, float x, float y) {
        Text header = Label(root, "Header" + team, 20, TextAnchor.MiddleLeft);
        Place(header.rectTransform, new Vector2(x, y), new Vector2(700f, 32f));
        header.text = team == TeamId.Team1 ? "Clases de los aventureros" : "Clases del DM";
        for (int i = 0; i < count; i++) {
            int slot = i;
            string classId = classes[i];
            ClassDefinition definition = catalog.Find(classId);
            string role = RoleName(catalog.RoleOf(classId));
            int level = catalog.CombatLevelOf(classId);
            string caption = (slot + 1) + ". " + (definition != null ? definition.name : classId) + " · " + role + " · Nv " + level;
            float rowY = y - 42f - slot * 86f;
            Color swatch = Color.Lerp(PieceColors.For(catalog.RootId(classId), team, false), Color.black, 0.28f);
            AddButton(caption, new Vector2(x, rowY), new Vector2(280f, 44f), () => OpenClassMenu(team, slot), swatch);
            classSlots.Add(new ClassSlot { Team = team, Slot = slot, Rect = buttons[buttons.Count - 1].Rect });
            AddStatRow(team, slot, classId, x + 288f, rowY);
            AddResistanceRow(team, slot, x, rowY - 40f);
        }
    }

    void AddResistanceRow(TeamId team, int slot, float x, float y) {
        int[] resistances = team == TeamId.Team1 ? team1Resistances[slot] : team2Resistances[slot];
        for (int i = 0; i < resistances.Length; i++) {
            int resistance = i;
            string caption = CombatRules.ResistanceTypeNames[i] + " " + resistances[i];
            AddButton(caption, new Vector2(x + i * 58f, y), new Vector2(54f, 32f), () => {
                resistances[resistance] = CombatRules.NextResistance(resistances[resistance]);
                Rebuild();
            }, new Color(0.14f, 0.16f, 0.20f, 1f));
        }
    }

    void AddStatRow(TeamId team, int slot, string classId, float x, float y) {
        int[] stats = team == TeamId.Team1 ? team1Stats[slot] : team2Stats[slot];
        for (int i = 0; i < attributes.Length; i++) {
            int attribute = i;
            string caption = attributeNames[i] + " " + stats[i];
            AddButton(caption, new Vector2(x + i * 62f, y), new Vector2(58f, 44f), () => {
                CycleStat(stats, attribute);
                Rebuild();
            }, new Color(0.16f, 0.18f, 0.22f, 1f));
        }

        int health = PreviewHealth(team, classId, stats);
        Text hp = Label(root, "Hp" + team + slot, 16, TextAnchor.MiddleLeft);
        Place(hp.rectTransform, new Vector2(x + 316f, y), new Vector2(90f, 44f));
        hp.text = "HP " + health;
    }

    void AddCount(string label, int count, Vector2 position, Action<int> change) {
        Text text = Label(root, label, 20, TextAnchor.MiddleLeft);
        Place(text.rectTransform, position, new Vector2(220f, 44f));
        text.text = label + ": " + count;
        AddButton("-", position + new Vector2(230f, 0f), new Vector2(48f, 44f), () => change(-1), new Color(0.20f, 0.22f, 0.26f, 1f));
        AddButton("+", position + new Vector2(286f, 0f), new Vector2(48f, 44f), () => change(1), new Color(0.20f, 0.22f, 0.26f, 1f));
    }

    void AddMapChoice(string caption, Vector2 position, string scene) {
        bool selected = sceneName == scene;
        Color color = selected ? new Color(0.72f, 0.58f, 0.18f, 1f) : new Color(0.18f, 0.20f, 0.24f, 1f);
        AddButton(caption, position, new Vector2(200f, 56f), () => { sceneName = scene; Rebuild(); }, color);
    }

    void AddChoice(string caption, Vector2 position, bool selected, Action click) {
        Color color = selected ? new Color(0.72f, 0.58f, 0.18f, 1f) : new Color(0.18f, 0.20f, 0.24f, 1f);
        AddButton(caption, position, new Vector2(440f, 48f), click, color);
    }

    void AddButton(string caption, Vector2 position, Vector2 size, Action click, Color color) {
        RectTransform rect = Panel(root, caption, color, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Text text = Label(rect, "Caption", 18, TextAnchor.MiddleCenter);
        text.text = caption;
        buttons.Add(new MenuButton { Rect = rect, Click = click });
    }

    void GoBack() {
        GameAudio.Ensure().PlayBack();
        if (Back != null)
            Back();
    }

    void StartMatch() {
        GameAudio.Ensure().PlayConfirm();
        MatchSetup.Multiplayer = multiplayer;
        MatchSetup.StartingTeam = startingTeam;
        MatchSetup.LocalTeam = localTeam;
        MatchSetup.Team1Count = team1Count;
        MatchSetup.Team2Count = team2Count;
        MatchSetup.SceneName = sceneName;
        for (int i = 0; i < MatchSetup.MaxPerSide; i++) {
            MatchSetup.Team1Classes[i] = team1[i];
            MatchSetup.Team2Classes[i] = team2[i];
            MatchSetup.SetStats(TeamId.Team1, i, team1Stats[i]);
            MatchSetup.SetStats(TeamId.Team2, i, team2Stats[i]);
            MatchSetup.SetResistances(TeamId.Team1, i, team1Resistances[i]);
            MatchSetup.SetResistances(TeamId.Team2, i, team2Resistances[i]);
        }

        MatchSetup.Ready = true;
        SceneManager.LoadScene(MatchSetup.SceneName);
    }

    static int ClampCount(int count) {
        if (count < 1)
            return 1;
        if (count > MatchSetup.MaxPerSide)
            return MatchSetup.MaxPerSide;
        return count;
    }

    int PreviewHealth(TeamId team, string classId, int[] stats) {
        if (team == TeamId.Team1)
            return CombatMath.PlayerHealth(catalog.CombatLevelOf(classId), stats[(int)AttributeId.RES], CombatRules.AverageDie, CombatRules.MaxDie);

        int highest = 0;
        int encounter = 5;
        for (int i = 0; i < team1Count; i++)
            encounter = Mathf.Max(encounter, catalog.CombatLevelOf(team1[i]));
        for (int i = 0; i < team2Count; i++)
            highest = Mathf.Max(highest, team2Stats[i][(int)AttributeId.RES]);
        int pool = CombatMath.EnemyHealthPool(encounter, team1Count, CombatRules.AverageDie, highest);
        return CombatMath.SplitEnemyHealth(pool, team2Count);
    }

    void ResetStatsFromClasses() {
        for (int i = 0; i < MatchSetup.MaxPerSide; i++) {
            AssignRoleStats(TeamId.Team1, i);
            AssignRoleStats(TeamId.Team2, i);
        }
    }

    void AssignRoleStats(TeamId team, int slot) {
        string classId = team == TeamId.Team1 ? team1[slot] : team2[slot];
        int[] stats = team == TeamId.Team1 ? team1Stats[slot] : team2Stats[slot];
        CombatRules.AssignStandardAttributes(stats, catalog.RoleOf(classId));
    }

    static void CycleStat(int[] stats, int slot) {
        int current = stats[slot];
        int next = MatchSetup.StandardAttributes[0];
        for (int i = 0; i < MatchSetup.StandardAttributes.Length; i++) {
            if (MatchSetup.StandardAttributes[i] != current)
                continue;
            next = MatchSetup.StandardAttributes[(i + 1) % MatchSetup.StandardAttributes.Length];
            break;
        }

        for (int i = 0; i < stats.Length; i++) {
            if (i != slot && stats[i] == next)
                stats[i] = current;
        }

        stats[slot] = next;
    }

    static int[][] CreateStats() {
        var slots = new int[MatchSetup.MaxPerSide][];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new int[5];
        return slots;
    }

    static int[][] CreateResistances() {
        var slots = new int[MatchSetup.MaxPerSide][];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new int[CombatRules.ResistanceTypeIds.Length];
        return slots;
    }

    void OpenClassMenu(TeamId team, int slot) {
        classMenuOpen = true;
        classMenuTeam = team;
        classMenuSlot = slot;
        Rebuild();
    }

    void CloseClassMenu() {
        classMenuOpen = false;
        Rebuild();
    }

    ClassSlot ClassSlotAt(Vector2 screen) {
        for (int i = 0; i < classSlots.Count; i++) {
            if (classSlots[i].Rect != null && RectTransformUtility.RectangleContainsScreenPoint(classSlots[i].Rect, screen, null))
                return classSlots[i];
        }

        return null;
    }

    void DrawClassMenu() {
        string[] classes = classMenuTeam == TeamId.Team1 ? team1 : team2;
        string current = classes[classMenuSlot];
        string rootId = catalog != null ? catalog.RootId(current) : current;
        string specId = catalog != null && catalog.Tier(current) >= 1 ? SpecId(current) : "";
        float x = 420f;
        float y = -180f;
        float width = 700f;
        classMenuRect = Panel(root, "ClassMenu", new Color(0.08f, 0.09f, 0.12f, 0.98f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        classMenuRect.pivot = new Vector2(0f, 1f);
        classMenuRect.anchoredPosition = new Vector2(x, y);
        classMenuRect.sizeDelta = new Vector2(width, 420f);

        Text title = Label(classMenuRect, "ClassMenuTitle", 18, TextAnchor.MiddleLeft);
        Place(title.rectTransform, new Vector2(8f, -8f), new Vector2(width - 16f, 28f));
        title.text = "Elegir clase · base, especialización y subespecialización";

        float baseBottom = AddClassColumn(catalog != null ? catalog.Roots() : new List<ClassDefinition>(), current, x + 8f, y - 44f, 220f, "Base");
        List<ClassDefinition> specs = catalog != null ? catalog.Children(rootId) : new List<ClassDefinition>();
        float specBottom = AddClassColumn(specs, current, x + 236f, y - 44f, 220f, "Especialización");
        List<ClassDefinition> subs = string.IsNullOrEmpty(specId) || catalog == null
            ? new List<ClassDefinition>()
            : catalog.Children(specId);
        float subBottom = AddClassColumn(subs, current, x + 464f, y - 44f, 220f, "Subespecialización");
        float bottom = Mathf.Min(baseBottom, Mathf.Min(specBottom, subBottom));
        AddButton("Cerrar", new Vector2(x + 8f, bottom - 8f), new Vector2(width - 16f, 32f), CloseClassMenu, new Color(0.20f, 0.22f, 0.26f, 1f));
        classMenuRect.sizeDelta = new Vector2(width, y - bottom + 48f);
    }

    string SpecId(string classId) {
        if (catalog == null)
            return "";
        if (catalog.Tier(classId) == 1)
            return classId;
        ClassDefinition node = catalog.Find(classId);
        return node != null ? node.parentId : "";
    }

    float AddClassColumn(List<ClassDefinition> entries, string current, float x, float y, float width, string header) {
        Text label = Label(root, "ClassHeader" + header, 16, TextAnchor.MiddleLeft);
        Place(label.rectTransform, new Vector2(x, y), new Vector2(width, 24f));
        label.text = header;
        float rowY = y - 28f;
        for (int i = 0; i < entries.Count; i++) {
            ClassDefinition entry = entries[i];
            bool selected = entry.id == current;
            bool selectable = catalog != null && catalog.CanSelect(entry.id);
            int level = catalog != null ? catalog.CombatLevelOf(entry.id) : 5;
            string caption = entry.name + " · Nv " + level;
            if (!selectable)
                caption += " · sin habilidades";
            Color color = selected
                ? new Color(0.72f, 0.58f, 0.18f, 1f)
                : selectable ? new Color(0.16f, 0.18f, 0.22f, 1f) : new Color(0.12f, 0.12f, 0.14f, 1f);
            string chosen = entry.id;
            AddButton(caption, new Vector2(x, rowY), new Vector2(width, 28f), () => {
                if (selectable)
                    ChooseClass(chosen);
            }, color);
            rowY -= 30f;
        }

        return rowY;
    }

    void ChooseClass(string classId) {
        string[] classes = classMenuTeam == TeamId.Team1 ? team1 : team2;
        classes[classMenuSlot] = classId;
        AssignRoleStats(classMenuTeam, classMenuSlot);
        Rebuild();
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

    RectTransform Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        Image image = child.AddComponent<Image>();
        image.sprite = quad;
        image.color = color;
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
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8f, 2f);
        rect.offsetMax = new Vector2(-8f, -2f);
        return text;
    }

    static void Place(RectTransform rect, Vector2 position, Vector2 size) {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static Sprite WhiteQuad() {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    class MenuButton {
        public RectTransform Rect;
        public Action Click;
    }

    class ClassSlot {
        public TeamId Team;
        public int Slot;
        public RectTransform Rect;
    }
}
