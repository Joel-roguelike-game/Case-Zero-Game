# DESIGN.md

Qué debe ser el juego. El estado del proyecto está en CONTEXT.md y el funcionamiento del código en ARCHITECTURE.md.

Fuentes: "GDD LIMPIO" y "Copia de Balance de stats" (Drive), leídos el 22-12-2026. Los nombres y valores completos de pistas y clases futuras siguen en Drive. Los objetos están aquí, en la sección 5.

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
1. Elegir clase y la primera facción.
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
| Interactuar (puertas, vendedor, maletines, objetos) | Espacio | - |
| Ver estadísticas | TAB | - |
| Pausa | Escape | - |

Son las teclas de fábrica. El jugador puede cambiarlas todas menos Escape en Configuración, Controles (Joel, 25-12-2026). Si la nueva ya se usa, las dos acciones se intercambian (Claude, por confirmar).

En el código, la energía se llama `stamina`.

**Atacar frena (Joel, 30-12-2026).** Al golpear o disparar se anda un 20 % más lento. Reglas de Claude, por confirmar: dura 0,5 s desde cada ataque, así que con las armas lentas no es continuo; no afecta al dash; mientras se carga la Claymore solo cuenta su 40 %.

### Daño

- El crítico se aplica al daño base del ataque.
- Parry: x2 en el siguiente golpe, y x2,5 con Caela, escalable (Joel, 30-12-2026; antes, x3).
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
- El mismo destello avisa de las embestidas y los disparos (Joel, 26-12-2026): Squishy, 0,5 s antes (30-12-2026; antes, 0,3); Abomination, 0,5 s; Shooter, 0,4 s, en los que no se mueve. La duración es de Claude. Los disparos no son menos frecuentes por ello.
- Los enemigos pueden atravesarse, pero lo evitan en lo posible: ninguno cierra el paso a otro (Joel, 27-12-2026; antes, no podían pisarse). Cede el más lejano al jugador, que se aparta hacia un lado, a la mitad de su velocidad. No se apartan los jefes, los aturdidos ni los que embisten (Claude, por confirmar).
- Se quedan a una distancia desde la que el golpe llega al jugador y sobresale un poco por detrás. No se meten dentro de él.
- El daño por contacto se mantiene.
- Un enemigo que ha hecho daño, por contacto o con un ataque, no lanza otro ataque durante 1,5 s.

### Defensa

- Parry: ventana de 0,3 s (Joel, 26-12-2026; antes, 0,35).
- Tras recibir daño: 0,5 s de invulnerabilidad (Joel, 27-12-2026; antes, 1).
- Esquiva: 0,5 s de invulnerabilidad (Joel, 26-12-2026; antes, 0,4).
- Parry y esquiva comparten un cooldown de 1 s: usar uno bloquea también el otro (Joel, 24-12-2026; probó 1,5 s y el 27-12-2026 vuelve a 1). La energía ya limita su uso, y son difíciles de usar.
- **Dash libre (Joel, 28-12-2026).** Tras un parry con éxito, mientras dura la cámara lenta (1 s real), se puede hacer un dash sin esperar el cooldown y sin gastarlo. Cuesta sus 20 de energía. Solo uno por parry, aunque bloquee varios ataques. Al hacerlo terminan la cámara lenta y el parry. Reglas de Claude, por confirmar: la espera del parry sigue corriendo como si no se hubiera usado, y vale también con la Represalia de Caela.
- Los ataques enemigos se anuncian con una señal visual, como un destello o un círculo que se cierra.
- Los objetos y pistas de nivel no modifican el cooldown del parry. Las clases sí pueden: a Caela, un parry con éxito se la deja en 0,7 s.
- Un parry deja al enemigo 1 s sin moverse ni atacar (Joel, 26-12-2026).
- Reglas de Claude, por confirmar: solo aturde al dueño del ataque bloqueado, no a los demás. Si es una bala o un charco, también a su dueño, esté donde esté. A los jefes no.
- Un borde rojo rodea la pantalla, más intenso cuanta menos vida queda (Joel, 26-12-2026).

### Estabilidad

- Solo la reducen los ataques, según el arma. No influyen el daño, el crítico ni el multiplicador de parry.
- El golpe posterior a un parry quita el doble. Es fijo: ninguna mejora lo cambia (Joel, 26-12-2026). Si el golpe da varios impactos, solo cuenta para el primero.
- Al llegar a 0 queda rota durante 5 s, mientras se rellena.
- Al romperse, el enemigo pierde el ataque que preparaba y pasa 2 s sin moverse ni atacar (Joel, 26-12-2026). Los jefes también, desde el 27-12-2026: el ataque interrumpido cuenta como usado, con su espera. En el Acecho de Whus siguen siendo 3 s.

### Habilidades

- Las activas cuestan **focus** y además tienen cooldown (Joel, 25-12-2026; antes, solo focus):

| Levee | Xeno | Blade | Caela | Zhex |
|---|---|---|---|---|
| 15 s | 20 s, al terminar | 5 s (Joel, 27-12-2026; antes, 3) | 10 s | 12 s |

- El cooldown cuenta desde que se usa la habilidad, no desde que acaba (Claude, por confirmar).
- Cada clase tiene un focus máximo.
- El focus se recupera combatiendo (decisión de Joel del 23-12-2026, de momento):
  - Costes, máximos y ganancias se multiplicaron por 5 el 25-12-2026 (Joel), para que se noten los porcentajes bajos de ganancia de focus.
  - **Cada sala da de 100 a 150, al azar, entre todos sus enemigos** (Joel, 30-12-2026, al haber más salas y más cortas; antes, de 150 a 200). Se reparte según sus unidades: uno de 2 da el doble. Cada enemigo da la mitad al herirlo, por cuartos de vida, y la otra mitad al matarlo. Las salas con maletín, la supervivencia mejorada y la escena del crimen dan unos 170, de 150 a 190 (30-12-2026; antes, unos 250). La ganancia de focus del jugador multiplica lo que recibe, también de los jefes.
  - Solo cuentan los que mata el jugador: ni los que quedan al acabar una supervivencia ni un Kamikaze que explota.
  - En los jefes, cada 1 % de vida quitado da de 2 a 8, al azar, y matarlo, 75. Son unos 575 por jefe. Joel pidió bajarlo un poco el 26-12-2026 (antes, de 2 a 10 y 100: unos 700); los números son de Claude.
  - Ya no se reduce por los enemigos vivos (Joel, 28-12-2026). Tampoco con los jefes: dan algo más que antes si tienen esbirros vivos.
  - Los enemigos invocados no dan focus.

---

## 3. Clases

### En desarrollo

Las cifras corresponden a las versiones "rework", que son las vigentes.

| Clase | Vida | Energía | Daño melee / dist. | Velocidad | Munición | Focus (coste / máx.) | Armas |
|---|---|---|---|---|---|---|---|
| Levee | 100 | 50 | 10 / 12 | 10 | 100 | 300 / 450 | Espada, pistola |
| Xeno | 120 | 50 | 10 / 10 | 8 | 30 | 500 / 600 | Maza, escopeta |
| Blade | 80 | 75 | 13 / 11 | 12 | 250 | 150 / 200 | Daga, subfusil |
| Caela | 70 | 60 | 12 / 12 | 10 | 40 | 200 / 300 | Lanza, ballesta |
| Zhex | 80 | 40 | 8 / 10 | 10 | 50 | 250 / 400 | Hoz, rifle |

Crítico base: 10 % de probabilidad y 150 % de daño. Levee suma 10 % y 50 % con su pasiva.

**Levee: crítico en área** (rework V.2 de Joel, 26-12-2026). Su daño a distancia baja de 15 a 12 (Joel, 29-12-2026).
- Pasiva, Deductor: la velocidad por encima de la base da un 500 % de ella como probabilidad de crítico: 5 puntos por cada punto. Un crítico da 1 de deducción, como mucho 1 por segundo. Cada una da un 3 % de velocidad. Máximo, 6. Tras 10 s sin ganar ninguna, se pierde una cada 5 s, sin espera para volver a llenarla.
- Con 6 dejan de perderse y la barra, morada, se pone roja. 1 s después, el siguiente disparo hace un 250 % de su propio daño al enemigo que impacte. Si es crítico, los enemigos a 4 o menos del golpeado reciben un 25 % de ese daño (Joel, 30-12-2026; antes, toda la sala: la limpiaba entera). Acierte o no, la barra se vacía. Sin gastarla, se vacía a los 6 s.
- Al vaciarse la barra roja, gastada o no, no se puede llenar durante 12 s, salvo con la activa.
- Activa, Hiperconcentración: da las 6 de deducción y marca 5 s al enemigo más cercano al cursor. El marcado recibe un 50 % más de daño, y los demás, un 10 % del que reciba él. Si muere marcado, no hay espera para volver a llenar la barra.
- Reglas de Claude, por confirmar:
  - El ejemplo de Joel (12 de velocidad = 20 % de crítico) no cuenta el 10 % que da la propia pasiva: en el juego, 12 de velocidad son un 30 %.
  - Los 6 s de la barra roja cuentan desde que se llena.
  - En armas con varios perdigones, el 250 % solo vale para el primero.
  - Si el marcado muere con la barra aún llena, se perdona la siguiente espera.
  - La marca no tiene distancia máxima. Antes, 2,5 m.

**Xeno: golpes recibidos convertidos en daño** (rework de Joel, 26-12-2026)
- Pasiva, El Inmortal: gana como coraza un 50 % del daño recibido, hasta un 75 % de la vida máxima. Suma un 7,5 % de la coraza a los dos daños. No se pierde con el tiempo: dura hasta usar la activa.
- Activa, Implacable: gasta toda la coraza y cura 20 más un 30 % de ella (Joel, 27-12-2026; antes, 50 %). Mientras dura, los golpes no dan coraza, tiene el doble de alcance cuerpo a cuerpo y hace un 30 % más de daño cuerpo a cuerpo y un 40 % más a distancia. A los 5 s empieza a perder un 4 % de la vida máxima por segundo, y un 30 % de lo que pierde se convierte en coraza (Joel, 27-12-2026; antes, 50 %). Termina al quedar con un 25 %, o al pulsar otra vez, sin gastar focus. Solo se puede terminar a mano pasados 5 s, y los 20 s de cooldown empiezan al terminar.
- Reglas de Claude, por confirmar: la coraza no reduce el daño, solo lo que Joel describe; el alcance y el daño extra siguen mientras pierde vida; esa pérdida da coraza, pero no cuenta como golpe para los objetos.
- El 26-12-2026 Joel le bajó antes la vida de 150 a 120: era con diferencia la clase más fácil. El 27-12-2026 le subió además el coste de la activa de 500 a 650 y el focus máximo de 600 a 650, para hacer sitio a las pistas clave. El 30-12-2026 los devuelve a 500 y 600, porque cada sala da menos focus. Por eso su tercera pista de la activa baja a 400 (Claude, por confirmar): si no, no haría nada.

**Barra de la pasiva** (Joel, 26-12-2026). Sobre los huecos de objetos, con su nombre y sus cargas:

| Clase | Nombre | Color | Qué mide |
|---|---|---|---|
| Levee | Deducción | Morado; rojo llena | Cargas, o los segundos de espera |
| Xeno | Coraza | Verde claro | Coraza actual y máxima |
| Blade | Eco | Negro | Tiempo de vida del eco, que es también lo que falta para dejar otro |
| Caela | Ímpetu | Rojo fuerte | Cargas, hasta 8 |
| Zhex | Hambre | Granate; blanco llena | De 0 a 100 |

**Pausa entre combates (Joel, 27-12-2026).** Desde que termina una sala hasta que aparecen los primeros enemigos de la siguiente no corre el tiempo para perder Ímpetu, deducción ni Hambre, ni los 6 s de la barra roja de Levee. Sí siguen los cooldowns, los 12 s sin poder llenar Deducción, el eco de Blade, los efectos de los objetos y la vida que gasta la activa de Xeno.

**Blade: ecos y movilidad**
- Pasiva: cada dash deja un eco de 5 s que imita los ataques con 25 % más de daño. Solo puede dejar uno cada 5 s (Joel, 25-12-2026). El máximo sigue siendo 2, pero con esos tiempos nunca hay más de uno.
- El eco golpea cuerpo a cuerpo en 360 grados, con el alcance del arma, y dispara un 37,5 % más rápido que Blade (Joel, 27-12-2026; antes, 75 %): 11 disparos por cada 8.
- Activa: cuesta 150 de focus (Joel, 27-12-2026; antes, 100), así que con 200 de máximo guarda un uso. Se teletransporta al eco más próximo a caducar. Este explota por 200 % del daño melee más 200 % del daño a distancia y quita la estabilidad que quitarían las dos armas juntas en 1 segundo, acertando todo y con su cadencia base: la velocidad de ataque del jugador no la sube (Joel, 28-12-2026). Con casi todas las armas son unos 40. Después, +30 % de velocidad durante 1 s. Al llegar es invulnerable 0,5 s, sin contar como dash ni como parry.

**Caela: parry y contraataque** (rework V2 de Joel, 27-12-2026, con ajustes de Claude aprobados; ese día la rebaja: daño base de 15 a 12, y el doble de cargas con menos efecto cada una)
- Pasiva, Espíritu luchador: el parry cuesta un 25 % de la energía normal. Un parry con éxito deja la espera en 0,7 s; fallarlo, en el segundo de siempre (Joel, 27-12-2026, al bajar la de todos; antes, 1 y 1,5).
- Un parry con éxito da 1 carga de Ímpetu, aunque bloquee varios ataques. Máximo 8. Cada una suma 0,125 al multiplicador de parry y un 10 % a los dos daños: con todas, +1 y un 80 %. Tras 8 s sin conseguir ninguna se pierde una, y después otra cada 4 s.
- Activa, La vigilante de Ephidra: solo con 6 cargas o más. Las gasta todas y entra 1 s en Represalia, que bloquea como un parry y conserva el efecto de las cargas hasta que acaba.
- Al primer enemigo que la golpee le devuelve un 500 % del mayor de sus dos daños, con el multiplicador de parry. El golpe explota: 200 % a los demás en 3 unidades, sin ese multiplicador. Recupera 4 cargas, y el enemigo no queda marcado para otro golpe.
- Si nadie la golpea, recupera 2 cargas y la mitad del focus.
- Reglas de Claude, por confirmar:
  - Al contraatacar no recibe daño durante 0,3 s. Sin eso, rodeada, el siguiente golpe llegaría en el mismo instante.
  - El contraataque puede ser crítico, no quita estabilidad y sí aturde 1 s, como cualquier parry. La explosión no es un golpe: ni crítico ni estabilidad.
  - Durante Represalia se puede mover y atacar con normalidad.
  - El ataque devuelto cuenta como un parry para los objetos.
  - Si el ataque es una bala, la explosión sale donde está quien la disparó.

