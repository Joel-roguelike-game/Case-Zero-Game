# ESTUDIO.md

Guía para estudiar los últimos cambios: qué problema había, qué idea lo resuelve y dónde verlo. El funcionamiento completo de cada sistema está en [ARCHITECTURE.md](ARCHITECTURE.md). Joel guarda aparte lo ya estudiado, y aquí solo queda lo nuevo.

## 1. Muertes que no dan recompensa

**Dónde:** `EnemyHealth.Kill` y `LeveeActive.Run`.

**Problema.** Al acabar una sala de supervivencia, `Kill()` mata a todos sin lanzar `OnEnemyKilled`, así que no hay focus ni bajas. Pero la activa de Levee no escuchaba ese evento: miraba en cada frame si su objetivo estaba muerto (`isDead`). Veía una muerte y daba la recompensa.

**Idea.** "Está muerto" no dice **por qué**. `Kill()` lo apunta en `KilledByRoom`, y Levee lo comprueba:

```csharp
killed = target && !target.health.KilledByRoom;
```

**Regla útil:** hay dos formas de enterarse de algo.

| Forma | Ejemplo | Qué sabes |
|---|---|---|
| Evento | `OnEnemyKilled` | Que ha pasado y quién lo ha hecho |
| Mirar un estado | `isDead` | Solo cómo está ahora |

Para dar recompensas, mejor el evento.


## 2. Elegir personaje al empezar

**Dónde:** `GameMenu.BuildClassScreen` y `GameMenu.ChooseClass`.

**Problema.** Los assets de las clases estaban en una carpeta normal. Unity solo mete en el juego final lo que alguien referencia, y la escena solo referenciaba una clase: el menú no tenía forma de encontrar las otras.

**Idea.** Todo lo que está dentro de una carpeta llamada `Resources` se incluye siempre y se puede cargar por código:

```csharp
Classes = new List<SOPlayerClass>(Resources.LoadAll<SOPlayerClass>(ClassFolder));
```

El menú crea una tarjeta por cada clase encontrada y saca los datos de su asset. Añadir un personaje no exige tocar el menú.

**Mover un asset sin romper nada.** Las referencias no guardan la ruta, sino el `guid` que está en el `.meta`. Por eso el `.meta` tiene que moverse siempre con su archivo.

**Trampa habitual: botones creados en un bucle.**

```csharp
for (int i = 0; i < Classes.Count; i++)
{
    SOPlayerClass playerClass = Classes[i];
    AddButton(..., () => ChooseClass(playerClass));
}
```

El código de `() =>` se ejecuta al pulsar, no al crear el botón. Si usara `Classes[i]`, al pulsar `i` ya valdría 4 y daría error. Una variable creada dentro del bucle es distinta en cada vuelta, y cada botón recuerda la suya.

## 3. Repartir sin repetir: cajas en las esquinas

**Dónde:** `RoomCombat.SpawnBlocks`.

**Idea.** Se hace una lista con las 4 esquinas y, cada vez que sale una, se quita de la lista. Es como sacar bolas de una bolsa sin devolverlas:

```csharp
int index = Random.Range(0, corners.Count);
positions.Add(corners[index]);
corners.RemoveAt(index);
```

La alternativa, tirar al azar y repetir si ya estaba ocupada, da vueltas de más y puede no acabar nunca si se piden más cajas que esquinas. Aquí el bucle también termina cuando la bolsa está vacía.

**Ampliado a 6 cajas.** Cuando se vacía la bolsa de las esquinas, se rellena una sola vez con los dos sitios de las paredes. Y para repartir probabilidades distintas (`RollBlockCount`) basta un número de 0 a 100 y mirar en qué tramo cae: de 0 a 30, ninguna; de 30 a 65, 1 o 2; y así hasta 100.

Las cajas quedan a 3 unidades de cada pared, no pegadas: más cerca, el HUD las taparía.

## 4. Invulnerabilidad de Blade: por qué no reutilizar la del dash

**Dónde:** `PlayerHealth.StartSkillInvulnerability` y `BladeActive.Run`.

**Idea.** Llamar a `StartDashInvulnerability(0.5f)` habría funcionado hoy, pero diría algo falso: que Blade está haciendo un dash. Cualquier cosa futura que dependa del dash fallaría. Con la del parry sería peor: cada ataque ignorado contaría como parry.

Cada invulnerabilidad guarda **cuándo termina la suya**:

```csharp
skillInvulUntil = Mathf.Max(skillInvulUntil, Time.time + duration);
```

- No hace falta una corrutina que la apague: basta con comparar con `Time.time`.
- `Mathf.Max` impide que una corta recorte otra más larga.
- Ser invulnerable es tener activa **cualquiera** de las cuatro, pero solo `IsParrying` cuenta parrys.

**Ventana del parry.** Era un `0.25f` escrito en mitad del código. Ahora es el campo `parryInvulnerability` (hoy 0,3), que se ve y se ajusta en el Inspector.

## 5. Una prueba que fallaba sin que fallara el juego

**Dónde:** una prueba antigua de Caela, ya borrada. Hoy lo hace `CombatDebugWeapons.RunWeaponTest`.

La prueba dio `MAL` dos veces y después `BIEN`. La pista estaba en la consola: en los intentos malos Caela acababa con 3 cargas y en el bueno con 1. La prueba solo da una, así que las otras venían de tocar a los enemigos: el jugador se había movido, y el golpe salía desde otro sitio.

**Regla útil:** una prueba automática debe controlar todo lo que influye en su resultado. Ahora bloquea los controles mientras dura.

## 6. Dos monedas, dos sitios donde vivir

**Dónde:** `PlayerStats.GainGold` y `RunManager`.

La pregunta que decide dónde guardar un dato es **cuánto debe durar**:

| Dato | Dónde vive | Cuándo desaparece |
|---|---|---|
| Oro que tienes (`gold`) | `PlayerStats`, en la escena | Al recargar la escena, es decir, en cada run |
| Oro conseguido (`goldEarned`) | `PlayerStats`, en la escena | Igual, pero antes se convierte en conocimiento |
| Conocimiento total | Archivo en el disco | Nunca |

Por eso no hay código para "borrar el oro al morir": desaparece con la escena.

**Dos variables para el oro.** Hoy valen lo mismo, porque no se puede gastar. Cuando haya vendedores, comprar bajará `gold` y no `goldEarned`. Con una sola variable, gastar te quitaría conocimiento.

**División entre enteros.** `250 / 100` da 2, no 2,5: al dividir dos `int`, C# quita los decimales. Aquí es justo lo que queremos.

**Guardar una sola vez.** La run puede terminar de tres formas: morir, terminarla desde la pausa o cerrar el juego. Todas llaman a `EndRun()`, y a veces dos seguidas (morir y luego cerrar). La variable `saved` evita sumar dos veces.

## 7. Archivos de guardado

**Dónde:** `SaveSystem`.

**De objeto a texto.** `JsonUtility` convierte una clase marcada con `[Serializable]` en texto, y al revés:

```csharp
string text = JsonUtility.ToJson(data, true);
SaveData data = JsonUtility.FromJson<SaveData>(text);
```

El archivo queda así, y se puede abrir con el bloc de notas:

```json
{
    "playTime": 3725.5,
    "knowledge": 42
}
```

Si más adelante se añade un campo, los archivos antiguos siguen valiendo: el campo que falta toma su valor por defecto.

**Dónde se guarda.** En `Application.persistentDataPath`, una carpeta del usuario. La del juego puede ser de solo lectura y se sustituye al actualizar.

**No perder la partida.** Si el juego se cierra mientras escribe, el archivo queda a medias. Por eso se escribe en otro y se cambia al final:

```csharp
File.WriteAllText(temporary, ...);
File.Replace(temporary, path, null);
```

En todo momento hay un archivo completo: el viejo o el nuevo.

**Vacío no es lo mismo que dañado.** Si los dos se trataran como "empezar de cero", un archivo dañado se borraría al guardar la siguiente run. `TryRead` los distingue, y el dañado no se puede elegir.

**Probar sin romper nada.** La prueba automática usa el archivo 0, que el menú no ofrece. Así no toca tus partidas.

## 8. El guardado, paso a paso

**1. Al abrir el juego** no se lee nada. `SaveSystem.CurrentSlot` vale 0: ningún archivo en uso.

**2. En "Elige archivo"**, el menú llama a `TryRead` con cada hueco para enseñar sus datos. `TryRead` lee el texto del disco y lo convierte en un `SaveData`.

**3. Al elegir uno**, `Select` deja ese `SaveData` en `SaveSystem.Current`. Desde aquí se trabaja con la copia que está en memoria.

**4. Durante la run** no se toca el disco. `RunManager` lleva sus cuentas aparte.

**5. Al terminar**, `EndRun` llama a `AddRun`: suma la run a `Current` y lo escribe entero en el disco.

Es decir: **leer una vez, trabajar en memoria y escribir en un momento concreto**. Escribir en cada frame sería lento, y escribir en muchos sitios haría difícil saber quién estropeó un dato.

**Dónde está.** En Windows, `Application.persistentDataPath` es:

```
C:\Users\<usuario>\AppData\LocalLow\<compañía>\<juego>\save_1.json
```

La compañía y el nombre del juego salen de Project Settings > Player. Ahora son `DefaultCompany` y `Case zero`. Si cambian, la carpeta es otra y el juego no encuentra los guardados antiguos.

**¿Se puede hacer trampa?** Sí: es texto. Basta con abrirlo y cambiar `"knowledge": 3` por `9999`. Las defensas posibles:

| Defensa | Qué frena | Límite |
|---|---|---|
| Ninguna (ahora) | Nada | Fácil de leer y de arreglar mientras desarrollas |
| Firma: guardar también un código calculado con los datos y una clave secreta | A quien edita el texto a mano | La clave va dentro del juego: quien lo desmonte la encuentra |
| Guardar en un servidor | Casi todo | Exige conexión y mantener un servidor |

En un juego de un jugador, quien edita su archivo solo se afecta a sí mismo. Importaría con clasificaciones en línea.

## 9. Cómo crecerá el guardado: desafíos

Todavía no está hecho. La propuesta completa está en DESIGN.md, sección 5.

**La idea.** El archivo no guarda "las reglas", solo **números y nombres**. Las reglas ("3 veces, con Levee") están en el juego:

```json
{
    "challenges": [ { "id": "defeat_selmon_with_levee", "progress": 2 } ],
    "unlocked": [ "character_xeno" ]
}
```

Al terminar una run, cada desafío mira el resumen de esa run y dice cuánto avanza:

```csharp
// Derrotar a un jefe con un personaje
return run.playerClass == wantedClass && run.bosses.Contains(boss) ? 1 : 0;

// Daño total con un personaje
return run.playerClass == wantedClass ? run.damage : 0;
```

El de las 3 rutas funciona igual: 1 si la run se completó, era ese personaje y al menos la mitad de las salas eran de la facción. Aunque la condición sea complicada, en el archivo solo queda un número.

**Dos detalles técnicos.**
- `JsonUtility` no sabe guardar un `Dictionary`. Por eso se usa una lista de parejas.
- El daño acumulado irá en un `long` o un `double`. Un `float` tiene unas 7 cifras exactas: a partir de 16 millones, sumar 1 ya no cambia nada.

**Lo que no se guarda, se pierde.** Si hoy no se apunta el daño con cada personaje, un desafío futuro no podrá contar lo ya jugado.

## 10. Herencia: lo común se escribe una vez

**Dónde:** `Pickup`, `AmmoPickup` y `GoldPickup`.

El oro en el suelo hace casi lo mismo que la munición: esperar, mirar si el jugador lo toca y desaparecer. En lugar de copiar ese código, está en `Pickup`, y cada tipo solo escribe lo suyo:

```csharp
protected abstract bool Collect();
```

- `abstract` significa "todas las hijas deben escribirlo": sin él no compila.
- Devuelve `false` si no se puede coger, como la munición cuando está llena. Entonces se queda en el suelo.

Para limpiar la sala basta con buscar `Pickup`, y salen los dos tipos. Uno nuevo, como una poción, se limpiaría sin tocar nada.

**Sortear entre varias opciones.** `BreakableBlock.RollContent` tira **un solo** número entre 0 y 1, y cada contenido ocupa un tramo: hasta 0,25 vacía, hasta 0,55 munición, hasta 0,85 oro y el resto, las dos cosas. Con una tirada por opción, las probabilidades se mezclarían.

## 11. Sprites distintos que se veían iguales

**Dónde:** `AttackVisuals.GetMaterial`.

**Problema.** Las cajas, las balas, el oro y el aviso de los enemigos se veían con el mismo dibujo. El código asignaba a cada uno su sprite correcto: el fallo estaba al dibujarlos.

**Cómo dibuja Unity un sprite.** Hacen falta tres cosas:

| Pieza | Qué es |
|---|---|
| Textura | La imagen, píxel a píxel |
| Shader | El programa de la tarjeta gráfica que la pinta |
| Material | Un shader con sus valores, como la textura o el color |

Para ir más rápido, URP agrupa los objetos que comparten shader (**SRP Batcher**). El shader antiguo `Sprites/Default` no está preparado para eso. Unity tiene registrado un fallo con el mismo síntoma: todos los sprites salen con la misma imagen.

**Solución.** Dos cambios:
1. El shader de sprites propio de URP, que sí es compatible.
2. Un material para cada textura, guardado en un diccionario para crearlo una sola vez:

```csharp
if (materials.TryGetValue(texture, out Material material) && material != null)
    return material;
```

**Un síntoma puede esconder otro.** Parecían dos fallos: "las cajas no salen" y "los dibujos son iguales". El registro decía que había 3 cajas y que se habían roto dos. Estaban, pero no parecían cajas.

**Probar lo que se ve.** Comprobar `sprite` habría dado `BIEN` con el fallo delante. La prueba nueva hace una captura de la pantalla y compara los colores.

## 12. Interactuar con Espacio: una base y tres objetos

**Dónde:** `Interactable`, `RoomDoor`, `Vendor` y `ClassChanger`.

Una puerta, un vendedor y el cubo del lobby hacen casi lo mismo: se dibujan, tienen un texto, miran si estás cerca y esperan la tecla. Es la misma idea del apartado 10: eso va en `Interactable`, y cada hija solo escribe qué pasa al usarla:

```csharp
protected override void Interact()
{
    GameMenu.Instance.OpenClassChange();
}
```

**Estar cerca.** Se agranda el rectángulo del objeto 1 unidad por cada lado y se mira si toca el del jugador (`Bounds.Intersects`). Así no hace falta pegarse a él.

**Pulsar no es mantener.** `WasPressedThisFrame()` solo es cierto en el frame en que baja la tecla. Con `IsPressed()`, mantener Espacio medio segundo a 60 FPS cobraría unas 30 veces.

**Crear cualquier tipo con un solo método.** `Create<T>` es un método **genérico**: `T` es un hueco que se rellena al llamarlo.

```csharp
protected static T Create<T>(...) where T : Interactable
```

`Create<Vendor>(...)` devuelve un `Vendor`, y `Create<RoomDoor>(...)`, un `RoomDoor`. El `where` prohíbe usarlo con algo que no sea un `Interactable`.

**Añadir la tecla.** La acción `Interact` está en `PlayerInput.inputactions`, dentro del mapa `Gameplay`. Los menús bloquean ese mapa entero, así que Espacio deja de responder en ellos sin escribir nada más.

## 13. Lobby y run: un dato que lo decide todo

**Dónde:** `RunManager.RunStarted` y `BeginRun`.

El lobby no es otra escena: es una sala más. Lo que cambia es `RunStarted`, y cada sistema lo consulta:

| Sistema | En el lobby (`false`) | En la run (`true`) |
|---|---|---|
| Tiempo | No cuenta | Cuenta |
| HUD | Conocimiento, moneda gris | Oro, moneda dorada |
| Puertas | Una, "Comenzar run" | 2 o 3 al azar |
| Pausa | "Menú principal" | "Terminar run" |
| Guardado | Nada que guardar | Guarda al terminar |

**Una sola variable, no cinco.** Si el HUD, el menú y las puertas llevaran cada uno la suya, tarde o temprano una se quedaría sin actualizar.

**Empezar de cero.** En el lobby puedes disparar y gastar munición. `BeginRun` vuelve a cargar la clase, y eso deja vida, munición y focus como al principio.

**Salas sin enemigos.** Una sala abre sus puertas cuando termina su corrutina `Run`. La de `SORoomSafe` coloca los objetos y acaba con `yield break`, así que se abren al entrar. No hubo que cambiar cómo funcionan las puertas.

**Volver al lobby.** Se recarga la escena, que borra todo lo de la run. Pero el menú sobrevive a la recarga, y necesita saber qué enseñar después. Lo apunta antes en `screenAfterLoad`: la elección de personaje o el menú principal.

## 14. Gastar sin romper otras cuentas

**Dónde:** `PlayerStats.SpendGold` y `Vendor`.

```csharp
if (gold < amount)
    return false;

gold -= amount;
return true;
```

- Primero comprueba y después resta. Al revés, el oro podría quedar en negativo.
- Devuelve si se ha podido pagar. El vendedor lo usa para el mensaje y, en el futuro, para decidir si entrega el objeto.
- Solo baja `gold`, no `goldEarned`. Por eso gastar no te quita conocimiento al terminar (apartado 6).

**Para practicar.** Crea un cofre que dé 20 de oro una sola vez. Hereda de `Interactable`, llama a `player.GainGold(20)` en `Interact` y destruye el objeto. Colócalo en `CreateContent` de `SORoomRest`.

## 15. Golpear en un cono

**Dónde:** `MeleeArea.Hit` e `IsInAngle`.

Unity no tiene una función que busque en un cono. Se hace en dos pasos:

1. `Physics2D.OverlapCircleAll(origin, reach)` devuelve todo lo que hay en el círculo entero.
2. Se descarta lo que queda fuera del ángulo.

**Medir el ángulo.** `Vector2.Angle` da los grados entre dos direcciones: hacia dónde golpeas y dónde está el enemigo. Un cono de 120 grados tiene 60 a cada lado, por eso se compara con la mitad:

```csharp
Vector2.Angle(direction, offset) <= angle / 2f
```

**Un enemigo no es un punto.** Si solo se mirara su centro, un enemigo grande con medio cuerpo dentro del dibujo no recibiría daño. Se hacen dos comprobaciones, y basta con una:

- Su punto más cercano a ti está dentro del ángulo (`ClosestPoint`).
- Uno de los dos lados del cono lo atraviesa (`IntersectRay`). Cubre al enemigo cuyo punto más cercano queda fuera, pero que asoma dentro.

**El dibujo y el daño usan los mismos números.** `MeleeArea` guarda un solo ángulo y un solo alcance, y con ellos dibuja y golpea. Así, lo que ves es lo que daña.

**Un detalle del dibujo.** `AttackVisuals` guardaba un único sprite de sector. Con enemigos de 90 grados y tú de 120, lo habría creado de nuevo en cada cambio. Ahora usa un diccionario: un sprite por ángulo, creado una sola vez.

**Para practicar.** Cambia `meleeAngle` y `meleeReach` en el asset de un arma melee y pruébala. Con más alcance y menos ángulo se parece a una lanza.

## 16. Diez armas distintas sin diez `if`

**Dónde:** `WeaponPassive`, `WeaponHandler` y la carpeta `Weapons/Passives`.

La forma rápida sería escribir en `WeaponHandler` "si es la Katana, haz esto; si es la Magnum, esto otro". Con 10 armas serían decenas de `if` mezclados, y tocar una podría romper otra.

En su lugar, `WeaponHandler` no sabe qué arma llevas. En ciertos momentos pregunta a la pasiva:

```csharp
if (meleePassive == null || !meleePassive.StartAttack(direction))
    Strike(direction, CreateMeleeHit());
```

Se lee así: "si no hay pasiva, o la pasiva no quiere hacer el ataque a su manera, doy el golpe normal".

`WeaponPassive` tiene todos esos métodos vacíos con `virtual`. Cada arma escribe con `override` solo los que necesita. El Francotirador entero son 3 líneas:

```csharp
public override void PrepareShot(Shot shot)
{
    shot.pierces = true;
    shot.pierceDamagePercent = pierceDamagePercent;
}
```

**`abstract` y `virtual`.** `abstract` en la clase impide usar `WeaponPassive` sola: siempre será una de las diez. `virtual` en un método da un comportamiento por defecto que se puede cambiar.

**Por qué un prefab y no un ScriptableObject.** Las pasivas necesitan memoria: cuántas balas llevas, cuánto has cargado. Un ScriptableObject es un archivo compartido, y esa cuenta seguiría ahí en la siguiente run. Un prefab se copia al equipar el arma y se destruye al quitarla: cada copia empieza de cero.

## 17. Cambiar un golpe sin cambiar el arma

**Dónde:** `MeleeHit` y `Shot`.

La Alabarda tiene un 50 % más de alcance. Si la pasiva escribiera en el asset (`weapon.meleeReach *= 1.5f`), cada golpe lo multiplicaría otra vez, y además quedaría guardado en el proyecto al salir del juego.

Por eso cada golpe crea su propia copia de los datos:

1. `new MeleeHit(stats)` copia los valores del arma.
2. `PrepareHit(hit)` deja que la pasiva los cambie.
3. `MeleeArea` golpea con el resultado, y la copia se olvida.

`Shot` hace lo mismo con los disparos, y tiene un uso más: lo comparten todos los perdigones. Así la Escopeta automática puede contar cuántos han dado al mismo enemigo.

## 18. Cómo funciona cada evolución

| Arma | La idea |
|---|---|
| Katana | Guarda cuándo atacaste por última vez. Si hace 2 s o más, mueve al jugador con `Lunge` y da una estocada que cubre todo el recorrido de una vez |
| Claymore | `StartAttack` solo apunta la hora. En `Update` espera a que sueltes, y `Mathf.Lerp` calcula el daño entre 400 y 850 según el tiempo. Cancelar: apartado 20 |
| Guadaña | En cada frame del dash arrastra un círculo desde la posición anterior a la actual. Mirar solo la posición actual se saltaría enemigos. El giro: apartado 20 |
| Alabarda | Mide hasta la parte más lejana del enemigo. Si llega al último cuarto, cuenta como la punta |
| Chakrams | El proyectil guarda a quién ha tocado y busca al más cercano de los demás |
| Fusil | Los segundos que llevas disparando, redondeados hacia abajo, son la posición en la lista de niveles |
| Escopeta | Al sexto perdigón en el mismo enemigo, lo quema. Compara con `==` para hacerlo una vez y no siete |
| Francotirador | La bala no se destruye al acertar. Recuerda a quién ha golpeado para no repetir en el frame siguiente |
| Destrozadora | Cada virote guarda su hora de caducar. La lentitud se calcula según cuántos quedan |
| Magnum | Cuenta balas y, a la sexta, apunta cuándo podrá volver a disparar |

**Guardar la hora en vez de contar tiempo.** Casi todas apuntan un momento (`readyAt = Time.time + 3`) y después lo comparan con `Time.time`. Es más simple que restar en cada frame, y se detiene solo con la pausa.

## 19. Quemadura y sangrado

**Dónde:** `StatusDot`, `EnemyDotController` y `EnemyCombat.ReceiveHit`.

- Los dos son la misma clase con un `DotType` distinto. Solo cambian el color y quién los aplica.
- `EnemyDotController.Apply` busca si el enemigo ya tiene uno de ese tipo. Si lo tiene, renueva la duración; si no, lo crea. Por eso no se acumulan.
- El controlador se añade con `AddComponent` la primera vez: no hizo falta tocar los prefabs de los enemigos.
- `triggersOnHit = false` indica que no es un golpe. Sin eso, el sangrado gastaría el bonus de Caela.

**Un fallo que el compilador no ve.** `CombatDebug` está repartida en tres archivos (`partial`). Si una lista estática de uno usa otra lista de otro, C# no garantiza cuál se crea primero, y la segunda podría no existir aún. Por eso `CreateWeaponTests()` es un método: se ejecuta cuando se le llama.

**Para practicar.** Abre `Prefabs/WeaponPassives/MagnumPassive` y cambia `cylinder` a 3. Después crea una pasiva nueva que herede de `WeaponPassive` y cure 1 de vida por cada golpe, con `OnMeleeHit`.

## 20. Ajustes tras la primera prueba de las armas

**Energía según la cadencia.** Dónde: `WeaponHandler.GetMeleeStaminaCost`.

```csharp
return MeleeStaminaPerSecond / stats.weaponMelee.attackSpeed;
```

Antes todos los golpes costaban 10, y las armas rápidas se quedaban sin energía enseguida. Al dividir entre la cadencia, un arma que golpea el doble paga la mitad por golpe. En un segundo todas gastan lo mismo: 3 golpes de 5 con la Katana, medio golpe de 30 con la Claymore.

**Cancelar la Claymore.** Dónde: `ClaymorePassive.CancelCharge`.

- La pasiva se suscribe a `OnDash` y `OnParry`. `PlayerMovement` no sabe que existe la Claymore: solo anuncia que has esquivado.
- Los eventos se lanzan después de pagar la energía. Si pulsas Shift sin energía, no hay esquiva y la carga sigue.
- Quien se suscribe con `+=` debe quitarse con `-=`. Se hace en `OnDisable`; si no, el evento llamaría a un objeto ya destruido.
- **El detalle fácil de olvidar:** al cancelar sigues con el botón pulsado, y en el frame siguiente empezaría otra carga. `waitingRelease` bloquea el ataque hasta que lo sueltas.

**El giro de la Guadaña.** Dónde: `ScythePassive.StartAttack`.

`spinReady` se activa al hacer sangrar y se apaga al atacar: es lo que lo limita a un solo golpe. El segundo dato, `spinGiven`, cubre un caso raro. El sangrado se revisa en cada frame del dash; si atacas a mitad, gastas el giro, y el frame siguiente te daría otro. Con `spinGiven`, cada dash da uno como máximo.

**Una prueba que no podía fallar.** La quemadura de la escopeta pasó de usar el daño cuerpo a cuerpo al daño a distancia. La prueba usaba a Xeno, que tiene el mismo valor en los dos: habría salido `BIEN` con el código antiguo y con el nuevo. Ahora usa a Blade (13 y 11). Una prueba solo sirve si puede dar mal.

**Para practicar.** Haz que el giro de la Guadaña caduque a los 5 s. Pista: guarda la hora, como en el apartado 18.

## 21. Zhex: tres reglas que comparten un dato

> Las semillas ya no existen: hoy Zhex usa heridas (apartados 76 a 78). La versión de aquí está en git, en `b39d84b`.

**Dónde:** `ZhexPassive`, `StatusDot` y `EnemyDotController`.

Plaga, devorar y ritual parecen tres sistemas, pero los tres hacen la misma pregunta: ¿cuántas semillas tiene este enemigo y cuánto daño les queda? Por eso las semillas las guarda el enemigo, y no Zhex.

**Una semilla es otro sangrado.** `StatusDot` ya hacía daño cada segundo con números de color. Solo se añadió `Stacks`: el daño de cada segundo es `damagePerTick * Stacks`. Como "plantar otra renueva la duración de todas", basta un contador y una sola duración, sin tres relojes.

**Los eventos hacen de aviso:**

| Evento | Qué hace Zhex |
|---|---|
| `OnPlayerShot` | Cuenta. El sexto disparo lo tiñe de rojo y le añade `onFirstHit`: "cuando aciertes, planta" |
| `OnMeleeHit` | Si el enemigo tiene 2 o más, devora |
| `OnEnemyKilled` | Si tenía semillas, busca al más cercano y planta una |

