# HexCombat · Diagramas de V2

Para entender una partida, empieza por [el turno de una ficha](uml-recursos.png). Para localizar dónde cambiar una regla, empieza por [los componentes del combate](c4-componentes.png). El [archivo editable](HexCombat_V2.drawio) contiene las 14 vistas, una por pestaña.

## Arquitectura · C4

El [SRS, §§4 y 6](../SRS_v3.docx) reúne los tres niveles. Cada vista amplía una parte de la anterior. El borde discontinuo delimita el sistema o la aplicación que se describe.

1. [Contexto](c4-contexto.png). Quién juega, quién configura las pruebas y por qué la IA no es un servicio externo.
2. [Contenedores](c4-contenedores.png). Qué lee [el importador](../../../Tools/import_abilities.py), qué carga Unity y qué persiste en PlayerPrefs. También en [SDS §6](../SDS_v2.docx).
3. [Componentes](c4-componentes.png). Cómo [CombatSession](../../../Assets/A_Code/Combat/CombatSession.cs) coordina los turnos, el movimiento, los efectos y la interfaz. La tabla del SRS detalla los módulos auxiliares.

## Partida · UML

En los diagramas de actividad y estados, el punto negro marca el inicio y el círculo doble, el final del flujo ilustrado. Los corchetes indican condiciones. Las flechas de una secuencia se leen de arriba abajo.

- [Navegación](uml-navegacion.png) · [SDS §2](../SDS_v2.docx). Estados de la interfaz desde Inicio hasta Victoria.
- [PM y PA](uml-recursos.png) · [Glosario, «Área de control»](../HexCombat_Glosario_v2.docx). Dos recorridos del movimiento ordinario. La ficha A4 regula el uso inmediato del PM de Amago.
- [Ronda y turnos](uml-ronda.png) · [GDD §5](../GDD_v2.docx). Bloques, inicio de turno y descuento de duración. La torreta H21 descarga antes de empezar el turno individual del Tecnomante.
- [Ronda y defensa del Tanque](uml-ronda-defensa.png) · [GDD §5](../GDD_v2.docx) y [SRS §7.3](../SRS_v3.docx). Secuencia en dos fragmentos. Los bloques `loop` recorren los turnos individuales y los Tanques elegibles. `ref` amplía la acción enemiga y `alt` permite añadir alternativas de defensa. `opt` marca la devolución del control al atacante si puede seguir actuando.
- [Marcha y salto](uml-ruta.png) · [GDD §§6–7](../GDD_v2.docx). El coste de una ruta y las casillas que se comprueban son cosas distintas. Véase [MoveValidator](../../../Assets/A_Code/Combat/MoveValidator.cs).
- [Mitigación](uml-mitigacion.png) · [GDD §11](../GDD_v2.docx). Elección de una resistencia y redondeo, con [ejemplos numéricos](../Revision_documental.md#ejemplos-de-comprobación).
- [Estados de una trampa](uml-trampa.png) · [GDD §12](../GDD_v2.docx). Colocación, armado al inicio del siguiente turno del dueño, excepción inmediata de Maestro Trampero y revelación al activarse.
- [Secuencia de reacciones](uml-reacciones.png) · [SRS §7.3](../SRS_v3.docx). `opt` indica una ventana condicional; `loop`, la revisión de cada Tanque. Esta vista conserva la ventana de Amago del prototipo anterior. En diseño A4 se usa entre acciones de cualquier turno y exige gastar el recurso de inmediato.
- [Clases del registro de impactos](uml-impactos.png) · [Seguimiento §7](../Seguimiento_de_cambios_v2.docx). Qué conserva [ActionResolution](../../../Assets/A_Code/Combat/ActionResolution.cs) para compensación, contragolpe y desempate.
- [Victoria](uml-victoria.png) · [GDD §13](../GDD_v2.docx). Cierre de respuestas, retirada de invocaciones y desempate entre las dos últimas fichas. Se suma el daño tras mitigación de la acción por equipo receptor. En empate pierde el equipo atacante.
- [Herencia de clases](uml-ramas.png) · [Mecánicas, «Árbol»](../Mecanicas_Clases_v2.docx). Generalización de las ramas de diseño, no herencia de clases C#. El Bardo recibe una especialización con el kit inicial y elige las siguientes en niveles 6 y 11.

## Cómo actualizar una vista

Abre `HexCombat_V2.drawio` en diagrams.net y edita la pestaña correspondiente. Exporta solo esa página como PNG con fondo blanco y el mismo nombre de archivo. Los Markdown usan los PNG por referencia. Word conserva copias incrustadas: utiliza **Cambiar imagen** en los documentos indicados y revisa el pie y el texto alternativo. La vista de contenedores aparece en dos documentos.

El GDD fija las reglas. El SRS describe los requisitos. [Notas y planes](../Notas_Planes_v2.md) y Seguimiento separan los cambios implementados de las pruebas y decisiones pendientes.
