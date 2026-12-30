# Notas y planes · V3

### Trazabilidad · 30 de diciembre de 2026

El [SRS §10](SRS_v3.docx) y la [matriz V3](Matriz_trazabilidad_v3.xlsx) vinculan los 60 requisitos con sus casos de aceptación. Consulta el [procedimiento de actualización](README.md) y la hoja Brechas antes de integrar cambios. Las 58 pruebas del prototipo pasaron en aislamiento. Queda pendiente Play Mode. La primera tarea de integración es BR-01, migrar el exportador antes de cambiar la ruta del Excel. El registro que sigue conserva el contexto histórico de V2.

Ideas a futuro de HexCombat. El detalle puede cambiar. Las reglas vigentes están en el GDD v2. El estado del proyecto está en el Seguimiento de cambios v2.

Versión 2, 20 de diciembre de 2026.

Los [diagramas de V2](Diagramas/README.md) distinguen la arquitectura del prototipo, las reglas vigentes y las decisiones de diseño pendientes. Para seguir una partida, empieza por la [navegación](Diagramas/uml-navegacion.png) y el [ciclo de una ronda](Diagramas/uml-ronda.png).

Consulta la [auditoría de definiciones](#auditoría-de-definiciones--28-de-diciembre-de-2026) para las decisiones de ficha y las correcciones pendientes.

## Ronda y defensa del Tanque

En partida normal, cada ronda empieza con el Turno de Equipo aliado. Las fichas actúan de una en una. El último Turno Individual aliado da paso al Turno de Equipo enemigo. Al finalizar el último Turno Individual enemigo, se completa la ronda y empieza la siguiente con el equipo aliado. En el ejemplo del diagrama, los aliados actúan del 1 al 4 y los enemigos del 5 al 7. El paso 8 inicia la ronda siguiente. La selección del equipo inicial es exclusiva de depuración.

Durante su turno, el atacante A elige a H y se calcula el impacto inicial. Si T conserva 1 PA defensivo y tiene una defensa válida en alcance, puede gastarlo para intervenir en esa misma acción. La ficha de la habilidad decide si compensa parte del daño de H, redirige una porción o el impacto completo a T, o combina efectos. La porción redirigida a T se mitiga con sus resistencias según el tipo que indique la ficha. La vida y los estados se confirman al cerrar la acción. La intervención conserva el Turno Individual de A y el Turno de Equipo activo. La redirección completa es un ejemplo. Cada habilidad define su porción y su tipo de daño.

Reglas en [GDD §5](GDD_v2.docx) y [SRS §7.3, RF-20–22](SRS_v3.docx). El [diagrama UML de secuencia](Diagramas/uml-ronda-defensa.png) amplía la resolución del turno enemigo con un fragmento `ref` y permite sumar condiciones como ramas `alt`. Se edita en la pestaña «Ronda y defensa del Tanque» del [archivo de diagramas](Diagramas/HexCombat_V2.drawio).

## Bono y Bono del efecto

En [Habilidades v3](Habilidades_v3.xlsx), **Atributo (F)** indica qué valor se lee y **Bono (H)** establece la escala. **Efecto (G)** y **Descripción (D)** indican qué se calcula. **Bono del efecto (%) (I)** se aplica a la magnitud indicada por la habilidad, como daño, sanación o protección. H e I se calculan por separado.

Edita los valores de origen para actualizar la descripción. Una escala se muestra como `INT × 10 %`, una cantidad fija como `2 PM` y un cambio relativo como `15 % más de daño`. Sed de Sangre (D17) suma puntos porcentuales al robo de vida. Con un 25 % inicial y un 10 % en I, el resultado es 35 %. Las escalas secundarias se consultan por ID en `Efectos de habilidades`. Los umbrales y límites adicionales están en `Estructura`, desde la fila 77.

- **Tirria (A31).** `DEX × 75 %` concede INT adicional. Con 100 DEX se ganan 75 INT, que se suman a la INT previa. Las habilidades pasan a escalar con INT. Solo contra el último enemigo que causó daño directo, el daño se multiplica por `1,20`. Un golpe de 100 pasa a 120 contra él y sigue en 100 contra otro enemigo.
- **Viales de veneno (A30).** El golpe químico se calcula por objetivo: `INT × 2 × (1 + 0,05 × n)`, donde `n` es el número de efectos de estado activos en ese objetivo. Cuenta también el Veneno que aplica el propio vial. Con 100 INT, un enemigo sin estados previos recibe 210 antes de mitigar. Se eligen al azar hasta cinco enemigos distintos dentro de radio 2 del lanzador. Cada pulso de Veneno inflige INT × 2 durante tres turnos de la ficha afectada.

### Pendientes de integración

- [x] Sincronizar los porcentajes de A30.03 y A31.01 en la ficha, Efectos de habilidades y Modificaciones. A31.04 conserva `0,75 × DEX`. La migración debe aplicar cada porcentaje una sola vez.
- [x] A30 cuenta todos los estados activos, incluido el Veneno del propio vial. Su Veneno dura 3 turnos. La selección y la potencia periódica quedaron resueltas en B8.
- [ ] Al adaptar `Tools/import_abilities.py`, leer los campos por encabezado. El exportador anterior exige `Usos` y `Restricción` y rechaza el libro actual. El catálogo de Unity no se ha regenerado con este cambio documental.

## Revisión de fichas y trampas · 27 de diciembre de 2026

- [x] Diseño de trampas. Se arman por defecto al comienzo del siguiente turno del dueño. Maestro Trampero conserva el armado inmediato. Duración mide solo la persistencia tras la activación. El daño instantáneo se declara en la descripción.
- [x] Retirar Usos y Restricción de las hojas de clase y de Estructura. Las descripciones de las fichas se conservan. El usuario incorporará a mano los límites y condiciones que sean excepcionales.
- [x] Añadir Bono del efecto (%) a las fichas. El orden de columnas y los ejemplos vigentes de A30 y A31 se describen en [Bono y Bono del efecto](#bono-y-bono-del-efecto).
- [x] Registrar el nuevo diseño de Esquivar (A3) y Amago (A4) y sincronizar sus filas de efectos. Esquivar consume su protección en el evento de la ficha y a partir de entonces comienza el enfriamiento. Amago concede 1 PM o 1 PA a elección.
- [ ] Migrar a Unity el nuevo armado, la elección de recurso de Amago y el inicio diferido del enfriamiento de Esquivar. Usar el inicio del siguiente turno del dueño y radio 0 para Congelante. Revisar Puntos Débiles, Trampa Explosiva y los demás efectos dependientes.
- [ ] Adaptar el importador a la nueva estructura cuando se integren estas reglas. Revisar los límites y las restricciones excepcionales antes de publicar un nuevo catálogo. El catálogo actual y las comprobaciones de combate corresponden al diseño anterior a esta revisión.

## Combate

- Mantener el combate por bloques de equipo y la ventaja de preparación de los jugadores.
- Dejar las tiradas de dados para un avance posterior. Cuando vuelvan, se pueden reactivar salvación, críticos, competencia, Bendición e Inspiración.
- Separar PM y PA en el motor. El HUD ya los muestra por separado. Gastar el PA cierra el movimiento de ese turno aunque queden PM. Una habilidad sin coste de PA no cierra el movimiento por sí sola. La excepción de Amago que aún usa el prototipo se revisará al migrar su ficha nueva.
- Dar área de control a todos los Tanques y solo a los MDPS cuya ficha lo indique. Impedir el salto de zona propia a destinos bajo control enemigo. Para llegar a ellos hace falta una ruta válida a pie.
- Comprobar las trampas en cada casilla recorrida, también durante el salto de 1 PM. Un enemigo que atraviesa el radio las activa aunque termine fuera. Para el salto, usar la misma ruta válida más corta que se mostró al jugador, incluso si hay otra igual de corta.
- Aplicar los periódicos al inicio del turno afectado salvo activación explícita y descontar la duración al final, aunque se pierda el turno. Los antiguos vencimientos relativos al lanzador pasan a 1 turno de la ficha afectada. Mantener interrupciones expresas y consumos por evento. Reiniciar los usos por ronda al comienzo de cada ronda.
- [x] Las fichas y sus componentes ordenados indican duración, persistencia o activación según corresponda.
- [x] Renovar controles por nombre de estado, conservar periódicos de habilidades distintas y bloquear turnos completos en los enfriamientos.
- [x] Validar Provocado en movimiento y uso ofensivo de PA. Cada paso válido debe reducir la distancia al provocador. El ataque debe golpearlo o incluirlo en su área.
- [x] Implementación anterior de Amago sin PA, después del lanzamiento rival y antes del daño, cuando la ficha vaya a recibir daño en su turno. Conceder 1 PM utilizable aunque se haya cerrado el movimiento por gastar PA. Bloquear dos rondas completas posteriores.
- [x] Conciliar los bonos de Puntos Débiles. Aplicar el 20 % por estado negativo activo y los multiplicadores de las fichas correspondientes.
- [ ] Revisar individualmente las habilidades que mencionaban PM como coste de acción. Definir el coste de PA, activación y efectos de desplazamiento por separado.
- [x] Retirar los modificadores secundarios genéricos del catálogo y los campos utilizados para ellos (`modifier`, `modifierText`) al reestructurar el cálculo. Conservar las reglas explícitas de cada habilidad, como Punición, al definir sus efectos. Revisar magnitudes durante el balance.
- [x] Migrar Apuñalar, Hendir y sus reemplazos a DEX. Corregir el alcance de Rayo Dirigido y cargar las condiciones de las nueve preparaciones por ID.
- [ ] Migrar Frenesí (D13) y Contraataque (L32) con los efectos aprobados. Migrar y comprobar A12, D8, D23, L7 y S5 según sus fichas ya definidas. Combo L6 y Ataque en Cadena L18 ya usan el sistema común.
- [ ] Implementar Compra de información por 1 PA, con una ronda completa de enfriamiento. Aplicar un aumento del 20 % al daño del golpe de cada atacante antes de mitigar, durante 1 turno de la ficha afectada.
- [x] Validar la colocación de trampas en una casilla libre o la del dueño, una por casilla. Impedir que se use la habilidad si falta destino válido. En el prototipo, el armado ocurre al finalizar el bloque de su equipo. El diseño vigente fija el inicio del siguiente turno del dueño, con armado inmediato para Maestro Trampero.
- [x] Ocultar las trampas rivales y sus datos de colocación en IA y en juego local. Mostrar los datos completos de las propias y revelar la trampa y sus efectos al equipo afectado al activarse.
- [ ] Diseñar la fórmula definitiva y el reparto de vida enemiga. Mantener provisionalmente el cálculo de depuración que figura en SRS §8.
- [x] Actualizar el cálculo de daño y la guía de Unity según el GDD §11. Retirar la mitigación por RES y DEX. Aplicar una sola resistencia de tipo por golpe, comparando la general y la particular en los derivados y manteniendo la regla propia de Químico y Veneno.
- Completar habilidades que hoy no cumplen la hoja Clases.
- Dejar la arquitectura lista para objetivos de victoria distintos de eliminar a todo el equipo enemigo.
- [x] Validar Cerca (1) y Lejos (2). Una habilidad de alcance Lejos también admite Cerca salvo indicación expresa. Cualquier ficha situada con el lanzador en su zona propia cuenta como cercana. Si existen efectos de distinta potencia por distancia, aplicar el más fuerte en esa zona. Definir los alcances mayores cuando se introduzcan.
- [x] Implementar el mecanismo común de resurrección y la liberación de casilla al confirmar derrota.
- [ ] Migrar Levantamiento con el 25 % de vida máxima, mínimo 1, y comprobar la casilla original libre y ocupada.
- [x] Registrar el daño tras mitigación antes de limitar la pérdida de vida. Al eliminar simultáneamente las últimas fichas de ambos equipos, pierde el receptor del daño mayor. Si ambos reciben el mismo daño, pierde el atacante. Conservar el registro de vida perdida para calcular contragolpes.
- [x] Implementar invocaciones como fichas adicionales de capacidades reducidas. En el prototipo actúan después del invocador. En diseño H21 descarga antes del turno individual del Tecnomante. Si cae el invocador, retirar sus invocaciones y romper el embelesamiento de enemigos antes de comprobar victoria. Mientras dure el embelesamiento, contar la ficha para el equipo del controlador.
- [x] Conservar la selección del equipo inicial y local exclusiva de depuración. En partida normal ambos son equipo 1.
- El número de fichas enemigas puede crecer hasta lo que permita el tablero. El balance se hace con números.
- Más adelante, comportamientos de enemigo más variados que acercarse y usar una habilidad.

## TO-DO · Acción rápida defensiva del Tanque

![Secuencia UML del prototipo: ventana anterior de Amago, registro del impacto y revisión de las defensas por orden de turno.](Diagramas/uml-reacciones.png)

En las pruebas, distingue [daño tras mitigación, vida perdida y compensación pendiente](Diagramas/uml-impactos.png). El [desempate de victoria](Diagramas/uml-victoria.png) usa el primero. El contragolpe usa la pérdida calculada antes de compensar, limitada por la vida disponible. El robo de vida usa la pérdida efectiva al cerrar las defensas.

- [x] Definidas las defensas de Luchador y Druida por ID en el Excel. Verificar las compensaciones e impactos transferidos en Unity.
- [x] Las fichas especifican coste, objetivo, alcance, activación y compensación o redirección.
- [x] Sustituir el intercambio de turnos en Unity. Al comenzar el bloque enemigo, asignar a cada Tanque 1 PA exclusivo para reaccionar, independiente de su PA ordinario.
- [x] Aplicar primero los efectos enemigos. Inmediatamente después, el Tanque podrá gastar su PA defensivo solo si aún lo tiene y dispone de una defensa que pueda revertir o compensar el efecto sobre un objetivo válido en alcance. Conservar el orden del bloque.
- [x] Registrar en `AbilityCaster` el resultado de cada impacto. Guardar la vida anterior y posterior y los estados aplicados. Calcular el contragolpe sobre la vida que se perdió. Llevar las compensaciones por separado para evitar recalcular el ataque o compensarlo dos veces.
- [x] Coordinar en `CombatSession` las respuestas de los Tanques, de uno en uno en su orden de turno. Volver a comprobar las condiciones tras cada respuesta. Aplazar la marca de derrota de `ChangeHealth` hasta el cierre de la acción. Confirmar las fichas que siguen a 0 y comprobar la victoria una vez.
- [x] Actualizar el catálogo, la guía y el HUD. Retirar «Tanque toma el turno», distinguir el PA defensivo del ordinario y mostrar las defensas válidas en Reacciones.
- [ ] Probar un hechizo que ya dañó a un aliado en alcance. El Tanque debe poder responder aunque haya gastado el PA ordinario. Repetir sin PA defensivo, con el aliado fuera de alcance y con un efecto incompatible. En esos tres casos debe rechazarse la respuesta.
- [ ] Probar dos defensas sucesivas sobre el mismo golpe. Si la primera compensa todo, la segunda conserva su PA. Probar también un golpe que deje a la última ficha a 0. Si recupera vida durante la respuesta, la partida continúa sin activar una resurrección.

## Clases

- Revisar las habilidades de Heraldo del Crepúsculo, Cazador de Tormentas, Aniquilador, Centinela y Pacificador según la hoja Clases. [Mecánicas](Mecanicas_Clases_v2.docx) detalla los cambios propuestos.
- [x] Rediseñar Muro Viviente (L25). Al entrar el primer enemigo de la ronda en control, concede 3 puntos de Resistencia Mágica durante 1 turno propio.
- [x] Incorporar al Excel las 35 fichas de Sacerdote y las 35 de Hechicero. Las últimas decisiones se enumeran en la revisión de diseño al final de la auditoría.
- [x] Bardo recibe una especialización y su kit al inicio y elige las otras dos en niveles 6 y 11, con un máximo de 15 habilidades.
- Las mecánicas de clase pueden cambiar mientras se balancean.
- Historias al cambiar de subespecialización, cuando el árbol esté más estable.
- Buscar que cada subespecialización se sienta distinta y que los roles del equipo queden equilibrados.

### Decisiones conciliadas de la revisión de mecánicas · 27 de diciembre de 2026

La nueva redacción describe la experiencia de juego que se busca. Las **ideas** de cada perfil son alternativas para probar, no cambios aprobados en [Habilidades v3](Habilidades_v3.xlsx). HRETO caracteriza la rama completa; una habilidad heredada puede salirse de ese patrón. La especialización amplía lo que ya se sabe hacer. Cambiar de rol no implica rebajar automáticamente el daño, la curación o la defensa que ya tenía la ficha.

**Identidad y herencia**

- [x] **Bosque y Crepúsculo.** El bloque aprobado de D16–D20 fija apertura Cercana Lacerante, golpes posteriores Físico y Lacerante de alcance Largo y un solo coste de vida en D18.
- [x] **Rol de Druida del Bosque.** Actúa como Sanador desde los niveles 6–10, según los metadatos del catálogo. D23 reemplaza a D8 y conserva el centro de Toque de Vida en el aliado elegido. D25 cura en torno al Druida.
- [x] **Furia y forma animal.** D11 permite salir por 0 PA y acota las opciones en Forma. D30 hace permanente la Forma y vuelve a permitir las habilidades heredadas. D29 compensa y transfiere un solo golpe con PA defensivo.
- [x] **Bandido.** Asesino conserva sus trampas. Pericia fija su ajuste una vez por uso. Lengua Afilada daña en área y solo ejecuta al objetivo principal.
- [x] **Luchador.** Centinela provoca a distancia, Aniquilador potencia los ataques en área y Pacificador aplica daño periódico mediante Contraataque. Las 35 fichas están definidas.
- [x] **Sacerdote.** Estigma y Último testimonio de Mártir, las almas y la cura secundaria de Guía del Alma, y la presa y el sacrificio del Invocador de Esbirros tienen fichas S21–S35 en el Excel.

**Cómo diferenciar perfiles repetidos**

- [x] **Tormentas y Tecnomante.** Nube de Tormenta sigue al objetivo. El área fija pertenece a la torre del Tecnomante. Arcanista se concentra en un enemigo Cercano.
- [x] **Perfil de Artificiero y sus ramas.** Artificiero y Arcanista quedan en `00100`. Tecnomante queda en `00101`. Los tres son MDPS. Condensador limita a Corto los ataques directos heredados. Sello de silencio (H2) y Quebrar el ímpetu (H3) conservan Largo, al igual que el despliegue y las órdenes de las torretas. Reserva focal suma STR a la escala y prolonga Aislamiento. Migrar los roles del catálogo al integrar Hechicero.
- [x] **Fórmulas de repetición.** Las fórmulas de `Clases!I4:I36` comparan ahora desde la fila 4 e incluyen a Asesino. Los dos grupos vigentes muestran 5 y 28 con el nuevo origen. Las marcas son posiciones relativas de coincidencia y conservan su significado.

## Registro histórico de rediseños por rama

Consulta el [árbol de herencia por niveles](Diagramas/uml-ramas.png) para identificar qué ramas reciben una habilidad antes de modificarla. Esta tabla conserva las prioridades originales. Para programar se usan las fichas vigentes del Excel y las decisiones de la auditoría posterior.

Mecánicas de clases v2 identifica las 111 habilidades escritas por su ID del Excel y propone agrupar los efectos relacionados dentro de los cinco niveles de cada tramo. Las propuestas de rediseño deberán pasar a su ficha después de fijar coste, objetivo, alcance, activación, duración y uso. Se mantienen las reglas comunes del GDD y los requisitos del SRS.

| Rama e IDs | Prioridad de diseño | Requisitos o tarea relacionada |
| --- | --- | --- |
| Bandido A3–A4, A10, A20, A22, A25 | Integrar Esquivar preparado y definir las interacciones de Puntos Débiles. Resolver remates y bonificaciones sin habilitar habilidades gratuitas por defecto. | RF-19, RF-22, RF-38. TO-DO de reacciones. |
| Asesino A16–A20 | Compartir sistema de trampas, armado, geometría, mejora de radio y visibilidad. Revisar movilidad especial y posible detonación manual. | RF-14–18, RF-32, RF-34, RF-35. Combate. |
| Maestro de Venenos A26–A30 y Artista del Miedo A31–A35 | Definir duración, potencia y renovación de Veneno. Separar la potencia Cercana de la selección a distancia. Engatusar comparte reglas con los demás embelesamientos. | RF-33, RF-35, RF-37–39, RF-44–46, RF-53. |
| Crepúsculo D16–D20 | Mantener las heridas, el golpe inmediato del Bosque, el coste de vida y la recuperación propia. Explorar D19 y D20 dirigidas a una presa. Alcance principal y familia de daño por confirmar en la revisión del 27 de diciembre. | RF-24–28, RF-33, RF-35, RF-47–48. |
| Amanecer D21–D25 | Unificar Toque de Vida, Círculo de Sanación y Regalo del Bosque. Migrar el reemplazo de D8 por D23. Definir magnitud de Bendición de la Naturaleza, que cura al inicio del turno del Druida a los aliados dentro del radio 1. | RF-19, RF-33, RF-35, RF-41, RF-52. |
| Guardián Lupino D26–D30 | Adaptación por resistencia de tipo. Rediseñar Defensa de la Manada como compensación válida del daño; definir porción, tipo transferido y relación con Forma pasiva. | RF-22, RF-28, RF-39, RF-45–46. Acción rápida defensiva. |
| Cazador de Tormentas D31–D35 | Dar prioridad a daño múltiple instantáneo, conservar Rayo Dirigido y los periódicos como apoyo. Definir compatibilidad con Forma de Lobo e identidad de área. | RF-33, RF-35, RF-38, RF-48, RF-51. |
| Guerrero y Aniquilador L6–L10, L16–L20 | Preparaciones de Golpear y daño de área. Maestría Marcial aporta un 10 % por enemigo a una casilla, hasta un 30 %. | RF-19, RF-24–28, RF-48, RF-50, RF-53. |
| Centinela L21–L25 | Provocación de área a alcance Largo, absorción con PA defensivo y Muro Viviente para obtener Resistencia Mágica. | RF-15–17, RF-22, RF-36, RF-39. |
| Guardián y Protector L11–L15, L27–L30, L35 | Escudo Humano (L35) ocupa nivel 11 y establece la marca de 1 turno del aliado de Guardián Fiel. Migrar la marca y su impacto redirigido del tipo original. Verificar el paso válido de Intercepción y la compensación por golpe. | RF-18, RF-22, RF-28–29. Acción rápida defensiva. |
| Pacificador L31–L34, L26 | Desarrollar el oficio MDPS mediante estados físicos y daño periódico de objetivo único. Conservar Protección Personal (L31) y aprovechar Golpe de Taser, Contraataque y Golpe de Control (L26, nivel 15). Los controles del mismo nombre se renuevan. | RF-22, RF-33, RF-39, RF-48, RF-50. |
| Sacerdote S1–S35 | Migrar los efectos de las ramas definidas, con sus invocaciones, marcas y selección secundaria por ficha. | RF-22, RF-29, RF-36–37, RF-41, RF-48, RF-50. |
| Hechicero H1–H35 | Integrar Carga, pulso previo al turno, escalas y periódicos por ID. Las decisiones finales constan en la revisión de diseño. | RF-33, RF-37–38, RF-41, RF-48. |

### Convenciones registradas antes de la aprobación de las fichas

- Completar los radios individuales que falten. La geometría común ya está definida como área circular por distancia hexagonal real desde su centro. La cercanía de zona propia se aplica al seleccionar, y Alcance queda NA si no hay selección directa.
- Definir alcance, magnitud, tipo de daño transferido y condición de activación de las defensas. Propuesta: compensar solo la vida pendiente de recuperar y registrar cualquier impacto transferido al Tanque como efecto independiente con su resistencia aplicable.
- El robo de vida usa la vida que el objetivo perdió al cerrar las defensas. En el mismo ejemplo, la base es 5 y el contragolpe conserva 8.
- Implementar las preparaciones con 0 PA, enfriamiento 2 turnos y duración Por evento según su ficha. Definir el comportamiento de cada habilidad de Forma de Lobo, incluyendo entrada y salida.
- Las modificaciones de RES en combate no recalculan vida máxima ni actual. Las resistencias de tipo son un valor independiente.
- Completar las fichas aún en blanco por ID y los rediseños pendientes sin convertir los ejemplos numéricos o valores de Rep en reglas de balance.
- Migrar la defensa rápida de D29 y la sanación de D25 según sus fichas aprobadas.
- Aplicar RF-29 con suma de daño tras mitigación por equipo receptor cuando la misma acción elimina a ambos equipos.
- Definir cómo se interrumpe un recorrido si una trampa aplica un control que impide continuar, y cómo interactúan las reacciones previas al daño con una trampa o con daño transferido. Conservar la ruta previsualizada y el orden de las ventanas de reacción aprobadas.
- Precisar el redondeo del modificador de exploración antes de recuperar las tiradas. El código utiliza Math.Floor y el GDD habla de truncamiento. El cálculo de combate V2 prescinde de ese modificador.

## Orden de trabajo V2

### Duración única · 30 de diciembre de 2026

Se retira la notación de duraciones por componentes. La descripción declara el daño instantáneo. Duración (J) admite 0 si nada persiste, un número de turnos, Por evento o Indefinida. En las pasivas L30 y S21 se muestra la duración del efecto temporal. La parte permanente conserva su propia fila en Efectos de habilidades. Prolongar un estado existente es una modificación instantánea (H13), cuya magnitud se edita en H13.02. El importador deberá leer J como valor único y distinguir el daño inmediato mediante los efectos por ID.

### Descripciones calculadas · 30 de diciembre de 2026

Las 175 fichas usan fórmulas en D. Se verificó el recálculo en LibreOffice y se probaron cambios de atributo, bonos y duración en copias de A30, A31, D17 y L9. Se comprobó la correspondencia de las 125 modificaciones con sus efectos. El exportador sigue rechazando los encabezados actuales de Bandido. El siguiente paso es migrarlo y validar la lectura de los valores calculados antes de regenerar el catálogo de Unity.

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

**Supuestos de las pruebas del 23 de diciembre.** El bloque «Reglas y fichas aprobadas para el primer combate jugable» documenta la posterior confirmación de la agregación por equipo, la selección por cercanía y el límite de un turno por ronda.

- Si caen varias fichas de ambos equipos en la misma acción, el desempate agrega el daño tras mitigación por equipo. La regla de las últimas dos fichas está comprobada.
- El prototipo corta el recorrido ante un control que impide caminar o una caída provisional. La resolución conjunta y la continuidad del recorrido se especifican en T3. La versión vigente de Amago se especifica en B4.
- Los efectos de área periódicos anclados a una ficha descuentan su duración al fin del turno de esa ficha. La zona propia modifica la selección, mientras el área usa radio hexagonal real.
- El prototipo conserva el equipo y la escala de colocación y retira las trampas al caer el dueño. T3 ya define la pertenencia y la supervivencia de las armadas, y conserva la escala capturada al colocarse.
- Ante varios objetivos adicionales válidos, se eligen primero los más próximos al objetivo y se desempata por orden de colocación. Criterio confirmado para objetivos adicionales sin selección propia.
- Cada ficha puede tener un turno por ronda, incluso si cambia de equipo por embelesamiento. Si ya actuó, espera a la siguiente ronda; la regla también se aplica durante Engatusar.
- Se conserva el reparto provisional de vida enemiga mediante división entera. La asignación del resto está pendiente.
- Los datos ausentes o reglas de activación aún sin resolución se conservan en el catálogo y la ficha queda inhabilitada. Completar primero las fichas necesarias para la siguiente iteración. Los MDPS con control explícito conservan la ficha del catálogo de clases; revisar sus flags cuando se redefinan sus ramas.



Revisión del 22 de diciembre de 2026. La rama VBC2 contiene el prototipo y 111 habilidades en el catálogo. Las reglas confirmadas permiten iniciar la migración del núcleo sin completar las demás ramas. Las comprobaciones aisladas se registran arriba y en Seguimiento §7. Las comprobaciones de partida del SRS §10 quedan abiertas. Las tareas de diseño pueden avanzar en paralelo según las dependencias indicadas.

| Orden | Trabajo realizable con los datos actuales | Dependencia y criterio de cierre |
| --- | --- | --- |
| 1 | Preparar la correspondencia Excel–JSON de los 111 IDs, padres, roles y reemplazos. Corregir Embaucador/Asesino, Centinela, Tecnomante y Brujo, los roles documentados y los nombres. Usar ID para reemplazos y efectos específicos en lugar de inferirlos por nombre o descripción. Distinguir bono real 0 de bono ausente, coste, objetivo, activación, usos, duración y unidad de enfriamiento pendientes. | RF-40–43, 47–49, 52. Los 111 IDs se corresponden uno a uno y la herencia respeta los niveles y reemplazos en todas las ramas. Verificar el reemplazo D23/D8 al migrarlo al catálogo. Registrar los MDPS con control explícito por ficha, sin heredarlo automáticamente por rol. |
| 2 | Sustituir el cálculo activo de daño y cura por Atributo × Bono. Aplicar una resistencia de tipo, con las reglas de derivados, Químico y Veneno. Desactivar d20, salvación, competencia, críticos y apoyo en el combate. Eliminar los modificadores secundarios genéricos y el poder base del cálculo vigente. Mantener las fórmulas de vida existentes que siguen siendo válidas. | Paso 1 para los datos de escala. RF-24–28, 30–31, 44–46. Verificar los ejemplos del GDD/SRS y actualizar CombatMath.SelfCheck, distinguiendo fórmulas vigentes de cálculo histórico. |
| 3 | Separar PM, PA ordinario y cierre de movimiento en MovementPoints y Combatant. Cambiar TurnManager a orden fijo, desempate por colocación y bloques. Gestionar usos por turno/ronda y enfriamientos completos. Conservar la selección del equipo inicial/local en depuración. | RF-11–12, 19–21, 38. Mover antes de gastar PA, conservar PA al entrar en control, activar usos gratuitos explícitos y bloquear T2 con enfriamiento 1 usado en T1. Eliminar el intercambio de turno del Tanque y preparar su PA defensivo. |
| 4 | Separar el inicio y el fin del turno en StatusSet, Combatant y CombatSession. Diferenciar efecto instantáneo, persistente, por evento e indefinido. Renovar controles por estado y mantener separados los periódicos de habilidades distintas. Validar Silencio, Ceguera, Incapacidad y Aturdimiento según GDD. | Pasos 2–3. RF-33, 38–39. Probar Aturdimiento de un turno, periódicos de distintos IDs, eventos explícitos y descuento al final del turno afectado perdido. |
| 5 | Unificar MoveValidator, previsualización, movimiento de CombatSession y selección de habilidades. Aplicar control, Parálisis, Provocado y la excepción de cercanía de zona propia. El salto cuesta 1 PM aunque una ruta de marcha cueste 2. Excluir destinos bajo control del salto y conservar el recorrido válido más corto para cada movimiento. | Pasos 3–4. RF-10, 13–18, 35, 39. Una única ruta válida sirve para previsualizar y resolver. Comprobar ruta bajo Provocado, salida de control, Cerca/Lejos y ausencia de destinos inválidos. Las áreas de habilidades específicas requieren confirmar geometría si es ambigua. |
| 6 | Crear registro de impactos y cierre coordinado de acción en AbilityCaster y CombatSession. Guardar daño tras mitigación, vida perdida, estados y compensaciones. Asignar PA defensivo por bloque enemigo y resolver respuestas en orden. Confirmar derrota, liberar casilla, conservar gris y verificar victoria una sola vez. Conectar resurrección con Revive. | Pasos 2–5. RF-22, 29, 36. Probar la ventana con daño letal, compensación completa, empate de últimas dos fichas y casilla de resurrección ocupada. Las defensas concretas todavía requieren fichas revisadas. |
| 7 | Implementar el sistema común de trampas con colocación, armado al comienzo del turno del dueño, excepción Maestro Trampero, detección durante el recorrido, víctimas enemigas y visibilidad por equipo. Implementar la ventana previa al daño de Amago dentro del turno propio con 1 PM y dos rondas completas de enfriamiento. | Pasos 3–6. RF-18–19, 22, 32, 34, 38. Probar cruce del radio con destino fuera, salto, trampa no armada, revelación al activar y Amago aun con PA gastado. Definir los radios, valores y efectos particulares que carezcan de ficha completa. |
| 8 | Migrar las habilidades concretas ya definidas: Apuñalar/Hendir (DEX), Punición (10/15 con INT 10), alcance de Rayo Dirigido, preparación de Rezo/Combo/Contraataque, Fijar una vez por ronda y los cambios de tipo/nombre de Viales de veneno y Golpe de gracia. Implementar el soporte de Compra de información, Luz Cegadora y Levantamiento y completar sus valores de diseño antes de habilitar sus efectos. | Pasos 1–7 según el efecto. RF-26, 41, 50–53. Cada habilidad tiene pruebas de coste, objetivo, escala y efectos definidos. La magnitud, duración, radio o activación pendientes impiden dar por terminada la ficha correspondiente. |
| 9 | Preparar fichas adicionales vinculadas a su invocador y control temporal con cambio de equipo para victoria. Integrar retirada, devolución del control y comprobación de derrota en el cierre de acción. | Pasos 3, 5 y 6. RF-37. Comprobar turno después del invocador, ocupación y eliminación al caer el controlador. Diseñar las estadísticas de cada invocación y los límites de cada habilidad antes de habilitarla. |
| 10 | Actualizar GuideBook, CombatHud, CombatLog, IA y depuración conforme a cada fase. Validar menú, mapas, audio, selección de clases, acción rápida y reacciones, victoria y partida completa. Verificar el comportamiento con IA y juego local. | Integración de pasos 1–9. RF-01–07, 23, 32 y RNF del SDS. Comprobar el estado realmente implementado y actualizar Seguimiento, sin anunciar como jugables habilidades incompletas. |

### Diseño que puede avanzar con la documentación actual

- Revisar las 111 fichas por ID y cerrar los costes, objetivos, activación, duración, usos, alcance y reemplazos realmente pendientes. Dar prioridad a las habilidades base y las necesarias para la migración anterior.
- Migrar Bloquear, Escudo, Absorber Daño, Intercepción y Defensa de la Manada con sus reglas aprobadas. Integrar también Puntos Débiles, Esquivar, Escabullirse y Muro Viviente según las fichas revisadas.
- Completar los efectos de las ramas de Bandido, Druida y Luchador conforme a la identidad de Clases. Aprovechar las propuestas por rama de Mecánicas después de validar su balance.
- Integrar y probar las fichas ya definidas H24, H25, H28 y H33–H35 antes de habilitarlas. [Temporal diseño habilidades](Temporal_diseno_habilidades.md) queda disponible para futuras propuestas de fichas.
- Resolver el reparto definitivo de vida enemiga, los límites y capacidades de invocaciones, la geometría de las áreas y las convenciones pendientes anteriores. Hasta entonces conservar la fórmula provisional y las reglas confirmadas.

El flujo comercial, los recursos audiovisuales definitivos, la campaña, el inventario, el sistema de tiradas y la red pueden planearse más adelante. Quedan fuera de la migración del núcleo de combate V2.

## TO-DO · Trazabilidad y coherencia documental

Se completó la revisión de trazabilidad y coherencia documental. Las correcciones a las reglas vigentes se incorporaron a los documentos. Las nuevas propuestas de mecánicas y valores de balance permanecen pendientes. La migración del núcleo está registrada en Orden de trabajo V2.

### Excel y referencias

- [x] Retirar Escala de ejemplo de las hojas de habilidades y Regla de escala de Estructura, junto con la lista de atributos ficticios que alimentaba las fórmulas. Se comprobó que sus 111 fórmulas eran ilustrativas y que el motor usa datos de la ficha real. Se conservan las 20 fórmulas HRETO de Clases, los IDs, niveles, atributos, bonos, filtros y demás datos.
- [x] Actualizar las referencias de Seguimiento §8 y Revision_documental.md a la antigua columna K y a sus fórmulas. El formato de esa revisión incluía Usos y Restricción. Consultar [Bono y Bono del efecto](#bono-y-bono-del-efecto) para las columnas vigentes. Conservar los ejemplos de GDD §9 y SRS §8 como comprobaciones de cálculo.
- [x] Añadir a Mecánicas el ID del Excel delante de cada una de sus 111 habilidades escritas. Diferenciar Apuñalar 2 (A9 y A14) y Rasgar (D9 y D15). Las sugerencias nuevas se vinculan a fichas existentes, reemplazos por ID o niveles todavía libres.
- [x] Aclarar la jerarquía documental. El GDD fija las reglas comunes. SRS las traduce a requisitos. Clases define las identidades y Excel registra las fichas. Mecánicas describe los perfiles, Seguimiento registra el estado del prototipo y este TO-DO los cambios pendientes. [Temporal diseño habilidades](Temporal_diseno_habilidades.md) recibe las propuestas de ficha antes de su incorporación al Excel.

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
| Reñir propone un enfriamiento sin respaldo. Grito de Guerra atribuye su duración al GDD. | Reñir tiene duración 1 y enfriamiento de 1 turno propio completo en D4. Grito de Guerra tiene duración 2 en L4; la duración baja al final del turno. |
| Forma de Lobo limita el conjunto de habilidades, pero Cazador de Tormentas propone perder la forma heredada. | Conservar D11 mientras no exista un reemplazo explícito. Definir salida de Forma y compatibilidad de cada habilidad de sus dos subramas. |
| Varias propuestas hablan de subir o bajar RES o armadura para mitigar directamente. | Diferenciar el atributo RES, que participa en vida, de las resistencias de tipo. Rediseñar Piel Gruesa, Postura Defensiva, Resistencia Férrea, Guardián Fiel y Furia de Combate con su efecto defensivo explícito. Maestría Marcial requiere una escala de STR distinta del antiguo modificador genérico. |
| Defensa de la Manada, Absorber Daño, Bloquear e Intercepción aún mezclan protección previa y compensación posterior. | Usar RF-22. Especificar qué impacto ya resuelto compensa la habilidad, quién puede defender, alcance, tipo de daño transferido, coste del PA defensivo y límites de uso. Permitir defensas sucesivas sobre porciones distintas del daño pendiente. |
| Provocación plantea rodeos y un desplazamiento hacia una casilla marcada. | Validar cada paso hacia el provocador mediante RF-39. Un ataque de área debe incluir al provocador. Si se diseña atracción a una casilla, tratarla como otro efecto de desplazamiento. |
| Pacificador mantiene habilidades de protección aunque Clases lo define como MDPS acumulador de estados. | Intercambiar L35 a Protector y L26 a Pacificador manteniendo los IDs. Conservar L31, L32 como preparación y L34 como control. El PA defensivo pertenece al rol Tanque. Los controles del mismo nombre se renuevan. |
| Guía del Alma y Maestro de Leyendas adelantan el turno de un aliado. | Sustituir la propuesta por una bonificación preparada para la siguiente acción en el turno previsto del aliado. Mantener el orden fijo. |
| Varias ramas sugieren levantar aliados sin comprobar dónde reaparecen. | Aplicar RF-36: una resurrección tras derrota confirmada exige la casilla original libre. La recuperación a 0 dentro de una respuesta defensiva ocurre antes de confirmar derrota. |
| Compañero Animal, esbirros y torres indican distintos momentos de turno o permanencia tras la caída de su invocador. | RF-37 conserva la retirada al caer el invocador. Esbirros y lobo actúan después de su invocador. La torreta H21 descarga inmediatamente antes del turno individual de su dueño. |
| Engatusar y MC Dinero describen efectos de control diferentes y omiten temporalmente el equipo de victoria. | Unificar el embelesamiento según RF-37 y contar la ficha para el controlador mientras dure el efecto. Romperlo al confirmar la derrota del controlador antes de comprobar victoria. |

### Trazabilidad del SRS §10

- [x] Sustituir el párrafo general por una matriz que permite seguir cada grupo de requisitos desde su regla de diseño hasta el módulo, la comprobación de aceptación y la tarea de migración. Las comprobaciones se registrarán en Seguimiento cuando exista implementación y se hayan realizado.

| Requisitos | Fuentes que deben enlazarse | Comprobación prevista |
| --- | --- | --- |
| RF-01–07, RNF-01/06/07/09 | SDS §§2–3 y 7; menú, depuración, MatchSetup, GameManager y GameAudio | Menú y pausa, mapas, retorno al menú sin partida preparada y persistencia de audio. |
| RF-10–19, RF-35, RNF-02/03 | GDD §§2, 6–7, 12; MoveValidator, MovementPoints, CombatSession y HUD | PM/PA, rutas, control, alcance, cercanía de zona propia y excepción A4. |
| RF-20–23, RF-29, RF-36–37 | GDD §§5, 13 y H21; TurnManager y CombatSession | Orden fijo, PA defensivo y compensaciones, derrota y victoria, Levantamiento, invocaciones y embelesamiento. La torre descarga antes y los esbirros actúan después del turno de su dueño. |
| RF-24–28, RF-44–46, RNF-05 | GDD §§8–11; Excel por ID, CombatMath y EffectLibrary | Escala real, resistencia única, Químico/Veneno y redondeo. Ejemplos de cálculo de GDD, SRS §8 y Revisión 1–4. |
| RF-30–31 | GDD §10 y SRS §8; DebugMatchSetup, CombatMath y CombatSession | Vida de jugador, bolsa provisional enemiga y vida de las invocaciones. |
| RF-32, RF-34 | GDD §12 y SDS §3.4; A8, A16–A20 | Colocación, armado al comienzo del turno del dueño, excepción Maestro Trampero, impacto en enemigos y visibilidad. |
| RF-33, RF-38–39 | GDD §§11–12; StatusSet, Combatant, AbilityCaster y MoveValidator | Aturdimiento, periódicos por ID, Provocado, Parálisis y enfriamiento. |
| RF-40–43, RF-47–49, RF-52; RNF-04/08 | GDD §4, Excel, Mecánicas, SDS §6 y AbilityCatalog. [Temporal diseño habilidades](Temporal_diseno_habilidades.md) para propuestas en revisión. | 175 IDs en Excel, reemplazos, herencia, máximo de 15, identidad de Clases y niveles de H30/H28. |
| RF-50–51, RF-53 | Fichas L6, L32, S5, A27, D33, S2, L19 y A30 | Preparación, coste y enfriamiento de Compra de información, alcance de Rayo Dirigido, Aturdimiento, Golpe de gracia y Veneno. |

- [x] Completar RF-18 con la condición de trampa armada de RF-34, RF-19 con la excepción de Amago en SRS §5, RF-29 con la victoria ordinaria del GDD y RF-39 con el bloqueo de movimiento y alcance de Parálisis.
- [x] Registrar en Seguimiento la revisión de Mecánicas. Mantener el estado del código separado de las propuestas de diseño y las comprobaciones pendientes.
- [ ] Ejecutar y registrar las comprobaciones de aceptación del SRS §10 cuando se implementen sus correspondientes requisitos.

## TO-DO · Migración del catálogo de Unity

El prototipo lee [ability_catalog.json](../../Assets/A_Code/Resources/ability_catalog.json). La hoja de diseño es [Habilidades_v3.xlsx](Habilidades_v3.xlsx). Los cambios en la hoja se trasladan al catálogo y se comprueban en la partida por separado.

- [x] Migrar el árbol de Bandido. Embaucador ocupa los niveles 6–10. Asesino y Cazador de Cabezas ocupan los niveles 11–15 y heredan Fijar. Verificar que Trampa Implosiva pertenezca a Asesino. Conservar las 35 habilidades de Bandido y sus niveles.
- [x] Confirmar alcance largo y rol de daño a distancia de Artista del Miedo y perfil múltiple de Guerrero Divino en Clases. A35 reserva la ejecución al objetivo principal.
- [x] Actualizar Punición en el catálogo y el motor. Verificar con INT 10 que inflige 10 de daño Divino de lejos y 15 de cerca antes de mitigar. En zona propia aplica el efecto de 15. Fuera de esa zona, una distancia de tres casillas queda fuera de alcance.
- [x] Migrar los identificadores estables de las 111 habilidades y los campos A–Z. Cargar operaciones ordenadas por ID desde Efectos de habilidades, estados por su ID y modificaciones por referencia. Evitar inferir reglas del nombre o de la redacción. Completar las fichas pendientes antes de habilitar sus efectos.
- [x] Migrar Escudo Humano (L35) a Protector nivel 11 y Golpe de Control (L26) a Pacificador nivel 15. Conservar L31 en Pacificador.
- [x] Definir el coste, la activación y la redirección de L35. Guardián Fiel concede 2 puntos de Resistencia Física mientras dura la marca.
- [ ] Migrar Luz Cegadora al Aturdimiento de 2 turnos definido en S1. Migrar Golpe de gracia con su aumento de daño base del 50 % bajo el 20 % de vida. La integración de Viales de veneno sigue su ficha confirmada en B8.
- [x] Revisar los padres de Centinela, Tecnomante y Brujo y los roles de Artista del Miedo, Heraldo del Crepúsculo, Invocador de Esbirros, Pacificador y Mártir según Clases.
- [x] Aplicar Parálisis al validador de desplazamientos según el GDD. Comprobación aislada repetida el 28 de diciembre.
- [ ] Completar los rediseños de habilidades sin recurrir a salvación, fallos o críticos en V2.
- [x] Verificar que Aturdimiento de Trampa Congelante dura un turno de la ficha afectada, aunque pierda el turno, con la prueba aislada del prototipo.
- [ ] Migrar la ficha confirmada de Fijar con el aumento o reducción de INT × 0,5 y una marca por Bandido. Verificar las reglas de periodicidad y vencimiento para las nuevas fichas en partida.
- [ ] Migrar Penitencia (S4) al golpe Psicológico instantáneo y Silencio de 2 turnos definidos en S1.
- [x] Verificar Rasgar D9/D15 con Sangrado de 3 turnos y el mismo bono en daño instantáneo y periódico. El tipo Lacerante no crea por sí solo un estado. Sangrado usa el ID bleed y se declara en los efectos periódicos de las habilidades.
- [x] Adaptar las trampas de área en AbilityCaster.Traps y AbilityCaster.Effects. Comprobar daño y estado solo de enemigos del equipo de colocación, con Trampa Arcana en una prueba aislada.
- [ ] Integrar la ficha aprobada de Trampa Explosiva y comprobar en Unity Implosiva, Arcana y Explosiva con aliados, enemigos y lanzador en el radio.

## Presentación

- Conservar la paleta de clase ya aplicada en `PieceColors`. El HUD ya muestra PM y PA por separado y oculta Apoyo y dados.
- Añadir iconos y efectos visuales. Sustituir la música y los sonidos provisionales que genera `GameAudio` cuando estén disponibles los archivos definitivos.
- Sustituir la depuración por un flujo comercial de partida.
- Agregar funciones multijugador, cada jugador con su propio cliente.
- Hasta 5 jugadores, cada uno con su ficha.

## Auditoría de definiciones · 28 de diciembre de 2026

Las decisiones confirmadas se trasladaron a sus fichas y requisitos. Las comprobaciones de Unity mantienen su propio estado. El Excel contiene 175 fichas. Las seis decisiones de Hechicero se cerraron el 29 de diciembre.

### Definiciones resueltas en esta revisión

- [x] **T1 · Armado.** Una trampa normal se arma al comenzar el siguiente turno del dueño. Maestro Trampero conserva el armado inmediato.
- [x] **T2 · Congelante A8.** Solo se activa cuando un enemigo entra en la casilla de la trampa armada. Su radio es 0 y solo afecta al activador. El aturdimiento dura un turno de la ficha afectada.
- [x] **B1 · Viales de veneno A30.** El golpe inicial usa el 200 % de INT y suma el 5 % del golpe base por cada estado activo del objetivo, incluido el Veneno que aplica el propio vial. El porcentaje adicional pertenece al golpe inicial.
- [x] **B2 · Veneno de Viales A30.02.** Dura 3 turnos de la ficha afectada. Cada pulso inflige INT × 2, según B8.
- [x] **B3 · Esquivar A3.** Cuesta 1 PA en turno propio para preparar Esquiva. Evita el siguiente ataque y entonces se consume y empieza su enfriamiento.
- [x] **Escala de Bono y Bono del efecto.** Ya se documentaron los dos campos en Estructura, GDD, SRS y Seguimiento. Los efectos A30.03 y A31.01 registran respectivamente el 5 % por estado y el 20 % contra el último agresor directo. A31.04 conserva 0,75 × DEX como INT adicional.

- [x] **B5 · Fijar A6.** Cada Bandido mantiene una sola marca indefinida, con un uso por ronda. Antes de mitigar, suma INT × 0,5 puntos al daño contra su objetivo fijado y resta esa cantidad contra los demás. Enfoque (A21) suprime la resta y sustituye el aumento por un punto de daño adicional por cada punto de INT.
- [x] **B7 · Compra de información A27.** Vulnerable aumenta un 20 % el daño del golpe de cada atacante antes de mitigar. Con golpe base de 80, inflige 96. Se conservan 1 PA, 1 turno de la ficha afectada y 1 ronda completa de enfriamiento.

- [x] **B4 · Amago A4, activación y consumo.** Por 0 PA entre acciones de cualquier turno, elige moverte una casilla con 1 PM o lanzar una habilidad de 1 PA de inmediato. Si pasas, pierdes el recurso y se aplican las 2 rondas de enfriamiento. Saltar turno termina el turno propio, aunque queden PM o PA. En turno ajeno cierra solo Amago y conserva el turno de la ficha activa. Sin acción válida, se pasa automáticamente. El PM nuevo permite caminar tras gastar PA. La preparación de Amago se consume al gastar o perder el punto y puede coexistir con la de Lanzar.

- [ ] **Integrar A4 y Saltar turno en Unity.** Exponer Saltar turno para cada ficha en su turno. En Amago cerrar la acción y conservar el turno ajeno cuando corresponda. Comprobar la pérdida del recurso, el enfoque del HUD, el consumo de preparación y el enfriamiento.

- [x] **B8 · Viales de veneno A30.** Lanza un proyectil a cada uno de hasta cinco enemigos distintos elegidos al azar en radio hexagonal 2 alrededor del lanzador. Alcance NA por selección automática. El Veneno inflige INT × 2 al inicio de cada uno de los tres turnos de la ficha afectada. El 5 % por estado activo queda en el golpe inicial. Pendiente integrar y probar la selección aleatoria y el daño periódico en Unity.

- [x] **T3 · Resolución del impacto, recorrido y propiedad.** Se calculan el daño y los estados enemigos, y se resuelven la evitación, la mitigación, las defensas y las sanaciones que correspondan. Al cerrar las respuestas se aplica el resultado conjunto a la vida de cada ficha y se confirman las derrotas y la victoria. Primero la ficha entra en la casilla. Si activa una trampa, se completa la resolución del impacto y sus respuestas antes del siguiente paso. Continúa por la ruta si sobrevive y el resultado le permite moverse. Un efecto que lo impida, como el Aturdimiento de Congelante, termina el recorrido. Si el dueño cae, se conservan las trampas armadas y se retiran las pendientes de armado. Durante Engatusar, las trampas del dueño pasan a su equipo temporal y regresan con él al terminar el efecto. El equipo vigente determina la visibilidad, quién puede activarlas y a quién afectan. El daño base de la trampa se fija al colocarla y se conserva aunque caiga su dueño. El Tanque puede reaccionar a una trampa también en el bloque aliado si conserva su PA defensivo y su defensa puede intervenir.
- [ ] **Implementar y verificar T3 en Unity.** Aplicar la vida final al cierre de la resolución común. Probar continuidad por la ruta tras sobrevivir, interrupción por derrota o control, conservación de las armadas al caer su dueño y actualización de visibilidad y víctimas durante Engatusar y al terminar. Comprobar también una defensa contra trampa en el bloque aliado con y sin PA defensivo, y el daño base de una trampa armada tras caer su dueño.

- [x] **T4 · Mecanismo Sensible A19.** Mecanismo Sensible (A19) cambia a 2 el radio de activación y efecto de las trampas de área. Congelante conserva su casilla única. El daño base de todas las trampas aumenta un 25 %, incluida Congelante. Una base de 80 pasa a 100. La ficha usa Bono del efecto y vincula A19.01 y A19.02. Pendiente integrar y verificar ambos efectos en Unity.

- [x] **B9 · Lanzar A12, Sigilo A23 y Escabullirse A24.** Lanzar sigue la regla de preparaciones: 0 PA, 2 turnos propios completos de enfriamiento y consumo al ejecutar la siguiente habilidad propia de alcance Corto, con alcance Largo. Sigilo limita la selección directa a una casilla y los efectos de área conservan su radio real. Los 2 PM de Escabullirse respetan el cierre de movimiento tras gastar el PA ordinario.
- [x] **Duración de Corte Congelante A15 y Atemorizar A32.** Ambos tienen un golpe instantáneo seguido de un estado durante 2 turnos de la ficha afectada. Se registraron 2 turnos y se sincronizaron sus componentes por ID. Atemorizar aumenta un 20 % el daño del lanzador contra ese objetivo durante el estado.

- [x] **S1 · Luz Cegadora S2, Penitencia S4 y Rezo S5.** Luz Cegadora aplica Aturdimiento durante 2 turnos de la ficha afectada. Penitencia inflige daño Psicológico instantáneo y aplica Silencio durante 2 turnos de la ficha afectada. Rezo se prepara por 0 PA, tiene 2 turnos propios completos de enfriamiento y aumenta un 50 % la sanación base de la siguiente sanación antes de consumirse.
- [ ] **Integrar S1 en Unity.** Verificar la duración y expiración de Aturdimiento y Silencio, el aumento de Rezo sobre la sanación base y el consumo de la preparación al ejecutar la sanación.

- [x] **D1 · Duración de Arañar D1, Rasguñar D2 y Tormenta Eléctrica D31.** D1 y D2 infligen STR × 1 de daño Lacerante por pulso durante 2 turnos. D31 inflige INT × 1 de daño Divino por pulso durante 3 turnos. Los pulsos ocurren al inicio del turno de la ficha afectada, sin golpe inicial. Las aplicaciones de la misma habilidad se renuevan y los periódicos de IDs distintos coexisten. Esa regla general también se aplica a los venenos salvo excepción escrita en su ficha.
- [ ] **Integrar los periódicos de D1 en Unity.** Verificar dos pulsos de Sangrado y tres de Tormenta Eléctrica, sin pulso al lanzar, con renovación por ID y coexistencia de Arañar y Rasguñar.

- [x] **D3 · Preparación de las curas de área.** D8 y D23 aplican la preparación al activarse por 0 PA. Toque de Vida consume la preparación y sana a los aliados dentro de radio hexagonal 1 con D8 y 2 con D23, centrado en el aliado elegido. Ambos tienen 2 turnos propios completos de enfriamiento. D23 reemplaza a D8. Tranquilizar tiene 1 turno base de Silencio más 1 por Perjuicio activo. D25 separa el aumento de sanación del Druida del pulso que cura a sus aliados en radio 1.

- [x] **L4 · Preparaciones y daño base.** Combo (L6) y Contundencia (L7) aplican su preparación al activarse y la consumen al ejecutar Golpear (L1). Remate y Golpe de gracia evalúan la vida previa al golpe y modifican su daño antes de mitigar. Contundencia aturde durante 1 turno de la ficha golpeada. Remate y Golpe de gracia aumentan un 50 % el daño base cuando la vida previa del objetivo está por debajo del 40 % y del 20 %, respectivamente. Queda pendiente integrar y verificar estas fichas en Unity.

- [x] **L4 · Controles de Golpe Devastador L16, Golpe de Taser L34 y Golpe de Control L26.** Los tres golpes infligen daño Físico instantáneo. L16 y L34 aturden durante 1 turno de la ficha afectada. L26 reduce en 1 sus PM durante 1 turno. En el Excel, Duración indica 1 turno para el estado. Pendiente integrar y probar daño, aplicación y expiración en Unity.

- [x] **B10 · Geometría de Pericia y escala de Brindis desleal.** Pericia amplía a Largo la selección directa y fija radio 1 para áreas centradas en el objetivo. Brindis desleal conserva alcance Corto y Viales de veneno conserva su radio hexagonal 2 alrededor del lanzador. Brindis usa INT del Bandido × 0,20 como puntos de daño antes de mitigar. Añade esa cantidad a los golpes del Bandido y la resta a los del enemigo durante 1 turno de cada ficha. Con INT 100, son +20 y −20 puntos.
- [ ] **Integración B9 y B10.** Migrar Lanzar, Sigilo, Escabullirse, Pericia y Brindis desleal al catálogo y Unity. Verificar que A24.02 respeta el cierre de movimiento y que A29 conserva alcance Corto bajo Pericia. Para A26, probar áreas con víctimas a distancias distintas, la excepción de zona propia y la ausencia de ajuste en Viales.

- [x] **B10 · Potencia de Pericia.** Pericia (A26) aumenta un 20 % el daño base a Cerca y lo reduce un 20 % a Lejos. El porcentaje se fija una sola vez al usar la habilidad, según la distancia del lanzador al objetivo principal o, si no lo hay, al centro del área. Todas las víctimas reciben el mismo ajuste. En zona propia se aplica el ajuste más fuerte cuando el objetivo principal cuenta como cercano. Viales de veneno está centrado en el lanzador, a distancia 0, y conserva su daño base. Con 100 de daño base, el ajuste deja 120 a Cerca y 80 a Lejos, antes de mitigar.

- [x] **L4 · Alcance del barrido y duración de la pasiva.** L9.01 inflige daño Físico instantáneo a todos los enemigos en radio 1 centrado en el lanzador. Aniquilador lo hereda de Guerrero. L15 modifica Resistencia Física y L20 permanece vigente mientras se tenga la pasiva. Sus magnitudes y el efecto secundario de L9 siguen en el bloque L4.

- [x] **L2 · Recursos de Pacificador y consumo de Contraataque.** Pacificador es MDPS y carece de PA defensivo. Contraataque (L32) es una preparación de 0 PA, con 2 turnos propios completos de enfriamiento. L32.01 prepara y L32.02 modifica el siguiente ataque y consume la preparación. El requisito de L3 Bloquear se retiró porque dependía del PA defensivo. Movilidad Táctica (L33) concede 1 PM al comienzo del siguiente turno si Protección Personal redujo daño. Las condiciones y magnitudes están en el bloque de Luchador aprobado por grupos.

- [x] **L2 · Perfil y condiciones de Pacificador.** El perfil es periódico de objetivo único. Por 1 PA ordinario en tu turno, marcas a un aliado Cercano durante 1 turno de la ficha marcada. La marca reduce automáticamente el 50 % del daño compensable del primer golpe contra ese aliado y se consume. La reducción no transfiere daño. Contraataque se puede preparar si el Pacificador recibió daño directo desde su turno propio anterior.
- [ ] **Integrar Protección Personal y Contraataque.** Verificar la marca y la compensación automática de L31. Comprobar los pulsos de STR × 0,5 y la ventana de daño directo de L32.

### Diseño de Luchador aprobado por grupos

Las 35 fichas y sus efectos quedan definidos en el Excel. Queda pendiente migrar y probar el movimiento de habilidades, los controles, las resistencias de tipo, la compensación, la transferencia de daño y los efectos por turno o ronda.

#### Luchador y Guerrero

- **L2 Empujar.** Empujas al enemigo una casilla en línea recta e infliges daño Físico. Si el empuje queda bloqueado, ese mismo golpe aumenta un 50 % de su daño base.
- **L4 Grito de Guerra.** Por 1 PA, aumentas un 25 % tu daño base durante 2 turnos propios.
- **L5 Carga.** Eliges un enemigo a alcance Largo. Por 1 PA avanzas una casilla válida hacia él y ejecutas Golpear. Solo puedes usar Carga si ese paso te deja a alcance de Golpear.
- **L10 Grito desmoralizador.** Aplicas Daño reducido a los enemigos en radio 1 alrededor del lanzador. Su siguiente ataque inflige un 25 % menos de daño base y consume el efecto.

#### Guerrero y Aniquilador

- **L9 Patada de barrido.** Infliges daño Físico instantáneo a todos los enemigos en radio 1. Después reduces su Resistencia Física en 2 puntos durante 1 turno de cada ficha afectada.
- **L15 Resistencia Férrea.** Mientras tengas esta pasiva, ganas 3 puntos de Resistencia Física.
- **L17 Furia de Combate.** Mientras tengas esta pasiva, infliges un 25 % más de daño base y pierdes 2 puntos de Resistencia Física.
- **L20 Maestría Marcial.** Tus habilidades de área ganan un 10 % de daño base por cada enemigo en radio hexagonal 1 alrededor de ti, hasta un 30 %. Calcula el aumento una vez al lanzar.

#### Guardián y Centinela

- **L11 Postura Defensiva.** Mientras tengas esta pasiva, ganas 2 puntos de Resistencia Física.
- **L12 Provocar.** Aplicas Provocado a un enemigo Cercano durante 1 turno de la ficha afectada.
- **L14 Golpe de Escudo.** Infliges daño Físico instantáneo y aplicas Provocado durante 1 turno de la ficha afectada.
- **L22 Provocación de Área.** Eliges una casilla a alcance Largo. Aplicas Provocado durante 1 turno a cada enemigo en radio 1 alrededor de esa casilla.
- **L24 Levantamiento.** Por 1 PA revives a un aliado caído Cercano con el 25 % de su vida máxima, con un mínimo de 1. Su casilla original debe estar libre.
- **L25 Muro Viviente.** La primera vez de cada ronda que un enemigo entra en tu área de control, ganas 3 puntos de Resistencia Mágica durante 1 turno propio.

#### Defensas rápidas de Luchador

- **L3 Bloquear.** Compensas el 50 % del daño compensable de un golpe que recibas. Consume 1 PA defensivo al intervenir.
- **L13 Escudo.** Compensas el 50 % del daño compensable de un golpe propio o contra un aliado Cercano. Consume 1 PA defensivo al intervenir.
- **L23 Absorber Daño.** Compensas el 50 % del daño compensable de un golpe contra un aliado dentro de tu área de control real. Consume 1 PA defensivo al intervenir.
- **L28 Intercepción.** Ante un golpe contra un aliado Cercano, das un paso válido a una casilla libre adyacente al aliado y compensas el 50 % del daño compensable. Consume 1 PA defensivo. Sin paso válido, no puedes intervenir.

#### Protector

- **L27 Utilidad Defensiva.** Por 1 PA ordinario, un aliado Cercano recibe un 25 % menos de daño durante 1 turno de esa ficha.
- **L29 Presencia Intimidante.** Por 1 PA ordinario, los enemigos en radio 1 alrededor de ti infligen un 25 % menos de daño base durante 1 turno de cada afectado.
- **L30 Guardián Fiel.** Ganas 2 puntos de Resistencia Física mientras tengas esta pasiva. El aliado marcado con Escudo Humano gana 2 puntos mientras conserve la marca.
- **L35 Escudo Humano.** Por 1 PA ordinario marcas a un aliado Cercano durante 1 turno de esa ficha. Puedes gastar 1 PA defensivo para compensar el 50 % del daño compensable de un golpe contra el marcado. Esa cantidad te llega como un nuevo impacto del tipo original y usa tu resistencia. La marca se consume al redirigir.

#### Pacificador

- **L32 Contraataque.** Si recibiste daño directo desde tu turno propio anterior, preparas por 0 PA tu siguiente ataque. Añade 25 % al daño base y aplica daño Físico periódico de STR × 0,5 durante 2 turnos al objetivo principal. Se consume al ejecutar el ataque.
- **L33 Movilidad Táctica.** Cuando Protección Personal reduce daño, preparas 1 PM para el comienzo de tu siguiente turno propio. Solo puedes obtenerlo una vez para ese turno.

- [x] **Bandido · Efectos con reglas ya definidas.** A20 conserva armado normal o inmediato y usa el mismo radio para detectar y dañar. A22 y A25 ya tienen golpe base. Tirria amplía la selección directa a Largo. Lengua Afilada reserva Ejecución al objetivo principal. Chantaje 2 conserva los 2 turnos de su ficha superior, tras un golpe instantáneo, y el daño recibido no interrumpe su Incapacidad.

- [x] **Reglas del prototipo listas para reutilizar.** La vida enemiga de depuración conserva el cálculo y la división entera documentados en SRS §8 y Revisión 19. La fórmula definitiva y el reparto del residuo quedan para balance. Las invocaciones ocupan casilla y desaparecen si cae su dueño. Esbirros y lobo actúan después. La ficha H21 fija la descarga antes del turno individual del Tecnomante. Sus perfiles de vida, atributos, control y habilidades se definen por ficha.
- [x] **Druida · Componentes con reglas suficientes.** Morder y Rayo Dirigido ya tienen golpe base. Forma de Lobo concede 1 PM al inicio de los turnos propios posteriores en Forma. Bendición de Balance usa la pérdida final de vida como base. Estimular concede puntos de daño equivalentes a la INT del lanzador durante 2 turnos del aliado. Las magnitudes definitivas figuran por ID en el bloque aprobado y el Excel.

### Reglas y fichas aprobadas para el primer combate jugable

Las modificaciones temporales de RES no recalculan la vida máxima ni la vida actual. Si una sola acción elimina a ambos equipos, suma el daño tras mitigación de esa acción por equipo receptor. Pierde el que recibe la suma mayor. Si empatan, pierde el atacante. Cada ficha conserva un turno por ronda aunque cambie de equipo. Para objetivos adicionales sin criterio propio, elegir el candidato válido más cercano al objetivo principal y, en empate, el primero por orden de colocación. Depuración conserva su cálculo y reparto actuales.

Bardo es una clase de apoyo con bonificaciones y sanación. Recibe una primera especialización al crear la ficha, con su kit inicial. Selecciona las otras dos en los niveles 6 y 11, como las demás clases. Conserva el máximo de 15 habilidades. Usa su rol propio y puede representarse como Healer en enumeraciones que no tengan el rol Bardo.

#### Bandido

- **A10 Puntos Débiles.** Añades 20 % del daño base por cada estado negativo activo en el objetivo antes del golpe, incluidos los periódicos.
- **A20 Trampa Explosiva.** Colocas una trampa. Cuando un enemigo cruza el radio, inflige daño a todos los enemigos dentro del área. Duplica los bonos positivos de Fijar y Puntos Débiles por víctima y conserva la penalización normal de Fijar contra los no marcados.
- **A22 Apuñalar 3.** Apuñalas a un enemigo. Duplica el porcentaje de Puntos Débiles aplicado a este golpe. Reemplaza a Apuñalar 2.
- **A25 Degollar.** Atacas al cuello. Si el objetivo tiene menos del 25 % de vida máxima antes del golpe, aumentas 50 % el daño base. Triplicas el porcentaje de Puntos Débiles y sumas ambos aumentos sobre la misma base.
- **A31 Tirria.** Infliges 20 % más de daño al último enemigo que te hizo perder vida con un golpe directo. Tu selección directa admite Largo. Tus habilidades escalan con INT, ganas INT igual al 75 % de tu DEX y tus habilidades Lacerantes pasan a Mágicas.
- **A33 Engatusar.** Embelesas a un enemigo durante 1 turno. Si aún no actuó en la ronda, actúa justo después de ti. Conserva su límite de un turno por ronda y cuenta para tu equipo durante el efecto. Si caes, se rompe el control.
- **A35 Lengua Afilada.** Infliges daño Psicológico al objetivo principal y a los enemigos adyacentes. Tras el golpe, ejecutas solo al objetivo principal si queda al 10 % de vida o menos, o al 5 % si es élite. No ejecuta jefes.

#### Druida base y Amanecer

- **D3 Morder.** Muerdes a un enemigo e infliges daño Lacerante instantáneo. Si ya tiene Sangrado, añades 50 % al daño base.
- **D5 Tacto Espinoso.** Cubres al enemigo con vides por 2 turnos de esa ficha. Cada PM que gaste voluntariamente le causa daño Natural igual a tu INT.
- **D10 Bendición de Balance.** Durante 1 turno de cada aliado bendecido, recupera como sanación 25 % de la vida que efectivamente pierdan sus víctimas.
- **D21 Tranquilizar.** Aplicas Silencio durante 1 turno más 1 por cada estado negativo ya activo en el objetivo, incluidos los periódicos.
- **D22 Estimular.** Durante 2 turnos del aliado, añades tantos puntos a su daño y a su RES como tu INT. La RES temporal no recalcula la vida.
- **D25 Bendición de la Naturaleza.** Mientras tengas esta pasiva, mejoras 25 % la sanación base. Al inicio de tu turno curas a cada aliado en radio 1 por INT × 0,5 de sanación base.

#### Forma de Lobo y Guardián Lupino

- **D11 Forma de Lobo.** Por 1 PA tomas Forma de Lobo. En tu turno puedes salir por 0 PA. En Forma puedes usar D12–D15 y las habilidades de Guardián Lupino. Al inicio de los turnos siguientes en Forma ganas 1 PM.
- **D12 Rugido.** Provocas a los enemigos en radio 1 durante 1 turno de cada ficha afectada. Requiere Forma de Lobo.
- **D13 Frenesí.** En Forma de Lobo, preparas tu siguiente golpe instantáneo para añadir 50 % a su daño base. Se consume al ejecutarlo.
- **D14 Compañero Animal.** Invocas un lobo en una casilla libre Cercana. Tiene 25 % de tu vida máxima, 1 PM y un ataque Cercano de STR del invocador × 0,5. Actúa después de ti en tu turno. Solo puedes mantener un lobo activo.
- **D26 Rugido 2.** Provocas a los enemigos en radio 2 durante 1 turno de cada ficha afectada. Ganas 2 puntos de Resistencia Física durante 1 turno propio. Reemplaza a Rugido.
- **D27 Piel Gruesa.** Mientras estás en Forma de Lobo ganas 2 puntos de Resistencia Física y tus ataques infligen 20 % más de daño base.
- **D28 Mordedura Feroz.** Pagas 10 % de tu vida actual. Infliges daño Físico instantáneo igual al 25 % de tu vida máxima.
- **D29 Defensa de la Manada.** En Forma, por 1 PA defensivo compensas el 50 % del daño compensable de un golpe contra un aliado Cercano. Recibes esa cantidad como un impacto Físico nuevo que usa tu Resistencia Física.
- **D30 Control de Instintos.** Tu Forma de Lobo es permanente y vuelves a poder usar tus habilidades heredadas. Ganas 2 puntos de Resistencia Física, recibes 20 % más de sanación y añades a tu daño tantos puntos como tu INT.

#### Crepúsculo y Tormentas

- **D16 Toque Crepuscular.** Golpeas a un enemigo Cercano con daño Lacerante y recuperas 25 % de la vida que pierda tras las defensas.
- **D17 Sed de Sangre.** Aumentas 10 puntos porcentuales el robo de vida de tus habilidades.
- **D18 Sacrificio.** Pagas 20 % de tu vida actual. Tus golpes infligen 30 % más de daño base durante 2 turnos propios.
- **D19 Explosión Oscura.** Infliges daño Físico a un enemigo a alcance Largo y recuperas 25 % de la vida que pierda tras las defensas.
- **D20 Maldición del Bosque.** Aplicas Sangrado a un enemigo a alcance Largo durante 3 turnos de la ficha afectada. Cada pulso inflige daño Lacerante de STR × 1.
- **D32 Vientos Cortantes.** Tus efectos de daño periódico infligen un 25 % más de daño base.
- **D33 Rayo Dirigido.** Infliges daño Divino instantáneo a un enemigo a alcance Largo. Añades 10 % del daño base por cada estado negativo activo antes del golpe.
- **D34 Nube de Tormenta.** Creas una zona Cercana que sigue a tu objetivo e inflige daño periódico a todos los enemigos dentro.
- **D35 Ira de la Tormenta.** Por 0 PA preparas tu siguiente habilidad periódica. Añade un segundo enemigo válido, el más cercano al principal. Si no existe, aumenta 25 % el daño base periódico. La preparación se consume al ejecutar la habilidad.

- [x] **Mártir y Guía del Alma.** Incorporar S21–S30 al Excel. S30 elige como segundo objetivo al otro aliado herido a alcance Largo con la menor proporción de vida. En empate usa el orden de colocación. Si no hay otro aliado herido válido, la mitad de la sobresanación de la cura principal se aplica como escudo de 1 turno de esa ficha. La selección secundaria y el escudo son independientes del consumo de almas.

- [x] **Invocador de Esbirros.** Orden de caza incluye Cacería coordinada. Relevo repone la vida, añade un 10 % de daño base por carga y requiere dos turnos completados en campo, con un máximo de cinco relevos. Deflagración sacrifica a todas las invocaciones propias, incluida Luz tutelar, evalúa la presa y la cercanía antes de retirarlos y añade un 15 % de daño base por carga de Relevo, además del bono general y de Cacería coordinada si aplica.

- [x] **Tecnomante y Archimago.** H21 descarga antes del turno individual del dueño, desde el primer turno posterior al despliegue, y termina de resolver su ataque antes de que el Tecnomante actúe. H30 Convergencia pasa al nivel 13 y H28 Compresión temporal al nivel 15. Se conservan ambos IDs. Las 35 fichas de Hechicero ya figuran en Excel con sus efectos, estados y modificaciones.

### Revisión de diseño antes del código

La auditoría del 29 de diciembre cotejó el Excel, las reglas, el glosario, Mecánicas, Seguimiento, el SDS y la matriz del SRS. Se actualizaron las figuras de ronda, trampas, victoria y ramas, y se identificó la vista histórica de reacciones. La tabla registra las decisiones incorporadas al Excel. [Temporal diseño habilidades](Temporal_diseno_habilidades.md) queda disponible para futuras propuestas.

| Ficha | Decisión vigente del 29 de diciembre |
| --- | --- |
| H24 · Bobina de dispersión | El radio 2 pertenece a la torre. Al inicio del turno del Tecnomante, si conserva el escudo de Aislamiento, el Tecnomante inflige INT × 0,33 a los enemigos en radio 1 desde su casilla. |
| H25 · Autodestrucción | Exige dos activaciones completadas de la misma torre. Usa su radio de pulso vigente al explotar. |
| H28 y H35 · Daño restante | Proyectar los pulsos restantes con los bonos vigentes al lanzar. A esa suma se aplica 150 % con H28 o 25 % con H35, antes de mitigar el nuevo impacto. H28 consume los periódicos y H35 los conserva. |
| H33 · Contagio | Prioridad por turnos restantes, luego mayor daño base por pulso y por último menor ID numérico. |
| H34 · Dolor distribuido | Fijar pares directos al lanzar. Cada pareja recibe una sola réplica por pérdida de vida. El impacto Psicológico equivale al 30 % de la vida efectivamente perdida, se mitiga en el receptor y termina allí. |
| D4 · Reñir | Cuesta 1 PA, silencia durante 1 turno y tiene 1 turno propio completo de enfriamiento. |

La fórmula definitiva de vida enemiga y el reparto del residuo quedan para balance. Depuración conserva su cálculo actual.

L23 (Absorber Daño) usa el área de control vigente del Centinela. Se retiró la marca de radio pendiente porque la defensa consulta esa área en el momento de intervenir. Los límites, activación y magnitudes aprobados para las defensas se consultan por ID en el Excel.

### Decisiones para cerrar fichas y reglas comunes

| Caso | Conflicto o dato por decidir |
| --- | --- |
| **R4 · Fuera del alcance inmediato** | El redondeo de los modificadores de exploración se decide cuando vuelvan las tiradas. La presentación, campaña, inventario y red siguen en sus secciones de planificación. |

### Prioridad para cerrar diseño y habilitar código

1. Usar las reglas aprobadas para orden de turnos, selección automática y defensas rápidas como criterios de aceptación.
2. En paralelo con la revisión de fichas, adaptar el importador a los encabezados vigentes y validar una exportación separada. Una ficha queda habilitada cuando sus datos y efectos están completos y sus referencias son válidas. El catálogo de la partida debe conservarse hasta validar la exportación.
3. Migrar primero las fichas ya definidas y probarlas por grupos de efectos. Las ramas incompletas pueden incorporarse después con el mismo importador y los mismos módulos, a medida que se complete su diseño.

| Clase | Fichas escritas | Definidas en el Excel | Pendientes o en rediseño |
| --- | ---: | ---: | ---: |
| Bandido | 35 | 35 | 0 |
| Druida | 35 | 35 | 0 |
| Luchador | 35 | 35 | 0 |
| Sacerdote | 35 | 35 | 0 |
| Hechicero | 35 | 35 | 0 |

El Excel contiene 175 fichas. Las 175 fichas tienen estado de diseño Definida. Se cotejaron la duración y el enfriamiento de D4 y las seis fichas de Hechicero con sus efectos por ID. La migración del catálogo requiere adaptar el exportador al encabezado actual y verificar el ataque previo de H21. Esta fase verificó los IDs y las referencias del Excel y revisó los documentos en PDF. El exportador se detiene al encontrar los encabezados actuales de Bandido, que ya no incluyen Usos ni Restricción. Las 58 comprobaciones aisladas pasan sobre el catálogo vigente. Las fichas de Hechicero y su pulso previo quedan por comprobar en Unity con el catálogo migrado.

### Correcciones que pueden cerrarse sin decidir valores nuevos

- [x] **Parálisis y Congelante.** Verificada la regla común de Parálisis en el validador y el consumo de Aturdimiento al final aun perdiendo el turno, con 58 comprobaciones aisladas. Falta comprobar el nuevo armado y radio en partida.
- [x] **Artista del Miedo y Guerrero Divino.** Confirmado RDPS y alcance largo como perfil de Artista del Miedo, y objetivo múltiple como perfil de Guerrero Divino en Clases. A35 aplica daño en área y reserva la ejecución al objetivo principal.
- [x] **Repetido.** Corregido el inicio del rango HRETO a la fila 4 para incluir Asesino. Validado el valor relativo de los dos grupos vigentes.
- [x] **Sincronización directa.** A13.01 y A28.01 conservan los 2 turnos de sus fichas. A35.02 excluye jefes.
- [x] **Operaciones por ID.** Escabullirse registra la limpieza en A24.01 y el aumento de 2 PM en A24.02. A5.02 aplica al mismo golpe de Rematar un +50 % de su daño base si el enemigo tiene como máximo la mitad de su vida al iniciar el golpe. A15 y A32 ya están sincronizadas por ID.
- [ ] **Integrar Rematar y Escabullirse en Unity.** Verificar el umbral inclusivo de A5 y el cierre de movimiento con A24. Rematar suma su bono propio al de A10.
- [x] **Coherencia del estado de diseño.** Sincronizar las fichas con sus efectos pendientes o en rediseño. Envenenar, Envenenar 2 y Sigilo conservan sus efectos definidos. En Tirria se distinguen la escala, la conversión de atributo y de tipo ya fijadas de las decisiones aún abiertas.
- [ ] **Separar diseño de habilitación.** Adaptar el importador por encabezado, validar el catálogo de comprobación y las referencias antes de sustituir el catálogo vigente, ejecutar pruebas aisladas y preparar la prueba de Play Mode.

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