`shot.onFirstHit = enemy => Plant(stats, enemy, 1)` guarda una función dentro del disparo. La bala no sabe qué es una semilla: al acertar, ejecuta lo que lleve.

**El orden importa.** `Devour` quita las semillas antes de hacer daño. Al revés, si el golpe matara, el enemigo moriría con semillas y saltaría la plaga además de haberlas devorado.

## 22. Paralizar sin tocar cada IA por dentro

**Dónde:** `EnemyCombat.Paralyze` e `IEnemyBehaviour`.

La forma directa sería escribir `if (paralizado) return;` en cada IA. Pero sus ataques son corrutinas con `WaitForSeconds`, que seguirían contando: el enemigo atacaría en mitad de la parálisis.

En su lugar se apagan los scripts y se detienen sus corrutinas.

- **Qué scripts.** `IEnemyBehaviour` es una interfaz vacía: solo sirve de etiqueta. `GetComponents<IEnemyBehaviour>()` devuelve los que la llevan, y deja fuera la vida y el daño con el tiempo, que deben seguir.
- **Volver a empezar bien.** Si el Squishy estaba cargando, su variable `attacking` se quedaría en `true` y no atacaría nunca más. Por eso cada IA la reinicia en `OnDisable`.
- **Encender solo lo apagado.** Se guarda una lista. Si se encendieran todos, volvería a activarse alguno que ya estaba apagado por otro motivo.

**Para practicar.** Haz que los jefes también queden aturdidos por un parry, pero la mitad de tiempo.

## 23. Barras que no son rectángulos

**Dónde:** `SlantedBar`.

Unity dibuja la interfaz con triángulos. `Image` pone dos y forma un rectángulo; para otra forma hay que poner los nuestros. Se hereda de `MaskableGraphic` y se escribe `OnPopulateMesh`, que Unity llama cuando toca redibujar:

1. `AddVert` añade un punto.
2. `AddTriangle` une tres puntos por su número.

**La forma son unos pocos números.** `offsets` dice cuánto se desplaza la barra a la derecha a cada altura. `{ 0, 22 }` la inclina, y `{ 0, 30, 0 }` adelanta el centro: una flecha.

**Vaciarla sin deformarla.** Todas las alturas miden lo mismo de largo, así que el relleno es el mismo dibujo con ese largo multiplicado por la vida que queda. Al 55 % sigue acabando en punta, y ocupa justo el 55 % de la superficie.

**Por qué no se veían las barras.** Quien dibuja de verdad es otro componente, `CanvasRenderer`; `SlantedBar` solo le entrega los triángulos. `Image` y los textos llevan `[RequireComponent(typeof(CanvasRenderer))]`, que lo añade al crearlos, y a la nuestra le faltaba. Unity no da ningún error. Las pruebas tampoco lo vieron porque comparaban `Ratio`, que era correcto: **un dato bien calculado no demuestra que se vea**. Ahora miran también `depth`, que vale -1 si el Canvas no dibuja la pieza.

**Redibujar solo si cambia.** Avisar con `SetVerticesDirty()` cuesta, y el HUD escribe `Ratio` en cada frame. Por eso la propiedad compara antes: si el valor es el mismo, no hace nada.

## 24. Un panel de estadísticas en tiempo real

**Dónde:** `StatsPanel`.

Cada fila guarda **cómo conseguir** su valor, no el valor:

```csharp
AddRow("Daño a distancia", () => stats.distDmg.Current);
```

`() => ...` es una función sin nombre, y su tipo es `Func<float>`: "algo que, al llamarlo, devuelve un número". En cada frame se llama a las 11 y se reescriben solo las que cambian. Si se guardara el número, se quedaría con el del momento de crear la fila.

**Dos detalles:**

- `shown` empieza en `float.NaN`, que no es igual a nada. Así, la primera comparación siempre falla y todas las filas se escriben al empezar.
- El panel usa `Time.unscaledDeltaTime` para moverse: el parry ralentiza el juego, y el panel no debe ir a cámara lenta.

**Para practicar.** Añade una fila con la vida máxima. Después, prueba `{ 0, 15, 30, 15, 0 }` como forma de la barra de vida.

## 25. Dos acciones con el mismo cooldown

**Dónde:** `PlayerMovement`.

Antes había dos variables, `canDash` y `canParry`, y cada acción miraba la suya. Ahora las dos miran y cambian la misma, `defenseReady`:

1. Al empezar cualquiera de las dos, pasa a `false`.
2. Termina la acción y la corrutina espera su cooldown.
3. Vuelve a `true`, y las dos quedan libres a la vez.

**Por qué siguen existiendo `dashCooldown` y `parryCooldown`.** Lo compartido es el bloqueo, no la duración. Caela reduce solo el del parry: tras un parry con éxito recupera antes las dos acciones, y tras un dash espera lo mismo que todos.

**El valor del Inspector gana.** En el código, `dashCooldown` ya valía 1, pero el prefab del jugador tenía guardado 2,5 y Unity usa ese. Para cambiar un campo público hay que mirar también el prefab.

**Devolver si ha salido.** `TryDash` y `TryParry` devuelven `true` si la acción empieza. El teclado ignora la respuesta, pero la prueba la usa: intenta la segunda acción en cada frame y mide cuánto tarda en salir.

**Para practicar.** Haz que un parry con éxito deje `defenseReady` en `true` al momento. Pista: `CombatEvents.OnParrySuccess`. Cuidado con la corrutina que sigue esperando.

## 26. Un jefe separado en dos clases

**Dónde:** `Boss` y `NhoiAI`.

**Problema.** Los umbrales, el ritmo de ataques y la barra serán iguales en todos los jefes. Escritos dentro de Nhoi, habría que copiarlos en el siguiente.

**Idea.** `Boss` es una clase abstracta: sabe **cuándo** atacar. `NhoiAI` hereda de ella y sabe **qué** ataques hay. Cada uno se registra en `Awake` con tres datos:

```csharp
AddAttack(Fall, (distance, last) => distance > fallDistance, FallRoutine);
```

- El nombre.
- Una condición. Es una función guardada como dato (`Func<float, string, bool>`): recibe la distancia y el ataque anterior, y responde si se puede usar. Así "después del tirón, o a 10 o más" es una sola línea.
- La corrutina del ataque.

`TryChooseAttack` pregunta a todos, se queda con los posibles y elige uno al azar. No sabe nada de Nhoi.

**El ritmo es un solo número.** `wait` son los segundos que faltan para atacar. Empieza en 1,5 con cada ataque y, tras el tercero, pasa a valer entre 3 y 5. Se resta en `Update`, que no se ejecuta con el script apagado: el aturdimiento no gasta el descanso.

**Para practicar.** Cambia la condición de la Cruz para que nunca salga dos veces en la misma tanda de 3.

## 27. Umbrales que no se pueden saltar

**Dónde:** `Boss.LimitDamage`, `Boss.OnDamaged` y `EnemyCombat.ReceiveHit`.

**Problema.** Una Claymore cargada puede quitar más de un 20 % de la vida. Con un simple `if (vida <= 80 %)`, el jefe pasaría dos umbrales de golpe.

**Idea.** Recortar el daño **antes** de aplicarlo: con 1250 de vida y el umbral en 1200, un golpe de 400 quita 50. Después del golpe, `OnDamaged` ve que ha llegado al umbral y ejecuta `PassGate`.

**Interrumpir un ataque.** `Stun` es la parálisis de Zhex (apartado 22) con otro nombre: apaga el script y detiene sus corrutinas. Una corrutina detenida no ejecuta las líneas que le quedaban, así que nadie quitaría la marca del suelo. Por eso la limpieza no va al final del ataque, sino en `ClearAttack`, que se ejecuta tanto si termina como si se interrumpe.

**Dos puertas para lo mismo.** `Paralyze` es la que usan las habilidades, y no afecta a los jefes. `Stun` es la que usa el propio jefe.

**Para practicar.** Añade un quinto umbral al 10 %. ¿Qué partes se adaptan solas y cuáles no?

## 28. Cuchillas que siempre dejan un hueco

**Dónde:** `BossVolley` y `NhoiAI.CageRoutine`.

**Repartir en círculo.** Con `count` cuchillas, la número `i` va en el ángulo `360 * i / count`. El coseno y el seno de ese ángulo dan su dirección, y multiplicarla por el radio da su posición.

**Que quepa el jugador.** Mide 1 x 1, así que cada hueco debe ser mayor. El hueco es el espacio entre dos puntas vecinas, `2 * radio * seno(180 / count)`, menos el ancho de una cuchilla (0,3):

| Cuchillas | Radio 2,5 | Radio 5 |
|---|---|---|
| 6 | 2,2 | 4,7 |
| 8 | 1,6 | 3,5 |

**Caber no es lo mismo que esquivar.** La primera versión tenía radio 2,5, y el jugador cabía. Pero el jugador recorre 10 unidades por segundo: si ya se movía hacia una cuchilla, la tocaba en 0,2 s, menos de lo que se tarda en reaccionar. Con radio 5 tiene unos 0,45 s y huecos el doble de anchos.

**Un parry para todas.** `PlayerHealth` recuerda qué ataques ha contado ya. Si cada cuchilla se identificara a sí misma, parar la jaula contaría como 6 parrys. Todas pasan el mismo objeto, el grupo.

**No atravesar al jugador.** A 28 por segundo, una cuchilla avanza menos de media unidad en cada frame a 60 FPS, y mide 1,6: no puede saltárselo.

**Para practicar.** Pon `cageBladesUpgraded` a 12 y calcula el hueco antes de probarlo.

## 29. La barra del jefe

**Dónde:** `BossBar` y `UIBuilder.CreateSlantedBar`.

- **Reutilizar.** Las barras del jugador ya eran un fondo, un relleno y un reborde. Ese código ha salido de `PlayerHUD` a `UIBuilder`, y lo usan los dos.
- **Pinchos del rombo.** Son las esquinas de un cuadrado del mismo tamaño sin girar, dibujado detrás.
- **Las marcas.** Son `SlantedBar` muy estrechas, con la inclinación de la barra. Si fueran verticales, el borde del relleno no coincidiría con ellas.
- **Un solo dato.** Las marcas y los umbrales leen la misma lista, `Boss.Gates`. Cambiarla mueve las dos cosas.

**Para practicar.** Haz que la barra parpadee en blanco un instante al pasar un umbral. Pista: guarda la `Phase` del frame anterior y compárala.

## 30. Pisos a partir de un solo número

**Dónde:** `RunManager.GetFloor`, `GetPlacement` y `OpenDoors`, y `SORoom.placement`.

**Un dato, no tres.** Se podrían guardar el piso, la sala del piso y la sala de la run, y subirlos en cada puerta. Si un sitio olvida subir uno, dejan de cuadrar. Aquí solo se guarda `RoomNumber`, y lo demás se calcula: `GetFloor` le va restando las salas de cada piso hasta que cabe en uno. La sala 20 es: 20 - 8 = 12, 12 - 8 = 4, así que piso 3, sala 4.

**Cambiar la distribución es cambiar una lista.** `FloorSizes` tiene los 8 tamaños. Añadir un piso es añadir un número.

**La sala dice dónde puede salir.** Cada `SORoom` tiene `placement`. `OpenDoors` mira qué toca en la siguiente sala y se queda con las que lo cumplen. No pregunta "¿es un jefe?", así que un segundo jefe solo necesita su asset con `EndOfEvenFloor`. Y como los jefes no son `Anywhere`, no pueden aparecer antes.

**Par o impar.** `floor % 2` es el resto de dividir entre 2: 0 en los pares.

**Devolver dos valores.** `GetFloor` devuelve el piso, y la sala sale por el parámetro `out roomInFloor`.

**Probar lo que nadie va a jugar entero.** Una run son 87 salas. La prueba "salas de los 8 pisos" las recorre en 2 segundos y compara las puertas con una lista escrita aparte. Si usara `FloorSizes`, un número mal puesto estaría mal en los dos lados y daría `BIEN`.

**Para practicar.** Haz que la sala anterior a cada jefe sea siempre la de descanso. Pista: un valor más en `RoomPlacement`.


## 31. Experiencia: subir varios niveles de golpe

**Dónde:** `PlayerStats.GainXp` y `SOProgression.GetXpToNextLevel`.

**Restar en lugar de poner a 0.** Si al subir se hiciera `xP = 0`, se perdería lo que sobra. Restando el coste, lo que queda ya es la experiencia del nivel siguiente.

**Por qué `while` y no `if`.** Un jefe da cientos de experiencia. Con `if` se subiría un nivel y la barra se quedaría por encima del 100 % hasta la siguiente muerte. El `while` sigue mientras quede para otro. Ejemplo a nivel 1 con 464:

| Vuelta | Nivel | Tiene | Cuesta | Queda |
|---|---|---|---|---|
| 1 | 1 -> 2 | 464 | 200 | 264 |
| 2 | 2 -> 3 | 264 | 254 | 10 |
| 3 | 3 | 10 | 320 | No llega: termina |

**Cuidado con el máximo.** Al nivel 30 el coste es 0, y `xP >= 0` siempre se cumple: el bucle no acabaría nunca y Unity se quedaría colgado. Por eso la condición comprueba antes el nivel máximo.

**Sumar siempre lo mismo.** `ApplyLevel` no hace `vida *= 1.07`, que crecería cada vez más. Calcula desde la clase: `base * (1 + 0.07 * (nivel - 1))`. Cambia la `Base` del `StatValue`, así que las pistas y las pasivas se aplican encima sin tocarlas.

**Para practicar.** Calcula a mano a qué nivel llega Levee con 1000 de experiencia y compruébalo con F7, que da 25 cada vez.

## 32. Escalar enemigos sin acumular

**Dónde:** `EnemyStats` y `SOProgression.GetHealthMultiplier`.

**Problema.** `Awake` ya escalaba al enemigo y después `InitializeFromLevel` lo escalaba otra vez, sobre el resultado. Con todos a nivel 1 no se notaba, porque multiplicar por 1 no cambia nada.

**Idea.** Guardar los valores del prefab (`firstHealth`...) y calcular siempre desde ellos. Llamarlo una vez o diez da lo mismo. Esa propiedad se llama **idempotencia**.

**Lineal o exponencial.** El daño suma un 12 % de la base en cada nivel. La vida multiplica la del nivel anterior, y por eso crece mucho más:

| Nivel | Daño | Vida |
|---|---|---|
| 5 | x1,48 | x3,57 |
| 11 | x2,2 | x11,63 |
| 17 | x2,92 | x23,85 |

Con x1,375 hasta el final, a nivel 17 sería x163. Bajar el multiplicador poco a poco evita ese disparo.

**Redondear una sola vez.** Se redondea la vida final. Redondear en cada nivel arrastraría el error de todos los anteriores.

**El nivel sale de la sala.** `Mathf.Lerp(inicio, fin, progreso)` da un punto entre dos números. En la sala 4 de 8 del piso 1 el progreso es 0,5: a mitad de camino entre 1 y 3, nivel 2.

**Para practicar.** En `Resources/Progression`, desactiva `scaleEnemies` y compara la misma sala. Después cambia `firstHealthStep` a 1,2 y mira cuánta vida tiene un Bruiser en el piso 4.

## 33. Sortear con probabilidades distintas

**Dónde:** `Clue.RollRarity`, `Clue.RollValue` y `Clue.Roll`.

**Tramos en una regla.** Imagina una regla de 0 a 100. Común ocupa los primeros 75, rara los 18 siguientes, y así. Se saca un número y se mira en qué tramo cae. El código no guarda los límites: resta el tramo que no ha tocado y compara con el siguiente. Con un 80: no es menor que 75, queda 5; 5 es menor que 18, así que es rara.

**La última no se comprueba.** Si no ha salido ninguna, es reliquia. Los decimales podrían sumar 99,9999, y así siempre hay resultado.

**Decimales con enteros.** Para un valor entre 3 y 5,9 con un decimal se sortea un entero de 30 a 59 y se divide entre 10. `Random.Range` con enteros **no incluye el máximo**, de ahí el `+ 1`. Redondear un decimal al azar haría que los extremos salieran la mitad de veces.

**Tres distintas.** Se copia la lista de estadísticas y cada una que sale se quita. La alternativa, repetir hasta que no coincida, no tiene un final asegurado.

**Cómo se prueba el azar.** Una tirada no demuestra nada. "rarezas y valores de las pistas" saca 30 000 cartas por nivel y admite 1,5 puntos de diferencia.

**Para practicar.** Añade una regla: si las 3 cartas son comunes, la última pasa a ser rara. ¿Dónde la pondrías? ¿Qué prueba dejaría de dar `BIEN`, y por qué es correcto?

## 34. Una pista que es su propio origen

**Dónde:** `Clue.ApplyTo`, `StatValue` y `PlayerStats.ApplyClue`.

`StatValue` guarda un modificador por origen, y repetir origen lo sustituye. Es lo que se quiere en una pasiva que se renueva. Si las pistas usaran como origen el jugador, la segunda de vida borraría la primera.

Cada `Clue` es un objeto nuevo, y dos objetos distintos son dos orígenes, aunque tengan los mismos datos. Se pasa a sí misma, `stat.SetPercent(this, ...)`, y las dos se suman sin ninguna lista aparte.

**Para practicar.** Haz una tecla de prueba que quite la última pista elegida. Pista: necesitas guardarla, y `RemoveModifiers`.

## 35. Esperar a que el jugador elija

**Dónde:** `RunManager.ChooseClues`, `GameMenu.OpenClues` y `ClueScreen`.

**Problema.** Las puertas deben abrirse después de elegir, pero `GameMenu` no sabe nada de puertas, y no conviene que lo sepa.

**Idea: pasar una función.** `OpenClues(stats, OpenDoors)`, sin paréntesis en `OpenDoors`, no la ejecuta: la entrega. `GameMenu` la guarda en un `Action` y la llama al terminar. Mañana el herrero podría usar la misma pantalla con otra función.

**Una cola.** `PendingClues` es un `Queue<int>`: el primero que entra es el primero que sale. Guarda desde qué nivel se subió, porque de él dependen las rarezas. Si se mirara el nivel actual, subir 3 de golpe daría las 3 elecciones con las probabilidades del último.

**Tiempo parado.** Con `Time.timeScale` a 0, `Time.time` no avanza. El medio segundo en que las cartas no responden usa `Time.unscaledTime`, que sigue el reloj real.

**Para practicar.** Añade un botón "Otras cartas" que vuelva a sortear una vez por sala. Pista: `ShowNextClue` ya sortea; te falta saber si se ha gastado.


## 36. Un precio que se dobla

**Dónde:** `PlayerStats.PayReroll`, `GameMenu.RerollClues` y `ClueScreen.SetClues`.

**Quién guarda qué.** El precio es de la run, no de la pantalla: si lo guardara `ClueScreen`, habría que acordarse de reiniciarlo al empezar otra. En `PlayerStats` lo reinicia `LoadClass`, igual que el oro y el nivel.

**Cobrar y subir juntos.** `PayReroll` hace las dos cosas o ninguna. `SpendGold` devuelve `false` si no llega el oro, y entonces el precio no cambia.

**Volver a sortear sin gastar la elección.** `ShowNextClue` mira la cola con `Peek`, que lee el primero sin sacarlo. Solo `ChooseClue` lo saca, con `Dequeue`. Por eso cambiar las cartas es llamar otra vez a `ShowNextClue`.

**Doblar crece muy deprisa.** Los primeros 4 cambios cuestan 150 en total, y los primeros 8, 2550.

**Cuándo vuelve a 10.** Al escoger una carta. Lo hace `ApplyClue`, el único sitio por el que pasa toda carta elegida.

**Para practicar.** Haz que el primer cambio de cada elección sea gratis. Pista: el precio inicial está en `SOProgression`, pero 0 por 2 sigue siendo 0.

## 37. Multiplicar una escala entera

**Dónde:** `focusCost`, `maxFocus`, `focusOnKill` y `EnemyCombat.FocusPerQuarter`.

**Qué cambia.** El HUD muestra el focus sin decimales. Matar a un Squishy daba 2, y con un 5 % más, 2,1: se leía 2. Ahora da 10, y con un 5 %, 10,5; en dos muertes ya se ve un punto más.

**Qué no cambia.** Costes y ganancias suben lo mismo, así que hacen falta las mismas muertes para llenar la barra. El 5 % ya contaba antes, porque `currentFocus` guarda decimales: solo era difícil de ver.

**Regla útil.** Si multiplicas todos los números de un sistema, cambia cómo se lee, no su equilibrio. Para que una estadística pese más hay que subir su porcentaje, no la escala.

**Un número escrito aparte.** El comprobador tiene su propia tabla de focus. Al cambiar los prefabs sin tocarla habría dado `MAL`, y eso es lo que debe hacer.

**Para practicar.** Levee necesita 300. Calcula cuántos Bruisers son sin mejoras (15 al morir, más 20 por los cuatro cuartos) y cuántos con un 30 % de ganancia.

## 38. Una poción en dos corrutinas

**Dónde:** `PlayerPotions`.

**Dos fases separadas.** `DrinkRoutine` espera 1,5 s y, al terminar, arranca `HealRoutine`, que cura durante 3 s. Separadas, la segunda ya no bloquea nada: mientras te curas puedes atacar.

**Quién prohíbe atacar.** La poción no apaga el arma. Solo dice `IsDrinking`, y cada acción lo pregunta antes de empezar: `CanAttack`, `TryParry` y `TryActivate`. Si apagara los controles, tendría que acordarse de encenderlos en todos los finales posibles, como morir o cambiar de clase.

**Curar justo 100.** En cada frame cura `100 / 3 * Time.deltaTime`. Los frames no encajan exactos en 3 s, y se pasaría un poco. Por eso `left` guarda lo que falta y `Mathf.Min` recorta el último trozo.

**Que no te interrumpan es no hacer nada.** Recibir daño no toca la corrutina. Lo que sí hace falta es cortarla al morir: `DeactivateClass` llama a `Cancel`.

**La lentitud** usa `moveSpeed.SetPercent(this, -0.66f)`. Al quitarla con `RemoveModifiers(this)` no se pierde la velocidad de otros efectos.

**Para practicar.** Haz que la esquiva cancele la bebida sin devolver la poción. Pista: `CombatEvents.OnDash` y `Cancel`, pero cuidado: `Cancel` también corta la cura de la anterior.

## 39. Un cooldown igual para todas las habilidades

**Dónde:** `SOClassActive.cooldown` y `PlayerStats.SetActiveCooldown`.

**El dato, en la clase base.** Cada activa tenía su forma de no repetirse. Ahora `cooldown` está en `SOClassActive`, las cinco lo heredan y se cambia en su asset.

**Guardar cuándo acaba.** `activeCooldowns` guarda el momento en que estará lista, no un contador. Así nadie tiene que restar tiempo en cada frame: basta con comparar con `Time.time`. El HUD calcula los segundos restando.

**El orden importa.** Primero se comprueba el cooldown, luego el objetivo y por último se gasta el focus. Si Levee no tiene a nadie cerca del cursor, no pierde ni focus ni tiempo.

**Para practicar.** Haz que matar al enemigo marcado por Levee quite 2 s de cooldown.

## 40. Morir por una semilla del ritual

> De la versión antigua de Zhex, con semillas. La idea sobre las listas sigue valiendo.

**Dónde:** `ZhexPassive.OnEnemyKilled` y `ZhexRitualZone.HasTouched`.

**Problema.** El ritual curaba al terminar, y solo por los que seguían vivos. Con enemigos débiles, las semillas los mataban antes y no curaba nada.

**Solución.** Al morir un enemigo con semillas, la pasiva pregunta si lo tocó algún ritual. Si es así, cura; si no, hay plaga, como siempre.

**Por qué no se llama a `Devour`.** `Devour` quita las semillas de la lista de daños del enemigo. Pero la muerte puede venir de una de ellas, mientras `EnemyDotController` está recorriendo esa misma lista. Quitar elementos de una lista a mitad de recorrido se salta alguno o da error. Como ya está muerto, basta con curar.

## 41. Variar sin mover la media

**Dónde:** `RunManager.RollEnemyLevel`. Desde el apartado 134 el margen es 1 y se corta en los niveles del piso.

**Simétrico.** `Random.Range(-2, 3)` da -2, -1, 0, 1 o 2: con enteros, el máximo no entra. Las cinco salen igual, así que la media sigue siendo el nivel de la sala.

**El problema del nivel 1.** No hay nivel 0 ni -1. Si se recortaran a 1, en la primera sala saldrían enemigos de nivel 3 pero ninguno más débil, y el principio sería más difícil. Por eso el margen es `Min(2, nivel - 1)`: 0 en el nivel 1, 1 en el 2 y 2 desde el 3.

**Ojo con la vida.** El nivel varía igual hacia los dos lados, pero la vida se multiplica: en nivel 5, subir 2 suma bastante más vida de la que quita bajar 2.

**Para practicar.** Haz que los niveles cercanos al de la sala salgan más. Pista: suma dos tiradas de `Random.Range(-1, 2)`.

## 42. Salas en un sitio fijo del piso

**Dónde:** `RunManager.GetPlacement` y `RoomPlacement.StartAndMiddle`.

**Una regla en vez de una lista.** El juego no guarda en qué salas hay descanso. Lo calcula: la 1, y la mitad más una. En un piso de 8 es la 5, y en uno de 15, la 8, porque `15 / 2` con enteros es 7. Si cambias `FloorSizes`, los descansos se recolocan solos.

**La prueba sí tiene la lista.** `restRooms`, en `CombatDebug`, está escrita a mano. Si usara la misma fórmula, un fallo en ella estaría en los dos sitios y saldría `BIEN`.

**Para practicar.** Añade un descanso justo antes de cada jefe. Tendrás que cambiar también la lista de la prueba.

## 43. Agrupar el menú de pruebas

**Dónde:** `testGroups` y `BuildTestGroup`, en `CombatDebugMenu`.

**Grupos dentro de una lista.** Cada `TestGroup` tiene nombre y pruebas. `SelectMany` los junta en `menuTests`, una lista seguida que usa F2. Así el orden se escribe una sola vez.

**Paneles que se encienden.** Todos los botones se crean al principio, cada apartado dentro de su panel. Cambiar de apartado es activar un panel y apagar los demás. No se crea ni se borra nada.

**El orden de los `static`.** Los campos estáticos de un archivo se rellenan de arriba abajo. `testGroups` tiene que estar antes que `menuTests`, que lo lee; al revés, sería `null`.

**Para practicar.** Añade un botón "Repetir este apartado". Pista: `ResetTests` ya lo hace con todas.

## 44. Un precio que olvida la sala

**Dónde:** `Vendor` y `ShopScreen`.

**Dos clases, dos trabajos.** `Vendor` sabe cuánto cuesta y qué da. `ShopScreen` solo dibuja y avisa del clic. Por eso la prueba automática puede comprar sin abrir ninguna pantalla.

**Volver a 100 sin escribirlo.** El precio es un campo del vendedor. Al salir de la sala se destruye, y la siguiente crea otro, que empieza en 100. El precio de las cartas (apartado 36) está en `PlayerStats` porque tiene que durar más que una sala. Decidir **dónde vive un dato** es decidir cuánto dura.

**Preguntar antes de cobrar.** `CanBuyAmmo` mira el oro y si cabe munición. Lo usan el botón, para apagarse, y `BuyAmmo`, para no cobrar. Con la regla en un solo sitio no pueden contradecirse.

