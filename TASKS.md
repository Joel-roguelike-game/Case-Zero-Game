# TASKS.md

Qué hay que hacer y qué se ha hecho. Una tarea solo pasa a hecha cuando Joel confirma que la ha probado.

## 1. Roadmap

> **Orden aprobado por Joel el 23-12-2026.** Sale de [DESIGN.md](DESIGN.md), sección 9. Los criterios de cierre son una propuesta de Claude.

| Fase | Objetivo | Estado | Terminada cuando |
|---|---|---|---|
| 1. Base estable | Combate y habilidades fiables antes de añadir sistemas | Terminada el 23-12-2026 | Las tareas de "Ahora" y "Siguiente" están probadas con las 4 clases, sin `MAL` ni errores en consola |
| 2. Bucle mínimo | Jugar salas seguidas, morir y volver a empezar | En curso. Hechos el HUD, las barras de los enemigos, la muerte, el reinicio, el menú, la pausa, la precisión, los golpes canalizados, las salas de combate y supervivencia, las puertas, el focus, los bloques con munición y la elección de personaje | Se superan varias salas con oleadas, el HUD muestra vida, stamina, focus y munición, al morir se puede reiniciar, y funcionan la precisión variable y los golpes canalizados |
| 3. Core | Comprobar que evolucionar un arma es divertido | Terminada el 24-12-2026: Joel da el visto bueno al core. 10 evoluciones, que se equipan con F3 y F4 | Una evolución melee y otra a distancia funcionan con una tecla de prueba, y Joel decide si el core convence |
| 4. Progresión | Hacerse más fuerte durante la run | En curso. Experiencia, niveles, pistas de nivel y nivel de los enemigos por piso, hechos. Pistas clave, hechas | Matar da experiencia, y subir de nivel ofrece pistas al terminar la sala |
| 5. Run completa | Una partida de principio a fin | Empezada por el jefe, a petición de Joel. Hechos los 4 jefes de los Ángeles Caídos, los 8 pisos y el final de la run. Objetos, maletines y herrero, hechos. Salas nuevas y escena del crimen, hechas | Se completan los 8 pisos con herrero, objetos y un jefe |
| 6. Contenido | Ampliar lo que ya funciona | Pendiente | El resto de evoluciones previstas y la segunda facción son jugables |

## 2. Ahora

Joel da por buenas todas las pruebas el 30-12-2026, también las del arte provisional, el fondo de los menús y las 4 peleas de jefe. El balance a fondo, cuando el juego esté más completo.

1. **Pendiente de probar, ajustes del 30-12-2026:** oleadas mezcladas desde el piso 4, mitad de firmeza en los 7 enemigos base, parry x2 (Caela, x2,5), disparo deductor con 4 de alcance, un 25 % más de velocidad de ataque en las pistas, Bruiser quieto de 1 a 2,5 s e icono morado del Peligro.
2. **Decidir la curva de vida enemiga:** Joel quiere menos vida al principio y la misma desde el nivel 10 a 12. Propuesta de Claude, por aprobar: x1,278 por nivel hasta el 11, y desde ahí los de ahora.
3. **Medir una run entera:** Joel llegó a Rhak (piso 6) en unos 25 minutos, y le parece bien. Falta saber cuánto dura completa, a qué nivel se acaba y cuántos objetos salen.

**Ejercicio de los sábados (Joel, 30-12-2026).** Cada sábado, lo primero, antes de empezar nada nuevo: un ejercicio que toque un poco todo lo hecho desde el sábado anterior. Sale de los apartados nuevos de ESTUDIO.md. **Siguiente: sábado 2-1-2027.**

### Notas del tester y de Joel (29-12-2026)

Sin programar. Falta decidir cómo se resuelve cada una.

