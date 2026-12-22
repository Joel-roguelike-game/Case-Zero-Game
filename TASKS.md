# TASKS.md

Qué hay que hacer y qué se ha hecho. Una tarea solo pasa a hecha cuando Joel confirma que la ha probado.

## 1. Roadmap

> **Orden sin aprobar.** Sale de [DESIGN.md](DESIGN.md), sección 9. Los criterios de cierre son una propuesta de Claude. El alcance (sección 8) sí está aprobado.

| Fase | Objetivo | Estado | Terminada cuando |
|---|---|---|---|
| 1. Base estable | Combate y habilidades fiables antes de añadir sistemas | En curso | Las tareas de "Ahora" y "Siguiente" están probadas con las 4 clases, sin `MAL` ni errores en consola |
| 2. Bucle mínimo | Jugar salas seguidas, morir y volver a empezar | Pendiente | Se superan varias salas con oleadas, el HUD muestra vida, stamina, focus y munición, y al morir se puede reiniciar |
| 3. Core | Comprobar que evolucionar un arma es divertido | Pendiente | Una evolución melee y otra a distancia funcionan con una tecla de prueba, y Joel decide si el core convence |
| 4. Progresión | Hacerse más fuerte durante la run | Pendiente | Matar da experiencia, subir de nivel ofrece pistas al terminar la sala y se puede recuperar munición |
| 5. Run completa | Una partida de principio a fin | Pendiente | Se completan 3 pisos con herrero, objetos y un jefe |
| 6. Contenido | Ampliar lo que ya funciona | Pendiente | Zhex, el resto de evoluciones previstas y la segunda facción son jugables |

## 2. Ahora

### 1. Separar las invulnerabilidades de daño, dash y parry
- **Qué:** cada una con su propio tiempo, y un solo parry contado por ataque. Problema B de [ARCHITECTURE.md](ARCHITECTURE.md), sección 13. También corta el parry hecho justo después de recibir daño.
- **Depende de:** nada. No cambia los tiempos del parry (ver sección 5).
- **Cómo probarla:** con Caela, hacer dash durante su activa: el bloqueo debe durar 3 s. Hacer parry justo después de recibir daño: debe funcionar entero. Hacer un parry a un charco y a un Necromancer: una sola carga por parry.

### 2. Modificadores de estadísticas identificados por origen
- **Qué:** que un efecto no borre ni acumule mal los de otro. Parte del problema C (`XenoPassive` y velocidad de Caela).
- **Depende de:** nada.
- **Cómo probarla:** con Caela, hacer parry durante su activa: la velocidad debe quedarse al 50 % y nunca invertirse. Con Xeno, perder vida y comprobar en el Inspector que su daño cambia por tramos y vuelve al recuperarla.

### 3. Sacar el estado de las habilidades de los ScriptableObjects y limpiar eventos
- **Qué:** estado por jugador y `Deactivate` al destruirlo. Resto del problema C.
- **Depende de:** mejor después de la 2, porque tocan los mismos scripts.
- **Cómo probarla:** el juego aún no recarga la escena, así que hará falta una tecla de prueba. Tras recargar con Blade, un dash debe crear un solo eco. Repetir pasiva y activa con las 4 clases.

## 3. Siguiente

Resto de la fase 1. Las tareas 2 a 4 las añade Claude: no están en la sección 9 de DESIGN.md.

1. Unificar el cálculo de daño repetido en cuatro scripts (problema A de ARCHITECTURE.md).
2. Corregir el robo de vida de Caela: 2,5 % por carga (ARCHITECTURE.md, sección 13, punto 10).
3. Detener las corrutinas de la IA al morir. Un Necromancer muerto aún puede invocar y falsearía el recuento de sala completada.
4. Al cerrar la fase, decidir si se retira `CombatDebug`, que es temporal.

## 4. Más adelante

**Fase 2**
- Muerte del jugador y reinicio.
- HUD de vida, stamina, focus y munición.
- Oleadas de enemigos.
- Sala completada y paso a la siguiente.

**Fase 3**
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
- Zhex: corregir sus fallos y crear assets y prefabs (ARCHITECTURE.md, sección 13, punto 11).
- Más evoluciones.
- Segunda facción.

**Sin fase asignada**
- Regeneración de focus. Propuesta: fase 2, porque ahora Levee, Xeno y Caela gastan todo el focus en un uso.
- Selección de clase.
- Señales visuales antes de los ataques enemigos.
- Doble daño a la estabilidad tras un parry.
- Explosión de Blade: rotura instantánea y daño fijo.
- Revisar el resto de diferencias con el diseño (DESIGN.md, sección 7).
- Cooldown propio del ataque melee del Necromancer.
- Ticks reales en el charco tóxico.
- Fin del dash de Abomination.
- Escalado de nivel duplicado en enemigos.
- Suscripciones de input sin limpiar.
- Otros puntos de mejora (ARCHITECTURE.md, sección 13).

## 5. Decisiones pendientes

| Decisión | Qué bloquea | Detalle |
|---|---|---|
| Aprobar el orden de fases | Empezar la fase 2 | DESIGN.md, sección 9 |
| Cómo se recupera el focus | Regeneración de focus y retirada de cooldowns de activas | DESIGN.md, sección 10, puntos 1 y 5 |
| Ventana y cooldown del parry | Ajustar esos valores, no la tarea 1 | DESIGN.md, sección 10, punto 2 |
| Final de la pasiva de Levee | Corregir su estallido | DESIGN.md, sección 10, punto 3 |
| Qué evoluciones se hacen primero, y sus nombres | Fase 3 | DESIGN.md, secciones 4, 8 y 10, punto 6 |
| Si evolucionar cambia los objetos que aparecen | Objetos de la fase 5 | DESIGN.md, sección 1. Joel quitó la regla de la sección 4 |

## 6. Registro de sesiones

La más reciente arriba. Lo anterior al 22-12-2026 está en `git log`: sus mensajes no permiten saber con seguridad qué se probó ni qué quedaba pendiente.

### 2026-12-22
- **Hecho:** auditoría, los tres documentos al día, alcance aprobado, `OnPlayerHit` y `OnEnemyKilled` corregidos, `CombatDebug`, `TASKS.md` y `CLAUDE.md`.
- **Probado:** Joel probó los eventos en Unity con Levee y Caela: 58 `BIEN`, 0 `MAL`. Xeno y Blade, sin probar.
- **Commits:** `cf76366` (documentos) y `2434890` (eventos). `TASKS.md` y `CLAUDE.md`, pendientes de revisión.
- **Siguiente paso:** tarea 1 de "Ahora", cuando Joel dé el visto bueno.
