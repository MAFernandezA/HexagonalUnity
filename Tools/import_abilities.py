"""Import the editable V2 design workbook into Unity's resource catalogue.

The workbook's IDs and structured columns determine game data. Descriptions
are display text. Unresolved values are exported as such, never guessed.
Run from any directory with Python 3: python Tools/import_abilities.py
"""
from collections import defaultdict
from pathlib import Path
from zipfile import ZipFile
import json
import re
import unicodedata
import xml.etree.ElementTree as ET
import posixpath

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT / "Docs/V2/Habilidades_v3.xlsx"
CATALOG = ROOT / "Assets/A_Code/Resources/ability_catalog.json"
NS = {"x": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
CLASSES = ("Bandido", "Druida", "Luchador", "Sacerdote", "Hechicero", "Bardo")


def key(value):
    value = unicodedata.normalize("NFD", str(value or ""))
    return re.sub(r"[^a-z0-9]+", "-", value.encode("ascii", "ignore").decode().lower()).strip("-")


def workbook():
    with ZipFile(BOOK) as z:
        shared = [
            "".join(n.text or "" for n in s.findall(".//x:t", NS))
            for s in ET.fromstring(z.read("xl/sharedStrings.xml"))
        ] if "xl/sharedStrings.xml" in z.namelist() else []
        rels = {
            r.get("Id"): posixpath.normpath(posixpath.join("xl", r.get("Target").lstrip("/")))
            if not r.get("Target").startswith("/") else r.get("Target").lstrip("/")
            for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))
        }
        result = {}
        for sheet in ET.fromstring(z.read("xl/workbook.xml")).findall(".//x:sheet", NS):
            rel = sheet.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id")
            rows = []
            for row in ET.fromstring(z.read(rels[rel])).findall(".//x:row", NS):
                values = {}
                for cell in row.findall("x:c", NS):
                    raw = cell.findtext("x:v", namespaces=NS)
                    if cell.get("t") == "s" and raw is not None:
                        raw = shared[int(raw)]
                    elif cell.get("t") == "inlineStr":
                        raw = "".join(n.text or "" for n in cell.findall(".//x:t", NS))
                    if raw not in (None, ""):
                        values[re.match("[A-Z]+", cell.get("r"))[0]] = raw
                rows.append(values)
            result[sheet.get("name")] = rows
        return result


def number(raw, default=None):
    try:
        return float(raw)
    except (TypeError, ValueError):
        return default


def duration(raw):
    if raw == "Indefinida":
        return -1
    if raw == "Por evento":
        return -2
    if raw == "Pendiente":
        return -3
    value = number(raw, None)
    return int(value) if value is not None and value >= 0 else -3


def distance(raw):
    return {"Corto": 1, "Largo": 2, "NA": 0}.get(raw, -1)


def links(raw):
    return re.findall(r"\b[ADLSHB]\d+\b", raw or "")


KINDS = {
    "Daño": "damage", "Cura": "heal", "Estado": "status",
    "Modificación": "modify", "Recursos": "resource", "Desplazamiento": "move",
    "Trampa": "trap", "Invocación": "summon", "Resurrección": "revive", "Limpieza": "cleanse",
}
PARAMETERS = {
    "PM": "movement", "PM al inicio de turno": "movement",
    "Radio de control": "controlRadius", "Área de control enemiga": "ignoreControl",
    "Alcance de colocación": "trapRange", "Armado": "trapArm",
    "Escala de trampa": "trapScale", "Radio de efecto y activación de trampas de área": "trapRadius",
    "Daño de trampas": "trapDamage", "Coste PA": "actionCost",
    "Impactos de Golpear": "hitCount", "Objetivos de Golpear": "extraTargets",
    "Radio de Toque de Vida": "areaRadius", "Alcance": "range",
    "Daño recibido": "incomingDamage", "Daño dirigido al aliado": "incomingDamage",
    "Daño infligido": "outgoingDamage", "Daño devuelto": "reflectDamage",
}


def event(raw):
    if raw == "Trampa activada":
        return "trap"
    if raw == "Inicio del turno afectado":
        return "turnStart"
    if raw == "Inicio del turno del Druida":
        return "sourceTurnStart"
    if raw == "Antes del daño":
        return "beforeDamage"
    if raw in ("Tras aplicar efectos enemigos", "Después de la habilidad enemiga"):
        return "afterImpact"
    if raw.startswith("Al usar ") or raw.startswith("Al sanar") or raw.startswith("Al atacar"):
        return "linkedUse"
    if raw == "Siempre" or raw.startswith("Mientras"):
        return "always"
    if raw.startswith("Al recibir daño posterior"):
        return "use"
    if raw == "Uso" or raw.startswith("Uso;"):
        return "use"
    if raw == "Al marcar":
        return "use"
    return "event"


