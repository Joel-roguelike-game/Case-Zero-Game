# CONTEXT.md

## 1. Visión del juego

Roguelike de acción top-down 2D desarrollado en Unity con C#. Su core es la evolución de armas a mitad de run: las evoluciones existen, pero aún no se consiguen jugando.

Documentos del proyecto:
- DESIGN.md: qué debe ser el juego, diferencias con el código, propuestas y decisiones pendientes.
- CONTEXT.md: estado actual y normas de trabajo.
- ARCHITECTURE.md: cómo funciona el código y su deuda técnica.
- TASKS.md: tareas, roadmap, decisiones pendientes y registro de sesiones.
- ESTUDIO.md: guía para aprender cómo se hicieron los últimos cambios.
- CLAUDE.md: normas de cada sesión para Claude.

El juego se centra en el combate contra diferentes tipos de enemigos, priorizando:
- Combate dinámico y técnico.
- Movimiento preciso.
- Dash con invulnerabilidad (i-frames).
- Parry con recompensa por ejecución correcta.
- Sistema de estabilidad y rotura de postura.
- Armas cuerpo a cuerpo y a distancia.
- Builds basadas en estadísticas, clases, armas y pasivas.
- Enemigos con comportamientos y roles diferenciados.

La intención es construir una experiencia de acción con profundidad mecánica y posibilidades de progresión.

## 2. Bucle principal previsto

1. El jugador entra en una sala.
2. Se enfrenta a diferentes tipos de enemigos.
3. Utiliza movimiento, dash y parry para sobrevivir.
4. Combate mediante armas melee y ranged.
5. Gestiona munición y estadísticas.
6. Derrota enemigos y obtiene recompensas.
7. Mejora sus estadísticas, armas y habilidades.
8. Avanza hacia nuevos encuentros y desafíos.

NOTA: Se puede avanzar de sala en sala, recuperar focus y munición, subir de nivel, elegir pistas de nivel y clave, y conseguir objetos. Un herrero evoluciona las armas en las salas de descanso.

## 3. Estado actual del proyecto

### Implementado

**Jugador**
- Movimiento con Rigidbody2D.
- Restricción a los límites de la sala.
- Dash direccional con cooldown.
- Invulnerabilidad durante el dash.
- Parry con ventana de invulnerabilidad. Cada ataque bloqueado cuenta una sola vez.
- Invulnerabilidades de daño, dash, parry y habilidades independientes entre sí.
- Reducción temporal de velocidad durante el parry.
- Sistema de vida.
- Invulnerabilidad tras recibir daño.
- Parpadeo visual al recibir daño.
- Inputs mediante Unity Input System.
- Stamina con regeneración: melee cuesta 15 entre la cadencia del arma, dash 20 y parry 30.
- 3 pociones curativas (Q), que recarga gratis el doctor de las salas de descanso.
- Regeneración de vida y robo de vida (a 0 por defecto en todas las clases).

**Clases y habilidades**
- Levee, Xeno, Blade, Caela y Zhex, cada una con pasiva y activa.
- Activación de la pasiva al cargar la clase.
- Limpieza de pasiva y activa al cambiar de clase o destruir al jugador, para poder recargar la escena.
- Focus y cooldown en las habilidades activas.
- Cooldowns de habilidades gestionados desde PlayerStats.

**Combate**
- Ataques melee hacia el ratón, en cono o en estocada según el arma, que golpean a todos los enemigos que tocan.
- 10 evoluciones de armas, cada una con su pasiva. Todavía solo se equipan con las teclas de prueba.
- Quemadura y sangrado: un daño por segundo, con números de su color.
- Ataques ranged mediante proyectiles.
- Escopeta con múltiples proyectiles.
- Precisión por arma: se pierde al disparar seguido y se recupera al parar.
- Hitbox visible en los golpes cuerpo a cuerpo.
- Sistema de cadencia de ataque.
- Munición para armas a distancia.
- Daño plano y porcentual.
- Probabilidad y multiplicador de crítico.
- Multiplicadores de parry y rotura de estabilidad.
- Eventos de combate (CombatEvents) que conectan ataques, parry y dash con las habilidades.