**Para practicar.** Añade un botón que compre una poción por 150 de oro. Pista: en `PlayerPotions` te falta un método que sume una.

## 45. Pasar por una pantalla intermedia

**Dónde:** `GameMenu.ViewClass`, `ChooseClass` y `ClassDetails`.

**Mirar no es elegir.** Antes, pulsar una tarjeta llamaba a `ChooseClass`, que carga el personaje. Ahora llama a `ViewClass`, que solo lo guarda en `viewedClass` y abre la ficha. "Confirmar" llama a `ChooseClass` con él. "Volver" no tiene nada que deshacer.

**`() => ChooseClass(viewedClass)`.** El botón se crea una vez, al abrir el juego, cuando `viewedClass` aún es `null`. Funciona porque la función lee la variable **al pulsar**, no al crearse.

**Los textos, en los assets.** Cada habilidad tiene `abilityName` y `description`. El coste y el cooldown se leen de sus campos, así que siempre son los reales. Al principio, los números de la descripción estaban escritos a mano; el apartado 49 explica cómo se quitaron.

**Para practicar.** Añade a la ficha la energía que cuesta cada golpe. Pista: 15 dividido entre `weaponMelee.attackSpeed`.

## 46. Un sorteo por cada 1 %

**Dónde:** `EnemyCombat.GiveFocus`.

**Contar partes, no golpes.** Blade pega muchas veces y poco; Xeno, al revés. Si cada golpe diera focus, Blade ganaría mucho más. Se cuenta cuánta vida se ha perdido en total y se paga cada parte nueva, sin importar en cuántos golpes.

**`partsLost` guarda lo ya pagado.** Dos golpes del 0,5 % no dan nada el primero y pagan el segundo. No se pierde nada por el camino.

**Un bucle y no una multiplicación.** Un golpe del 4 % podría ser `4 * Random.Range(2, 11)`, pero sería un solo sorteo: o todo alto o todo bajo. El `for` sortea cada parte, y el total queda más cerca de la media, 24.

**Para practicar.** Haz que por debajo del 20 % de vida cada parte dé siempre 10. Pista: mira `boss.Phase`.

## 47. Un cooldown dentro de una pasiva

**Dónde:** `BladePassive.OnDash`.

`nextEchoTime` guarda **cuándo** podrá dejar otro eco, por jugador, porque el asset es compartido y no debe guardar datos de la partida. Es la misma idea que el apartado 39.

Fíjate en dos números que se cruzan: el eco dura 5 s y el siguiente tarda 5 s. Cuando aparece el segundo, el primero ya se ha ido, así que `maxEchos = 2` no llega a usarse.

**Para practicar.** Pon `lifetime` a 8 en el prefab del eco y calcula cuántos segundos de cada 5 habrá dos.

## 48. Disparar 1,75 veces por cada disparo

**Dónde:** `BladeEcho.AddShot` y `LateUpdate`.

**El problema.** El eco copiaba cada disparo en el momento. Para ir un 75 % más rápido tiene que hacer más disparos que Blade, pero no se puede disparar 1,75 veces.

**Una cuenta con decimales.** Cada disparo de Blade suma 1,75 a `pendingShots`, y cada disparo del eco resta 1. Lo que sobra espera al siguiente:

| Disparo de Blade | Se suman | Puede hacer | Sobra |
|---|---|---|---|
| 1 | 1,75 | 1 | 0,75 |
| 2 | 2,5 | 2 | 0,5 |
| 3 | 2,25 | 2 | 0,25 |
| 4 | 2 | 2 | 0 |

En total, 7 por cada 4: justo un 75 % más.

**Repartidos en el tiempo.** `nextShotTime` los separa la cadencia de Blade entre 1,75. Sin eso saldrían dos balas a la vez, que no parece ir más rápido.

**Los perdigones.** Cada perdigón avisa por separado. Con la Escopeta automática, un disparo son 12 avisos. `Time.frameCount` dice si llegan en el mismo frame: entonces son un solo disparo. Por eso se dispara en `LateUpdate`, cuando ya han avisado todos.

**Golpear en círculo, sin código nuevo.** `MeleeSlashEco` pide el golpe del arma y solo cambia la forma: un cono de 360 grados es un círculo. Lo permite que `MeleeHit` sea una copia (apartado 17).

**Para practicar.** Pon `fireRateBonus` a 0.5 en el prefab del eco y calcula cuántos disparos hará por cada 4. Después, compruébalo con la prueba.

## 49. Textos que no se quedan viejos

**Dónde:** `GetDetails` en cada pasiva y activa, y `ClassDetails`.

**El problema.** Un número escrito en dos sitios acaba siendo distinto en cada uno. Si subes `heal` en el asset de Xeno, un texto a mano seguiría diciendo 20.

**El texto lee el dato.** `GetDetails` escribe la frase con el propio campo:

```csharp
$"cura {heal:0.#} de vida más un {healPerArmor * 100f:0.#} % de la coraza"
```

`:0.#` muestra como mucho un decimal, y ninguno si no hace falta: 2,5 y 2.

**`abstract`.** `SOClassPassive` declara el método sin escribirlo. Una pasiva nueva sin `GetDetails` no compila, así que no se te puede olvidar.

**La versión resumida sí está a mano**, pero sin números: no puede quedarse vieja por un cambio de balance.

**Para practicar.** Añade a la ficha el daño por segundo de cada arma. Pista: en `ShowWeapons`, daño por golpe x golpes por segundo.

## 50. Cambiar teclas sin tocar los controles de fábrica

**Dónde:** `ControlBindings` y `ControlsScreen`.

**Una capa encima.** `ApplyBindingOverride` no cambia el archivo de controles: pone otra tecla por encima. Restablecer es quitar esa capa.

**La ruta y el nombre son cosas distintas.**

| | Ejemplo | Para qué |
|---|---|---|
| Ruta | `<Keyboard>/semicolon` | Guardar y aplicar |
| Nombre | Ñ | Enseñárselo al jugador |

La ruta dice qué tecla física es, como en un teclado inglés. El nombre lo da el teclado de cada uno.

**Intercambiar en vez de prohibir.** Si la tecla ya se usa, su acción se queda con la que se acaba de soltar. Nunca hay dos acciones con la misma ni una sin ninguna.

**Un número para avisar.** El HUD, el panel y las puertas enseñan teclas. Cada uno guarda la última `Version` que vio y, si ha cambiado, vuelve a escribir. Es más simple que un evento: no hay que suscribirse ni acordarse de quitarse.

**Los detalles de escuchar una tecla.**
- El clic que pulsa el botón no debe contar como respuesta: se espera al frame siguiente.
- Al asignar un clic, el aviso tarda un frame más en quitarse. Si no, ese mismo clic pulsaría el botón de debajo.
- Escape cancela, y `GameMenu` lo ignora mientras tanto. Si no, además cerraría la pantalla.

**Para practicar.** Impide que se pueda asignar la F1. Pista: `forbiddenKeys`.

## 51. Un tutorial que es una lista

**Dónde:** `TutorialScreen`.

**Cada apartado, un título y una función.** `sections` guarda parejas `(título, Func<string>)`. Los botones se crean recorriéndola, así que añadir un apartado es añadir una línea y su método.

**Por qué una función y no un texto.** Un texto se escribiría una vez, al crear el menú. La función se llama al abrir el apartado, y lee en ese momento las teclas y los valores: si cambias la poción a la F, el tutorial dice F.

**Volver a donde estabas.** El tutorial y la configuración se abren desde dos sitios. `homeScreen` recuerda la última pantalla principal, menú o pausa, y "Volver" va a ella.

**Para practicar.** Añade un apartado "Personajes" con el nombre y la descripción de cada uno. Pista: `GameMenu.Instance.Classes`.

## 52. 46 objetos con 23 clases

**Dónde:** `SOItem` y la carpeta `Items/Passives`.

**Datos en el asset, comportamiento en la clase.** Un objeto común es solo un asset de `SOItem`: nombre, rareza y una lista de estadísticas. No necesita código. Los que tienen pasiva usan una clase hija que añade su mecánica.

**Una clase por mecánica, no por objeto.** Hoja cristalizada y Alma de Phel usan las dos `ItemBleed`, con otros números y una casilla distinta. Manto de la secta y Sello de Apocalips comparten `ItemActiveBoost`. Por eso 26 pasivas caben en 23 clases, y la siguiente que haga sangrar no necesitará ninguna.

**Métodos vacíos que se pueden escribir.** `SOItem` tiene `OnKill`, `OnDash`, `Tick`... todos `virtual` y sin nada dentro. Cada pasiva escribe solo los suyos. La de Fatiga al contacto es, entera:

```csharp
public override float ExtraBrokenTime => extraSeconds;
```

**`virtual` o `abstract`.** En el apartado 49, `GetDetails` era `abstract` porque todas las pasivas lo necesitan. Aquí casi ninguna usa casi ningún método, así que son `virtual`: olvidarse de uno no es un error.

**Para practicar.** Crea un objeto común nuevo sin tocar código: Create > Items > Item, dentro de `Resources/Items`. Después mira qué prueba falla y por qué debe fallar.

## 53. Copiar el asset antes de usarlo

**Dónde:** `SOItem.CreateCopy` y `ItemLastChance`.

**El problema.** Corazón inquebrantable tiene que recordar si está gastado. Si lo guardara en el asset, seguiría gastado en la siguiente run: en el editor, los ScriptableObject conservan sus cambios.

**Dos soluciones que ya has visto.** Las habilidades de clase guardan su estado en un diccionario por jugador. Con los objetos es más simple copiarlos: `Instantiate(this)` crea otro igual, y ese es el que lleva el jugador.

**Lo que se gana.** El estado viaja con el objeto. Si lo dejas en el suelo gastado y lo vuelves a coger, sigue gastado.

**Lo que hay que cuidar.** Dos copias son objetos distintos, así que compararlas con `==` da `false`. `PlayerItems.Has` compara el nombre del asset, y por eso `CreateCopy` lo conserva: `Instantiate` le añadiría "(Clone)".

**Para practicar.** Haz que Corazón puro muestre "Gastado" o "Listo", como Corazón inquebrantable. Pista: compara `usedFloor` con el piso actual.

## 54. Uno escucha y reparte

**Dónde:** `PlayerItems`.

**El problema.** Suscribirse a un evento obliga a acordarse de quitarse. Con 26 pasivas serían 26 sitios donde olvidarlo, y cada olvido es un objeto que sigue actuando después de soltarlo.

**La solución.** Solo `PlayerItems` se suscribe. Cuando llega un evento, llama al método de cada objeto que hay en los huecos. Un objeto que sale de la lista deja de enterarse, sin hacer nada.

**Preguntar en vez de avisar.** Algunas pasivas tienen que responder. Antes de morir, `PlayerHealth` pregunta `TryPreventDeath()`. Al recibir un golpe, `EnemyCombat` pregunta `GetDamageMultiplier()`. Un evento no serviría: avisa, pero no devuelve nada.

**El bucle infinito.** El abismo hace daño cuando alguien recibe daño, y ese daño vuelve a avisar. Lo que lo evita es distinto en cada caso:

| Pasiva | Qué la frena |
|---|---|
| Munición espectral | Reacciona a golpes de arma, y su daño (`HitDirect`) no lo es |
| El abismo, enemigos | Su daño los mata, y a los muertos no les hace nada |
| El abismo, jefes | Apunta en `bossesHit` a los que ya ha golpeado |

**Para practicar.** ¿Qué pasaría si Munición espectral usara `OnDamage` en vez de `OnHit`? Sigue el recorrido con dos enemigos juntos.

## 55. Quitar un objeto sin dejar rastro

**Dónde:** `SOItem.Equip`, `Unequip`, y `PlayerItems.ChangeStats`.

**Cada mejora, con su dueño.** `StatValue` guarda quién puso cada modificador (el "origen"). Un objeto usa dos: él mismo para sus estadísticas y `bonus` para su pasiva. Con uno solo, un objeto que diera +30 % de velocidad y su pasiva otro +20 % se pisarían, porque repetir el origen sustituye.

**Cargas que caducan por separado.** Adrenalina suma dos cargas de +1,67 %. Cada `Charge` es un origen distinto, y por eso se suman y cada una acaba a su tiempo.

**Media vida sigue siendo media vida.** Si Vendas limpias diera 8 de vida al ponértelo, podrías soltarlo y cogerlo para curarte gratis. `ChangeStats` apunta qué parte de la vida tenías y te deja la misma parte de la nueva.

**La prueba no mira objeto por objeto.** Apunta las 14 estadísticas, pone y quita los 46, y comprueba que todo vuelve a su sitio. Un objeto nuevo queda probado sin escribir nada.

**Para practicar.** Quita `sources.Add(source)` de `AddTimedBonus` y piensa qué objeto fallaría y cuándo.

## 56. Repartir maletines sin delatarlos

**Dónde:** `RunManager.PlaceCases`, `TakeCase` y `OpenDoors`.

**Primero cuántos, después dónde.** Si cada sala tirara un dado, algún piso se saldría de tu mínimo y máximo. Al llegar al piso se sortea la cantidad y luego se eligen esas salas entre las normales. El rango se cumple siempre.

**Un `HashSet` de números.** `caseRooms` guarda los números de sala. Preguntar si la 12 tiene maletín es `Contains(12)`.

**Una pista que no querías dar.** Un despacho en una puerta significa que esa sala tenía maletín. El jugador aprendería que las otras puertas también lo tienen, y sabría que le esperan 5 oleadas. Por eso, si eliges otra, `TakeCase` lo pasa a una sala posterior.

**El texto también delataba.** "Oleada 1/5" lo contaría en el primer segundo. Ahora pone solo el número de la actual.

**Reutilizar una sala entera.** La supervivencia con maletín no copia números: ejecuta la sala mejorada con `upgraded.Run(room)`. Si cambias la mejorada, cambian las dos.

**Para practicar.** Sube `officeChance` a 1 y juega un piso. ¿Cuántos despachos ves? Compáralo con la tabla de maletines de ese piso.

## 57. Un panel que siempre cabe

**Dónde:** `ItemPanel.ShowAt` e `ItemsHUD.UpdateHover`.

**Elegir el lado.** El panel sale a la derecha del ratón. Si no cabe, a la izquierda. Hacia arriba, sube hasta donde llega la ventana. `Mathf.Max(ScreenGap, ...)` impide además que se salga por abajo o por la izquierda.

**Píxeles y unidades de interfaz.** El ratón viene en píxeles de la ventana, y la interfaz se dibuja como si fuera de 1920 x 1080. Dividir por `canvas.scaleFactor` pasa de unos a otras. Sin eso, el panel solo estaría bien en una pantalla de ese tamaño.

**Esperar 1 segundo sin contador.** Se guarda qué objeto hay debajo y desde cuándo. Si cambia, el tiempo empieza otra vez. Si atacas, "no hay nada debajo", y así una sola regla cubre las dos cosas. En el suelo la espera es 0, así que sale al momento con el mismo código.

**El reloj de los efectos.** Es una `Image` de tipo `Filled` y `Radial360`: `fillAmount` dice qué parte del círculo se dibuja. Unity hace el resto.

**Para practicar.** Haz que en los huecos se vea crecer el tiempo de espera en el borde. Pista: `Filled` otra vez.

## 58. Aturdir reutilizando la parálisis

**Dónde:** `EnemyCombat.ReceiveHit`, `SetParryAffected` y `Paralyze`; `EnemySquishyAI` y `EnemyAbominationAI`.

**No hizo falta un sistema nuevo.** El ritual de Zhex ya paralizaba con `Paralyze(segundos)`: apaga los scripts que cumplen `IEnemyBehaviour`, corta sus corrutinas y los vuelve a encender al terminar. Como el ataque es una corrutina, cortarla ya es interrumpirlo. La rotura y el parry solo llaman a ese método con 2 s y con 1 s. Además, `Paralyze` ya ignoraba a los jefes.

**Dos aturdimientos a la vez.** Se guarda la hora a la que termina, no los segundos que quedan, y `Mathf.Max` se queda con la más lejana. Un parry (1 s) no acorta una rotura (2 s) en marcha.

**Lo que se rompía al hacerlo.** Squishy esperaba 2 s tras embestir con una corrutina que, al acabar, ponía `attacking` a `false`. Con el parry, esa corrutina se cortaba: el enemigo despertaba al cabo de 1 s y embestía de nuevo. ¡Hacerle parry lo volvía más rápido! Ahora guarda `nextAttackTime = Time.time + attackCooldown`. Una hora guardada sigue siendo válida aunque el script se apague.

**El orden importa.** En el golpe en área de Abomination, `nextAttackTime` se pone antes de llamar a `TakeDamage`, porque el parry ocurre dentro de esa llamada y corta la corrutina: lo que se escribiera después de su siguiente `yield` ya no llegaría a ejecutarse.

**Para practicar.** Haz que un Abomination aguante mejor y su rotura lo aturda solo 1 s. Pista: `breakStunTime` es un campo público, y cada enemigo tiene su prefab.

## 59. Un borde que vale para cualquier pantalla

**Dónde:** `UIBuilder.SetEdges` y `CreateEdgeSprite`; `PlayerHUD.UpdateLowHealth`.

**Una imagen en 9 trozos.** Estirar un dibujo del borde a toda la pantalla lo deformaría: más ancho a los lados que arriba. Con `Image.Type.Sliced`, Unity lo corta en 9 trozos: las esquinas no se estiran, los lados solo a lo largo, y el centro, que es transparente, rellena el resto. Así el borde mide lo mismo en los cuatro lados.

**Dibujarlo por código.** La opacidad de cada píxel depende de su distancia al centro transparente: 0 dentro y 1 en el borde de la imagen. `Clamp` da el punto de la zona transparente más cercano, y la distancia hasta él sirve igual para lados y esquinas.

**Dos veces al cuadrado.** La opacidad total es la vida perdida al cuadrado. Con la mitad de la vida queda en un cuarto, un aviso suave; con un 10 %, en un 81 %. Si fuera proporcional, molestaría durante casi toda la partida.

**Detrás de todo.** En una interfaz de Unity, lo primero que se crea se dibuja debajo. Por eso el borde se crea antes que las barras.

**Para practicar.** Haz que por debajo del 20 % de vida el borde lata. Pista: multiplica la opacidad por algo con `Mathf.PingPong(Time.time, 1f)`.

## 60. Un comprobador que se equivoca

**Dónde:** `CombatDebug.CheckStrike`.

**Qué pasó.** El Bruiser empezó un golpe, el jugador murió y el golpe terminó. El juego hizo lo correcto: no dañar a un muerto. Pero el comprobador solo miraba la distancia y el ángulo, veía al jugador dentro y escribió `MAL`.

**La regla.** Un comprobador repite por su cuenta una regla del juego. Si la regla tiene una excepción (el jugador está muerto), el comprobador también la necesita. Ante un `MAL`, la primera pregunta es cuál de los dos se equivoca.

**El número, escrito aparte.** La prueba de niveles tiene su propio 0,07 en vez de leer `enemyDamagePerLevel`. Si leyera el del juego, un 0,7 puesto por error estaría mal en los dos lados y daría `BIEN`. A cambio, si cambias el valor a propósito, hay que cambiarlo también en la prueba.

**Para practicar.** Pon `enemyDamagePerLevel` en 0,08 y pasa la prueba de niveles. ¿Qué dice el `MAL`? Después, déjalo como estaba.

## 61. Cargas que se pierden de una en una

**Dónde:** `LeveePassive.OnHit`, `Tick` y `Empty`.

**Una sola hora.** No hace falta guardar cuándo caduca cada carga. Basta con cuántas hay (`stacks`) y la hora de la próxima pérdida (`nextLossTime`):

- Ganar una carga pone esa hora a 10 s.
- Perder una la pone a 5 s.

Así, cada crítico aplaza la pérdida de todas, y al dejar de acertar bajan poco a poco.

**Dos formas de llegar a 0.** Perder las cargas una a una solo resta. Vaciar la barra roja pasa por `Empty`, y solo ahí empieza la espera de 12 s. Separarlas hace que la regla "sin conseguir cargas no hay espera" no necesite ningún `if`.

**Velocidad que da crítico.** `ApplyCritChance` se ejecuta en cada frame, porque la velocidad también cambia por objetos o al beber. `Mathf.Max(0, ...)` evita que ir más lento reste crítico.

**Para practicar.** Haz que las pérdidas se aceleren: 5 s, 4 s, 3 s... Pista: `lossInterval` tendría que depender de cuántas van.

## 62. Cambiar un solo impacto del disparo

**Dónde:** `Shot.firstImpact`, `Projectile.HitEnemy` y `LeveePassive.Finish`.

**La bala no conoce a Levee.** `Shot` tiene un hueco, `firstImpact`: "si alguien pone aquí una función, el primer impacto la ejecuta en vez del golpe normal". Levee pone la suya en `OnPlayerShot`. Otra clase podría usar el mismo hueco sin tocar `Projectile`.

**Se vacía antes de llamarla.** Los perdigones comparten el `Shot`. Al ponerlo a `null` antes de ejecutar la función, solo el primero la usa.

**Saber si ha sido crítico.** `PlayerAttack.Hit` no devuelve nada, pero avisa por `OnPlayerHit` con el resultado, y lo hace **durante** la llamada. Por eso `Finish` marca `finishing = true` justo antes, `OnHit` guarda el golpe, y al volver ya se sabe el daño real.

**Repartir daño sin bucles infinitos.** El marcado reparte el 10 % de lo que recibe. Ese 10 % también es daño y vuelve a avisar, pero lo recibe otro enemigo, y la condición `ctx.target != target` corta la cadena.

**Para practicar.** Haz que el disparo definitivo atraviese enemigos. Pista: `Shot.pierces`.

## 63. Una habilidad con dos finales y dos cooldowns

**Dónde:** `XenoActive`.

**La misma tecla, dos cosas.** `Activar` mira si la habilidad ya está en marcha: si lo está, la termina; si no, gasta focus y empieza. `running` es un `HashSet`: una lista donde solo importa si alguien está o no.

**Un cooldown reutilizado.** El primero, de 5 s, no impide repetirla: impide **terminarla**. Como el código ya comprobaba `IsActiveReady` antes de nada, no hizo falta otro reloj. Al acabar se pone el de verdad, de 20 s.

**Un final para todos.** El bucle `while` se rompe por dos motivos: quedar al 25 % de vida o dejar de estar en `running`. Lo que hay debajo se ejecuta en los dos casos, así que el daño extra no se puede quedar puesto.

**Perder vida no es recibir daño.** Si usara `TakeDamage`, daría invulnerabilidad, y un parry pararía el desgaste. Por eso resta de `currentHp` directamente.

**Para practicar.** Haz que terminarla a mano devuelva 5 s de cooldown por cada 10 % de vida que te quede por encima del 25 %.

## 64. Una barra para todas las pasivas

**Dónde:** `ClassMeter`, `SOClassPassive.GetMeter`, `PassiveMeter`.

**Quién sabe qué.** La pasiva sabe cuántas cargas hay, pero no de píxeles. `PassiveMeter` sabe dibujar, pero no qué es la coraza. Entre los dos viaja `ClassMeter`, unos pocos datos: nombre, valor, máximo y color.

**`virtual`, no `abstract`.** `GetMeter` ya devuelve `null` en la clase base. Al principio, Caela y Zhex no escribían nada y no tenían barra. Para dársela bastó con un `override` en cada una.

**`struct` en vez de `class`.** Se crea uno en cada frame. Un `struct` no deja basura en memoria que Unity tenga que limpiar después. `ClassMeter?`, con interrogación, permite además que valga "nada".

**Negro sobre oscuro.** La barra de Blade no se vería sobre el fondo de la partida. El hueco de la barra es gris claro, y su texto, blanco.

**Para practicar.** Haz que la barra de Caela cambie de color cuando ya puede usar su activa.

## 65. Dos pruebas que fallaban solas

**Dónde:** `TestItemStatus` y `TestMark`.

**Un collider que llega tarde.** La prueba creaba enemigos a 7 m, los movía a 3 m y los hacía explotar en el mismo frame. Mover `transform.position` cambia el dibujo al momento, pero la física no se entera hasta su siguiente paso. La explosión buscaba a los enemigos donde ya no estaban y no daba a nadie. `yield return new WaitForFixedUpdate()` espera ese paso. En partida no pasa: nadie muere en el mismo frame en que aparece.

**Un atajo imposible.** La otra prueba bajaba la vida de 100000 a 1 a mano. El juego vio que faltaba casi toda la vida y dio el focus de los cuatro cuartos; el comprobador, que solo mira el último golpe, esperaba el de ninguno. Los dos tenían razón: ese salto no existe en una partida.

**Para practicar.** Quita el `WaitForFixedUpdate` y mira qué dice el `MAL`.

## 66. Enemigos que no se pisan

> Desde el 27-12-2026 pueden atravesarse: el apartado 95 explica qué cambia.

**Dónde:** `EnemySeparation`, `EnemyCombat.IsActing`.

**El problema.** Todos caminan en línea recta hacia ti, así que acaban en el mismo punto. No chocan entre ellos porque sus colliders son triggers: avisan, pero no empujan.

**La idea.** Cuando ya se han movido todos, se mira cada pareja. Si la distancia entre centros es menor que la suma de sus radios, se pisan, y lo que falta es justo lo que hay que apartarlos.

**Quién cede.** Siempre el más lejano a ti, y en dirección contraria al otro. Con eso salen dos cosas gratis: nadie es empujado hacia ti, y los de detrás resbalan hacia los lados hasta rodearte. No hay ninguna línea de código que diga "rodea al jugador".

**Por qué en `LateUpdate`.** Unity ejecuta todos los `Update`, después todos los `LateUpdate` y después dibuja. Las IA mueven en `Update`; la corrección llega antes de dibujar. En `Update` se vería temblar: pisado, separado, pisado...

**Recorrer parejas sin repetir.** El segundo bucle empieza en `i + 1`. Así se mira A con B, pero no B con A, ni A consigo mismo.

**Para practicar.** Pon `gap` a 1 en el Inspector con la partida en marcha (objeto RunManager) y mira cómo cambia un grupo de Bruisers.

## 67. Un destello para todos los ataques

**Dónde:** `AttackFlash`, `EnemySquishyAI`, `EnemyAbominationAI`, `EnemyShooterAI`.

**De método a componente.** La estrella estaba dentro de `EnemyMeleeAttack`. Para usarla en tres enemigos más se podía copiar o sacarla a su propio script. Ahora cada IA solo dice `flash.Play(0.4f)` y no sabe nada de dibujar.

**El disparo no se retrasa.** Si el Shooter esperase 3 s, avisara 0,4 y disparase, tiraría cada 3,4 s. Por eso empieza a apuntar en `nextShootTime - warningTime`: el aviso ocupa el final de la espera.

**Comprobar dos veces.** Entre el aviso y el disparo pasan cosas. `CanAttack` se mira al empezar a apuntar y otra vez al disparar.

**Aturdidos.** Al aturdirlo se apaga su script, y Unity llama a `OnDisable`. Ahí se hace `flash.Stop()`. Sin eso, la estrella avisaría de un ataque que ya no llega.

**Para practicar.** Pon destello a la invocación del Necromancer. Es el único ataque que no lo tiene.

## 68. El herrero

**Dónde:** `Blacksmith`, `SmithScreen`, `SOProgression.GetEvolutionsAllowed`, `WeaponPassive.Details`.

**No se guarda nada.** Se podría tener un contador de evoluciones, pero habría que ponerlo a cero en cada run y no olvidarlo nunca. En su lugar se calcula: cuántas permiten tu piso y tu nivel, y cuántas armas de las que llevas tienen `isEvolution`. Si la primera cuenta es mayor, hay herrero.

