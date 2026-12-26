# Notas Planes v2

Ideas a futuro de HexCombat. El detalle puede cambiar. Las reglas vigentes están en el GDD v2. El estado del proyecto está en el Seguimiento de cambios v2.

Versión 2, 20 de diciembre de 2026.

Los [diagramas de V2](Diagramas/README.md) distinguen la arquitectura del prototipo, las reglas vigentes y las decisiones de diseño pendientes. Para seguir una partida, empieza por la [navegación](Diagramas/uml-navegacion.png) y el [ciclo de una ronda](Diagramas/uml-ronda.png).

## Combate

- Mantener el combate por bloques de equipo y la ventaja de preparación de los jugadores.
- Dejar las tiradas de dados para un avance posterior. Cuando vuelvan, se pueden reactivar salvación, críticos, competencia, Bendición e Inspiración.
- Separar PM y PA en el motor. El HUD ya los muestra por separado. Gastar el PA cierra el movimiento de ese turno aunque queden PM. Una habilidad sin coste de PA no cierra el movimiento por sí sola. Amago permite caminar con su PM nuevo después de gastar PA.
- Dar área de control a todos los Tanques y solo a los MDPS cuya ficha lo indique. Impedir el salto de zona propia a destinos bajo control enemigo. Para llegar a ellos hace falta una ruta válida a pie.
- Comprobar las trampas en cada casilla recorrida, también durante el salto de 1 PM. Un enemigo que atraviesa el radio las activa aunque termine fuera. Para el salto, usar la misma ruta válida más corta que se mostró al jugador, incluso si hay otra igual de corta.
- Aplicar los periódicos al inicio del turno afectado salvo activación explícita y descontar la duración al final, aunque se pierda el turno. Los antiguos vencimientos relativos al lanzador pasan a 1 turno de la ficha afectada. Mantener interrupciones expresas y consumos por evento. Reiniciar los usos por ronda al comienzo de cada ronda.
- [ ] Completar individualmente las duraciones vacías de los efectos periódicos en Habilidades_v3.xlsx.
- [x] Renovar controles por nombre de estado, conservar periódicos de habilidades distintas y bloquear turnos completos en los enfriamientos.
- [x] Validar Provocado en movimiento y uso ofensivo de PA. Cada paso válido debe reducir la distancia al provocador. El ataque debe golpearlo o incluirlo en su área.
- [x] Implementar Amago sin PA, después del lanzamiento rival y antes del daño, cuando la ficha vaya a recibir daño en su turno. Conceder 1 PM utilizable aunque se haya cerrado el movimiento por gastar PA. Bloquear dos rondas completas posteriores.
- [ ] Rediseñar Puntos Débiles y sus interacciones con Rematar, Apuñalar 3, Degollar y Trampa Explosiva. Revisar las demás reacciones, como Escabullirse y Bloquear, según las reglas de PA vigentes.
- [ ] Revisar individualmente las habilidades que mencionaban PM como coste de acción. Definir el coste de PA, activación y efectos de desplazamiento por separado.
- [x] Retirar los modificadores secundarios genéricos del catálogo y los campos utilizados para ellos (`modifier`, `modifierText`) al reestructurar el cálculo. Conservar las reglas explícitas de cada habilidad, como Punición, al definir sus efectos. Revisar magnitudes durante el balance.
- [x] Migrar Apuñalar, Hendir y sus reemplazos a DEX. Corregir el alcance de Rayo Dirigido y cargar las condiciones de las nueve preparaciones por ID.
- [ ] Completar los datos pendientes de las preparaciones A12, D8, D13, D23, L7, L32 y S5. Combo L6 y Ataque en Cadena L18 ya usan el sistema común.
- [ ] Implementar Compra de información por 1 PA, con una ronda completa de enfriamiento. Aplicar el aumento de daño al enemigo seleccionado durante 1 turno de la ficha afectada. Definir su magnitud.
- [x] Validar la colocación de trampas en una casilla libre o la del dueño, una por casilla. Impedir que se use la habilidad si falta destino válido. Armar las trampas al finalizar el bloque de su equipo, de inmediato con Maestro Trampero.
- [x] Ocultar las trampas rivales y sus datos de colocación en IA y en juego local. Mostrar los datos completos de las propias y revelar la trampa y sus efectos al equipo afectado al activarse.
- [ ] Diseñar la fórmula definitiva y el reparto de vida enemiga. Mantener provisionalmente el cálculo de depuración que figura en SRS §8.
- [x] Actualizar el cálculo de daño y la guía de Unity según el GDD §11. Retirar la mitigación por RES y DEX. Aplicar una sola resistencia de tipo por golpe, comparando la general y la particular en los derivados y manteniendo la regla propia de Químico y Veneno.
- Completar habilidades que hoy no cumplen la hoja Clases.
- Dejar la arquitectura lista para objetivos de victoria distintos de eliminar a todo el equipo enemigo.
- [x] Validar Cerca (1) y Lejos (2). Una habilidad de alcance Lejos también admite Cerca salvo indicación expresa. Cualquier ficha situada con el lanzador en su zona propia cuenta como cercana. Si existen efectos de distinta potencia por distancia, aplicar el más fuerte en esa zona. Definir los alcances mayores cuando se introduzcan.
- [x] Implementar el mecanismo común de resurrección y la liberación de casilla al confirmar derrota.
- [ ] Completar la vida restaurada de Levantamiento y comprobar su ficha en Unity con la casilla libre y ocupada.
- [x] Registrar el daño tras mitigación antes de limitar la pérdida de vida. Al eliminar simultáneamente las últimas fichas de ambos equipos, pierde el receptor del daño mayor. Si ambos reciben el mismo daño, pierde el atacante. Conservar el registro de vida perdida para calcular contragolpes.
- [x] Implementar invocaciones como fichas adicionales de capacidades reducidas. Actúan después del invocador dentro de su turno. Si este cae, retirar las invocaciones y romper el embelesamiento de enemigos antes de comprobar victoria. Mientras dure el embelesamiento, contar la ficha para el equipo del controlador.
- [x] Conservar la selección del equipo inicial y local exclusiva de depuración. En partida normal ambos son equipo 1.
- El número de fichas enemigas puede crecer hasta lo que permita el tablero. El balance se hace con números.
- Más adelante, comportamientos de enemigo más variados que acercarse y usar una habilidad.

