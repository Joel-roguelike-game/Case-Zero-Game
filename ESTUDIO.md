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

**Ventana del parry.** Era un `0.25f` escrito en mitad del código. Ahora es el campo `parryInvulnerability` (0,35), que se ve y se ajusta en el Inspector.

## 5. Una prueba que fallaba sin que fallara el juego

**Dónde:** `CombatDebugMenu.TestCaela`.

La prueba dio `MAL` dos veces y después `BIEN`. La pista estaba en la consola: en los intentos malos Caela acababa con 3 cargas y en el bueno con 1. La prueba solo da una, así que las otras venían de tocar a los enemigos: el jugador se había movido, y el golpe salía desde otro sitio.

**Regla útil:** una prueba automática debe controlar todo lo que influye en su resultado. Ahora bloquea los controles mientras dura.

## 6. Dos monedas, dos sitios donde vivir

**Dónde:** `RunManager` y `PlayerStats.GainGold`.

La pregunta que decide dónde guardar un dato es **cuánto debe durar**:

| Dato | Dónde vive | Cuándo desaparece |
|---|---|---|
| Oro | `PlayerStats`, en la escena | Al recargar la escena, es decir, en cada run |
| Conocimiento ganado en esta run | `RunManager`, en la escena | Igual, pero antes se suma al archivo |
| Conocimiento total | Archivo en el disco | Nunca |

Por eso no hay código para "borrar el oro al morir": desaparece con la escena.

**Guardar una sola vez.** La run puede terminar de tres formas: morir, salir desde la pausa o cerrar el juego. Todas llaman a `EndRun()`, y a veces dos seguidas (morir y luego cerrar). La variable `saved` evita sumar dos veces:

```csharp
if (saved || RunTime <= 0f || !SaveSystem.HasSlot)
    return;

saved = true;
```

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