**Zhex: heridas y hambre** (rework V2 de Joel, 27-12-2026, con ajustes de Claude aprobados)
- Pasiva, El quinto devorador. **Herida:** cada disparo que acierta guarda en el enemigo un 75 % de su daño final, sin máximo. Cada segundo hace un 25 % de lo que queda y lo resta. Un segundo no puede hacer más del 150 % de la suma de los dos daños: 27 a nivel 1. A los 5 s sin recibir un disparo (Joel, tras probarlo; antes, 2) se pausa, pero no se pierde.
- **Contagio:** un golpe cuerpo a cuerpo a varios enemigos suma a los demás un 20 % de la herida mayor, también a los que no tenían, y reactiva las que estaban en pausa. Nadie puede superar así la herida de quien contagia.
- **Plaga:** si un enemigo muere herido, lo que quedaba pasa al más cercano a 6 unidades o menos.
- **Hambre:** de 0 a 100. Sube 6 por segundo con un enemigo sufriendo cualquier daño con el tiempo y 3 más por cada otro (Joel; antes, 2), hasta 14. Una herida en pausa no cuenta. Tras 8 s sin ninguno, baja 10 por segundo. Al llegar a 100 ya no baja.
- **Mordisco:** con 100, el siguiente golpe cuerpo a cuerpo a un enemigo herido devora las heridas de todos los golpeados y hace de golpe el 200 % de lo que quedaba. Cura un 4 % de la vida máxima por enemigo, hasta un 12 % (Joel; antes, 20 %). No es crítico, no contagia y deja la barra a 0.
- Ni la herida ni el Mordisco se vuelven a multiplicar por nada.
- Activa, Ritual: 0,75 s quieto y después una zona de 4 unidades en el cursor, durante 3 s. Cada enemigo que la toca recibe, una vez, una herida del 400 % de la suma de los dos daños y da 10 de Hambre, hasta 40 por ritual. Dentro van un 40 % más lentos (20 % los jefes) y su herida no se pausa.
- Reglas de Claude, por confirmar:
  - Cuando un segundo fuera a hacer menos de 1 de daño, la herida hace todo lo que queda y termina.
  - El disparo que mata no deja herida: la plaga solo pasa la que ya tenía.
  - La plaga y el contagio reactivan la herida 5 s, como un disparo.
  - Un golpe cuerpo a cuerpo a un solo enemigo no reactiva su herida.
  - Un jefe invulnerable no gasta herida ni puede ser devorado.
  - Durante los 0,75 s del Ritual se puede atacar y hacer parry. El dash protege, pero no mueve. La zona sale donde esté el cursor al acabar.
  - Un punto bajo el enemigo crece con la herida, y se apaga en pausa.
  - Los rebotes de los Chakrams no contagian ni devoran: solo el golpe directo.

### Pistas clave: mejoras de cada clase (Joel, 27-12-2026)

Cómo se consiguen está en la sección 5, Pistas. En cada habilidad van en orden: para la 3 hacen falta la 1 y la 2. Los números sustituyen a los normales.

| Clase | | 1 | 2 | 3 | 4 |
|---|---|---|---|---|---|
| Levee | Pasiva | Lanzar el disparo deductor da un 5 % de la munición máxima | Disparo deductor al 350 % | Los cercanos reciben un 40 % | Siempre crítico, y toda la probabilidad de crítico se suma al daño crítico, solo en ese disparo |
| Levee | Activa | Los demás reciben un 15 % | Marca hasta a 2 | Los marcados reciben un 65 % más | Marca hasta a 3 |
| Xeno | Pasiva | Al usar la activa conserva un 25 % de la coraza | Un 75 % del daño recibido es coraza | Coraza máxima, el 100 % de la vida máxima | Un 10 % de la coraza a los dos daños |
| Xeno | Activa | Pierde un 2,5 % de vida por segundo | Cooldown de 15 s, y daño +50 % y +60 % | Cuesta 400 | Un 50 % de lo que pierde es coraza |
| Blade | Pasiva | El eco y su espera, 4 s | El eco hace un 35 % más | 1 unidad más de alcance del eco y un 42,5 % más de cadencia | Matar con el eco da un 5 % de la munición y un 20 % de la energía máximas |
| Blade | Activa | Deja otro eco donde estaba, con el tiempo que le quedaba al anterior | Romper la estabilidad de alguien con la explosión da 40 de focus, una vez por uso | Velocidad durante 2 s y explosión de 225 % más 225 % | Focus máximo, 300 |
| Caela | Pasiva | Las cargas empiezan a perderse a los 12 s | Con todas las cargas, +1,5 de multiplicador y un 100 % de daño | Tras un parry con éxito, 0,5 s de espera | Un mismo parry da hasta 2 cargas |
| Caela | Activa | Cuesta 150 | Represalia dura 2 s | Contraatacar cura un 20 % de la vida máxima | Devuelve un 400 % de la suma de los dos daños, y un 175 % a los cercanos |
| Zhex | Pasiva | Contagia un 30 % | La herida guarda el 100 % | La plaga pasa a los 2 más cercanos. Si llega a los 2, la herida de cada uno no puede quedar más de un 40 % por encima de la del muerto. Si solo hay 1, la recibe entera, sin límite | El Mordisco gasta solo el 50 % de las heridas, con el mismo daño, y deja 20 de Hambre |
| Zhex | Activa | Cuesta 200 | Herida del 500 % | La ralentización sigue 3 s al salir, y solo 0,25 s quieto | Al terminar, un Mordisco a todos los que tocaron la zona, sin gastar Hambre |

Reglas de Claude, por confirmar:
- **Levee:** con varios marcados, basta con que muera uno para quitar la espera. Un marcado recibe la parte de otro, pero no la vuelve a repartir. La probabilidad de crítico que se suma es la que tenía al disparar, con sus 6 cargas.
- **Xeno:** la activa cura según toda la coraza que había, aunque conserve una parte. Lo conservado sigue sumando daño mientras dura.
- **Blade:** el 35 % vale también para la explosión del eco, como ya pasaba con el 25 %. Las muertes por la explosión cuentan como muertes del eco. El eco que deja la activa no cambia la espera del dash.
- **Caela:** los 12 s son hasta perder la primera carga; las siguientes se pierden cada 4 s. El 175 % es también de la suma de los dos daños. Si nadie la golpea recupera la mitad de lo que ha pagado: 75.
- **Zhex:** quien ya supera el límite de la plaga no pierde herida, pero se reactiva igual. El Mordisco del ritual respeta el máximo de cura del 12 % y, con la cuarta de la pasiva, también gasta solo la mitad. La ralentización dura 3 s más también para los que están dentro cuando acaba la zona.

La primera de la pasiva de Blade busca comodidad, no daño: recolocar antes el eco (Joel, 27-12-2026).

Dudas de equilibrio de Claude, para decidir jugando:
- **Zhex, plaga a 2:** con todos los enemigos heridos por igual, el límite puede hacerla algo peor que no tenerla. Tres con 100: sin la mejora quedan 200 y 100, y con ella, 140 y 140. Gana cuando los de alrededor tienen poca herida.
- **Blade, activa 1:** el eco que deja dura menos de 5 s, que es el cooldown. Sirve para seguir atacando, pero no para volver a teletransportarse a él.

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
- Requisitos (Joel, 26-12-2026): desde el piso 3 y con nivel 10, la primera; desde el piso 6 y con nivel 20, la segunda. El herrero aparece en la siguiente sala de descanso en cuanto se cumplen.
- Se elige entre las dos evoluciones de cada arma que siga siendo base: 4 opciones la primera vez y 2 la segunda. Cada carta muestra el daño, la cadencia y la munición de antes y de después, y la pasiva.
- Reglas de Claude, por confirmar: es gratis, no se puede deshacer, y quien llega con las dos pendientes puede hacer las dos en la misma sala. Si se sale sin elegir, el herrero vuelve a estar en el descanso siguiente.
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
| Katana | Como la Espada | 100 % | 3 | El ataque es un dash corto hacia el cursor que daña a todos un 300 %, sin poder atacar mientras dura y con invulnerabilidad hasta 0,2 s después. Vuelve a estar listo tras 2 s sin atacar cuerpo a cuerpo | Levee, Selmon, Nyx, Blade, Kurai |
| Claymore | Como la Maza. Cargada, estocada | 400 % | 0,5 | Se mantiene para cargar, de 0,5 a 3 s, con un 40 % menos de velocidad. Cada 0,1 s suma 3,3 % de alcance (máximo 100 %) y 15 % de daño (máximo 850 %). Golpea al soltar. Esquivar o hacer parry cancela la carga | Levee, Selmon, Nyx, Xeno, Morph |
| Guadaña | Como la Maza | 330 % con un 10 % menos: 297 % | 1 | Atravesar enemigos con el dash los hace sangrar 3 s: 50 % del ataque cuerpo a cuerpo cada segundo. Uno por enemigo: repetirlo renueva la duración. Tras hacer sangrar, el siguiente ataque cuerpo a cuerpo, y solo ese, es un giro de 360 grados | Caela, Archivista, Zhex, Astra |
| Alabarda | Como la Espada | 225 % | 1,25 | 50 % más de alcance. Con el borde exterior hace un 325 %, que tiene prioridad | Xeno, Morph, Caela, Archivista |
| Chakrams | Como la Daga | 175 % | 2 | Golpea a un solo enemigo. Al acertar, un proyectil rebota entre enemigos a menos de 5 m, hasta 3 veces | Blade, Kurai, Zhex, Astra |
| Fusil automático | - | 45 % | 4,5 | Precisión del 85 %. Mejora al disparar seguido: 1 s, 50 % / 4,8 / 90 %; 2 s, 55 % / 5,1 / 95 %; 3 s, 60 % / 5,5 / 100 %. Se pierde tras 0,5 s sin disparar | Levee, Kurai, Morph, Blade, Nyx |
| Escopeta automática | - | 10 % por perdigón | 2 | 12 perdigones en 60 grados. Si aciertan 6 o más a un enemigo, lo queman 3 s: 50 % del ataque a distancia cada segundo | Blade, Nyx, Xeno, Archivista, Morph |
| Francotirador | - | 275 % | 0,8 | Atraviesa enemigos. Los que van detrás del primero reciben un 400 % | Zhex, Virex, Caela, Astra |
| Destrozadora | - | 180 % | 1,5 | Clava virotes de 6 s, 3 como máximo por enemigo. Reducen su velocidad hasta un 30 % y aumentan el daño que sufre hasta un 15 % | Caela, Astra, Xeno, Archivista, Morph |
| Magnum | - | 150 % | 1,5 | Tras la sexta bala no dispara durante 3 s y reinicia la cuenta. Disparo dorado, con un tercio de la probabilidad de crítico: 200 %, crítico asegurado y 30 % más de daño crítico. La sexta siempre es dorada | Levee, Kurai, Morph, Zhex |

**Energía de cada golpe cuerpo a cuerpo (Joel, 24-12-2026):** 15 dividido entre la cadencia del arma, sin contar los bonus del personaje. Va de 5 (Katana) a 30 (Claymore, cargada o no).

**Munición máxima (Joel, 25-12-2026; el doble que antes):** Fusil automático 700, Escopeta automática 320, Francotirador 160, Destrozadora 240 y Magnum 300. Armas base: escopeta 160, pistola 400, ballesta 100, subfusil 800 y rifle 200.

Color de los números del daño con el tiempo: quemadura, naranja; sangrado, rojo sangre; la herida de Zhex y su Mordisco, negro, con un borde blanco para que se lea sobre el fondo.

### Valores que puso Claude, por confirmar

Joel no los había definido. Se cambian en el asset del arma o en el prefab de su pasiva.

- **Katana:** el dash avanza 3 unidades en 0,14 s. El golpe normal es de 110 grados; el documento de Joel dice 110 y también 120.
- **Guadaña:** el documento da un daño y además un cambio (-10 %). Se han aplicado los dos.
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
- **Katana y Chakrams (Joel, 28-12-2026):** la Katana sube de 90 a 100 % y su dash, de 270 a 300 %. Los Chakrams bajan de 210 a 175 %: hacen 350 a un objetivo, más los rebotes, y siguen por encima de la Katana (300). Claude proponía 140 %, pero Joel prefiere que el cambio se note menos.
- **Alabarda:** 406 con la punta. Propuesta: 200 % y 300 %.
- **Claymore:** cargar 3 s y esperar 2 s da 170; sin cargar, 200. Propuesta: tras un golpe cargado, esperar solo 0,5 s.
- **Magnum:** unos 229 con los críticos de Levee, frente a 396 del Fusil al máximo. Propuesta: recargar en 2 s.

---

## 5. Progresión y objetos

### Pistas

- **De nivel:** una elección entre 3 por cada nivel ganado, al terminar la sala. Mejoran estadísticas y tienen rareza (más abajo, "Pistas de nivel").
- **Clave** (Joel, 27-12-2026): mejoran la pasiva o la activa. Al terminar cada piso impar (1, 3, 5 y 7), antes de poder bajar, sale un panel con las 8 mejoras del personaje a la vista. Solo se puede elegir la siguiente de la pasiva o la siguiente de la activa. Son 4 elecciones por run: 4 de la misma, 3 y 1, o 2 y 2. Las mejoras están en la sección 3.
  - Reglas de Claude, por confirmar: salen después de las pistas de nivel, no se pueden cambiar por oro y no se puede cerrar el panel sin elegir.
- **De pacto:** un beneficio fuerte y una penalización fuerte. Solo en salas de pacto.

### Niveles del jugador (aprobado por Joel el 25-12-2026)

- Nivel máximo: 30. Dura lo que la run.
- **Vida máxima:** cada nivel suma un 7 % de la base de la clase, siempre la misma cantidad. A nivel 30, x3,03.
- **Daño cuerpo a cuerpo y a distancia (Joel, 26-12-2026):** lo que suma cada nivel crece poco a poco. Empieza en el 7 % de la base, al llegar al nivel 2, y es x2,5 (un 17,5 %) desde el nivel 25. Solo crece el daño del personaje: el daño fijo del arma y las pistas no cambian con el nivel.
- Se aplica al momento, y cura la vida ganada.

| Nivel | 5 | 10 | 15 | 20 | 25 | 30 |
|---|---|---|---|---|---|---|
| Daño, sobre la base | x1,31 | x1,79 | x2,4 | x3,11 | x3,94 | x4,82 |
| Con el 7 % fijo de antes | x1,28 | x1,63 | x1,98 | x2,33 | x2,68 | x3,03 |

El daño por nivel de esta tabla va del nivel 2 al 25:

| Clase | Vida por nivel | Daño CaC | Daño a distancia | Vida a nivel 10 / 20 / 30 |
|---|---|---|---|---|
| Levee | 7 | 0,7 a 1,75 | 0,84 a 2,1 | 163 / 233 / 303 |
| Xeno | 8,4 | 0,7 a 1,75 | 0,7 a 1,75 | 196 / 280 / 364 |
| Blade | 5,6 | 0,91 a 2,28 | 0,77 a 1,93 | 130 / 186 / 242 |
| Caela | 4,9 | 0,84 a 2,1 | 0,84 a 2,1 | 114 / 163 / 212 |
| Zhex | 5,6 | 0,56 a 1,4 | 0,7 a 1,75 | 130 / 186 / 242 |