## TO-DO · Acción rápida defensiva del Tanque

![Secuencia UML: Amago antes del daño, registro del impacto y revisión de las defensas por orden de turno.](Diagramas/uml-reacciones.png)

En las pruebas, distingue [daño tras mitigación, vida perdida y compensación pendiente](Diagramas/uml-impactos.png). El [desempate de victoria](Diagramas/uml-victoria.png) usa el primero. El contragolpe usa la segunda.

- [ ] Revisar y equilibrar las habilidades defensivas en `Habilidades_v3.xlsx` y `Mecanicas_Clases_v2.docx`. Empezar por Bloquear, Escudo, Absorber Daño e Intercepción de Luchador y Defensa de la Manada de Druida. Son candidatas a revisión.
- [ ] Indicar para cada defensa qué acción enemiga puede contrarrestar, a quién protege, su alcance, su efecto, sus límites de uso y su enfriamiento. Ajustar los valores de balance teniendo en cuenta el coste de 1 PA.
- [x] Sustituir el intercambio de turnos en Unity. Al comenzar el bloque enemigo, asignar a cada Tanque 1 PA exclusivo para reaccionar, independiente de su PA ordinario.
- [x] Aplicar primero los efectos enemigos. Inmediatamente después, el Tanque podrá gastar su PA defensivo solo si aún lo tiene y dispone de una defensa que pueda revertir o compensar el efecto sobre un objetivo válido en alcance. Conservar el orden del bloque.
- [x] Registrar en `AbilityCaster` el resultado de cada impacto. Guardar la vida anterior y posterior y los estados aplicados. Calcular el contragolpe sobre la vida que se perdió. Llevar las compensaciones por separado para evitar recalcular el ataque o compensarlo dos veces.
- [x] Coordinar en `CombatSession` las respuestas de los Tanques, de uno en uno en su orden de turno. Volver a comprobar las condiciones tras cada respuesta. Aplazar la marca de derrota de `ChangeHealth` hasta el cierre de la acción. Confirmar las fichas que siguen a 0 y comprobar la victoria una vez.
- [x] Actualizar el catálogo, la guía y el HUD. Retirar «Tanque toma el turno», distinguir el PA defensivo del ordinario y mostrar las defensas válidas en Reacciones.
- [ ] Probar un hechizo que ya dañó a un aliado en alcance. El Tanque debe poder responder aunque haya gastado el PA ordinario. Repetir sin PA defensivo, con el aliado fuera de alcance y con un efecto incompatible. En esos tres casos debe rechazarse la respuesta.
- [ ] Probar dos defensas sucesivas sobre el mismo golpe. Si la primera compensa todo, la segunda conserva su PA. Probar también un golpe que deje a la última ficha a 0. Si recupera vida durante la respuesta, la partida continúa sin activar una resurrección.

## Clases

- Revisar las habilidades de Heraldo del Crepúsculo, Cazador de Tormentas, Aniquilador, Centinela y Pacificador según la hoja Clases. [Mecánicas](Mecanicas_Clases_v2.docx) detalla los cambios propuestos.
- [ ] Rediseñar Muro Viviente (Luchador, nivel 15 de Centinela). Entrar en control enemigo ya agota los PM restantes. Definir un efecto de pasiva compatible con esa regla.
- Completar Sacerdote, Hechicero y Bardo.
- Conservar tres opciones de especialización para el Bardo. Definir cómo se eligen y reparten las habilidades cuando se diseñen, con un máximo de 15 al nivel 15.
- Las mecánicas de clase pueden cambiar mientras se balancean.
- Historias al cambiar de subespecialización, cuando el árbol esté más estable.
- Buscar que cada subespecialización se sienta distinta y que los roles del equipo queden equilibrados.

## TO-DO · Rediseños por rama

Consulta el [árbol de herencia por niveles](Diagramas/uml-ramas.png) para identificar qué ramas reciben una habilidad antes de modificarla. Las propuestas de esta sección no cambian por sí solas el árbol.

Mecánicas de clases v2 identifica las 111 habilidades escritas por su ID del Excel y propone agrupar los efectos relacionados dentro de los cinco niveles de cada tramo. Las propuestas de rediseño deberán pasar a su ficha después de fijar coste, objetivo, alcance, activación, duración y uso. Se mantienen las reglas comunes del GDD y los requisitos del SRS.

