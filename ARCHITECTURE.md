# ARCHITECTURE.md

## 1. Arquitectura general

Proyecto Unity 2D desarrollado en C#.

La arquitectura está organizada en sistemas independientes que se comunican mediante referencias a componentes, llamadas a métodos y ScriptableObjects.

Principales bloques:

- Cámara.
- Input.
- Movimiento del jugador.
- Estadísticas.
- Vida e invulnerabilidad.
- Combate del jugador.
- Cálculo de daño.
- Combate de enemigos.
- Inteligencia artificial.
- Feedback visual.

---

## 2. Cámara

### CameraFollow

Responsabilidades:
- Seguir al jugador mediante LateUpdate.
- Utilizar cámara ortográfica.
- Restringir la posición mediante los límites de un BoxCollider2D.
- Aplicar padding configurable.

Referencias:
- Transform del jugador.
- BoxCollider2D de la sala.

---

## 3. Estadísticas del jugador

### PlayerStats

Contenedor central de estadísticas runtime.

Carga los valores desde SOPlayerClass.

Estadísticas:
- maxHP
- maxStamina
- caCDmg
- distDmg
- critChance
- critDamage
- moveSpeed
- atkSpeedCaC
- atkSpeedDist
- actualAmmo
- parryMultiplier
- stabilityMultiplier
- dodgeSpeed
- staminaRegen
- hpRegen
- lifestealPercent
- lifestealFlat
- caCRange

También contiene:
- level
- xP
- currentHp
- gold
- currentStamina

### StatValue

Struct serializable con:
- Base: valor original.
- Current: valor runtime modificable.

Permite implementar buffs y modificaciones sin perder el valor base.

### SOPlayerClass

ScriptableObject que define:
- Armas iniciales.
- Estadísticas base.
- Modificadores.
- Nivel inicial.
- XP y oro.
- Prefab de pasiva.

### SOClassPassive

Clase abstracta para pasivas de personaje.

Método:
- Activar(PlayerStats stats).

Actualmente existe la estructura base, pero no un sistema completo de activación y gestión de pasivas.

---

## 4. Input

### PlayerInputController

Utiliza PlayerInputActions, generado mediante Unity Input System.

Centraliza:
- Move
- Dodge
- Parry
- MeleeAttack
- RangedAttack
- InGameMenu

Expone valores y estados de input para otros componentes.

Los ataques se leen de forma continua para permitir mantener pulsado el botón.

---

## 5. Movimiento y habilidades defensivas

### PlayerMovement

Utiliza Rigidbody2D.

Responsabilidades:
- Movimiento mediante MoveInput.
- Restricción a los límites de la sala.
- Dash.
- Parry.
- Cooldowns.

### Dash

Flujo:

1. Se recibe el input Dodge.
2. Se comprueba que el dash esté disponible.
3. Se obtiene la dirección del movimiento.
4. Se activa isDashing.
5. Se activa la invulnerabilidad mediante PlayerHealth.
6. Se aplica velocidad multiplicada.
7. Finaliza el dash.
8. Se aplica cooldown.

### Parry

Flujo:

1. Se recibe el input Parry.
2. Se comprueba disponibilidad.
3. Se activa isParrying.
4. Se reduce temporalmente la velocidad del jugador.
5. PlayerHealth activa una ventana de invulnerabilidad de 0.15 segundos.
6. Se recupera la velocidad.
7. Se aplica cooldown.

### PlayerHealth

Controla:
- Vida del jugador.
- Invulnerabilidad.
- Parpadeo.
- Feedback visual.
- Interacción con parry.

Estados:
- invulnerable
- parryInvulActive
- dashInvulActive

Cuando recibe daño durante una ventana de parry:
- Ignora el daño.
- Marca al enemigo mediante EnemyCombat.SetParryAffected().
- Activa SlowMotionController.

---

## 6. Combate del jugador

### WeaponHandler

Controla los ataques del jugador.