### Experiencia (aprobado por Joel el 25-12-2026)

Pasar del nivel 1 al 2 cuesta 200. Cada nivel siguiente cuesta lo del anterior + 30 + 12 x el nivel actual. Al subir, la barra vuelve a 0 y lo que sobra pasa al siguiente nivel.

| Nivel actual | 1 | 2 | 3 | 5 | 10 | 15 | 20 | 25 | 29 |
|---|---|---|---|---|---|---|---|---|---|
| Cuesta | 200 | 254 | 320 | 488 | 1118 | 2048 | 3278 | 4808 | 6248 |

Lo que da cada enemigo, siendo n su nivel. Los que no son jefes dan el 120 % de la experiencia de esta tabla y el 120 % de su oro (30-12-2026, con 55 salas; con 68, el 100 y el 85 %). Los invocados y los que mueren al acabarse el tiempo no dan nada.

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

El valor sale al azar dentro del tramo de su rareza, con un decimal. La reliquia es fija. Joel las baja el 27-12-2026: todas al 75 %, menos el crítico, con reliquias de 10 (antes, 12) y 20 (antes, 32). Valen también para las del vendedor. Los objetos no cambian. Las dos velocidades de ataque suben un 25 % el 30-12-2026 (Joel).

| Estadística | Común | Rara | Única | Legendaria | Reliquia |
|---|---|---|---|---|---|
| Vida máxima (%) | 2,3-4,4 | 4,5-7,4 | 7,5-8,5 | 8,6-11,2 | 11,3 |
| Daño cuerpo a cuerpo (%) | 3-4,4 | 4,5-5,9 | 6-7,4 | 7,5-9,7 | 9,8 |
| Daño a distancia (%) | 3,8-5,2 | 5,3-6,7 | 6,8-8,2 | 8,3-10,4 | 10,5 |
| Energía máxima (%) | 5,3-7,4 | 7,5-9,7 | 9,8-11,9 | 12-14,9 | 15 |
| Regeneración de energía (%) | 3-4,4 | 4,5-5,9 | 6-7,4 | 7,5-9,7 | 9,8 |
| Velocidad de ataque CaC (%) | 1,9-3,2 | 3,3-4,7 | 4,8-6 | 6,1-8,4 | 8,5 |
| Velocidad de ataque a distancia (%) | 1,9-3,2 | 3,3-4,7 | 4,8-6 | 6,1-8,4 | 8,5 |
| Probabilidad de crítico (puntos) | 2,5-4,1 | 4,2-5,7 | 5,8-7,4 | 7,5-9,9 | 10 |
| Daño crítico (puntos) | 6,3-9,3 | 9,4-12,4 | 12,5-15,5 | 15,6-19,9 | 20 |
| Velocidad de movimiento (%) | 1,1-1,8 | 1,9-2,5 | 2,6-3,3 | 3,4-4,4 | 4,5 |
| Ganancia de focus (%) | 2,3-4,4 | 4,5-7,4 | 7,5-8,5 | 8,6-11,2 | 11,3 |

Los valores se pueden ajustar mientras los tramos sean seguidos, no se solapen y la reliquia sea fija.

**Reglas que puso Claude al programarlo, por confirmar:**
- La vida y la energía ganadas con una pista llegan llenas, como al subir de nivel.
- Tras el último jefe no se eligen pistas: la run ya ha terminado.
- Las cartas no responden durante el primer medio segundo, para no elegir una sin querer.

### Objetivo de poder

Estimación con pistas, sin evoluciones ni objetos. Es cuántos golpes más que a nivel 1 aguanta un enemigo, si el jugador lleva el nivel esperado:

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Enemigo normal | x1,4 | x2,1 | x2,6 | x3,1 | x3,9 | x4,4 | x5 | x5,5 |
| Jefe (Nhoi) | - | x3,3 | - | x4,5 | - | x5,5 | - | x6,3 |

Es la estimación del 26-12-2026, ajustada a la última curva de vida enemiga y a la rebaja de pistas del 27-12-2026. La rebaja sale de simular runs que eligen siempre la carta que más daño da, así que es el caso en que más se nota. Si el jefe del piso 8 se hace largo, Claude propone bajarle la vida antes que volver a subir las pistas. No cuenta que el daño fijo del arma no sube, así que las armas con mucho daño fijo, como la Pistola, notan menos los niveles.

El resto lo ponen las evoluciones, que multiplican el daño por 1,8 más o menos, y los objetos: los 6 juntos deberían dar algo más de x3. Joel quiere que los objetos sean fuertes. Con seis buenos salen entre x3 y x3,3 (estimación de Claude, sin comprobar jugando).

### Objetos

La velocidad de movimiento que dan los objetos es un tercio de la primera versión (Joel, 27-12-2026). Las tablas ya llevan el valor nuevo.

Decidido por Joel el 25-12-2026:
- Se llevan 6 como máximo. Salen de los maletines (más abajo), que se recogen con la tecla de interactuar, y del vendedor.
- Con los 6 huecos llenos, el juego se detiene y pregunta cuál se cambia. El que se quita se queda en el suelo.
- Comunes y raros solo dan estadísticas. Únicos, legendarios y reliquias tienen además una pasiva.
- La probabilidad de cada rareza cambia poco a poco con el piso. Los legendarios salen desde el piso 3 y las reliquias, desde el 5, con la mitad de probabilidad que antes (Joel, 26-12-2026). Lo que pierden se reparte entre las otras tres, en proporción a lo que tenían (Claude, por confirmar):

| Piso | Común | Raro | Único | Legendario | Reliquia |
|---|---|---|---|---|---|
| 1 | 37,2 % | 31,9 % | 30,9 % | - | - |
| 2 | 34,4 % | 31,3 % | 34,3 % | - | - |
| 3 | 30 % | 29,2 % | 36,1 % | 4,6 % | - |
| 4 | 26,7 % | 28,2 % | 39,4 % | 5,7 % | - |
| 5 | 22,8 % | 26,7 % | 42 % | 6,8 % | 1,6 % |
| 6 | 19,2 % | 25,6 % | 45,3 % | 7,9 % | 1,9 % |
| 7 | 15,5 % | 24,5 % | 48,8 % | 8,9 % | 2,2 % |
| 8 | 11,7 % | 23,3 % | 52,5 % | 10 % | 2,5 % |

A cambio, Joel subió el 26-12-2026 las estadísticas de los comunes y raros un 50 % y las de los únicos un 20 %, sin tocar sus pasivas. Las tablas ya tienen los valores nuevos.

**Cómo se ven.** Al poner el ratón encima sin atacar, sale un panel (al momento en el suelo y tras 1 s en un hueco; Joel, 26-12-2026) con nombre, rareza, estadísticas y pasiva, donde quepa. Abajo en el centro están los 6 huecos y, encima, la barra de la pasiva y las ventajas y desventajas con duración: icono, reloj y flecha blanca hacia arriba o roja hacia abajo. También se ven en la pausa.

**Comunes**

| Objeto | Estadísticas |
|---|---|
| Punta mellada | +10 puntos daño crítico |
| Vendas limpias | +12 % vida |
| Contrapeso | +0,25 mult. de rotura |
| Guantelete abollado | +0,5 mult. de parry |
| Martillo percutor | +7,5 % vel. de ataque a distancia |
| Mango de cuero | +7,5 % vel. de ataque CaC |
| Puntas perforadoras | +10 % daño a distancia |
| Hoja afilada | +10 % daño CaC |
| Anilla puntiaguda | +7,5 puntos prob. crítico |
| Café cargado | +11,25 % ganancia de focus |

**Raros**

| Objeto | Estadísticas |
|---|---|
| Lente de éter | +15 % daño a distancia, +22,5 % ganancia de focus |
| Demoledor | +15 % daño CaC, +0,375 mult. de rotura |
| Corazón deshilachado | +18 % vida, +15 % daño CaC |
| Munición pulida | +15 % daño a distancia, +15 puntos daño crítico |
| Mango profesional | +22,5 % energía, +0,55 mult. de parry |
| Vela ritual | +15 % daño CaC, +22,5 % ganancia de focus |
| Hoja de plata | +15 % daño CaC, +15 puntos prob. crítico |
| Gatillo suave | +15 % vel. de ataque a distancia, +5 % vel. de movimiento |
| Raíces extrañas | +18 % vida, +18 % regen. de energía |
| Mil cortes | +15 % vel. de ataque CaC, +5 % vel. de movimiento |

**Únicos**

| Objeto | Estadísticas | Pasiva |
|---|---|---|
| Adrenalina | +18 % vel. de ataque a distancia, +6 % vel. de movimiento | Matar da +1,67 % de vel. de movimiento durante 6 s. Hasta 2 cargas, cada una con su tiempo |
| Espejo agrietado | +18 % daño CaC, +0,6 mult. de parry | Un parry acertado devuelve un 20 % de la energía máxima, una vez por parry |
| Manto de la secta | +18 % daño CaC, +27 % ganancia de focus | Al usar la activa, +6,67 % de vel. de movimiento durante 3 s |
| Chapa de detective polvorienta | +18 % daño a distancia, +27 % ganancia de focus | Al empezar cada sala, un 15 % del focus máximo |
| Corazón puro | +19,2 % vida, +30 % energía | Una vez por piso, si un golpe deja la vida por debajo del 25 %, cura hasta el 50 %. No evita la muerte |
| Munición plateada | +18 % daño a distancia, +18 puntos daño crítico | Matar con un crítico a distancia devuelve un 2 % de la munición máxima, una vez cada 15 s (Joel, 29-12-2026; antes, un 3 % sin espera: siempre iba al máximo) |
| Cartel de se busca: Veyra | +18 % daño a distancia, +0,45 mult. de rotura | El enemigo con más vida actual de la sala recibe un 12 % más de daño |
| Figurita de Whus | +18 % vel. de ataque CaC, +6 % vel. de movimiento | Tras esquivar, +20 % de daño durante 1 s |
| Ganas de vivir | +19,2 % vida, +18 % daño a distancia | Con la mitad de la vida o menos, +12 % de daño |

**Legendarios**

| Objeto | Estadísticas | Pasiva |
|---|---|---|
| Sello de Apocalips | +20 % daño CaC, +30 % ganancia de focus, +21 % regen. de energía | Al usar la activa, +25 % de daño durante 5 s |
| Colmillos chupasangre | +22 % vida, +21 % regen. de energía, +20 % daño a distancia | Matar cura un 1 % de la vida máxima. Los dos daños suben un 1 % por cada 15 de vida máxima |
| Hoja cristalizada | +20 % daño CaC, +20 % vel. de ataque CaC, +20 puntos prob. crítico | Los golpes CaC hacen sangrar: un 20 % del daño CaC por segundo, 5 s |
| Figurita de Rhak | +20 % daño CaC, +20 % daño a distancia, +0,5 mult. de rotura | Romper la estabilidad de un enemigo provoca una explosión de 3 m de diámetro: un 200 % del daño más alto |
| Peluche de foca | +22 % vida, +35 % energía, +0,75 mult. de parry | +2,5 % a los dos daños por cada 200 de oro que se lleve. Máximo, 40 % |
| Chapa de detective senior | +20 % daño a distancia, +6,67 % vel. de movimiento, +30 % ganancia de focus | Matar da 5 de focus fijo y, durante 5 s, +10 puntos de crítico y +20 de daño crítico |
| Munición espectral | +20 % daño a distancia, +20 % vel. de ataque a distancia, +6,67 % vel. de movimiento | Cada impacto a distancia daña a otro enemigo a 5 m o menos, con un 25 % de ese daño |
| Corazón inquebrantable | +22 % vida, +35 % energía, +20 % daño CaC | Un golpe mortal deja con 1 de vida y 4 s de invulnerabilidad. Se recarga al matar a un jefe |
| Munición matavampiros | +22 % vida, +20 % daño a distancia, +20 puntos daño crítico | Los enemigos por debajo del 35 % de vida reciben un 20 % más de daño a distancia |
| Cartel de se busca: Jarek | +20 % daño CaC, +20 % vel. de ataque CaC, +6,67 % vel. de movimiento | Matar da +20 % a las dos vel. de ataque durante 4 s |

**Reliquias**

| Objeto | Estadísticas | Pasiva |
|---|---|---|
| El abismo | +25 % vida, +25 % regen. de energía, +25 % daño CaC | Los enemigos por debajo del 20 % de vida mueren. A los jefes les hace, una vez, un 500 % del daño más alto |
| El nacimiento de Elias | +25 % daño CaC, +40 % ganancia de focus, +25 % regen. de energía | Al usar la activa, devuelve un 25 % del focus gastado y, por cada punto, +0,1 % a los dos daños durante 5 s |
| Fatiga al contacto | +25 % daño CaC, +25 % daño a distancia, +0,75 mult. de rotura | La estabilidad sigue rota 2,5 s más |
| Frenetismo | +25 % daño a distancia, +25 % vel. de ataque a distancia, +10 % vel. de movimiento, -20 % vida | La mitad de la vel. de movimiento extra se suma a las dos vel. de ataque |
| Máscara de Liar | +25 % daño CaC, +25 % vel. de ataque CaC, +10 % vel. de movimiento | Esquivar deja una copia que explota a los 0,5 s: un 100 % del daño más alto a 3 m o menos |
| Alma de Phel | +25 % daño CaC, +25 % vel. de ataque CaC, +30 puntos daño crítico | Los golpes CaC hacen sangrar a quien no tenga un daño con el tiempo: un 50 % del daño CaC por segundo, 3 s |
| Ojo de Virelia | +25 % daño a distancia, +30 puntos prob. crítico, +30 puntos daño crítico | Cada punto de crítico por encima de 100 da 2,5 de daño crítico |

"Daño más alto" es el mayor de los dos daños del jugador, cuerpo a cuerpo o a distancia.

**Reglas que puso Claude, por confirmar:**
- No salen objetos que ya se llevan.
- Al coger o cambiar un objeto, la vida y la energía conservan su proporción. Si llegaran llenas, soltar y coger el mismo curaría gratis.
- Los aumentos de daño de varias pasivas se suman entre sí: dos de +20 % dan +40 %.
- El daño de las pasivas no es un golpe: ni crítico, ni gasta el parry, ni activa otros objetos de "al golpear".
- Un enemigo tiene un solo sangrado: se queda el que más daño tenga por hacer. El 20 % de Hoja cristalizada y el 50 % de Alma de Phel son por segundo.
- Los invocados no dan focus, munición ni vida con las pasivas de "al matar".
- Un objeto que se deja en el suelo recuerda si está gastado, y se pierde al salir de la sala.
- La lentitud de cargar la Claymore y la del parry no aparecen como desventajas.
- Los iconos son provisionales: el de la primera estadística de cada objeto.

**Ajustes propuestos por Claude, sin aprobar:**