**Enemigos**
- Bruiser: persecución y golpe canalizado. Si falla, se queda quieto.
- Shooter: persecución y disparos. De cerca golpea y se aleja.
- Squishy: guarda la distancia y embiste. Si falla, se queda quieto.
- Trapper: persecución, charcos tóxicos y golpe canalizado.
- Necromancer: invocación de enemigos y golpe canalizado.
- Kamikaze: huye, corre hacia el jugador y explota, y daña también a los enemigos.
- Fallen Gladiator, Fallen Guardian y Fallen Divinity, de los Ángeles Caídos. Solo salen con Obsesión I, II y III.
- Todos: daño por contacto y 1,5 s sin atacar tras hacer daño al jugador.
- Abomination: embestida y ataque AOE.
- Primer jefe, Ángel Caído: Nhoi, con cinco ataques, cuatro umbrales de vida y barra propia.
- Segundo jefe, Ángel Fantasmal: Whus, con cinco ataques propios. Sale en el piso 4.
- Tercer jefe, Soberano: Rhak, con cinco ataques propios. Sale en el piso 6.
- Cuarto jefe, Primordial Ascendido: Phel, con siete ataques propios y su sala. Sale en el piso 8. El arte de los cuatro es provisional (IA).

**Sistemas generales**
- Salas de combate (2 o 3 oleadas grandes, 3 o 4 con maletín) y de supervivencia (contador), con aviso en el suelo antes de cada enemigo. Los enemigos salen en grupos pensados. 8 formas de sala, con muros y sitios fijos para las cajas.
- Escena del crimen: 25 enemigos dormidos que despiertan por grupos, a oscuras a más de 8 del jugador, en 2 salas de 56 x 42, una vez por piso desde el 2.
- Lobby, donde se puede cambiar de personaje, y sala inicial, con el tablón del Peligro: la run empieza al pasar de uno a otra. En la puerta se elige la primera facción, o "Aleatoria", que da un 25 % más de conocimiento. Solo están abiertos los Ángeles Caídos.
- Peligro, de I a V: se elige en el tablón de la sala inicial y cambia vida, daño, velocidad y ataques de los enemigos, y el conocimiento. Completar la run da la medalla que abre el siguiente a ese personaje. Provisional.
- Obsesión: tras cada jefe se sigue contra la misma facción o se cambia, al usar la puerta que baja de piso. Seguir da más experiencia, desventajas y enemigos propios, hasta el nivel III. Mientras no haya otra facción, cambiar vuelve a empezar por Nhoi.
- Sala de descanso al empezar cada piso desde el 2, y otra antes del último jefe, con un doctor, un maletín y un vendedor de munición, pistas y 3 objetos.
- Maletines con oro y un objeto: en los descansos, tras cada jefe y, al azar, en salas normales, que entonces son más duras. Salen delante de las puertas, que no dejan pasar hasta abrirlos. Una puerta puede llevar a un despacho, sin enemigos.
- 46 objetos en 5 rarezas, 26 con pasiva. Se llevan 6, y se pueden cambiar por los del suelo. Con iconos provisionales.
- 8 pisos de 6 a 8 salas, con un jefe al final de los pares y una supervivencia mejorada al final de los impares. Tras el último jefe se completa la run.
- Herrero en las salas de descanso, solo cuando se puede evolucionar un arma: una desde el piso 3 y el nivel 10, y otra desde el piso 6 y el nivel 20.
- Paso entre salas eligiendo entre 1 y 3 puertas de la pared superior, de tipos distintos. A la última sala del piso y a las de descanso lleva una sola.
- Menús que tapan el juego, todos con el mismo aspecto. El nuevo, pendiente de probar.
- Interacción con Espacio para puertas, vendedor, doctor, herrero y cambio de personaje.
- Focus al herir y matar enemigos, salvo a los invocados. Cada sala reparte de 100 a 150 entre los suyos. Los jefes dan más.
- Los enemigos se apartan entre sí para no solaparse, y un destello amarillo avisa de sus golpes, embestidas y disparos.
- Munición que sueltan a veces los enemigos.
- Bloques destruibles que a veces aparecen junto a las paredes de las salas y pueden soltar munición, oro, las dos cosas o nada.
- Oro de la run: sale de cajas y de algunos enemigos, y se pierde al terminar. Se gasta en munición y en cambiar cartas.
- Estadísticas al terminar la run, por muerte o desde la pausa. El oro conseguido se convierte en conocimiento.
- 3 archivos de guardado, con el tiempo jugado y la moneda permanente. Aún no se puede gastar.
- Tiempo, bajas, sala actual y moneda ganada en el menú de pausa.
- Estadísticas mediante ScriptableObjects.
- Estadísticas runtime mediante StatValue, con modificadores identificados por origen.
- Nivel de enemigos y jefes según el piso, con 1 nivel de diferencia como máximo dentro de una sala y con vida, daño y estabilidad escalados.
- Experiencia al matar y subida de nivel del jugador, hasta el 30: más vida y daño.
- Pistas de nivel: al completar la sala se elige una mejora entre 3 por cada nivel subido, con 5 rarezas. Las cartas se pueden cambiar por oro.
- Pistas clave: al terminar los pisos impares se elige una mejora de la pasiva o de la activa, 4 por run.
- Sistema de estabilidad, con relleno progresivo tras la rotura.
- Aturdimiento de los enemigos normales al romperles la estabilidad (2 s) o al bloquearlos con un parry (1 s).
- Sistema de muerte de enemigos.
- Textos de daño acumulativos.
- Barras de vida y estabilidad y nivel sobre los enemigos golpeados, con señal visual de estabilidad rota y de parry.
- HUD del jugador: vida, stamina, focus (con el sobrante sobre el coste), nivel, experiencia, oro (en el lobby, conocimiento), munición, pociones y cooldown de la activa.
- Borde rojo en la pantalla, más intenso cuanta menos vida queda.
- Doble daño a la estabilidad en el golpe posterior a un parry.
- Barra de la pasiva sobre los huecos de objetos, para las 5 clases.
- Panel de estadísticas del jugador en tiempo real, con TAB.
- Huecos de los objetos, panel con sus datos al poner el ratón encima, y ventajas y desventajas con su tiempo.
- Objetivo actual de cada sala.
- Salas con su propio tamaño y muros que los enemigos rodean y el jugador no puede romper. De momento, solo la de Phel.
- Muerte del jugador y vuelta al lobby.
- Menú principal, elección de personaje con 12 huecos (5 ocupados), ficha extendida o resumida de cada uno, marcas de prueba, tutorial, configuración básica, teclas reasignables, pausa y pantalla de muerte.
- Todos los textos en archivos por idioma, con selector de español e inglés en la configuración. El inglés está sin escribir: sale en español.
- Cámara ortográfica con límites de sala y zoom adaptado a la ventana.
- Cámara lenta durante parry exitoso.
- CombatDebug (temporal): comprueba en consola el menú, la elección de personaje, la pausa, la muerte del jugador, la precisión, los golpes enemigos, las armas melee base, las 10 evoluciones, el jefe Nhoi, los bloques con munición, el oro, el guardado, la activa de Levee, el focus, las salas, el lobby, las puertas, el vendedor, el HUD, los niveles, las pistas de nivel y clave, los objetos, los maletines, el herrero, los enemigos en grupo y sus avisos, las pociones, los cooldowns, el aturdimiento, las habilidades de Levee, Xeno, Caela y Zhex, la barra de la pasiva, el borde rojo y que los enemigos muertos no actúen. Las pruebas de arte las decide Joel a ojo: Enter si se ve bien, Retroceso para repetir. F1 abre un menú que prepara cada prueba, agrupadas por apartados, y F2 pasa a la siguiente. F3 y F4 cambian de arma. Solo funciona en el editor.