- [ ] **La run es muy larga** (tester). Programado, pendiente de medir: 55 salas más cortas en lugar de 68, unos 35 minutos según el cálculo de Claude. Joel quiere que dure **una media hora**, no una hora, y **mantener los 8 pisos**, porque ya está montado así. Objetivo y cuentas en DESIGN.md, sección 6, "Runs más cortas".
- [ ] **El combate cuerpo a cuerpo se repite** (tester): a veces todo es pegar y echarse para atrás. Joel cree que en principio lo arreglará la IA enemiga (punto 3 de "Siguiente"), pero no está seguro. Hecha, y además atacar frena un 20 %. Volver a preguntarlo cuando lo pruebe.
- [ ] **El conocimiento necesita un uso** (Joel): probablemente el árbol de ventajas del lobby, y más cosas. Ahora se gana y no se puede gastar.
- [ ] **`MAL` suelto en una pelea** (registro del 30-12-2026): "Shooter se acerca a 0,33 y debería parar a 0,60", una sola vez. Puede ser otro enemigo que lo empuja, y no un fallo suyo. Sin mirar.
- [ ] **Más enemigos por sala** (Joel, 30-12-2026): quizá, después de medir la run nueva.
- [ ] **Más formas de sala** (Joel, 30-12-2026): los combates son más cortos y las 5 normales se repetirán. Faltan los dibujos de Joel.

## 3. Siguiente

**Orden aprobado por Joel el 28-12-2026.** Detalle en DESIGN.md, sección 6, "Oleadas y enemigos menos repetitivos":
1. **Portales del lobby y Obsesión.** Hecho.
2. **Los 3 enemigos de los Ángeles Caídos.** Hechos.
3. **Movimiento de Squishy, Shooter y Bruiser,** hecho. Falta algún enemigo base más, que diseña Joel.
4. **Segunda facción con sus 4 jefes.**
5. **Dificultades y medallas.** Primera versión, adelantada por Joel el 30-12-2026. Al final se ajustarán los números.

**Del boceto de personajes de Joel (30-12-2026).** Detalle en DESIGN.md, sección 5, "Lobby" y "Desafíos":
- [ ] **Marcas de cada facción en la ficha:** una por matar a su último jefe, del color del Peligro. La de completar la run ya funciona.
- [ ] **Dibujo del tablón del Peligro.** Ahora es un rectángulo, como el vendedor y el herrero.
- [ ] **Investigación,** de 0 a 40: el nivel del árbol del lobby, que se sube con conocimiento. Joel ya ha dicho qué dará; faltan las ventajas concretas y sus precios.
- [ ] **Personajes bloqueados:** "Bloqueado" en rojo, 3 misiones con barra, tarjeta con fondo rojo al señalarla y ficha que se puede abrir.
- [ ] **Cuentas para las misiones,** en el archivo de guardado: daño total, jefes derrotados por personaje y Peligro, y descensos terminados con un objeto.
- [ ] **Objeto "Figurita de Phel".** Falta su diseño.
- [ ] **Los otros 7 personajes.** Ahora salen como desconocidos.
- [ ] **Fotos de los personajes:** se ponen en el campo `portrait` de cada clase.

Otras:
- Vigilar cuánto dura el jefe del piso 8 con las pistas rebajadas. Si se hace largo, Claude propone bajarle la vida.
- Hoja de oro y Expediente Cero: sin programar hasta que Joel elija su ajuste.

- **Arte provisional del resto** (si a Joel le gusta la prueba): 4 personajes, árboles de Phel, objetos y efectos.
- **Idea de Joel (30-12-2026):** publicarlo gratis, avisando de que el arte está hecho con IA. Claude propone una primera versión con una sola facción.

- Ideas de Claude, sin hacer: ver las pistas clave conseguidas en la pausa.

## 4. Más adelante

**Fase 4**
- Ajustar los números de la progresión jugando. Todos están en `Resources/Progression`.

**Fase 5**
- Icono propio de cada objeto: ahora se ve el de su primera estadística.
- Más oro cuanto antes muera el jefe (DESIGN.md, sección 6). Idea de Joel, sin tiempos ni cantidades.
- Arte de Nhoi y esbirros propios de los Ángeles Caídos.

**Fase 6**
- **Justo después de los 4 jefes** (Joel, 27-12-2026):
  - Obstáculos destruibles. Los indestructibles ya existen (`SORoomLayout`).
- Más tipos de salas, entre ellos las de pacto, y más variantes de las que ya hay (idea de Joel, 28-12-2026; DESIGN.md, sección 5).
- Cambio a otra facción de verdad tras cada jefe (hoy es simulado): con la segunda facción (DESIGN.md, sección 6).
- Estadísticas por personaje en el archivo de guardado (DESIGN.md, sección 5). Claude propone adelantar solo el recuento. Por decidir.
- Misiones de los 5 personajes actuales. Las de los otros 7, después de las 5 facciones.

**Al final del juego**
- Traducir los textos al inglés, en `Resources/Texts/en` (Joel, 29-12-2026). Mientras tanto, lo que falta sale en español.