| Objeto | Problema | Propuesta |
|---|---|---|
| Hoja de oro (única, sin programar): +30 % daño CaC, +15 puntos de crítico, y los enemigos sueltan un 5 % más de oro | Sueltan de 5 a 15: un 5 % es menos de 1 | +50 % de oro de enemigos y cajas |
| Expediente Cero (reliquia, sin programar): +50 % daño a distancia, +30 % vel. de movimiento, +40 % focus, y cada activa da +10 % de daño hasta acabar la sala, máximo 50 % | Depende de la clase: la activa de Blade cuesta 150 y la de Xeno, 650 | +1 % por cada 10 de focus gastado, máximo 50 % |
| Figurita de Rhak | 3 m de diámetro apenas sale del cuerpo del enemigo | 3 m de radio |
| El abismo, contra jefes | Un golpe del 500 % son unos cientos, contra miles de vida | Un 5 % de su vida máxima |

**Sinergia (Joel, 26-12-2026).** En una run, Joel reunió Munición matavampiros, El nacimiento de Elias, Frenetismo, Figurita de Rhak, Alma de Phel, Corazón puro y Hoja cristalizada, y no combinan. **Decisión de Joel: los objetos se quedan como están.** Tres mejoran solo el cuerpo a cuerpo, dos solo la distancia, y Alma de Phel y Hoja cristalizada compiten por el mismo sangrado. Propuestas de Claude, descartadas de momento:
1. Que el maletín dé a elegir entre 2 o 3 objetos. Es la que más control da al jugador.
2. Que el sorteo favorezca los objetos de las builds que ya se llevan. Cada objeto ya tiene la suya en el código.
3. Desmontar por oro los que sobran (más abajo, "Problema general").

**Los objetos nunca dan daño base (Joel, 29-12-2026).** Ni ellos ni sus pasivas. El daño base es solo el del personaje y lo que sube con el nivel. Los objetos lo aumentan en %.

**Rebaja de los objetos (Joel, 29-12-2026; hecha).** El daño, el daño crítico y los multiplicadores de parry y rotura, a la mitad; en los comunes, un tercio menos, para que no valgan menos que una pista. Lo que mejoran las pasivas no cambia, salvo Peluche de foca y Colmillos chupasangre. Las tablas ya llevan los valores nuevos. Los motivos: en una run de Joel, a nivel 16 y con 6 objetos, el daño a distancia es 166. Análisis de Claude:
- Sin objetos sería 41. Los seis multiplican el daño por 4, y por algo más de 5 con el crítico y la velocidad de ataque. El objetivo era x3.
- El problema no es la vida de los enemigos: sin objetos ya aguantan más golpes en cada piso.
- Dos pasivas pesan casi tanto como el resto. Peluche de foca da +60 % con 2465 de oro. Colmillos chupasangre sumaba 15 de daño base, y todos los porcentajes lo multiplicaban.
- Con la rebaja y los 12 de daño base de Levee, la misma build tendría unos 70, y los objetos multiplicarían el daño por algo menos de 3.

### Maletines (Joel, 25-12-2026)

Un maletín abierto da oro y deja un objeto.

| Dónde | Oro | Cuándo |
|---|---|---|
| Salas normales | 30-100 | Al azar, según la tabla de abajo |
| Descanso | 30-100 | Siempre |
| Jefe | 100-300 | Siempre, al derrotarlo |

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| En salas normales | 1 | 0-2 | 1-2 | 1-2 | 1-2 | 1-3 | 1-3 | 1-3 |

Son unos 12 por run. El piso 1 tiene siempre uno, para que el primer objeto llegue pronto (30-12-2026).

Una sala normal con maletín cambia, sin avisar al jugador:
- **Combate y supervivencia:** de 22 a 30 enemigos, en una sala de 40 x 40 (sección 6). La supervivencia, además, dura lo de la mejorada.
- **Despacho:** sala sin enemigos, con cajas y un maletín. Se reconoce por la puerta.

Reglas de Joel (28-12-2026):
- El tamaño de la sala no debe delatar el maletín antes de terminarla.
- Sale delante de las puertas, y ninguna deja pasar hasta abrirlo. Vale para todas las salas que lo dan, también el descanso y los jefes.
- La escena del crimen (sección 6) da siempre uno.

Reglas de Claude, por confirmar:
- La supervivencia mejorada del final de los pisos impares también da uno, aparte de la tabla.
- Si la siguiente sala tiene maletín, hay un 35 % de probabilidad de que una de las puertas sea un despacho, y nunca dos seguidos. Si se elige otra puerta, el maletín pasa a otra sala del piso: así el despacho no delata a las demás.
- El despacho tiene de 3 a 6 cajas.
- El texto no dice cuántas oleadas hay.
- El 30 % de los combates y supervivencias sin maletín también usan una sala de 40 x 40: ver una grande no asegura nada. Ver una pequeña sí dice que no hay.
- Si delante de las puertas hay un muro, el maletín sale en el sitio libre más cercano.

**Problema general, sin decidir.** Salen unos 28 maletines por run, sin contar las escenas del crimen (12 al azar, 8 de descanso, 4 de jefe y 4 de supervivencia mejorada) para 6 huecos. Se llenarían en el piso 2, y casi todo lo que venga después sobrará. Propuesta de Claude: poder desmontar un objeto por oro, según su rareza, desde el suelo o desde un hueco.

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
| Caja con oro | 30 % | 12-30 (Joel, 28-12-2026; antes, 20-50) |
| Caja con las dos cosas | 15 % | Las dos anteriores |
| Enemigo al morir | 30 %, igual en todos los tipos | 6-18 (el 120 % de 5-15) |
| Maletín (Joel, 25-12-2026) | Siempre | 30-100. El del jefe, 100-300 |
| Enemigo al morir, munición (Joel, 25-12-2026) | 10 % | 1,25-5 % del máximo del arma, como las cajas |

La munición de las cajas es la mitad de balas que antes (Joel, 25-12-2026). Como el máximo se dobló a la vez, el porcentaje queda en la cuarta parte. La munición con la que empieza cada clase no cambia.

Los invocados y las muertes por tiempo no sueltan nada. El conocimiento se redondea hacia abajo.

**Vendedor (Joel).** Los precios vuelven al inicial al salir de la sala.
- **Munición (25-12-2026):** un 20 % de la máxima por 100 de oro. El precio se duplica con cada compra (200, 400...). Con la munición llena no vende.
- **Pistas (26-12-2026):** 150 de oro la primera, y cada compra encarece la siguiente en 50 (200, 250...).
- **Objetos (28-12-2026):** ofrece 3, ordenados de menor a mayor rareza, y se pueden comprar todos. Salen con las mismas probabilidades por piso que en los maletines. Al poner el ratón encima se ve qué hace cada uno. Precios:

| Común | Raro | Único | Legendario | Reliquia |
|---|---|---|---|---|
| 50 | 100 | 250 | 500 | 1000 |

Reglas de Claude para los objetos comprados, por confirmar: los 3 son distintos y ninguno es de los que ya lleva el jugador. Con los 6 huecos llenos se elige cuál se cambia: se paga al elegir, cancelar no cuesta nada y el que se quita queda en el suelo, junto al vendedor. Cada vendedor trae otros, y el precio no cambia al comprar.

Reglas de Claude para las pistas compradas, por confirmar: se elige entre 3 cartas, como al subir de nivel, con las rarezas del nivel actual. Las cartas se pueden cambiar por oro. No se puede cancelar una vez pagada, y al elegir se vuelve a la tienda.

### Aspecto de los menús (Joel, 28-12-2026)

**Aspecto de píxeles (Joel, 30-12-2026; hecho).** En todos los menús, el HUD, los carteles y los números de daño. Joel pide una letra pixelada pero clara, como los números de daño de Silver Wolf nivel 999 en Honkai: Star Rail. Claude no ha podido ver esa referencia. Ha elegido Jersey, que es libre: la 15 para los textos y la 10, más gruesa, para el daño. Los bordes van en escalera, los botones tienen canto y el fondo lleva puntos.

**Fondo de los menús (Joel, 30-12-2026).** Una mesa de investigación en píxeles, con una lupa sobre una huella. Sale en el menú principal y, más oscura, en la elección de personaje, su ficha y la configuración. **Es arte provisional generado con IA (Claude):** solo sirve para ver cómo quedaría, y se sustituirá por el definitivo.

### Arte del juego (prueba del 30-12-2026)

**Es arte provisional generado con IA (Claude),** para ver cómo quedaría. Hechos Levee con sus 4 evoluciones, los 10 enemigos, los 4 jefes, las salas, las puertas y los portales. Los demás personajes y los árboles de Phel siguen siendo cuadrados. Joel los ha aprobado también en el juego (30-12-2026).

**Estilo (Joel, 30-12-2026):** muy poco detalle. Colores planos, sin texturas ni sombras, y figuras que se reconozcan por la silueta. Las dos primeras versiones tenían demasiado.

**Aspecto pedido por Joel (30-12-2026):**
- **Levee:** siniestro. Ropa negra y blanca con tonos grises o marrones. No se le ve la cara: es negra y solo se distinguen sus ojos blancos. Quieto, se tapa media cara ajustándose el sombrero hacia delante. Corre inclinado y sujetándolo, salvo si ataca o dispara. Pistola y arma cuerpo a cuerpo sencillas.
- **Evoluciones de Levee.** Claymore: un mandoble antiguo con toques negros. Katana: genérica. Magnum: un revólver elegante, disparado a la cintura como en el fanning y con una recarga sutil. Fusil automático: como una Thompson. **Cada personaje tendrá su propia estética para las evoluciones.**
- **Enemigos:** cada facción tiene su estética. Los Ángeles Caídos llevan toques negros, blancos y dorados. El Bruiser, fino y con las alas negras.
- **Puertas** simples, y **portales** para entrar en la run y bajar de piso: un borde dorado con el centro vacío, como los de Deadlock. Lo que gira apenas se ve.
- **Salas** oscuras, con antorchas en la pared: arriba, a los lados y junto a la entrada.
- **Los otros 9 enemigos, sin jefes:** diseños de Claude, aprobados por Joel y ya en el juego. Joel pidió el Squishy sin boca y los puños del Abomination sin dedos. Las balas del Shooter y del Gladiator son flechas de luz.
- **Jefes,** con la estética de Azazel, de The Binding of Isaac, y **más negro que blanco** (Joel, 30-12-2026). Sin animación de recibir daño: solo la de aturdido, en los umbrales y al romperse su estabilidad. Ya están en el juego. Las referencias son inspiración, no copia:
  - **Nhoi:** un guerrero viejo y enorme, de pie y encapuchado, con barba, guja, cuernos dorados y alas granates. Inspirado en Zaahen, de League of Legends.
  - **Whus:** un fantasma con forma de cubo y tentáculos, inspirado en el ghast de Minecraft. Anda con los ojos cerrados y llorando. Los abre, rojos, al cargar.
  - **Rhak:** una gárgola de seis alas, con dos cabezas de bestia y las costillas al aire. El pecho le brilla al atacar. Idea de Claude, porque la primera parecía inofensiva.
  - **Phel** (aprobado por Joel): una mole pesada, encorvada y peluda, de medio lado, inspirada en los wendigos. De ciervo solo tiene la cabeza, hundida entre los hombros, y unas astas grandes. Le arden los ojos y las grietas del cuerpo, y lleva ramas en la espalda. Con el brazo negro, que acaba en zarpa, invoca las Ondas.

**Matices de Claude, por confirmar:** Levee y el Bruiser llevan un contorno gris para que no se pierdan en el suelo oscuro. Terminar la run también es un portal. El color de cada tipo de sala ya no se ve en su puerta: queda su texto.

**Por decidir:** el Bruiser, el Kamikaze y los demás enemigos generales salen en todas las facciones. Con la segunda harán falta sus dibujos para cada una.

**Lo que necesita un personaje.** Vale para un artista, un pack o más arte provisional:
- Una sola imagen con fondo transparente. Cada fila es una acción y cada columna, un dibujo, siempre mirando a la derecha.
- 18 píxeles por unidad: el cuerpo del jugador mide 18 de ancho, y el de un Bruiser, 22 o 23. La cabeza y las armas pueden sobresalir.
- Los pies, siempre a la misma altura de su cuadro.

| Fila | Jugador (cuadro de 48 x 36) | Dibujos | Bruiser (cuadro de 56 x 40) | Dibujos |
|---|---|---|---|---|
| 1 | Quieto | 4 | Quieto | 2 |
| 2 | Andar | 4 | Andar | 4 |
| 3 | Golpe cuerpo a cuerpo | 3 | Golpe | 3 |
| 4 | Recibir daño | 2 | Recibir daño | 2 |
| 5 | Morir | 4 | Morir | 4 |
| 6 | Dash | 2 | Avisar del golpe | 3 |
| 7 | Parry | 2 | | |
| 8 | Disparar | 2 | | |
| 9 | Apuntar andando | 4 | | |

**Cada evolución de un personaje** lleva otra imagen, con cuadros de 88 x 54. Lo que un arma no usa se deja vacío:

| Fila | Acción | Claymore | Katana | Magnum | Fusil automático |
|---|---|---|---|---|---|
| 1 | Atacar | 3 | 3 | 4 | 2 |
| 2 | Golpe especial: estocada cargada o embestida | 3 | 3 | - | - |
| 3 | Preparar: cargar o recargar | 2 | - | 4 | - |
| 4 | Parry | 2 | 2 | - | - |
| 5 | Preparar andando | 4 | - | 4 | - |
| 6 | Apuntar andando | - | - | 4 | 4 |

**Los otros 9 enemigos** repiten las 6 filas del Bruiser: quieto, andar, golpe o embestida, recibir daño, morir y aviso. El Kamikaze usa la sexta para huir parpadeando. Algunos añaden otras:

| Enemigo | Cuadro | Fila 7 | Fila 8 |
|---|---|---|---|
| Squishy | 48 x 37 | Caído tras fallar | - |
| Shooter | 72 x 52 | Apuntar | Disparar |
| Trapper | 80 x 48 | - | - |
| Abomination | 112 x 70 | Levantar los puños | Golpe en área |
| Kamikaze | 88 x 62 | Hincharse | - |
| Necromancer | 80 x 62 | Invocar | - |
| Fallen Gladiator | 96 x 48 | Apuntar | Tres balas |
| Fallen Divinity | 80 x 62 | Oleada de cuchillas | - |
| Fallen Guardian | 144 x 78 | Proteger | - |

**Los jefes** usan las filas 1 a 5 para quieto, andar, golpe, aturdido y morir. Las demás son suyas:

| Jefe | Cuadro | Desde la fila 6 |
|---|---|---|
| Nhoi | 216 x 120 | Echar la guja atrás, embestir, clavar la guja, soltar las cuchillas |
| Whus | 184 x 124 | Cargar, Llamada, Rayo, Acecho |
| Rhak | 208 x 144 | Cargar, embestir, Cadenas, Láseres y Espiral, encogerse (Explosión), apuntar Agujas, lanzarlas |
| Phel | 248 x 196 | Echar el brazo atrás, bajar la cabeza, embestir, levantar el brazo, clavarlo en el suelo, Juicio, preparar Astas, lanzarlas |

Los dibujos no llevan lo que ya dibuja el combate, como barreras, cuchillas o círculos.

