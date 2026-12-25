# DESIGN.md

Qué debe ser el juego. El estado del proyecto está en CONTEXT.md y el funcionamiento del código en ARCHITECTURE.md.

Fuentes: "GDD LIMPIO" y "Copia de Balance de stats" (Drive), leídos el 22-12-2026. Los nombres y valores completos de objetos, pistas y clases futuras siguen en Drive.

Cómo leerlo:
- Las secciones 1 a 6 recogen el diseño original.
- La sección 7 compara ese diseño con el código.
- Las secciones 8 y 9 son el alcance de la primera versión y el orden de trabajo, ya aprobados.
- La sección 10 son **propuestas y preguntas sin aprobar**. No implementarlas como si fueran decisiones.

---

## 1. Concepto

Roguelike de mazmorras top-down. Un detective noir o victoriano desciende por las ruinas de Ephidra piso a piso, eligiendo ruta entre facciones hasta un jefe final.

**Core: la evolución de armas a mitad de run.** El jugador lleva un arma melee y otra a distancia. Al evolucionar una, cambia su comportamiento, gana una pasiva única y se modifica el conjunto de objetos que puede aparecer.

Bucle de una run:
1. Elegir clase.
2. Limpiar salas y ganar oro, experiencia y munición.
3. Elegir una pista por cada nivel ganado, al terminar la sala.
4. Evolucionar armas en el herrero.
5. Derrotar al jefe del piso y elegir la siguiente facción.

---

## 2. Reglas de combate

### Controles

| Acción | Tecla | Recurso |
|---|---|---|
| Mover | WASD | - |
| Ataque melee | Clic derecho | Energía |
| Ataque a distancia | Clic izquierdo | Munición |
| Esquivar | Shift | Energía |
| Parry | Ctrl | Mucha energía |
| Habilidad activa | E | Focus |
| Beber una poción | Q | 1 de las 3 pociones |
| Interactuar (puertas, vendedor, objetos del lobby) | Espacio | - |
| Ver estadísticas | TAB | - |
| Pausa | Escape | - |

Son las teclas de fábrica. El jugador puede cambiarlas todas menos Escape en Configuración, Controles (Joel, 25-12-2026). Si la nueva ya se usa, las dos acciones se intercambian (Claude, por confirmar).

En el código, la energía se llama `stamina`.

### Daño

- El crítico se aplica al daño base del ataque.
- Parry: x3 en el siguiente golpe, escalable.
- Rotura de estabilidad: x1,5, escalable.
- **Parry y rotura nunca se acumulan: se aplica solo el mayor.** Es una decisión de diseño, no un error.
- El golpe posterior a un parry hace el doble de daño a la estabilidad.
- No habrá daño verdadero.

### Precisión de las armas a distancia

- Se pierde poco a poco al disparar de forma continuada y se recupera mientras no se dispara.
- La pérdida es lenta y la apertura nunca pasa de 25 grados.
- Cada arma tiene sus valores (ARCHITECTURE.md, sección 6). La Ballesta no pierde precisión: propuesta de Claude, por confirmar.

### Golpes cuerpo a cuerpo

- El golpe del jugador sale de él hacia el ratón. Es un cono o una estocada en línea recta, según el arma (sección 4). Daña a todos los enemigos que toca, una vez a cada uno.
- Al golpear se muestra brevemente la hitbox, tanto la del jugador como la de los enemigos.
- Los enemigos cuerpo a cuerpo sin embestida, al acercarse lo suficiente, se ralentizan bastante y canalizan un golpe de unos 0,6 s que cubre un ángulo de 90 grados y sigue al jugador. Solo se evita alejándose, con dash o con parry. Los que embisten, como Squishy, siguen igual.
- El aviso del golpe es un destello amarillo en forma de estrella sobre el enemigo, de 0,3 s.
- Se quedan a una distancia desde la que el golpe llega al jugador y sobresale un poco por detrás. No se meten dentro de él.
- El daño por contacto se mantiene.
- Un enemigo que ha hecho daño, por contacto o con un ataque, no lanza otro ataque durante 1,5 s.

### Defensa

- Parry: ventana de 0,35 s.
- Esquiva: 0,4 s de invulnerabilidad.
- Parry y esquiva comparten un cooldown de 1 s: usar uno bloquea también el otro (Joel, 24-12-2026). La energía ya limita su uso, y son difíciles de usar.
- Los ataques enemigos se anuncian con una señal visual, como un destello o un círculo que se cierra.
- Los objetos y pistas de nivel no modifican el cooldown del parry. Las clases sí pueden (Caela).

### Estabilidad

- Solo la reducen los ataques, según el arma. No influyen el daño, el crítico ni el multiplicador de parry.
- Al llegar a 0 queda rota durante 5 s, mientras se rellena. No aturde.

### Habilidades

- Las activas cuestan **focus** y además tienen cooldown (Joel, 25-12-2026; antes, solo focus):

| Levee | Xeno | Blade | Caela | Zhex |
|---|---|---|---|---|
| 8 s | 30 s | 3 s | 15 s | 20 s |

- El cooldown cuenta desde que se usa la habilidad, no desde que acaba (Claude, por confirmar).
- Cada clase tiene un focus máximo.
- El focus se recupera combatiendo (decisión de Joel del 23-12-2026, de momento):
  - Costes, máximos y ganancias se multiplicaron por 5 el 25-12-2026 (Joel), para que se noten los porcentajes bajos de ganancia de focus.
  - Quitar a un enemigo un 25 % de su vida máxima da 5. Cada enemigo puede dar 20.
  - En los jefes, cada 1 % de vida quitado da de 2 a 10, al azar (Joel, 25-12-2026). Sustituye a los cuartos. Son unos 600 por jefe, además de los 100 por matarlo.
  - Los enemigos invocados no dan focus.
  - Matarlo da de 10 a 50, según el tipo. Joel fijó los extremos y el 50 de Abomination; el resto son propuestas de Claude:

| Squishy | Bruiser | Shooter | Trapper | Necromancer | Abomination |
|---|---|---|---|---|---|
| 10 | 15 | 20 | 25 | 40 | 50 |

---

## 3. Clases

### En desarrollo

Las cifras corresponden a las versiones "rework", que son las vigentes.

| Clase | Vida | Energía | Daño melee / dist. | Velocidad | Munición | Focus (coste / máx.) | Armas |
|---|---|---|---|---|---|---|---|
| Levee | 100 | 50 | 10 / 15 | 10 | 100 | 250 / 250 | Espada, pistola |
| Xeno | 150 | 50 | 5 / 5 | 8 | 30 | 425 / 425 | Maza, escopeta |
| Blade | 80 | 75 | 13 / 11 | 12 | 250 | 100 / 200 | Daga, subfusil |
| Caela | 80 | 60 | 15 / 15 | 10 | 40 | 225 / 225 | Lanza, ballesta |
| Zhex | 80 | 40 | 8 / 10 | 10 | 50 | 300 / 400 | Hoz, rifle |

Crítico base: 10 % de probabilidad y 150 % de daño. Levee suma 10 % y 50 % con su pasiva.

**Levee: críticos y objetivo único**
- Pasiva: un crítico da 15 % de velocidad y cura un 2 %, durante 2 s. Cada crítico adicional suma un 5 % de velocidad, hasta 5 veces (40 % en total). Al terminar, **el siguiente ataque** suma el 20 % del daño crítico acumulado. Reutilización: 5 s.
- Activa: el enemigo bajo el cursor recibe 20 % más de daño, más un extra según la velocidad, durante 8 s. Matarlo da 125 de focus y 20 % de crítico durante 10 s.

**Xeno: vida convertida en daño**
- Pasiva: suma como daño el 10 %, 12,5 % o 15 % de la vida máxima, según tenga más del 66 %, del 33 % o menos.
- Activa: durante 10 s, +30 % de vida máxima, cura un 4 % por segundo y +50 % de rango melee. Cada golpe recibido da otro 5 % de vida máxima, hasta 6 veces. La vida extra dura 8 s más despues de terminar la activa.

**Blade: ecos y movilidad**
- Pasiva: cada dash deja un eco de 5 s que imita los ataques con 25 % más de daño. Solo puede dejar uno cada 5 s (Joel, 25-12-2026). El máximo sigue siendo 2, pero con esos tiempos nunca hay más de uno.
- El eco golpea cuerpo a cuerpo en 360 grados, con el alcance del arma, y dispara un 75 % más rápido que Blade (Joel, 25-12-2026): 7 disparos por cada 4.
- Activa: se teletransporta al eco más próximo a caducar. Este explota por 200 % del daño melee más 200 % del daño a distancia y quita el doble de la estabilidad que rompen las dos armas juntas: 14 con las iniciales (Joel, 25-12-2026). Después, +30 % de velocidad durante 1 s. Al llegar es invulnerable 0,5 s, sin contar como dash ni como parry.

**Caela: parry y cargas**
- Pasiva: el parry cuesta la mitad y su cooldown baja un 20 %. Cada parry da una carga de 6 s, hasta 3. Cada carga da +30 % de daño melee, +25 % a distancia, **2,5 % de robo de vida** y 10 % menos de cooldown de parry.
- Activa: 3 s de bloqueo con la velocidad **fija** al 50 %. Cada golpe bloqueado cuenta como parry. El siguiente golpe suma 50 % del daño melee o 40 % a distancia por carga, a todos los enemigos que alcance.

**Zhex: daño en el tiempo (DoT)** (versión de Joel del 24-12-2026)
- Bala de sangre: cada 5 disparos, el siguiente planta 1 semilla además de su daño. Cuentan todos los disparos.
- Semilla: por segundo, un 33 % del daño de un disparo del arma, durante 8 s. Máximo 3 por enemigo. Plantar otra renueva la duración de todas.
- Plaga: si un enemigo muere con semillas, el más cercano a 5 unidades o menos recibe una sola, con la duración renovada.
- Devorar: un golpe melee a un enemigo con 2 semillas o más las elimina, hace de golpe el 125 % del daño que les quedaba y cura un 2 % de la vida máxima. No puede ser crítico.
- Activa, Ritual: zona redonda de 3 s en el cursor. Los enemigos que la tocan reciben 3 semillas y quedan paralizados sin atacar, salvo los jefes. Al acabar, devora a todos los que la han tocado.
- Si un enemigo tocado por el ritual muere antes de que acabe, cuenta como devorado y cura igual (Joel, 25-12-2026). En ese caso no hay plaga, y vale lo mate lo que lo mate (Claude, por confirmar).

Valores y reglas que puso Claude para Zhex, por confirmar:
- El radio del ritual es de 3 unidades.
- La bala de sangre no cuenta para la siguiente: son los disparos 6, 12, 18...
- El daño de las semillas no es crítico. La versión anterior decía que sí y la nueva no lo menciona.
- Un disparo de escopeta son todos sus perdigones. No cuentan los cambios de la pasiva de una evolución.
- Devorar cura un 2 % por cada enemigo, también en el ritual. El ritual devora aunque quede una sola semilla.
- Un enemigo paralizado tampoco hace daño por contacto, y pierde el ataque que tuviera a medias.
- Los rebotes de los Chakrams no devoran: solo el golpe directo.