**Sin fase asignada**
- Árbol de ventajas permanentes en el lobby, donde se gasta el conocimiento (DESIGN.md, sección 5).
- Desafíos y misiones, que dan conocimiento y desbloquean personajes, con 3 misiones la mayoría, y objetos (DESIGN.md, sección 5).
- Fijar el nombre de la compañía en Unity antes de repartir el juego: ahora es `DefaultCompany` y forma parte de la ruta de los guardados. Cambiarlo después dejaría de encontrarlos.
- Borrar un archivo de guardado desde el menú.
- La build para testers con el menú F1 (`CaseZero_prueba_F1_2026-12-29.zip`) sale de una copia temporal del proyecto. Desde Unity, el menú F1 sigue siendo solo del editor. Si se van a hacer más, conviene dejarlo como opción del proyecto.
- La prueba "subir de nivel" da un `MAL` falso: espera el daño a distancia de Levee de cuando era 15, y ahora es 12. Hay que cambiar 17,168 por 13,735 en `CombatDebugProgress.cs`.
- Las balas que quedan en la sala siguen haciendo daño después de morir todos los enemigos. Propuesta de Claude: quitarlas al completar la sala.
- Señal visual en las invocaciones del Necromancer.
- Explosión de Blade: daño fijo. Joel cambió la rotura instantánea por el doble de estabilidad.
- Revisar el resto de diferencias con el diseño (DESIGN.md, sección 7).
- Ticks reales en el charco tóxico.
- Fin del dash de Abomination.
- Suscripciones de input sin limpiar.
- `DotDamageTextSpawner` y su prefab `DamageTextDot` ya no se usan. Propuesta de Claude: borrarlos.
- Otros puntos de mejora (ARCHITECTURE.md, sección 13).

## 5. Decisiones pendientes

| Decisión | Qué bloquea | Detalle |
|---|---|---|
| Qué hacer con `CombatDebug` | Nada. Mientras tanto se conserva | Es temporal y solo funciona en el editor |
| Balance de la economía | Precios de vendedores y lobby | Joel lo ajustará. Valores provisionales en DESIGN.md, sección 5 |
| Si se aprueba la forma de guardar los desafíos (sin estadísticas por personaje) | Desafíos y desbloqueos | Propuesta en DESIGN.md, sección 5 |
| Si se protege el archivo de guardado | Nada | Hoy se puede editar a mano. Propuesta: dejarlo así mientras el juego no tenga clasificaciones |
| Reglas que puso Claude en el aturdimiento por parry | Nada | DESIGN.md, sección 2, Defensa |
| Equilibrio de las evoluciones y valores que puso Claude | Nada. Joel los da por buenos el 25-12-2026 y los ajustará jugando | DESIGN.md, sección 4 |
| Qué hacer con los objetos que sobran: unos 32 maletines por run para 6 huecos | Que los maletines sigan valiendo a partir del piso 3 | DESIGN.md, sección 5, Maletines |
| Ajustes de Hoja de oro y Expediente Cero | Programar esos dos objetos | DESIGN.md, sección 5, Objetos |
| Si acabar en el nivel 30 siguiendo siempre contra la misma facción es el premio, o hay que ajustarlo | Nada | DESIGN.md, sección 6, Obsesión |
| Ajustes de Figurita de Rhak y El abismo | Nada. Están como los escribió Joel | DESIGN.md, sección 5, Objetos |
| Reglas que puso Claude en objetos y maletines, como que la supervivencia mejorada del final de piso dé uno | Nada | DESIGN.md, sección 5 |
| Reglas que puso Claude en las pistas | Nada | DESIGN.md, sección 5 |
| Valores que puso Claude en Nhoi | Nada | DESIGN.md, sección 6 |
| Reglas que puso Claude en Caela y Zhex | Nada | DESIGN.md, sección 3 |
| Reglas que puso Claude en pociones, cooldowns, descanso y nivel dentro de la sala | Nada | DESIGN.md, secciones 2, 3, 5 y 6 |
| Reglas que puso Claude en Levee y Xeno | Nada | DESIGN.md, sección 3 |
| Reglas que puso Claude en las pistas clave, y si el límite de la plaga de Zhex la hace peor en grupos heridos | Nada | DESIGN.md, sección 3 |
| Reglas que puso Claude en el herrero, los avisos, la separación de enemigos, el focus y las puertas | Nada | DESIGN.md, secciones 2, 4, 5 y 6 |
| Si la vida del jefe del piso 8 está bien: con la última curva del 27-12-2026, unos 51300 en Peligro I (Phel) | Nada | DESIGN.md, sección 6 |
| Reglas que puso Claude en Whus, Rhak y Phel | Nada | DESIGN.md, sección 6 |
| Reglas que puso Claude en las salas nuevas: 30 % de salas grandes sin maletín, 1 de cada 6 grupos pesados y escena del crimen ofrecida justo una vez por piso | Nada | DESIGN.md, secciones 5 y 6 |
| Medidas de la sala de Phel y reglas que puso Claude en los muros, como que las explosiones los atraviesan | Nada | DESIGN.md, sección 6 |
| Si el charco del Trapper debe tener su propio ritmo: con 0,5 s de invulnerabilidad hace el doble de daño por segundo | Nada | DESIGN.md, sección 2 |
| Si evolucionar cambia los objetos que aparecen | Objetos de la fase 5 | DESIGN.md, sección 1. Joel quitó la regla de la sección 4 |