**Dos arrays en paralelo.** `evolutionFloors` es {3, 6} y `evolutionLevels`, {10, 20}. La posición 0 de los dos habla de la primera evolución. Una tercera sería un número más en cada uno, sin tocar código.

**Textos que no mienten.** Cada pasiva escribe `Details` con sus propios campos. Si cambias la Katana de 270 a 300 en el prefab, la carta dice 300. Es `abstract`: una evolución nueva sin texto no compila.

**Leer de un prefab.** La carta enseña armas que no llevas, así que no existe su pasiva en la escena. `evolutionPassivePrefab.GetComponent<WeaponPassive>()` lee la del prefab. Tiene un límite: ahí `owner` es `null`, porque nadie la ha equipado.

**Para practicar.** Haz que evolucionar cueste 200 de oro. Pista: `PlayerStats.SpendGold` devuelve `false` si no llega.

## 69. Sumar cada vez más: el daño por nivel

**Dónde:** `SOProgression.GetPlayerDamageMultiplier`, `PlayerStats.ApplyLevel`.

**Dos cosas que crecen.** Una es tu daño. La otra es cuánto daño te da cada nivel, y es la que ahora sube: un 7 % de la base al llegar al nivel 2 y un 17,5 % (x2,5) desde el 25.

**`Mathf.Lerp` reparte el camino.** `Lerp(1, 2.5, t)` da 1 con t = 0, 2,5 con t = 1 y el punto medio con t = 0,5. Aquí t es `(i - 2) / 23`: vale 0 en el nivel 2 y 1 en el 25. Más allá, `Lerp` no se pasa: con t = 1,2 sigue dando 2,5. Por eso no hace falta ningún `if` para "del 25 en adelante".

**Por qué hay un bucle.** Con el 7 % fijo bastaba multiplicar: 9 niveles, 9 veces 7 %. Ahora cada nivel suma una cantidad distinta y hay que sumarlas una a una. Son 29 vueltas como mucho y solo al subir de nivel, así que no cuesta nada.

**Un detalle fácil de confundir.** "x2,5" es lo que suma el nivel, no tu daño. A nivel 25 tu daño es x3,94: la base más 24 sumas, cada una mayor que la anterior.

**Siempre desde la base.** `ApplyLevel` no hace "daño actual + algo". Recalcula todo desde la clase, así que llamarlo dos veces da lo mismo. Las pistas y los objetos van aparte, en `StatValue`, y se aplican encima.

**Para practicar.** Pon `damageStepGrowth` a 1 en el asset Progression y pasa la prueba "subir de nivel". Dará `MAL`, y las cifras del mensaje serán las del 7 % fijo.

## 70. Quitar probabilidad a unos es dársela a otros

**Dónde:** `SOProgression.GetItemChance` y `RollRarity`.

**Siempre suman 100.** Si en el piso 1 no hay legendarios ni reliquias, ese hueco tiene que ir a algún sitio. Se reparte entre las otras tres **en proporción**: cada una se multiplica por lo mismo, así que la que era más probable lo sigue siendo.

**El error que no se vería.** Antes, `RollRarity` devolvía "reliquia" si ninguna otra salía. Con 100 repartido en decimales, la suma puede quedar en 99,99999, y una vez entre millones saldría una reliquia en el piso 1. Ahora devuelve la última rareza que sí podía salir.

**Para practicar.** Haz que los comunes dejen de salir en el piso 8. Pista: `firstItemFloors` dice desde cuándo salen; faltaría un hasta cuándo.

## 71. Adelantar el reloj de la supervivencia

**Dónde:** `SORoomSurvival.Run`, `RoomCombat.IsSpawning`.

**Saltar, no acelerar.** El contador es una variable, `elapsed`. Con la sala vacía se le da directamente el valor del siguiente grupo. El tiempo que queda baja lo mismo, porque se calcula de `elapsed`.

**"Sin enemigos" no es "sala vacía".** Durante los 1,3 s en que las marcas están en el suelo no hay nadie vivo. Sin `IsSpawning`, el reloj saltaría otra vez, y otra, y saldrían todos los grupos a la vez.

**`continue`.** Vuelve al principio del bucle sin esperar al siguiente frame. Con el reloj ya adelantado, el grupo sale en ese mismo momento.

**Para practicar.** Da 10 de oro por cada grupo eliminado antes de tiempo. Pista: ese `if` es justo ese momento.

## 72. Arreglos cortos

**Puertas repetidas** (`RunManager.OpenDoors`). Ya se quitaba de la lista la sala elegida, pero hay cinco salas distintas que se llaman "Combate". Ahora se quitan todas las que tienen el mismo nombre, con `RemoveAll`.

**Botín en la pared** (`RoomCombat.ClampInside`). `Mathf.Clamp` deja un número entre un mínimo y un máximo. Aplicado a la x y a la y, mete el punto en la sala. La munición de los enemigos sale ahora hacia el centro: hacia la pared, al recortarla caería encima del oro.

**Focus con muchos enemigos** (`EnemyCombat.GetFocusDivider`). El que acaba de morir ya no está en `Alive`, y hay que sumarlo a mano. Si no, el último de la sala contaría como cero enemigos.

**El `MAL` del Bruiser a 0,00** (`CheckEnemyGap`). El comprobador no miraba a los aturdidos, tampoco para apuntar dónde estaban. Al despertar comparaba con una posición antigua y creía que se había movido él, cuando te habías acercado tú.

## 73. Una pista de tienda con la pantalla de siempre

**Dónde:** `Vendor.BuyClue`, `GameMenu.OpenBoughtClue`, `ShopScreen`.

**Reutilizar la pantalla.** Las cartas, el botón de cambiarlas y el efecto ya existían. Solo cambian dos cosas: de dónde viene la elección y adónde se vuelve. Las decide una variable, `clueVendor`: `null` si vienes de subir de nivel, y el vendedor si la has comprado.

**Por qué no usar la cola.** `PendingClues` guarda los niveles subidos. Meter ahí la comprada parecía lo más corto, pero el título diría "Nivel 8" sin haber subido, y si algo te sacara de la tienda, quedaría pendiente para la siguiente sala.

**Cobrar y abrir, juntos.** `BuyClue` hace las dos cosas. Si cobrase el vendedor y abriese la tienda, alguien podría llamar solo a la mitad y perderías el oro.

**Sumar o multiplicar.** La munición hace `AmmoPrice *= 2` y la pista, `CluePrice += 50`. Cinco compras de munición cuestan 3100; cinco pistas, 1250.

**Nadie reinicia el precio.** Cada sala crea un `Vendor` nuevo y sus campos empiezan en el valor inicial. No hay código para "volver a 150".

**El doble clic.** Al elegir la carta del centro aparece la tienda con un botón debajo del ratón. Un segundo clic rápido compraría otra pista sin querer. Por eso la tienda ignora las compras durante 0,3 s, medidos con `unscaledTime`, porque con el juego en pausa el tiempo normal no avanza.

**Para practicar.** Haz que el vendedor solo venda 3 pistas por sala. Pista: con el precio basta para saber cuántas has comprado, pero un contador se lee mejor.

## 74. Quitar una mecánica: la coraza ya no baja

**Dónde:** `XenoPassive`, `Class_Xeno.asset`.

**Borrar, no apagar.** Se podía poner `decayPerSecond` a 0 y la coraza dejaría de bajar. Pero quedarían dos campos en el Inspector, una fecha guardada y una cuenta por frame que no sirven para nada. Si algún día vuelve, está en git.

**Por qué `Tick` sigue ahí.** Parece que solo servía para bajar la barra, pero también llama a `ApplyDamage`, que recorta la coraza al 75 % de la vida máxima. Si dejas un objeto que da vida, el máximo baja y hay que recortarla en ese momento.

**Quién la gasta.** Solo `XenoActive`, con `Consume`. También vuelve a 0 al empezar otra run, porque `Activate` crea un `State` nuevo. Entre salas se conserva.

**El daño base no está en el código.** Pasar de 5 a 10 es cambiar dos números en el asset de la clase. Los niveles y las pistas salen de esa base, así que también se doblan. Lo que suma la coraza es una cantidad fija y no cambia.

**La vida que quita la activa da coraza.** Esa pérdida no pasa por `TakeDamage`, así que no lanza `OnPlayerDamaged` y la pasiva no se enteraba. Lanzar el evento lo habría arreglado, pero también lo oyen los objetos, que reaccionarían a un golpe en cada frame. Por eso `XenoActive` llama directamente a `GainArmor`. El bloqueo se queda en `OnDamaged`: afecta a los golpes y no a esto.

**Una prueba que puede fallar.** Espera 17 s y no 5, porque la versión antigua empezaba a bajar a los 15. Con 5 s habría salido `BIEN` también con el código viejo.

**Para practicar.** Haz que la coraza se pierda a la mitad al cambiar de sala. Pista: busca en `CombatEvents` si algún evento avisa de una sala nueva.

## 75. Un número suelto que ahora es un campo

**Dónde:** `PlayerMovement`, `Player.prefab`, `CombatDebug.TestDefense`.

**De `0.4f` a `dashInvulnerability`.** El tiempo que protege el dash estaba escrito dentro de `DashRoutine`, y otra vez a mano en el tutorial. Al cambiar uno, el otro mentiría. Ahora es un campo: se ajusta en el Inspector y el tutorial lo lee.

**Cambiar el código no basta.** `dashCooldown` está guardado en `Player.prefab`, y ese valor gana. Los del parry no estaban guardados, así que usan el del código. Por eso el dash se ha cambiado en dos sitios y el parry, en uno.

**El cooldown empieza al acabar.** El dash dura 0,2 s y después espera 1,5: entre un dash y el siguiente pasan 1,7 s. La protección, en cambio, cuenta desde que empieza: 0,5 s son los 0,2 de movimiento y 0,3 más.

**La prueba no lee los campos.** Compara con 1,5, 0,5 y 0,3 escritos a mano. Si leyera el campo, un cambio por error saldría `BIEN`.

**Para practicar.** Haz lo mismo con los 20 de energía del dash, que siguen escritos a mano en `TryDash` y en el tutorial. El parry ya lo tiene: `parryStaminaCost`.

## 76. Una herida guarda daño, no tiempo

**Dónde:** `WoundDot`, `BaseDotInstance` y `EnemyDotController`.

**Dos daños con el tiempo muy distintos.** Un sangrado sabe cuánto hace por segundo y cuántos segundos le quedan. La herida solo sabe **cuánto daño queda**: cada segundo hace un cuarto y lo resta. Meter las dos cosas en `StatusDot` lo llenaría de `if`, así que cada una tiene su clase. Lo común está en `BaseDotInstance`: `Tick`, `IsPaused` e `IsFinished`. El controlador recorre la lista sin saber cuál es cuál.

**Por qué nunca crece sin fin.** Si haces un cuarto de lo que queda, cuanto mayor es la herida, más deprisa se vacía. Disparando con el rifle entran unos 18 por segundo, y se estabiliza cuando un cuarto de la herida son esos 18.

**Por qué nunca llegaría a cero.** El 75 % de algo siempre es algo: 4, 3, 2,25... Por eso, si un segundo fuera a hacer menos de `minTick`, sale todo de una vez.

**Pausar es una hora, no un interruptor.** `activeUntil` guarda hasta cuándo está activa, y cada disparo la retrasa `pauseTime` segundos. No hace falta ningún código que "pause": cuando pasa la hora, `IsPaused` ya da `true`. El Ritual usa lo mismo: mientras el enemigo está dentro, la retrasa un poco en cada frame.

**Restar antes de golpear.** `Tick` quita el daño de `Amount` y después golpea. Si ese golpe lo mata, la plaga lee `Amount` y pasa solo lo que quedaba. Al revés, pasaría un daño que ya se ha hecho.

**No multiplicar dos veces.** La herida guarda el daño **final** del disparo, con su crítico. `HitExact` marca `isExact`, y `ReceiveHit` se salta los aumentos de los objetos y los del enemigo.

**Para practicar.** Haz que cada segundo salga un tercio en vez de un cuarto. ¿En qué valor se estabiliza ahora con el rifle?

## 77. Un aviso con todos los golpeados

**Dónde:** `CombatEvents.OnMeleeHit`, `MeleeArea.Hit` y `ZhexPassive`.

**Problema.** `OnMeleeHit` avisaba una vez por enemigo. Para contagiar hay que saber quién tiene la herida mayor **de todos los golpeados**, y con el primer aviso aún no se conocen los demás.

**Solución.** `MeleeArea` los apunta en `hitNow` y avisa una sola vez, con la lista. Solo lo escuchaba Zhex, así que se cambió el evento en vez de crear otro parecido.

**`IReadOnlyList`.** Quien escucha puede recorrer la lista, pero no añadir ni quitar. Es la lista de verdad de `MeleeArea`, no una copia.

**El límite del contagio.** Se suma `Mathf.Min(20 % de la mayor, lo que le falta para igualarla)`. Sin lo segundo, tres enemigos se contagiarían entre ellos en cada golpe y sus heridas crecerían para siempre.

**Mordisco o contagio.** `Bite` devuelve si ha devorado algo. Si golpeas con la barra llena a enemigos sin herida, da `false` y la barra sigue llena.

**Para practicar.** Haz que el Mordisco dé 5 de Hambre por cada enemigo devorado. Cuidado con el orden: la barra se pone a 0 después.

## 78. Dos ralentizaciones a la vez

**Dónde:** `EnemyStats.SetSlow`, `EnemyBolts` y `ZhexRitualZone`.

**Problema.** La Destrozadora escribía directamente `speedMultiplier = 0.7`. Si el Ritual hacía lo mismo con 0,6, ganaba el último, y al acabar uno devolvía la velocidad a 1 aunque el otro siguiera.

**Solución.** La misma idea que `StatValue` en el jugador: cada origen guarda lo suyo en un diccionario y el total se calcula con todos. Quitar uno no toca los demás. Ahora `SpeedMultiplier` solo se puede leer desde fuera (`private set`), así que nadie puede volver a escribirlo a mano.

**Quién ha salido de la zona.** `ZhexRitualZone` guarda quién estaba dentro en el frame anterior (`inside`) y lo compara con quién está ahora. El que falta, ha salido: se le quita. `touched` es otra lista, y nunca se vacía: por eso volver a entrar no hiere otra vez.

**`OnDisable` limpia siempre.** Da igual si la zona acaba, cambias de sala o mueres: al destruirla, los de dentro recuperan su velocidad.

**Para practicar.** Es la mejora de pista de Joel: que la ralentización dure 3 s al salir. Pista: guarda en un diccionario la hora a la que quitarla.

## 79. Gastar las cargas sin perder su efecto

**Dónde:** `CaelaPassive.StartRetaliation`, `EndRetaliation` y `SetCharges`.

**Problema.** La activa gasta todo el Ímpetu, y la barra debe quedar a 0. Pero el contraataque tiene que llevar todavía el daño y el multiplicador de esas cargas.

**Solución.** Dos números: `charges`, lo que se ve, y `held`, las cargas gastadas que aún hacen efecto. El bonus sale del mayor de los dos. `held` sirve además para saber si está en Represalia: mientras no sea 0, los parries no dan cargas.

**Quién hace qué.** La activa no toca los modificadores de daño: le pide a la pasiva que empiece y que termine. Si los pusieran las dos, habría que recordar quitarlos en dos sitios.

**El orden del contraataque.** Primero golpea, después explota y al final llama a `EndRetaliation`. Si terminara antes, los dos golpes saldrían sin el bonus.

**No dejar marca.** Un parry marca al enemigo para que el siguiente golpe haga más daño. `PlayerAttack.Hit` gasta esa marca al golpear, así que el contraataque lleva el multiplicador y a la vez la quita. No hizo falta código para eso.

**Para practicar.** Haz que con 4 cargas la explosión llegue a 4 unidades. Pista: al activarla, todavía puedes preguntar `GetCharges`.

## 80. Acortar una espera que ya ha empezado

**Dónde:** `PlayerMovement.ParryRoutine` y `ShortenParryCooldown`.

**Problema.** `WaitForSeconds(1.5f)` no se puede cambiar una vez empezado. Pero no se sabe si el parry ha tenido éxito hasta que llega el ataque, y puede llegar con la espera en marcha: bloquea 0,3 s y la postura dura 0,15.

**Solución.** Un bucle que en cada frame pregunta si ya ha pasado `currentParryCooldown`. Si el valor baja a mitad, la espera termina antes. Usa `Mathf.Min`, así que nunca la alarga.

**Un evento que dice quién.** `OnParrySuccess` solo llevaba al jugador. Represalia necesita saber a quién devolver el golpe, y `PlayerHealth` ya lo tenía en la mano: bastó con pasarlo.

**Un parry, una carga.** `canGain` se enciende al pulsar (`OnParry`) y se apaga con el primer éxito. Es el mismo truco que `used` en el Espejo agrietado.

**Para practicar.** Haz que bloquear 3 ataques en un mismo parry dé 2 cargas. ¿Te sigue valiendo un `bool`?

## 81. Una mejora sin tocar el ScriptableObject

**Dónde:** `PlayerStats.ApplyKeyClue`, `PassiveUpgrades`, `ActiveUpgrades` y las 10 habilidades.

**Problema.** La mejora 2 de Levee cambia 250 por 350. Lo primero que se ocurre es escribir `finisherPercent = 350` al elegirla. Pero ese campo es del asset, que comparten todas las runs: en el editor, el 350 se quedaría guardado para siempre.

**Solución.** La habilidad tiene los dos números, y el jugador, cuántas mejoras lleva. Se decide justo al usarlo:

```csharp
float percent = stats.PassiveUpgrades >= 2 ? upgradedFinisherPercent : finisherPercent;
```

Al empezar otra run, `LoadClass` pone el contador a 0 y todo vuelve a ser como antes. No hay nada que deshacer.

**Por qué basta con un número.** Las mejoras van en orden: tener la 3 implica tener la 1 y la 2. Con mejoras sueltas harían falta 4 `bool` o una lista.

**La excepción.** El focus máximo de Blade es una estadística, y nadie la "usa" en un momento concreto. Para eso está `OnUpgraded`, que se llama una vez al elegir y pone un modificador con `SetFlat`.

**Un coste que cambia.** El HUD leía `focusCost` directamente, y habría seguido pidiendo 200 a Caela. Ahora todos preguntan `GetFocusCost(stats)`. Es `virtual`: por defecto devuelve `focusCost`, y solo Xeno, Caela y Zhex lo cambian.

**Para practicar.** Cambia la mejora 1 de Zhex del 30 al 35 % en el Inspector y mira el panel: el texto cambia solo. ¿Por qué? Busca `GetUpgrades`.

## 82. Un panel entre la sala y la puerta

**Dónde:** `RunManager.OnRoomCleared`, `ChooseKeyClue`, `GameMenu.OpenKeyClue` y `KeyClueScreen`.

**Una cadena de funciones.** Al completar la sala pasan tres cosas, y cada una espera a la anterior: pistas de nivel, pista clave y puertas. Cada pantalla recibe como parámetro lo que debe pasar después:

```csharp
GameMenu.Instance.OpenClues(stats, ChooseKeyClue);
GameMenu.Instance.OpenKeyClue(stats, OpenDoors);
```

`GameMenu` no sabe qué es una puerta, ni `RunManager` cómo se dibuja un panel. Es la misma idea que el `onClick` de un botón.

**Cuándo toca.** Los pisos impares ya acababan en una sala marcada como `EndOfOddFloor`. `HasKeyClue` solo pregunta eso, así que no hay ninguna lista de salas nueva. `keyClueFloor` recuerda el último piso que ya la ha dado.

**Solo la siguiente.** `KeyClueScreen.Fill` compara el índice de cada fila con las que tienes: menor, conseguida; igual, disponible; mayor, bloqueada. Tres casos con un solo número.

**Para practicar.** Haz que el panel salga también en los pisos pares. Es una línea. Pista: ¿qué placement tienen?

## 83. Repartir daño sin entrar en bucle

**Dónde:** `LeveeActive.OnDamageDealt`.

**Problema.** Un marcado recibe daño y los demás reciben una parte. Con uno solo no había peligro. Con dos, A daña a B, B está marcado y daña a A, A daña a B... El juego se congelaría.

**Solución.** Un `bool`, `sharing`, encendido mientras se reparte. Lo que llega con él encendido es un reparto, no un golpe, y no se vuelve a repartir. Funciona porque todo ocurre en la misma llamada: al salir del `foreach` ya ha terminado, y se apaga.

**Los tres más cercanos.** `OrderBy(GetDistance).Take(count)` ordena por distancia y se queda con los primeros. Sustituye al bucle que buscaba el mínimo, que solo servía para uno. `GetDistance` es una función local: vive dentro del método y puede usar `cursor` sin recibirlo.

**Guardar un valor antes de que cambie.** La mejora 4 suma tu probabilidad de crítico al daño crítico. Pero disparar vacía la barra, baja tu velocidad y, con ella, el crítico. Por eso `OnShot` lo apunta en `critChance` **antes** de llamar a `Empty`.

**Para practicar.** Quita `sharing` sobre el papel, no en Unity, y sigue el recorrido con dos marcados y un 15 %. ¿Terminaría alguna vez?

## 84. ¿Quién ha matado a este enemigo?

**Dónde:** `BladePassive.OnEchoHit`, `BladeEcho`, `MeleeSlashEco` y `Projectile`.

**Problema.** `OnEnemyKilled` dice qué jugador ha matado, no si ha sido su eco. Para el juego, el daño del eco es de Blade.

**Solución.** No hace falta otro evento. El daño se aplica al momento, así que cada golpe del eco puede mirar justo después si el enemigo ha muerto. Los tres ataques del eco llaman al mismo método, y él decide si hay premio.

**Por qué es `static`.** Una bala del eco puede llegar cuando el eco ya ha desaparecido. Si el método fuera de `BladeEcho`, lo llamaría un objeto destruido. Así solo necesita al jugador, que sigue ahí.

**Cada eco lleva sus números.** `CreateEcho` cambia el daño y la cadencia en la copia que acaba de crear, no en `echoPrefab`. Cambiar el prefab tendría el mismo problema que cambiar un ScriptableObject.

**Para practicar.** Haz que matar con el eco dé también 10 de focus. ¿`GainFocus` o `RestoreFocus`? Mira en qué se diferencian.

## 85. Primero gastar y después dañar

**Dónde:** `ZhexPassive.Bite` y `EnemyStats.RemoveSlowAfter`.

**Problema.** Con la mejora 4, el Mordisco deja media herida. Si mata a un enemigo, esa mitad pasa a otro por la plaga. Con un solo bucle, el siguiente de la lista ya la tendría sumada y se la devoraría en el mismo golpe. El daño dependería del orden de la lista.

**Solución.** Dos bucles. El primero gasta y apunta todas las heridas; el segundo hace el daño. Cuando alguien muere, las cantidades ya están decididas.

**Un método, dos usos.** El Mordisco del ritual es el mismo `Bite`. Por eso no toca el Hambre: lo hace quien lo llama, y el ritual no la gasta. Recibe un `IEnumerable`, lo más general que se puede recorrer: le valen la lista del golpe y el `HashSet` de la zona.

**Quitar algo más tarde.** Es el ejercicio del apartado 78. `EnemyStats` guarda la hora a la que quitar cada ralentización. No lo hace la zona porque se destruye al acabar, y el efecto debe durar 3 s más. Volver a entrar llama a `SetSlow`, que borra esa hora.

**Un límite que no quita nada.** Si la plaga llega a dos, nadie puede quedar con más de un 40 % por encima de la herida del muerto. Con uno solo no hay límite: por eso primero se buscan todos (`reached`) y después se reparte, cuando ya se sabe cuántos son. Se suma lo menor entre lo que llega y lo que falta hasta ese tope, igual que en el contagio (apartado 77). Si ya lo supera, lo que falta es negativo: `AddWound` no hace nada con cantidades de 0 o menos, así que no pierde herida. Por eso se llama aparte a `KeepActive`, para que se reactive igualmente.

**Para practicar.** Muere uno con 100 de herida y el más cercano tiene 90. ¿Con cuánta se queda? ¿Y si tuviera 10? Comprueba tus cuentas con `upgradedPlagueLimit`.

## 86. Seleccionado no es lo mismo que señalado

**Dónde:** `KeyClueScreen.Update` y `LateUpdate`, y `SOProgression.GetHealthStep`.

**Problema.** La primera pista clave salía iluminada sin tocarla. Un botón de Unity tiene un color para el ratón encima (`highlightedColor`) y otro para el seleccionado (`selectedColor`). El seleccionado es el que pulsaría Intro, y solo hay uno en toda la interfaz: lo guarda `EventSystem`. El panel seleccionaba el primero al abrirse, para poder usar el teclado, y los dos colores son iguales.

**Solución.** Al abrirse no se selecciona ninguno (`SetSelectedGameObject(null)`). Pero sin nada seleccionado, las flechas no tienen desde dónde moverse. Por eso la primera tecla de dirección selecciona una mejora, y desde ahí sigue Unity.

**Por qué en `LateUpdate`.** `EventSystem` lee las teclas en su `Update`. Si el panel seleccionara antes que él en ese mismo frame, la pulsación contaría dos veces: seleccionaría la izquierda y saltaría a la derecha. `LateUpdate` va siempre después de todos los `Update`.

**Un cambio pequeño que se multiplica.** Pasar de x1,30 a x1,40 parece un 8 % más de vida. Pero se aplica en cada nivel, uno sobre otro: a nivel 5 es un 34 % más, a nivel 11 casi el doble. Por eso la bajada por nivel (`healthStepDrop`) importa tanto como el primer multiplicador: es la que decide cómo de duro es el final. El daño base, en cambio, sube el mismo 50 % en todos los niveles, porque se multiplica una sola vez. Para endurecer solo el principio, sube el daño base o la vida base; para endurecer el final, el multiplicador por nivel.

**Para practicar.** Cambia `healthStepDrop` de 0,015 a 0,03 y calcula en qué nivel se llega al mínimo de x1,05. ¿Cuánta vida tendría entonces un Bruiser de nivel 17?

## 87. Un segundo jefe sin copiar el primero

**Dónde:** `Boss`, `WhusAI` y `NhoiAI`.

**Herencia.** `Boss` hace lo que comparten todos: umbrales, ritmo, barra y movimiento. `WhusAI` solo escribe sus ataques y los registra con `AddAttack`. Cada uno lleva dos funciones: si se puede usar y qué hace. El Acecho pide `IsUpgraded`, y por eso no sale hasta el 60 %.

**Cuándo subir algo a la clase base.** Nhoi ya calculaba a qué distancia quedan dos cuadrados con 1 de separación. Whus lo necesita para el Estallido. En vez de copiarlo, ahora está en `Boss` (`GetDistanceForGap`) y lo usan los dos. Con un solo jefe no se sabía qué era común; con dos, sí.

**Un método `virtual`.** `OnStabilityBroken` está vacío en `Boss`: a Nhoi le da igual. Whus lo cambia con `override`: el rayo se corta y el Acecho lo aturde. `EnemyCombat` lo llama sin saber qué jefe es.

**Limpiar en un solo sitio.** Un ataque puede acabar bien, por un umbral, por un aturdimiento o por la muerte. Todos pasan por `ClearAttack`, que lo vuelve visible, le devuelve el daño por contacto y quita las marcas. Si cada ataque limpiara lo suyo al final, uno interrumpido a mitad dejaría a Whus invisible para siempre.