Responsabilidades:
- Obtener dirección del ratón.
- Gestionar cadencia.
- Ejecutar ataques melee y ranged.
- Gestionar munición.
- Aplicar spread.
- Instanciar prefabs.

La cadencia se calcula mediante:

Melee:
1 / (weaponMelee.attackSpeed * atkSpeedCaC.Current)

Ranged:
1 / (weaponRanged.attackSpeed * atkSpeedDist.Current)

### SOWeapon

ScriptableObject de armas.

Contiene:
- weaponName
- category
- isEvolution
- damagePercent
- flatDamage
- stabilityBreak
- attackSpeed
- maxAmmo
- weaponPrefab
- evolveOptionA
- evolveOptionB
- componentA
- componentB
- evolutionPassivePrefab

Categorías:
- Melee
- Ranged

### MeleeSlash

Hitbox temporal de ataque cuerpo a cuerpo.

Responsabilidades:
- Orientarse hacia el ratón.
- Escalar según caCRange.
- Posicionarse desde el borde del collider del jugador.
- Detectar un enemigo.
- Calcular daño.
- Enviar el resultado a EnemyCombat.

Solo puede golpear una vez por instancia.

### Projectile

Proyectil del jugador.

Responsabilidades:
- Movimiento lineal.
- Tiempo de vida.
- Detección de enemigos.
- Cálculo de daño.
- Destrucción tras impacto.

### Armas especiales

Escopeta:
- Dispara cinco proyectiles.
- Aplica spread de 45 grados.

Ballesta y rifle:
- Spread de 0 grados.

Otras armas:
- Spread configurable según nombre del arma.

---

## 7. Sistema de daño

### DamageCalculator

Clase estática compartida por melee y ranged.

Método:
CalculatePlayerDamage()

Parámetros:
- flat
- percent
- playerDamage
- critChance
- critMult
- isParry
- parryMult
- stabilityBroken
- stabilityMult

Cálculo:

baseDamage = flat + ((percent / 100) * playerDamage)

critMultiplier:
- Si es crítico: critMult / 100.
- Si no: 1.

extraMultiplier:
- Máximo entre multiplicador de parry y multiplicador de rotura.
- Si ninguno está activo: 1.

finalDamage = baseDamage * critMultiplier * extraMultiplier

Devuelve DamageResult:
- damage
- isCrit

IMPORTANTE:
Los multiplicadores de parry y rotura NO se acumulan entre sí. Se utiliza únicamente el mayor.

---

## 8. Combate y vida de enemigos

### EnemyStats

Contiene:
- level
- baseHealth
- baseDamage
- baseStability
- moveSpeed
- currentHealth
- currentStability
- stabilityBroken

Escalado por nivel:

Vida:
1 + (level - 1) * 0.3

Daño:
1 + (level - 1) * 0.25

Estabilidad:
1 + (level - 1) * 0.2

### EnemyCombat

Centraliza:
- Recepción de daño.
- Rotura de estabilidad.
- Daño por contacto.
- Cooldown de contacto.
- Estado de parry.
- Textos de daño.

ReceiveHit():

1. Comprueba que el enemigo no esté muerto.
2. Reduce estabilidad.
3. Comprueba si se ha roto.
4. Aplica daño mediante EnemyHealth.
5. Genera o acumula DamageText.

Parry:
- SetParryAffected(): marca el enemigo.
- ConsumeParryAffected(): consume la marca en el siguiente golpe del jugador.

Daño de contacto:
- OnTriggerStay2D.
- Aplica baseDamage al jugador.
- Tiene cooldown configurable.

### EnemyHealth

Controla vida y muerte.

Al morir:
1. Marca isDead.
2. Detiene sus coroutines.
3. Desactiva los demás MonoBehaviour del enemigo.
4. Detiene Rigidbody2D.
5. Desactiva colliders.
6. Ejecuta un fade de tres segundos.
7. Destruye el GameObject.

---

## 9. Inteligencia artificial de enemigos

Cada tipo de enemigo tiene su propio script de comportamiento.

### EnemyMovement — Bruiser