## 6. Registro de sesiones

La más reciente arriba. Lo anterior al 22-12-2026 está en `git log`: sus mensajes no permiten saber con seguridad qué se probó ni qué quedaba pendiente.

### 2026-12-30
- **Hecho:** commit del movimiento de Squishy, Shooter y Bruiser. Run de 55 salas, enemigos normales con la mitad de vida, supervivencias de 30 y 45 s, experiencia, oro, focus y maletines ajustados, escena del crimen al 70 % y un 20 % más lento al atacar. Después: Shooter, Squishy, focus y Xeno ajustados, ficha de personaje nueva y medallas de prueba. Al final: interfaz de píxeles, elección de personaje nueva y tanques y Necromancer con la mitad de vida. Prueba de arte y animaciones provisionales (IA): Levee y sus evoluciones, Bruiser, salas, puertas y portales. Los dibujos, aprobados por Joel. Más antorchas, un hueco en la sala de las dos L y los otros 9 enemigos animados, aprobados por Joel. Los 4 jefes rediseñados y animados en el juego, con el Phel final. 26 pruebas de arte y las 4 peleas de jefe reiniciadas. Después, primera versión del Peligro, con medallas guardadas y las tablas de niveles de Joel. Al final, 7 ajustes de Joel tras jugar una run.
- **Probado:** Joel lo da todo por bueno, también la ficha y los ajustes. Al final, también el arte provisional en el juego y las peleas de jefe. El Peligro y sus niveles, dados por buenos. Los 7 ajustes finales solo compilan.
- **Commits:** "feature: movimiento de Squishy, Shooter y Bruiser" y "feature: runs de 55 salas, enemigos con la mitad de vida y atacar frena" y "feature: ficha de personaje nueva, medallas de prueba y ajustes de enemigos" y "feature: interfaz de píxeles y elección de personaje", "feature: fondo provisional de los menús (arte generado con IA)", subidos, y "Arte genérido provisional para testear animaciones", y "arte conceptual", de Joel, subidos. "feature: Peligro, medallas y ajustes de combate", sin subir.
- **Siguiente paso:** probar los ajustes y decidir la curva de vida de los enemigos. El sábado 2-1-2027, primero el ejercicio.

### 2026-12-29
- **Hecho:** oscuridad y Necromancer despierto en la escena del crimen, 250 de focus en las salas mejoradas, Levee a 12 y Munición plateada con espera. Después, runs de 59 salas, objetos rebajados y sin daño base, y dormidos que despiertan a 9. Elección de facción en el lobby y los 3 enemigos de los Ángeles Caídos. Después, 68 salas con el descanso al principio, cambios del Guardian y la Obsesión entera. Después, todos los textos a archivos por idioma, con selector en la configuración. Textos de personajes, armas, objetos y guía reescritos, con palabras clave en dorado. También, build para testers, con los textos nuevos y el menú F1; la primera, sin ellos (`Case zero/Builds`), con un fallo corregido: el material de los dibujos no existía fuera del editor. Movimiento nuevo de Squishy, Shooter y Bruiser. No habrá más balance en un rato (Joel). Corregido un `MAL` falso: un Necromancer que invoca y muere hacía fallar la prueba de los demás muertos.
- **Probado:** Joel juega una run hasta el piso 6 y después da todo por bien, también las oleadas, el focus y las 59 salas. También la elección de facción y los 3 enemigos. Las 68 salas, el Guardian nuevo y la Obsesión, bien, salvo los torrentes, demasiado frustrantes: rebajados, sin probar. Los textos en archivos, sin probar por Joel. La build, probada solo por Claude: las 211 pruebas preparadas dentro de ella, sin excepciones; las largas o manuales, solo arrancadas. El movimiento de los enemigos, compila, sin probar.
- **Commits:** "feature: runs de 59 salas, oleadas grandes y focus por sala" y "feature: facción en el lobby y enemigos de los Ángeles Caídos" y "feature: Obsesión, 68 salas y cambios del Guardian", sin subir. "feature: textos por idioma y build para testers", sin subir. El movimiento de los enemigos, sin commit.
- **Siguiente paso:** probar los textos y los torrentes rebajados, repaso de textos de Joel, probar el movimiento de los enemigos y decidir cómo dejar la run en media hora.

