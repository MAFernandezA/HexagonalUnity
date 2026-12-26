# Colores actuales para unificar

Esta lista recoge los colores que el código usa hoy. Los de clase y los de calidad de objeto vienen de `ColoresClase.png` y `Calidades.png`. El resto los definió el código y todavía no siguen esa paleta.

Los valores hexadecimales salen de redondear el color de Unity a 0-255.

## Paleta de clase del diseño

| Clase | Hex | RGB |
| --- | --- | --- |
| Druida | `#FF7C0A` | 255, 124, 10 |
| Hechicero | `#3FC7EB` | 63, 199, 235 |
| Bardo | `#00FF98` | 0, 255, 152 |
| Sacerdote | `#F48CBA` | 244, 140, 186 |
| Bandido | `#FFF468` | 255, 244, 104 |
| Luchador | `#C69B6D` | 198, 155, 109 |

## Paleta de calidad del diseño

De izquierda a derecha en `Calidades.png`:

| Orden | Hex |
| --- | --- |
| 1 | `#9D9D9D` |
| 2 | `#FFFFFF` |
| 3 | `#1EFF00` |
| 4 | `#0070DD` |
| 5 | `#A335EE` |
| 6 | `#FF8000` |
| 7 | `#E6CC80` |
| 8 | `#00CCFF` |

Esos hex coinciden con la escala habitual de calidad de objeto: pobre, común, poco común, raro, épico, legendario, artefacto y reliquia. El código todavía no pinta objetos.

## Colores de clase que usa el código

Están en `PieceColors`, dentro de `MatchSetup.cs`. Coinciden con la paleta de diseño.

| Clase | Código actual | Diseño |
| --- | --- | --- |
| Druida | `#FF7C0A` | `#FF7C0A` |
| Hechicero | `#3FC7EB` | `#3FC7EB` |
| Bardo | `#00FF98` | `#00FF98` |
| Sacerdote | `#F48CBA` | `#F48CBA` |
| Bandido | `#FFF468` | `#FFF468` |
| Luchador | `#C69B6D` | `#C69B6D` |
| Sin clase | `#BFBFBF` | — |

El equipo 2 oscurece el color de clase mezclándolo un 42% con `#2E0D14`. La ficha activa lo aclara un 38% hacia blanco. La muestra de la depuración oscurece ese color un 28% hacia negro.

## Tablero

| Uso | Hex | Alpha | Dónde |
| --- | --- | --- | --- |
| Resaltado de movimiento | `#1AC7F2` | 0.58 | `BoardLook.MoveHighlight` |
| Movimiento dentro de control enemigo | `#FF6B14` | 0.62 | `BoardLook.ControlHighlight` |
| Hilo de recorrido | `#0D0F17` | 0.96 | `BoardLook.PathLine` |
| Flecha de objetivo | `#E31C24` | 1 | `BoardLook.TargetArrow` |
| Número de daño | `#F55247` | 1 | `BoardLook.DamageText` |
| Número de curación | `#61E07A` | 1 | `BoardLook.HealText` |
| Relleno de casilla neutral | `#DBDEE3` | 1 | `BoardLook.NeutralFill` |
| Borde de casilla neutral | `#9EA3AD` | 1 | `BoardLook.NeutralEdge` |
| Ficha derrotada | `#404040` | 0.45 | `HexPiece.SetDefeated` |
| Círculo de trampa | `#B81F29` | 1 | `TrapMarkers` |
| Borde del círculo de trampa | `#FAEDC7` | variable | `TrapMarkers` |

Las casillas de equipo siguen usando el sprite original del mapa. El código no les asignó un color nuevo.

## Habilidades y estados

Los botones de habilidad usan un solo color, `#29384C`. No hay un color por habilidad.

Las cajas de estado toman el color del tipo de efecto. Si el estado no tiene tipo, un estado positivo usa el dorado de respaldo y cualquier otro usa el gris de respaldo. Veneno se muestra con el color de Químico, porque el tipo Veneno cuenta como Químico.

| Tipo | Relleno | Borde |
| --- | --- | --- |
| Físico | `#FF6B6B` | `#D14747` |
| Mágico | `#3373FF` | `#1F4CC7` |
| Fuego | `#FF591F` | `#D13814` |
| Gélido | `#C7C7CC` | `#9499A3` |
| Lacerante | `#8C1F24` | `#BD3D3D` |
| Químico | `#FFE033` | `#D6B21A` |
| Veneno, en su asset | `#FFE033` | `#D6B21A` |
| Natural | `#38B847` | `#1F852E` |
| Divino | `#40D1FF` | `#1F9ED6` |
| Psicológico | `#9E52DB` | `#7533AD` |
| Pasivo | `#8C8C94` | `#61616B` |
| Estado positivo sin tipo | `#DBBD47` | `#AD8F29` |
| Estado sin tipo | `#6B7080` | `#474C5C` |

Los estados no tienen color propio. Bendición, Inspiración y el resto se pintan con el tipo de la habilidad que los aplicó, o con el respaldo si no hay tipo.

## Botones y paneles

| Uso | Hex |
| --- | --- |
| Fondo del menú | `#0D0F14` |
| Barra de navegación y franja inferior del HUD | `#12141C` |
| Panel de turno y de registro | `#141A24` |
| Panel del equipo 1 | `#172438` |
| Panel del equipo 2 | `#381A1A` |
| Sección de habilidades, pasivas, reacciones, apoyo y acciones | `#1A1F29` |
| Botón de habilidad | `#29384C` |
| Botón de reacción | `#473329` |
| Botón de apoyo | `#294742` |
| Terminar turno, Jugar, Continuar y Empezar combate | `#386B4C` |
| Tanque toma el turno (botón del prototipo pendiente de retirar) | `#334761` |
| Cambiar de equipo | `#473D29` |
| Habilidad armada y opción seleccionada | `#B88F2E` en el HUD, `#B8942E` en el menú |
| Botón inactivo del HUD | `#1F2126` |
| Ficha del equipo en el HUD | `#14171F` |
| Ficha elegida | `#2E3829` |
| Barra de vida | `#479E52` |
| Fondo de la barra de vida | `#1F2429` |
| Botón Ver stats | `#38475C` |
| Texto del HUD | `#D1D6E0` |
| Título de sección | `#C7D1E0` |
| Botón Guía | `#2E3D57` |
| Botón Ajustes | `#2E3342` |
| Botón Salir y Menú principal | `#472929` |
| Botón inactivo del menú | `#292E38` |
| Silencio activado | `#753833` |
| Silencio desactivado | `#2E473D` |
| Pista del volumen | `#242933` |
| Velo de pausa | `#080A0F` |
| Velo del menú | `#0A0D12` |
| Botón de depuración | `#333842` |
| Fila de depuración | `#242933` |
| Clase bloqueada | `#1F1F24` |

Al pasar el cursor, el botón se aclara un 22% hacia blanco. Al pulsarlo, se oscurece un 28% hacia negro.

## Ilustraciones de la guía

| Uso | Hex |
| --- | --- |
| Paso de caminar | `#335775` |
| Paso de habilidad | `#755729` |
| Equipo 1 | `#294775` |
| Equipo 2 | `#752E2E` |
| Nueva ronda | `#474733` |
| Clase base | `#334761` |
| Especialización | `#3D5247` |
| Subespecialización | `#5C472E` |
| Daño físico | `#663D29` |
| Daño mágico | `#383D75` |
| Veneno | `#385C38` |
| Mover | `#335747` |
| Siguiente | `#385247` |