### Parcialmente implementado / preparado

- Sistema de progresión y builds: hay niveles, pistas de nivel, pistas clave y objetos, pero no pistas de pacto.

Estos elementos tienen estructuras de datos o código, pero no su funcionalidad completa.

### Pendiente de implementar o completar

- Tipo de sala: pacto.
- Más usos del oro.
- Uso de la moneda permanente en el lobby.
- Resto de la interfaz de usuario.
- Sonido y efectos visuales.
- Desafíos y desbloqueos entre runs (diseño en DESIGN.md, sección 5).
- Balance general de estadísticas y enemigos.
- Resto de jefes y encuentros especiales.
- Señal visual antes de las invocaciones enemigas. Los demás ataques ya la tienen.
- Mejoras de pasiva y activa de cada clase.

Las tareas en curso están en TASKS.md. El orden de fases está aprobado en DESIGN.md, sección 9.

## 4. Convenciones de desarrollo

- Lenguaje: C#.
- Motor: Unity.
- Perspectiva: top-down 2D.
- Física: Rigidbody2D y Collider2D.
- Inputs: Unity Input System.
- Datos configurables: ScriptableObjects.
- Los nombres de clases y variables están en inglés.
- Los comentarios explicativos están principalmente en español.
- Separar datos base de valores runtime.
- Mantener responsabilidades diferenciadas entre estadísticas, combate, movimiento y vida.
- Preferir sistemas reutilizables frente a lógica duplicada.
- Mantener configuraciones de balance accesibles desde el Inspector.
- Ningún texto que lea el jugador va en el código ni en un asset: se escribe en Resources/Texts/es y se pide con Texts.Get("clave"). Las pruebas de CombatDebug sí llevan los suyos en el código (ARCHITECTURE.md, sección 10, Texts).