Mejoras de pistas de Zhex, sin hacer (son de la fase 4):
- Pasiva: devorar con un golpe planta una semilla a todos los golpeados / las semillas duran 10 s / la bala de sangre atraviesa, y con el Francotirador planta 2 / devorar estalla también los DoT de otras fuentes.
- Activa: el ritual dura 1 s y cuesta 200 / 25 % más de DoT durante 10 s al lanzarlo / al terminar, cada enemigo tocado lanza una bala de sangre a los que no / al terminar, planta 3 semillas después de devorar.

Cada clase tiene 4 mejoras de pasiva y 4 de activa, que se obtienen con pistas clave. Ninguna está implementada.

### Futuras

| Clase | Idea | Nota de revisión |
|---|---|---|
| Archivista | Ralentización del tiempo | Buena; cambiar las balas |
| Selmon | Solo melee: acumular y ejecutar | La más divertida |
| Astra | Fuego y hielo | Quitar daño verdadero y acercarla al crítico |
| Kurai | Ciclo de cuatro posturas | Aceptable; reforzar su identidad |
| Virex | Solo distancia, acertar da cargas | Bajar velocidad y recortar una mejora |
| Morph | Tanque que se transforma | Bajar la dificultad indicada |
| Nyx | Ejecución por umbrales de vida | Correcta |

---

## 4. Armas y evoluciones

Cada arma base puede evolucionar de dos formas, y cada evolución une dos armas base.

| Melee | Se obtiene de | A distancia | Se obtiene de |
|---|---|---|---|
| Katana | Espada + daga | Fusil automático | Pistola + subfusil |
| Claymore | Espada + maza | Escopeta automática | Subfusil + escopeta |
| Guadaña | Lanza + hoz | Francotirador | Rifle + ballesta |
| Alabarda | Maza + lanza | Destrozadora | Ballesta + escopeta |
| Chakrams | Daga + hoz | Magnum | Pistola + rifle |

- Se evoluciona en el herrero, en salas de descanso.
- Ejemplo de requisitos: piso 3 y nivel 10 para la primera; piso 6 y nivel 20 para la segunda.
- Una evolución cambia las estadísticas y añade una pasiva única.

### Armas melee base (Joel, 24-12-2026)

El alcance de referencia es el de la Espada: 3,3 desde el centro del jugador.

| Arma | Forma | Alcance | Daño respecto al anterior |
|---|---|---|---|
| Espada | Cono de 110 grados | El de referencia | Igual (75 %) |
| Daga | Estocada | 15 % menos | 20 % más (72 %) |
| Maza | Cono de 180 grados | 10 % más | 10 % menos (189 %) |
| Hoz | Cono de 110 grados | 10 % menos | 10 % más (115,5 %) |
| Lanza | Estocada | 20 % más | 15 % menos (108,4 %) |

### Qué hace cada evolución (Joel, 24-12-2026)

El porcentaje se aplica al daño cuerpo a cuerpo o a distancia de la clase. La cadencia son ataques por segundo.

| Evolución | Forma y alcance | Daño | Cadencia | Pasiva | Clases |
|---|---|---|---|---|---|
| Katana | Como la Espada | 90 % | 3 | El ataque es un dash corto hacia el cursor que daña a todos un 270 %, sin poder atacar mientras dura y con invulnerabilidad hasta 0,2 s después. Vuelve a estar listo tras 2 s sin atacar cuerpo a cuerpo | Levee, Selmon, Nyx, Blade, Kurai |
| Claymore | Como la Maza. Cargada, estocada | 400 % | 0,5 | Se mantiene para cargar, de 0,5 a 3 s, con un 40 % menos de velocidad. Cada 0,1 s suma 3,3 % de alcance (máximo 100 %) y 15 % de daño (máximo 850 %). Golpea al soltar. Esquivar o hacer parry cancela la carga | Levee, Selmon, Nyx, Xeno, Morph |
| Guadaña | Como la Maza | 330 % con un 10 % menos: 297 % | 1 | Atravesar enemigos con el dash los hace sangrar 3 s: 50 % del ataque cuerpo a cuerpo cada segundo. Uno por enemigo: repetirlo renueva la duración. Tras hacer sangrar, el siguiente ataque cuerpo a cuerpo, y solo ese, es un giro de 360 grados | Caela, Archivista, Zhex, Astra |
| Alabarda | Como la Espada | 225 % | 1,25 | 50 % más de alcance. Con el borde exterior hace un 325 %, que tiene prioridad | Xeno, Morph, Caela, Archivista |
| Chakrams | Como la Daga | 175 % con un 20 % más: 210 % | 2 | Golpea a un solo enemigo. Al acertar, un proyectil rebota entre enemigos a menos de 5 m, hasta 3 veces | Blade, Kurai, Zhex, Astra |
| Fusil automático | - | 45 % | 4,5 | Precisión del 85 %. Mejora al disparar seguido: 1 s, 50 % / 4,8 / 90 %; 2 s, 55 % / 5,1 / 95 %; 3 s, 60 % / 5,5 / 100 %. Se pierde tras 0,5 s sin disparar | Levee, Kurai, Morph, Blade, Nyx |
| Escopeta automática | - | 10 % por perdigón | 2 | 12 perdigones en 60 grados. Si aciertan 6 o más a un enemigo, lo queman 3 s: 50 % del ataque a distancia cada segundo | Blade, Nyx, Xeno, Archivista, Morph |
| Francotirador | - | 275 % | 0,8 | Atraviesa enemigos. Los que van detrás del primero reciben un 400 % | Zhex, Virex, Caela, Astra |
| Destrozadora | - | 180 % | 1,5 | Clava virotes de 6 s, 3 como máximo por enemigo. Reducen su velocidad hasta un 30 % y aumentan el daño que sufre hasta un 15 % | Caela, Astra, Xeno, Archivista, Morph |
| Magnum | - | 150 % | 1,5 | Tras la sexta bala no dispara durante 3 s y reinicia la cuenta. Disparo dorado, con un tercio de la probabilidad de crítico: 200 %, crítico asegurado y 30 % más de daño crítico. La sexta siempre es dorada | Levee, Kurai, Morph, Zhex |