def affected(raw):
    if raw == "Propio":
        return "self"
    if raw == "Activador":
        return "activator"
    if raw == "Equipo propio":
        return "team"
    if "enemigos" in raw.lower() or "enemigo" in raw.lower() and "área" in raw.lower():
        return "enemies" if "área" in raw.lower() or "alrededor" in raw.lower() or "cercanos" in raw.lower() or "en alcance" in raw.lower() else "selected"
    if "aliados" in raw.lower():
        return "allies"
    return "selected"


def effect(row):
    raw = row.get("N", "")
    parameter = row.get("Q", "")
    val = row.get("S", "")
    magnitude = number(val, None)
    numeric_bonus = number(row.get("I"), None)
    return {
        "id": row["B"], "order": int(row["C"]),
        "kind": KINDS.get(row.get("D"), "unsupported"),
        "effectType": row.get("E", ""), "stateId": row.get("F", ""),
        "attribute": "" if row.get("H") == "Heredar" else row.get("H", ""),
        "hasBonus": numeric_bonus is not None, "bonus": numeric_bonus if numeric_bonus is not None else 0,
        "duration": -2 if row.get("D") == "Trampa" and not row.get("J") else duration(row.get("J")),
        "target": affected(row.get("K", "")), "targetLabel": row.get("K", ""),
        "center": {"Lanzador": "self", "Objetivo": "selected", "Casilla de trampa": "trap"}.get(row.get("L"), ""),
        "radius": int(number(row.get("M"), -1)),
        "trigger": event(raw), "activation": raw,
        "condition": "near" if row.get("O") == "Cerca (incluida zona propia)" else "",
        "conditionText": row.get("O", ""),
        "breakOnDamage": raw.startswith("Al recibir daño posterior"),
        "relatedIds": links(row.get("P")),
        "parameter": PARAMETERS.get(parameter, key(parameter)),
        "parameterLabel": parameter, "operation": row.get("R", ""),
        "hasValue": magnitude is not None, "value": magnitude if magnitude is not None else 0,
        "valueText": val, "unit": row.get("T", ""),
        "designState": row.get("U", "Pendiente"), "detail": row.get("V", ""),
    }


def ability(row, effects):
    mode = {"Activa": "active", "Pasiva": "passive", "Reacción": "reaction", "Trampa": "trap"}.get(row.get("R"), "")
    target_label = row.get("N", "")
    reach = distance(row.get("K"))
    if mode == "trap" or "Casilla" in target_label:
        target = "tile"
    elif "derrotado" in target_label:
        target = "defeatedAlly"
    elif reach == 0:
        target = "self"
    elif "aliad" in target_label.lower() or target_label == "Propio o aliado":
        target = "ally"
    else:
        target = "enemy"
    cooldown_text = row.get("M", "")
    cooldown_match = re.match(r"^(\d+)", cooldown_text)
    cooldown = int(cooldown_match[1]) if cooldown_match else (0 if not cooldown_text else -1)
    raw_bonus = number(row.get("G"), None)
    usage = row.get("P", "")
    restriction = row.get("U", "")
    activation = row.get("O", "")
    trigger = "beforeDamage" if mode == "reaction" and any(e["trigger"] == "beforeDamage" for e in effects) else (
        "afterImpact" if mode == "reaction" and "PA defensivo" in restriction else "use")
    uses_per_turn = 1 if "una vez por turno" in activation or "1 Toque de Vida" in usage else 0
    return {
        "id": row["A"], "level": int(row["B"]), "name": row["C"],
        "description": row.get("D", ""), "effectType": row.get("E", ""),
        "attribute": row.get("F", ""), "hasBonus": raw_bonus is not None,
        "attributeBonus": raw_bonus if raw_bonus is not None else 0,
        "replaces": row["I"] if re.fullmatch(r"[ADLSHB]\d+", row.get("I", "")) else "",
        "actionCost": int(number(row.get("J"), -1)), "modality": mode,
        "target": target, "targetLabel": target_label, "range": reach,
        "durationLabel": row.get("L", ""),
        "cooldown": cooldown, "cooldownUnit": "round" if "ronda" in cooldown_text else "turn",
        "usesPerTurn": uses_per_turn, "usesPerRound": 1 if usage == "1 por ronda" else 0,
        "usesPerCombat": 0,
        "activation": activation, "trigger": trigger,
        "requiredState": "forma_lobo" if "Forma de Lobo" in restriction else "",
        "restriction": restriction, "conditionText": row.get("V", ""),
        "additionalCost": row.get("W", ""), "relatedIds": links(row.get("X")),
        "displacement": row.get("Y", ""), "designState": row.get("Z", "Pendiente"),
        "trapTriggerRange": int(number(row.get("T"), 1)) if mode == "trap" else 0,
        "effects": effects,
    }