El tamaño del cuadro y el número de dibujos se pueden cambiar. La explosión son 3 dibujos de 148 x 148, y la flecha de luz, uno de 20 x 7. La puerta es un dibujo de 32 x 40; el portal, 8 de 36 x 48; la antorcha, 4 de 12 x 24, y su luz, uno de 160 x 160. **Las salas** son 3 piezas: suelo de 128 x 128, parte de arriba del muro de 32 x 32 y cara del muro de 64 x 36. Se repiten sin que se note la unión a los lados; el suelo y la parte de arriba, también en vertical.

### Reglas de los menús

Vale para todas las pantallas que no son de la partida en marcha:
- Tapan el juego por completo.
- Título arriba a la izquierda, una frase que las explica a la derecha y una línea debajo.
- La tienda: pista y munición arriba, con su precio y el siguiente, y los 3 objetos debajo. Los precios llevan el dibujo de la moneda.

Reglas de Claude, por confirmar: marco y botones con borde, el botón de salir siempre abajo a la izquierda, un panel de datos a la derecha en los menús de botones, y el borde de cada objeto de la tienda con el color de su rareza.

### Progresión entre runs y guardado

Idea de Joel del 23-12-2026. Hechos los 3 archivos, con el tiempo de juego y el conocimiento. Los desbloqueos aún no tienen fase.

- 3 archivos de guardado independientes.
- Progresión sencilla: jugar runs y cumplir desafíos y requisitos desbloquea objetos.
- Cada desbloqueo es una clave. El archivo guarda las claves conseguidas, el tiempo total de juego, las runs hechas y otros datos generales.
- Estas claves de desbloqueo no tienen relación con las pistas clave.

### Lobby

Decidido por Joel el 23-12-2026:
- Es la sala previa a la run. Se llega a ella tras elegir personaje, al jugar y al terminar una run.
- Tiene una sola puerta, "Comenzar run". Al usarla se elige la primera facción (sección 6) y se pasa a la sala inicial. En ella empieza la partida: desaparece el conocimiento y aparece el oro.
- Allí se puede cambiar de personaje. Al pulsar uno se abre su ficha, con descripción, pasiva, activa, armas y estadísticas base, y se juega con él o se cancela. Un botón cambia entre la versión extendida, con todos los números, y una resumida (Joel, 25-12-2026).
- **Ficha nueva (prototipo de Joel, 30-12-2026).** Nombre y descripción arriba. A la izquierda, un recuadro para la pasiva y otro para la activa, con 4 cuadros cada uno. A la derecha, las marcas y las estadísticas base. Abajo, Cancelar, la versión y Jugar. Se pasa de un personaje a otro con las flechas de los lados, las del teclado, o A y D. Claude ha entendido que los 4 cuadros son las 4 pistas clave: al poner el ratón encima se lee lo que hace cada una. Van en números romanos. Las marcas no llevan nombre: al señalarlas, un cartel pequeño dice "Otorgada por..." (Joel, 30-12-2026). Los botones enseñan su tecla: A, D, ESC e Intro.
- **Elección de personaje (boceto de Joel, 30-12-2026; hecha).** 12 huecos, en 3 filas de 4. Orden: Levee, Xeno, Blade, Caela y Zhex. Cada tarjeta lleva nombre, investigación, medalla, foto y cómo se juega en pocas palabras (textos de Joel). Mientras no haya foto sale la inicial. Los huecos sin personaje dicen "Desconocido". Abajo: Volver, Cambiar archivo de guardado y Salir del juego, que pide confirmación.
- **Personajes bloqueados (Joel, 30-12-2026; sin hacer).** La tarjeta dice "Bloqueado" en rojo y muestra sus 3 misiones, cada una con su barra y su cuenta. Al pasar el ratón se ve la tarjeta normal, con el fondo rojo. Su ficha también se puede abrir.
- **Investigación (Joel, 30-12-2026; sin hacer ni pensar todavía).** Es el nivel del personaje en el árbol del lobby, de 0 a 40, y se sube con conocimiento. La tarjeta ya enseña "0/40", sin nada detrás.
- **Qué dará el árbol (Joel, 30-12-2026; sin hacer).** Sube las estadísticas base del personaje hasta x3 o x4: vida, energía, daños, daño crítico, multiplicadores... No da habilidades nuevas. También puede dejar empezar la run con la primera pista clave de la pasiva y de la activa. Es lo que compensa los Peligros altos.
- Más adelante tendrá un árbol de ventajas permanentes, el sistema de desafíos y otras cosas. Casi todo lo del lobby es progreso que va en el archivo de guardado.

### Desafíos

Idea de Joel del 23-12-2026. No está implementada. Los desafíos desbloquean personajes y objetos y dan conocimiento. Ejemplos de Joel:
- Derrotar 3 veces al jefe Selmon con Levee desbloquea a Selmon.
- Matar a un jefe con un personaje.
- Completar 3 rutas con un personaje en las que al menos la mitad de las salas sean de una facción.
- Infligir una cantidad de daño con un personaje, sumando todas las partidas.

**Misiones de desbloqueo (Joel, 28-12-2026).** La mayoría de los personajes se desbloquean con 3 misiones, y algunos objetos con una. Ejemplo de un personaje:
1. Conseguir la medalla de bronce con 3 personajes, con o sin Obsesión.
2. Derrotar a Phel con Levee y terminar la run. Obliga a llegar a Obsesión III con los Ángeles Caídos.
3. Eliminar 10000 enemigos con Xeno, sumando todas las partidas. Estimación de Claude: unas 12 runs completas.

Ejemplo de un objeto: uno exclusivo de Levee, por derrotar a Phel.

Ejemplos del boceto del 30-12-2026, para un personaje bloqueado:
1. Derrotar a Phel usando a Levee o Xeno en Peligro III o superior.
2. Hacer 10 millones de daño en total, con cualquier personaje.
3. Terminar un descenso llevando el objeto "Figurita de Phel". Ese objeto no existe todavía.

El juego tendrá 12 personajes. Joel diseñará la misión de cada uno cuando estén las 5 facciones, salvo quizá las de los 5 actuales, que se pueden hacer antes.

**Propuesta de Claude, sin aprobar.** Tres piezas:
1. **Resumen de la run:** personaje, daño, bajas, jefes derrotados, salas por facción y si se completó. Se rellena con los eventos del juego y se consulta al terminar.
2. **Desafío:** un ScriptableObject con un identificador fijo, un objetivo y una recompensa. Al terminar la run mira el resumen y dice cuánto avanza: 1 por derrotar al jefe, 1 por una ruta válida, o el daño hecho.
3. **Archivo de guardado:** el progreso de cada desafío y los desbloqueos conseguidos.

Reglas:
- El identificador de un desafío publicado no cambia nunca, aunque cambie su texto.
- Un desbloqueo conseguido no se retira, aunque después cambie el desafío.

### Dificultades y medallas (Joel, 27-12-2026)

La dificultad se llama **Peligro** y va de I a V. **Primera versión hecha (Joel, 30-12-2026), provisional y sin probar.** Se añade a lo que ya hacen el piso, el nivel y la Obsesión. También cambia los niveles de enemigos y jefes: tablas en la sección 6, "Nivel de los enemigos".

| Peligro | Vida | Daño base | Velocidad | Proyectiles | Vel. de ataque | Conocimiento | Pide al personaje | Da |
|---|---|---|---|---|---|---|---|---|
| I | - | - | - | - | - | - | Nada | Bronce |
| II | +20 % | +15 % | - | - | - | +25 % | Bronce | Plata |
| III | +50 % | +30 % | +15 % | - | - | +50 % | Plata | Oro |
| IV | +75 % | +50 % | +25 % | +30 % | - | +75 % | Oro | Diamante |
| V | +100 % | +70 % | +35 % | +50 % | +25 % | +100 % | Diamante | Rubí |

- Vale para todos los enemigos, también los jefes y los invocados.
- **Se elige en el tablón del caso,** en la sala inicial, ya con la run empezada. Es obligatorio: sin elegir, las puertas no dejan pasar. Se puede cambiar hasta salir de esa sala.
- Completar la run da al personaje la medalla de ese Peligro. Cada medalla abre el siguiente, solo para ese personaje.
- Se guardan en el archivo, y se ven en la elección de personaje y en su ficha, como las marcas de The Binding of Isaac (Joel, 28-12-2026). No piden Obsesión.
- La ficha enseña las marcas del personaje: una por completar una run y una por matar al último jefe de cada facción, del color de la dificultad (Joel, 30-12-2026). Funciona la primera; las de las facciones, sin hacer.

Reglas de Claude, por confirmar:
- **Velocidad de ataque:** un 25 % más rápido es que los avisos y las esperas entre ataques duran un 20 % menos. También en los jefes. No cambia lo que dura un golpe ya lanzado, como un láser, ni las esperas largas de los jefes (30 y 60 s).
- **Velocidad:** cuenta también al embestir.
- **Conocimiento:** el 25 % de "Aleatoria" y el del Peligro se suman. Con el V son +125 %, no +150 %.
- Un Peligro más bajo no quita la medalla mejor. Morir después del último jefe, antes de usar la puerta, no la da. Salir desde la pausa en ese momento, sí.
- La firmeza, la experiencia y el oro no cambian.
- **Icono (Joel, 30-12-2026):** del II en adelante, un cuadrado morado con su número junto al de la Obsesión. Con el ratón encima 1 s se leen sus efectos.

**Sustituido por lo anterior (Joel, 27-12-2026):** subirla en el lobby, pedir también un número de medallas entre todos los personajes (2, 3, 4 y 5) y que la más alta llevara al último jefe al nivel 30.

### Estadísticas por personaje

Idea para una fase muy avanzada, por decisión de Joel del 23-12-2026. No hacerla antes. El archivo guardaría las runs, las bajas y el daño total de cada personaje. Un desafío añadido más tarde podría contar así lo ya jugado, pero solo desde que se empiecen a guardar.

**Propuesta de Claude, por decidir (28-12-2026):** adelantar solo el recuento, sin misiones ni pantallas. Por cada personaje: runs empezadas y terminadas, bajas, daño, y las veces que ha derrotado a cada jefe. No hace falta saber qué misiones habrá: cuando existan, mirarán estos números.

---

## 6. Mundo

### Pisos y salas

- 8 pisos en cada run, de momento (Joel, 25-12-2026). La última sala de cada uno es obligatoria, y no puede salir antes:

| Piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Salas | 6 | 6 | 7 | 7 | 7 | 7 | 7 | 8 |
| Última | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe | Supervivencia mejorada | Jefe |

- Reglas de Claude, por confirmar: la sala inicial cuenta como la primera del piso 1; la supervivencia normal sigue saliendo al azar en cualquier piso; tras el último jefe aparece una puerta que termina la run. Mientras no haya más jefes, todos son Nhoi.
- Entre el 70 % y el 80 % de las salas son de combate.
- Tipos: inicial, combate, supervivencia, escena del crimen, despacho, pacto, descanso y jefe. La puerta muestra el tipo.
- **Inicial:** vacía. Es la primera de la run.
- **Descanso:** sin enemigos. Tiene un vendedor, un doctor y un maletín (sección 5). Cuando se puede evolucionar un arma, también un herrero (sección 4). Joel pensará qué más. Es la primera sala de todos los pisos menos el 1, y también la penúltima del 8, justo antes del jefe (Joel, 29-12-2026; antes, a mitad de cada piso). Lleva a ella una sola puerta.
- Una marca en el suelo avisa 1,3 s antes de que aparezca cada enemigo.
- **Combate:** 2 o 3 oleadas grandes, y 3 o 4 con maletín (Joel, 30-12-2026; antes, siempre 3), con 12 a 15 enemigos en total, o 22 a 30 si tiene maletín (Joel, 28-12-2026). Hay que eliminarlas todas.
- **Despacho:** sin enemigos, con cajas y un maletín (sección 5, Maletines).
- **Supervivencia:** hay que aguantar 30 s (Joel, 30-12-2026; antes, 30, 45 o 60, al azar). Llegan pocos enemigos cada vez, pero sin parar, cada 8 s. De 12 a 20 enemigos en total (Joel, 28-12-2026), repartidos entre los grupos que caben en ese tiempo. Al matar al último enemigo, el contador salta hasta el siguiente grupo, que llega ya; si no quedan grupos, la sala termina (Joel, 26-12-2026). Al acabar el tiempo mueren todos de golpe, sin dar nada al jugador. Valores propuestos por Claude:

| Duración | Un grupo cada | Grupos | Enemigos por grupo |
|---|---|---|---|
| 30 s | 8 s | 4 | 3-5 |

- **Supervivencia mejorada:** la misma sala con 22 a 30 enemigos. Dura 45 s, con un grupo cada 8 s: 6 grupos de 3 a 5 (Joel, 30-12-2026; antes, 45, 60 o 90 s). Sale al final de los pisos impares y, sin avisar, en las supervivencias con maletín.
- Al limpiar una sala aparecen de 1 a 3 puertas en la pared superior, cada una a un tipo de sala distinto (Joel, 26-12-2026). El jugador elige por cuál seguir. Hoy los tipos al azar son combate, supervivencia, despacho y escena del crimen. Tras una supervivencia no sale otra (Claude, por confirmar): queda combate y, a veces, despacho o escena del crimen. Una supervivencia al azar se ofrece como mucho 1 vez por piso (Claude, 30-12-2026, en proporción a las salas; antes, 2 desde el piso 4). En las demás salas suele quedar una sola puerta, a combate.
- El oro, la munición y los objetos nunca caen fuera de la sala ni pegados a la pared.
- **Bloques destruibles:** en algunas salas aparecen cajas que se rompen con un disparo o un golpe melee. Contienen munición, oro, las dos cosas o nada (sección 5), que se recogen al tocarlas. Cantidad por sala (Joel, 24-12-2026): ninguna, 30 %; 1 o 2, 35 %; 3, 20 %; 4 o 5, 10 %; 6, 5 %. En las salas con sitios marcados (las estrellas de los dibujos de Joel) solo salen en ellos, unas veces en unos y otras en otros. En las demás, en sitios al azar, a 1 unidad o más, entre bordes, de otra caja o de cualquier cosa que haya en el suelo (Joel, 27-12-2026). Reglas de Claude, aprobadas: a 3 de las paredes, con el sitio del maletín libre, y si no hay hueco esa caja no sale.
- Puede haber modificaciones (penalizadores) temporales por sala o piso.
- La sala común mide 39,2 x 21,2 unidades. Cada jefe tiene siempre la misma sala: Nhoi, Whus y Rhak, la común, y Phel, la suya.

**Runs más cortas (Joel, 29-12-2026; hecho).** A Joel le parecen muy largas (29-12-2026). En su run, la sala 41 de 87 llega a los 38:49: 57 s por sala, unos 80 minutos la run entera. Ahora son 59 salas, con un solo descanso por piso, y unos 55 minutos según el cálculo de Claude. Los 8 pisos y los 4 jefes se quedan. Los enemigos dan más experiencia y oro para llegar con un nivel parecido (sección 5).

**Objetivo de duración: una media hora (Joel, 29-12-2026).** Un tester dice que la run es muy larga. Se mantienen los 8 pisos.

