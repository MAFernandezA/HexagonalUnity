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
                Body(panel, 820f, "HexCombat es un combate por turnos sobre un tablero hexagonal.\n\nCada ficha es un personaje con un rol. El objetivo actual es dejar sin vida a todas las fichas del equipo rival.\n\nLos aventureros forman el Equipo 1. El lado rival es el Equipo 2.\n\nHasta 5 fichas por lado. Gana quien elimina al equipo contrario.");
                break;
            case 1:
                ui.Picture(panel, "Guide/guide-board", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "El tablero se divide en tres zonas: Equipo 1, neutral y Equipo 2.\n\nCada ficha ocupa una sola casilla. Dos fichas no pueden compartir casilla.\n\nCerca es 1 casilla. Lejos es 2 casillas.\n\nDentro de la zona propia, los aliados se consideran Cercanos entre sí. Una ficha en su zona puede saltar a otra casilla libre de esa zona con 1 punto de movimiento.");
                break;
            case 2:
                DrawMoveDiagram(panel);
                Body(panel, 820f, "Cada ficha empieza el turno con 3 puntos de movimiento.\n\n2 puntos sirven para caminar. El tercero queda reservado para una habilidad.\n\nAvanzar una casilla gasta 1 punto. Si queda el punto reservado, todavía puedes usar una habilidad o terminar el turno.\n\nClic derecho sobre una casilla muestra el camino y mueve la ficha.");
                break;
            case 3:
                ui.Picture(panel, "Guide/guide-control", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "Tanques y MDPS controlan las casillas adyacentes.\n\nSi una ficha enemiga entra en esa área, su movimiento restante queda en 1 y ese punto solo sirve para una habilidad.\n\nSi la ficha empieza el turno dentro del área, puede salir con el movimiento normal.\n\nSi se mueve a otra casilla que sigue dentro del área, el movimiento queda en 1. Las casillas controladas se marcan en naranja.");
                break;
            case 4:
                DrawTurnDiagram(panel);
                Body(panel, 820f, "El combate va por bloques de equipo. Actúan todas las fichas de un equipo y después todas las del otro.\n\nDentro del bloque, cada ficha tira 1d6 y suma su rol: Bardo +8, Tanque +5, daño +3, Healer +0.\n\nUna ronda termina cuando ambos equipos han actuado.\n\nSi el Tanque aún no ha actuado, puede tomar un turno de daño que ocurra antes que el suyo.");
                break;
            case 5:
                ui.Picture(panel, "Guide/guide-roles", new Vector2(28f, -78f), new Vector2(760f, 428f));
                Body(panel, 820f, "Tanque: resiste, controla casillas cercanas y puede provocar.\n\nMDPS: daño cuerpo a cuerpo, instantáneo o híbrido. Algunos también controlan área.\n\nRDPS: daño a distancia, a menudo periódico o de control.\n\nHealer: cura, escuda, limpia estados y apoya. El Bardo usa iniciativa alta y apoya al grupo.");
                break;
            case 6:
                DrawClassDiagram(panel);
                Body(panel, 820f, "Las clases base son Bandido, Druida, Luchador, Sacerdote, Hechicero y Bardo.\n\nNiveles 1 a 5: clase base. Niveles 6 a 10: especialización. Niveles 11 a 15: subespecialización.\n\nCada tramo aporta habilidades. A nivel 15 hay como máximo una habilidad por nivel, salvo las mejoras que reemplazan a otra.\n\nHechicero y Bardo todavía no tienen habilidades cargadas.");
                break;
            case 7:
                DrawDamageDiagram(panel);
                Body(panel, 820f, "El daño es Físico o Mágico. Físico incluye Sangrado, Gélido y Fuego. Mágico incluye Psicológico, Divino y Natural. Químico cuenta como físico y mágico a la vez. Veneno se trata como Químico.\n\nRES reduce daño físico. DEX reduce daño mágico. Químico solo se reduce si RES y DEX actúan juntas, o si hay resistencia específica de Químico. También cede si el objetivo resiste físico y mágico a la vez.\n\nLos estados del mismo nombre no se acumulan: el más reciente reemplaza al anterior. Silencio, Aturdimiento, Parálisis, Ceguera, Incapacidad, Provocado, Ejecución, Bendición, Inspiración y Escudo ya forman parte del combate.");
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
        Caption(frame, "3 PM: 2 para caminar y 1 para habilidad", new Vector2(20f, -16f));
        Step(frame, "1", "Camina", new Vector2(40f, -120f), new Color(0.20f, 0.34f, 0.46f, 1f));
        Step(frame, "2", "Camina", new Vector2(270f, -120f), new Color(0.20f, 0.34f, 0.46f, 1f));
        Step(frame, "3", "Habilidad", new Vector2(500f, -120f), new Color(0.46f, 0.34f, 0.16f, 1f));
        Caption(frame, "Si el área enemiga corta el paso, queda 1 PM y solo cabe una habilidad.", new Vector2(20f, -280f));
    }

    void DrawTurnDiagram(Transform panel) {
        RectTransform frame = ui.Box(panel, "TurnArt", new Color(0.10f, 0.12f, 0.16f, 1f), new Vector2(28f, -78f), new Vector2(760f, 680f));
        Caption(frame, "Una ronda: bloque de un equipo y después el otro", new Vector2(20f, -16f));
        Step(frame, "A", "Equipo 1", new Vector2(40f, -120f), new Color(0.16f, 0.28f, 0.46f, 1f));
        Step(frame, "B", "Equipo 2", new Vector2(270f, -120f), new Color(0.46f, 0.18f, 0.18f, 1f));
        Step(frame, "C", "Nueva ronda", new Vector2(500f, -120f), new Color(0.28f, 0.28f, 0.20f, 1f));
        Caption(frame, "Iniciativa: 1d6 + rol. El Bardo suma +8.", new Vector2(20f, -280f));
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
        Caption(frame, "Sangrado, Gélido y Fuego son físicos. Psicológico, Divino y Natural son mágicos. Químico es físico y mágico a la vez.", new Vector2(20f, -280f));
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
