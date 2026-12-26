using UnityEngine;
using UnityEngine.UI;

// Guía ilustrada del combate. El texto sale de la documentación y de las reglas ya jugables.
public class GuideBook {
    readonly MenuUi ui;
    int page;

    static readonly string[] Titles = {
        "El combate",
        "Tablero",
        "Movimiento",
        "Área de control",
        "Turnos",
        "Roles",
        "Clases",
        "Daño y estados",
        "Controles"
    };

    public GuideBook(MenuUi ui) {
        this.ui = ui;
    }

    public void Draw(Transform parent, Vector2 origin) {
        RectTransform panel = ui.Box(parent, "Guide", new Color(0.08f, 0.09f, 0.12f, 0.96f), origin, new Vector2(1680f, 860f));
        Text title = ui.Label(panel, "Title", 30, TextAnchor.UpperLeft);
        MenuUi.Place(title.rectTransform, new Vector2(28f, -18f), new Vector2(1100f, 42f));
        title.text = "Guía  ·  " + Titles[page];

        Text index = ui.Label(panel, "Index", 18, TextAnchor.UpperRight);
        MenuUi.Place(index.rectTransform, new Vector2(1280f, -22f), new Vector2(360f, 36f));
        index.text = (page + 1) + " / " + Titles.Length;

        DrawPage(panel);
        ui.Button(panel, "Anterior", new Vector2(28f, -790f), new Vector2(180f, 48f), Previous, new Color(0.18f, 0.20f, 0.24f, 1f));
        ui.Button(panel, "Siguiente", new Vector2(224f, -790f), new Vector2(180f, 48f), Next, new Color(0.22f, 0.32f, 0.28f, 1f));
    }

    void DrawPage(Transform panel) {
        switch (page) {
            case 0:
                ui.Picture(panel, "Guide/hexcombat-cover", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "HexCombat es un combate por turnos sobre un tablero hexagonal.\n\nHasta 5 fichas de jugador por lado; las invocaciones son adicionales. Gana quien elimina al rival. Si ambos equipos caen en la misma acción, pierde quien recibe más daño tras mitigación; en igualdad pierde el atacante.");
                break;
            case 1:
                ui.Picture(panel, "Guide/guide-board", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "El tablero tiene tres zonas: Equipo 1, neutral y Equipo 2.\n\nCada ficha activa ocupa una casilla; las derrotadas liberan la suya. Cerca es 1 casilla y Lejos es 2, y admite Cerca salvo excepción. Dentro de zona propia cualquier ficha cuenta como cercana para selección. Los radios usan distancia hexagonal real. El atajo de zona propia cuesta 1 PM y sigue un recorrido válido.");
                break;
            case 2:
                DrawMoveDiagram(panel);
                Body(panel, 820f, "Cada ficha empieza con 2 PM y 1 PA. Caminar una casilla consume 1 PM. Gastar el PA cierra el movimiento. Las habilidades de 0 PA conservan el movimiento.\n\nClic derecho muestra el recorrido y al soltar se ejecuta la ruta. Se comprueban trampas en todas las casillas, incluso en los atajos.");
                break;
            case 3:
                ui.Picture(panel, "Guide/guide-control", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "Todos los Tanques y los MDPS que tengan control indicado en su ficha controlan las casillas de su radio.\n\nEntrar en control enemigo agota los PM restantes. Si se empieza dentro, se puede salir; avanzar a otra casilla controlada termina el movimiento. Los destinos controlados requieren caminar. El PA se conserva.");
                break;
            case 4:
                DrawTurnDiagram(panel);
                Body(panel, 820f, "El combate va por bloques de equipo. Orden fijo: Bardo, Tanque, MDPS, RDPS, Healer. Dentro del mismo rol se conserva el orden de colocación.\n\nUna ronda termina tras ambos bloques. El Tanque recibe 1 PA defensivo al empezar el bloque enemigo y puede intervenir si puede compensar un efecto enemigo. Las defensas específicas siguen pendientes de diseño.");
                break;
            case 5:
                ui.Picture(panel, "Guide/guide-roles", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "Tanque: resiste, controla casillas y protege aliados. MDPS: daño cuerpo a cuerpo; algunos controlan área. RDPS: daño a distancia. Healer: cura y apoya. Bardo: apoyo y primer rol del bloque.");
                break;
            case 6:
                DrawClassDiagram(panel);
                Body(panel, 820f, "Clases base: Bandido, Druida, Luchador, Sacerdote, Hechicero y Bardo.\n\nNiveles 1–5: base. 6–10: especialización. 11–15: subespecialización. Cada tramo hereda habilidades y las mejoras sustituyen por ID. Las fichas incompletas aparecen como pendientes.");
                break;
            case 7:
                DrawDamageDiagram(panel);
                Body(panel, 820f, "Daño y cura: atributo × bono. Se redondea al entero más próximo.\n\nEl daño usa una resistencia de tipo. Físico y Mágico cubren sus derivados; se elige la mayor entre general y particular. Químico y Veneno eligen la mayor entre Químico y el menor de Físico y Mágico. La reducción se limita a 0–75 %.\n\nLacerante es un tipo; Sangrado es un estado explícito. Los periódicos se resuelven al inicio y la duración se descuenta al final del turno afectado. Los controles se renuevan por estado; periódicos de habilidades distintas permanecen separados.");
                break;
            default:
                DrawControlDiagram(panel);
                Body(panel, 820f, "Clic izquierdo selecciona ficha, pulsa botones o confirma un objetivo.\n\nClic derecho mueve o muestra el camino.\n\nLas habilidades se arman desde la sección inferior y luego se elige el objetivo.\n\nEscape abre el menú de pausa: guía, ajustes o volver al inicio.");
                break;
        }
    }