**8 pisos de 6 a 8 salas, más cortas (Joel, 30-12-2026; hecho).** Son 55 salas, contando los descansos y la inicial; antes, 68. A cambio, los enemigos normales tienen la mitad de vida: deben durar lo que los de The Binding of Isaac. El mismo día se probó con 44 salas y la vida de antes, y a Joel le parecieron pocas oportunidades de maletín. Claude calcula unos 35 minutos, a falta de medir una run entera. Los enemigos dan más experiencia y oro que con 68 salas para acabar cada piso con un nivel parecido, y las evoluciones siguen llegando en los descansos de los pisos 4 y 7 (cálculo de Claude).

**Ideas de Joel, sin hacer (30-12-2026):** más enemigos por sala, cuando se haya medido cómo queda esto; y más formas de sala, pensadas para combates cortos. Claude propone 5 o 6, de unas 28 x 16.

**Los descansos no cuentan como salas de juego (Joel, 29-12-2026; sustituido por lo anterior).** Suma una sala a los 7 primeros pisos y dos al último: son 68. De ellas, 59 tienen enemigos o son despachos; antes, 50. Según el cálculo de Claude, la run dura unos 9 minutos más y se acaba un nivel por encima de la tabla de la sección 5. Con estos sitios, la primera evolución suele llegar en el descanso del piso 4, y la segunda, en el del 7.

### Formas de las salas y grupos de enemigos (Joel, 28-12-2026)

| Salas | Formas | Medida |
|---|---|---|
| Combate y supervivencia | 5: la común, vacía, y 4 con muros | 39,2 x 21,2 |
| Las mismas con maletín, y la supervivencia mejorada | 3 | 40 x 40 |
| Escena del crimen | 2 | 56 x 42 (Joel, 30-12-2026: el 70 % de antes; los pasos estrechos se quedan en 3 o más) |
| Despacho y los 3 primeros jefes | La común, con sus 6 sitios de cajas | 39,2 x 21,2 |

Medidas de Claude a partir de los dibujos. Los pasos estrechos están abiertos a 3 o 4 para que quepan todos los enemigos. El bloque central de la tercera sala de 40 x 40 es macizo. La sala normal de las dos L grandes tiene un hueco de casi 6 a cada lado de la entrada, porque encerraba mucho (Joel, 30-12-2026; la medida es de Claude).

**Grupos.** Los enemigos no se mezclan al azar: cada oleada, cada grupo de supervivencia y cada zona de la escena del crimen es una combinación pensada. Abomination, Necromancer y Kamikaze cuentan como 2 enemigos y son más raros, pero no imposibles. Los que invoca el Necromancer no cuentan. El Necromancer aparece fuera de lo que ve la cámara si hay sitio, y si no, lo más lejos posible del jugador (Joel, 28-12-2026). Ejemplos de Joel: 2 Bruisers y 2 Shooters; una Abomination; un Trapper y 4 Bruisers; un Necromancer y 2 Shooters; 5 Bruisers; 3 Bruisers y 2 Squishies. Reglas de Claude, por confirmar:
- 36 combinaciones, de tamaño 2 a 6, con 3 Squishies como mucho (Joel, 28-12-2026). Uno de cada 4 grupos lleva Abomination, Necromancer o Kamikaze (antes, uno de cada 6): así los dos primeros salen lo mismo que antes de añadir el Kamikaze.
- 21 más con los enemigos de los Ángeles Caídos, que solo salen con su Obsesión: 9 con la I, 6 con la II y 6 con la III. Si puede salir alguna de ese tamaño, sale el 40 % de las veces (Claude, por confirmar).
- **Desde el piso 4, los enemigos de una oleada de combate no pueden contar todos lo mismo (Joel, 30-12-2026).** Si salen todos de 1, un Abomination, Necromancer o Kamikaze ocupa el sitio de dos. Los de facción se quedan. Matiz de Claude: no se aplica a los grupos de supervivencia ni a la escena del crimen.
- En supervivencia, los enemigos se reparten por igual entre los grupos, y los que sobran van a los últimos. Las oleadas de combate tienen su propio reparto (siguiente apartado).

**Ideas de Joel, sin hacer (28-12-2026):** más tipos de salas, entre ellos las salas de pacto, y más variantes de las que ya hay. Falta decidir cuáles y qué hace cada una.

### Oleadas y enemigos menos repetitivos (Joel, 28-12-2026)

**Ideas de Joel. Hechas las oleadas y el focus; el resto, sin hacer.** Los números y matices marcados como de Claude están por aprobar.

**Oleadas.** Cada enemigo vale unas unidades y cada sala tiene una capacidad máxima. La reparte en oleadas, o la saca entera, con loadouts al azar, como "3 Squishies, 2 Shooters y 2 Bruisers".
- **Hecho.** Como mucho 3 oleadas, o 4 con maletín (Joel, 30-12-2026), y nunca una sola, para que no salgan todos a la vez (Joel, 28-12-2026). Las unidades por sala no cambian. Al entrar se sortea la forma; los números son de Claude:

| Sala | Forma | Unidades por oleada |
|---|---|---|
| Normal, de 12 a 15 | De menos a más, en 3 | 3, 4 y 5, hasta 4, 5 y 6 |
| Normal | De menos a más, en 2 | 5 y 7, hasta 6 y 9 |
| Normal | Sorpresa | 4 y 8, hasta 5 y 10 |
| Con maletín, de 22 a 30 | De menos a más | 6, 7 y 9, hasta 8, 10 y 12 |
| Con maletín | Sorpresa en medio | 5, 10 y 7, hasta 7, 13 y 10 |
| Con maletín | De menos a más, en 4 | 4, 5, 6 y 7, hasta 5, 7, 8 y 10 |

- Las oleadas de más de 6 unidades juntan varias combinaciones, partidas al azar en trozos de 3 a 6.

**Focus. Hecho.** Las reglas están en la sección 2, Habilidades. Antes, una sala normal daba unos 380. Un tipo nuevo de enemigo no obliga a ajustarlo.

| | Levee | Xeno | Blade | Caela | Zhex |
|---|---|---|---|---|---|
| Coste | 300 | 500 | 150 | 200 | 250 |
| Salas para una activa, con 125 | 2,4 | 4 | 1,2 | 1,6 | 2 |

Es normal que Xeno tarde más, porque su kit le da mucha supervivencia (Joel, 28-12-2026). El 30-12-2026 Joel baja su coste de 650 a 500.

**Movimiento. Hecho lo de Squishy, Shooter y Bruiser.** Antes, casi todos caminaban en línea recta hacia el jugador. Valores de Claude: el Squishy se acerca hasta 11; el Shooter se aleja 1 s después del golpe.
- **Squishy:** a menos de 7 del jugador se aleja, y embiste desde 7 o más (Joel pidió más lejos el 30-12-2026; antes, 5). Si falla, se queda quieto 2 s en vez de seguir hasta la pared. Matices de Claude: la embestida recorre 13 como mucho, y si está acorralado o lleva 1 s alejándose, embiste igual. Si no, habría que perseguirlos por la sala. Joel pidió además "que se detenga". Claude lo ha entendido así, por confirmar: se para 0,5 s antes de lanzarse, y otros 0,5 s si acierta, antes de alejarse.
- **Shooter:** de cerca intenta un golpe cuerpo a cuerpo, con la mitad de daño. Matiz de Claude: después del golpe se aleja. Dispara desde 10, y su bala va a 22 (Joel pidió más lejos y casi el doble de rápido el 30-12-2026; antes, 8 y 12).
- **Bruiser:** si falla un golpe, se queda quieto entre 1 y 2,5 s, al azar (Joel, 30-12-2026; antes, 1).
- Propuesta de Claude para los que persiguen, sin hacer: que cada uno vaya a un punto distinto alrededor del jugador, en lugar de todos al mismo.

**Enemigos nuevos.** Joel está preparando los diseños. Primeras ideas, en el orden que propone Claude:
1. **Kamikaze:** diseñado, más abajo.
2. **Ráfaga:** dispara varios proyectiles a la vez.
3. **De pared:** se agarra a las paredes y ataca a distancia desde allí.
4. **Sigiloso:** se vuelve casi transparente o se oculta a ratos para atacar por la espalda. Matiz de Claude: siempre con un aviso antes del golpe.
5. **Deslizante:** carga y se desliza muy rápido hacia el jugador. Se parece a Squishy y a Abomination: falta darle algo propio.

### Kamikaze (Joel, 28-12-2026)

**Hecho.** Enemigo general: sale con cualquier facción, cada una con su arte. No sale en salas de jefe. Del tamaño de un Trapper, negro como el Necromancer, y ocupa 2 unidades.
1. Anda hacia el jugador hasta estar a 8.
2. Se queda quieto 1 s.
3. Durante 2 s parpadea entre negro y rojo y huye muy despacio.
4. Se pone rojo y corre muy rápido hacia el jugador.
5. A 1 de distancia, espera 0,2 s y explota: daña a todo lo que haya a 4 o menos. Daño base de 30 al jugador (Joel; antes, 35) y de 250 a los enemigos.
6. Si muere antes de ponerse rojo, no explota. Si muere en rojo, explota donde esté a los 0,2 s: matarlo a distancia lo convierte en una bomba para los demás.

El daño a los enemigos sube con la curva de vida, no con la de daño: 250 a nivel 1, 893 a nivel 5 y 5963 a nivel 17.

**Reglas de Claude, por confirmar:**
- Vida 35 (antes, 60), firmeza 20 (antes, 40) y la experiencia del Necromancer. Velocidad: 6 al andar, 2 al huir y 14 al correr.
- Tocarlo no daña: solo hace daño al explotar. Si no, rozarlo quitaría 30.
- Aturdido en rojo no corre ni explota, y después sigue. Si lo mata el final de una supervivencia, no explota.
- La explosión alcanza a los enemigos dormidos, y los despierta.
- Los enemigos que mate dan su recompensa normal. Si explota por su cuenta, él no da la suya.
- La explosión se evita con dash o con parry, y los muros la tapan. Si en 4 s no alcanza al jugador, explota donde esté.

### Fallen Gladiator (Joel, 29-12-2026)

**Hecho.** De los Ángeles Caídos, desde Obsesión I: si se sigue siempre contra ellos, desde el piso 3 (Joel, 29-12-2026). Ocupa 1 unidad.
- **Estocada:** carga un destello y se lanza muy rápido hacia el jugador, hasta quedar 2 unidades detrás de él si hay sitio. Después se recoloca a 5 o menos.
- **Disparo:** si el jugador se aleja mucho, 3 proyectiles en arco.

**Valores de Claude, aprobados por Joel el 29-12-2026:** vida 50 (30-12-2026; antes, 90), daño 10, firmeza 50 y velocidad 7. Destello de 0,6 s, con la dirección fija en los últimos 0,15 s. Estocada a 35 de velocidad, desde 10 o menos. 1,5 s de pausa al recolocarse, que es cuando se le castiga. A más de 12, los 3 proyectiles abiertos 40 grados, cada 3 s. No cargan más de 2 a la vez. Da la experiencia de un Bruiser.

### Fallen Divinity (Joel, 29-12-2026)

**Hecho.** De los Ángeles Caídos, con Obsesión III: si se sigue siempre contra ellos, desde el piso 7 (Joel, 29-12-2026). Pequeña, como el Squishy, y ocupa 2 unidades. Se acerca guardando la distancia.
- **Cuchillas:** 5 oleadas seguidas de unas 8 cuchillas a su alrededor. Van muy despacio durante 0,5 s y después a 30 de velocidad. 3 o 4 van más o menos hacia el jugador, sin que sea descarado, y las demás, en direcciones al azar.
- **Cuerpo a cuerpo:** si el jugador se acerca demasiado.

**Valores de Claude, aprobados por Joel el 29-12-2026:** vida 40 (30-12-2026; antes, 60), daño 9 y firmeza 40. Se queda entre 7 y 9 del jugador. Quieta mientras invoca, una oleada cada 0,6 s, y después 3 s de descanso. Las dirigidas, dentro de un abanico de 50 grados. Cada oleada cuenta como un solo ataque, y romperle la firmeza corta las que falten. Golpe cercano a 2,5 o menos, con 0,5 s de aviso. Una por oleada de la sala como mucho. Experiencia: 30 + 12n.

### Fallen Guardian (Joel, 28-12-2026)

**Hecho.** Exclusivo de los Ángeles Caídos: solo sale con Obsesión II o más contra ellos, desde el piso 5 si se sigue siempre. Lleva escudo y guja, tiene mucha vida, anda despacio hacia el jugador y ocupa 3 unidades (Joel; antes, 4).
- **Proteger:** si hay otro enemigo cerca, avisa con un destello y se desplaza a 35 de velocidad hasta ponerse delante de él, con una barrera hacia el jugador. No dice a quién va a proteger (Joel, 29-12-2026; antes, se teletransportaba y lo marcaba). Dura unos 2 s y se queda quieto; el protegido sigue moviéndose. Mientras protege no se le puede dañar.
- **Estocada:** si se le ataca mientras protege, 0,17 s después lanza una estocada recta, del doble de ancho que su cuerpo, que cruza todo el mapa. Los muros la paran.
- **Estocada corta:** cuando no protege a nadie. Hacia el frente, de alcance limitado, 3 de ancho y con 0,33 s de aviso.
- Las dos estocadas son el doble de anchas y salen un 50 % más rápido que al principio (Joel, 29-12-2026).

**Valores de Claude, aprobados por Joel el 29-12-2026:**
- Vida 300, daño 20, firmeza 100, y velocidad 3.
- La barrera solo cubre su frente, un arco de 140 grados: por los lados y por detrás sí recibe daño. Para a las balas, y tampoco daña a quien esté detrás. Así hay una forma de ganarle que no es esperar.
- 5 s entre una protección y la siguiente, 0,5 s de aviso y una estocada por protección. La estocada solo la provocan los golpes y las balas, no el sangrado ni el daño repartido.
- Busca a un enemigo a 10 o menos. No protege a otro Guardian.
- No protege a un Kamikaze, que tiene que explotar, ni a uno dormido, y dos no protegen al mismo.
- Lo que cuenta es dónde está el jugador: los ecos de Blade y los rebotes tampoco pasan si él está de frente.
- Experiencia: 60 + 22n.

### Escena del crimen (Joel, 28-12-2026)