def main():
    sheets = workbook()
    for sheet in CLASSES:
        headers = sheets[sheet][0]
        if (headers.get("P"), headers.get("U"), headers.get("Z")) != ("Usos", "Restricción", "Estado de diseño"):
            raise ValueError(
                f"El formato de {sheet} requiere migrar el exportador. "
                "Consulta la revisión de fichas y trampas en Notas_Planes_v2.md."
            )
    # Keep the established class IDs and metadata. The Clases sheet supplies
    # resolved parent relations and sub-specialization roles.
    metadata = json.loads(Path(__file__).with_name("class_metadata.json").read_text(encoding="utf-8"))
    nodes = {}
    for c in metadata:
        nodes[c["id"]] = {k: v for k, v in c.items() if k != "abilities"}
        nodes[c["id"]]["source"] = "Docs/V2/Habilidades_v3.xlsx"
        nodes[c["id"]]["abilities"] = []
    by_name = {key(c["name"]): c for c in nodes.values()}
    specialization = None
    root = None
    for r in sheets["Clases"][1:]:
        if r.get("A"):
            root = by_name[key(r["A"])]
        if r.get("B"):
            specialization = by_name[key(r["B"])]
            specialization["parentId"] = root["id"]
        if r.get("C"):
            node = by_name[key(r["C"])]
            node["parentId"] = specialization["id"]
            description = r.get("J", "")
            role = ("Tank" if description.startswith("Tank") else
                    "Healer" if description.startswith("Healer") else
                    "Rdps" if description.startswith("DPS Rango") else "Mdps")
            if node["role"] != role:
                node["controlArea"] = role == "Tank"
            node["role"] = role
    # Modificaciones is the linked view of the parameterized effects.
    # Refuse an export if the same ID carries conflicting design data.
    effect_rows = {r["B"]: r for r in sheets["Efectos de habilidades"][1:] if r.get("B")}
    modification_ids = set()
    modification_fields = dict(zip("ACDEFGHIJKLM", "APKQRSTNJOUV"))
    for row in sheets["Modificaciones"][1:]:
        ident = row.get("B")
        if not ident:
            continue
        if ident in modification_ids or ident not in effect_rows:
            raise ValueError(f"Referencia de modificación inválida: {ident}")
        modification_ids.add(ident)
        for column, source in modification_fields.items():
            if row.get(column, "") != effect_rows[ident].get(source, ""):
                raise ValueError(f"Modificaciones y Efectos no coinciden: {ident}, columna {column}")
    effects = defaultdict(list)
    for r in sheets["Efectos de habilidades"][1:]:
        if r.get("A"):
            effects[r["A"]].append(effect(r))
    seen = set()
    for sheet in CLASSES:
        node = None
        for row in sheets[sheet][1:]:
            ident = row.get("A", "")
            if ident and not re.fullmatch(r"[ADLSHB]\d+", ident):
                node = by_name.get(key(ident))
            if re.fullmatch(r"[ADLSHB]\d+", ident) and row.get("C"):
                if node is None or ident in seen or ident not in effects:
                    raise ValueError(f"ID, clase o efectos inválidos: {sheet} {ident}")
                seen.add(ident)
                node["abilities"].append(ability(row, sorted(effects[ident], key=lambda e: e["order"])))
    if seen != set(effects):
        raise ValueError("Los IDs de las fichas y los efectos no coinciden.")
    state_rows = [
        {"id": r["A"], "displayName": r["B"], "polarity": r.get("C", ""),
         "offensive": r.get("D") == "Sí", "description": r.get("E", ""),
         "reapplication": r.get("F", ""), "activation": r.get("G", ""),
         "designState": r.get("H", "")}
        for r in sheets["Estados"][1:] if r.get("A")
    ]
    state_ids = {s["id"] for s in state_rows}
    effect_ids = set()
    for parent in nodes.values():
        for a in parent["abilities"]:
            if any(x not in seen for x in a["relatedIds"]):
                raise ValueError(f"Referencia de habilidad desconocida: {a['id']}")
            if a["replaces"] and a["replaces"] not in seen:
                raise ValueError(f"Reemplazo desconocido: {a['id']}")
            for e in a["effects"]:
                if e["id"] in effect_ids or (e["stateId"] and e["stateId"] not in state_ids):
                    raise ValueError(f"Efecto o estado inválido: {e['id']}")
                effect_ids.add(e["id"])
                if any(x not in seen for x in e["relatedIds"]):
                    raise ValueError(f"Referencia a habilidad desconocida: {e['id']}")
    content = {"schemaVersion": 2, "source": "Docs/V2/Habilidades_v3.xlsx",
               "states": state_rows, "classes": list(nodes.values())}
    CATALOG.write_text(json.dumps(content, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{len(seen)} habilidades, {len(effect_ids)} efectos, {len(state_rows)} estados, {len(modification_ids)} modificaciones; {len(nodes)} clases.")


if __name__ == "__main__":
    main()