### 2026-12-28
- **Hecho:** tercer jefe, Rhak, con sus 5 ataques y 9 pruebas, y después más difícil. Dash libre tras un parry con éxito. Forma de la sala de Phel, con muros que respetan jugador, enemigos y balas, y 8 pruebas. Cuarto jefe, Phel, con sus 7 ataques y 11 pruebas. Antes, Katana del 90 al 100 % y su dash del 270 al 300 %. Chakrams del 210 al 175 %. Corregido el `MAL` de "efecto de cada pista": la prueba esperaba los 80 de vida que tenía Caela antes de su rework, y ahora tiene 70.
- **Probado:** Joel ejecuta las 7 pruebas de pistas, Blade, cajas y munición de los jefes: 6 `BIEN` y ese `MAL`. Después da todas las pruebas por hechas, también las de la Katana, los Chakrams, los enemigos que se atraviesan y la rotura de los jefes. Rhak y sus pruebas, también `BIEN`, antes y después de hacerlo más difícil. El dash libre, uno por parry, también `BIEN`. La sala de Phel y sus muros, `BIEN`, también con el Squishy y la Abomination corregidos. Phel, a medio probar: Joel empieza la pelea y salen dos `MAL` falsos con los árboles, corregidos. Después da el resto por bien. Con la sala de 42 x 42 y las balas de los árboles a 25, la pelea completa, bien: en 3 intentos llega a dejarlo por debajo del 40 % de vida y le parece equilibrado. Sin ejecutar sus 10 pruebas automáticas.
- **Commits:** "feature: más daño a la Katana y menos a los Chakrams" y "feature: pruebas marcadas como hechas y diseño de Rhak", sin subir. "feature: tercer jefe Rhak" y "feature: Rhak más difícil" y "feature: dash libre tras un parry" y "feature: sala de Phel con muros", sin subir. "feature: cuarto jefe Phel". Todo junto en `develop`. Después, "feature: salas nuevas y escena del crimen", sin subir.
- **Último commit:** 10 formas de sala, grupos de enemigos, más enemigos con el 60 % de experiencia y oro, maletín ante las puertas y escena del crimen, con 13 pruebas nuevas. Tras jugarlo Joel: menos enemigos en combate, menos supervivencias, menos oro en las cajas, experiencia al 70 %, Necromancer fuera de la cámara y estabilidad del eco de Blade. Joel da todo por bueno. Aviso del Juicio de Phel a 3 s y prueba de las astas corregida (el `MAL` era de la prueba): compilan, sin probar.
- **Después:** "feature: el vendedor vende objetos", con sus 2 pruebas en `BIEN`, sin subir. "feature: menús nuevos, dormidos y bala del Shooter", sin subir: aspecto nuevo de los menús y de la tienda, daño repartido que respeta a los dormidos y bala fina del Shooter. Joel lo da todo por bueno, también los cambios de Phel, y las peleas largas, por probadas en runs normales: quedan marcadas en el menú de pruebas.
- **Kamikaze:** programado con 4 pruebas nuevas. Joel lo da por bueno de momento. "feature: Kamikaze y diseño de la Obsesión", sin subir. Obsesión, misiones y Fallen Guardian, apuntados. Joel quita la facción de los Infectados.
- **Siguiente paso:** Joel prueba en una run completa las oleadas grandes y el focus por sala, programados y sin commit.