| Rama e IDs | Prioridad de diseño | Requisitos o tarea relacionada |
| --- | --- | --- |
| Bandido A3–A4, A10, A20, A22, A25 | Rediseñar Esquivar y Puntos Débiles en torno a Amago y al PA único. Resolver remates y bonificaciones sin habilitar habilidades gratuitas por defecto. | RF-19, RF-22, RF-38. TO-DO de reacciones. |
| Asesino A16–A20 | Compartir sistema de trampas, armado, geometría, mejora de radio y visibilidad. Revisar movilidad especial y posible detonación manual. | RF-14–18, RF-32, RF-34, RF-35. Combate. |
| Maestro de Venenos A26–A30 y Artista del Miedo A31–A35 | Definir duración, potencia y renovación de Veneno. Separar la potencia Cercana de la selección a distancia. Engatusar comparte reglas con los demás embelesamientos. | RF-33, RF-35, RF-37–39, RF-44–46, RF-53. |
| Crepúsculo D16–D20 | Priorizar daño a distancia de un objetivo, coste de vida y recuperación propia. Rediseñar Explosión Oscura y Maldición del Bosque como efectos dirigidos. Mantener herencia del Bosque. | RF-24–28, RF-33, RF-35, RF-47–48. |
| Amanecer D21–D25 | Unificar Toque de Vida, Círculo de Sanación y Regalo del Bosque. Confirmar si D23 reemplaza D8. Definir magnitud de Bendición de la Naturaleza, que cura al inicio del turno del Druida a los aliados dentro del radio 1. | RF-19, RF-33, RF-35, RF-41, RF-52. |
| Guardián Lupino D26–D30 | Adaptación por resistencia de tipo. Rediseñar Defensa de la Manada como compensación válida del daño; definir porción, tipo transferido y relación con Forma pasiva. | RF-22, RF-28, RF-39, RF-45–46. Acción rápida defensiva. |
| Cazador de Tormentas D31–D35 | Dar prioridad a daño múltiple instantáneo, conservar Rayo Dirigido y los periódicos como apoyo. Definir compatibilidad con Forma de Lobo e identidad de área. | RF-33, RF-35, RF-38, RF-48, RF-51. |
| Guerrero y Aniquilador L6–L10, L16–L20 | Preparaciones de Golpear en turnos propios y rediseño de daño instantáneo múltiple. Fijar incremento por enemigos adyacentes y sustituir el modificador genérico de Maestría Marcial. | RF-19, RF-24–28, RF-48, RF-50, RF-53. |
| Centinela L21–L25 | Provocación larga múltiple, resistencia Mágica y absorción compatible con PA defensivo. Propuesta: Muro Viviente penaliza el movimiento del siguiente turno al entrar en control, con magnitud pendiente. | RF-15–17, RF-22, RF-36, RF-39. |
| Guardián y Protector L11–L15, L27–L30, L35 | Escudo Humano (L35) ocupa nivel 11 y establece la marca de 1 turno del aliado de Guardián Fiel. Definir su activación, redirección y resistencia de tipo. Revisar Intercepción y desplazamiento sin duplicar compensaciones. | RF-18, RF-22, RF-28–29. Acción rápida defensiva. |
| Pacificador L31–L34, L26 | Rediseñar el oficio MDPS mediante estados físicos y daño instantáneo. Conservar Protección Personal (L31) y aprovechar Golpe de Taser, Contraataque y Golpe de Control (L26, nivel 15). Los controles del mismo nombre se renuevan. | RF-22, RF-33, RF-39, RF-48, RF-50. |
| Sacerdote S1–S6 y ramas por escribir | Completar roles y habilidades por tramo. Punición se conserva; Guerrero Divino prioriza provocación múltiple, autosanación y soporte; Mártir usa devolución de daño; Invocador y Guía del Alma diferencian curación, protección e invocaciones. | RF-22, RF-29, RF-36–37, RF-41, RF-48, RF-50. |
| Hechicero | Diseñar recurso común de Artificiero Arcano, torres estáticas ligadas al Tecnomante, periódicos por ID de Conjurador y diferencias entre Archimago y Brujo. | RF-33, RF-37–38, RF-41, RF-48. |
| Bardo | Definir distribución de tres especializaciones, coste del cambio de género y aceptación de canciones. Mantener orden fijo y condiciones de PA. Diseñar Juglar sin tiradas. | RF-19–21, RF-33, RF-41, RF-49. |

### Convenciones todavía por definir

- Completar los radios individuales que falten. La geometría común ya está definida como área circular por distancia hexagonal real desde su centro. La cercanía de zona propia se aplica al seleccionar, y Alcance queda NA si no hay selección directa.
- Definir alcance, magnitud, tipo de daño transferido y condición de activación de las defensas. Propuesta: compensar solo la vida pendiente de recuperar y registrar cualquier impacto transferido al Tanque como efecto independiente con su resistencia aplicable.
- Para robo de vida y devoluciones, precisar el valor de vida perdida y su tratamiento si una defensa compensa el golpe. La devolución usa la vida perdida registrada por el impacto original; para robo de vida se propone limitar la recuperación al daño efectivo y a la vida faltante.
- Implementar las preparaciones con 0 PA, enfriamiento 2 turnos y duración Por evento según su ficha. Definir el comportamiento de cada habilidad de Forma de Lobo, incluyendo entrada y salida.
- Precisar qué ocurre con la vida máxima y actual cuando una habilidad modifica RES durante el combate. La fórmula de vida usa RES, mientras que la mitigación aplica resistencias de tipo. Revisar esa distinción en Patada de barrido, Forma de Lobo, Estimular y las mejoras o perjuicios de resistencia de otras ramas.
- Completar las fichas aún en blanco por ID y los rediseños pendientes sin convertir los ejemplos numéricos o valores de Rep en reglas de balance.
- Completar la defensa rápida de D29 (alcance Corto ya confirmado) y la magnitud de D25 (radio 1, cura de los aliados en área al iniciar el turno del Druida).
- Precisar qué valor se compara en RF-29 si una sola acción causa varias derrotas definitivas por equipo, además del caso ya definido de las últimas dos fichas.
- Definir cómo se interrumpe un recorrido si una trampa aplica un control que impide continuar, y cómo interactúan las reacciones previas al daño con una trampa o con daño transferido. Conservar la ruta previsualizada y el orden de las ventanas de reacción aprobadas.
- Precisar el redondeo del modificador de exploración antes de recuperar las tiradas. El código utiliza Math.Floor y el GDD habla de truncamiento. El cálculo de combate V2 prescinde de ese modificador.

## Orden de trabajo V2

El [flujo de datos](Diagramas/c4-contenedores.png) muestra qué se genera fuera de Unity. En la partida, `CombatSession` coordina los módulos que se revisan en las fases siguientes.

![C4 de componentes: inicio de partida, sesión, HUD, turnos, validación de rutas y resolución de habilidades sobre las mismas fichas.](Diagramas/c4-componentes.png)

### Implementación del núcleo · 23 de diciembre

