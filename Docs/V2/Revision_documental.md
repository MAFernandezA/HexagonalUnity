# HexCombat · Revisión documental de V2

**Decisiones del 28 de diciembre de 2026.** Las trampas normales se arman al comenzar el siguiente turno del dueño. Maestro Trampero conserva el armado inmediato. Congelante se activa solo en su propia casilla. Esquivar se prepara en turno propio por 1 PA. Viales de veneno cuenta su propio Veneno para el golpe inicial y ese estado dura 3 turnos. Los conflictos restantes están en la [auditoría de definiciones](Notas_Planes_v2.md#auditoría-de-definiciones--28-de-diciembre-de-2026).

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

**3. Atributos y resistencias.** Los atributos RES y DEX quedan fuera de la mitigación de todos los tipos de daño. RES interviene en el cálculo inicial de la vida. Las modificaciones temporales de RES no recalculan la vida máxima ni la vida actual. Los cambios de RES o DEX por habilidades no modifican por sí mismos las resistencias de tipo.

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

**8. Acción rápida defensiva del Tanque.** Se elimina el intercambio de turnos. Cada Tanque recibe 1 PA exclusivo para reaccionar al inicio del bloque enemigo, aunque ya haya gastado su PA ordinario. Primero se calculan el daño y los estados enemigos. La vida final se confirma al cerrar las respuestas. Inmediatamente después, el Tanque puede gastar su PA defensivo si lo conserva y tiene una defensa que pueda revertir o compensar ese efecto. La ficha activa y el orden del bloque se mantienen.

| Tras resolverse un hechizo contra un aliado | Resultado |
| --- | --- |
| El aliado está en alcance, la defensa compensa el efecto y queda 1 PA defensivo | El Tanque puede usar la defensa y gastar ese PA. |
| Ya se gastó el PA defensivo, aunque sobre el ordinario | El Tanque no puede reaccionar. |
| El aliado está fuera del alcance de la defensa | No se permite la acción rápida ni se gasta PA. |
| La habilidad solo protege del próximo golpe | No puede modificar el golpe ya recibido. |

Si varios Tanques pueden intervenir, responden de uno en uno en su orden de turno. Tras cada respuesta se revisa qué efectos quedan pendientes, quién está en alcance y quién conserva su PA defensivo. Si el primero ya compensó todo el efecto, el siguiente conserva su PA.

**Criterio técnico vigente para 8c.** El Tanque puede reaccionar a una trampa también en el bloque aliado si conserva su PA defensivo y su defensa puede intervenir. Se calculan el daño y los estados enemigos, y se resuelven la evitación, la mitigación, las defensas y las sanaciones que correspondan. Al cerrar las respuestas se aplica el resultado conjunto a la vida de cada ficha y se confirman las derrotas y la victoria. El contragolpe usa la pérdida de vida calculada para el impacto antes de las compensaciones. El daño compensable de un impacto se limita a la vida disponible. Con 8 de vida, 12 de daño tras mitigar y 3 de compensación, la ficha termina con 3 de vida. El robo de vida usa la vida que el objetivo perdió al cerrar las defensas. En el mismo ejemplo, la base es 5 y el contragolpe conserva 8. El punto 23 regula la eliminación simultánea de ambos equipos.

**9. Trampas durante el recorrido.** Se comprueban las casillas en orden, tanto al caminar como al saltar dentro de la zona propia. Cruzar el radio activa la trampa aunque el destino quede fuera. El salto cuesta 1 PM y sigue la ruta válida más corta de la previsualización. Si hay varias de igual longitud, se comprueba exactamente la que se mostró. Primero la ficha entra en la casilla. Si activa una trampa, se completa la resolución del impacto y sus respuestas antes del siguiente paso. Continúa por la ruta si sobrevive y el resultado le permite moverse. Un efecto que lo impida, como el Aturdimiento de Congelante, termina el recorrido.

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

**12. Alcance y objetivos en Clases.** Para estas dos discrepancias prevalecen las descripciones de las filas de Artista del Miedo (alcance largo) y Guerrero Divino (objetivo múltiple). Se identifican por nombre en Clases.

**13. Punición.** Sacerdote S6 define daño Divino de alcance largo. La base es `INT × 1` y de cerca se suma `INT × 0.5` antes de aplicar la resistencia al golpe. Con INT 10, el daño previo a mitigar es 15 de cerca y 10 de lejos. En zona propia se aplica 15 si ambas fichas están dentro.

**14. Bardo.** Recibe su primera especialización con el kit inicial y escoge las otras dos en niveles 6 y 11. Conserva el máximo de 15 habilidades y su rol de apoyo.

**Estado del prototipo.** El [catálogo](../../Assets/A_Code/Resources/ability_catalog.json) aún invierte Embaucador y Asesino, asigna a Artista del Miedo el rol MDPS y deja Punición sin tipo y con alcance 1. Para el Bardo registra tres elecciones, pero el selector recorre una sola rama. Las [tareas de migración](Notas_Planes_v2.md#to-do--migración-del-catálogo-de-unity) separan los cambios del Excel de los que requiere Unity.

## Duración, trampas y vida · Decisiones confirmadas

**15. Duración de los estados.** Los periódicos se aplican al inicio del turno del afectado. Los estados de duración numérica pierden una unidad al terminar ese turno, incluso cuando se pierde. Aturdimiento de duración 1 impide actuar durante todo ese turno.

**15a. Vencimiento.** La decisión inicial de vencimiento según el lanzador se revisó el 22 de diciembre. Los efectos antes descritos como «hasta tu siguiente turno» duran 1 turno de la ficha afectada. Se conservan las interrupciones anticipadas expresamente definidas.

**16. Ronda.** Una ronda comprende los bloques de ambos equipos. Los límites de uso por ronda se reinician al empezar la siguiente. Se unificó el término en Fijar y las propuestas de Engatusar.

**17. Muro Viviente.** La primera vez de cada ronda que un enemigo entra en el área de control, el Centinela gana 3 puntos de Resistencia Mágica durante 1 turno propio.

**18. Trampas de área.** Solo un enemigo puede activarlas. El daño y los estados afectan exclusivamente a enemigos del equipo vigente de la trampa que estén dentro del radio. Se actualizaron Trampa Implosiva, Arcana y Explosiva en Bandido D21, D23 y D25. Las trampas individuales afectan al enemigo que las activa. Mecanismo Sensible (A19) cambia a 2 el radio de activación y efecto de las trampas de área. Congelante conserva su casilla única. El daño base de todas las trampas aumenta un 25 %, incluida Congelante. Una base de 80 pasa a 100.

**19. Vida enemiga.** La fórmula definitiva y el reparto quedan aplazados. En depuración, el cálculo provisional usa el mayor nivel del equipo 1 con mínimo 5, el número de jugadores, el dado promedio 6 y la mayor RES del equipo 2. Así funciona el código de [DebugMatchSetup](../../Assets/A_Code/Menu/DebugMatchSetup.cs) y [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs).

Con dos jugadores de niveles 5 y 10, tres enemigos y RES enemiga máxima 8, la bolsa provisional es `10 × 2 × (6 + 8) = 280`. SplitEnemyHealth da 93 a cada enemigo y descarta el punto sobrante. SetMaxHealth garantiza un mínimo de 1 al asignar vida. El diseño futuro resolverá también el reparto del residuo. [CombatMath](../../Assets/A_Code/Combat/CombatMath.cs).

**Estado del prototipo.** TickDots disminuye la duración antes de comprobar Aturdimiento. ExpireSourceTurns se llama desde OnPieceTurnStarted, que puede omitirse. AbilityCatalog.Prepare aún reconoce «una vez por ciclo». ResolveTrap aplica efectos de área a ambos equipos. Estas diferencias requieren las adaptaciones enumeradas en [Notas](Notas_Planes_v2.md).

## Alcance, derrota y victoria · Decisiones confirmadas

**20. Cercanía en zona propia.** Cualquier ficha situada con el lanzador en su zona propia cuenta como cercana, sea aliada o enemiga.

**21. Distancia y alcance.** Cerca significa una casilla y Lejos dos. Las habilidades de rango Lejos también admiten Cerca salvo indicación expresa. Las distancias mayores se indican por número de casillas o términos definidos, como Muy lejos o Extremadamente lejos.

**21a y 21b.** Punición conserva alcance largo porque admite Cerca. Si la potencia depende de la distancia, en zona propia se aplica el efecto más fuerte, usualmente el de Cerca. Con INT 10, Punición obtiene 15 allí aunque las fichas estén separadas por dos casillas o más.

**22. Ficha derrotada y resurrección.** La derrota confirmada deja una marca gris y libera la casilla. Resucitar exige que la casilla original esté libre. Levantamiento (L24) restaura el 25 % de la vida máxima del aliado, con mínimo de 1.

**23. Eliminación simultánea.** Si ambos equipos pierden sus últimas fichas en la misma acción, se suma el daño tras mitigación por equipo receptor y pierde el equipo con la suma mayor, incluso si supera la vida restante. Si los daños son iguales, pierde el atacante.

Ejemplo de 23a. Con daños finales de 18 al atacante y 22 al defensor, pierde el defensor. Si ambos reciben 18, pierde el atacante. El cálculo del contragolpe conserva la vida perdida registrada en 8c.

**24. Invocaciones.** Son fichas adicionales a los cinco jugadores iniciales, con capacidades reducidas, que ocupan casilla y actúan después del invocador, salvo H21 que descarga antes del turno individual del Tecnomante. Si el invocador queda derrotado, desaparecen sus invocaciones y se rompe el efecto sobre enemigos embelesados. Se revisó Engatusar (A33).

**24a.** Una ficha embelesada cuenta para la victoria del equipo del controlador mientras dure el efecto. Al cerrar la acción se resuelve la retirada de invocaciones y la ruptura del embelesamiento si cae el controlador, antes de contar las fichas vivas de cada equipo.

Véanse las [ventanas de reacción](Diagramas/uml-reacciones.png) y la [decisión de victoria](Diagramas/uml-victoria.png) para seguir el orden de las decisiones 8 y 22–24.

**25. Depuración.** Las opciones de equipo inicial y local se reservan para depuración. En partidas normales ambos corresponden al equipo 1.

**Estado del prototipo.** InAbilityRange acepta distancias menores o iguales al alcance. SetDefeated libera la casilla y Revive comprueba la ocupación, pero Levantamiento no llama a Revive. CheckWinner favorece al equipo 1 cuando ambos equipos quedan vacíos. Las capacidades de invocación y embelesamiento requieren implementación. [MoveValidator](../../Assets/A_Code/Combat/MoveValidator.cs), [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs), [AbilityCaster](../../Assets/A_Code/Combat/AbilityCaster.cs).

## Efectos, reacciones y trampas · Decisiones confirmadas

**26. Duración de periódicos.** Cada duración vacía queda pendiente de diseño individual. La aplicación al inicio del turno afectado sigue el punto 15. Los efectos por evento conservan su activación propia. Arañar (D1) y Rasguñar (D2) aplican dos turnos de Sangrado cada uno. Tormenta Eléctrica (D31) aplica tres turnos de daño Divino periódico.

**27. Enfriamiento.** Un enfriamiento de 1 turno exige pasar el siguiente turno propio completo sin usar la habilidad. Si se usa en T1, queda bloqueada en T2 y vuelve a estar disponible en T3. Las habilidades con otra unidad la indican expresamente.

**27a. Columna Rep.** En la hoja Clases se usa para identificar combinaciones repetidas de HRETO (Habilidades, Rango, Efecto, Tiempo y Objetivo, definidos en Estructura). Los valores dependen de la primera coincidencia relativa. Los grupos actuales muestran 5 y 28. Los enfriamientos de combate se escriben en las fichas de habilidad.

**28. Renovación de estados.** Los controles se renuevan por nombre de estado, aunque procedan de habilidades distintas. Los periódicos de habilidades diferentes se mantienen separados.

**29. Provocado.** Cada paso del recorrido de la ficha provocada debe reducir la distancia al provocador. Si no hay un paso válido que la reduzca, no puede caminar. Si usa el PA de forma ofensiva, debe golpear al provocador e incluirlo dentro del área si usa una habilidad de área.

**30. Amago.** La regla vigente se recoge en «Amago (A4), ficha revisada».

**30a–30e.** Amago bloquea las dos rondas completas posteriores a su uso. Si se utiliza en la ronda 3, vuelve en la ronda 6. Puntos Débiles añade un 20 % del daño base por cada estado negativo activo antes del golpe, incluidos periódicos. Rematar suma su bono propio, Apuñalar 3 duplica el porcentaje y Degollar lo triplica y añade su +50 % bajo el 25 % de vida. Trampa Explosiva aplica el porcentaje duplicado a su base guardada por víctima y después aplica el bono positivo duplicado de Fijar o su penalización ordinaria. La defensa rápida del Tanque sigue el punto 8. Los campos de atributo y bono de Amago quedan vacíos.

**31. Colocación y armado de trampas.** Se permite colocar una trampa en una casilla libre al alcance o en la casilla de su dueño. Solo puede haber una trampa por casilla. Se arma al comenzar el siguiente turno del dueño. Maestro Trampero arma inmediatamente. Si el dueño cae, se conservan las trampas armadas y se retiran las pendientes de armado. Durante Engatusar, las trampas del dueño pasan a su equipo temporal y regresan con él al terminar el efecto. El equipo vigente determina la visibilidad, quién puede activarlas y a quién afectan. El daño base de la trampa se fija al colocarla y se conserva aunque caiga su dueño. Si no hay una casilla válida disponible, la habilidad está indisponible.

**32. Visibilidad.** Tanto contra IA como en juego local, cada equipo ve únicamente sus propias trampas con toda su información (propiedades del efecto, radio, ubicación, autor y estado de armado). Cuando una trampa rival se activa, se revela al equipo afectado junto con sus efectos.

**Estado del prototipo.** TickCooldowns descuenta al inicio del turno, ApplyTags incluye el nombre de la habilidad en la clave del estado, y TargetReason solo limita algunos objetivos de Provocado. PlaceTrap omite la ocupación por fichas, no tiene estado de armado y TrapVisibleTo permite ver todas las trampas contra IA. Actualizar también el catálogo y la selección de Amago. [Combatant](../../Assets/A_Code/Combat/Combatant.cs), [AbilityCaster](../../Assets/A_Code/Combat/AbilityCaster.cs) y [CombatSession](../../Assets/A_Code/Combat/CombatSession.cs).

## Costes, escalas y preparación · Decisiones confirmadas

**33. Coste de acción.** Las referencias antiguas al uso de PM para otras acciones pasan a PA. En Bandido D9, D16 y D30 y Druida D11, D29 y D30 se indica «sin coste de PA». Sigilo, Enzarzar, Tacto Espinoso y Amago conservan las mecánicas reales de PM. Los costes de cada ficha quedan sujetos a revisión individual.

**34. Bonos secundarios.** Se retiran del Excel los campos genéricos de atributo y bono secundario, incluidos sus valores y cabeceras. Se conservan el atributo, el bono principal y las reglas expresas de cada habilidad. Punición mantiene su bonificación de cercanía aprobada en el punto 13. La migración del 23 de diciembre retiró los campos `modifier` y `modifierText` del catálogo y del modelo activo.

**35. Apuñalar y Hendir.** Escalan con DEX. Se actualizan las dos habilidades y sus reemplazos en las distintas ramas de Bandido. Tirria conserva su propia regla de cambio de atributo.

**36. Rayo Dirigido.** Se asigna alcance largo, que admite Cerca conforme a la decisión 21.

**37. Estados de preparación.** Rezo aumenta un 50 % la sanación base y se consume al ejecutar la siguiente sanación. Combo se consume al ejecutar el siguiente Golpear y Contraataque al ejecutar el siguiente ataque. Pacificador puede preparar Contraataque si recibió daño directo desde su turno propio anterior. Las preparaciones activas cuestan 0 PA y tienen 2 turnos propios completos de enfriamiento. La duración se expresa como Por evento. La preparación por sí misma no inflige daño ni cura. Lanzar (A12) aplica la misma regla y cambia a Largo el alcance de la siguiente habilidad propia de alcance Corto que se ejecute.

**38. Compra de información.** Gasta 1 PA y queda bloqueada durante una ronda completa posterior al uso. Si se usa en la ronda 3, vuelve en la 5. Selecciona un enemigo que recibe daño aumentado de todos los personajes durante 1 turno de la ficha afectada. Cada golpe de cualquier atacante se multiplica por 1,20 antes de mitigar. Un golpe de 80 pasa a 96.

**Fijar (A6) y Enfoque (A21).** Fijar mantiene una marca indefinida por Bandido. Una marca nueva reemplaza a la anterior. Antes de mitigar, Fijar suma INT × 0,5 puntos contra su objetivo marcado y resta esa cantidad contra los demás. Enfoque elimina la penalización y sustituye el aumento por 1 punto de daño por cada punto de INT, antes de mitigar.

**Amago (A4), ficha revisada.** Por 0 PA, eliges 1 PM o 1 PA entre acciones de cualquier turno, incluso sin reacción abierta. Tiene 2 rondas completas de enfriamiento. El PM nuevo permite caminar tras gastar PA y los PM anteriores siguen bloqueados. Lanzamiento preparado se consume al moverse si se eligió PM, o al gastar el PA concedido al lanzar una habilidad. El recurso se gasta de inmediato, incluso en turno ajeno. Permite moverse una casilla o lanzar una habilidad de 1 PA. Si se pasa, se pierde el recurso y empieza igualmente el enfriamiento. Las preparaciones de Amago y Lanzar pueden coexistir. Saltar turno termina el turno propio aun si quedan PM o PA. En turno ajeno, solo cierra Amago y conserva el turno activo. Si no hay una acción válida con el recurso elegido, se pasa automáticamente.

## Definiciones finales de habilidades · Decisiones confirmadas

[Habilidades v3](Habilidades_v3.xlsx) contiene 175 fichas, 35 por clase de Bandido, Druida, Luchador, Sacerdote y Hechicero. Las fichas H1–H35 incluyen sus efectos por ID. Cualquier propuesta nueva puede anotarse en [Temporal diseño habilidades](Temporal_diseno_habilidades.md) hasta que se incorpore al Excel. Las decisiones aprobadas para H24, H25, H28, H33–H35 y D4 están en [Notas y planes](Notas_Planes_v2.md#revisión-de-diseño-antes-del-código).

**39. Luz Cegadora.** Solo aplica Aturdimiento durante 2 turnos de la ficha afectada. Se retiró la escala de daño de la ficha, pues el efecto es de control.

**40. Golpe de gracia.** El nombre elegido para la habilidad de Luchador antes llamada Ejecución distingue el ataque del estado Ejecución, que deja la vida en cero. Golpe de gracia aumenta un 50 % el daño base del golpe si el objetivo tiene menos del 20 % de su vida máxima antes del impacto. Remate aplica el mismo aumento bajo el 40 % de vida.

**41. Viales de veneno (A30).** Alcanza hasta cinco enemigos. El golpe químico equivale al 200 % de INT y aumenta un 5 % por cada efecto de estado activo en el objetivo. Se calcula por separado para cada enemigo. El 5 % no fija la potencia periódica del Veneno. Se cuentan todos los estados activos, incluido el Veneno aplicado por el propio vial. El Veneno dura tres turnos de la ficha afectada. La habilidad lanza un proyectil a cada uno de hasta cinco enemigos distintos elegidos al azar en radio hexagonal 2 desde el lanzador. Cada pulso inflige INT × 2 al inicio del turno de la ficha afectada. El tipo Veneno se mitiga conforme al punto 2.

**42. Identificadores y campos de diseño.** El Excel conserva IDs estables A1–A35, D1–D35, L1–L35, S1–S35 y H1–H35. Los de Bardo usarán B. Un cambio de nombre, nivel o rama conserva el ID.

**Formato vigente de las fichas.** Las seis clases y la plantilla `Estructura` siguen el orden de `Bandido`. `Atributo` (F) × `Bono` (H) determina la cantidad indicada por `Efecto` (G) y la descripción. `Bono del efecto (%)` (I) modifica el daño solo bajo la condición descrita. En Tirria (A31), el 75 % de 100 DEX aporta 75 INT adicionales. El 20 % aumenta el daño únicamente contra el último enemigo que infligió daño directo al usuario. No se convierte en INT. En Brindis desleal (A29), INT del Bandido × 20 % determina los puntos que se añaden al daño de sus golpes y se restan a los del enemigo durante 1 turno de cada ficha. Ambos cambios se aplican antes de mitigar.

La tabla siguiente y la ampliación del 22 de diciembre documentan versiones anteriores. En la ficha actual, `Reemplaza (ID)` está en V, `Coste PA` en M y `Estado aplicado` en P. `Usos` y `Restricción` ya no son columnas independientes.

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
- La descripción indica si hay daño instantáneo. Duración usa un solo valor y 0 significa que nada persiste. Un entero positivo expresa turnos de persistencia de la ficha afectada. Solo se repiten los efectos que lo indican. Por evento e Indefinida representan consumo y persistencia, respectivamente. Las interrupciones expresas permanecen.
- Los dos Rasgar (D9 y D15) infligen daño instantáneo y aplican Sangrado durante 3 turnos. Los componentes instantáneos y periódicos usan el bono escrito en la ficha. Lacerante es el tipo físico de daño. Sangrado es el estado periódico de tipo Lacerante y solo se aplica expresamente.
- Las preparaciones A12, D8, D13, D23, L6, L7, L18, L32 y S5 cuestan 0 PA, tienen enfriamiento 2 turnos y duración Por evento. Contundencia es una preparación activa de tipo Físico. El siguiente Golpear aplica Aturdimiento durante 1 turno de la ficha golpeada.
- Las áreas circulares usan distancia hexagonal real desde su centro. El alcance corresponde a selección directa y queda NA para otras habilidades. Pericia (A26) amplía esa selección a Largo y fija radio 1 para las áreas centradas en el objetivo. Brindis desleal (A29) conserva alcance Corto. Viales de veneno conserva el área de su ficha, con radio 2 alrededor del lanzador. Pericia (A26) aumenta un 20 % el daño base a Cerca y lo reduce un 20 % a Lejos. El porcentaje se fija una sola vez al usar la habilidad, según la distancia del lanzador al objetivo principal o, si no lo hay, al centro del área. Todas las víctimas reciben el mismo ajuste. En zona propia se aplica el ajuste más fuerte cuando el objetivo principal cuenta como cercano. Viales de veneno está centrado en el lanzador, a distancia 0, y conserva su daño base. Las trampas de área usan el mismo radio para activación y efecto. Trampa Congelante afecta solo al activador.
- Penitencia aplica daño Psicológico instantáneo y Silencio durante 2 turnos de la ficha afectada. Defensa de la Manada tiene alcance Corto. Bendición de la Naturaleza aumenta la sanación de las habilidades del Druida y cura a aliados en radio 1 al empezar su turno. Círculo de Sanación prepara el siguiente Toque de Vida con radio 1 y su versión 2 lo prepara con radio 2. Ambas áreas se centran en el aliado elegido y consumen la preparación al ejecutar Toque de Vida. D23 reemplaza a D8. Druida del Bosque actúa como Sanador desde los niveles 6–10. Tranquilizar aplica 1 turno base de Silencio más 1 turno por cada Perjuicio activo en el objetivo. Cuenta todos los estados negativos activos antes de la aplicación, incluidos los periódicos.
- Escudo Humano (L35) pasa a Protector nivel 11 y Golpe de Control (L26) a Pacificador nivel 15. Protección Personal (L31) permanece en Pacificador. Por 1 PA ordinario en tu turno, marcas a un aliado Cercano durante 1 turno de la ficha marcada. La marca reduce automáticamente el 50 % del daño compensable del primer golpe contra ese aliado y se consume. La reducción no transfiere daño. Pacificador es MDPS de objetivo único y daño periódico. Escudo Humano marca a un aliado durante 1 turno de la ficha marcada y Guardián Fiel usa esa marca. Escudo Humano marca por 1 PA ordinario. La redirección cuesta 1 PA defensivo y consume la marca. Compensa la mitad del daño compensable y envía esa cantidad al Protector como un impacto nuevo del tipo original, mitigado por su resistencia. Golpe Devastador (L16) y Golpe de Taser (L34) infligen daño Físico instantáneo y aturden durante 1 turno de la ficha afectada. Golpe de Control (L26) inflige daño Físico instantáneo y reduce 1 PM durante 1 turno de la ficha afectada.

**43. Nombres.** Se normalizó la pestaña Hechicero (antes Mago), Sacerdote, Guardián y Guardián Lupino en Excel y en los documentos pertinentes. La sincronización del catálogo está pendiente.

**44. Tiradas aplazadas.** Se retiraron las propuestas de clase basadas en fallos, repetición de tiradas, salvación y críticos. Las ramas incompletas conservan los demás elementos de diseño y su revisión sigue abierta en Notas. V2 aplica los efectos de alcance válido sin salvación.

### Tecnomante y Archimago

La torre del Tecnomante (H21) descarga justo antes del turno individual de su dueño, a partir del turno posterior al despliegue. La resolución de sus impactos termina antes de que el Tecnomante actúe. Artificiero y sus descendientes conservan el perfil cuerpo a cuerpo. Arcanista sigue siendo de objetivo único y Tecnomante de área, con despliegue y órdenes de torre a alcance Largo.

Convergencia (H30) ocupa el nivel 13 y Compresión temporal (H28) ocupa el nivel 15. Ambas conservan sus IDs y efectos vinculados.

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