**Para practicar.** Haz que Nhoi quede aturdido 1 s cuando se rompe su estabilidad durante la Caída. Necesitas `CurrentAttack` y `combat.Stun`.

## 88. Golpear a mucha velocidad

**Dónde:** `WhusAI.HuntDash` y `BossVolley.MoveAway`.

**Problema.** La embestida va a 50 por segundo. A 60 FPS son 0,8 por frame, menos que el jugador, y no se lo salta. Con un tirón a 10 FPS serían 5 de golpe: antes estaría delante, después detrás, y nunca encima.

**Solución.** No se comprueba dónde está, sino todo el tramo recorrido: un rectángulo desde la posición anterior hasta la nueva. Da igual a cuántos FPS vaya el juego. Se llama detección continua.

**Un golpe por embestida.** `struck` evita repetirlo. Por lo mismo se apaga el daño por contacto: si no, un parry pararía dos ataques a la vez, el tramo y el cuerpo.

**Cuchillas con estados.** Las que vuelven pasan por tres momentos: salir, frenarse y volver. `slowUntil` y `returning` dicen en cuál está cada una. La vuelta usa el mismo `Move` que las de Nhoi: basta con darle otra dirección y la distancia exacta hasta el origen, y desaparece al llegar.

**Un anillo sin collider.** `BossFireRing` mide la distancia del jugador al centro. Si se parece al radio, está en el fuego. Es más sencillo que un collider con agujero.

**Para practicar.** Cambia `bladePause` a 1,5 en el prefab de Whus y mira qué ocurre si lanza otro ataque mientras las cuchillas siguen fuera.

## 89. Munición en los jefes y esperas con reloj

**Dónde:** `RoomCombat.AddAmmoBlocks`, `Boss.PassGate`, `SORoomBoss.Run` y `WhusAI.LateUpdate`.

**Cada uno hace lo suyo.** El jefe sabe cuándo pasa un umbral, y la sala sabe cuánto tiempo llevas dentro. Ninguno sabe dónde hay sitio para una caja: eso lo decide `RoomCombat`. Los dos le piden lo mismo con `AddAmmoBlocks`, y no hay código repetido.

**Porcentaje, no balas.** La caja guarda una parte de la munición máxima (`ammoPart`) y la convierte en balas al romperse. Si guardara balas y cambiaras de arma antes de abrirla, tendrías las de la otra.

**Un parámetro opcional.** `Create(..., float ammoPart = 0f)` tiene un valor por defecto. Las cajas normales siguen llamándolo igual que antes, y el 0 significa "sortéalo al romperla".

**Contar cada minuto.** Se guarda la hora de la siguiente (`nextAmmo`) y, al llegar, se le suman 60. Si se pusiera `Time.time + 60`, el retraso de cada frame se iría acumulando.

**Contar desde que muere el último.** Los Necromancers de Whus son distintos: la espera no empieza al usar el ataque, sino al quedarse sin ellos. `waitingForDeaths` recuerda que hay una llamada abierta. Cuando ya no queda ninguno, se apaga y se apunta la hora. Sin esa variable, la espera se reiniciaría en cada frame y no acabaría nunca.

**Acelerar poco a poco.** El giro del rayo es `Mathf.Lerp(10, 90, tiempo / 5)`: a mitad del ataque va a 50. En total gira como mucho 250 grados, los mismos que a 50 fijos, pero el principio te deja tiempo para coger ventaja.

**Para practicar.** Haz que las cajas de los umbrales sean 3 en vez de 2. ¿Cambia la munición total? Mira qué hace `totalPart / count`.

## 90. Morir con el dueño

**Dónde:** `EnemyHealth.AddSummon` y `HandleDeath`, `EnemyNecromancerAI` y `ToxicPuddle`.

**Dos direcciones.** El Necromancer apunta a sus invocados en una lista, y al morir la recorre. El charco hace lo contrario: conoce a su Trapper y mira en cada frame si sigue vivo. Con los invocados conviene la lista, porque hay que hacerles algo una sola vez. El charco ya tenía a su dueño guardado para el parry, así que le bastaba con una comprobación.

**La trampa de `OnDisable`.** Parece el sitio natural: al morir se apagan los scripts y Unity lo llama. Pero un enemigo aturdido ya tiene el suyo apagado. Si muere así, `OnDisable` no se repite y los Bruisers seguirían vivos. Por eso está en `HandleDeath`, por donde pasan todas las muertes. La prueba lo mata aturdido a propósito.

**Vale para el siguiente.** La lista está en `EnemyHealth`, no en el Necromancer. Otro invocador solo tendrá que llamar a `AddSummon`.

**`null` en Unity.** Un invocado que murió antes ya se ha destruido, pero sigue en la lista. Unity hace que `summoned != null` sea falso para los objetos destruidos, y así se saltan.

**Para practicar.** Haz que los esbirros de un jefe usen también `AddSummon`. ¿Qué parte de `SORoomBoss` dejaría de hacer falta?

## 91. Bajar un número del que dependen otros

**Dónde:** `PlayerMovement`, `Player.prefab`, `CaelaPassive` y su asset `New Caela Passive`.

**Dos números relacionados.** La espera general era de 1,5 s, y Caela la dejaba en 1 s al acertar un parry. Al bajar la general a 1, la de Caela seguía escrita y sin errores, pero ya no hacía nada: `ShortenParryCooldown` se queda con el menor de los dos, y eran iguales. Antes de cambiar un número conviene buscar quién se compara con él.

**Mantener la proporción.** Caela esperaba dos tercios de lo normal, y la mitad con su mejora 3. Con la general en 1 s son 0,7 y 0,5. Se conserva la ventaja relativa, no los segundos: la diferencia era de medio segundo y ahora es de 0,3.

**Cuatro valores en dos sitios.** `dashCooldown` está guardado en el prefab y `successCooldown`, en el asset de Caela: ahí gana el valor guardado, y se cambia también. `parryCooldown` y `upgradedCooldown` no están guardados, así que basta con el código.

**La energía también es una espera.** Recuperas unos 10 por segundo y un dash cuesta 20: a la larga, uno cada 2 s. Bajar el cooldown no da más dash por minuto, sino ráfagas más rápidas.

**Para practicar.** `successCooldown` podría ser un porcentaje de `parryCooldown` en vez de segundos. ¿Qué ventaja tendría la próxima vez que cambie la espera general? ¿Y qué texto de la habilidad habría que tocar?

## 92. Sacar una curva desde el resultado

**Dónde:** `SOProgression`, "Vida enemiga".

**Empezar por el final.** En vez de elegir multiplicadores y mirar qué sale, se parte de lo que quieres: Nhoi con 5000 de vida en el piso 2 y Whus con unos 12500 en el 4.

**De vida a multiplicador.** Se divide entre la vida base. Nhoi es de nivel 7: 5000 / 900 = x5,56. Whus es de nivel 11: 12500 / 1100 = x11,4. La curva tiene que pasar por esos dos puntos.

**Repartirlo entre los niveles.** Del 1 al 7 hay 6 pasos, y se multiplican entre sí. El paso medio es la raíz sexta de 5,56: x1,33. Del 7 al 11 hay 4 pasos para pasar de x5,56 a x11,4: la raíz cuarta de 2,05, x1,20. Como el segundo tramo pide un paso menor, el multiplicador tiene que bajar.

**Muchas curvas pasan por dos puntos.** Se eligió la que mantiene duros los primeros niveles, llega a x1,05 en el 20 y usa números redondos: x1,375, x1,255 y 0,015 menos por nivel. Salen 5006 y 12789.

**La fórmula no cambia.** Solo cambian tres campos: ya separaba el primer tramo, el inicio del segundo, la bajada y el mínimo. También se han escrito en `Progression.asset`: el editor lo tiene cargado, y al recompilar puede conservar los números antiguos si el archivo no los dice. Desde ahora mandan los del asset.

**Para practicar.** Rhak podría tener 1500 de vida base y salir en el piso 6, a nivel 15. ¿Cuánta tendría con esta curva? ¿Qué vida base necesitaría para llegar a 25000?

## 93. Dar tiempo a reaccionar

**Dónde:** `WhusAI.Warn`, `HuntRoutine` y `HuntDash`.

**Un aviso reutilizable.** `Warn` enciende el destello y espera 0,5 s. Los tres ataques que avisan empiezan con `yield return Warn();`: la corrutina de fuera se detiene hasta que termina la de dentro. Va antes de guardar la posición o la dirección, así que las cuchillas apuntan a donde estás al acabar el aviso, no al empezar.

**Por qué 1,5 s tras un parry.** El parry dura 0,15 s y su espera, 1 s: vuelve a los 1,15 s. Con una embestida por segundo, la siguiente llegaba siempre antes. Con 1,5 s sobran unos 0,35 s para reaccionar.

**Lo que no se acelera.** Desde el 40 % de vida el jefe divide sus tiempos entre 1,25 (`Haste`). El margen tras el parry no lo hace: quedaría en 1,2 s, casi lo mismo que tarda en volver tu parry. Los tiempos que dependen del jugador no deben cambiar con la velocidad del jefe.

**Recordar qué pasó.** `HuntDash` es otra corrutina, y no puede devolver un valor como un método normal. Por eso apunta el resultado en `huntParried`, y `HuntRoutine` lo lee al volver. Se borra al empezar cada embestida; si no, un solo parry retrasaría todas las siguientes.

**Una espera con reloj.** `nextHunt` guarda la hora a la que podrá repetirse, y `canUse` la compara. No hace falta ir restando tiempo, y sigue contando aunque el jefe esté aturdido.

**Para practicar.** Haz que los 30 s cuenten desde que termina el ataque. ¿Dónde pondrías la línea para que valga también si lo aturdes a mitad?

## 94. Un reloj que se para

**Dónde:** `CombatClock`, `RoomCombat`, `EnemyCombat.OnEnable` y las pasivas de Levee, Caela y Zhex.

**Problema.** Las cargas guardan la hora a la que se pierden: `Time.time + 8`. Entre salas `Time.time` sigue avanzando, y al entrar en la siguiente ya habrían caducado.

**Idea.** En vez de pausar cada contador, se cambia el reloj que miran. `CombatClock.Now` es `Time.time` menos lo que han durado las pausas. Cada pasiva solo cambia `Time.time` por `CombatClock.Now`, y otro personaje con cargas haría lo mismo.

**Con números.** La carga caduca a los 100 s de combate. La sala acaba en el 97 y tardas 40 s en volver a pelear. El reloj sigue en 97 al aparecer el primer enemigo: te quedan los mismos 3 s.

**Quién lo mueve.** Lo para `RoomCombat` al completar una sala y al empezar otra. Lo pone en marcha el primer enemigo que aparece, sin que la sala tenga que saber de qué tipo es. En el lobby y en el descanso no hay enemigos, así que sigue parado.

**El caso del Hambre.** No caduca de golpe: baja un poco en cada frame con `Time.deltaTime`. Si ya estaba bajando al acabar la sala, parar el reloj no bastaba, porque la hora límite ya había pasado. Por eso `ZhexPassive` mira también `Paused`.

**Dividir una carga en dos.** Con 8 cargas que valen la mitad, perder una cada 8 s sería perder poder a la mitad de velocidad. Por eso, después de la primera, ahora se pierden cada 4 s. Al cambiar la cantidad hay que revisar todo lo que se cuenta en cargas: lo que pide la definitiva, lo que devuelve y las pistas clave.

**Para practicar.** Haz que también se pause la espera del eco de Blade. ¿Qué dos líneas de `BladePassive` cambiarías? ¿Le vendría bien o mal?

## 95. Evitarse sin bloquearse, e interrumpir a un jefe

**Dónde:** `EnemySeparation`, `Boss.OnStabilityBroken` y `WhusAI.SummonRoutine`.

**Por qué se bloqueaban.** Al que pisaba a otro se le apartaba hasta a 12 por segundo, más de lo que anda cualquiera. Todo lo que avanzaba se le quitaba en el mismo frame: una fila de enemigos era un muro.

**Un empujón más débil que sus piernas.** Ahora se aparta como mucho a la mitad de su velocidad (`speedPart`). Un Bruiser anda a 8 y se aparta a 4: aunque empuje justo hacia atrás, sigue avanzando a 4 y acaba pasando. Cuando se para a tu lado ya no anda, así que el empujón gana y se separan.

**De lado.** Alejarse en línea recta solo frena. Al sumar un vector perpendicular al jugador, el de detrás se desvía y rodea al de delante. `Vector2.Dot` dice hacia qué lado ya está inclinado. Si están justo alineados decide su número de instancia, que no cambia: con un sorteo en cada frame temblaría.

**Interrumpir es aturdir.** `Stun` apaga el script del jefe, y `OnDisable` ya terminaba el ataque. Solo había que llamarlo al romperse la estabilidad.

**Que cuente como usado.** La Llamada de Whus ponía su espera al morir el último Necromancer. Si la cortabas antes de que salieran, no había espera y podía repetirla enseguida. Ahora la pone al empezar, y si llega a invocarlos la vuelve a poner después. Regla general: lo que gasta un ataque se apunta al principio.

**Para practicar.** Pon `speedPart` a 1 en el Inspector del RunManager y mira a un grupo de Bruisers perseguirte. ¿Y con 0?

## 96. Buscar un sitio libre, y bajar números sin romper nada

**Dónde:** `RoomCombat.TryFindBlockPosition` y `GetFloorAreas`, `SORoomBoss.Run`, `SOProgression.clues` y `BladeEcho`.

**El fallo de las cajas.** En los jefes, las cajas salían en 4 esquinas fijas y solo se miraba si había otra caja. Al romperla quedaba su munición en el suelo, la esquina contaba como libre y la siguiente salía encima.

**Probar y descartar.** Se elige un punto al azar y se comprueba. Si no vale, se prueba otro, hasta 200 veces. Es más sencillo que calcular los huecos libres, y en una sala casi vacía acierta a la primera. El límite evita un bucle sin fin si el suelo está lleno: entonces devuelve `false` y esa caja no sale.

**Entre bordes, no entre centros.** Una caja mide 1,6. Con los centros a 1 de distancia, dos cajas se pisarían. Por eso se comparan rectángulos: se agranda el de la caja 1 por cada lado y se mira si toca (`Rect.Overlaps`) algún otro.

**Reservar lo que aún no existe.** El maletín sale en el centro al acabar la sala. Si ya hay una caja allí, saldría encima. Por eso el centro cuenta siempre como ocupado.

**`Destroy` no es inmediato.** Unity borra al final del frame. Al cambiar de sala, las cajas viejas seguían existiendo cuando se buscaba sitio para las nuevas. `SetActive(false)` las quita de las búsquedas al momento.

**Esperar en lugar de saltarse.** Si al minuto te sobra munición, la caja no se pierde: la condición se mira en cada frame y sale en cuanto bajas del 25 %. El minuto siguiente se cuenta desde esa caja (`Time.time + ammoInterval`). Con `+=` se habrían acumulado las atrasadas y saldrían varias seguidas.

**Dónde viven los números.** Las pistas estaban solo en el código. Ahora están también en `Resources/Progression.asset`, y **ganan las del asset**: para ajustarlas, usa el Inspector. Lo mismo vale para el eco y las habilidades de Blade.

**Una prueba que falla no siempre señala un fallo del juego.** "Efecto de cada pista" decía que las pistas seguían puestas en la run siguiente. En realidad comparaba la vida de Caela con un 80 escrito a mano, y su rework la dejó en 70. Ahora compara con `pClass.maxHP`: si una prueba copia un número del juego, se rompe cada vez que lo cambias.

**Para practicar.** Pon `BlockSpacing` a 6 y ejecuta la prueba de las 6 cajas. ¿Cuántas salen, y por qué no se queda colgado el juego?

## 97. Un jefe que deja cosas funcionando

**Dónde:** `RhakAI`, `BossChains`, `BossNeedles`, `BossOrbs` y las ayudas nuevas de `Boss`.

**Quién es dueño de cada cosa.** Las cadenas duran 8 s, y Rhak ataca mientras tanto. Si las moviera su corrutina, terminarían con ella o no le dejarían seguir. Por eso `BossChains` es otro objeto con su propio `Update`: Rhak lo crea y se olvida. Lo mismo con agujas y orbes. En cambio, los láseres son parte de su cuerpo y mueren con el ataque: esos sí los lleva la corrutina, y `ClearAttack` los oculta.

**Obligar al siguiente ataque.** Cada ataque tiene un `canUse`. Al lanzar las cadenas, `mustCharge` pasa a `true` y los demás dicen que no: solo quedan las dos embestidas. Ella misma lo vuelve a poner a `false`. No hizo falta tocar el sorteo de `Boss`.

**Que quepa en la pareja.** Rhak descansa cada 2 ataques. Si las cadenas salieran las segundas, llegaría el descanso y no la embestida. Por eso exigen `AttacksDone == 0`: siempre son el primero.

**Separar sin reintentar.** Para poner 4 cadenas al azar a 2,5 como mínimo se podría sortear y repetir si salen juntas. `RollPositions` lo evita: resta al espacio los 3 huecos obligatorios, sortea los 4 puntos en lo que queda, los ordena y le suma a cada uno sus huecos (0, 2,5, 5 y 7,5). Siempre sale bien a la primera.

**Golpear todo el camino.** A 32 por segundo y 30 frames, Rhak avanza más de 1 en cada uno. Mirar solo dónde acaba puede saltarse a alguien. `Charge` comprueba una caja que va desde donde estaba hasta donde está.

**La aguja que vuelve.** El parry solo cambia tres cosas: la dirección, el color y `harmless = true`. El resto es el código de siempre: avanza, llega a un borde y allí crea el arco. Como ese borde es ahora el de detrás de Rhak, el arco sale de allí sin escribir un caso aparte.

**Saber qué pared es.** `ClampInside` devuelve el punto dentro de la sala. Lo que ha tenido que corregir (`inside - next`) apunta hacia dentro: si es sobre todo en X, es una pared lateral. Con eso el arco sabe hacia dónde abrirse.

**Una espiral con líneas rectas.** Ningún orbe se curva. Cada uno sale recto, pero desde un punto que ha girado un poco desde el anterior. Como el giro acelera, los brazos se curvan cada vez más.

**Muchos orbes, un solo script.** Son 60 por segundo. Un `GameObject` con collider para cada uno, creado y destruido, costaría mucho. `BossOrbs` guarda posiciones en una lista, las mueve en un bucle y compara distancias al cuadrado (`sqrMagnitude`), que ahorra la raíz. Los dibujos de los que acaban van a una pila y se vuelven a usar: se llama *pooling*.

**Subir lo repetido a la clase base.** `WhusAI` tenía ayudas para dibujar avisos y medir hasta la pared, y Rhak necesitaba las mismas. En vez de copiarlas, ahora están en `Boss` como `protected`: las usan los jefes y nadie más.

**Para practicar.** En el prefab de Rhak, pon `spiralTurnSpeed` a 90 y después a 0. ¿Qué forma tienen los brazos en cada caso? ¿Cuál se esquiva peor?

## 98. Hacer más difícil un ataque sin hacerlo injusto

**Dónde:** `RhakAI.LasersRoutine` y `LaserWave`, `BossNeedles.CreateArc` y el prefab de Rhak.

**Quitar el sitio seguro.** Con una tanda de láseres bastaba con ponerse en un hueco y esperar. La segunda gira medio hueco: entre 8 láseres hay 45 grados, así que gira 22,5 (`180 / laserCount`). Donde estabas a salvo sale ahora un láser, y tienes que moverte dos veces.

**Dejar tiempo para responder.** El aviso de cada tanda empieza cuando se apaga la anterior. Si se solaparan, verías el aviso con los láseres a los lados y no podrías cruzar sin dash ni parry. Es difícil porque exige reaccionar, no porque no haya salida.

**De una rutina a varias tandas.** El aviso y los láseres estaban escritos dentro del ataque. Ahora son `LaserWave(ángulo)`, y el ataque la llama en un bucle. Por eso pasar de dos tandas a tres fue cambiar `laserWaves`. La tercera gira 45 grados y vuelve a salir donde la primera.

**Separar un valor compartido.** Láseres y explosión esperaban lo mismo (`chargeDelay`). Al bajar solo el de los láseres a 0,25 s, hizo falta darles el suyo (`laserWarning`): si no, la explosión habría cambiado también.

**De un sí o no a un número.** Una aguja guardaba `isCentral`. Con un segundo arco no basta: hay que saber cuál abre. Ahora guarda `arc`, la posición en la lista `arcCounts` (`{ 5, 7 }`). La central es 0 y abre el de 5; la del centro de ese arco es 1 y abre el de 7. La siguiente sería 2, que no existe en la lista, así que pasa a -1 y ahí termina. Ese límite evita una cadena sin fin.

**El parry, gratis.** Las agujas que abren un arco son las que el parry devuelve. Como la regla mira `arc >= 0`, la del centro de las 5 también vuelve hacia Rhak sin haber escrito nada para ella.

**Por qué están en el prefab.** Con el editor abierto, Unity puede conservar en memoria el valor antiguo de un campo aunque cambies el que tiene en el código. Al escribirlo en el prefab, manda el nuevo.

**Para practicar.** En el prefab de Rhak, añade un tercer número a `arcCounts`. ¿Cuántas agujas salen en total? ¿Qué pasa si uno de los números es par?

## 99. Una excepción a una regla: el dash libre

**Dónde:** `PlayerMovement.TryDash`, `DashRoutine` y `EndParryStance`, `PlayerHealth.TryCountParry` y `SlowMotionController.IsActive`.

**El permiso.** Cuando un parry bloquea un ataque, `PlayerHealth` llama a `GrantFreeDash()`, que pone `freeDash` a `true`. Bloquear varios ataques antes de usarlo solo vuelve a poner `true`: no se acumulan.

**Uno por parry.** Si el parry siguiera activo durante el dash, podría bloquear otro ataque y dar un segundo permiso. El dash libre termina con el parry y con la cámara lenta, así que no hace falta contar nada. El jugador no queda expuesto: el propio dash ya protege 0,5 s.

**Cuándo caduca.** Podría llevar su propio reloj de 1 s, pero serían dos tiempos que mantener iguales. Se pregunta directamente a la cámara lenta si sigue activa. Si un día dura más, el dash libre también.

**Ignorar y no gastar son dos cosas.** `defenseReady` es la espera que comparten dash y parry. Para **ignorarla**, `TryDash` no la mira si el dash es libre. Para **no gastarla**, `DashRoutine` no la cambia ni al empezar ni al acabar. Si al terminar la pusiera a `true`, el dash borraría la espera del parry, que debe seguir su curso.

**Comprobar antes de gastar.** El permiso se quita después de mirar la energía. Al revés, pulsar sin energía lo perdería, aunque la recuperases a tiempo.

**El dash lento.** Durante la postura del parry vas un 80 % más despacio, y el dash multiplica tu velocidad de ese momento. Sin más, habría salido cinco veces más corto. `EndParryStance` quita antes esa lentitud. `ParryRoutine` la vuelve a llamar después, y no pasa nada: quitar lo que ya no está no cambia nada.

**Para practicar.** En `SlowMotionController`, sube `duration` a 2 en el Inspector. ¿Qué le pasa al dash libre sin tocar su código? ¿Y si quitas la línea de `EndParryInvulnerability` y bloqueas dos ataques seguidos?

## 100. Muros: que todos sepan dónde se puede estar

**Dónde:** `RoomMap`, `SORoomLayout`, `RoomCombat.SetRoom`, `EnemyMeleeAttack.Chase`, `EnemyShooterAI.Update`, `EnemyAbominationAI.FixedUpdate`, `EnemyProjectile` y `Projectile.HitPath`.

**Un solo sitio para preguntar.** Los muros afectan a balas, golpes, embestidas, invocaciones, cajas y caminos. Si cada script buscase los muros a su manera, habría diez versiones de lo mismo. `RoomMap` es el único que los conoce, y los demás le preguntan: "¿veo al jugador?", "¿cuánto puedo avanzar?", "¿por dónde voy?".

**Datos aparte del código.** El tamaño y los muros están en un asset, `Layout_Phel`. Para otra sala no hay que programar: se crea otro asset con otros rectángulos y se pone en el campo `layout` de la sala.

**Por qué no basta con poner un collider.** El collider del muro sí para al jugador, que tiene uno sólido y se mueve con su Rigidbody. Los enemigos son *triggers*, que avisan del contacto pero no chocan, y se mueven cambiando `transform.position`, que es como teletransportarlos un poco en cada frame. Así que los muros se calculan con matemáticas.

**Engordar el muro en vez del enemigo.** Saber si un cuadrado de 1,25 cabe por un sitio es más difícil que saberlo de un punto. El truco: si el muro crece medio enemigo por cada lado, el enemigo pasa a ser un punto. Lo hace `Grow`, y por eso casi todos los métodos piden `half`. Con `half` 0 es una línea: sirve para saber si algo se ve.

**Cortar una línea con un rectángulo.** `GetEntry` mira cada eje por separado. ¿Entre qué momentos está la línea entre los lados izquierdo y derecho? ¿Y entre el de abajo y el de arriba? Si los dos ratos coinciden en algún momento, entra en el muro. De ahí sale también a qué distancia, que es donde se para la embestida.

**Rodear.** El camino más corto entre muros siempre va de esquina en esquina, como una goma tensada. Con eso basta con probar las esquinas y no toda la sala. `GetNextPoint` usa el algoritmo de Dijkstra: sigue siempre por la esquina que tiene más cerca y apunta cuánto cuesta llegar a las que se ven desde ella. Solo devuelve el primer punto, porque en el siguiente frame el jugador ya se habrá movido y se vuelve a calcular.

**No calcular de más.** Si se puede ir recto, no se busca nada: es lo normal. Las distancias entre esquinas se guardan la primera vez, porque los muros no se mueven. Hay un juego por cada tamaño: por donde cabe un Squishy puede no caber una Abomination.

**Ver no es estar cerca.** Al otro lado de un muro, el jugador puede estar a medio metro. Antes, un Bruiser miraba solo la distancia: se habría parado a pegar al muro. Ahora `Chase` y `PlayerInRange` preguntan también a `CanReach`, que prueba el centro y las cuatro esquinas del jugador. Con que se vea una, vale.

**Ver no es caber.** El Squishy se quedaba atascado en la esquina de un muro: su centro veía al jugador, embestía, y su cuerpo chocaba. Como seguía viéndolo, repetía sin fin. La pregunta correcta era otra: `CanDash` comprueba si su cuerpo toca al jugador antes que al muro. Si no, sigue rodeando. La Abomination usa la misma. Solo se pregunta al empezar el ataque: si te cubres mientras carga, embiste igual y choca. Una bala sí puede guiarse por la línea fina, porque choca con su centro.

**Leer en vez de guardar.** La cámara y el jugador guardaban los límites de la sala al empezar. Era correcto mientras todas medían lo mismo. Ahora los leen cada vez. Guardar un dato que puede cambiar es una causa muy común de fallos.

**Para practicar.** Duplica `Layout_Phel`, cambia sus rectángulos y deja solo el nuevo en la lista `layouts` de `Room_Basic` (con `largeChance` a 0). ¿Qué camino eligen los enemigos? ¿Qué pasa si haces un pasillo de 1 de ancho y lo cruzas con una Abomination detrás? Al terminar, devuelve la lista a como estaba.

## 101. Phel: un jefe que juega con su sala