Se seguirá este orden durante la migración. Cada fase se cierra después de verificar sus dependencias. Las habilidades incompletas mantienen sus datos de diseño y no adquieren efectos o valores inventados.

- [x] 1. Modelo modular de catálogo, efectos, estados y modificaciones por ID. Catálogo V2 exportable mediante `Tools/import_abilities.py` (111 habilidades, 188 efectos, 40 estados, 84 modificaciones cotejadas, 43 nodos).
- [x] 2. PM, PA ordinario y defensivo, turnos fijos y fases del turno.
- [x] 3. Escala determinista y resistencia única.
- [x] 4. Estados, eventos, duración, usos y enfriamientos.
- [x] 5. Recorrido, control y selección de objetivos.
- [x] 6. Registro de impactos, ventanas de respuesta y cierre de acción.
- [x] 7. Trampas, invocaciones y control temporal.
- [x] 8. Integración de interfaz, IA y guía. Compilación y comprobaciones aisladas realizadas.
- [ ] 8a. Verificar partidas completas en Unity Play Mode, ambos modos, mapas, interacción de las ventanas, navegación y presentación.

### Registro de implementación · 23 de diciembre de 2026

| Fase | Módulos y comprobaciones realizadas |
| --- | --- |
| 1 | `Tools/import_abilities.py` y `class_metadata.json` generan el JSON de esquema 2 de forma reproducible. Validan correspondencias entre fichas, efectos, estados, modificaciones y referencias de habilidad. Se comprobaron 111 IDs, 188 efectos, 40 estados, 84 modificaciones y 43 nodos; 26 fichas definidas superan la validación y 85 están pendientes o en rediseño. |
| 2 | `MovementPoints`, `Combatant` y `TurnManager`: recursos independientes, orden fijo, fases de turno, PA defensivo y preparación de usos y enfriamientos. Comprobados cierre de movimiento, 0 PA, Amago, orden y cambio de bloque/ronda. |
| 3 | `CombatMath` y `EffectLibrary`: atributo × bono, redondeo al entero más próximo con empate al par, una resistencia de tipo. Comprobados ejemplos de mitigación, 10/15 de Punición, jerarquía de tipos y separación Lacerante/Sangrado. |
| 4 | `StatusSet`, `Combatant`, `AbilityPlan` y `AbilityCaster.Effects`: periódicos, duración final, consumo de preparaciones, renovación por estado, usos y enfriamientos. Comprobados Rasgar, renovación, Combo, Regalo del Bosque y Aturdimiento de un turno. |
| 5 | `MoveValidator` y `CombatSession`: rutas, control por ficha, selección y recorrido. Comprobados atajo de 1 PM con ruta válida, llegada a control solo caminando, Provocado y Parálisis. |
| 6 | `ActionResolution`, `AbilityCaster.Reactions` y `CombatSession`: impactos, compensaciones, ventanas consecutivas, derrota y victoria. Probada una defensa de fixture que recupera vida tras un impacto letal, consumo exclusivo de PA defensivo y resolución de empate de equipos. |
| 7 | `AbilityCaster.Traps`, `Combatant` y `TurnManager`: colocación, armado, revelación, víctimas, perfiles de invocación y cambio de equipo. Comprobados Congelante, Maestro Trampero, área solo enemiga, Amago, turno de esbirro y devolución de control. |
| 8 | `CombatHud`, `GuideBook` y `CombatSession`: adaptación de interfaz, selección de reacciones, uso de reglas comunes por la IA y cambio de jugador local. Las 43 fuentes compilan con Roslyn y las 377 referencias del proyecto. Tres advertencias CS0618 ya existentes. Pasaron 58 comprobaciones aisladas del núcleo con dobles de Unity, datos reales del catálogo y assets. Pendiente Play Mode. |

Las pruebas aisladas usaron los módulos C# reales con sustitutos de tablero, recursos y presentación de Unity. Se pueden repetir desde la raíz con `./Tools/verify_combat.ps1` (.NET 10). Para actualizar el catálogo, ejecutar `python Tools/import_abilities.py` y volver a ejecutar las comprobaciones. Las defensas concretas, invocaciones y resurrección necesitan sus valores de diseño para poder habilitarse. Las comprobaciones de fixture validan el mecanismo común. Se intentó una prueba Play Mode en una copia temporal independiente. Unity 6000.6.11f1 no pudo conectar con LicenseClient-M y comunicó que com.unity.editor.headless no estaba disponible. Se cerró esa instancia temporal; queda pendiente la validación de partida en el editor habitual.

**Decisiones provisionales para verificar con diseño**

- Si caen varias fichas de ambos equipos en la misma acción, el desempate agrega el daño tras mitigación por equipo. La regla de las últimas dos fichas está comprobada.
- Una trampa resuelve sus efectos en el hexágono alcanzado. Si aplica un control que impide caminar o deja la ficha a 0, se interrumpe la ruta y se cierra la acción; una posible defensa posterior puede recuperar vida. Amago concede el PM antes del daño y permite gastarlo después de resolver la acción.
- Los efectos de área periódicos anclados a una ficha descuentan su duración al fin del turno de esa ficha. La zona propia modifica la selección, mientras el área usa radio hexagonal real.
- Las trampas conservan el equipo de colocación y la escala capturada al colocarse. Pendiente confirmar el comportamiento al caer o cambiar de equipo el dueño.
- Ante varios objetivos adicionales válidos, se eligen primero los más próximos al objetivo y se desempata por orden de colocación. Pendiente confirmar esa elección con diseño.
- Cada ficha puede tener un turno por ronda, incluso si cambia de equipo por embelesamiento. Si ya actuó, espera a la siguiente ronda; queda pendiente confirmar esta interacción en el diseño del embelesamiento.
- Se conserva el reparto provisional de vida enemiga mediante división entera. La asignación del resto está pendiente.
- Los datos ausentes o reglas de activación aún sin resolución se conservan en el catálogo y la ficha queda inhabilitada. Completar primero las fichas necesarias para la siguiente iteración. Los MDPS con control explícito conservan la ficha del catálogo de clases; revisar sus flags cuando se redefinan sus ramas.