### 2026-12-27
- **Hecho:** rework V2 de Caela (Ímpetu y Represalia) y de Zhex (herida, contagio, plaga, Hambre, Mordisco y Ritual), con sus barras. 10 pruebas nuevas en el apartado "Caela y Zhex". Se quitan las de las versiones antiguas y la del robo de vida, que ya nadie usa. Joel ajusta 3 números de Zhex: pausa de la herida de 2 a 5 s, Hambre por enemigo extra de 2 a 3 y cura máxima del Mordisco del 20 al 12 %. Después, pistas clave de las 5 clases con su panel, Xeno más débil y 12 pruebas nuevas; las de Zhex, al día con sus 3 números. Tras verlo Joel: límite del 40 % en la plaga a 2, salvo si solo llega a uno, activa de Caela reordenada con la cuarta, y cooldown de Blade de 3 a 5 s. Por último, más vida y daño enemigos, menos velocidad en los objetos y panel de pistas clave sin selección inicial. La vida, con una curva pensada para que Nhoi tenga 5000 en el piso 2 y Whus, unos 13000 en el 4. Segundo jefe, Whus, con 10 pruebas, e invulnerabilidad tras un golpe de 0,5 s. Dash y parry, de 1,5 a 1 s, con la espera de Caela ajustada. Caela, rebajada, y cargas en pausa entre combates. Los enemigos pueden atravesarse, y romper la estabilidad de un jefe lo aturde. Pistas, eco y activa de Blade, rebajados; cajas en sitios al azar y munición de los jefes solo si hace falta.
- **Probado:** Joel lo da todo por `BIEN`. Alguna prueba de Zhex daba `MAL` por esos 3 números. Whus y sus pruebas, con los últimos ajustes, `BIEN`. Después, todo lo demás, también `BIEN`: pistas clave, dificultad, dash y parry a 1 s, Caela y las cargas en pausa.
- **Commits:** "feature: rework de Caela y Zhex", sin subir. "feature: pistas clave de las 5 clases y ajustes de Xeno", sin subir. "feature: segundo jefe Whus y más dificultad", sin subir. "feature: ajustes de Whus y munición en las salas de jefe", sin subir. "feature: ajustes de Whus, curva de vida y dash y parry a 1 s", sin subir. "feature: rebaja de Caela y cargas en pausa entre combates", sin subir. "feature: pistas y Blade rebajados, cajas al azar y rotura de los jefes", sin subir.
- **Siguiente paso:** probar lo del último commit y decidir la Katana y los Chakrams. Después, los ecos de Blade y Rhak.

### 2026-12-26
- **Hecho:** Joel baja a Nhoi la vida, la firmeza y el daño. Daño enemigo por nivel, del 12 % al 7 %. Mitad de daño del resto de enemigos, aturdimiento por rotura y por parry, borde rojo con poca vida, Xeno más débil y paneles de objetos más rápidos. Corregido el `MAL` del Bruiser que golpeaba a un jugador ya muerto, que era del comprobador. Después, rework de Levee y Xeno, barra de la pasiva (también para el eco de Blade) y doble estabilidad tras un parry. 11 pruebas nuevas. Tras jugarlo Joel: herrero, puertas sin repetir, enemigos que no se pisan, destello en embestidas y disparos, supervivencia que se adelanta, botín dentro de la sala y números nuevos de enemigos, niveles, focus y objetos. 7 pruebas más. Por último, daño por nivel progresivo y pistas del vendedor, con 1 prueba más. Xeno pasa de 5 a 10 de daño base y su coraza ya no se pierde con el tiempo; la vida que quita su activa también la llena. Textos de las habilidades de tú, cooldown de dash y parry de 1 a 1,5 s, y protección de 0,5 y 0,3 s.
- **Probado:** los objetos, solo en parte: Joel abrió un maletín, `BIEN`. Joel ejecuta casi todas las pruebas de objetos, balance, Levee y Xeno, `BIEN`. Salieron 2 `MAL`, por errores de las pruebas, ya corregidas y por repetir: "marca y espera" y "objetos de rotura y sangrado". La supervivencia con maletín, dada por buena en partida. El `MAL` del Bruiser a 0,00 era del comprobador: estaba aturdido. Después Joel lo prueba todo, `BIEN`: rework, herrero, enemigos en grupo, supervivencia, puertas y números nuevos. Daño por nivel, pistas del vendedor, daño base de Xeno y coraza sin pérdida, `BIEN`, y la coraza que da la activa de Xeno, también. Dash, parry y fichas resumidas, dados por buenos.
- **Commits:** `50aa3ce` (objetos, maletines, aturdimientos y balance), y "feature: herrero, rework de Levee y Xeno, enemigos en grupo y balance", sin subir. En ese commit se quitan dos cambios que Joel no quiso: el daño fijo del arma por nivel y las pistas de daño progresivas. Después, "feature: daño por nivel progresivo". "feature: el vendedor vende pistas", con su prueba en `BIEN`. "feature: más daño base y coraza permanente para Xeno" y "feature: textos de las habilidades en segunda persona". Por último, "feature: descripciones cortas y ajustes de dash y parry".
- **Siguiente paso:** diseñar las pistas clave de Levee y Xeno.