- Persigue constantemente al jugador.
- Utiliza moveSpeed.
- El daño de contacto lo gestiona EnemyCombat.

### EnemyShooterAI — Shooter

- Se acerca al jugador.
- Se detiene a stopDistance.
- Dispara periódicamente.
- Utiliza EnemyProjectile.

### EnemyProjectile

- Movimiento lineal.
- Daño al jugador.
- Destrucción al impactar o alcanzar lifetime.

### EnemySquishyAI — Squishy

- Persigue al jugador.
- Entra en rango de ataque.
- Espera chargeTime.
- Ejecuta dash hacia el jugador.
- Al impactar aplica daño.
- Activa cooldown post-impacto.

### EnemyTrapperAI — Trapper

- Persigue constantemente al jugador.
- Genera charcos tóxicos periódicamente.
- Transfiere baseDamage al charco.

### ToxicPuddle

- Zona de daño persistente.
- Aplica daño al jugador mediante OnTriggerStay2D.
- Se destruye al terminar lifetime.

### EnemyNecromancerAI — Necromancer

- Mantiene una distancia de combate.
- Si el jugador está lejos, canaliza una invocación.
- Invoca dos Bruisers.
- Hereda el nivel del Necromancer.
- Si el jugador se acerca, cancela coroutines y ejecuta ataque melee.

### EnemyAbominationAI — Abomination

Dos ataques:

1. Dash:
   - Espera chargeTime.
   - Calcula dirección hacia el jugador.
   - Aplica velocidad multiplicada.
   - Se detiene al tocar MapBoundary.

2. AOE:
   - Instancia indicador visual.
   - Escala el indicador según aoeRadius.
   - Parpadea en rojo durante la carga.
   - Detecta jugadores mediante OverlapCircleAll.
   - Aplica baseDamage.

Alterna aleatoriamente ambos ataques y utiliza attackCooldown.

---

## 10. Feedback visual

### DamageTextSpawner

Singleton que instancia textos de daño.

### DamageText

Responsabilidades:
- Mostrar daño acumulado.
- Color blanco para daño normal.
- Color amarillo para crítico.
- Escala configurable.
- Reinicio del lifetime al acumular daño.
- Posicionamiento en el mundo.

### SODamageTextConfig

ScriptableObject con:
- normalColor
- normalScale
- critColor
- critScale
- floatSpeed
- lifeTime

### SlowMotionController

Singleton persistente mediante DontDestroyOnLoad.

Durante un parry exitoso:
- Reduce Time.timeScale.
- Ajusta Time.fixedDeltaTime.
- Restaura el tiempo normal después de duration.

---

## 11. Flujo completo del combate

### Ataque del jugador

1. WeaponHandler detecta input.
2. Calcula dirección hacia el ratón.
3. Instancia MeleeSlash o Projectile.
4. El ataque detecta un enemigo.
5. Comprueba si el enemigo está muerto.
6. Consume el estado de parry si existe.
7. DamageCalculator calcula el daño.
8. EnemyCombat.ReceiveHit recibe DamageResult.
9. Se reduce estabilidad.
10. EnemyHealth recibe el daño.
11. DamageText muestra o acumula el daño.

### Parry exitoso

1. PlayerMovement inicia parry.
2. PlayerHealth activa invulnerabilidad especial.
3. El enemigo intenta causar daño.
4. PlayerHealth ignora el daño.
5. EnemyCombat queda marcado como afectado por parry.
6. SlowMotionController activa cámara lenta.
7. El siguiente ataque del jugador consume la marca.
8. DamageCalculator aplica el multiplicador de parry si corresponde.

### Muerte del enemigo

1. EnemyHealth detecta vida <= 0.
2. Desactiva IA y combate.
3. Detiene movimiento y colisiones.
4. Ejecuta fade.
5. Destruye el enemigo.

---

## 12. Deuda técnica y problemas conocidos

Los siguientes puntos deben revisarse antes de ampliar los sistemas.

### Críticos / posibles bugs