Revisión del 22 de diciembre de 2026. La rama VBC2 contiene el prototipo y 111 habilidades en el catálogo. Las reglas confirmadas permiten iniciar la migración del núcleo sin completar las demás ramas. Las comprobaciones aisladas se registran arriba y en Seguimiento §7. Las comprobaciones de partida del SRS §10 quedan abiertas. Las tareas de diseño pueden avanzar en paralelo según las dependencias indicadas.

| Orden | Trabajo realizable con los datos actuales | Dependencia y criterio de cierre |
| --- | --- | --- |
| 1 | Preparar la correspondencia Excel–JSON de los 111 IDs, padres, roles y reemplazos. Corregir Embaucador/Asesino, Centinela, Tecnomante y Brujo, los roles documentados y los nombres. Usar ID para reemplazos y efectos específicos en lugar de inferirlos por nombre o descripción. Distinguir bono real 0 de bono ausente, coste, objetivo, activación, usos, duración y unidad de enfriamiento pendientes. | RF-40–43, 47–49, 52. Los 111 IDs se corresponden uno a uno y la herencia respeta los niveles y reemplazos en todas las ramas. Resolver D23/D8 antes de activar ese reemplazo. Registrar los MDPS con control explícito por ficha, sin heredarlo automáticamente por rol. |
| 2 | Sustituir el cálculo activo de daño y cura por Atributo × Bono. Aplicar una resistencia de tipo, con las reglas de derivados, Químico y Veneno. Desactivar d20, salvación, competencia, críticos y apoyo en el combate. Eliminar los modificadores secundarios genéricos y el poder base del cálculo vigente. Mantener las fórmulas de vida existentes que siguen siendo válidas. | Paso 1 para los datos de escala. RF-24–28, 30–31, 44–46. Verificar los ejemplos del GDD/SRS y actualizar CombatMath.SelfCheck, distinguiendo fórmulas vigentes de cálculo histórico. |
| 3 | Separar PM, PA ordinario y cierre de movimiento en MovementPoints y Combatant. Cambiar TurnManager a orden fijo, desempate por colocación y bloques. Gestionar usos por turno/ronda y enfriamientos completos. Conservar la selección del equipo inicial/local en depuración. | RF-11–12, 19–21, 38. Mover antes de gastar PA, conservar PA al entrar en control, activar usos gratuitos explícitos y bloquear T2 con enfriamiento 1 usado en T1. Eliminar el intercambio de turno del Tanque y preparar su PA defensivo. |
| 4 | Separar el inicio y el fin del turno en StatusSet, Combatant y CombatSession. Diferenciar efecto instantáneo, persistente, por evento e indefinido. Renovar controles por estado y mantener separados los periódicos de habilidades distintas. Validar Silencio, Ceguera, Incapacidad y Aturdimiento según GDD. | Pasos 2–3. RF-33, 38–39. Probar Aturdimiento de un turno, periódicos de distintos IDs, eventos explícitos y descuento al final del turno afectado perdido. |
| 5 | Unificar MoveValidator, previsualización, movimiento de CombatSession y selección de habilidades. Aplicar control, Parálisis, Provocado y la excepción de cercanía de zona propia. El salto cuesta 1 PM aunque una ruta de marcha cueste 2. Excluir destinos bajo control del salto y conservar el recorrido válido más corto para cada movimiento. | Pasos 3–4. RF-10, 13–18, 35, 39. Una única ruta válida sirve para previsualizar y resolver. Comprobar ruta bajo Provocado, salida de control, Cerca/Lejos y ausencia de destinos inválidos. Las áreas de habilidades específicas requieren confirmar geometría si es ambigua. |
| 6 | Crear registro de impactos y cierre coordinado de acción en AbilityCaster y CombatSession. Guardar daño tras mitigación, vida perdida, estados y compensaciones. Asignar PA defensivo por bloque enemigo y resolver respuestas en orden. Confirmar derrota, liberar casilla, conservar gris y verificar victoria una sola vez. Conectar resurrección con Revive. | Pasos 2–5. RF-22, 29, 36. Probar la ventana con daño letal, compensación completa, empate de últimas dos fichas y casilla de resurrección ocupada. Las defensas concretas todavía requieren fichas revisadas. |
| 7 | Implementar el sistema común de trampas con colocación, armado por bloque, excepción Maestro Trampero, detección durante el recorrido, víctimas enemigas y visibilidad por equipo. Implementar la ventana previa al daño de Amago dentro del turno propio con 1 PM y dos rondas completas de enfriamiento. | Pasos 3–6. RF-18–19, 22, 32, 34, 38. Probar cruce del radio con destino fuera, salto, trampa no armada, revelación al activar y Amago aun con PA gastado. Definir los radios, valores y efectos particulares que carezcan de ficha completa. |
| 8 | Migrar las habilidades concretas ya definidas: Apuñalar/Hendir (DEX), Punición (10/15 con INT 10), alcance de Rayo Dirigido, preparación de Rezo/Combo/Contraataque, Fijar una vez por ronda y los cambios de tipo/nombre de Viales de veneno y Golpe de gracia. Implementar el soporte de Compra de información, Luz Cegadora y Levantamiento y completar sus valores de diseño antes de habilitar sus efectos. | Pasos 1–7 según el efecto. RF-26, 41, 50–53. Cada habilidad tiene pruebas de coste, objetivo, escala y efectos definidos. La magnitud, duración, radio o activación pendientes impiden dar por terminada la ficha correspondiente. |
| 9 | Preparar fichas adicionales vinculadas a su invocador y control temporal con cambio de equipo para victoria. Integrar retirada, devolución del control y comprobación de derrota en el cierre de acción. | Pasos 3, 5 y 6. RF-37. Comprobar turno después del invocador, ocupación y eliminación al caer el controlador. Diseñar las estadísticas de cada invocación y los límites de cada habilidad antes de habilitarla. |
| 10 | Actualizar GuideBook, CombatHud, CombatLog, IA y depuración conforme a cada fase. Validar menú, mapas, audio, selección de clases, acción rápida y reacciones, victoria y partida completa. Verificar el comportamiento con IA y juego local. | Integración de pasos 1–9. RF-01–07, 23, 32 y RNF del SDS. Comprobar el estado realmente implementado y actualizar Seguimiento, sin anunciar como jugables habilidades incompletas. |