### 2026-12-25
- **Hecho:** jefe Nhoi con sus cinco ataques, umbrales, esbirros, sala y barra, y 8 pruebas nuevas. Tras probarlo Joel, tres ajustes, los 8 pisos, la supervivencia mejorada, el final de la run y 4 pruebas más. Diseño de niveles y pistas aprobado y programado, con 6 pruebas más. Después, focus x5, cambio de cartas por oro y nivel en las barras, con 2 pruebas más. Por último, pociones, descansos fijos, cooldowns, munición y niveles variados, con 7 pruebas más y el menú por apartados. Tras probarlo, doctor, tienda, munición de enemigos, focus de jefes, ficha de personaje y eco de Blade cada 5 s, con 7 pruebas nuevas o rehechas. Lo último: cambios del eco de Blade, ficha completa y resumida, tutorial y teclas reasignables, con 2 pruebas nuevas. Después, 46 objetos, maletines, despacho y su interfaz, con 16 pruebas nuevas.
- **Probado:** Joel da por buenas la interfaz de partida, las evoluciones, el jefe con sus ajustes, los pisos y la supervivencia mejorada: todo `BIEN`. Niveles y pistas, dados por buenos. Pociones, descansos, doctor, tienda y ficha de personaje, todo `BIEN`. Eco de Blade, fichas, tutorial y teclas, dados por buenos. Objetos y maletines, sin probar en Unity.
- **Commits:** `4095b87` (interfaz de partida y cooldown común) y `bca0ab0` (jefe y pisos), `4a49225` (niveles y pistas) y "feature: pociones, cooldowns, descansos fijos y focus x5" y `0b809b0` (doctor, tienda y ficha), y `96f6aaa` (eco, tutorial y teclas), sin subir. Objetos y maletines, sin commit.
- **Siguiente paso:** que Joel pruebe los objetos y decida los ajustes propuestos.

### 2026-12-24
- **Hecho:** golpe melee en cono, para el jugador y los ecos de Blade, y menú de pruebas reducido. Después, forma y daño propios de cada arma melee base, las 10 evoluciones con su pasiva, quemadura, sangrado y virotes, 11 pruebas nuevas y F3 y F4 para cambiar de arma. Tras probarlas, los ajustes de la tarea 1 y las municiones máximas de Joel. Zhex completo, sin mejoras de pistas: semillas, plaga, devorar, ritual y parálisis. Munición de Zhex a 50 y nuevas probabilidades de cajas, hasta 6. Interfaz durante la partida; tras la primera prueba, barras que no se dibujaban, iconos del panel y cooldown común de esquiva y parry.
- **Probado:** las armas, por Joel: todo `BIEN`, salvo 1 `MAL` de la Magnum porque el jugador se movió. Los ajustes, todo `BIEN`. Que la Claymore no recupere energía al cargar no se ha probado: Joel no lo ve necesario. Zhex, todo `BIEN`. Cajas, interfaz, iconos y cooldown común: Joel lo da todo por bueno.
- **Commits:** `7712d82` (cono y pruebas) y `1472803` (armas y evoluciones) y `35241b7` (ajustes). Zhex y cajas, `4e77466`. Todo eso, subido y en `develop`. La interfaz, "feature: interfaz de partida y cooldown común de esquiva y parry", sin subir.
- **Siguiente paso:** el primer jefe.

