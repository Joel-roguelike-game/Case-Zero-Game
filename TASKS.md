# TASKS.md

Qué hay que hacer y qué se ha hecho. Una tarea solo pasa a hecha cuando Joel confirma que la ha probado.

## 1. Roadmap

> **Orden aprobado por Joel el 23-12-2026.** Sale de [DESIGN.md](DESIGN.md), sección 9. Los criterios de cierre son una propuesta de Claude.

| Fase | Objetivo | Estado | Terminada cuando |
|---|---|---|---|
| 1. Base estable | Combate y habilidades fiables antes de añadir sistemas | Terminada el 23-12-2026 | Las tareas de "Ahora" y "Siguiente" están probadas con las 4 clases, sin `MAL` ni errores en consola |
| 2. Bucle mínimo | Jugar salas seguidas, morir y volver a empezar | En curso. Hechos el HUD, las barras de los enemigos, la muerte, el reinicio, el menú y la pausa | Se superan varias salas con oleadas, el HUD muestra vida, stamina, focus y munición, al morir se puede reiniciar, y funcionan la precisión variable y los golpes canalizados |
| 3. Core | Comprobar que evolucionar un arma es divertido | Pendiente | Una evolución melee y otra a distancia funcionan con una tecla de prueba, y Joel decide si el core convence |
| 4. Progresión | Hacerse más fuerte durante la run | Pendiente | Matar da experiencia, subir de nivel ofrece pistas al terminar la sala y se puede recuperar munición |
| 5. Run completa | Una partida de principio a fin | Pendiente | Se completan 3 pisos con herrero, objetos y un jefe |
| 6. Contenido | Ampliar lo que ya funciona | Pendiente | Zhex, el resto de evoluciones previstas y la segunda facción son jugables |

## 2. Ahora

### 1. Precisión de las armas a distancia
- **Qué:** se pierde precisión al disparar seguido y se recupera al dejar de disparar (DESIGN.md, sección 2).
- **Depende de:** nada.
- **Cómo probarla:** los disparos seguidos se abren poco a poco y, tras una pausa, vuelven a salir rectos.

### 2. Golpes cuerpo a cuerpo
- **Qué:** hitbox visible al golpear. Los enemigos sin embestida se ralentizan de cerca y canalizan un golpe de 0,5 s, con hitbox y destello de estrella (DESIGN.md, sección 2).
- **Depende de:** confirmar el daño por contacto (sección 5).
- **Cómo probarla:** se ve la zona de cada golpe, y el del enemigo se puede esquivar, parar y evitar alejándose.

## 3. Siguiente

Con estas dos tareas se cierra la fase 2.

### Oleadas de enemigos
- **Qué:** la sala genera enemigos por oleadas en lugar de tenerlos colocados en la escena.
- **Depende de:** nada.
- **Cómo probarla:** al eliminar una oleada aparece la siguiente, hasta la última.

### Sala completada y paso a la siguiente
- **Qué:** al eliminar la última oleada, la sala se da por completada y se puede pasar a otra.
- **Depende de:** las oleadas.
- **Cómo probarla:** superar varias salas seguidas sin errores en consola.

## 4. Más adelante

**Fase 3**
- tipos basicos de salas: combate normal, descanso, inicial, de momento estas.
- Sistema de evolución de armas (`SOWeapon` solo tiene los campos).
- Una evolución melee y otra a distancia.

**Fase 4**
- Experiencia y oro al matar, a partir de `OnEnemyKilled`.
- Subida de nivel y elección de pistas.
- Obtención de munición.

**Fase 5**
- Sala de descanso con herrero.
- Sala de maletín y objetos.
- Tres pisos con salas en orden aleatorio.
- Un jefe con 2 fases.

**Fase 6**
- Zhex: corregir sus fallos y crear assets y prefabs (ARCHITECTURE.md, sección 13, punto 10).
- Más evoluciones.
- Segunda facción.