**Dónde:** `PhelAI`, `BossAntlers`, `BossBlasts`, `BossWaves`, `EnemyTurretAI`, `RoomMap` (`GetVisibleArea`, `Bounce` y `BreakRandomGroup`) y `Boss` (`IsResting` y `OnGatePassed`).

**Ampliar sin romper.** `Boss` ya tenía umbrales, ritmo, esbirros y barra. Phel necesitaba dos cosas distintas: romper un muro en cada umbral y andar entre sus dos ataques. En vez de escribir `if (es Phel)` dentro de `Boss`, hay dos métodos `virtual`. `Boss` los llama sin saber quién contesta, y `PhelAI` los cambia con `override`. Los otros tres jefes siguen igual.

**Pintar la zona segura (Juicio).** El dibujo cubre solo lo que Phel ve, así que lo que queda sin pintar es donde estás a salvo. ¿Cómo se calcula? Imagina una linterna que gira en su centro. El borde de la luz solo salta en las esquinas de los muros, y entre dos esquinas es una línea recta. Basta con lanzar una línea a cada esquina y otra un poco a cada lado: una choca con el muro y la otra pasa rozando. `GetVisibleArea` ordena esos puntos por ángulo, y al unirlos sale la forma.

**El dibujo no decide el daño.** El daño pregunta a `CanReach`, que usa los mismos muros. Si alguna parte de tu cuerpo asoma, te alcanza.

**Rebotar (Astas).** Una aguja a 25 por segundo avanza casi medio metro por frame. Si primero se moviera y luego se mirara, podría acabar dentro de un muro o saltárselo. `Bounce` calcula antes en qué punto del camino toca algo. Llega hasta ahí, da la vuelta en ese eje y gasta en la nueva dirección lo que le quedaba. En una pared vertical cambia la X y conserva la Y: por eso el rebote sale con el mismo ángulo.

**Repartir al azar de verdad (Raíces).** Si la distancia fuera `Random.value * máximo`, la mitad de los círculos caería en la mitad cercana, que es mucho más pequeña, y se amontonarían junto a Phel. Con `Mathf.Sqrt(Random.value)` cada trozo de suelo tiene las mismas opciones.

**Azar con reglas (Ondas).** Con esperas al azar del todo, tarde o temprano saldrían tres ondas seguidas y no habría dash que las salvara. Se alternan una corta y una larga. Las dos ondas de la corta pasan con un solo dash, y la corta más la larga suman 1,15 s como mínimo, lo que tarda en volver. Nunca es igual y siempre se puede esquivar.

**Un ataque, tres finales (Embestida).** Se decide mientras se mueve, no antes. Si `GetFreeDistance` da menos de lo que iba a avanzar, ha chocado: astas y aturdido. Si llega al destino, golpe en arco. Y si el destino se recortó porque estabas pegado al borde, solo las astas. Ojo con `Stun`: apaga `Boss` y detiene la corrutina que lo ha llamado, así que nada de lo que se escriba detrás llega a pasar.

**Un ataque que pasa delante (Barrido).** Los jefes eligen al azar entre los ataques que pueden usar. `PreferredAttack` da el nombre de uno que se elige siempre que su `canUse` lo permita. Phel solo lo permite de cerca, sin muros y si no fue el anterior: sin esto último, pegarte a él lo dejaría repitiendo el mismo golpe.

**Contar desde que algo termina (Árboles).** Los demás tiempos de espera empiezan al usar el ataque. Este empieza cuando muere el último árbol, y eso puede pasar en cualquier momento. `treesPending` recuerda que hay árboles por matar, y `LateUpdate` pone el minuto al ver que no queda ninguno.

**Romper una T.** Cada T son dos rectángulos, y `RoomMap` no sabe qué es una T. `BreakRandomGroup` elige uno y añade los que lo tocan, y los que tocan a esos. Después borra las esquinas guardadas para los caminos: rodeaban un muro que ya no está.

**Reutilizar.** Los árboles son un enemigo normal con otra IA, así que ya tenían vida, barra, daño y muerte. Que mueran con Phel es el mismo `AddSummon` del Necromancer.

**Para practicar.** Cambia `waveShortGap` a (0,6, 0,8) en el prefab de Phel: ¿sigue bastando un dash para las dos? Después quita el `Mathf.Sqrt` de `GetRootPosition` y mira dónde se amontonan los círculos.

## 102. Salas dibujadas, grupos y enemigos dormidos

**Dónde:** `SORoomLayout`, `SORoom` (`PickLayout`), `SOEnemyGroups`, `SORoomWaves`, `SORoomSurvival`, `SORoomCrimeScene`, `EnemySleep`, `RoomCombat` (`GetCasePosition` y `TryFindBlockPosition`) y `RunManager` (`EnterDoor`, `FindDoorSide` y `PlaceCases`).

**Los dibujos son datos.** Las 10 formas no tienen código propio: cada una es un asset con su tamaño, sus muros, los sitios de las cajas y, en la escena del crimen, las zonas. `RoomMap` ya sabía rodear cualquier rectángulo, así que una sala nueva sale gratis. Es la recompensa de haber separado los datos del código al hacer la de Phel.

**Comprobar un mapa sin jugarlo.** Un dibujo puede tener un hueco por el que no cabe la Abomination. Para saberlo se usa un *relleno*, como el cubo de pintura de un programa de dibujo: se parte de la entrada y se pinta cada casilla vecina en la que quepa un cuerpo de su tamaño. Si queda una caja sin pintar cerca, no se puede llegar.

**De enemigos sueltos a grupos.** Antes cada enemigo se sorteaba por su cuenta, y salían mezclas sin sentido. Ahora la sala pide "un grupo de 4" y `SOEnemyGroups` contesta con una combinación escrita a mano. La sala decide cuántos y la lista decide cuáles: se puede cambiar una sin tocar la otra.

**Contar por peso.** Una Abomination vale por 2. En vez de poner excepciones por todas partes, cada enemigo lleva su `roomCost` y todo suma costes en lugar de contar cabezas. Es la misma idea que un presupuesto.

**Raro, pero no imposible.** Primero se sortea si el grupo es pesado (1 de cada 6) y después cuál. Si se sorteara entre todos a la vez, añadir tres grupos con Necromancer los haría más frecuentes sin querer.

**Repartir sin que sobre.** 17 enemigos en 5 oleadas son 3 a cada una y sobran 2. `17 / 5` da 3, porque la división entre enteros tira los decimales, y `17 % 5` da justo lo que sobra. Esos 2 van a las últimas, y queda 3, 3, 3, 4, 4: la sala va a más.

**Esconder información.** Si todas las salas grandes tuvieran maletín, bastaría con entrar para saberlo. Por eso una parte de las normales también son grandes. No hace falta igualar las dos cosas: basta con que la pista deje de ser segura.

**Dormir es apagar.** `EnemySleep` no toca ninguna IA. Todas llevan la marca `IEnemyBehaviour`, así que las busca y las apaga, como ya hacía la parálisis. Al despertar enciende solo las que apagó él. Un tipo de enemigo nuevo sabrá dormir sin escribir nada.

**Una lista compartida.** Los de un grupo guardan la *misma* lista, no una copia cada uno. En C# una lista es una referencia: todos apuntan al mismo sitio. Cuando uno ve al jugador, la recorre y despierta a los demás.

**Despertar aunque muera.** Si matas a uno de un golpe, su script se apaga y ya no mira nada. Pero al apagarse Unity llama a `OnDisable`, y ahí avisa al grupo. Solo si está muerto: `OnDisable` también se ejecuta al cambiar de sala.

**El orden importa.** La forma de la sala depende de si hay maletín, y la entrada depende de la forma. Por eso `ChangeRoom` decide primero el maletín, después la sala y al final coloca al jugador.

**Límites que se reparten antes.** Para que la supervivencia salga 2 veces por piso como mucho, se podría contar cuántas han salido y dejar de ofrecerlas. Pero entonces saldrían siempre al principio del piso. `PlaceSurvivals` hace lo contrario: al llegar al piso ya sortea en qué salas estarán. Es lo mismo que hacen los maletines.

**Aparecer sin que te vean.** `IsOnCamera` compara un punto con el rectángulo de la cámara: `orthographicSize` es media altura, y por `aspect`, media anchura. Se prueban 100 sitios y vale el primero que quede fuera. En una sala pequeña puede no haber ninguno. Por eso se guarda también el más lejano: pedir algo "si se puede" obliga a decidir qué pasa cuando no.

**Comparar armas por segundo.** El eco de Blade sumaba lo que quita *un golpe* de cada arma, y las rápidas pegan flojo muchas veces: el Subfusil contaba 2 y el Rifle, 20. Por segundo son 14 y 20. `StabilityPerSecond` multiplica golpe, perdigones y cadencia. Usa la del arma y no la del jugador, para que los objetos de velocidad de ataque no la suban.

**Para practicar.** Abre `Resources/EnemyGroups` y añade un grupo de 3 Trappers. ¿Qué tamaño tiene? ¿En qué salas puede salir? Después cambia `WakeDistance` a 6 y juega una escena del crimen: ¿puedes pasar entre dos grupos sin despertarlos?

## 103. El vendedor vende objetos

**Dónde:** `Vendor` (`Offer`, `RollOffers`, `BuyItem` y `SwapItem`), `SOItem.Roll`, `ShopScreen`, `ReplaceScreen` y `GameMenu.OpenBoughtItem`.

**Quién decide y quién dibuja.** `Vendor` tiene los objetos, los precios y las compras. `ShopScreen` solo los enseña y avisa de qué botón se ha pulsado. Por eso la prueba puede comprar sin abrir la tienda, y podrías cambiar todo el dibujo sin tocar un precio.

**El precio no se guarda.** `Offer` tiene el objeto y si está vendido. `Price` lo calcula a partir de la rareza: `ItemPrices[(int)item.rarity]`. Un `enum` es un número por dentro (Común es 0 y Reliquia, 4), así que sirve de posición en la lista. Un dato que se puede calcular no se puede quedar desfasado.

**Reutilizar el sorteo.** Las probabilidades por piso ya existían para los maletines. Solo faltaba no repetir entre los tres, y para eso `Roll` recibe una lista de excluidos. El parámetro es opcional (`= null`), así que el maletín lo sigue llamando igual que antes.

**Los tres se sortean al crear el vendedor, no al abrir la tienda.** Si fuera al abrirla, bastaría con cerrar y volver a entrar para cambiarlos gratis.

**Una pantalla que no sabe quién la abre.** `ReplaceScreen` solo servía para objetos del suelo, porque llamaba a `pickup.SwapWith`. Ahora recibe dos funciones: qué hacer con el hueco elegido y adónde volver. Desde el suelo son "cámbialo" y "sigue la partida"; desde la tienda, "cóbralo y cámbialo" y "vuelve a la tienda". Pasar una función como si fuera un dato es lo que permiten `Action` y las lambdas (`slot => vendor.SwapItem(offer, slot)`).

**Cobrar lo último.** Con los huecos llenos, `BuyItem` no cobra: abre la pantalla y termina. El oro se gasta en `SwapItem`, cuando ya has elegido. Si se cobrara antes, al cancelar habría que devolverlo, y un fallo ahí te dejaría sin oro y sin objeto.

**Leer un botón apagado.** Los botones sin oro suficiente no reaccionan al ratón. Pero ahí es justo cuando quieres saber si te compensa ahorrar. Por eso `GetHovered` mira si el ratón está dentro del rectángulo, sin preguntar al botón.

**Para practicar.** Haz que cada objeto comprado encarezca los demás un 10 %. ¿Dónde guardarías cuántos se han vendido? Pista: `offers` ya lo sabe.

## 104. Un mismo aspecto para todos los menús

**Dónde:** `MenuLayout` (nuevo), `UIBuilder` (`SetOutline`, `AddBorder` y `AddRow`), `ShopScreen`, `AmmoVisuals` (`Crop`) y `GameMenu.Build`.

**El problema de copiar.** Antes cada pantalla movía su título y sus botones con números propios: uno a 420, otro a 440, "Volver" a la derecha o en el centro. Cambiar el estilo era tocar nueve archivos y olvidarse de alguno. Ahora `MenuLayout.CreateScreen` pone fondo, marco, título, descripción y línea, y nadie más los toca. Cambia `AccentColor` ahí y cambian todas.

**Constantes con nombre en vez de números sueltos.** El contenido va de `-HalfWidth` a `HalfWidth` y empieza en `Top`. Las tarjetas de la tienda se calculan con eso: 3 de 520 con 20 de hueco son 1600, justo lo mismo que los dos botones de arriba. Por eso los bordes quedan alineados.

**Un borde que sirve para cualquier tamaño.** `SetOutline` usa un dibujo muy pequeño partido en 9 trozos (*9-slice*): las esquinas no se estiran, los lados se estiran en una dirección y el centro, en las dos. El mismo dibujo sirve para un botón y para el marco de toda la pantalla. Para que sea solo una línea, cada píxel mira a qué distancia está del borde y se pinta si es menos de 2.

**Filas que se colocan solas.** "150 (moneda) ( -> 200 (moneda) )" cambia de ancho con cada precio. Con posiciones fijas, un 1000 pisaría la moneda. `HorizontalLayoutGroup` pregunta a cada hijo cuánto ocupa y los pone en fila. Los textos ya lo saben; a los dibujos se lo dice un `LayoutElement`.

**Recortar un dibujo.** La moneda del suelo tiene espacio vacío alrededor, y en un menú ese hueco la separaría del número. `Crop` crea otro `Sprite` que usa la misma textura, pero solo una parte: no se duplica ningún píxel.

**Ordenar una lista.** `offers.Sort((a, b) => a.item.rarity.CompareTo(b.item.rarity))`. `CompareTo` contesta negativo, cero o positivo: quién va antes. Si intercambias `a` y `b`, sale de mayor a menor.

**Un precio que se calcula en un solo sitio.** La tienda enseña el siguiente precio y `BuyAmmo` lo aplica. Los dos usan `NextAmmoPrice`. Si cada uno hiciera su cuenta, un día cambiarías una y la tienda mentiría.

**Para practicar.** Crea una pantalla de prueba con `MenuLayout.CreateScreen`, dos `AddColumnButton` y un `AddPanelText`. ¿Cuántos números has tenido que inventarte?

## 105. Daño que respeta a los dormidos, y una bala que vuela de punta

**Dónde:** `EnemyCombat.FindNearest`, `PlayerAttack.Explode`, `LeveePassive`, `LeveeActive`, `ItemStrongestTarget`, y `EnemyProjectile` con su prefab.

**Por qué despertaban.** `EnemyCombat.Alive` tiene a todos los vivos, también a los dormidos. Levee la recorre para repartir su daño, y a un dormido lo despierta perder vida. Un solo disparo despertaba los 25 de la sala.

**Dónde poner la condición.** Lo cómodo sería en `ReceiveHit`: "si duerme, no recibe daño". Pero ahí ya no se sabe si el golpe era directo o repartido, y no podrías despertarlos disparándoles. La condición va donde se *eligen* los objetivos: quien reparte se salta a los dormidos, y quien apunta no.

**Arreglar uno y ganar tres.** La plaga de Zhex, el objeto que salta a otro enemigo y el rebote de los Chakrams preguntan lo mismo: "¿cuál es el más cercano?". Los tres usan `FindNearest`, así que un `enemy.IsAsleep` ahí los cambia a la vez. Es la ventaja de no copiar una búsqueda en cada sitio.

**Girar hacia donde vuela.** Un cuadrado se ve igual en cualquier dirección, pero una bala no. `Mathf.Atan2(y, x)` da el ángulo de una dirección en radianes, `Rad2Deg` lo pasa a grados, y `Quaternion.Euler(0, 0, ángulo)` lo convierte en un giro. Al girar el objeto gira también su collider: lo que ves es lo que golpea.

**Una prueba que pueda fallar.** Comprobar solo que el dormido no recibe daño saldría bien aunque Levee dejara de repartir. Por eso hay siempre otro despierto al lado que *sí* debe recibirlo. Y al final se golpea al dormido, para saber que podía despertar.

**Para practicar.** Cambia la escala del prefab `EnemyProjectile` a 6 x 6 y dispara en diagonal: ¿qué ves ahora que antes no se notaba? Después busca quién más recorre `EnemyCombat.Alive` y decide si debería saltarse a los dormidos.

## 106. El Kamikaze: un enemigo por fases

**Dónde:** `EnemyKamikazeAI`, `EnemyExplosion`, `EnemyHealth.Died`, el prefab `Kamikaze` y `EnemyGroups`.

**Una máquina de estados.** El Kamikaze siempre está en una sola fase: anda, espera, huye, corre o tiene la mecha encendida. Un `enum` dice en cuál y un `switch` hace solo lo de esa. La otra forma sería un `bool` por cosa (`huyendo`, `corriendo`…), pero entonces podrían ser ciertos dos a la vez, y ese es justo el fallo que cuesta encontrar.

**Por qué sin corrutinas.** Un aturdimiento corta las corrutinas del enemigo: la preparación se perdería entera. Sumar `Time.deltaTime` en `Update` lo resuelve solo. Aturdido, el script está apagado, `Update` no se ejecuta y el tiempo no avanza. Al encenderse sigue por donde iba.

**Enterarse de que ha muerto.** Lo primero que se piensa es `OnDisable`, porque al morir se apagan los scripts. Pero si ya estaba apagado por un aturdimiento, Unity no vuelve a llamarlo, y matarlo aturdido en rojo no explotaría. Por eso `EnemyHealth` tiene ahora un evento, `Died`. Avisa siempre, y no necesita saber quién escucha.

**La explosión es otro objeto.** Un muerto no hace nada: sus scripts están apagados. Si la mecha estuviera en el Kamikaze, matarlo la apagaría. `EnemyExplosion` vive aparte y solo recuerda de quién es. También sirve para cualquier enemigo que explote en el futuro.

**Dos daños que crecen distinto.** El del jugador sube con la curva de daño, como el de todos. El de los enemigos, con la de vida. Si subiera con la de daño, a nivel 17 haría 730 y un Bruiser tiene 1908. Regla general: un daño se compara con la vida a la que va a dar, y debe crecer como ella.

**Medir el hueco entre dos cuadrados.** "A 1 de distancia" es entre bordes, no entre centros. En cada eje se resta a la distancia la mitad de cada cuerpo; si sale negativo, en ese eje se solapan y cuenta como 0. Con lo que queda en los dos ejes se calcula la diagonal.

**Añadir un tipo sin tocar las salas.** Las salas no conocen a ningún enemigo: piden un grupo de un tamaño. Ha bastado con 5 grupos nuevos en el asset y `roomCost` 2 en el prefab. También he subido `heavyChance` del 17 al 25 %: hay tres tipos pesados donde había dos, y si no, Abomination y Necromancer saldrían menos.

**Para practicar.** Pon `maxRunTime` a 1 en el prefab: ¿qué pasa si te alejas corriendo? Después haz que el parpadeo se acelere al acercarse el final. Pista: `BlinkTime` no tiene por qué ser constante si conoces `elapsed` y `fleeTime`.

## 107. Oleadas grandes: repartir por pesos

**Dónde:** `SORoomWaves.Shape`, `SORoomWaves.Split`, `SOEnemyGroups.Pick` y el asset `Room_Basic`.

**Pesos en lugar de cantidades.** La sala no sabe cuántos enemigos tendrá hasta que entras: entre 12 y 15. Si la forma dijera "3, 4 y 5", solo serviría para 12. Un peso dice *cuánto en comparación con las demás*: con 1 y 2, la segunda oleada lleva el doble que la primera, sean 12 o 30. A cada una le toca `total * peso / suma de pesos`.

**Los decimales.** Con 13 enemigos y pesos 3, 4 y 5 salen 3,25, 4,33 y 5,42. No hay medio Bruiser, así que se redondea hacia abajo: 3, 4 y 5. Son 12, y falta uno. Redondear cada número por su cuenta puede dar uno de más o de menos. Por eso lo que sobra va a quien más decimales ha perdido: aquí, la tercera. El total siempre cuadra. Es el mismo método con el que algunos países reparten los escaños.

**Partir al azar.** Los grupos pensados llegan hasta tamaño 6, y ahora hay oleadas de 10. `Pick` junta varios. Si cogiera siempre el mayor posible, un 10 sería siempre 6 y 4. Con `Random.Range` puede ser 3 y 7, que a su vez se parte, o 5 y 5. El límite `size - MinPart` evita que al final quede uno suelto.

**Dos trampas de C#.**
- `Random.Range(3, 6)` con enteros nunca da 6: el máximo no entra. De ahí el `+ 1`.
- `OrderByDescending` no ordena en el momento, sino cuando alguien lee el resultado. El bucle cambia `sizes`, y el orden depende de `sizes`. El `ToList()` lo calcula antes de empezar a cambiar nada.

**Datos fuera del código.** Las formas están en `Room_Basic`. Puedes añadir una desde el Inspector, sin tocar el script. Mira la prueba "grupos y cantidades" después: comprueba que ninguna oleada tenga menos de 3 enemigos.

**Para practicar.** Añade en `Room_Basic` una forma con pesos 2, 1 y 2. Antes de jugar, calcula a mano cuántos salen en cada oleada con 12 y con 14.

## 108. Focus por sala: repartir un total

**Dónde:** `RoomCombat.ShareFocus`, `EnemyCombat.GiveFocus` y `SORoom.focusRange`.

**Decidir el total, no las partes.** Antes cada enemigo tenía su cantidad y el total de la sala salía de sumarlas. Para que diera 175 había que tocar siete números, y otra vez con cada enemigo nuevo o cada cambio de oleadas. Ahora se decide lo que importa, el total, y cada parte se calcula: `total / unidades de la sala`, por las unidades del enemigo (`roomCost`). Con 175 y 14 unidades, un Squishy da 12,5 y una Abomination, 25.

**Quién sabe qué.** La sala sabe cuántos van a salir, `RoomCombat` los crea, y el enemigo sabe cuándo pierde vida. Cada uno hace solo su parte: la sala llama a `ShareFocus`, `CreateEnemy` escribe `FocusReward` en el enemigo, y `GiveFocus` lo entrega. El enemigo no sabe nada de salas.

**Por qué antes de crear a nadie.** El reparto necesita *todas* las unidades, también las de la tercera oleada. Si se calculara con los que hay vivos, la primera oleada se llevaría casi todo.

**La cuenta que siempre cuadra.** La mitad va en cuatro cuartos de vida, así que cada cuarto es un octavo: 4/8 al herirlo + 1/2 al matarlo = 1. Matarlo de un golpe da lo mismo que en diez, porque `partsLost` recuerda qué partes ya se han pagado.

**Con decimales dentro y sin ellos fuera.** Cada cuarto puede dar 1,56. Si redondearas cada vez, en una sala de 30 enemigos perderías mucho. Se guarda exacto y solo se redondea al escribirlo en pantalla.

**Un valor para cuando no hay sala.** Los enemigos del menú de pruebas no salen de ningún reparto. `Awake` les pone 13 por unidad, y `CreateEnemy` lo cambia después si hay sala. Sin ese valor darían 0 y parecería un fallo.

**Para practicar.** Pon `focusRange` a 300 y 300 en `Room_Survival` y mira en la consola "Focus de la sala" al terminarla. ¿Por qué casi nunca sueltan los 300? Pista: qué pasa con los que siguen vivos cuando el tiempo se acaba.

## 109. Oscuridad: esconder sin tocar

**Dónde:** `CrimeDarkness`, `SORoomCrimeScene`, `ItemSilverRounds`.

**Dos problemas, dos soluciones.** "No se ve" significa dos cosas aquí. El suelo se *oscurece*, y para eso basta un dibujo negro encima. Los enemigos *desaparecen*, pero las cajas que están a su lado no. Un dibujo no distingue una caja de un enemigo, así que a ellos se les apaga uno a uno.

**El orden de dibujo.** Cada sprite tiene un `sortingOrder`: el mayor se pinta encima. El suelo está en 0, las cajas en 85 y los muros en 88. La oscuridad, en 1: tapa el suelo y nada más. No hay ningún `if` que diga "las cajas sí": lo decide el orden.

**El agujero.** Es una textura creada por código: transparente en el centro y blanca fuera. Mide 160 de lado, el doble de la sala, para que al seguir al jugador siga llegando a las cuatro esquinas. La sala está quieta y el dibujo se mueve, así que se saldría por los bordes: un `SpriteMask` del tamaño del suelo lo recorta.

**`forceRenderingOff` en lugar de `enabled`.** Las barras de vida ya encienden y apagan su `enabled`. Si la oscuridad usara el mismo interruptor, se pisarían: al acercarte se encenderían barras que debían estar ocultas. `forceRenderingOff` es otro interruptor, y solo se ve algo si los dos lo permiten. Cuando dos sistemas quieren controlar lo mismo, dales un dato a cada uno.

**`LateUpdate`.** Se ejecuta cuando todos los `Update` han terminado. Aquí importa: si se mirara la distancia antes de que el enemigo se mueva, se decidiría con su posición antigua.

**Una espera sin contador.** Munición plateada no resta tiempo en cada frame: guarda la hora a la que vuelve a estar lista, `readyAt = Time.time + 15`, y compara. Es un solo número, y no necesita `Update`.

**Para practicar.** Cambia `Darkness` a 1 y `SoftEdge` a 4. ¿Cuál de los dos cambia más el ambiente? Después piensa qué orden tendría que tener una antorcha para verse a oscuras.

## 110. Daño base o porcentaje, y runs más cortas

**Dónde:** `StatValue`, `ItemVampire`, los assets de `Resources/Items`, `RunManager.FloorSizes`.

**Por qué el daño base es peligroso.** `StatValue` calcula `(base + fijo) * (1 + porcentajes)`. Lo fijo va *dentro* del paréntesis, así que todos los porcentajes lo multiplican. Los Colmillos sumaban 15 a una base de 38, y con +200 % de otros objetos esos 15 valían 45. Un porcentaje, en cambio, solo se suma a los demás porcentajes: +20 % es siempre un 20 % de tu base.

**La misma idea, dicha de otra forma.** "Un 2 % de tu vida como daño" era daño base. Ahora es "+1 % por cada 15 de vida". Con 296 de vida y la base de Levee, las dos dan casi lo mismo solas. La diferencia aparece al juntarlas con otros objetos, que es donde se rompía.

**Una regla que se vigila sola.** La prueba de estadísticas se pone cada objeto, uno a uno, y comprueba que `FlatBonus` sigue en 0 en los dos daños. Si dentro de tres meses un objeto nuevo suma daño base, saldrá `MAL` con su nombre. Una norma escrita se olvida; una prueba, no.

**Cambiar un número que toca a otros.** Las runs pasan de 87 a 59 salas con un solo array. Pero de cuántas salas hay dependen los maletines, las supervivencias, la experiencia y el oro. Si solo cambias el array, llegas al jefe con menos nivel y los pisos cortos se llenan de maletines. Antes de tocar un número así, pregúntate qué se reparte *por sala*.

**Las pruebas también tenían números escritos.** Varias decían "sala 16" queriendo decir "la última del piso 2". Al cambiar los pisos habrían fallado sin que el juego estuviera mal. Ahora dicen `floorEnds[1]`. Un número con significado merece un nombre.

**Para practicar.** Con 10 de base, +100 % en porcentajes y un objeto que da 5 fijos, ¿cuánto daño haces? ¿Y si el objeto diera +50 % en lugar de los 5? Hazlo otra vez con +300 %.

## 111. Elegir facción: opciones, nulos y pantallas que devuelven algo

**Dónde:** `FactionInfo`, `FactionScreen`, `GameMenu.OpenFactions`, `RunManager.ChooseFaction`.