### Diseño que puede avanzar con la documentación actual

- Revisar las 111 fichas por ID y cerrar los costes, objetivos, activación, duración, usos, alcance y reemplazos realmente pendientes. Dar prioridad a las habilidades base y las necesarias para la migración anterior.
- Completar la defensa rápida de Bloquear, Escudo, Absorber Daño, Intercepción y Defensa de la Manada. Definir cuánto y qué efecto compensa cada una. Rediseñar Esquivar, Escabullirse, Puntos Débiles, Muro Viviente y las demás reacciones pendientes.
- Completar los efectos de las ramas de Bandido, Druida y Luchador conforme a la identidad de Clases. Aprovechar las propuestas por rama de Mecánicas después de validar su balance.
- Diseñar las 29 habilidades restantes de Sacerdote y las 35 de Hechicero. Para Bardo definir primero cómo funcionan sus tres opciones de especialización y cómo mantiene el límite de 15 habilidades. Diseñar después sus habilidades y recursos.
- Resolver el reparto definitivo de vida enemiga, los límites y capacidades de invocaciones, la geometría de las áreas y las convenciones pendientes anteriores. Hasta entonces conservar la fórmula provisional y las reglas confirmadas.

El flujo comercial, los recursos audiovisuales definitivos, la campaña, el inventario, el sistema de tiradas y la red pueden planearse más adelante. Quedan fuera de la migración del núcleo de combate V2.

## TO-DO · Trazabilidad y coherencia documental

Se completó la revisión de trazabilidad y coherencia documental. Las correcciones a las reglas vigentes se incorporaron a los documentos. Las nuevas propuestas de mecánicas y valores de balance permanecen pendientes. La migración del núcleo está registrada en Orden de trabajo V2.

### Excel y referencias

- [x] Retirar Escala de ejemplo de las hojas de habilidades y Regla de escala de Estructura, junto con la lista de atributos ficticios que alimentaba las fórmulas. Se comprobó que sus 111 fórmulas eran ilustrativas y que el motor usa datos de la ficha real. Se conservan las 20 fórmulas HRETO de Clases, los IDs, niveles, atributos, bonos, filtros y demás datos.
- [x] Actualizar las referencias de Seguimiento §8 y Revision_documental.md a la antigua columna K y a sus fórmulas. El formato conserva K–P para Alcance, Duración, Enfriamiento, Objetivo, Activación y Usos, añade Q–Z para la estructura modular y desplaza las listas de Estructura a AI–AK. Conservar los ejemplos de GDD §9 y SRS §8 como comprobaciones de cálculo.
- [x] Añadir a Mecánicas el ID del Excel delante de cada una de sus 111 habilidades escritas. Diferenciar Apuñalar 2 (A9 y A14) y Rasgar (D9 y D15). Las sugerencias nuevas se vinculan a fichas existentes, reemplazos por ID o niveles todavía libres.
- [x] Aclarar la jerarquía documental. El GDD fija las reglas comunes. SRS las traduce a requisitos. Clases define las identidades y Excel registra las fichas. Mecánicas contiene propuestas, Seguimiento registra el estado del prototipo y este TO-DO los cambios pendientes.

### Correcciones de coherencia incorporadas a Mecánicas

Estas correcciones trasladan decisiones ya confirmadas. Las propuestas de balance y de nuevos efectos permanecen pendientes en la tabla de rediseños por rama. La tabla deja constancia de los hallazgos de la revisión y las correcciones realizadas o propuestas.