**Sin fase asignada**
- Regeneración de focus. Propuesta: fase 2, porque ahora Levee, Xeno y Caela gastan todo el focus en un uso.
- Selección de clase.
- 3 archivos de guardado y desbloqueos entre runs (DESIGN.md, sección 5).
- Señales visuales en el resto de ataques enemigos (disparos, embestidas e invocaciones).
- Doble daño a la estabilidad tras un parry.
- Explosión de Blade: rotura instantánea y daño fijo.
- Revisar el resto de diferencias con el diseño (DESIGN.md, sección 7).
- Cooldown propio del ataque melee del Necromancer.
- Ticks reales en el charco tóxico.
- Un charco cuyo Trapper ha muerto se bloquea, pero no cuenta como parry.
- Fin del dash de Abomination.
- Escalado de nivel duplicado en enemigos.
- Suscripciones de input sin limpiar.
- Otros puntos de mejora (ARCHITECTURE.md, sección 13).

## 5. Decisiones pendientes

| Decisión | Qué bloquea | Detalle |
|---|---|---|
| Qué hacer con `CombatDebug` | Nada. Mientras tanto se conserva | Es temporal y solo funciona en el editor |
| Si se mantiene el daño por contacto junto al golpe canalizado | Golpes cuerpo a cuerpo | DESIGN.md, sección 10, punto 7 |
| Experiencia necesaria por nivel | Experiencia de la fase 4 | Provisional: 100 x nivel (`PlayerStats.XpToNextLevel`) |
| Cómo se recupera el focus | Regeneración de focus y retirada de cooldowns de activas | DESIGN.md, sección 10, puntos 1 y 5 |
| Ventana y cooldown del parry | Ajustar esos valores | DESIGN.md, sección 10, punto 2 |
| Final de la pasiva de Levee | Corregir su estallido | DESIGN.md, sección 10, punto 3 |
| Qué evoluciones se hacen primero, y sus nombres | Fase 3 | DESIGN.md, secciones 4, 8 y 10, punto 6 |
| Si evolucionar cambia los objetos que aparecen | Objetos de la fase 5 | DESIGN.md, sección 1. Joel quitó la regla de la sección 4 |

## 6. Registro de sesiones

La más reciente arriba. Lo anterior al 22-12-2026 está en `git log`: sus mensajes no permiten saber con seguridad qué se probó ni qué quedaba pendiente.

### 2026-12-23
- **Hecho:** invulnerabilidades separadas, modificadores de estadísticas por origen y limpieza de habilidades al recargar y cálculo de daño unificado (problemas A, B y C resueltos). Barras de vida y estabilidad; después, relleno de la estabilidad, colores de rotura y reborde de parry. Cámara adaptada a la ventana. Robo de vida de Caela y corrutinas de los enemigos al morir. HUD del jugador. Muerte, reinicio, menú y pausa.
- **Probado:** Joel probó todo en Unity, salvo el último ajuste de tamaño de las barras (solo valores). Los cuatro primeros cambios, las barras, la cámara (9 formas de ventana), el robo de vida, las muertes y el HUD, sin `MAL`; los modificadores y la limpieza, con las 4 clases. No se probó el ataque continuo del Necromancer: en la escena tiene `meleeRange` 0. Muerte, reinicio, menú y pausa: todos los casos, sin `MAL`.
- **Commits:** `c76366a` (TASKS y CLAUDE), `2ec4442` (invulnerabilidades), `491b225` (modificadores) `76b8370` (limpieza), `f3be82f` (cálculo de daño), `a86a0df` (barras), "feature: barras de vida/stamina de enemigos" (relleno, colores y reborde), `8689f22` (cámara), `c03301a` (robo de vida y muertes), `bfbab60` (primer HUD) y `00ef358` (nueva distribución) y "feature: muerte del jugador, menú y pausa". `Joel` subida hasta `00ef358` y fusionada en `develop` hasta `f3be82f`.
- **Siguiente paso:** precisión de las armas y golpes cuerpo a cuerpo.

### 2026-12-22
- **Hecho:** auditoría, los tres documentos al día, alcance aprobado, `OnPlayerHit` y `OnEnemyKilled` corregidos, `CombatDebug`, `TASKS.md` y `CLAUDE.md`.
- **Probado:** Joel probó los eventos en Unity con Levee y Caela: 58 `BIEN`, 0 `MAL`. Xeno y Blade, sin probar.
- **Commits:** `cf76366` (documentos) y `2434890` (eventos). `TASKS.md` y `CLAUDE.md`, en `c76366a`.
- **Siguiente paso:** tarea 1 de "Ahora", cuando Joel dé el visto bueno.