Los 25 enemigos ya están en la sala, por grupos y dormidos. Hay que matarlos a todos, y al final sale un maletín.
- Un grupo despierta si el jugador está a 9 o menos (Joel, 29-12-2026; antes, 12) de uno de ellos o si daña a uno. Los muros tapan la detección.
- Al despertar uno, despierta todo su grupo, y solo el suyo.
- El daño que se reparte o salta a otros no daña ni despierta a los dormidos (Joel, 28-12-2026): la pasiva y la activa de Levee, la plaga de Zhex y los objetos. Matices de Claude: tampoco las explosiones de los objetos y de Caela ni la elección del rebote de los Chakrams, y para el objeto que mejora el daño al enemigo con más vida no cuentan. Golpearlos directamente sí los despierta.
- **Necromancer despierto (Joel, 29-12-2026):** no duerme, así que invoca desde el principio, cada 10 s. Los demás de su grupo sí duermen, y herirlo a él no los despierta (Claude, por confirmar).
- **Oscuridad (Joel, 29-12-2026):** a más de 8 del jugador todo está a oscuras y no se ve a los enemigos. Los bordes del mapa, los objetos y las cajas sí se ven. Matices de Claude: también se ven los muros, las puertas y los proyectiles, un enemigo se ve en cuanto asoma una parte, y la luz vuelve al completar la sala.
- Se ofrece desde el piso 2, una vez por piso como mucho.
- En la segunda, el grupo del centro rodea la caja.

Reglas de Claude, por confirmar:
- Se ofrece justo una vez en cada piso, como una puerta más de una sala al azar. Si se deja pasar, no vuelve.
- Mientras duermen están oscurecidos, y las pasivas no pierden cargas si no hay ninguno despierto.
- De 3 a 8 cajas.

### Muros y sala de Phel (Joel, 28-12-2026)

**Sala de Phel:** 42 x 42 (Joel; antes, 30 x 30: había poco espacio), con 4 muros en forma de T, uno por lado, con la barra hacia la pared y el palo hacia el centro. Es la última sala del piso 8 contra los Ángeles Caídos. Medidas de Claude a partir del dibujo, por confirmar: barra y palo de 4 de largo y 0,5 de grosor, con 8,25 libres entre la barra y la pared. Al ampliar la sala, cada muro se ha alejado 3 del centro y 3 de la pared. De momento son negros.

El jugador no puede destruir los muros: solo Phel rompe los suyos, uno en cada umbral. Nadie los atraviesa: ni el jugador, ni los enemigos, ni sus proyectiles y golpes cuerpo a cuerpo.
- **Balas:** se destruyen al chocar. La de los enemigos es fina, de 1,2 x 0,3, y vuela de punta (Joel, 28-12-2026; antes, un cuadrado de 1,6). Color rojizo de Claude: el oscuro de antes se perdería siendo tan fina.
- **Shooter:** antes de disparar busca un sitio desde el que tener a tiro al jugador.
- **Melee:** rodean los muros y persiguen al jugador hasta poder golpearlo.
- **Abomination:** un muro detiene su embestida, como el límite de la sala, y tapa su ataque en área.
- **Abomination y Squishy:** solo empiezan a atacar si su cuerpo llega hasta el jugador sin chocar. Si no, siguen acercándose. Si el jugador se cubre después, la embestida choca con el muro.
- **Necromancer:** no invoca encima de un muro.
- Ni los enemigos ni las cajas aparecen encima de un muro ni pegados a él.

Reglas de Claude, por confirmar:
- El Necromancer tampoco invoca al otro lado de un muro.
- Un enemigo aparece con el centro a 1,75 o más de un muro. Una caja, a 1 entre bordes.
- El rebote de los Chakrams no elige a un enemigo tapado, y termina si toca un muro.
- Las explosiones, los rituales y los charcos sí atraviesan los muros.

### Enemigos

- Siete tipos: Bruiser, Shooter, Abomination, Squishy, Necromancer, Trapper y Kamikaze.
- El Necromancer invoca 2 Bruisers cada 10 s y tiene 20 de vida base (Joel, 27-12-2026; antes, 50).
- Al morir un invocador mueren también sus invocados, sin dar recompensa ni contar como bajas. De momento, solo el Necromancer (Joel, 27-12-2026).
- Los charcos del Trapper desaparecen cuando muere (Joel, 27-12-2026).
- Las facciones reutilizan estos tipos con otro aspecto y pequeñas variantes.
- Su nivel y cuánto escalan están en el apartado siguiente.

### Nivel de los enemigos (aprobado por Joel el 25-12-2026)

Suben poco a poco dentro de cada piso, sala a sala, desde el primer nivel del piso hasta el último. Los niveles dependen del Peligro (tablas de Joel, 30-12-2026; sin probar). Los esbirros de un jefe tienen el nivel del jefe.

Ese es el nivel de la sala. Cada enemigo puede tener 1 más o 1 menos, al azar (Joel, 26-12-2026; antes, 2), sin salirse nunca de los niveles de su piso. El jefe y sus esbirros no varían.

| Enemigos en el piso | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Peligro I | 1-3 | 3-5 | 5-7 | 7-9 | 9-11 | 11-13 | 13-15 | 15-17 |
| Peligro II | 2-4 | 4-6 | 6-8 | 8-10 | 10-12 | 12-14 | 14-16 | 16-18 |
| Peligro III | 3-5 | 5-7 | 7-9 | 9-11 | 11-13 | 13-16 | 16-19 | 19-21 |
| Peligro IV | 4-6 | 6-8 | 8-10 | 10-13 | 13-15 | 15-18 | 18-20 | 21-23 |
| Peligro V | 5-7 | 7-10 | 10-13 | 13-16 | 16-20 | 20-23 | 23-26 | 26-28 |

| Jefe del piso | 2 | 4 | 6 | 8 |
|---|---|---|---|---|
| Peligro I | 6 | 10 | 14 | 18 |
| Peligro II | 8 | 12 | 16 | 20 |
| Peligro III | 9 | 13 | 18 | 22 |
| Peligro IV | 10 | 15 | 20 | 25 |
| Peligro V | 12 | 18 | 25 | 30 |

- La vida y el daño del Peligro (sección 5) se multiplican encima. Vida del jefe entre el I y el V: Nhoi pasa de unos 4000 a 24400 (x6), y Phel, de 51300 a 186000 (x3,6).
- **Aviso de Claude:** el principio sube más que el final, porque la vida crece más deprisa en los primeros niveles. Si los Peligros altos se atascan, mirar primero los pisos 1 y 2.
- Es así de duro a propósito: lo compensará el árbol del lobby (Joel; sección 5, "Lobby").

- **Vida:** cada nivel multiplica la del anterior. Del 2 al 5, x1,375. El 6, x1,255, y desde ahí 0,015 menos por nivel hasta x1,05, que se mantiene desde el 20 (Joel, 27-12-2026). Se calculó para que Nhoi tuviera unos 5000 de vida en el piso 2, y Whus, entre 11000 y 14000 en el 4. Con un nivel menos en Peligro I, se quedan en unos 4000 y 10800.
- **Daño:** 12 % de la base por nivel (Joel, 26-12-2026; ese día probó el 7 % y se quedaba corto).
- **Firmeza:** 3 % de la base por nivel. Los 7 enemigos base bajan a la mitad (Joel, 30-12-2026): Necromancer, 10; Squishy, 15; Shooter y Kamikaze, 20; Bruiser y Abomination, 25; Trapper, 30. Los de facción y los jefes no cambian.

**Vida a la mitad (Joel, 30-12-2026).** Bajan todos menos los jefes. Primero se quedaron fuera Abomination, Guardian y Necromancer; el mismo día Joel pide también la mitad para los tanques y los Necromancers, que deben ser más frágiles: Abomination, de 200 a 100; Guardian, de 300 a 150; Necromancer, de 20 a 10. A nivel 1 caen con 2 a 4 golpes de Espada (Levee); antes, con 3 a 8. Los números son de Claude. También bajan los esbirros de los jefes, que son los mismos enemigos.

| Vida a nivel | 1 | 3 | 5 | 7 | 9 | 11 | 13 | 15 | 17 |
|---|---|---|---|---|---|---|---|---|---|
| Respecto al 1 | x1 | x1,89 | x3,57 | x5,56 | x8,25 | x11,63 | x15,58 | x19,80 | x23,85 |
| Squishy | 20 | 38 | 71 | 111 | 165 | 233 | 312 | 396 | 477 |
| Necromancer | 10 | 19 | 36 | 56 | 82 | 116 | 156 | 198 | 239 |
| Shooter | 35 | 66 | 125 | 195 | 289 | 407 | 545 | 693 | 835 |
| Bruiser | 40 | 76 | 143 | 223 | 330 | 465 | 623 | 792 | 954 |
| Trapper | 50 | 95 | 179 | 278 | 412 | 582 | 779 | 990 | 1193 |
| Abomination | 100 | 189 | 357 | 556 | 825 | 1163 | 1558 | 1980 | 2385 |

El Kamikaze, que es posterior, tiene su propio apartado.

Daño de cada tipo a nivel 1. Es un 50 % más que antes, salvo el jefe, que no cambia (Joel, 27-12-2026). El de Trapper es también el de su charco:

| Squishy | Bruiser | Shooter | Trapper | Necromancer | Abomination |
|---|---|---|---|---|---|
| 7,5 | 7,5 | 11,25 | 9 | 3 | 18,75 |

### Facciones y jefes

Chupasangre, Psicópatas, Secta Negra, Corruptos y Ángeles Caídos, con 4 jefes previstos en cada una. Joel quita a los Infectados del juego el 28-12-2026.

Todos los jefes comparten umbrales de vida (Joel, 25-12-2026; sustituyen a los del GDD):
- 80 %: esbirros de su facción, melee y a distancia.
- 60 %: nuevo movimiento, o mejora de los que ya tiene.
- 40 %: 25 % más de velocidad de movimiento, de proyectiles y de carga de los ataques.
- 20 %: un 50 % más de daño y esbirros.

Al llegar a cada umbral, el jefe queda 2,5 s quieto y sin recibir daño, y pierde el ataque que preparaba. Lanza un ataque cada 1,5 s y, después de 3 (Rhak y Phel, de 2), descansa de 3 a 5 s.

**Munición (Joel, 27-12-2026).** Los jefes solo dejan cajas si al jugador le queda menos del 25 % de la munición máxima. En cada umbral, cajas que suman entre un 20 y un 40 % de la máxima. Además, una caja con del 10 al 25 %, con un minuto como mínimo entre una y otra. Si al cumplirse el minuto le sobra munición, la caja espera y sale en cuanto baja del 25 % (regla de Claude, por confirmar). Todas llevan solo munición. Regla de Claude, por confirmar: son 2 cajas por umbral, a medias.

**Idea, sin hacer: oro por rapidez (Joel, 27-12-2026).** El jefe dará más oro cuanto antes muera, para que no compense alargar la pelea y acumular munición. Faltan los tiempos y las cantidades.

Vida base de los cuatro jefes de los Ángeles Caídos (Joel, 27-12-2026). Se ajustará al probarlos. Salen en orden, uno en cada piso par:

| Nhoi | Whus | Rhak | Phel |
|---|---|---|---|
| 900 | 1100 | 1500 | 2000 |

### Cambio de facción y Obsesión (Joel, 28-12-2026)

**Hecha.** Hasta que haya segunda facción solo se puede seguir contra los Ángeles Caídos. Solo se elige en el lobby y después de cada jefe (Joel, 29-12-2026).

- **En el lobby (Joel, 29-12-2026; hecho):** la puerta "Comenzar run" abre las 6 opciones, las 5 facciones o "Aleatoria". La elegida vale para los pisos 1 y 2. "Aleatoria" da un 25 % más de conocimiento al terminar la run (Joel, 29-12-2026; antes, focus), y nunca toca una bloqueada. De momento solo están abiertas Aleatoria y Ángeles Caídos. Después del piso 1 ya no se elige nada.
- **Al terminar los pisos 2, 4 y 6:** cambiar a una de otras dos facciones o seguir contra la misma, que da un nivel de Obsesión. Se decide al usar la puerta que baja al piso siguiente (Joel, 29-12-2026).
- **Cambiar:** quita la Obsesión y todos sus efectos. El siguiente jefe es el primero de la facción nueva, y la abandonada no vuelve a salir en esa run. La Obsesión vuelve a empezar por la I si más adelante se sigue contra la nueva.
- **Seguir:** el siguiente jefe es el siguiente de esa facción, más fuerte.

| Seguir siempre, al terminar el piso | Obsesión | Experiencia extra | Desventajas de la facción | Jefe siguiente |
|---|---|---|---|---|
| 2 | I | +25 % | 1 | El segundo, en el piso 4 |
| 4 | II | +50 %, en vez del 25 | 2 | El tercero, en el piso 6 |
| 6 | III | +100 %, en vez del 50 | 3 | El cuarto, en el piso 8 |

- Las desventajas son propias de cada facción y duran hasta cambiar. Las de los Ángeles Caídos, más abajo.
- **Aviso (Joel, 29-12-2026):** antes de elegir seguir contra la misma facción sale un aviso con lo que da y lo que quita. Está en la propia tarjeta de seguir (Claude, por confirmar).
- **Icono (Joel, 29-12-2026):** debajo del panel de misiones, un cuadrado rojo con el número romano de la Obsesión. Con el ratón encima 1 s, o en la pausa, se leen sus efectos en una lista con guiones.
- **Enemigos propios de cada facción:** aparecen mientras se tenga cierta Obsesión con ella. Los de los Ángeles Caídos: Fallen Gladiator con la I, Fallen Guardian desde la II y Fallen Divinity con la III.
- **Es injusta a propósito** (Joel, 28-12-2026): jugársela hasta la III es lo que desbloquea algunos personajes y objetos (sección 5, Desafíos). La experiencia no pretende compensar toda la dificultad.
- **Por qué:** más variedad, misiones desbloqueables y más riesgo a cambio de una build mejor. Más experiencia es más daño base, que es lo que multiplican objetos, pistas y armas. Por eso los últimos jefes de cada facción tienen a propósito mucha más vida y daño.

**Desventajas de los Ángeles Caídos (Joel, 29-12-2026; hechas).** Se acumulan: la III las tiene todas.
- **I:** cada golpe que recibes te ralentiza un 30 % durante 0,5 s.
- **II, Alas rotas:** durante 3 s después de un golpe, el dash cuesta el doble de energía y recorre la mitad.
- **III:** en las salas activas aparece un torrente circular cada 2 s, al azar, a 8 o menos del jugador. Avisa 1 s antes, dura 2 s, tiene 1,5 de radio (Joel, 29-12-2026; antes, cada segundo, 0,5 s y 2, demasiado frustrante) y quita un 10 % de la vida máxima en cada golpe, mientras se siga dentro. No salen en descansos y despachos, ni entre que se completa una sala y empieza la siguiente.

Reglas de Claude, por confirmar:
- Vale cualquier golpe que quite vida, también el de un charco o un torrente. Otro golpe vuelve a empezar la cuenta de la lentitud y de las alas.
- Lo que marca el ritmo de un torrente son los 0,5 s de invulnerabilidad tras cada golpe. El dash y el parry lo evitan, pero no cuenta como parry con éxito.
- Los muros no tapan los torrentes, y no dañan a los enemigos. En la escena del crimen también caen.
- Al completar la sala desaparecen los que queden.

En las demás facciones, la II también será un estado propio de cada una al recibir un golpe (Joel, 29-12-2026).

**Facción simulada (Joel, 29-12-2026):** mientras no haya otra, tras cada jefe se puede elegir "Cambiar de facción", que hace de otra con los mismos enemigos (hecho). Quita la Obsesión, y el siguiente jefe vuelve a ser Nhoi.