**El recorrido.** Pulsas Espacio en la puerta. `RoomDoor` avisa a `RunManager.EnterDoor`, que ve que la run no ha empezado y, en vez de cambiar de sala, pide a `GameMenu` que abra la pantalla. Al elegir una tarjeta, la respuesta vuelve a `RunManager`, que la guarda y entonces sí cambia de sala.

**Un `enum` para las facciones.** Es una lista cerrada de nombres. Con textos, escribir "Angeles" sin tilde compilaría y fallaría jugando. Con `Faction.FallenAngels`, el error sale al escribirlo. Por dentro cada nombre es un número, desde 0, y por eso `Names[(int)faction]` encuentra el suyo.

**`Faction?` con interrogación.** Un `enum` siempre vale algo: no puede estar vacío. Con `?` admite además `null`, y aquí `null` significa "Aleatoria". Así no hace falta una sexta facción inventada que luego habría que excluir de los jefes y del texto de la pausa.

**`choice ?? FactionInfo.Roll()`.** El operador `??` significa "esto o, si es `null`, lo otro". Es el mismo `if` en una línea.

**Una pantalla que devuelve una respuesta.** `FactionScreen` no sabe qué es una run. Recibe un `Action<Faction?>`, que es una función guardada en una variable, y la llama con lo elegido. Así, cuando después de un jefe haya que elegir otra vez, la misma idea sirve con otra función.

**El orden importa.** El +25 % de focus se pone *después* de `LoadClass`. Esa función crea las estadísticas de cero: si se pusiera antes, desaparecería sin dar ningún error. Es un fallo muy difícil de ver jugando, y por eso hay una prueba que compara el focus ganado.

**Una lista decide qué está abierto.** `FactionInfo.Open` la usan la pantalla, para apagar tarjetas, y el sorteo, para no elegir una bloqueada. Al abrir una facción se toca un solo sitio. Con dos listas, tarde o temprano dirían cosas distintas.

**Para practicar.** Añade `Faction.Corrupted` a `Open` y empieza una run contra ellos. Antes de probarlo, lee `GetBossRoom` y piensa qué devuelve en el piso 2 y qué pasa después. Al terminar, quítala.
## 112. Tres enemigos: herencia, una barrera sin collider y azar repartido

**Dónde:** `FallenAI`, `EnemyGladiatorAI`, `EnemyGuardianAI`, `EnemyDivinityAI`, `BossVolley`.

**Una clase madre para lo repetido.** Los tres necesitan sus componentes, al jugador y la distancia hasta él. Eso está en `FallenAI`, que es `abstract`: no se puede poner en un enemigo, solo heredar de ella. Cada hija escribe únicamente lo que la hace distinta.

**Gladiator: `Update` decide y `FixedUpdate` mueve.** La embestida usa la velocidad del Rigidbody, y la física avanza a su propio ritmo, 50 veces por segundo. A 35 de velocidad recorre 0,7 en cada paso y podría saltarse al jugador. Por eso `Touches` arrastra una caja por todo el tramo antes de moverse, igual que hacen tus balas.

**Una lista compartida para esperar turno.** `Attacking` es `static`: hay una sola para todos los Gladiators, no una por cada uno. Quien ataca se apunta y al terminar se borra. Si se olvidara borrarse al morir, los demás esperarían para siempre: por eso lo hace también `OnDisable`.

**Guardian: un sitio por el que pasa todo.** Hay más de diez formas de dañar a un enemigo, y ninguna sabe que existe la barrera. No hace falta: todas acaban en `EnemyCombat.ReceiveHit`, y ahí se pregunta una sola vez. Es la ventaja de tener una única puerta de entrada.

**La barrera es una cuenta.** Se mira si la línea entre tú y el objetivo corta un círculo, y si el punto de corte cae en el arco del frente. Con un collider habría que decidir qué hace cada arma al tocarlo. Así solo hay un sí o un no.

**Divinity: azar que parece azar.** Con 8 direcciones al azar de verdad, muchas veces saldrían 4 juntas y un hueco enorme. `AddBlades` corta el arco en partes iguales y elige un punto al azar *dentro* de cada una. Se ve irregular, pero siempre está repartido.

**Reutilizar en lugar de copiar.** Las cuchillas son las de Nhoi. Solo se ha añadido a `BossVolley` ir despacio al principio y chocar con los muros. Los dos cambios están apagados si nadie los pide, así que los jefes siguen igual.

**Para practicar.** En el prefab `FallenGuardian`, pon `shieldAngle` a 60 y pelea contra él. Después cambia `aimedAngle` de la Divinity a 10. ¿Cuál de los dos cambios se nota más, y por qué?


## 113. Mover los descansos: una regla en un solo sitio

**Dónde:** `RunManager.FloorSizes`, `RunManager.GetPlacement`, `SORoom.RoomPlacement`.

**Qué ha cambiado.** El descanso pasa de la mitad del piso a su primera sala, y hay otro antes del último jefe. En el código son dos cosas: los tamaños de `FloorSizes` y la condición de `GetPlacement`.

**Por qué basta con eso.** Nadie más sabe dónde hay descansos. Las puertas, los maletines, las supervivencias y la escena del crimen preguntan a `GetPlacement` y se adaptan. Si cada uno lo calculara por su cuenta, habría que cambiar cinco sitios, y olvidar uno pondría un maletín en un descanso.

**Un nombre que dejó de ser verdad.** El valor se llamaba `MiddleOfFloor`. Si se queda así, dentro de un mes alguien lee "mitad" y se lo cree. Ahora es `Rest`. Se puede cambiar sin romper los assets porque Unity guarda el *número* del `enum`, no el nombre. Por eso mismo, cambiar el orden sí los rompería.

**Para practicar.** Pon un descanso también en la sala 4 del piso 7. ¿Qué prueba falla, y por qué es bueno que falle?

## 114. La Obsesión: un número del que sale todo lo demás

**Dónde:** `ObsessionInfo`, `ObsessionEffects`, `ObsessionTorrent`, `ObsessionHUD`, `FactionChangeScreen`, `RunManager`.

**Un solo dato.** Solo se guarda `Obsession`, de 0 a 3. De él salen la experiencia, las desventajas, los enemigos, el icono y hasta el siguiente jefe: `Obsession + 1`. Parece casualidad, pero no lo es. Cada jefe derrotado hace una de dos cosas: seguir, y suben los dos, o cambiar, y los dos vuelven al principio. Con un contador aparte tendrías dos números que siempre deben coincidir, y algún día no coincidirían.

**Quién hace qué.** `ObsessionInfo` tiene los números y los textos. `ObsessionEffects` los aplica. `ObsessionHUD` los enseña. El texto se construye con las mismas constantes que usa el juego: si cambias `WingsTime` a 5, el aviso, el icono y la pausa dirán 5 sin tocar nada más.

**Escuchar en lugar de preguntar.** `PlayerHealth` no sabe que existe la Obsesión. Al quitarte vida lanza `OnPlayerDamaged`, y `ObsessionEffects` escucha. Es la misma idea que usan los objetos, y permite quitar toda la Obsesión sin tocar la vida del jugador.

**La lentitud se quita sola.** `SetPercent(this, -0.3f)` guarda el modificador a nombre de `this`. Un segundo golpe lo sustituye en vez de sumarse: dos golpes seguidos no te dejan un 60 % más lento. `PlayerEffects` cuenta el tiempo y al acabar ejecuta la función que se le dio, que borra lo de `this`.

**Alas rotas guarda una hora, no una cuenta atrás.** `wingsBrokenUntil = Time.time + 3`. Para saber si siguen rotas basta comparar. El dash dura lo mismo y va a la mitad de velocidad: por eso recorre la mitad, y no hay que tocar ningún otro tiempo.

**Un torrente que golpea en cada frame y no te mata.** `ObsessionTorrent` llama a `TakeDamage` unas 60 veces por segundo mientras lo tocas. Solo cuenta una cada 0,5 s, porque tras cada golpe eres invulnerable ese tiempo. La regla ya existía, así que el torrente no necesita su propio reloj.

**Encender y apagar.** `Update` compara si los torrentes están activos ahora con si lo estaban antes (`wasActive`). Solo cuando cambia limpia los que quedan. Sin esa comparación los buscaría en cada frame de toda la run para nada.

**El Guardian, de saltar a correr.** Antes cambiaba su posición de golpe. Ahora un bucle lo acerca un poco en cada frame, y vuelve a calcular el sitio cada vez, porque el protegido se mueve. Multiplicar por `Time.deltaTime` hace que vaya igual de rápido a 60 FPS que a 144.

**Para practicar.** Haz que los torrentes salgan más cerca con `TorrentRange` a 3 y juega la prueba "Obsesión III: combate entero". Después piensa cómo separarías las desventajas por facción cuando exista la segunda. ¿Qué tendría que recibir `GetDrawbacks`?

## 115. Los textos fuera del código: claves en lugar de frases

**Dónde:** `Texts`, `Resources/Texts/es`, `GameSettings.NextLanguage`, `GameMenu.ChangeLanguage`.

**El problema.** Había frases en unos 70 scripts y en 90 assets. Para corregir una tilde había que encontrar el archivo, y tener dos idiomas era imposible: el botón ponía "Jugar" porque el código decía "Jugar".

**La idea: un nombre en medio.** Ahora el código pide `Texts.Get("main.play")`. No sabe qué pone ni en qué idioma. `main.play` es la **clave**, y el archivo dice qué texto le toca. Cambiar de idioma es cambiar de archivo, y ningún botón se entera.

**Un diccionario.** `Texts` lee los archivos una vez y guarda cada pareja en un `Dictionary<string, string>`. Buscar en él cuesta lo mismo con 10 textos que con 500: no los recorre, va directo. Por eso se puede pedir un texto en cada frame.

**Los huecos.** `{0}` es el primer valor que manda el código, `{1}` el segundo. Antes la frase se partía en trozos y se pegaban los números entre medias. Eso falla al traducir, porque en inglés el orden cambia. Con huecos, cada idioma los coloca donde quiera.

```
itemPassive.DodgeDamage = Tras esquivar, haces un {0} % más de daño durante {1} s.
```

**Fallar a la vista, pero sin romper.** Si falta una clave, sale `[main.play]` en pantalla y un aviso en consola. Si falta solo en inglés, sale en español. Un error al editar textos nunca debe cerrar el juego, pero tampoco esconderse.

**Lo que ya estaba escrito.** Al cambiar de idioma, los textos en pantalla siguen siendo los viejos. Hay dos soluciones:

| Dónde | Qué se hace | Por qué |
|---|---|---|
| Menú | Tirar las pantallas y construirlas otra vez | Son muchas, están en pausa y ya había una función que las hace |
| Partida | Comparar `Texts.Version` con la última vista | No se puede tirar una puerta o un jefe a medias |

`Version` es un número que sube con cada cambio. Quien guarda un texto apunta con qué versión lo escribió, y si no coincide, lo repite. Es la misma idea que ya usaban las teclas.

**Pasar una función en vez de un texto.** Una puerta recibía `"Comenzar run"`, y con eso no puede saber cómo se dice en otro idioma. Ahora recibe `() => Texts.Get("door.start")`: no el resultado, sino la forma de conseguirlo, y la repite cuando haga falta.

**Decisiones que dependían de una frase.** El panel de pistas clave miraba si el texto acababa en "Bloqueada" para pintarlo de gris. En inglés habría dejado de funcionar. Ahora recibe un `bool`. **Regla útil:** un texto se enseña, nunca se pregunta.

**Para practicar.** En `Resources/Texts/en/Texts.txt` escribe `main.play = Play` y cambia a inglés: verás un botón en inglés y el resto en español. Después borra a propósito una clave del español y pasa la prueba "textos e idioma". Vuelve a dejarla como estaba.

## 116. La primera build: lo que el editor te esconde

**Dónde:** `AttackVisuals.GetMaterial`, `Resources/Materials/AttackVisual`.

**El problema.** En el editor todo iba bien. En el ejecutable, el lobby daba un error en cada frame. La causa era esta línea:

```
new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"))
```

**Por qué solo fallaba fuera.** El editor tiene el proyecto entero a mano. Al hacer la build, Unity solo mete lo que se usa: parte de las escenas y de las carpetas `Resources`, y sigue las referencias de un asset a otro. Un nombre escrito entre comillas no es una referencia. Unity no lo ve, deja el shader fuera, y `Shader.Find` devuelve `null`.

**Un error que causa mil.** Hubo 1 error de shader y 1798 de `NullReferenceException`. El primero cortó la creación de la puerta a la mitad, y su `Update` siguió intentando usar un dibujo que no existía. **Regla útil:** en un registro lleno de errores, lee el primero. Los demás suelen ser consecuencia suya.

**La solución.** Un material en `Resources` que usa ese shader. Ahora sí hay una cadena que Unity puede seguir: `Resources`, material, shader. El código copia ese material para cada textura.

**Cómo se comprobó.** Ver el menú no bastaba: ahí no se dibuja ningún golpe. En una copia del proyecto se compiló `CombatDebug` dentro del ejecutable y se lanzaron sus pruebas una tras otra. La copia usaba otro nombre de compañía, y por eso no tocó tus partidas guardadas.

**Dónde mirar si falla una build.** No hay consola, pero sí un archivo: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Case zero\Player.log`. Al volver a abrir el juego pasa a llamarse `Player-prev.log`, y a la tercera se pierde: cópialo antes.

**Para practicar.** Busca en el proyecto otros textos entre comillas que nombren un asset, como los de `Resources.Load`. ¿Por qué esos sí funcionan en la build?

## 117. Palabras clave: una marca sencilla que el juego traduce

**Dónde:** `Texts.ReadFile`, `Texts.RemoveHighlight`, `Resources/Texts/es`.

**El problema.** TextMeshPro colorea un trozo de texto con `<color=#FFD27F>clon</color>`. Escribir eso en cada palabra haría los archivos ilegibles, y cambiar el tono obligaría a tocar cientos de sitios.

**La idea.** En el archivo se escribe `*clon*`. Al leerlo, el código cambia los asteriscos por la etiqueta. El archivo dice **qué** es importante y el código, **cómo** se ve. Para cambiar el color basta con una constante.

**La herramienta: una expresión regular.** Es un patrón para buscar texto:

```
\*([^*]+)\*
```

Se lee así: un asterisco, uno o más caracteres que no sean asterisco, y otro asterisco. Los paréntesis guardan lo de dentro, que luego se recupera como `$1`.

**Una sola vez.** El cambio se hace al leer los archivos, no cada vez que se pide un texto. Así no cuesta nada durante la partida.

**Un caso especial.** Una pista clave bloqueada va en gris, y una palabra dorada parecería disponible. Por eso `KeyClueScreen` le quita el color con `RemoveHighlight`.

**Cómo escribir textos de reglas.** Un nombre por concepto, siempre el mismo: si a veces es "eco" y a veces "clon", parecen dos cosas. Primero la acción y después el número. Y destacar poco: si todo brilla, nada destaca.

**Para practicar.** Marca una palabra nueva en `Objetos.txt` y mírala en el juego. Después borra uno de los dos asteriscos: la consola te dirá en qué clave está el fallo.

## 118. Redondear al final: el premio de "Aleatoria"

**Dónde:** `RunManager.Knowledge`.

El conocimiento es el oro conseguido entre 100, y "Aleatoria" da un 25 % más. El orden de las cuentas importa. Con 450 de oro:

| Orden | Cuenta | Resultado |
|---|---|---|
| Redondear y después sumar | 450 / 100 = 4, y 4 x 1,25 = 5 | 5 |
| Sumar y después redondear | 450 x 1,25 / 100 = 5,625 | 5 |

Aquí coinciden, pero con 80 de oro la primera da 0 y la segunda, 1. **Regla útil:** redondea una sola vez y al final. Cada redondeo intermedio pierde algo.

**Un solo sitio.** La pausa, la pantalla final y el guardado leen todos `Knowledge`. Por eso bastó con cambiar esa línea: si cada uno hiciera su cuenta, sería fácil olvidar una y que la pantalla prometiera algo distinto de lo que se guarda.

## 119. Enemigos que guardan la distancia y se equivocan

**Dónde:** `EnemySquishyAI`, `EnemyShooterAI`, `EnemyMeleeAttack`, `RoomMap.Flee`.

**El problema.** Si todos vienen en línea recta y golpean igual, la mejor respuesta es siempre la misma: pegar y echarse atrás. Para romper eso, cada enemigo tiene que pedirte algo distinto.

| Enemigo | Antes | Ahora | Qué te pide |
|---|---|---|---|
| Squishy | Venía y embestía | Se aleja, embiste desde 5 y descansa si falla | Esquivar y perseguirlo |
| Shooter | Disparaba también pegado a ti | De cerca golpea flojo y se va | Aprovechar antes de que se aleje |
| Bruiser | Fallaba y seguía | Falla y se queda 1 s quieto | Hacerle fallar y entrar |

**Decidir por zonas.** El Squishy no tiene un plan: en cada frame mira a qué distancia estás.

```
más de 8      -> acercarse
menos de 5    -> alejarse
entre 5 y 8   -> embestir
```

**Las salidas de emergencia.** Un enemigo que solo huye es insoportable. Por eso deja de huir en dos casos: si lleva 1 s alejándose, o si está acorralado. **Regla útil:** cuando un enemigo evite al jugador, decide también cuándo deja de hacerlo.

**Saber que estás acorralado.** `Flee` da el paso y después mide cuánto ha avanzado de verdad en la dirección de huida. Si es menos del 30 %, hay una pared. No pregunta por las paredes: mira el resultado. Así sirve igual para esquinas, muros y bordes. La medida se hace con `Vector2.Dot`, que dice qué parte de un movimiento va en una dirección.

**¿Acertó o falló?** `TakeDamage` ya devolvía un `bool`: `true` solo si te ha quitado vida. El Bruiser lo aprovecha. Esquivarlo, alejarte o ser invulnerable cuentan todos como fallo, sin escribir un caso para cada uno.

**Dos scripts que mandan en un enemigo.** En el Shooter, uno dispara y otro golpea, y podrían hacerlo a la vez. `IsBlocked` es el semáforo: quien apunta o huye lo pone en rojo, y el golpe espera.

**Para practicar.** En el prefab del Bruiser sube `missRestTime` a 2 y juega la pelea de prueba. Después pon 0. ¿Con cuál apetece más acercarse?

## 120. Una run más corta sin romper la progresión

**Dónde:** `RunManager` (`FloorSizes`, `FloorCases`), `SOProgression` y los assets `Room_Basic`, `Room_SurvivalPlus` y `Progression`.

**Cambiar las salas es una línea.** `FloorSizes` pasa de `{ 7, 7, 8, 8, 9, 9, 9, 11 }` a `{ 5, 5, 5, 5, 6, 6, 6, 6 }`. El piso, el jefe, los descansos y la dificultad se calculan a partir de esa lista, así que se mueven solos. Es lo que se gana al guardar un dato una sola vez.

**Lo difícil es lo que dependía de cuántas salas había.** Con menos salas hay menos enemigos, y con menos enemigos, menos experiencia y oro. Pero los enemigos siguen acabando en el nivel 17. Sin tocar nada, llegarías al jefe final muy por debajo.

| Qué | Antes | Ahora | Por qué |
|---|---|---|---|
| Salas normales | 51 | 27 | Lo que se recorta de verdad |
| Experiencia por enemigo | 100 % | 160 % | Para acabar cada piso con un nivel parecido |
| Oro por enemigo | 85 % | 160 % | Hay los mismos 8 descansos en los que gastarlo |
| Maletines al azar | unos 16 | unos 8 | En proporción a las salas normales |

**¿Por qué 160 % y no 190 %?** Hay casi la mitad de salas normales, y parecería que hay que doblar. Pero los 4 jefes y las 4 supervivencias mejoradas no se quitan, y dan mucho. Para saberlo hice un programa pequeño que suma, sala a sala, la experiencia media de las dos versiones, y probé números hasta que las curvas casi coincidían. **Regla útil:** cuando cambies algo grande, compara la curva entera, y no solo el final.

**Lo que no hizo falta programar.** Las 4 oleadas son una forma más en `Room_Basic`, con pesos 3, 4, 5 y 6. El tope de 60 s es borrar la opción de 90 en `Room_SurvivalPlus`. Los datos estaban en assets, y el código ya sabía leerlos.

## 121. Atacar te frena

**Dónde:** `WeaponHandler.MoveMultiplier` y `PlayerMovement.WalkSpeed`.

**La idea.** Cada golpe o disparo apunta una hora: `slowUntil = Time.time + 0.5f`. Mientras no llega, andas al 80 %. Otro ataque la vuelve a apuntar, y por eso con un arma rápida la lentitud es continua. No hace falta corrutina ni contador.

**La decisión importante.** Ya existía una forma de frenar al jugador: `stats.moveSpeed.SetPercent(...)`. La usan el parry y las pociones. Aquí no se usa, porque esa estadística la miran otros:
- El dash: esquivar justo después de pegar llegaría menos lejos.
- La pasiva de Levee: perdería probabilidad de crítico al atacar.
- El panel de estadísticas: el número estaría bailando todo el rato.

Por eso se multiplica al final, solo al andar:

```
WalkSpeed = moveSpeed.Current * MoveMultiplier
```

**Regla útil:** antes de cambiar un valor compartido, busca quién más lo lee.

**Para practicar.** Sube `attackSlowTime` a 2 en el `WeaponHandler` del jugador y prueba una escopeta. ¿Se siente como un arma pesada o como un castigo?

## 122. Combates más cortos y una sala encogida

**Dónde:** los prefabs de `Enemy/BaseTypes`, `RunManager`, `Progression` y los `Layout_Crime`.

**Piensa en golpes, no en vida.** "80 de vida" no dice nada por sí solo. La Espada de Levee hace 12,5 a nivel 1, así que un Bruiser aguantaba 7 golpes. Con 40, aguanta 4. **Regla útil:** decide primero cuántos golpes quieres y calcula la vida al revés: `vida = golpes x daño`. Con 35 y 40 no cae en la misma cantidad: 35 / 12,5 son 2,8, o sea 3 golpes, y 40 / 12,5 son 3,2, que ya son 4.

**Por qué solo se toca el nivel 1.** La vida de los demás niveles es la base por un multiplicador. Al bajar la base a la mitad, baja a la mitad en todos los pisos.

**Un cambio tira de otros.** Los números del apartado 120 cambian otra vez:

| Qué | 44 salas | 55 salas |
|---|---|---|
| Salas normales | 27 | 38 |
| Experiencia y oro por enemigo | 160 % | 120 % |
| Focus por sala | 175 | 120 |
| Maletines al azar | 8 | 12 |

Es la misma cuenta: más salas, y cada una da menos.

**Encoger una sala no es multiplicarlo todo por 0,7.** Los enemigos no encogen. Un Abomination mide 2,5, y un paso de 3,5 se quedaría en 2,4: no cabría. Por eso:
1. Las posiciones se multiplican por 0,7, pero el grosor de los muros no cambia.
2. Los pasos que quedaban por debajo de 3 se ensanchan a mano.
3. El muro de arriba a la derecha de la segunda se aparta un poco, porque una puerta habría salido detrás.

**Comprobar que se llega a todo.** Se rellena la sala como si fuera agua: se empieza en la entrada y se marca cada casilla libre que toca a otra marcada. Si al final queda alguna libre sin marcar, hay un rincón aislado. Se llama *flood fill*, y es el mismo truco del cubo de pintura.

**Para practicar.** Calcula cuánta vida necesitaría un Trapper para caer en 3 golpes de Espada, y cuántos disparos de Pistola (8,8 de daño) serían.

## 123. El valor que no estaba escrito en ningún sitio

**Dónde:** `SORoom.focusRange`, `Room_Basic.asset` y `Room_Survival.asset`.

**El fallo.** Cambié el focus por sala en el código, de 150-200 a 100-140, y las salas seguían dando 175. La prueba lo cazó.

**Por qué pasaba.** El valor que pones en un campo (`= new Vector2Int(100, 140)`) solo se usa cuando se crea el objeto. Un asset tiene su propia copia. Al añadir un campo nuevo, el `.asset` todavía no lo lleva escrito, y Unity lo rellena con el valor del código de ese momento. Lo más probable es que después conservara en memoria esa copia, aunque el código ya dijera otra cosa.

**El arreglo.** Escribir el número en el `.asset`. Así solo hay un sitio que manda.

**Regla útil:** si cambias un valor por defecto y el juego no se entera, mira el asset en el Inspector antes de buscar el fallo en la lógica.

**Lo mismo, al revés.** La bala del Shooter ponía 8 en el código y 12 en su prefab: mandaba el 12. Además, ese prefab lo usa también el Gladiator. Por eso la velocidad nueva está en el Shooter, que se la da a cada bala al crearla:

```
ep.speed = projectileSpeed;
```

**Un ajuste que rompe otro.** Xeno tiene una pista clave que dice "la activa cuesta 500". Al bajar el coste normal a 500, esa pista no haría nada. Ahora baja a 400. Cuando cambies un número, busca quién se compara con él.

## 124. La ficha de personaje: del boceto a la pantalla

**Dónde:** `UI/ClassDetails.cs`, `UI/Medals.cs` y `GameMenu.StepClass`.

**1. Medidas que salen unas de otras.** Solo hay unas pocas escritas a mano: el ancho total, el de la columna izquierda, el hueco entre recuadros y la altura de las marcas. El resto se calcula:

```
RightWidth  = ancho total - LeftWidth - Gap
StatsHeight = alto total - Gap - MarksHeight
```

Si haces más altas las marcas, las estadísticas encogen solas y nada se pisa.

**2. Una pieza, dos usos.** La pasiva y la activa son el mismo recuadro con otro color y otro texto. `AbilityBox` es una clase dentro de `ClassDetails`: sabe dibujarse y sabe qué pista señala el ratón. Se crea dos veces.

**3. Dar la vuelta a la lista.** Del último personaje se pasa al primero, y al revés:

```
(index + Count) % Count
```

El `%` es el resto de dividir. Con 5 personajes, el 5 se convierte en 0. Se suma `Count` antes porque en C# `-1 % 5` da -1, y no 4.

**4. Dos cosas que querían las mismas teclas.** Unity usa izquierda y derecha para saltar de un botón a otro. Aquí cambian de personaje. Por eso los botones tienen navegación `Explicit`: se dice a mano a cuál se va con arriba y con abajo, y los lados se dejan vacíos.

**5. Quién hace qué.** La ficha no sabe qué personajes hay. Solo avisa: "uno a la derecha" (`onStep(1)`). Quien tiene la lista es `GameMenu`, y él abre el siguiente.

**6. Las medallas.** Son tu dibujo, recortado y con el fondo transparente. Para quitar el blanco no vale borrar todo lo blanco: desaparecería también el destello. Se usa otra vez el cubo de pintura del apartado 122: se empieza en una esquina y se borra solo el blanco conectado con ella. El destello está rodeado de color, así que no se toca.

**Para cambiar un dibujo:** sustituye la imagen de `Resources/Medals` por otra con el mismo nombre. No hay que tocar código.

**Para practicar.** Cambia `MarksHeight` a 220 y mira qué se mueve. ¿Qué pasa con la letra de las estadísticas en la versión extendida, que no encoge sola?

## 125. Cambiar el aspecto de todo el juego en un solo sitio

**Dónde:** `UIBuilder`, `PixelFont` y `SlantedBar`.

