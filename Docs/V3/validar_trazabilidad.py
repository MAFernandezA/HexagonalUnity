"""Comprueba los enlaces de la matriz V3 sin modificar documentos ni ejecutar Unity."""
from pathlib import Path
from zipfile import ZipFile
import posixpath
import re
import xml.etree.ElementTree as ET

BASE = Path(__file__).resolve().parent
ROOT = BASE.parents[1]


def check(condition, message):
    if not condition:
        raise ValueError(message)


def text(node):
    return "".join(t.text or "" for t in node.iterfind(".//{*}t")).strip()


def sheets(name):
    with ZipFile(BASE / name) as z:
        shared = [text(x) for x in ET.fromstring(z.read("xl/sharedStrings.xml"))] if "xl/sharedStrings.xml" in z.namelist() else []
        paths = {r.get("Id"): posixpath.normpath(posixpath.join("xl", r.get("Target"))).lstrip("/")
                 for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
        result = {}
        for sheet in ET.fromstring(z.read("xl/workbook.xml")).findall(".//{*}sheet"):
            key = next(v for k, v in sheet.attrib.items() if k.endswith("}id"))
            rows = {}
            for row in ET.fromstring(z.read(paths[key])).iterfind(".//{*}row"):
                values = {}
                for c in row.findall("{*}c"):
                    v = c.findtext("{*}v") or ""
                    kind = c.get("t")
                    check(kind != "e", f"{name} {sheet.get('name')} {c.get('r')} {v}")
                    if kind == "s":
                        v = shared[int(v)]
                    elif kind == "inlineStr":
                        v = text(c)
                    if v:
                        values[re.match("[A-Z]+", c.get("r"))[0]] = v.strip()
                if values:
                    rows[int(row.get("r"))] = values
            result[sheet.get("name")] = rows
        return result


def word(name):
    with ZipFile(BASE / name) as z:
        for row in ET.fromstring(z.read("word/document.xml")).iterfind(".//{*}tr"):
            cells = [text(c) for c in row.findall("{*}tc")]
            if cells and re.fullmatch(r"R[N]?F-\d+", cells[0]):
                yield cells


def index(records, label, key="A"):
    result = {}
    for row in records:
        uid = row.get(key)
        check(uid and uid not in result, f"{label} · ID vacío o duplicado {uid}")
        result[uid] = row
    return result


def validate():
    book = sheets("Matriz_trazabilidad_v3.xlsx")
    design = sheets("Habilidades_v3.xlsx")

    def rows(name):
        return [v for i, v in book[name].items() if i > 3]

    req = index(rows("Requisitos"), "Requisitos")
    cases = index(rows("Aceptación"), "Aceptación")
    runs = index(rows("Ejecuciones"), "Ejecuciones")
    srs = list(word("SRS_v3.docx"))
    source = [v for v in srs if len(v) == 2] + list(word("SDS_v2.docx"))
    summary = [v for v in srs if len(v) == 3]
    for group in [source, summary]:
        ids = [r[0] for r in group]
        check(len(ids) == len(set(ids)) and set(ids) == set(req), f"Revisar SRS/SDS {set(ids) ^ set(req)}")
    for uid, statement in source:
        check(statement == req[uid]["G"], f"{uid} difiere de su fuente")
    for uid, module, case in summary:
        check(case == req[uid]["F"] + " · " + req[uid]["E"], f"{uid} §10 desactualizado")
        check(module.startswith(req[uid]["D"] + " · "), f"{uid} sección de diseño incorrecta")

    targets = {"Aceptación": cases, "Prueba previa": index(rows("Pruebas"), "Pruebas"),
               "Ficha": index(rows("Fichas"), "Fichas"), "Brecha": index(rows("Brechas"), "Brechas")}
    edges = set()
    for row in rows("Relaciones"):
        uid, kind, key, locator = (row[c] for c in "ABCD")
        check(uid in req, f"Requisito desconocido {uid}")
        edge = (uid, kind, key)
        check(edge not in edges, f"Enlace duplicado {edge}")
        edges.add(edge)
        if kind in targets:
            check(key in targets[kind], f"Destino desconocido {edge}")
        else:
            check(kind in {"Módulo a revisar", "Diagrama", "Catálogo", "Metadatos", "Propuestas"}, f"Relación desconocida {kind}")
            folder = ROOT if kind in {"Módulo a revisar", "Catálogo"} else BASE
            check((folder / locator.split(" · ")[0]).is_file(), f"Falta {locator}")
    for kind, records in targets.items():
        for key, record in records.items():
            linked = {u for u, k, v in edges if k == kind and v == key}
            check(linked, f"Sin requisito {key}")
            if kind in {"Ficha", "Prueba previa"}:
                column = "H" if kind == "Ficha" else "F"
                check(linked == set(record[column].split(", ")), f"Enlace inverso incorrecto {key}")
            if kind == "Aceptación":
                check(record["B"] in linked, f"Caso sin enlace {key}")
                if record["E"] != "Por ejecutar":
                    check(record.get("F") in runs, f"Falta ejecución de {key}")
    for uid, row in req.items():
        check((uid, "Aceptación", row["F"]) in edges, f"Falta caso {uid}")
        check(cases[row["F"]]["D"] == row["H"], f"Criterio distinto {uid}")
        check(any(u == uid and k == "Módulo a revisar" for u, k, v in edges), f"Falta módulo {uid}")

    cards = index((r for sheet in design.values() if sheet.get(1, {}).get("A") == "ID"
                   for i, r in sheet.items() if i > 1 and re.fullmatch("[A-Z]+[0-9]+", r.get("A", ""))), "Habilidades")
    check(cards.keys() == targets["Ficha"].keys(), "Actualizar IDs de fichas")
    for key, card in cards.items():
        trace = targets["Ficha"][key]
        check((card["C"], card["Y"]) == (trace["D"], trace["E"]), f"Ficha distinta {key}")
    states = index(rows("Estados"), "Estados")
    check(set(states) == {r["A"] for i, r in design["Estados"].items() if i > 1}, "Actualizar estados")
    effects = index(rows("Efectos"), "Efectos")
    original = index((r for i, r in design["Efectos de habilidades"].items() if i > 1), "Operaciones", "B")
    check(effects.keys() == original.keys(), "Actualizar IDs de efecto")
    mods = {r["B"] for i, r in design["Modificaciones"].items() if i > 1}
    check(mods == {k for k, v in effects.items() if v["H"] == "Sí"}, "Revisar modificaciones")
    for key, row in effects.items():
        check(row["B"] in cards and ("F" not in row or row["F"] in states), f"Referencia rota {key}")
        for a, b in zip("BCDEFG", "ACDEFJ"):
            check(row.get(a) == original[key].get(b), f"Revisar {key} columna {a}")
    print(f"OK · {len(req)} requisitos, {len(cases)} casos, {len(edges)} relaciones, {len(cards)} fichas y {len(effects)} efectos")


if __name__ == "__main__":
    validate()