**Energía de cada golpe cuerpo a cuerpo (Joel, 24-12-2026):** 15 dividido entre la cadencia del arma, sin contar los bonus del personaje. Va de 5 (Katana) a 30 (Claymore, cargada o no).

**Munición máxima (Joel, 25-12-2026; el doble que antes):** Fusil automático 700, Escopeta automática 320, Francotirador 160, Destrozadora 240 y Magnum 300. Armas base: escopeta 160, pistola 400, ballesta 100, subfusil 800 y rifle 200.

Color de los números del daño con el tiempo: quemadura, naranja; sangrado, rojo sangre; el de Zhex, negro, con un borde blanco para que se lea sobre el fondo.

### Valores que puso Claude, por confirmar

Joel no los había definido. Se cambian en el asset del arma o en el prefab de su pasiva.

- **Katana:** el dash avanza 3 unidades en 0,14 s. El golpe normal es de 110 grados; el documento de Joel dice 110 y también 120.
- **Guadaña y Chakrams:** el documento da un daño y además un cambio (-10 % y +20 %). Se han aplicado los dos.
- **Alabarda:** el borde exterior es el último cuarto del alcance.
- **Chakrams:** cada rebote hace la mitad y no repite enemigo.
- **Fusil automático:** cada 1 % de precisión que falta son 0,6 grados. Con el 85 % se abre 9 grados.
- **Destrozadora:** cada virote, 10 % de lentitud y 5 % de daño. El cuarto sustituye al más antiguo.
- **Estocadas:** 1 unidad de ancho; la de la Claymore, 1,5.
- **Daño plano y rotura de estabilidad:** la media por segundo de sus dos armas base, repartida entre los golpes de cada segundo.
- **Claymore cancelada:** no devuelve la energía, y hay que soltar el botón y pulsarlo otra vez para volver a cargar.
- **Guadaña, giro:** no caduca, y cada dash prepara uno como máximo. Hace el daño normal del arma.
- **Ecos de Blade:** golpean en círculo con el daño normal del arma y copian su disparo normal, sin dash, rebotes, quemadura ni mejora del Fusil.

### Equilibrio, sin decidir

Daño por cadencia, en % por segundo. Las armas base hacen entre 110 y 180.

- **Energía:** a cadencia máxima, todas gastan 15 por segundo y se recuperan unos 10. Sin energía, cada arma baja a unos dos tercios de su daño por segundo, y se mantiene el orden entre ellas. La Claymore no recupera energía mientras carga (Joel, 24-12-2026).
- **Chakrams:** 420 a un objetivo, más los rebotes. Es la más alta. Propuesta: 140 % en total, que da 280.
- **Alabarda:** 406 con la punta. Propuesta: 200 % y 300 %.
- **Claymore:** cargar 3 s y esperar 2 s da 170; sin cargar, 200. Propuesta: tras un golpe cargado, esperar solo 0,5 s.
- **Magnum:** unos 229 con los críticos de Levee, frente a 396 del Fusil al máximo. Propuesta: recargar en 2 s.

---

## 5. Progresión y objetos

### Pistas

- **De nivel:** una elección entre 3 por cada nivel ganado, al terminar la sala. Mejoran estadísticas y tienen rareza (más abajo, "Pistas de nivel").
- **Clave:** mejoran la pasiva o la activa. Las dan los jefes y eventos especiales.
- **De pacto:** un beneficio fuerte y una penalización fuerte. Solo en salas de pacto.

### Niveles del jugador (aprobado por Joel el 25-12-2026)

- Nivel máximo: 30. Dura lo que la run.
- Cada nivel suma un 7 % **de la base de la clase** en vida máxima, daño cuerpo a cuerpo y daño a distancia: siempre la misma cantidad. A nivel 30, x3,03.
- Se aplica al momento, y cura la vida ganada.

| Clase | Vida por nivel | Daño CaC | Daño a distancia | Vida a nivel 10 / 20 / 30 |
|---|---|---|---|---|
| Levee | 7 | 0,7 | 0,7 | 163 / 233 / 303 |
| Xeno | 10,5 | 0,35 | 0,35 | 245 / 350 / 455 |
| Blade | 5,6 | 0,91 | 0,77 | 130 / 186 / 242 |
| Caela | 5,6 | 1,05 | 1,05 | 130 / 186 / 242 |
| Zhex | 5,6 | 0,56 | 0,7 | 130 / 186 / 242 |

### Experiencia (aprobado por Joel el 25-12-2026)

Pasar del nivel 1 al 2 cuesta 200. Cada nivel siguiente cuesta lo del anterior + 30 + 12 x el nivel actual. Al subir, la barra vuelve a 0 y lo que sobra pasa al siguiente nivel.

| Nivel actual | 1 | 2 | 3 | 5 | 10 | 15 | 20 | 25 | 29 |
|---|---|---|---|---|---|---|---|---|---|
| Cuesta | 200 | 254 | 320 | 488 | 1118 | 2048 | 3278 | 4808 | 6248 |

Lo que da cada enemigo, siendo n su nivel. Los invocados y los que mueren al acabarse el tiempo no dan nada.

| Squishy | Bruiser | Shooter | Trapper | Necromancer | Abomination | Jefe |
|---|---|---|---|---|---|---|
| 12 + 3n | 11 + 5n | 11 + 5n | 14 + 8n | 18 + 10n | 40 + 15n | 250 + 50n |