### 2026-12-23
- **Hecho:** invulnerabilidades separadas, modificadores de estadísticas por origen y limpieza de habilidades al recargar y cálculo de daño unificado (problemas A, B y C resueltos). Barras de vida y estabilidad; después, relleno de la estabilidad, colores de rotura y reborde de parry. Cámara adaptada a la ventana. Robo de vida de Caela y corrutinas de los enemigos al morir. HUD del jugador. Muerte, reinicio, menú y pausa. Precisión y golpes cuerpo a cuerpo, reajustados tras la primera prueba. Menú de pruebas (F1). Oleadas. Puertas, cambio de sala y datos en la pausa. 4 fallos corregidos, salas de combate y supervivencia, y focus por combate. Revisión del código. Melee a todos, bonus de Caela a todo el golpe, invocados sin focus, bloques con munición y munición inicial de Levee y Xeno. Muertes por tiempo sin recompensa y aviso de 1,3 s. Guía ESTUDIO.md. Elección de personaje, cajas en las esquinas, máximos de munición e invulnerabilidad del parry y de Blade. Oro y 3 archivos de guardado. Oro en cajas y enemigos, y estadísticas finales. Lobby, sala inicial, sala de descanso e interacción con Espacio.
- **Probado:** Joel probó todo en Unity, salvo el último ajuste de tamaño de las barras (solo valores). Los cuatro primeros cambios, las barras, la cámara (9 formas de ventana), el robo de vida, las muertes y el HUD, sin `MAL`; los modificadores y la limpieza, con las 4 clases. No se probó el ataque continuo del Necromancer: en la escena tiene `meleeRange` 0. Muerte, reinicio, menú y pausa: todos los casos, sin `MAL`. Precisión y golpes, primera versión: sin `MAL`, pero el golpe era fácil de evitar y la precisión caía demasiado. Tras el ajuste, sin `MAL`; Joel lo dio por bueno sin probar el caso del dash ni el aviso ampliado a 0,6 s. Oleadas: 3 casos, sin `MAL`. Puertas y datos de la run: 64 `BIEN`, 0 `MAL`. Fallos corregidos, salas y focus: todos los casos, sin `MAL`. Bloques, melee, Caela, invocados y muertes por tiempo: todos los casos; Caela dio 2 `MAL` antes de salir bien porque el jugador se movió durante la prueba, ya corregida. Elección de personaje, esquinas, máximos e invulnerabilidades: 134 `BIEN`, 0 `MAL`, todos los casos. Oro y guardado: todos los casos, sin `MAL`. Oro en cajas y estadísticas finales: todos los casos; 1 `MAL` de un Squishy al cerrar el juego, que Joel pidió ignorar. Corrección de los dibujos: probada. Lobby, salas nuevas y Espacio: todos los casos; 1 `MAL` por un golpe tras morir un Bruiser, por error del comprobador, que deducía el culpable. Corregido, sin probar.
- **Commits:** `c76366a` (TASKS y CLAUDE), `2ec4442` (invulnerabilidades), `491b225` (modificadores) `76b8370` (limpieza), `f3be82f` (cálculo de daño), `a86a0df` (barras), "feature: barras de vida/stamina de enemigos" (relleno, colores y reborde), `8689f22` (cámara), `c03301a` (robo de vida y muertes), `bfbab60` (primer HUD) y `00ef358` (nueva distribución) `58165a5` (muerte, menú y pausa) y `d5eefc7` (menú de pruebas y golpes), `dc51a0b` (oleadas) y `9193b85` (puertas) y `e78918b` (salas, focus y fallos) `e756d37` (bloques y melee) y `ef6b32f` (personaje, esquinas y ajustes). `9e0b9c2` (oro y guardado) , `0bb5a47` (cajas con oro y estadísticas) y `6686b27` (dibujos). "feature: lobby, sala inicial, sala de descanso e interacción con Espacio" (`1630888`, sin subir). `Joel` subida y fusionada en `develop`.
- **Siguiente paso:** decidir los ajustes de Zhex y hacerlo.

### 2026-12-22
- **Hecho:** auditoría, los tres documentos al día, alcance aprobado, `OnPlayerHit` y `OnEnemyKilled` corregidos, `CombatDebug`, `TASKS.md` y `CLAUDE.md`.
- **Probado:** Joel probó los eventos en Unity con Levee y Caela: 58 `BIEN`, 0 `MAL`. Xeno y Blade, sin probar.
- **Commits:** `cf76366` (documentos) y `2434890` (eventos). `TASKS.md` y `CLAUDE.md`, en `c76366a`.
- **Siguiente paso:** tarea 1 de "Ahora", cuando Joel dé el visto bueno.