Con la tabla de nivel esperado (sección 5) y las 68 salas de entonces, seguir siempre lleva al nivel 30, el máximo, al acabar la run, y cambiar siempre, al 25 (cálculo de Claude). La sección 5 dice que llegar al 30 debe ser excepcional: por decidir si es el premio de la Obsesión III o hay que ajustarlo.

### Ángel Caído: Nhoi (Joel, 25-12-2026)

Primer jefe. Sus dos mejoras del 60 % sustituyen al ataque nuevo. Humanoide encapuchado, blanco y negro, con una guja. En nivel 1 tiene 900 de vida y 150 de firmeza, y hace 18 de daño con las cuchillas y 15 con el cuerpo (Joel lo bajó el 26-12-2026; antes, 1500, 300, 30 y 25). En cada piso, en Peligro I y antes del 50 % más de daño del último umbral:

| Piso | Nivel | Vida | Cuchilla | Cuerpo | Firmeza |
|---|---|---|---|---|---|
| 2 | 6 | 4040 | 29 | 24 | 173 |
| 4 | 10 | 8870 | 37 | 31 | 191 |
| 6 | 14 | 15900 | 46 | 38 | 209 |
| 8 | 18 | 23100 | 55 | 46 | 227 |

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
- Recompensa: 75 de focus y de 80 a 120 de oro.

### Ángel Fantasmal: Whus (Joel, 27-12-2026)

Segundo jefe. En nivel 1 tiene 1100 de vida (antes, 1200) y 200 de firmeza. Todos sus golpes hacen 17,5 de daño (Joel, 27-12-2026; antes, 25), salvo el rayo, 15,75, y el fuego blanco, 10,5. En el piso 4, en Peligro I, es de nivel 10:

| Nivel | Vida | Firmeza | Golpes | Rayo | Fuego | Golpes con el 20 % de vida o menos |
|---|---|---|---|---|---|---|
| 10 | 10800 | 254 | 36,4 | 32,8 | 21,8 | 54,6 |

| Ataque | Qué hace |
|---|---|
| Regreso | 7 cuchillas en abanico hacia el jugador. A los 10 de recorrido, o en la pared, se frenan 0,5 s y vuelven a donde salieron |
| Llamada | 2 s quieto. Después invoca 4 Necromancers, uno en cada esquina. No la repite hasta 30 s después de que muera el último |
| Estallido | Se teletransporta a 1 del jugador y carga 2,5 s (antes, 4), desde que aparece, una zona que crece hasta 11 (antes, 6 y después 9). Destello 0,5 s antes de estallar. Su borde queda en llamas 12 s, y solo dañan al jugador |
| Rayo | Se teletransporta al centro de la sala, carga 1 s y dispara hacia donde estaba el jugador al empezar. Gira hacia él durante 5 s, de 10 a 90 grados por segundo, cada vez más rápido (antes, 90 y después 45 fijos), o hasta que cambia de umbral o se rompe su estabilidad |
| Acecho | Desde el 60 % de vida. Se vuelve invisible e inalcanzable, reaparece a 8 del jugador y embiste a los 0,5 s. De 4 a 6 veces, una por segundo. Cada parry le quita 50 de firmeza sin pararlo, y la siguiente embestida tarda 1,5 s, para que el parry o la esquiva vuelvan a estar listos. Solo una vez cada 30 s. Si se queda sin firmeza, queda aturdido 3 s |

**Valores y reglas que puso Claude, aprobados por Joel al probarlo (27-12-2026):**
- Acecho: Joel escribió 5 repeticiones y también de 4 a 6. Se usa de 4 a 6. No sale con la estabilidad ya rota. Romperla con golpes también lo para.
- Después de cada ataque se queda quieto de 2 a 4 s (Joel, 27-12-2026).
- Llamada: los invocados no dan recompensa.
- Sin distancias mínimas ni máximas: cualquier ataque puede salir en cualquier momento.
- El descanso de 3 a 5 s después de 3 ataques, común a todos los jefes, se mantiene.
- Aviso: 0,5 s de destello antes de sacar las cuchillas del Regreso y de teletransportarse para el Estallido o el Rayo (Joel, 27-12-2026). El Acecho no lo lleva: ya avisa antes de cada embestida.
- Ni ese aviso ni el segundo y medio tras un parry se acortan cuando se acelera, al 40 % de vida.
- Los 30 s del Acecho cuentan desde que empieza.
- Regreso: 120 grados de abanico, 0,5 s con las cuchillas quietas antes de salir y velocidad 28.
- Estallido: los 11 son de radio, desde su centro. Joel pidió que creciera más; el número es de Claude. El fuego ocupa 1 de ancho y quema como mucho una vez por segundo.
- Rayo: 1,2 de ancho, hasta la pared. Mientras carga, su cuerpo no daña, porque puede aparecer encima del jugador. Repite el daño cada 0,5 s, al acabar la invulnerabilidad del jugador.
- Acecho: velocidad 50, y sigue 4,5 más allá del jugador.
- Esbirros de los umbrales y recompensa, los mismos que Nhoi.

### Soberano: Rhak (Joel, 28-12-2026)

Tercer jefe. En nivel 1 tiene 1500 de vida, 20 de daño y 250 de firmeza. Encadena 2 ataques y descansa de 3 a 5 s, siempre quieto. Un segundo después de las Cadenas lanza una de sus dos embestidas (Láseres o Explosión). Todos sus golpes hacen el daño base, salvo las cadenas y los orbes, que hacen la mitad. En el piso 6, en Peligro I, es de nivel 14:

| Nivel | Vida | Firmeza | Golpes | Cadenas y orbes | Golpes con el 20 % de vida o menos |
|---|---|---|---|---|---|
| 14 | 26500 | 348 | 51,2 | 25,6 | 76,8 |

| Ataque | Qué hace |
|---|---|
| Cadenas | 4 cadenas al azar cruzan la sala de arriba abajo y otras 4 de izquierda a derecha. Duran 8 s y tocarlas hace daño. No las repite en 1 minuto |
| Láseres | Avanza rápido hacia el jugador y, 0,25 s después (antes, 0,5), salen de él 8 láseres que duran 1 s. Lo hace 3 veces seguidas, con 0,25 s de aviso cada una, y cada tanda sale por los huecos de la anterior |
| Explosión | Avanza rápido hacia el jugador y, 0,5 s después, explota con 6,5 de radio (antes, 5) |
| Agujas | 3 agujas salen hacia el jugador tras 0,25 s. Lo atraviesan y siguen hasta el borde. Donde llega la central salen otras 5, en arco hacia dentro de la sala. Un parry a la central la devuelve hacia Rhak: no le hace daño, sigue hasta el borde que tiene detrás y el arco sale de allí. Donde llega la del centro de esas 5 salen otras 7, también en arco |
| Espiral | Desde el 60 % de vida. 6 orbes a su alrededor disparan otros cada 0,1 s, en espiral hacia fuera, y giran cada vez más rápido, hasta 70 grados por segundo (antes, 45). Dura 8 s. Una vez cada 30 s como mucho |

Los nombres de los ataques son provisionales, de Claude.

**Valores que propuso Claude, aprobados por Joel al probarlo (28-12-2026):**
- Cadenas: 0,4 de ancho, a 2,5 como mínimo de su paralela y a 2 de la pared. Avisan 1 s. Golpean como mucho una vez por segundo.
- Embestidas: velocidad 40 (antes, 32), hasta donde está el jugador al salir. Golpean una sola vez.
- Láseres: 0,6 de ancho, hasta la pared. Uno va hacia el jugador y no giran. Cada tanda golpea una sola vez.
- Agujas: 30 grados entre ellas y velocidad 42 (antes, 28). El arco ocupa 120 grados y sale a los 0,25 s.
- Espiral: va al centro de la sala y carga 0,75 s. Tarda 4 s en llegar a los 70 grados por segundo. Los orbes van a 8 y miden 0,5. No sale con las cadenas puestas.

**Más difícil (Joel, 28-12-2026).** Lo ganó a la primera y no debería ser así: embestidas un 25 % más rápidas, explosión con 1,5 más de radio, tres tandas de láseres con la mitad de aviso, segundo arco de agujas, agujas un 50 % más rápidas y Espiral más rápida.

**Reglas que puso Claude al programarlo, por confirmar:**
- Cada embestida avisa 0,5 s con un destello y una línea.
- Las cadenas solo salen como primer ataque de los dos: así la embestida que las sigue es el segundo.
- Entre los dos ataques pasan 0,5 s como mínimo, y 1,5 s entre el comienzo de uno y el del otro.
- El parry a las demás agujas las rompe, menos a la del centro del arco de 5: vuelve hacia Rhak como la primera.
- El aviso de cada tanda de láseres empieza al apagarse la anterior. Entre las tres pueden quitar tres golpes.
- La explosión mantiene sus 0,5 s: el aviso de 0,25 s es solo de los láseres.
- Romper su estabilidad corta el ataque, pero lo que ya ha lanzado sigue: cadenas, agujas y orbes.
- El minuto de las Cadenas y los 30 s de la Espiral cuentan desde que empiezan.
- Esbirros de los umbrales y recompensa, los mismos que Nhoi.

### Primordial Ascendido: Phel (Joel, 28-12-2026)

Cuarto y último jefe. En nivel 1 tiene 2000 de vida, 22,5 de daño y 300 de firmeza. Sigue al jugador a 6 unidades por segundo, también entre un ataque y otro. Encadena 2 ataques y descansa quieto de 3 a 5 s. En el piso 8, en Peligro I, es de nivel 18:

| Nivel | Vida | Firmeza | Golpes | Círculos y árboles | Golpes con el 20 % de vida o menos |
|---|---|---|---|---|---|
| 18 | 51300 | 453 | 68,4 | 34,2 | 102,6 |

En cada umbral destruye uno de los 4 muros de su sala, al azar. Al 20 % no queda ninguno y pierde el Juicio.

| Ataque | Qué hace |
|---|---|
| Juicio | Avisa 3 s (antes, 4) en toda la sala y después la ataca 3 s. Solo se salva quien esté detrás de un muro. Hace daño cada 0,5 s, sin límite de golpes: hay que cubrirse |
| Raíces | 3 tandas de 8 a 12 círculos de 2 de radio, uno cada 0,2 s, en los 90 grados hacia el jugador. Dañan 1 s después de verse, durante 0,5 s. Uno de cada 4 sale donde está el jugador. Phel lo sigue mientras tanto |
| Astas | 4 agujas rebotan 6 s en paredes y muros, a velocidad 25. Un parry rompe la que bloquee |
| Árboles | Salen 4 árboles con 30 de vida base que disparan cada segundo, a velocidad 25 (antes, 30), si ningún muro tapa al jugador. No lo repite hasta 1 minuto después de que muera el último. Mueren con él y no dan recompensa |
| Embestida | Va hasta donde estaba el jugador y da un golpe de 180 grados y 8 de alcance. Si choca con un muro, lanza las Astas hacia atrás y queda aturdido 3 s |
| Barrido | Con el jugador cerca, el mismo golpe de 180 grados y 8 de alcance, sin embestir |
| Ondas | Desde el 60 % de vida. Va al centro, espera 2 s y lanza de 9 a 12 ondas a velocidad 8, que atraviesan los muros. Solo se evitan con el dash o un parry. Las esperas alternan una corta (de 0,25 a 0,4 s) y una larga (de 0,9 a 1 s) |

Desde el 40 %, el aviso del Juicio también se acorta, a 2,4 s (Joel: que se juegue alrededor de los muros o se llegue con el dash).

**Reglas que puso Claude al programarlo, por confirmar:**
- Los nombres de los ataques.
- Phel mide 3 de lado. Los demás jefes, 2,5.
- La Embestida avisa 0,5 s, va a 40 y golpea una vez. El arco avisa otros 0,5 s y no gira.
- Contra el borde de la sala, solo si el jugador está pegado a él, lanza las Astas hacia atrás, sin arco y sin aturdirse.
- No usa las Astas si quedan otras rebotando, salvo al chocar. Sus agujas pueden golpear más de una vez.
- Entre los dos ataques anda de 1 a 1,5 s.
- "Cerca" es a 4,5 o menos entre centros, sin un muro en medio. Entonces el Barrido pasa delante de los demás, pero no sale dos veces seguidas. Cuenta como uno de los dos ataques, y no lo usa mientras descansa.
- No ataca hasta que la última onda sale de la sala.
- Romper su estabilidad lo aturde 2 s y corta el ataque, pero siguen las agujas, los círculos y las ondas que ya han salido.
- Los círculos salen también detrás de los muros.
- Los árboles no dañan al tocarlos, y sus balas no se aceleran al 40 %.
- Esbirros de los umbrales y recompensa, los mismos que Nhoi.

---

### Idiomas

Decidido por Joel el 29-12-2026: el juego tendrá español e inglés, y se cambia en la configuración. Primero se escribe todo en español. La traducción al inglés se hace al final del juego.

## 7. Diferencias entre el diseño y el código

| Tema | Diseño | Código actual |
|---|---|---|
| Señal de ataque enemigo | En todos | Falta en las invocaciones |
| Blade, explosión | Daño fijo | Escala con las armas |

Algunas diferencias pueden ser cambios hechos al probar el juego. Confirmarlas antes de corregirlas.

---

## 8. Alcance de la primera versión (aprobado el 22-12-2026)

El diseño completo suma 12 clases con 96 mejoras, 20 jefes, 5 facciones, 10 evoluciones y 74 objetos. Es demasiado para validar si el juego funciona. Además, **el core (evolucionar armas) aún no estaba hecho**, mientras que ya hay cuatro clases jugables.

| Contenido | Primera versión jugable | Más adelante |
|---|---|---|
| Clases | Las 4 actuales y Zhex | Las otras 7 |
| Pisos | 8, de 7 a 11 salas (Joel, 29-12-2026; se aprobaron 3) | - |
| Mapa | Salas prefabricadas en orden aleatorio | Generación con bifurcaciones |
| Salas | Combate, supervivencia (añadida el 23-12-2026), escena del crimen (28-12-2026), despacho, descanso y jefe | Pacto |
| Facciones | 1 | 4 más (Joel, 28-12-2026; antes, 5) |
| Jefes | 1, Nhoi. Se aprobó con 2 fases y Joel lo ha pedido con 4 umbrales | Resto |
| Evoluciones | 2 melee y 2 a distancia, una por run | 10, dos por run |
| Pistas | De nivel, 5 rarezas (Joel, 25-12-2026; se aprobaron 3), y clave (Joel, 27-12-2026) | Pacto |
| Objetos | 48 con sus pasivas (Joel, 25-12-2026; se aprobaron unos 10, solo estadísticas) | Nuevos, con el visto bueno de Joel |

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
3. **Levee:** resuelto con su rework (sección 3).
4. **Bloqueo:** si existe aparte del parry. Propuesta: no; solo parry.
5. **Cooldowns de activas:** resuelto (sección 2, Habilidades).
6. **Evoluciones:** nombres y pasivas resueltos (sección 4). Quedan los ajustes propuestos y los valores que faltan.
