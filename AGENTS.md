# Instrucciones para agentes de HexCombat

## Al retomar el proyecto

- Comprueba la rama, los cambios locales y los últimos commits con `git status --short --branch` y `git log -5 --oneline`. La rama de trabajo actual es `VBC2`. Conserva los cambios que encuentres y revisa las instrucciones de las carpetas en las que vayas a intervenir.
- Lee [Seguimiento de cambios v2](Docs/V2/Seguimiento_de_cambios_v2.docx), especialmente §7, y el [orden de trabajo y registro de implementación](Docs/V2/Notas_Planes_v2.md#orden-de-trabajo-v2). Identifica la última fase comprobada, las decisiones provisionales y las tareas pendientes antes de continuar.
- Consulta el [registro de decisiones aprobadas](Docs/V2/Revision_documental.md) si encuentras una contradicción. Las observaciones sobre el código anterior a la migración son históricas. Verifica el estado actual en el código y en el registro de implementación.

## Fuentes y decisiones de diseño

- El [GDD](Docs/V2/GDD_v2.docx) fija las reglas comunes. El [SRS](Docs/V2/SRS_v2.docx) define los requisitos y su trazabilidad. El [SDS](Docs/V2/SDS_v2.docx) cubre la presentación y los requisitos no funcionales.
- El [Excel de habilidades](Docs/V2/Habilidades_v3.xlsx) es la fuente de las fichas. Usa la hoja Clases para la identidad de cada rama y vincula habilidades, efectos, estados y modificaciones por ID. [Mecánicas de clases](Docs/V2/Mecanicas_Clases_v2.docx) contiene propuestas que deben confirmarse antes de convertirlas en reglas.
- Usa [Temporal diseño habilidades](Docs/V2/Temporal_diseno_habilidades.md) para propuestas de fichas en revisión. Al aprobarlas, incorpora las fichas y sus referencias al Excel, registra las decisiones abiertas en Notas y planes y retira del temporal los datos ya trasladados.
- Resuelve discrepancias con las decisiones explícitas más recientes del usuario y actualiza las fuentes afectadas. Si falta una decisión de diseño, registra la contradicción y consulta al usuario. Mantén inhabilitadas las fichas incompletas hasta que se definan sus datos y puedan validarse.
- Distingue Lacerante, tipo de daño físico, de Sangrado, estado periódico explícito. Usa los IDs para preservar referencias al renombrar fichas o efectos.

## Implementación y comprobaciones

- Mantén modulares las reglas comunes. Reutiliza los puntos de entrada, validadores y operaciones compartidos por jugador e IA. Implementa efectos mediante el catálogo y sus referencias en lugar de introducir ramas por nombre de habilidad.
- Cuando cambien las fichas, vuelve a generar `Assets/A_Code/Resources/ability_catalog.json` desde la raíz con `python Tools/import_abilities.py`. El exportador usa el Excel y `Tools/class_metadata.json`. Revisa el diff del JSON generado.
- Ejecuta `./Tools/verify_combat.ps1` con el SDK de .NET 10 al modificar el núcleo o el catálogo. Estas pruebas aíslan las reglas de combate. Para validar escenas, HUD y una partida completa contra IA o en local, usa Play Mode con la versión de Unity indicada en `ProjectSettings/ProjectVersion.txt`.
- Conserva los archivos `.meta` y sus GUID al mover recursos Unity. Revisa el contenido preparado para cada commit y excluye cachés, compilaciones y archivos temporales.

## Al cerrar una fase

- Actualiza [Notas y planes v2](Docs/V2/Notas_Planes_v2.md) con la fase, las decisiones, las comprobaciones ejecutadas y el siguiente pendiente. Actualiza Seguimiento §7 si cambia el estado del prototipo y SRS §10 si cambia la trazabilidad.
- Distingue los resultados de compilación, las pruebas aisladas y los resultados en Play Mode. Registra los bloqueos con su causa concreta. Si modificas Word, revisa visualmente sus páginas, tablas y saltos mediante una exportación a PDF en Word o LibreOffice.