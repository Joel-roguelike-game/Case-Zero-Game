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