| Hallazgo original | Corrección o propuesta documentada |
| --- | --- |
| La introducción de Mecánicas atribuye reutilización a las marcas de Clases. Cazador de Tormentas, Invocador de Esbirros, Arcanista y Tecnomante aún toman Rep 8/16 como enfriamiento. | Rep identifica combinaciones HRETO repetidas. Eliminar esas inferencias de enfriamiento y dejar la magnitud por habilidad pendiente. |
| Heraldo del Crepúsculo aún indica que el GDD deja abierto su padre. | Confirmar Druida del Bosque como padre; conservar RDPS de objetivo único, coste de vida y robo de vida. D19/D20 actuales requieren rediseño de sus áreas. |
| Esquivar habla de gastar su protección aunque el ataque falle. Conjurador propone repetir un conjuro fallido y Arcanista conserva referencias a repetir movimientos fallidos. | Suprimir las propuestas de fallo, repetición y salvación. Definir Esquivar como reacción pendiente de rediseño, según la decisión 30e. |
| Sigilo aparece como habilidad que usa PA. | A23 es una pasiva de 1 PM adicional por turno. Su utilización conserva el cierre del movimiento del RF-19 y la restricción explícita de selección a una casilla. Revisar el encuentro con la excepción de zona propia. |
| Se proponen desplazamientos gratuitos al detonar trampas o ignorar el control solo para salir. | Salir al comenzar un turno dentro de control ya es posible. Para diferenciar al Asesino, diseñar una capacidad explícita de entrada o tránsito. Un PM nuevo respeta el cierre de movimiento salvo la excepción aprobada de Amago. |
| Fijar se interpreta como si su límite por ronda definiera también su duración. | Conservar un uso por ronda y duración indefinida de la marca. Trampa Explosiva mantiene su interacción con Fijar y la de Puntos Débiles sigue en rediseño. |
| Chantaje presenta dos alternativas de interrupción, aunque la ficha original ya dice que el daño interrumpe el efecto. | Chantaje (A11) termina cuando el afectado recibe daño. Chantaje 2 (A34) reemplaza esa habilidad y elimina la interrupción por daño. |
| La acumulación de Cazador de Cabezas presupone varios ataques de PA en el mismo turno. | Preparar la marca y sus efectos mediante usos permitidos en turnos sucesivos; vincular el remate a la acumulación pendiente de Puntos Débiles. La ejecución de múltiples impactos solo procede de una ficha que los defina expresamente. |
| Arañar/Rasguñar y los venenos presentan acumulación indistinta o renovación del mismo tipo. | Coexistencia de periódicos de habilidades de IDs distintos, renovación de la aplicación de la misma habilidad y renovación de controles por nombre. Aplicarlos al inicio del turno afectado. |
| Reñir propone un enfriamiento sin respaldo. Grito de Guerra atribuye su duración al GDD. | Reñir tiene duración 1 y enfriamiento pendiente en D4. Grito de Guerra tiene duración 2 en L4; la duración baja al final del turno. |
| Forma de Lobo limita el conjunto de habilidades, pero Cazador de Tormentas propone perder la forma heredada. | Conservar D11 mientras no exista un reemplazo explícito. Definir salida de Forma y compatibilidad de cada habilidad de sus dos subramas. |
| Varias propuestas hablan de subir o bajar RES o armadura para mitigar directamente. | Diferenciar el atributo RES, que participa en vida, de las resistencias de tipo. Rediseñar Piel Gruesa, Postura Defensiva, Resistencia Férrea, Guardián Fiel y Furia de Combate con su efecto defensivo explícito. Maestría Marcial requiere una escala de STR distinta del antiguo modificador genérico. |
| Defensa de la Manada, Absorber Daño, Bloquear e Intercepción aún mezclan protección previa y compensación posterior. | Usar RF-22. Especificar qué impacto ya resuelto compensa la habilidad, quién puede defender, alcance, tipo de daño transferido, coste del PA defensivo y límites de uso. Permitir defensas sucesivas sobre porciones distintas del daño pendiente. |
| Provocación plantea rodeos y un desplazamiento hacia una casilla marcada. | Validar cada paso hacia el provocador mediante RF-39. Un ataque de área debe incluir al provocador. Si se diseña atracción a una casilla, tratarla como otro efecto de desplazamiento. |
| Pacificador mantiene habilidades de protección aunque Clases lo define como MDPS acumulador de estados. | Intercambiar L35 a Protector y L26 a Pacificador manteniendo los IDs. Conservar L31, L32 como preparación y L34 como control. El PA defensivo pertenece al rol Tanque. Los controles del mismo nombre se renuevan. |
| Guía del Alma y Maestro de Leyendas adelantan el turno de un aliado. | Sustituir la propuesta por una bonificación preparada para la siguiente acción en el turno previsto del aliado. Mantener el orden fijo. |
| Varias ramas sugieren levantar aliados sin comprobar dónde reaparecen. | Aplicar RF-36: una resurrección tras derrota confirmada exige la casilla original libre. La recuperación a 0 dentro de una respuesta defensiva ocurre antes de confirmar derrota. |
| Compañero Animal, esbirros y torres indican distintos momentos de turno o permanencia tras la caída de su invocador. | Aplicar RF-37 a toda ficha invocada: actúa inmediatamente después del invocador y desaparece al confirmar su derrota. Una torre estática se redespliega mediante una habilidad expresa, en vez de caminar. |
| Engatusar y MC Dinero describen efectos de control diferentes y omiten temporalmente el equipo de victoria. | Unificar el embelesamiento según RF-37 y contar la ficha para el controlador mientras dure el efecto. Romperlo al confirmar la derrota del controlador antes de comprobar victoria. |
| Bardo mezcla elegir género gratuitamente cada turno con cambiarlo gastando la habilidad. | Proponer elección del género inicial en la preparación y cambio de género posterior como habilidad de coste de PA explícito. Aplazar la combinación de las tres especializaciones y la asignación de las quince habilidades. |

### Trazabilidad del SRS §10

- [x] Sustituir el párrafo general por una matriz que permite seguir cada grupo de requisitos desde su regla de diseño hasta el módulo, la comprobación de aceptación y la tarea de migración. Las comprobaciones se registrarán en Seguimiento cuando exista implementación y se hayan realizado.

| Requisitos | Fuentes que deben enlazarse | Comprobación prevista |
| --- | --- | --- |
| RF-01–07, RNF-01/06/07/09 | SDS §§2–3 y 7; menú, depuración, MatchSetup, GameManager y GameAudio | Menú y pausa, mapas, retorno al menú sin partida preparada y persistencia de audio. |
| RF-10–19, RF-35, RNF-02/03 | GDD §§2, 6–7, 12; MoveValidator, MovementPoints, CombatSession y HUD | PM/PA, rutas, control, alcance, cercanía de zona propia y excepción A4. |
| RF-20–23, RF-29, RF-36–37 | GDD §§5, 13; TurnManager y CombatSession | Orden fijo, PA defensivo y compensaciones, derrota y victoria, Levantamiento, invocaciones y embelesamiento. |
| RF-24–28, RF-44–46, RNF-05 | GDD §§8–11; Excel por ID, CombatMath y EffectLibrary | Escala real, resistencia única, Químico/Veneno y redondeo. Ejemplos de cálculo de GDD, SRS §8 y Revisión 1–4. |
| RF-30–31 | GDD §10 y SRS §8; DebugMatchSetup, CombatMath y CombatSession | Vida de jugador, bolsa provisional enemiga y vida de las invocaciones. |
| RF-32, RF-34 | GDD §12 y SDS §3.4; A8, A16–A20 | Colocación, armado por bloque, excepción Maestro Trampero, impacto en enemigos y visibilidad. |
| RF-33, RF-38–39 | GDD §§11–12; StatusSet, Combatant, AbilityCaster y MoveValidator | Aturdimiento, periódicos por ID, Provocado, Parálisis y enfriamiento. |
| RF-40–43, RF-47–49, RF-52; RNF-04/08 | GDD §4, Excel, Mecánicas, SDS §6 y AbilityCatalog | 111 IDs, reemplazos, herencia, máximo de 15, identidad Clases y opciones pendientes de Bardo. |
| RF-50–51, RF-53 | Fichas L6, L32, S5, A27, D33, S2, L19 y A30 | Preparación, coste y enfriamiento de Compra de información, alcance de Rayo Dirigido, Aturdimiento, Golpe de gracia y Veneno. |