    void Body(Transform panel, float x, string text) {
        Text body = ui.Label(panel, "Body", 20, TextAnchor.UpperLeft);
        MenuUi.Place(body.rectTransform, new Vector2(x, -86f), new Vector2(820f, 680f));
        body.text = text;
    }

    void DrawMoveDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "MoveArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "2 PM para caminar y 1 PA para habilidad", new Vector2(20f, -16f));
        Step(frame, "1", "Camina", new Vector2(40f, -120f), new Color(0.20f, 0.34f, 0.46f, 1f));
        Step(frame, "2", "Camina", new Vector2(270f, -120f), new Color(0.20f, 0.34f, 0.46f, 1f));
        Step(frame, "PA", "Habilidad", new Vector2(500f, -120f), new Color(0.46f, 0.34f, 0.16f, 1f));
        Caption(frame, "Entrar en control agota los PM restantes. El PA se conserva.", new Vector2(20f, -280f));
    }

    void DrawTurnDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "TurnArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "Una ronda: bloque de un equipo y después el otro", new Vector2(20f, -16f));
        Step(frame, "A", "Equipo 1", new Vector2(40f, -120f), new Color(0.16f, 0.28f, 0.46f, 1f));
        Step(frame, "B", "Equipo 2", new Vector2(270f, -120f), new Color(0.46f, 0.18f, 0.18f, 1f));
        Step(frame, "C", "Nueva ronda", new Vector2(500f, -120f), new Color(0.28f, 0.28f, 0.20f, 1f));
        Caption(frame, "Orden fijo: Bardo, Tanque, MDPS, RDPS, Healer.", new Vector2(20f, -280f));
    }

    void DrawClassDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "ClassArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "Progresión de una ficha", new Vector2(20f, -16f));
        Step(frame, "1-5", "Base", new Vector2(40f, -120f), new Color(0.20f, 0.28f, 0.38f, 1f));
        Step(frame, "6-10", "Especialización", new Vector2(270f, -120f), new Color(0.24f, 0.32f, 0.28f, 1f));
        Step(frame, "11-15", "Subespecialización", new Vector2(500f, -120f), new Color(0.36f, 0.28f, 0.18f, 1f));
        Caption(frame, "La especialización hereda la base. La subespecialización hereda ambas.", new Vector2(20f, -280f));
    }

    void DrawDamageDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "DamageArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "Familias y tipos", new Vector2(20f, -16f));
        Step(frame, "F", "Físico", new Vector2(40f, -110f), new Color(0.40f, 0.24f, 0.16f, 1f));
        Step(frame, "M", "Mágico", new Vector2(270f, -110f), new Color(0.22f, 0.24f, 0.46f, 1f));
        Step(frame, "V", "Veneno = Químico", new Vector2(500f, -110f), new Color(0.22f, 0.36f, 0.22f, 1f));
        Caption(frame, "Lacerante, Gélido y Fuego son físicos. Psicológico, Divino y Natural son mágicos. Químico es físico y mágico a la vez.", new Vector2(20f, -280f));
    }

    void DrawControlDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "ControlArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "Durante la partida", new Vector2(20f, -16f));
        Step(frame, "Izq", "Seleccionar", new Vector2(40f, -120f), new Color(0.20f, 0.28f, 0.38f, 1f));
        Step(frame, "Der", "Mover", new Vector2(270f, -120f), new Color(0.20f, 0.34f, 0.28f, 1f));
        Step(frame, "Esc", "Pausa", new Vector2(500f, -120f), new Color(0.36f, 0.28f, 0.18f, 1f));
        Caption(frame, "La guía y los ajustes también se abren desde la pausa.", new Vector2(20f, -280f));
    }

    void Step(Transform parent, string mark, string caption, Vector2 position, Color color) {
        RectTransform box = ui.Box(parent, caption, color, position, new Vector2(200f, 120f));
        Text text = ui.Label(box, "Step", 22, TextAnchor.MiddleCenter);
        text.text = mark + "\n" + caption;
    }

    void Caption(Transform parent, string text, Vector2 position) {
        Text label = ui.Label(parent, "Caption", 20, TextAnchor.UpperLeft);
        MenuUi.Place(label.rectTransform, position, new Vector2(720f, 64f));
        label.text = text;
    }

    void Previous() {
        page = (page + Titles.Length - 1) % Titles.Length;
        GameAudio.Ensure().PlayBack();
    }

    void Next() {
        page = (page + 1) % Titles.Length;
        GameAudio.Ensure().PlayClick();
    }
}