**Por qué ha sido posible.** Ninguna pantalla dibuja sus bordes ni elige su letra: todas piden "un botón" o "un texto" a `UIBuilder`. Al cambiar esas piezas, han cambiado los menús, la tienda y el HUD sin abrir sus archivos. **Regla útil:** si algo se repite en muchas pantallas, que lo haga una sola función. No es para escribir menos, es para poder cambiar de idea.

**1. Píxeles grandes de verdad.** El borde de un botón es un dibujo de 10 x 10. Hay dos ajustes que lo hacen parecer pixel art:
- `FilterMode.Point`: al ampliar, Unity no mezcla colores vecinos.
- `PixelSize = 3`: cada píxel del dibujo ocupa 3 unidades. Si cada pieza usara un tamaño distinto, el conjunto se vería mal.

**2. Esquinas en escalera.** Antes se medía la distancia al centro de un círculo. Ahora se cuentan píxeles hasta los dos bordes más cercanos:

```
if (dx + dy < CornerCut) → transparente
```

En la esquina, `dx` y `dy` son 0. Solo se borran los píxeles donde la suma es pequeña, y eso forma los escalones.

**3. Girar rompe el efecto.** El rombo del nivel era un cuadrado girado 45 grados, con el borde liso. Ahora es un dibujo de rombo sin girar. La cursiva tenía el mismo problema, y la he quitado.

**4. Una letra que mide lo mismo.** Jersey se ve más pequeña que la letra de antes a igual tamaño. En lugar de cambiar decenas de tamaños, se amplía la propia letra (`face.scale = 1.25`). Así los números de cada pantalla siguen valiendo.

**5. Los textos del mundo son otra cosa.** Los números de daño, el nivel de los enemigos y los carteles de las puertas no pasan por `UIBuilder`. A esos hay que llamarles `PixelFont.Apply` a mano. Si algún día ves un texto con la letra vieja, será eso.

**Para practicar.** Pon `PixelSize` a 4 y mira un menú. Después cambia `CornerCut` a 3 (y `CornerPixels` a 5). ¿Cuál te gusta más?

## 126. Doce huecos y cinco personajes

**Dónde:** `ClassSelectScreen` y `GameMenu.ShowFrom`.

**La cuadrícula.** Un solo número, `i`, da la columna y la fila:

```
columna = i % 4      (el resto)
fila    = i / 4      (división sin decimales)
```

El hueco 6 cae en la columna 2 de la fila 1. Los que pasan de la lista de personajes se dibujan como desconocidos. Al añadir un personaje a `Resources/Classes` ocupa el siguiente hueco solo.

**Volver a donde estabas.** Los archivos de guardado se abren ahora desde dos sitios. Si "Volver" llevara siempre al menú, te sacaría de la elección de personaje. `ShowFrom(desde, pantalla)` apunta de dónde vienes, y "Volver" usa esa nota.

**El botón peligroso, el segundo.** En "¿Seguro que quieres salir?" queda seleccionado Cancelar. Quien pulse Intro sin leer no cierra el juego. **Regla útil:** en una confirmación, lo fácil debe ser lo que no hace daño.

**El cartel de las marcas.** Se crea el último, porque en la interfaz de Unity lo último se dibuja encima. Su ancho sale de preguntarle al texto cuánto ocupa (`GetPreferredValues`).

**Para practicar.** Dibuja una foto para Levee, ponla en `Sprites` y arrástrala al campo `Portrait` de `Class_Levee`.

## 127. Un fondo de píxeles para el menú

**Dónde:** `MenuLayout.AddBackground` y `Resources/Backgrounds/ResearchDesk.png`.

**Por qué mide 640 x 360.** La interfaz se diseña a 1920 x 1080 y cada píxel de sus dibujos mide 3. 1920 / 3 = 640, y 1080 / 3 = 360. Así los píxeles del fondo miden lo mismo que los de los botones. **Si dibujas el definitivo, hazlo a ese tamaño.**

**Cuando la ventana no es 16:9.** Hay tres opciones: estirar, dejar bandas o recortar. `AspectRatioFitter` en modo `EnvelopeParent` recorta: agranda la imagen hasta cubrirlo todo y lo que sobra queda fuera. Por eso lo importante debe ir en el centro.

**La luz con trama.** El oscurecimiento de los bordes solo tiene 6 niveles. Entre uno y otro los píxeles se mezclan siguiendo un patrón fijo de 4 x 4, que se llama *dithering*. Es el truco clásico para hacer degradados con pocos colores.

**Para cambiarlo:** sustituye la imagen por otra con el mismo nombre. No hay que tocar código.

## 128. Animaciones sin tocar el combate

**Dónde:** la carpeta `Scripts/Art`. Empieza por `CharacterAnimator`.

**La idea.** El combate no sabe que hay animaciones. El animador mira desde fuera lo que hace el personaje y cambia el dibujo. Si borras `EnemyAnimator` del Bruiser, vuelve el cuadrado y pelea igual.

**1. Una imagen con todo.** `Levee.png` es una tabla: cada fila es una acción y cada columna, un dibujo. `GetFrame` recorta uno. Las filas se cuentan desde arriba, pero Unity mide las texturas desde abajo, y por eso resta:

```csharp
sheet.height - ((row + 1) * frameSize.y)
```

**2. Dos formas de animar.** El tiempo acumulado (`elapsed`) dice qué dibujo toca:

| Tipo | Ejemplo | Cuenta |
|---|---|---|
| Se repite | Andar, a 9 por segundo | `(int)(elapsed * speed) % count` |
| Una vez | Avisar, 0,6 s justos | `(int)(elapsed / duration * count)` |

El `%` es el resto de la división: con 4 dibujos, la cuenta va 0, 1, 2, 3, 0, 1... La segunda reparte los dibujos en la duración. Si cambias `windupTime` del Bruiser, su aviso se ajusta solo.

**3. Una base y dos hijas.** `CharacterAnimator` sabe **reproducir**. `PlayerAnimator` y `EnemyAnimator` saben **elegir**, cada una en su `Choose`. Es un método `abstract`: la base lo llama sin saber qué hará, y obliga a las hijas a escribirlo.

**4. ¿Está andando?** Los enemigos se mueven cambiando su posición, así que hay que compararla con la del frame anterior. Pero la física va a 50 pasos por segundo y la pantalla puede ir a 144: en muchos frames no se han movido. Sin `WalkMemory`, que lo recuerda 0,1 s, parpadearían entre andar y estar quietos.

**5. Morir apaga los scripts.** `EnemyHealth` los desactiva todos, incluido el animador, y después lanza `Died`. El animador lo escucha y se vuelve a encender para la caída. Un evento llega aunque el script esté desactivado.

**6. Muros que se tocan.** Un muro enseña su cara de ladrillo por abajo, salvo donde tiene otro pegado. `GetOpenBottom` empieza con el borde entero y cada vecino le quita su trozo.

**7. Por qué Levee tiene un contorno gris.** El color de un `SpriteRenderer` multiplica el dibujo. Negro por amarillo sigue siendo negro: sin algo claro no se verían los avisos de color del dash y del parry.

**8. Un arma, otra imagen.** `Class_Levee` tiene una lista de parejas: arma y arte (`weaponArts`). `GetWeaponArt` busca la del arma equipada. Está en la clase y no en el arma porque la Katana de Blade se verá distinta. Si no la encuentra devuelve `null`, y se usan las filas de siempre: así un arma sin dibujar no rompe nada.

**9. Preguntar sin conocer.** El animador no sabe qué es una Claymore. Le pregunta a su pasiva `IsPreparing`: la Claymore responde "estoy cargando" y la Magnum, "estoy recargando". Las demás no escriben nada y vale la respuesta de la base, `false`. Un arma nueva que se prepare solo tendrá que escribir esa línea.

**10. Prioridades.** `PlayerAnimator.Choose` va de lo más importante a lo menos: morir, defenderse, atacar, apuntar, preparar y andar. El orden decide: si andar fuera antes, nunca verías un golpe en movimiento.

**Ejercicio (30 a 60 minutos).** Intenta hacerlo sin pedir la solución. Si te atascas, pide una pista.
1. Todos los Bruisers que aparecen juntos respiran a la vez y parecen copias. Haz que cada uno empiece en un momento distinto. Pista: ¿qué variable dice por dónde va la animación, y dónde se pone a 0?
2. Cuando el Bruiser falla un golpe, descansa 1 segundo. Haz que en ese rato respire más deprisa, como si estuviera cansado. Pista: `EnemyMeleeAttack` ya tiene una propiedad que dice si está descansando.
3. Explica con tus palabras por qué `EnemyAnimator` se suscribe a `Died` en `Awake` y no en `OnEnable`.

## 129. Cuatro paredes con un solo método

**Dónde:** `DrawTorches`, en `RoomArt`.

**La idea.** Antes solo había antorchas arriba. Lo fácil era copiar el bucle para cada pared y cambiar `x` por `y`. Pero entonces cualquier cambio habría que hacerlo cuatro veces. En su lugar, el método recibe **hacia dónde está la pared** como un vector: arriba es (0, 1) y la izquierda, (-1, 0).

**1. Llegar a la pared.** `half` es media sala: medio ancho y medio alto. `Vector2.Scale` multiplica `x` con `x` e `y` con `y`. Con (0, 1) deja solo el alto, así que el punto sale en el centro de la pared de arriba. Con (-1, 0), en el de la izquierda. `depth` es lo que la antorcha entra en la pared.

**2. Moverse a lo largo.** La pared de arriba se recorre en horizontal, y la de la izquierda, en vertical: siempre es el eje que `wall` no usa. Por eso `along` cambia `x` por `y`. El `Abs` quita el signo: el sentido da igual, porque se pone una antorcha a cada lado.

**3. Cuánto mide esa pared.** `Vector2.Dot(along, half)` multiplica cada eje y suma. Como `along` tiene un 0 y un 1, se queda con la medida que toca, sin un `if`. Si una antorcha no cabe, el bucle termina: así la misma lista vale para una sala pequeña y una grande.

**La sala de las dos L.** No ha hecho falta código: los muros son datos (`Layout_Normal5`). Cada uno es un rectángulo con su esquina de abajo a la izquierda y su tamaño. Para abrir el hueco, los dos muros verticales empiezan 6 más arriba y miden 6 menos. Si solo cambiaras el inicio, se saldrían por arriba.

**Para practicar.** Pon una segunda pareja de antorchas en la entrada, a 9 del centro. ¿Cuántas líneas has cambiado? Después piensa por qué las de los lados están en una lista distinta de las de arriba.

## 130. Diez enemigos con un solo sistema de animación

**Dónde:** `EnemyAnimator` y la carpeta `Scripts/Art/Enemies`. Empieza por `SquishyAnimator`, que es el más corto.

**El problema.** `EnemyAnimator` solo sabía animar al Bruiser. Los demás embisten, invocan, protegen o explotan. Meterlo todo ahí habría sido una clase enorme llena de `if`. Copiarla diez veces, peor: andar, recibir daño y morir son iguales para todos.

**1. Lo común arriba, lo distinto abajo.** `EnemyAnimator` hace lo que comparten todos y en medio llama a `ChooseAction`, que es `virtual`. Cada hija la sobrescribe con lo suyo. Es la misma idea que `Choose` en el apartado 128, un piso más abajo. Bruiser y Trapper no necesitan hija.

**2. Tres formas de actuar.** Todo lo que hacen los diez cabe en tres métodos:
- `Prepare`: un aviso con una duración, como cargar. Se pide en **cada frame** mientras siga.
- `Repeat`: un estado que dura lo que dure, como una embestida.
- `Strike`: algo que pasa en un instante, como soltar una flecha. Se pide **una vez**.

**3. Por qué el aviso se pide en cada frame.** Imagina que aturdes al Gladiator mientras carga. Si el aviso fuera algo que se lanza y se olvida, seguiría cargando en el dibujo. Como hay que pedirlo sin parar, basta con que deje de cargar. `isPreparing` se apaga al empezar cada frame, y solo `Prepare` lo vuelve a encender.

**4. Propiedad o evento.** Los animadores se enteran de las cosas de dos maneras:
- Si algo **dura**, miran una propiedad: `IsCharging`, `IsDashing`.
- Si pasa en un **instante**, escuchan un evento: `Shot`, `Slammed`. Una propiedad que durase un frame podría perderse.

La IA enseña lo que hace, pero no sabe que hay dibujos. Si quitas el animador, el enemigo pelea igual.

**5. Por qué el Kamikaze rojo es otro dibujo.** Antes la IA ponía `sr.color = Color.red`. Ese color multiplica, y su cuerpo es negro: seguiría negro. Ahora hay dibujos rojos. En la fila de huir se alternan con los negros, y así el parpadeo es solo una animación. La IA ha perdido código.

**6. El dibujo no miente.** En los prototipos, Divinity tenía cuchillas dibujadas, y el Guardian, su barrera. En el juego se las he quitado: ya las crea el combate, donde hacen daño de verdad. Dos barreras, una de ellas falsa, confundirían.

**7. La flecha de luz.** El proyectil está estirado (6 x 1,5) para que su collider sea alargado. Un dibujo puesto ahí saldría deformado. `SetArt` lo pone en un hijo con la escala contraria (1/6 y 1/1,5): se anulan. El collider no cambia.

**Ejercicio (30 a 60 minutos).** Sin pedir la solución:
1. El Necromancer solo levanta el báculo el último segundo y medio. Haz que sean 3 segundos. ¿Cuántos números has cambiado? ¿Por qué no hizo falta tocar `EnemyNecromancerAI`?
2. En `SquishyAnimator`, pon el `if` de `IsCharging` antes del de `IsDashing`. ¿Cambia algo? Mira cómo está escrita `IsCharging` y explica por qué.
3. Haz que el Squishy gire la cabeza hacia ti mientras está en el suelo. Pista: `Face` y `PlayerSide`.

## 131. Un jefe que cuenta por qué parte va

**Dónde:** `Boss` (`Step`, `MarkStrike`), `BossAnimator` y sus 4 hijas. Empieza por `WhusAnimator`, que es la más corta.

**El problema.** Los enemigos normales enseñan lo que hacen con propiedades sueltas: `IsCharging`, `IsAiming`... Los 4 jefes suman 21 ataques. Con una propiedad por ataque y por momento habría más de 40, y casi todas repetidas.

**1. Lo que tienen en común.** Un ataque siempre está en uno de estos pasos: carga (`Windup`), embiste (`Dash`) o dura (`Channel`, como el Rayo). Eso es un `enum`: una variable que solo puede valer una de una lista de opciones. Con el nombre del ataque y el paso ya se sabe qué dibujar.

**2. El golpe es un evento.** Dura un instante, así que no es un paso. `MarkStrike` avisa con `Struck`. Muchas veces el ataque termina en ese mismo frame, y `CurrentAttack` ya vale `null`. Por eso el golpe usa `LastAttack`, que no se borra.

**3. Quién escribe cada cosa.** `Boss` pone `Windup` al empezar y `None` al acabar, también si lo aturden a medias. Cada corrutina solo escribe lo que cambia entre medias. La Llamada de Whus no ha necesitado ni una línea.

**4. La hija solo traduce.** `BossAnimator` decide **cuándo** cambiar de dibujo, y la hija, **cuál**. Recibe ataque y paso, y devuelve un número de fila. No tiene estado propio, así que no puede quedarse atascada.

**5. Varios golpes seguidos.** Nhoi lanza 3 arcos sin descanso, y Phel, hasta 12 ondas. Tras cada una vuelve a `Windup` en el mismo frame, y el golpe no llegaría a verse. `BossAnimator` mira `IsPlayingOnce`: si el golpe aún se está dibujando, espera.

**6. Sin animación de daño.** `ShowsHurt` es `virtual`: vale `true`, y los jefes responden `false`. Disparándoles con el fusil, se pasarían la pelea encogidos. Esa fila la usan aturdidos, y `EnemyCombat.IsParalyzed` ya decía cuándo: en los umbrales, al romper su estabilidad y tras la Caída de Nhoi.

**7. `switch` que devuelve un valor.** En `PhelAnimator`, `attack switch { ... }` es una tabla: a la izquierda el caso, a la derecha lo que devuelve. `_` es "cualquier otro".

**Ejercicio (30 a 60 minutos).** Sin pedir la solución:
1. Haz que Phel use la fila de levantar el brazo mientras avisa del Juicio, y la del Juicio solo cuando ya hace daño. Pista: `step`. Solo se toca un archivo.
2. Borra `Step = AttackStep.Dash` de la Caída de Nhoi. Antes de probarlo, escribe qué crees que se verá. Después, déjalo como estaba.
3. Explica por qué `CurrentAttack` no sirve en `OnBossStruck`.

## 132. Pruebas que decide una persona

**Dónde:** `CombatDebugArt.cs`. Empieza por `CreateArtEnemyTests`, y sigue por `ShowBoss` y `UpdateArtTest`.

**El problema.** Las demás pruebas miran un número y dicen `BIEN` o `MAL`. Ningún código sabe si un dibujo queda bien. La prueba puede ahorrarte el trabajo de llegar hasta él, y la respuesta la das tú con una tecla.

**1. Métodos que fabrican pruebas.** Las 10 de enemigos hacen lo mismo y solo cambian el nombre y qué mirar. `CreateArtEnemy(nombre, detalles)` devuelve un `MenuTest` ya montado, y así cada enemigo ocupa una línea. Es lo que se llama una fábrica.

**2. Pasar un método como dato.** `CreateArtBoss` recibe un `Action`: un método guardado en una variable. Dentro crea otro que primero ejecuta el recibido y después añade lo común, que es rellenar tu vida. Por eso Phel puede preparar su sala con muros y los demás la suya.

**3. Una corrutina que espera a otra cosa.** `ShowBoss` lanza un ataque y espera con `WaitUntil` a que el jefe esté libre: ni atacando, ni aturdido, ni invulnerable. No cuenta segundos, porque cada ataque dura distinto. El límite de 25 s evita que se quede parada para siempre si algo falla.

**4. El jefe puede desaparecer a medias.** Tú puedes matarlo mientras se enseña. Usar un objeto destruido da error, así que `IsBossAlive` lo comprueba antes de cada paso. `IsBossReady` responde que sí si ha muerto: si no, se esperarían los 25 s.

**5. La respuesta no está en la corrutina.** Volver al lobby o empezar tras morir recarga la escena, y eso corta todas las corrutinas. `UpdateArtTest` se llama en cada frame desde `Runner`, que sobrevive a la recarga con `DontDestroyOnLoad`.

**6. Algo que pasa una sola vez.** `ResetBossFights` se ejecuta al darle a Play, pero solo debe borrar la primera vez. Guarda una marca en `EditorPrefs`, las preferencias del editor, y si ya está no hace nada. Sin ella, tus peleas superadas se borrarían en cada partida.

**7. El Phel nuevo no ha tocado código.** Se cambia la imagen, y en `Art_Phel` el tamaño del cuadro (de 216 x 150 a 248 x 196). El orden de las filas es el mismo. La hoja mide 2548 de alto y Unity la habría encogido a 2048, así que su tamaño máximo sube a 4096.

**Ejercicio (30 a 60 minutos).** Sin pedir la solución:
1. Añade una prueba de arte para ver a Caela en la sala común. Pista: `CreateArtRoom` y `UseClass`.
2. Haz que las pruebas de enemigos saquen dos a la vez, uno a cada lado. Pista: `SpawnAt`.
3. Explica qué pasaría si `IsBossReady` devolviera `false` con el jefe muerto.

## 133. El Peligro: un número que lo cambia todo

**Dónde:** `DangerInfo`, `CaseBoard`, `DangerScreen`, `RunManager.ChooseDanger` y `SaveData`. Empieza por `DangerInfo`: lo demás solo le pregunta.

**El problema.** La dificultad toca vida, daño, velocidad, balas, ataques y conocimiento, en 10 enemigos y 4 jefes. Si cada uno llevara sus porcentajes, cambiar un número sería tocar 14 archivos.

**1. Una tabla y muchos lectores.** `DangerInfo` tiene los 5 niveles en una lista. Nadie copia sus números: todos piden `DangerInfo.Current`. Para ajustar el Peligro III se cambia una línea, y la tarjeta del tablón también cambia, porque escribe esos mismos números.

**2. Buscar el sitio por donde pasa todo.**
- **Vida y daño:** `EnemyStats.ApplyLevelScaling`, que ya los calculaba para cada enemigo.
- **Velocidad:** `SpeedMultiplier`, que antes empezaba en 1 y ahora empieza en 1 más lo del Peligro. Las ralentizaciones se siguen multiplicando encima.
- **Balas:** los enemigos normales comparten `EnemyProjectile`. Lo de los jefes nace en 5 `Create`.

**3. Atacar más rápido.** No hay un sitio común: cada enemigo tiene sus tiempos. `Quicken(ref float seconds)` los acorta. `ref` significa que el método recibe la variable de verdad y no una copia, así que puede cambiarla. Se llama en `Awake`, y los dibujos salen bien solos porque leen esos mismos campos.

**4. Un 25 % más rápido no es un 25 % menos de tiempo.** Si algo tarda 1 s y va a 1,25 veces la velocidad, tarda 1 / 1,25 = 0,8 s: un 20 % menos. Por eso se divide y no se resta.

**5. El 0 significa "sin elegir".** `Danger` empieza en 0, y `EnterDoor` lo mira para no abrir. Los enemigos no necesitan saberlo: `Get` convierte cualquier número menor que 1 en el primer nivel.

**6. Un valor que puede faltar.** `Medal?`, con la interrogación, es una medalla o `null`. Mejor que inventar una medalla "Ninguna", que habría que saltarse en colores, dibujos y textos. `JsonUtility` no sabe guardarlo: en el archivo va un número, con 0 para ninguna.

**7. Los archivos de guardado antiguos.** No tienen la lista `classes`. Al leerlos, `JsonUtility` crea el objeto, con su lista vacía, y solo cambia lo que encuentra escrito. No se pierde nada.

**8. Dos puertas para lo mismo.** El jugador usa `ChooseDanger` y las pruebas `SetDanger`. La diferencia es `dangerChosen`: sin él, terminar la run con F1 te regalaría una medalla en tu archivo de verdad.

**9. Una pantalla que se crea antes de saber.** La elección de personaje se construye al abrir el juego, cuando aún no has elegido archivo. Por eso `Build` devuelve los huecos de las medallas, y `GameMenu` los rellena cada vez que se abre.

## 134. Los niveles de cada Peligro: una tabla dentro de otra

**Dónde:** `DangerInfo.Level`, y en `RunManager`, `EnemyLevel`, `BossLevel` y `RollEnemyLevel`.

**El problema.** Antes había una sola lista con el nivel al acabar cada piso, y el jefe era "ese más 2". En tus tablas la distancia del jefe cambia (de 1 a 4 niveles) y cada piso tiene un ancho distinto. Una fórmula ya no sirve: hace falta la tabla.

**1. Los niveles van con el resto del Peligro.** Podían quedarse en `SOProgression`, pero entonces un Peligro estaría repartido en dos archivos. En `DangerInfo` cada nivel es un bloque con sus porcentajes, sus 8 pisos y sus 4 jefes.

**2. `Vector2Int` como "desde y hasta".** Es una pareja de números enteros. Suele ser una posición, pero aquí `x` es el primer nivel del piso, e `y`, el último.

**3. De la primera sala a la última.** La sala 1 de cada piso no tiene enemigos, así que la cuenta empieza en la 2. `progress` va de 0 en la sala 2 a 1 en la última sin jefe, y `Lerp` busca el punto intermedio entre los dos niveles. El final cambia: los pisos pares acaban en jefe, y el 8 tiene además un descanso antes. Si se usara el tamaño del piso sin más, los pisos pares no llegarían a su último nivel hasta el jefe.

**4. Redondear sin sorpresas.** `Mathf.RoundToInt(2.5f)` da 2, y `RoundToInt(3.5f)` da 4: en los empates va al número par. Sumar 0,5 y quitar los decimales redondea siempre hacia arriba, y los niveles suben igual en todos los pisos.

**5. Límites de verdad.** Un enemigo puede tener 1 nivel más o menos que su sala. En un piso 7-9, la última sala podía dar enemigos de nivel 10. Ahora `Max` y `Min` cortan el sorteo en los bordes de la tabla. Lo que cambia es la media: en la primera sala de un piso es algo más alta que su nivel, y en la última, algo más baja.

**6. De piso a jefe.** Solo hay 4 jefes, en los pisos 2, 4, 6 y 8, y las listas empiezan en 0. `piso / 2 - 1` da 0, 1, 2 y 3.

**7. Dos porcentajes que se multiplican.** Nhoi en Peligro V es de nivel 12, no 6, y además tiene el doble de vida. El nivel da el triple y el Peligro el doble: x6. Con Phel el nivel solo da x1,8, porque la curva de vida se frena en los niveles altos, y se queda en x3,6. Por eso el mismo Peligro aprieta más al principio que al final.

**8. Una prueba que no copia el código.** Tus tablas están escritas otra vez en `FindLevelError`, como texto. Si la prueba leyera `DangerInfo`, un número mal copiado saldría siempre `BIEN`. Recorre las 55 salas en los 5 Peligros y sortea 100 enemigos en cada una.

## 135. Siete ajustes: cambiar un número o cambiar una regla

**Dónde:** `SOEnemyGroups.PickWave`, `RunIcon`, `PlayerAttack.IsInRadius` y `EnemyMeleeAttack.missRestTime`.

**El problema.** Tres de los siete eran solo números: la firmeza, el parry y las pistas de velocidad. Los otros cuatro piden algo que el código no sabía hacer.

**1. El número guardado manda.** `parryMultiplier = 3f` está en `SOPlayerClass`, pero cada personaje tiene el suyo en su asset. Cambiar solo el código no haría nada. Con la firmeza pasa igual: vive en cada prefab.

**2. Tramos que no se pisan.** Un 25 % más de "1,5 a 2,5" y "2,6 a 3,7" da decimales que dejan huecos. Primero se redondea el mínimo de cada rareza, y su máximo es una décima menos que el mínimo siguiente. Una única nunca puede ser peor que una rara.

**3. Arreglar el resultado en vez del sorteo.** Lo primero que se ocurre es sortear solo grupos ya mezclados. Pero casi ningún grupo del Gladiator lo está, y desde el piso 4 habría desaparecido. `PickWave` sortea como siempre y solo mira el resultado: si todos cuentan 1, cambia dos por uno que cuenta 2. El total es el mismo, y el focus de la sala también.

**4. Ordenar por dos cosas.** `OrderByDescending(...).ThenByDescending(...)` elige a quién quitar: primero los comunes y, entre ellos, los más repetidos. Un `bool` también se ordena: `false` va antes que `true`, y con `Descending`, al revés.

**5. Un icono que no sabe qué enseña.** El de la Obsesión preguntaba a `run.Obsession`. Para el del Peligro se podía copiar el archivo entero. En su lugar, `RunIcon` recibe tres funciones: qué nivel hay, qué número poner y qué texto. `Func<int>` es un método que no recibe nada y devuelve un entero. Un tercer icono serían 4 líneas.

**6. De un número a dos.** `missRestTime` pasa de `float` a `Vector2`: mínimo y máximo. Unity no convierte lo guardado, así que los prefabs con el valor antiguo se cambian a mano. Si no, el Bruiser se quedaría con 0 y nunca descansaría.

**7. Sacar una cuenta repetida.** `Explode` ya sabía si un enemigo está a cierta distancia, midiendo hasta su borde. El disparo deductor necesitaba lo mismo. Ahora es `IsInRadius` y la usan los dos: 4 unidades significan lo mismo en todas partes.