Nivel esperado del jugador al acabar cada piso (estimación, sin comprobar jugando). Una run floja acabaría en el 22 y una buena, en el 25. Llegar al 30 debe ser excepcional.

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Nivel | 5 | 8 | 11 | 14 | 16 | 19 | 21 | 24 |

### Pistas de nivel (aprobado por Joel el 25-12-2026)

- Una por cada nivel subido. Se eligen al completar la sala, antes de que se abran las puertas.
- Cada elección ofrece 3 cartas de estadísticas distintas. Cada carta sortea su rareza por separado.
- Las 3 cartas se pueden cambiar por otras pagando oro: 10 la primera vez, y el doble cada vez siguiente (20, 40, 80, 160...). Cambiarlas no gasta la elección. Al escoger una carta, el precio vuelve a 10.
- Duran toda la run, y no hay más límite que el nivel máximo.
- Los porcentajes de varias pistas se suman entre sí y se aplican sobre la base ya aumentada por el nivel. El crítico suma puntos.

La probabilidad de cada rareza cambia de forma lineal según el nivel desde el que se sube. Con estos valores deberían salir 1 o 2 reliquias por run.

| Nivel | Común | Rara | Única | Legendaria | Reliquia |
|---|---|---|---|---|---|
| 1 | 75 % | 18 % | 5 % | 1,5 % | 0,5 % |
| 10 | 54,1 % | 21,9 % | 16,2 % | 5,8 % | 1,9 % |
| 15 | 42,5 % | 24 % | 22,5 % | 8,2 % | 2,8 % |
| 20 | 30,9 % | 26,1 % | 28,8 % | 10,7 % | 3,6 % |
| 25 | 19,3 % | 28,3 % | 35 % | 13,1 % | 4,4 % |
| 29 | 10 % | 30 % | 40 % | 15 % | 5 % |

El valor sale al azar dentro del tramo de su rareza, con un decimal. La reliquia es fija.

| Estadística | Común | Rara | Única | Legendaria | Reliquia |
|---|---|---|---|---|---|
| Vida máxima (%) | 3-5,9 | 6-9,9 | 10-11,4 | 11,5-14,9 | 15 |
| Daño cuerpo a cuerpo (%) | 4-5,9 | 6-7,9 | 8-9,9 | 10-12,9 | 13 |
| Daño a distancia (%) | 5-6,9 | 7-8,9 | 9-10,9 | 11-13,9 | 14 |
| Energía máxima (%) | 7-9,9 | 10-12,9 | 13-15,9 | 16-19,9 | 20 |
| Regeneración de energía (%) | 4-5,9 | 6-7,9 | 8-9,9 | 10-12,9 | 13 |
| Velocidad de ataque CaC (%) | 2-3,4 | 3,5-4,9 | 5-6,4 | 6,5-8,9 | 9 |
| Velocidad de ataque a distancia (%) | 2-3,4 | 3,5-4,9 | 5-6,4 | 6,5-8,9 | 9 |
| Probabilidad de crítico (puntos) | 3-4,9 | 5-6,9 | 7-8,9 | 9-11,9 | 12 |
| Daño crítico (puntos) | 10-14,9 | 15-19,9 | 20-24,9 | 25-31,9 | 32 |
| Velocidad de movimiento (%) | 1,5-2,4 | 2,5-3,4 | 3,5-4,4 | 4,5-5,9 | 6 |
| Ganancia de focus (%) | 3-5,9 | 6-9,9 | 10-11,4 | 11,5-14,9 | 15 |

Los valores se pueden ajustar mientras los tramos sean seguidos, no se solapen y la reliquia sea fija.

**Reglas que puso Claude al programarlo, por confirmar:**
- La vida y la energía ganadas con una pista llegan llenas, como al subir de nivel.
- Tras el último jefe no se eligen pistas: la run ya ha terminado.
- Las cartas no responden durante el primer medio segundo, para no elegir una sin querer.

### Objetivo de poder

Estimación con pistas, sin evoluciones ni objetos. Es cuántos golpes más que a nivel 1 aguanta un enemigo, si el jugador lleva el nivel esperado:

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Enemigo normal | x1,3 | x1,7 | x2,2 | x2,9 | x3,5 | x4,1 | x4,6 | x5 |
| Jefe | - | x2,8 | - | x4,1 | - | x5 | - | x5,8 |

El resto lo ponen las evoluciones, que multiplican el daño por 1,8 más o menos, y los objetos: los 6 juntos deberían dar algo más de x3. Joel quiere que los objetos sean fuertes. Hasta que existan, del piso 4 en adelante las peleas serán largas.

### Objetos

- Máximo de 6 por run.
- Comunes y raros dan estadísticas. Los únicos, legendarios y reliquias pueden dar efectos.

| Pisos | Común | Raro | Único | Legendario | Reliquia |
|---|---|---|---|---|---|
| 1-2 | 80 % | 12 % | 6 % | 1,8 % | 0,2 % |
| 3-4 | 60 % | 23 % | 12 % | 4,5 % | 0,5 % |
| 5-6 | 15 % | 58 % | 18 % | 8 % | 1 % |
| 7-8 | 0 % | 61 % | 27 % | 10 % | 2 % |

Reducción de consumo: coste final = coste base / (1 + reducción). Un 100 % deja el coste a la mitad.

### Pociones (Joel, 25-12-2026)

- 3 pociones. Las recarga gratis el doctor de las salas de descanso.
- Beber tarda 1,5 s. Mientras tanto, el jugador va un 66 % más lento y no puede atacar, bloquear ni hacer parry.
- Nada interrumpe la bebida, pero el jugador puede recibir daño y morir.
- Al terminar de beber cura 100 de vida a lo largo de 3 s.