1. **Regeneración de estabilidad incompleta**
   - EnemyCombat tiene RegenerateStability(), pero no existe una llamada que inicie stabilityRoutine.
   - stabilityRegenDelay está configurado, pero actualmente no se utiliza.

2. **Multiplicadores de daño**
   - CalculatePlayerDamage utiliza el mayor multiplicador entre parry y rotura.
   - El parámetro playerStabilityMultiplier de ReceiveHit no se utiliza.
   - Comprobar si el comportamiento deseado es elegir el mayor o permitir acumulación.

3. **DamageCalculator**
   - Random.Range(0f, 100f) <= critChance puede producir una pequeña desviación en la probabilidad.
   - Conviene definir explícitamente el comportamiento para 0 % y 100 %.

4. **EnemyNecromancerAI**
   - MeleeAttack se ejecuta en cada Update mientras el jugador está en rango.
   - Puede aplicar daño excesivamente rápido.
   - Necesita cooldown o una rutina de ataque.

5. **ToxicPuddle**
   - OnTriggerStay2D aplica daño cada frame.
   - tickInterval existe, pero no se utiliza.
   - Necesita un temporizador real para controlar ticks.

6. **EnemySquishyAI**
   - No comprueba EnemyHealth.isDead.
   - Puede seguir ejecutando lógica si no se desactiva correctamente.
   - Revisar gestión del estado de dash y colisiones.

7. **EnemyAbominationAI**
   - DashAttack activa isDashing, pero no tiene una condición interna para detenerlo tras alcanzar al jugador.
   - El comportamiento de movimiento depende de colisiones con MapBoundary.
   - Revisar limpieza de Rigidbody y estado de ataque.
   - La referencia a SpriteRenderer debería comprobarse antes de utilizarla.

8. **EnemyStats**
   - ApplyLevelScaling modifica directamente las estadísticas base.
   - Si se llama varias veces sobre la misma instancia, puede acumular escalado.
   - InitializeFromLevel debe evitar escalados duplicados.

9. **PlayerInputController**
   - Los callbacks lambda se registran en OnEnable sin desuscribirse individualmente.
   - Revisar suscripciones si el componente se habilita y deshabilita repetidamente.

10. **SlowMotionController**
    - Restaura Time.timeScale a 1 y fixedDeltaTime a 0.02.
    - Puede interferir con otros sistemas que utilicen modificaciones globales de tiempo.

### Otros puntos de mejora

- DamageTextConfig contiene damageTextPrefab, pero DamageTextSpawner utiliza una referencia independiente al prefab.
- floatSpeed está definido, pero DamageText no implementa movimiento vertical.
- DamageTextSpawner no comprueba referencias nulas.
- PlayerMovement obtiene referencias mediante GetComponent sin validar todas ellas.
- Las búsquedas del jugador mediante FindGameObjectWithTag deberían gestionar la ausencia del jugador.
- WeaponHandler depende de Mouse.current y Camera.main.
- El movimiento de varios enemigos modifica transform.position directamente en lugar de utilizar Rigidbody2D.
- Las estadísticas de regeneración, robo de vida y stamina todavía no tienen un sistema funcional completo.
- No existe todavía una arquitectura completa de oleadas, recompensas y progresión.

---

## 13. Reglas para futuras modificaciones

- No duplicar el cálculo de daño fuera de DamageCalculator.
- No implementar daño directo al enemigo ignorando EnemyCombat.
- No modificar vida del jugador fuera de PlayerHealth salvo inicialización.
- No modificar estadísticas base para aplicar buffs runtime.
- Mantener los ScriptableObjects como configuración de datos.
- Mantener las IA separadas por tipo de enemigo.
- Comprobar referencias nulas y estados de muerte.
- Evitar aplicar daño directamente cada frame.
- Respetar los cooldowns existentes.
- Mantener compatibilidad entre parry, estabilidad y DamageCalculator.
- Revisar las dependencias antes de refactorizar.
- No asumir que los sistemas parcialmente preparados están terminados.