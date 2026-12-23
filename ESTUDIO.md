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
