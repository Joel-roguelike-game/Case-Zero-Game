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

### 1. Barras de vida y estabilidad de los enemigos (pendiente de probar)
- **Qué:** una barra roja de vida encima del enemigo y, debajo, una muy fina y blanca de estabilidad, como la de maná del LoL. Muestran el valor actual sobre el máximo. Aparecen al golpear al enemigo y se desvanecen tras 3 s sin golpearlo.
- **Depende de:** nada. Es de la fase 2; Joel la adelanta el 23-12-2026.
- **Cómo probarla:** golpear a un enemigo, esperar 3 s y volver a golpearlo. Romper su estabilidad y matarlo.

### 2. Corregir el robo de vida de Caela
- **Qué:** 2,5 % por carga en lugar de 0,025 %. ARCHITECTURE.md, sección 13, punto 10.
- **Depende de:** nada.
- **Cómo probarla:** con cargas y poca vida, golpear a un enemigo: debe curar un 2,5 % de la vida máxima por carga, como mucho una vez por segundo.

### 3. Detener las corrutinas de la IA al morir
- **Qué:** un enemigo muerto no debe seguir actuando. Un Necromancer muerto aún puede invocar y falsearía el recuento de sala completada.
- **Depende de:** nada.
- **Cómo probarla:** matar a un Necromancer mientras canaliza: no debe aparecer ningún enemigo. Matar a un Squishy durante su embestida: debe quedarse quieto.

## 3. Siguiente

Resto de la fase 1. Esta tarea y las 2 y 3 de "Ahora" las añade Claude: no están en la sección 9 de DESIGN.md.

1. Al cerrar la fase, decidir si se retira `CombatDebug`, que es temporal.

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
- Relleno de la estabilidad rota: el diseño dice que se rellena durante los 5 s (DESIGN.md, sección 2) y el código la deja a 0 y la restaura de golpe al final. Se nota en la barra blanca. Decidir cuál se queda.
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
| Aprobar el orden de fases | Empezar la fase 2 | DESIGN.md, sección 9 |
| Cómo se recupera el focus | Regeneración de focus y retirada de cooldowns de activas | DESIGN.md, sección 10, puntos 1 y 5 |
| Ventana y cooldown del parry | Ajustar esos valores | DESIGN.md, sección 10, punto 2 |
| Final de la pasiva de Levee | Corregir su estallido | DESIGN.md, sección 10, punto 3 |
| Qué evoluciones se hacen primero, y sus nombres | Fase 3 | DESIGN.md, secciones 4, 8 y 10, punto 6 |
| Si evolucionar cambia los objetos que aparecen | Objetos de la fase 5 | DESIGN.md, sección 1. Joel quitó la regla de la sección 4 |

## 6. Registro de sesiones

La más reciente arriba. Lo anterior al 22-12-2026 está en `git log`: sus mensajes no permiten saber con seguridad qué se probó ni qué quedaba pendiente.

### 2026-12-23
- **Hecho:** invulnerabilidades separadas, modificadores de estadísticas por origen y limpieza de habilidades al recargar y cálculo de daño unificado. Con esto quedan resueltos los problemas A, B y C.
- **Probado:** Joel probó las cuatro en Unity, sin `MAL`; los modificadores y la limpieza, con las 4 clases. No se probó el ataque continuo del Necromancer: en la escena tiene `meleeRange` 0.
- **Commits:** `c76366a` (TASKS y CLAUDE), `2ec4442` (invulnerabilidades), `491b225` (modificadores) `76b8370` (limpieza) y `f3be82f` (cálculo de daño). `Joel` fusionada en `develop`.
- **Siguiente paso:** probar las barras de vida y estabilidad (programadas, sin commit); después, robo de vida de Caela.

### 2026-12-22
- **Hecho:** auditoría, los tres documentos al día, alcance aprobado, `OnPlayerHit` y `OnEnemyKilled` corregidos, `CombatDebug`, `TASKS.md` y `CLAUDE.md`.
- **Probado:** Joel probó los eventos en Unity con Levee y Caela: 58 `BIEN`, 0 `MAL`. Xeno y Blade, sin probar.
- **Commits:** `cf76366` (documentos) y `2434890` (eventos). `TASKS.md` y `CLAUDE.md`, en `c76366a`.
- **Siguiente paso:** tarea 1 de "Ahora", cuando Joel dé el visto bueno.