- [x] Completar RF-18 con la condición de trampa armada de RF-34, RF-19 con la excepción de Amago en SRS §5, RF-29 con la victoria ordinaria del GDD y RF-39 con el bloqueo de movimiento y alcance de Parálisis.
- [x] Registrar en Seguimiento la revisión de Mecánicas. Mantener el estado del código separado de las propuestas de diseño y las comprobaciones pendientes.
- [ ] Ejecutar y registrar las comprobaciones de aceptación del SRS §10 cuando se implementen sus correspondientes requisitos.

## TO-DO · Migración del catálogo de Unity

El prototipo lee [ability_catalog.json](../../Assets/A_Code/Resources/ability_catalog.json). La hoja de diseño es [Habilidades_v3.xlsx](Habilidades_v3.xlsx). Los cambios en la hoja se trasladan al catálogo y se comprueban en la partida por separado.

- [x] Migrar el árbol de Bandido. Embaucador ocupa los niveles 6–10. Asesino y Cazador de Cabezas ocupan los niveles 11–15 y heredan Fijar. Verificar que Trampa Implosiva pertenezca a Asesino. Conservar las 35 habilidades de Bandido y sus niveles.
- [ ] Comprobar el alcance largo de Artista del Miedo y su rol de daño a distancia. Al diseñar las habilidades de Guerrero Divino, respetar el objetivo múltiple.
- [x] Actualizar Punición en el catálogo y el motor. Verificar con INT 10 que inflige 10 de daño Divino de lejos y 15 de cerca antes de mitigar. En zona propia aplica el efecto de 15. Fuera de esa zona, una distancia de tres casillas queda fuera de alcance.
- [x] Migrar los identificadores estables de las 111 habilidades y los campos A–Z. Cargar operaciones ordenadas por ID desde Efectos de habilidades, estados por su ID y modificaciones por referencia. Evitar inferir reglas del nombre o de la redacción. Completar las fichas pendientes antes de habilitar sus efectos.
- [x] Migrar Escudo Humano (L35) a Protector nivel 11 y Golpe de Control (L26) a Pacificador nivel 15. Conservar L31 en Pacificador.
- [ ] Completar coste, activación y redirección de la marca de L35 vinculada con Guardián Fiel.
- [ ] Adaptar Luz Cegadora a solo Aturdimiento, definir su duración. Renombrar la habilidad Ejecución de Luchador a Golpe de gracia y definir su aumento de daño bajo el 20 % de vida. Viales de veneno debe aplicar daño Químico más Veneno, cuya potencia y duración requieren diseño.
- [x] Revisar los padres de Centinela, Tecnomante y Brujo y los roles de Artista del Miedo, Heraldo del Crepúsculo, Invocador de Esbirros, Pacificador y Mártir según Clases.
- [ ] Aplicar Parálisis al validador de desplazamientos según el GDD. Completar los rediseños de habilidades sin recurrir a salvación, fallos o críticos en V2.
- [ ] Actualizar Fijar (una vez por ronda, marca indefinida), separar eventos periódicos del descuento de duración y retirar vencimientos relativos al turno del lanzador. Probar que Aturdimiento de Trampa Congelante dura un turno de la ficha afectada, aunque pierda ese turno.
- [ ] Adaptar Penitencia (S4) a daño Psicológico con Silencio. Diseñar la duración del Silencio.
- [x] Verificar Rasgar D9/D15 con duración (0,3) y el mismo bono en daño instantáneo y periódico. El tipo Lacerante no crea por sí solo un estado. Sangrado usa el ID bleed y se declara en los efectos periódicos de las habilidades.
- [x] Adaptar las trampas de área en AbilityCaster.Traps y AbilityCaster.Effects. Comprobar daño y estado solo de enemigos del equipo de colocación, con Trampa Arcana en una prueba aislada.
- [ ] Completar la ficha de Trampa Explosiva y comprobar en Unity Implosiva, Arcana y Explosiva con aliados, enemigos y lanzador en el radio.

## Presentación

- Conservar la paleta de clase ya aplicada en `PieceColors`. El HUD ya muestra PM y PA por separado y oculta Apoyo y dados.
- Añadir iconos y efectos visuales. Sustituir la música y los sonidos provisionales que genera `GameAudio` cuando estén disponibles los archivos definitivos.
- Sustituir la depuración por un flujo comercial de partida.
- Agregar funciones multijugador, cada jugador con su propio cliente.
- Hasta 5 jugadores, cada uno con su ficha.

## Fuera del combate

- Campaña, eventos, exploración, descanso e inventario.
- Exploración con Atletismo, Sigilo, Pericia, Investigación, Persuasión e Intimidación.
- Objetos con la escala de calidad ya definida. Consumibles, objetos mágicos con máximo 4 equipados, y objetos de misión.
- Historias de clase, personajes y tramas.

## Ideas que ya no marcan el rumbo

- Tabletop Simulator como paso previo.
- Mecánica de cartas.
- Turnos alternados ficha por ficha.
- Iniciativa del Bardo +10 o +8.
- Intercambio de turno entre el Tanque y una ficha de daño.
- El saldo único de 3 PM con 1 reservado para la habilidad. Ahora el PA ordinario cierra el movimiento y se contabiliza por separado.
- Veneno como Químico y Natural a la vez.
- Químico solo como daño mágico.
