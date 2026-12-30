# HexCombat · Trazabilidad V3

El [SRS v3, §10](SRS_v3.docx) permite localizar una regla, su módulo inicial y su caso de aceptación. La [matriz filtrable](Matriz_trazabilidad_v3.xlsx) contiene las relaciones completas y el historial. La línea base del 30 de diciembre de 2026 combina el diseño local de V2 con el prototipo de la rama VBC2 en `e721942`. Los archivos copiados conservan su versión de origen salvo el SRS. Usa las copias de esta carpeta para revisar V3.

## Cómo investigar un cambio

1. Para partir de un requisito, busca su ID en **Requisitos**. Los 51 RF proceden del SRS §7. Los 9 RNF proceden del [SDS §7](SDS_v2.docx). Los saltos entre números conservan la numeración original. El [GDD](GDD_v2.docx) y las [fichas](Habilidades_v3.xlsx) determinan las reglas y los datos.
2. En **Relaciones**, filtra por requisito para encontrar módulos, fichas, diagramas, brechas, pruebas y casos. Filtra por destino para recorrer el camino inverso. Una ruta de código señala dónde investigar. La presencia del archivo no demuestra que cumpla la regla.
3. Por ejemplo, busca `A30` en Destino. Revisa RF-33, RF-42, RF-52 y RF-53. En **Efectos**, filtra por A30 y sigue el ID del estado hasta **Estados**. Comprueba el golpe y los pulsos en CA-RF-53. Si cambias la duración, revisa también CA-RF-33.
4. Para investigar una prueba, busca su ID en **Pruebas**. La columna Línea corresponde a `Tools/verify_combat.cs` en la revisión indicada. Si el código se mueve, localiza la aserción por su texto. La hoja **Aceptación** contiene los escenarios propuestos para V3.

## Cómo interpretar la evidencia

La [ejecución EJ-01](Evidencia/EJ-01.txt) pasó las 58 aserciones aisladas del prototipo con .NET 10. No se ejecutó Play Mode. Los 60 casos de aceptación V3 quedan abiertos. Una aserción puede cubrir parte de varios requisitos.

| Cobertura observada | Interpretación |
| --- | --- |
| Caso comprobado | El cálculo señalado tiene un ejemplo ejecutado y coherente con V3. |
| Parcial | Hay evidencia de una parte o de una variante del comportamiento. |
| Desfase | Existe una diferencia comprobada entre el diseño y el prototipo o su exportador. |
| Sin prueba directa | No se identificó una aserción directa en la suite aislada. La función puede existir. |

La hoja **Brechas** agrupa acciones que afectan a varios requisitos. Las responsabilidades son propuestas. El orden recomendado empieza por BR-01, continúa con BR-02 a BR-04 y termina con la validación integrada de BR-05. BR-06 separa el balance provisional y BR-07 delimita el alcance de Bardo.

El exportador todavía lee `Docs/V2/Habilidades_v3.xlsx` y detiene la importación al validar los encabezados de Bandido. El JSON actual conserva 111 IDs, 26 definidos. V3 contiene 175 fichas. Antes de cambiar la ruta del exportador hay que adaptar el esquema, comprobar las fórmulas calculadas y actualizar las pruebas que esperan el catálogo anterior.

## Cómo ampliar la matriz

1. Asigna un ID permanente al requisito en su fuente. Usa RF-54 o RNF-10 como siguientes números disponibles. Conserva los IDs retirados en el historial y documenta sus sustitutos. Si se divide una regla, registra la relación entre origen y sucesores en **Cambios**.
2. Añade una fila en la tabla de **Requisitos** y en el §10 del SRS. Copia el texto exacto de la fuente, identifica la sección de diseño y el primer módulo. Mantén el orden de columnas. Inserta filas dentro de las tablas para conservar los filtros. El resumen cuenta hasta la fila 10000.
3. Define al menos un caso CA por requisito con entrada y resultado observable. Usa un sufijo para variantes, por ejemplo `CA-RF-34-02`. Requisitos y §10 apuntan al caso principal. Añade una fila por cada vínculo en **Relaciones**. Cada par requisito y destino puede aparecer una vez por tipo de relación. Usa las categorías ya existentes o amplía el validador junto con la nueva categoría.
4. Cuando cambie una ficha, actualiza **Fichas**, **Efectos** y **Estados** desde el Excel de diseño. Conserva los IDs y el orden de los efectos. Usa el ID de efecto para llegar a **Modificaciones**. Sincroniza la lista inversa de requisitos en Fichas y Pruebas con los vínculos de Relaciones.
5. Para cada ejecución, crea un ID EJ nuevo, registra fecha, versión o commit, entorno, resultado observado y ruta de evidencia. En Aceptación cambia el estado de `Por ejecutar` a `Superado`, `Fallido` o `Bloqueado` y anota el ID EJ en Evidencia de cierre. Conserva las ejecuciones anteriores. Si cambia una regla, reabre sus casos y registra el impacto en Cambios. Cierra una brecha cuando las comprobaciones correspondientes lo justifiquen.
6. Guarda y recalcula los libros. Desde la raíz ejecuta `python -B Docs/V3/validar_trazabilidad.py` con Python 3.10 o posterior. El script utiliza la biblioteca estándar y lee los valores guardados. Verifica correspondencia entre fuentes, IDs, rutas, casos, fichas, efectos y estados. La comprobación estructural se complementa con revisión humana del significado, pruebas aisladas y Play Mode.

## Criterio metodológico

La separación entre fuentes, requisitos, cambios y comprobación toma como referencia el alcance de [ISO/IEC/IEEE 29148:2018, ingeniería de requisitos](https://www.iso.org/standard/72089.html). Las relaciones en ambos sentidos entre requisitos, diseño, implementación y pruebas siguen la orientación de [NASA Software Engineering Handbook, SWE-052](https://swehb.nasa.gov/spaces/SWEHBVD/pages/102695427/SWE-052%2B-%2BBidirectional%2BTraceability). La clasificación de evidencia y los identificadores son decisiones de HexCombat. Esta adaptación no implica certificación.