## 5. Qué no tocar sin analizar antes

1. PlayerAttack y DamageCalculator: todos los ataques del jugador pasan por ellos.
2. DamageContext: datos de daño compartidos por ataques, eventos y habilidades. Es una clase, así que modificarlo afecta a todos los que lo reciben.
3. PlayerStats y StatValue: base del sistema de estadísticas.
4. SOPlayerClass y SOWeapon: fuentes de configuración de clases y armas.
5. PlayerHealth y PlayerMovement: están estrechamente relacionados con dash, parry e invulnerabilidad.
6. EnemyCombat: centraliza daño, estabilidad y parry.
7. EnemyHealth: controla la muerte y desactivación de enemigos.
8. Sistema de parry: depende de la comunicación entre PlayerHealth, EnemyCombat y PlayerAttack.
9. SlowMotionController: modifica variables globales de tiempo.
10. CombatEvents: bus de eventos estático del que dependen las habilidades y los objetos.
11. SOClassPassive y SOClassActive: base de todas las habilidades de clase.

Antes de modificar estos sistemas:
- Analizar todas sus dependencias.
- Mantener compatibilidad con los scripts que los utilizan.
- Evitar cambiar nombres públicos sin revisar referencias.
- No eliminar funcionalidades existentes para simplificar implementaciones.
- No asumir que una estructura preparada implica que la funcionalidad ya está terminada.

## 6. Instrucciones para Claude

Trabajar sobre el código existente, no reconstruir sistemas desde cero sin necesidad.

Antes de proponer modificaciones:
1. Entender el sistema actual.
2. Identificar dependencias.
3. Explicar brevemente el cambio propuesto.
4. Mantener el comportamiento existente salvo que se solicite modificarlo.
5. Proporcionar código completo cuando se soliciten scripts completos.
6. Señalar posibles errores de compilación o incompatibilidades.
7. No inventar funcionalidades que todavía no existen.
8. Consultar DESIGN.md para el comportamiento esperado. Si contradice al código, preguntar antes de corregir.
9. Respetar el alcance aprobado en DESIGN.md, sección 8. No tratar como decidida la sección 10.

Prioridad: estabilidad del código, coherencia entre sistemas y desarrollo incremental.