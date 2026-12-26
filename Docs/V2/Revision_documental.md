# HexCombat · Revisión documental de V2

**Registro de implementación del 23 de diciembre de 2026.** Las incidencias de código descritas en esta revisión corresponden al estado anterior a la migración. El progreso por fase, las 58 comprobaciones aisladas y los pendientes de diseño y Play Mode se mantienen en [Notas_Planes_v2.md](Notas_Planes_v2.md#orden-de-trabajo-v2) y Seguimiento §7.


**45 decisiones principales confirmadas** · Rama `VBC2` · Revisión `275c64f` · Actualizada el 21 de diciembre de 2026

Las decisiones 1–45 y sus aclaraciones están incorporadas a la documentación. Los rediseños, magnitudes y tareas de migración pendientes se registran en las fichas de habilidades y en [Notas Planes v2](Notas_Planes_v2.md). Las referencias al prototipo describen el código de esta revisión.

| Preguntas | Tema | Documentos que dependen de la respuesta |
| --- | --- | --- |
| 1–4 | **Confirmadas** · Daño, resistencias y redondeo | GDD §§8 y 11, SRS §§7–8, glosario, Mecánicas y Seguimiento |
| 5–9 | **Confirmadas** · Control, movimiento, acción rápida y trampas | GDD §§2–7 y 12–13, SRS §§7.2–7.3, SDS §3.4, glosario, Mecánicas, Notas y Seguimiento |
| 10–14 | **Confirmadas** · Referencias, árbol de clases, Punición y Bardo | Seguimiento, SRS, SDS, GDD, glosario, Notas, Mecánicas, Excel y LEEME de arte |
| 15–19 | **Confirmadas** · Duración, ronda, Muro Viviente, trampas y vida | GDD §§10–12, SRS, glosario, Mecánicas, Seguimiento, Excel y Notas |
| 20–25 | **Confirmadas** · Alcance, derrota, victoria, invocaciones y depuración | GDD §§2, 9 y 13, SRS, SDS, glosario, Mecánicas, Seguimiento, Notas y Excel |
| 26–32 | **Confirmadas** · Efectos, reacciones y trampas | GDD §§11–12, SRS, SDS, glosario, Mecánicas, Seguimiento, Notas y Excel |
| 33–38 | **Confirmadas** · Costes, escalas y preparación de habilidades | Excel, GDD, SRS, Mecánicas, glosario, Seguimiento y Notas |
| 39–44 | **Confirmadas** · Fichas de habilidades, identificadores y nombres | Excel, GDD, SRS, glosario, Mecánicas y Seguimiento |
| 45 | **Confirmada** · Rama de referencia en GitHub | Seguimiento §2 |

## Cómo leer las fuentes

El [índice de diagramas](Diagramas/README.md) enlaza cada vista con su documento y sección. Los diagramas de reglas ilustran las decisiones confirmadas; los párrafos de estado de esta revisión describen el prototipo anterior a la migración.

Según [Seguimiento, §1](Seguimiento_de_cambios_v2.docx), el [GDD](GDD_v2.docx) fija las reglas, el [SRS](SRS_v2.docx) describe el sistema objetivo y el [SDS](SDS_v2.docx) define la presentación. La hoja **Clases** de [Habilidades v3](Habilidades_v3.xlsx) fija la identidad de cada rama. [Mecánicas de clases](Mecanicas_Clases_v2.docx) contiene propuestas. El [glosario](HexCombat_Glosario_v2.docx) explica el juego al jugador.

La revisión distingue las discrepancias de diseño de los cambios que ya tienen dirección. Por ejemplo, V2 ya decidió prescindir de las tiradas. Que el prototipo todavía use dados es una tarea de implementación.

## Daño y resistencias · Decisiones confirmadas

**1. Resistencia general y particular.** Cada tipo tiene su propia resistencia. Físico y Mágico usan la suya. Lacerante, Gélido y Fuego usan la mayor entre Física y la específica. Psicológico, Divino y Natural usan la mayor entre Mágica y la específica. Se aplica una sola resistencia, incluso en caso de empate.

**2. Químico y Veneno.** Se usa `máx(Química, mín(Física, Mágica))`. Una resistencia ausente equivale a 0. Con Química 8, Física 12 y Mágica 10 se elige 10. Si solo se dispone de Física 12, se elige 0.

**3. Atributos y resistencias.** Los atributos RES y DEX quedan fuera de la mitigación de todos los tipos de daño. RES sigue interviniendo en el cálculo de la vida. Los cambios de RES o DEX por habilidades no modifican por sí mismos las resistencias de tipo.

**4. Cálculo y redondeo.** Para la resistencia elegida R, si R ≤ 0 la reducción es cero. Si R > 0, se limita `0.2 × ln(R) − 0.4` a 0–75 %. Se conserva la precisión del porcentaje y se redondea el daño al entero más próximo en cada paso, con empate al par. La resistencia elegida se aplica una vez.

![Actividad UML: elección de una sola resistencia según el tipo de daño y aplicación de la reducción.](Diagramas/uml-mitigacion.png)

### Ejemplos de comprobación

En todos los casos entran 50 puntos de daño. Las resistencias omitidas valen 0.

| Tipo de daño | Resistencias | R elegida | Daño final |
| --- | --- | ---: | ---: |
| Lacerante | Física 8, Lacerante 10 | 10 | 47 |
| Fuego | Física 12, Fuego 9 | 12 | 45 |
| Divino | Mágica 12, Divino 10 | 12 | 45 |
| Natural | Mágica 8, Natural 10 | 10 | 47 |
| Químico | Química 8, Física 12, Mágica 10 | 10 | 47 |
| Veneno | Química 12, Física 10, Mágica 8 | 12 | 45 |
| Químico | Física 12 | 0 | 50 |
| Físico | Física 7 | 7 | 50 |
| Mágico | Mágica 400 | 400 | 12 |

En el último ejemplo, el tope del 75 % deja 12.5 puntos y el empate se resuelve a 12. Es un caso de prueba del límite. El menú de depuración solo ofrece resistencias de hasta 9.

**Estado del prototipo.** [ChemicalResistance y Mitigate](../../Assets/A_Code/Combat/CombatMath.cs) ya calculan la combinación química y el redondeo. Falta retirar el paso por atributos de [MitigateFamily](../../Assets/A_Code/Combat/AbilityCaster.cs), comparar la resistencia general y la particular en [ResistanceAgainst](../../Assets/A_Code/Combat/Combatant.cs) y ajustar la [guía del menú](../../Assets/A_Code/Menu/GuideBook.cs).

## Tablero y turnos · Decisiones confirmadas

**5. Área de control.** Todos los Tanques ejercen control. Los MDPS solo lo ejercen si su ficha lo indica expresamente. El radio base cubre las casillas adyacentes.

**6. Fin del movimiento.** Gastar el PA ordinario termina el movimiento del turno, aunque queden PM. Una ficha que empieza con 2 PM, camina una casilla y usa su PA para atacar ya no puede caminar la segunda. Una habilidad sin coste de PA no cierra el movimiento por sí sola. Amago permite caminar con el nuevo PM que concede incluso después de gastar el PA, según el punto 30.

**7. Salto de zona propia.** Cuesta 1 PM y requiere un destino libre en la zona propia, fuera de control enemigo. A un destino controlado solo se llega caminando por una ruta válida. Al entrar, se pierden los PM restantes y se conserva el PA disponible.

**8. Acción rápida defensiva del Tanque.** Se elimina el intercambio de turnos. Cada Tanque recibe 1 PA exclusivo para reaccionar al inicio del bloque enemigo, aunque ya haya gastado su PA ordinario. Primero se aplican el daño y los estados enemigos. Inmediatamente después, el Tanque puede gastar su PA defensivo si lo conserva y tiene una defensa que pueda revertir o compensar ese efecto. La ficha activa y el orden del bloque se mantienen.

| Tras resolverse un hechizo contra un aliado | Resultado |
| --- | --- |
| El aliado está en alcance, la defensa compensa el efecto y queda 1 PA defensivo | El Tanque puede usar la defensa y gastar ese PA. |
| Ya se gastó el PA defensivo, aunque sobre el ordinario | El Tanque no puede reaccionar. |
| El aliado está fuera del alcance de la defensa | No se permite la acción rápida ni se gasta PA. |
| La habilidad solo protege del próximo golpe | No puede modificar el golpe ya recibido. |

Si varios Tanques pueden intervenir, responden de uno en uno en su orden de turno. Tras cada respuesta se revisa qué efectos quedan pendientes, quién está en alcance y quién conserva su PA defensivo. Si el primero ya compensó todo el efecto, el siguiente conserva su PA.

**Criterio técnico para 8c.** Se registra la vida perdida por cada impacto antes de las compensaciones. El contragolpe usa ese valor. La derrota se confirma al cerrar las respuestas si la ficha sigue a 0 de vida. Después se comprueba la victoria una sola vez. Esto también se aplica a la última ficha. Salvarla durante esa acción no requiere resurrección. El punto 23 regula la eliminación simultánea de ambos equipos.

Por ejemplo, si quedan 8 de vida y llegan 12 puntos tras la mitigación, se pierden 8. Si una defensa compensa 3, la ficha termina con 3 de vida y solo quedan 5 de ese impacto por compensar. La base del contragolpe sigue siendo 8. El [TO-DO de balance y adaptación](Notas_Planes_v2.md#to-do--acción-rápida-defensiva-del-tanque) recoge las defensas candidatas, los ajustes de interfaz y las pruebas.

**9. Trampas durante el recorrido.** Se comprueban las casillas en orden, tanto al caminar como al saltar dentro de la zona propia. Cruzar el radio activa la trampa aunque el destino quede fuera. El salto cuesta 1 PM y sigue la ruta válida más corta de la previsualización. Si hay varias de igual longitud, se comprueba exactamente la que se mostró.

**Estado del prototipo.** [HasControlArea](../../Assets/A_Code/Combat/AbilityCatalog.cs) concede control a todos los MDPS. [AddZoneShortcuts](../../Assets/A_Code/Combat/MoveValidator.cs) puede admitir un salto a un destino controlado. [MoveAndTraps](../../Assets/A_Code/Combat/CombatSession.cs) comprueba las trampas solo al llegar. [TurnManager](../../Assets/A_Code/Combat/TurnManager.cs) conserva el intercambio y [FinishCast](../../Assets/A_Code/Combat/AbilityCaster.cs) gestiona un saldo compartido. El PA defensivo está pendiente de implementación. [ChangeHealth](../../Assets/A_Code/Combat/Combatant.cs) marca la derrota al llegar a 0. El prototipo pasa a `ReturnDamage` el daño después de mitigar, que puede superar la vida perdida.

![Actividad UML: elección de marcha o salto, confirmación de la ruta y comprobación de cada casilla.](Diagramas/uml-ruta.png)

El [ciclo de la trampa](Diagramas/uml-trampa.png) distingue la colocación del armado y de la revelación al equipo afectado.

## Documentación y clases · Decisiones confirmadas

**10. Referencias y estado de VBC2.** Se actualizaron los documentos de V2 y el LEEME de arte. El cambio de raíz consta en `275c64f` y el del HUD en `6793c14`.

| Documento | Estado comprobado |
| --- | --- |
| Seguimiento §§2 y 9 | Git parte de la raíz de Unity e incluye `Assets`, `Packages`, `ProjectSettings` y `Docs`. El histórico local `Docs/V1.rar` está excluido por [Git](../../.gitignore). |
| SRS §3 y [LEEME de arte](../../Assets/Art/LEEME.md) | SRS §6 describe los módulos y SDS §6 las carpetas de recursos. El Manual DND V0.10 forma parte del histórico local. |
| Seguimiento §§7–8 y [Notas](Notas_Planes_v2.md) | La paleta ya coincide con [PieceColors](../../Assets/A_Code/Combat/MatchSetup.cs). El [HUD](../../Assets/A_Code/Combat/CombatHud.cs) muestra PM y PA y oculta Apoyo y dados. [MovementPoints](../../Assets/A_Code/Combat/MovementPoints.cs) aún comparte el saldo. |
| SDS §§6 y 8 y Notas | El catálogo y los efectos se cargan mediante `Resources.Load` y `LoadAll`. Otros recursos, como prefabs, llegan por referencias de escena. [GameAudio](../../Assets/A_Code/Audio/GameAudio.cs) ya genera música y sonidos. Quedan por incorporar los archivos de audio definitivos. |

**11. Árbol de Bandido.** En [Habilidades v3](Habilidades_v3.xlsx), las celdas Bandido!A8 y Bandido!A20 contienen los encabezados de Embaucador (niveles 6–10) y Asesino (11–15). Se conservaron las 35 habilidades en sus filas. Asesino y Cazador de Cabezas heredan Fijar (ID A6) de Embaucador. Trampa Implosiva (ID A16) pertenece a Asesino.

**12. Alcance y objetivos en Clases.** Para estas dos discrepancias prevalecen las descripciones de J5 y J14, que se conservaron. Artista del Miedo tiene alcance largo (E5 = 1) y Guerrero Divino afecta a varios objetivos (H14 = 1).

**13. Punición.** Sacerdote S6 define daño Divino de alcance largo. La base es `INT × 1` y de cerca se suma `INT × 0.5` antes de aplicar la resistencia al golpe. Con INT 10, el daño previo a mitigar es 15 de cerca y 10 de lejos. En zona propia se aplica 15 si ambas fichas están dentro.

**14. Bardo.** Se conservan tres opciones de especialización y el máximo de 15 habilidades al nivel 15. La forma de seleccionar las ramas y repartir las habilidades se decidirá cuando se diseñen. No se ha fijado una frecuencia de cambio.

**Estado del prototipo.** El [catálogo](../../Assets/A_Code/Resources/ability_catalog.json) aún invierte Embaucador y Asesino, asigna a Artista del Miedo el rol MDPS y deja Punición sin tipo y con alcance 1. Para el Bardo registra tres elecciones, pero el selector recorre una sola rama. Las [tareas de migración](Notas_Planes_v2.md#to-do--migración-del-catálogo-de-unity) separan los cambios del Excel de los que requiere Unity.

## Duración, trampas y vida · Decisiones confirmadas

**15. Duración de los estados.** Los periódicos se aplican al inicio del turno del afectado. Los estados de duración numérica pierden una unidad al terminar ese turno, incluso cuando se pierde. Aturdimiento de duración 1 impide actuar durante todo ese turno.

**15a. Vencimiento.** La decisión inicial de vencimiento según el lanzador se revisó el 22 de diciembre. Los efectos antes descritos como «hasta tu siguiente turno» duran 1 turno de la ficha afectada. Se conservan las interrupciones anticipadas expresamente definidas.

**16. Ronda.** Una ronda comprende los bloques de ambos equipos. Los límites de uso por ronda se reinician al empezar la siguiente. Se unificó el término en Fijar y las propuestas de Engatusar.

**17. Muro Viviente.** Se reserva la pasiva para rediseño, pues RF-16 ya consume los PM restantes al entrar en control. La fila 31 de Luchador y el TO-DO registran el aplazamiento.

**18. Trampas de área.** Solo un enemigo puede activarlas. El daño y los estados afectan exclusivamente a enemigos del lanzador que estén dentro del radio. Se actualizaron Trampa Implosiva, Arcana y Explosiva en Bandido D21, D23 y D25. Las trampas individuales afectan al enemigo que las activa.

**19. Vida enemiga.** La fórmula definitiva y el reparto quedan aplazados. En depuración, el cálculo provisional usa el mayor nivel del equipo 1 con mínimo 5, el número de jugadores, el dado promedio 6 y la mayor RES del equipo 2. Así funciona el código de [DebugMatchSetup](../../Assets/A_Code/Menu/DebugMatchSetup.cs) y [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs).

Con dos jugadores de niveles 5 y 10, tres enemigos y RES enemiga máxima 8, la bolsa provisional es `10 × 2 × (6 + 8) = 280`. SplitEnemyHealth da 93 a cada enemigo y descarta el punto sobrante. SetMaxHealth garantiza un mínimo de 1 al asignar vida. El diseño futuro resolverá también el reparto del residuo. [CombatMath](../../Assets/A_Code/Combat/CombatMath.cs).

**Estado del prototipo.** TickDots disminuye la duración antes de comprobar Aturdimiento. ExpireSourceTurns se llama desde OnPieceTurnStarted, que puede omitirse. AbilityCatalog.Prepare aún reconoce «una vez por ciclo». ResolveTrap aplica efectos de área a ambos equipos. Estas diferencias requieren las adaptaciones enumeradas en [Notas](Notas_Planes_v2.md).

## Alcance, derrota y victoria · Decisiones confirmadas

**20. Cercanía en zona propia.** Cualquier ficha situada con el lanzador en su zona propia cuenta como cercana, sea aliada o enemiga.

**21. Distancia y alcance.** Cerca significa una casilla y Lejos dos. Las habilidades de rango Lejos también admiten Cerca salvo indicación expresa. Las distancias mayores se indican por número de casillas o términos definidos, como Muy lejos o Extremadamente lejos.

**21a y 21b.** Punición conserva alcance largo porque admite Cerca. Si la potencia depende de la distancia, en zona propia se aplica el efecto más fuerte, usualmente el de Cerca. Con INT 10, Punición obtiene 15 allí aunque las fichas estén separadas por dos casillas o más.

**22. Ficha derrotada y resurrección.** La derrota confirmada deja una marca gris y libera la casilla. Resucitar exige que la casilla original esté libre. Se actualizó Levantamiento (Luchador D30).

**23. Eliminación simultánea.** Si ambos equipos pierden sus últimas fichas en la misma acción, pierde quien recibe el daño más alto tras mitigación, incluso si supera la vida restante. Si los daños son iguales, pierde el atacante.

Ejemplo de 23a. Con daños finales de 18 al atacante y 22 al defensor, pierde el defensor. Si ambos reciben 18, pierde el atacante. El cálculo del contragolpe conserva la vida perdida registrada en 8c.

**24. Invocaciones.** Son fichas adicionales a los cinco jugadores iniciales, con capacidades reducidas, que ocupan casilla y actúan inmediatamente después del invocador dentro de su turno. Si este queda derrotado, desaparecen las invocaciones y se rompe el efecto sobre enemigos embelesados. Se revisó Engatusar (Bandido D41).

**24a.** Una ficha embelesada cuenta para la victoria del equipo del controlador mientras dure el efecto. Al cerrar la acción se resuelve la retirada de invocaciones y la ruptura del embelesamiento si cae el controlador, antes de contar las fichas vivas de cada equipo.

Véanse las [ventanas de reacción](Diagramas/uml-reacciones.png) y la [decisión de victoria](Diagramas/uml-victoria.png) para seguir el orden de las decisiones 8 y 22–24.

**25. Depuración.** Las opciones de equipo inicial y local se reservan para depuración. En partidas normales ambos corresponden al equipo 1.

**Estado del prototipo.** InAbilityRange acepta distancias menores o iguales al alcance. SetDefeated libera la casilla y Revive comprueba la ocupación, pero Levantamiento no llama a Revive. CheckWinner favorece al equipo 1 cuando ambos equipos quedan vacíos. Las capacidades de invocación y embelesamiento requieren implementación. [MoveValidator](../../Assets/A_Code/Combat/MoveValidator.cs), [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs), [AbilityCaster](../../Assets/A_Code/Combat/AbilityCaster.cs).

## Efectos, reacciones y trampas · Decisiones confirmadas

**26. Duración de periódicos.** Cada duración vacía queda pendiente de diseño individual. La aplicación al inicio del turno afectado sigue el punto 15. Los efectos por evento conservan su activación propia.

**27. Enfriamiento.** Un enfriamiento de 1 turno exige pasar el siguiente turno propio completo sin usar la habilidad. Si se usa en T1, queda bloqueada en T2 y vuelve a estar disponible en T3. Las habilidades con otra unidad la indican expresamente.

**27a. Columna Rep.** En la hoja Clases se usa para identificar combinaciones repetidas de HRETO (Habilidades, Rango, Efecto, Tiempo y Objetivo, definidos en Estructura). Los valores 8 y 16 emparejan las filas con la misma combinación. Los enfriamientos de combate se escriben en las fichas de habilidad.

**28. Renovación de estados.** Los controles se renuevan por nombre de estado, aunque procedan de habilidades distintas. Los periódicos de habilidades diferentes se mantienen separados.

**29. Provocado.** Cada paso del recorrido de la ficha provocada debe reducir la distancia al provocador. Si no hay un paso válido que la reduzca, no puede caminar. Si usa el PA de forma ofensiva, debe golpear al provocador e incluirlo dentro del área si usa una habilidad de área.

**30. Amago.** Concede 1 PM si la ficha va a recibir daño durante su turno normal. Puede activarse después de que el enemigo lance su acción y antes de recibir daño, sin gastar PA. Permite caminar con ese PM aun después de haber gastado el PA ordinario. Se retiraron las referencias que permitían ejecutar habilidades por medio de Amago.

**30a–30e.** Amago bloquea las dos rondas completas posteriores a su uso. Si se utiliza en la ronda 3, vuelve en la ronda 6. Puntos Débiles, sus interacciones con Rematar, Trampa Explosiva, Apuñalar 3 y Degollar, y las demás reacciones quedan pendientes de rediseño. La defensa rápida del Tanque sigue el punto 8. Amago concede 1 PM fijo y los campos de atributo y bono quedan vacíos.

**31. Colocación y armado de trampas.** Se permite colocar una trampa en una casilla libre al alcance o en la casilla de su dueño. Solo puede haber una trampa por casilla. Se arma al terminar el bloque del equipo del dueño. Maestro Trampero arma inmediatamente. Si no hay una casilla válida disponible, la habilidad está indisponible.

**32. Visibilidad.** Tanto contra IA como en juego local, cada equipo ve únicamente sus propias trampas con toda su información (propiedades del efecto, radio, ubicación, autor y estado de armado). Cuando una trampa rival se activa, se revela al equipo afectado junto con sus efectos.

**Estado del prototipo.** TickCooldowns descuenta al inicio del turno, ApplyTags incluye el nombre de la habilidad en la clave del estado, y TargetReason solo limita algunos objetivos de Provocado. PlaceTrap omite la ocupación por fichas, no tiene estado de armado y TrapVisibleTo permite ver todas las trampas contra IA. Actualizar también el catálogo y la selección de Amago. [Combatant](../../Assets/A_Code/Combat/Combatant.cs), [AbilityCaster](../../Assets/A_Code/Combat/AbilityCaster.cs) y [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs).

## Costes, escalas y preparación · Decisiones confirmadas

**33. Coste de acción.** Las referencias antiguas al uso de PM para otras acciones pasan a PA. En Bandido D9, D16 y D30 y Druida D11, D29 y D30 se indica «sin coste de PA». Sigilo, Enzarzar, Tacto Espinoso y Amago conservan las mecánicas reales de PM. Los costes de cada ficha quedan sujetos a revisión individual.

**34. Bonos secundarios.** Se retiran del Excel los campos genéricos de atributo y bono secundario, incluidos sus valores y cabeceras. Se conservan el atributo, el bono principal y las reglas expresas de cada habilidad. Punición mantiene su bonificación de cercanía aprobada en el punto 13. Queda pendiente retirar los campos `modifier` y `modifierText` y revisar su uso en el motor al migrar el catálogo.

**35. Apuñalar y Hendir.** Escalan con DEX. Se actualizan las dos habilidades y sus reemplazos en las distintas ramas de Bandido. Tirria conserva su propia regla de cambio de atributo.

**36. Rayo Dirigido.** Se asigna alcance largo, que admite Cerca conforme a la decisión 21.

**37. Estados de preparación.** Rezo se consume al ejecutar la siguiente sanación, Combo al ejecutar el siguiente Golpear y Contraataque al ejecutar el siguiente ataque después de Bloquear. Las preparaciones activas cuestan 0 PA y tienen 2 turnos propios completos de enfriamiento. La duración se expresa como Por evento. La preparación por sí misma no inflige daño ni cura.

**38. Compra de información.** Gasta 1 PA y queda bloqueada durante una ronda completa posterior al uso. Si se usa en la ronda 3, vuelve en la 5. Selecciona un enemigo que recibe daño aumentado de todos los personajes durante 1 turno de la ficha afectada. La cuantía del aumento queda pendiente de diseño.

## Definiciones finales de habilidades · Decisiones confirmadas

Los números de fila corresponden a [Habilidades v3](Habilidades_v3.xlsx). Las 111 entradas conservan sus niveles. Hay 35 de Bandido, 35 de Druida, 35 de Luchador y 6 de Sacerdote. Hechicero y Bardo carecen de habilidades escritas. Las habilidades corregidas requieren migración al JSON y comprobación en combate.

**39. Luz Cegadora.** Solo aplica Aturdimiento. Su duración queda pendiente de diseño. Se retiró la escala de daño de la ficha, pues el efecto es de control.

**40. Golpe de gracia.** El nombre elegido para la habilidad de Luchador antes llamada Ejecución distingue el ataque del estado Ejecución, que deja la vida en cero. Golpe de gracia aumenta el daño si el objetivo tiene menos del 20 % de vida. Su magnitud queda pendiente de balance.

**41. Viales de veneno.** Daño Químico y estado Veneno. Alcanza hasta cinco enemigos y aumenta el daño contra objetivos con estados negativos según su descripción. Ambos componentes usan el bono actual. La duración del Veneno y el aumento condicional quedan pendientes de diseño. El tipo Veneno se mitiga conforme al punto 2.

**42. Identificadores y campos de diseño.** Las 111 habilidades tienen identificadores únicos y estables. Se conservaron A1–A35 para Bandido y se asignaron D1–D35 para Druida, L1–L35 para Luchador y S1–S6 para Sacerdote. Las futuras habilidades de Hechicero y Bardo usarán H y B respectivamente. Un cambio de nombre, nivel o rama conserva el ID.

| Campo | Uso |
| --- | --- |
| A · ID | Identificador para la hoja y la migración al catálogo |
| I · Reemplaza (ID) | ID de la habilidad sustituida; — cuando no se identifica reemplazo |
| J · Coste PA | 0, 1 o Pendiente según las reglas y la revisión individual |
| N · Objetivo | Ficha, grupo, casilla u objetivo de la habilidad |
| O · Activación | Momento de activación, o Pendiente de rediseño |
| P · Usos | Restricción explícita, según PA y enfriamiento, o Pendiente |

Se reutilizaron las columnas I y J y se añadieron Objetivo, Activación y Usos. La eliminación posterior de Escala de ejemplo desplazó esos tres campos a N–P y las listas de referencia de Estructura a Y–AA. Los IDs distinguen las dos versiones de Apuñalar 2 y Rasgar. Se conservan niveles, atributos, bonos, reglas y las 20 fórmulas HRETO. Los costes ordinarios de 1 PA siguen sujetos a revisión individual (punto 33).

### Revisión de trazabilidad y Escala de ejemplo

Las 111 fórmulas de Escala de ejemplo multiplicaban el atributo ilustrativo de valor 10 de Estructura por el bono de cada ficha. El motor utiliza el atributo real en combate. Se eliminaron esta columna, Regla de escala de Estructura y la lista de atributos ilustrativos. Se comprobó que las 20 fórmulas de Clases para identificar combinaciones HRETO y todos los demás datos del libro se conservan.

SRS §10 vincula los requisitos funcionales y no funcionales a sus fuentes, módulos y comprobaciones. Mecánicas relaciona sus 111 habilidades escritas con los IDs del Excel y corrige las contradicciones con las reglas de V2. Los nuevos diseños y magnitudes siguen detallados como propuestas pendientes en [Notas](Notas_Planes_v2.md#to-do--rediseños-por-rama).

La comprobación del 22 de diciembre precisó el atributo por defecto de Veneno (resuelto como Químico, con prioridad del atributo explícito), la excepción de armado de Maestro Trampero en el glosario, la revelación de trampas en el SDS y la relación de Defensa de la Manada con Forma de Lobo pasiva. Se verificaron los 111 IDs, las veinte filas y fórmulas HRETO y la correspondencia de los roles de Clases con Mecánicas. Las decisiones pendientes sobre los efectos individuales y la secuencia de implementación se detallan en [Notas](Notas_Planes_v2.md#orden-de-trabajo-v2).

### Estructura modular y decisiones de habilidades

La ampliación de Habilidades v3 del 22 de diciembre conserva las columnas A–P y añade Q–Z para Estado aplicado, Modalidad, Centro del área, Radio de efecto, Restricción, Condición adicional, Coste adicional, Habilidades relacionadas, Desplazamiento y Estado de diseño. Activación conserva la columna O y registra el evento desencadenante. Las listas de Estructura se desplazan a AI–AK y se incorpora un diagrama editable.

- Las hojas Estados, Efectos de habilidades y Modificaciones definen los estados reutilizables, los componentes ordenados de cada habilidad y las relaciones con habilidades o parámetros. Se preservan 111 IDs de habilidad y 20 fórmulas HRETO. La migración al catálogo sigue pendiente.
- Duración 0 significa instantáneo. Un entero positivo expresa turnos de persistencia de la ficha afectada. Solo se repiten los efectos que lo indican. Por evento e Indefinida representan consumo y persistencia, respectivamente. Las interrupciones expresas permanecen.
- Los dos Rasgar (D9 y D15) tienen duración (0,3). Los componentes instantáneos y periódicos usan el bono escrito en la ficha. Lacerante es el tipo físico de daño. Sangrado es el estado periódico de tipo Lacerante y solo se aplica expresamente.
- Las preparaciones A12, D8, D13, D23, L6, L7, L18, L32 y S5 cuestan 0 PA, tienen enfriamiento 2 turnos y duración Por evento. Contundencia pasa a activa de tipo Físico.
- Las áreas circulares usan distancia hexagonal real desde su centro. El alcance corresponde a selección directa y queda NA para otras habilidades. Las trampas de área usan el mismo radio para activación y efecto. Trampa Congelante afecta solo al activador.
- Penitencia aplica daño Psicológico y Silencio. Defensa de la Manada tiene alcance Corto. Bendición de la Naturaleza cura a aliados dentro del radio 1 al empezar el turno del Druida.
- Escudo Humano (L35) pasa a Protector nivel 11 y Golpe de Control (L26) a Pacificador nivel 15. Protección Personal (L31) permanece en Pacificador. Escudo Humano marca a un aliado durante 1 turno de la ficha marcada y Guardián Fiel usa esa marca. Los costes y la redirección quedan pendientes del rediseño defensivo.

**43. Nombres.** Se normalizó la pestaña Hechicero (antes Mago), Sacerdote, Guardián y Guardián Lupino en Excel y en los documentos pertinentes. La sincronización del catálogo está pendiente.

**44. Tiradas aplazadas.** Se retiraron las propuestas de clase basadas en fallos, repetición de tiradas, salvación y críticos. Las ramas incompletas conservan los demás elementos de diseño y su revisión sigue abierta en Notas. V2 aplica los efectos de alcance válido sin salvación.

## Repositorio en GitHub

**45. Rama de referencia.** Seguimiento §2 enlaza [VBC2](https://github.com/MAFernandezA/HexagonalUnity/tree/VBC2) mientras sea la rama de trabajo. GitHub conserva [master](https://github.com/MAFernandezA/HexagonalUnity/tree/master) como predeterminada, en `e695525`. Esa versión contiene el árbol antiguo de recursos y carece de `Docs`. VBC2 está ocho commits por delante.

La consulta de lectura a `origin`, corroborada el 21 de diciembre de 2026, confirmó que VBC2 apunta al [mismo commit](https://github.com/MAFernandezA/HexagonalUnity/commit/275c64f215b3e2246c205fb12b1b4128b899f2d1) que la copia local. El árbol de ese commit contiene los 12 archivos versionados de [Docs](https://github.com/MAFernandezA/HexagonalUnity/tree/VBC2/Docs), incluidos los ocho de V2. Esta comprobación acredita acceso de lectura.

## Diferencias registradas en Seguimiento

El criterio de prioridad consta en RF-48. Estas diferencias están registradas en Seguimiento §7 y en el TO-DO de migración del catálogo.

| Rama | Hoja Clases | Catálogo actual |
| --- | --- | --- |
| Centinela | Guerrero | Guardián |
| Tecnomante | Artificiero Arcano | Conjurador |
| Brujo | Conjurador | Artificiero Arcano |
| Artista del Miedo, Heraldo del Crepúsculo e Invocador de Esbirros | RDPS según la descripción | MDPS |
| Pacificador | MDPS | Tanque |
| Mártir | MDPS | Healer |

El árbol de Bandido está resuelto en el punto 11 y pendiente de migración al catálogo. **Heraldo del Crepúsculo ya pertenece a Druida del Bosque** en el catálogo. La diferencia pendiente es su rol y el enfoque de sus habilidades.

| Área | Qué se comprobó | Dónde documentarlo |
| --- | --- | --- |
| Inicio y mapas | [Build Settings](../../ProjectSettings/EditorBuildSettings.asset) habilita Menú y tres mapas. El [clásico](../../Assets/Scenes/SampleScene.unity) tiene 34 casillas. [MapBuilder](../../Assets/A_Code/MapBuilder.cs) genera 127 para Llanura y 123 para Paso. | SRS §7.1 y glosario. Al abrir un mapa sin partida preparada, [GameManager](../../Assets/A_Code/GameManager.cs) vuelve al menú. |
| Configuración | El prototipo admite de 1 a 5 fichas por lado. El objetivo limita a cinco los jugadores y permite enemigos según la capacidad de su zona. La depuración reparte 9, 8, 7, 5 y 3 sin repetir y ofrece resistencias 0, 3, 5, 7, 8 y 9. | Seguimiento §7. El límite simétrico es del prototipo. Los valores de 3, 5 y 7 aún dan reducción cero con la fórmula actual. |
| Controles | En depuración, clic izquierdo o derecho abre el árbol. En combate, mantener el botón derecho previsualiza el camino y cancela la habilidad seleccionada. Soltarlo sobre un destino válido confirma el movimiento. | Glosario, «Controles». |
| Datos de combate | El [catálogo](../../Assets/A_Code/Resources/ability_catalog.json) declara Habilidades v2. [AbilityCatalog](../../Assets/A_Code/Combat/AbilityCatalog.cs) lo lee y deduce reglas del texto. No carga el Excel al jugar. Hay 43 nodos de clase, 3 familias, 11 tipos y 17 estados en los recursos. | SRS §7.4 y Seguimiento §7. Separar la edición de la hoja de la actualización del catálogo y su resolución en Unity. |
| Clases vacías | Las clases raíz Hechicero y Bardo siguen siendo seleccionables aunque no tienen habilidades. Las ramas sin habilidades propias quedan bloqueadas. | Seguimiento §7 y glosario de depuración. |
| Estados | GDD §11 prohíbe caminar bajo Parálisis. El [estado](../../Assets/A_Code/Resources/Effects/Statuses/Paralisis.asset) y el lanzador restringen el alcance. El validador de movimiento omite el bloqueo. | Seguimiento §7. Conservar el bloqueo previsto por el GDD. |
| Guía y motor | [GuideBook](../../Assets/A_Code/Menu/GuideBook.cs) todavía enseña tres puntos, iniciativa con d6 y el intercambio solo hacia delante. El cálculo todavía usa d20, competencia, salvación y críticos. | Seguimiento §7 y SDS §8. El glosario ya describe las reglas objetivo. |
| Identidad de ramas | Mecánicas ya identifica diferencias entre Clases y las habilidades de Crepúsculo, Cazador de Tormentas, Aniquilador, Centinela y Pacificador. | [Notas](Notas_Planes_v2.md) enumera las cinco revisiones. El detalle de cada rediseño queda en Mecánicas. |