Reglas de Claude, por confirmar: la poción se gasta al empezar a beber. No se puede beber con la vida llena ni a mitad de un parry o bloqueo. Mientras se bebe se puede esquivar, pero no usar la habilidad. Beber cancela la carga de la Claymore. La run empieza con las 3.

### Monedas

Decidido por Joel el 23-12-2026:
- **Oro:** solo vale en la run y se pierde al terminarla. Se gasta en las salas de descanso, con vendedores, y en otros lugares.
- **Conocimiento:** permanente, indica el progreso de la cuenta. Se gasta en el lobby, antes de una run. Al terminar una run se gana el oro conseguido en ella / 100, aunque se haya gastado. También lo darán los desafíos.

El oro sale de las cajas y de algunos enemigos, que sueltan una cantidad variable. Matar no lo da directamente. Valores provisionales de Claude, que Joel ajustará:

| Fuente | Probabilidad | Cantidad |
|---|---|---|
| Caja vacía | 25 % | Nada |
| Caja con munición | 30 % | 1,25-5 % del máximo del arma |
| Caja con oro | 30 % | 20-50 |
| Caja con las dos cosas | 15 % | Las dos anteriores |
| Enemigo al morir | 30 %, igual en todos los tipos | 5-15 |
| Enemigo al morir, munición (Joel, 25-12-2026) | 10 % | 1,25-5 % del máximo del arma, como las cajas |

La munición de las cajas es la mitad de balas que antes (Joel, 25-12-2026). Como el máximo se dobló a la vez, el porcentaje queda en la cuarta parte. La munición con la que empieza cada clase no cambia.

Los invocados y las muertes por tiempo no sueltan nada. El conocimiento se redondea hacia abajo.

**Vendedor (Joel, 25-12-2026).** De momento solo vende munición: un 20 % de la máxima por 100 de oro. El precio se duplica con cada compra (200, 400...) hasta salir de la sala. Con la munición llena no vende.

### Progresión entre runs y guardado

Idea de Joel del 23-12-2026. Hechos los 3 archivos, con el tiempo de juego y el conocimiento. Los desbloqueos aún no tienen fase.

- 3 archivos de guardado independientes.
- Progresión sencilla: jugar runs y cumplir desafíos y requisitos desbloquea objetos.
- Cada desbloqueo es una clave. El archivo guarda las claves conseguidas, el tiempo total de juego, las runs hechas y otros datos generales.
- Estas claves de desbloqueo no tienen relación con las pistas clave.

### Lobby

Decidido por Joel el 23-12-2026:
- Es la sala previa a la run. Se llega a ella tras elegir personaje, al jugar y al terminar una run.
- Tiene una sola puerta, "Comenzar run", que lleva a la sala inicial. En ella empieza la partida: desaparece el conocimiento y aparece el oro.
- Allí se puede cambiar de personaje. Al pulsar uno se abre su ficha, con descripción, pasiva, activa, armas y estadísticas base, y se confirma o se vuelve atrás. Una casilla cambia entre la versión completa, con todos los números, y una resumida (Joel, 25-12-2026).
- Más adelante tendrá un árbol de ventajas permanentes, el sistema de desafíos y otras cosas. Casi todo lo del lobby es progreso que va en el archivo de guardado.

### Desafíos

Idea de Joel del 23-12-2026. No está implementada. Los desafíos desbloquean personajes y objetos y dan conocimiento. Ejemplos de Joel:
- Derrotar 3 veces al jefe Selmon con Levee desbloquea a Selmon.
- Matar a un jefe con un personaje.
- Completar 3 rutas con un personaje en las que al menos la mitad de las salas sean de una facción.
- Infligir una cantidad de daño con un personaje, sumando todas las partidas.

**Propuesta de Claude, sin aprobar.** Tres piezas:
1. **Resumen de la run:** personaje, daño, bajas, jefes derrotados, salas por facción y si se completó. Se rellena con los eventos del juego y se consulta al terminar.
2. **Desafío:** un ScriptableObject con un identificador fijo, un objetivo y una recompensa. Al terminar la run mira el resumen y dice cuánto avanza: 1 por derrotar al jefe, 1 por una ruta válida, o el daño hecho.
3. **Archivo de guardado:** el progreso de cada desafío y los desbloqueos conseguidos.

Reglas:
- El identificador de un desafío publicado no cambia nunca, aunque cambie su texto.
- Un desbloqueo conseguido no se retira, aunque después cambie el desafío.

### Estadísticas por personaje

Idea para una fase muy avanzada, por decisión de Joel del 23-12-2026. No hacerla antes. El archivo guardaría las runs, las bajas y el daño total de cada personaje. Un desafío añadido más tarde podría contar así lo ya jugado, pero solo desde que se empiecen a guardar.

---

## 6. Mundo

### Pisos y salas

- 8 pisos en cada run, de momento (Joel, 25-12-2026). La última sala de cada uno es obligatoria, y no puede salir antes:

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Salas | 8 | 8 | 10 | 10 | 12 | 12 | 12 | 15 |
| Última | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe |

- Reglas de Claude, por confirmar: la sala inicial cuenta como la primera del piso 1; la supervivencia normal sigue saliendo al azar en cualquier piso; tras el último jefe aparece una puerta que termina la run. Mientras no haya más jefes, todos son Nhoi.
- Entre el 70 % y el 80 % de las salas son de combate.
- Tipos: inicial, combate, maletín, supervivencia, pacto, descanso y jefe. La puerta muestra el tipo.
- **Inicial:** vacía. Es la primera de la run.
- **Descanso:** sin enemigos. Tiene un vendedor y un doctor (sección 5). Tendrá un herrero, y Joel pensará qué más. Sale solo al principio y a mitad de cada piso (Joel, 25-12-2026), con una sola puerta que lleva a ella. El piso 1 empieza en la sala inicial, así que solo tiene la de la mitad. Salas de cada piso (Claude, por confirmar): la 1 y la 5 en los de 8, la 1 y la 6 en los de 10, la 1 y la 7 en los de 12, y la 1 y la 8 en el de 15.
- Una marca en el suelo avisa 1,3 s antes de que aparezca cada enemigo.
- **Combate:** varias oleadas; hay que eliminarlas todas.
- **Supervivencia:** hay que aguantar 30, 45 o 60 s, al azar. Llegan pocos enemigos cada vez, pero sin parar, cada 8 o 10 s. La de 30 s es la más difícil. Al acabar el tiempo mueren todos de golpe, sin dar nada al jugador. Valores propuestos por Claude:

| Duración | Un grupo cada | Enemigos por grupo |
|---|---|---|
| 30 s | 8 s | 4 |
| 45 s | 8 s | 3 |
| 60 s | 10 s | 2 |

- **Supervivencia mejorada:** la misma sala con más enemigos, y puede salir la Abomination. Valores propuestos por Claude: 45 s con 5 enemigos cada 8 s, 60 s con 4 cada 8 s, o 90 s con 3 cada 10 s.
- Al limpiar una sala aparecen varias puertas en la pared superior, cada una a una sala distinta. El jugador elige por cuál seguir.
- **Bloques destruibles:** en algunas salas aparecen cajas que se rompen con un disparo o un golpe melee. Contienen munición, oro, las dos cosas o nada (sección 5), que se recogen al tocarlas. Cantidad por sala (Joel, 24-12-2026): ninguna, 30 %; 1 o 2, 35 %; 3, 20 %; 4 o 5, 10 %; 6, 5 %. Las 4 primeras van a las esquinas; la quinta y la sexta, a la mitad de las paredes laterales (propuesta de Claude: solo hay 4 esquinas).
- Puede haber modificaciones (penalizadores) temporales por sala o piso.

### Enemigos

- Seis tipos: Bruiser, Shooter, Abomination, Squishy, Necromancer y Trapper.
- Las facciones reutilizan estos tipos con otro aspecto y pequeñas variantes.
- Su nivel y cuánto escalan están en el apartado siguiente.

### Nivel de los enemigos (aprobado por Joel el 25-12-2026)

Suben poco a poco dentro de cada piso, sala a sala, desde el nivel 1. El jefe tiene 2 niveles más que los enemigos de su piso, y sus esbirros, el del jefe.

Ese es el nivel de la sala. Cada enemigo puede tener hasta 2 más o 2 menos, al azar (Joel, 25-12-2026). Para no subir la media, en una sala de nivel 2 varía solo 1, y en una de nivel 1, nada (Claude, por confirmar). El jefe y sus esbirros no varían.

| Al acabar el piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Enemigos | 3 | 5 | 7 | 9 | 11 | 13 | 15 | 17 |
| Jefe | - | 7 | - | 11 | - | 15 | - | 19 |

- **Vida:** cada nivel multiplica la del anterior. Del 2 al 5, x1,30. El 6, x1,28, y desde ahí 0,02 menos por nivel hasta x1,08, que se mantiene desde el 16.
- **Daño:** 12 % de la base por nivel.
- **Firmeza:** 3 % de la base por nivel.

| Vida a nivel | 1 | 3 | 5 | 7 | 9 | 11 | 13 | 15 | 17 |
|---|---|---|---|---|---|---|---|---|---|
| Respecto al 1 | x1 | x1,69 | x2,86 | x4,61 | x6,97 | x9,87 | x13,05 | x16,08 | x18,75 |
| Squishy | 30 | 51 | 86 | 138 | 209 | 296 | 391 | 482 | 563 |
| Necromancer | 50 | 85 | 143 | 230 | 348 | 493 | 652 | 804 | 938 |
| Shooter | 70 | 118 | 200 | 322 | 488 | 691 | 913 | 1125 | 1313 |
| Bruiser | 80 | 135 | 228 | 369 | 557 | 789 | 1044 | 1286 | 1500 |
| Trapper | 100 | 169 | 286 | 461 | 697 | 987 | 1305 | 1608 | 1875 |
| Abomination | 200 | 338 | 571 | 921 | 1394 | 1973 | 2610 | 3215 | 3750 |

### Facciones y jefes

Chupasangre, Infectados, Psicópatas, Secta Negra, Corruptos y Ángeles Caídos, con 4 jefes previstos en cada una.

Todos los jefes comparten umbrales de vida (Joel, 25-12-2026; sustituyen a los del GDD):
- 80 %: esbirros de su facción, melee y a distancia.
- 60 %: nuevo movimiento, o mejora de los que ya tiene.
- 40 %: 25 % más de velocidad de movimiento, de proyectiles y de carga de los ataques.
- 20 %: un 50 % más de daño y esbirros.

Al llegar a cada umbral, el jefe queda 2,5 s quieto y sin recibir daño, y pierde el ataque que preparaba. Lanza un ataque cada 1,5 s y, después de 3, descansa de 3 a 5 s.

### Ángel Caído: Nhoi (Joel, 25-12-2026)

Primer jefe. Sus dos mejoras del 60 % sustituyen al ataque nuevo. Humanoide encapuchado, blanco y negro, con una guja. En nivel 1 tiene 1500 de vida y 300 de firmeza, y hace 30 de daño con las cuchillas y 25 con el cuerpo. En cada piso, antes del 50 % más de daño del último umbral:

| Piso | Nivel | Vida | Cuchilla | Cuerpo | Firmeza |
|---|---|---|---|---|---|
| 2 | 7 | 6909 | 52 | 43 | 354 |
| 4 | 11 | 14801 | 66 | 55 | 390 |
| 6 | 15 | 24114 | 80 | 67 | 426 |
| 8 | 19 | 32806 | 95 | 79 | 462 |

| Ataque | Cuándo | Qué hace |
|---|---|---|
| Tirón | A 6 o menos | Quieto, golpea en línea recta con 8 de alcance. Si acierta, atrae al jugador hasta dejarlo a 1 de distancia |
| Jaula | Tras el tirón, o a 10 o más | 6 cuchillas rodean al jugador, a 5 de su centro. A los 0,75 s se lanzan al centro y desaparecen al chocar. Dañan desde que aparecen, y siempre se puede salir entre ellas. Con el 60 % de vida o menos son 8 |
| Cruz | Tras el tirón, o a 4 o más | Carga 0,5 s y se lanza hacia el jugador. Dos cuchillas, una por cada lado, se cruzan en ese punto |
| Caída | A más de 8 | Carga 0,75 s y se lanza a donde estaba el jugador al empezar. Al llegar queda 2 s paralizado |
| Arco | A más de 8 | 8 cuchillas en círculo salen a los 0,5 s hasta los bordes, una de ellas hacia el jugador. Con el 60 % de vida o menos, tres arcos seguidos |

**Valores y reglas que puso Claude, por confirmar:**
- Esbirros: un Bruiser y un Shooter cada vez, sin recompensa. Aún no hay enemigos propios de la facción. Mueren con el jefe.
- Un golpe no puede saltarse un umbral: el daño que sobra se pierde.
- Las distancias se miden entre centros, salvo el 1 del tirón, que es la separación entre los bordes.
- Tirón: 0,6 s de carga, 2 de ancho, y deja de girar 0,2 s antes de golpear. El parry y el dash evitan también que atraiga.
- Cruz: el destino se fija al terminar la carga.
- Velocidad: 5 al andar, 28 y 32 en las embestidas, 22 las cuchillas de la jaula y 28 las demás.
- Recompensa: 100 de focus y de 80 a 120 de oro.

---

## 7. Diferencias entre el diseño y el código

| Tema | Diseño | Código actual |
|---|---|---|
| Parry y estabilidad | Doble rotura en el siguiente golpe | No implementado |
| Señal de ataque enemigo | En todos | Falta en disparos, embestidas e invocaciones |
| Levee, daño a distancia | 15 | 10 |
| Levee, final de pasiva | Suma al siguiente ataque | Daña a todos los enemigos |
| Levee, velocidad máxima | +40 % | Cada acumulación se calcula sobre la velocidad ya aumentada |
| Blade, explosión | Daño fijo | Escala con las armas |

Algunas diferencias pueden ser cambios hechos al probar el juego. Confirmarlas antes de corregirlas.

---

## 8. Alcance de la primera versión (aprobado el 22-12-2026)

El diseño completo suma 12 clases con 96 mejoras, 24 jefes, 6 facciones, 10 evoluciones y 74 objetos. Es demasiado para validar si el juego funciona. Además, **el core (evolucionar armas) aún no estaba hecho**, mientras que ya hay cuatro clases jugables.

| Contenido | Primera versión jugable | Más adelante |
|---|---|---|
| Clases | Las 4 actuales y Zhex | Las otras 7 |
| Pisos | 8, de 8 a 15 salas (Joel, 25-12-2026; se aprobaron 3) | - |
| Mapa | Salas prefabricadas en orden aleatorio | Generación con bifurcaciones |
| Salas | Combate, supervivencia (añadida el 23-12-2026), maletín, descanso y jefe | Pacto |
| Facciones | 1 | 5 más |
| Jefes | 1, Nhoi. Se aprobó con 2 fases y Joel lo ha pedido con 4 umbrales | Resto |
| Evoluciones | 2 melee y 2 a distancia, una por run | 10, dos por run |
| Pistas | De nivel, 5 rarezas (Joel, 25-12-2026; se aprobaron 3) | Clave y pacto |
| Objetos | Unos 10, solo estadísticas | 74 y efectos especiales |

Aplazar también las ideas opcionales del GDD: tipos de munición, elementos, misiones, salas secretas y objetos entre runs.

---

## 9. Orden de trabajo (aprobado el 23-12-2026)

1. **Base estable:** los problemas A, B y C de ARCHITECTURE.md, sección 13.
2. **Bucle mínimo:** muerte del jugador, HUD, oleadas, sala completada y siguiente sala.
3. **Core:** una evolución melee y otra a distancia, activables con una tecla de prueba.
4. **Progresión:** experiencia, niveles, pistas y munición.
5. **Run completa:** herrero, objetos, 8 pisos y un jefe.
6. **Contenido:** más evoluciones y la segunda facción.

Tras el paso 3 hay que responder a una pregunta: ¿evolucionar un arma cambia de verdad cómo se juega? Si no, conviene rediseñar el core antes de añadir contenido.

---

## 10. Decisiones pendientes

1. **Focus:** resuelto (sección 2, Habilidades). Queda decidir si el parry también da focus.
2. **Parry:** resuelto (sección 2, Defensa).
3. **Levee:** si el daño final va al siguiente ataque o a toda la sala. Propuesta: al siguiente ataque, porque es una clase de objetivo único.
4. **Bloqueo:** si existe aparte del parry. Propuesta: no; solo parry.
5. **Cooldowns de activas:** resuelto (sección 2, Habilidades).
6. **Evoluciones:** nombres y pasivas resueltos (sección 4). Quedan los ajustes propuestos y los valores que faltan.
