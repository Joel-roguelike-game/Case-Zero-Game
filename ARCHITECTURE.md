# ARCHITECTURE.md

## 1. Arquitectura general

Proyecto Unity 2D desarrollado en C#.

La arquitectura está organizada en sistemas independientes que se comunican mediante referencias a componentes, llamadas a métodos, eventos estáticos (CombatEvents) y ScriptableObjects.

Principales bloques:

- Cámara.
- Input.
- Movimiento del jugador.
- Estadísticas.
- Vida e invulnerabilidad.
- Combate del jugador.
- Cálculo de daño.
- Clases y habilidades.
- Eventos de combate.
- Daño en el tiempo (DoT).
- Combate de enemigos.
- Inteligencia artificial.
- Salas y run.
- Feedback visual.

---

## 2. Cámara

### CameraFollow

Archivo: Camera/PlayerFollow.cs (el nombre no coincide con la clase).

Responsabilidades:
- Seguir al jugador mediante LateUpdate.
- Utilizar cámara ortográfica.
- Restringir la posición mediante los límites de un BoxCollider2D, que mira en cada frame: cambian con cada sala.
- Aplicar padding configurable.
- Adaptar el zoom a la ventana en cada frame (FitToScreen).

Zoom según la proporción de la ventana:
- 16:9 (referenceAspect): el tamaño configurado en la cámara.
- Más ancha: misma altura visible y más ancho.
- Más estrecha: mismo ancho visible y más altura.
- Si la vista supera la sala más el padding, se acerca hasta caber. Nunca hay franjas ni se ve el exterior, siempre que la imagen de la sala cubra el padding.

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
- currentAmmo
- maxAmmo (declarado, sin uso)
- parryMultiplier
- stabilityMultiplier
- dodgeSpeed
- staminaRegen
- hpRegen
- lifestealPercent
- lifestealFlat
- caCRange
- allDamage (multiplica todo el daño; 1 sin mejoras)
- maxFocus
- focusRegen (sin efecto: su Update está comentado)

También contiene:
- level
- xP
- PendingClues (pistas sin elegir)
- PassiveUpgrades y ActiveUpgrades (pistas clave elegidas de cada habilidad, de 0 a 4)
- currentHp
- gold
- currentStamina
- currentFocus
- classPassive y classActive

Además gestiona:
- LoadClass(): limpia las habilidades de la clase anterior, carga estadísticas y armas y activa la nueva pasiva.
- GainXp(): suma experiencia y sube los niveles que correspondan. Cada uno llama a ApplyLevel(), que cambia la Base de vida y daños, y deja una pista en PendingClues.
- Potions, Items y Effects: los PlayerPotions, PlayerItems y PlayerEffects que crea en Awake.
- ApplyClue() y GetStat(StatType): aplican una pista y dan la estadística que mejora. GetStat() lo usan también los objetos.
- ApplyKeyClue() y CanUpgrade(): dan la siguiente pista clave de la pasiva o de la activa, y dicen si queda alguna.
- ConsumeStamina() y ConsumeFocus(). Este lanza OnActiveUsed: solo gastan focus las activas.
- RestoreFocus(): cantidad exacta, sin la ganancia de focus.
- GainFocus() y GainAmmo(): no pasan del máximo. El de munición es weaponRanged.maxAmmo; si ya está llena, GainAmmo() devuelve false.
- RegenerateStamina(): suma staminaRegen cada 0,1 s si el jugador no ataca, no hace dash ni parry.
- TryActivate(): lanza la habilidad activa, salvo mientras se bebe una poción.
- Cooldowns de activas y pasivas. ActiveCooldownLeft da los segundos que le quedan a la activa.
- OnDestroy(): limpia las habilidades de la clase actual.

### StatValue

Clase serializable (archivo SStatValue.cs) con:
- Base: valor original.
- FlatBonus y PercentBonus: totales de los modificadores activos. Se ven en el Inspector, pero no se cambian directamente.
- Current: resultado final.

Current = (Base + FlatBonus) * max(0, 1 + PercentBonus)

Cada modificador pertenece a un origen (el efecto que lo aplica):
- SetFlat(origen, valor) y SetPercent(origen, valor): añaden el modificador o sustituyen el anterior del mismo origen.
- SetFixed(origen, valor): fija el resultado e ignora los demás modificadores mientras dure (el Ritual de Zhex, que lo deja quieto).
- RemoveModifiers(origen): quita solo lo que aplicó ese origen.
- SetBase(valor): cambia la Base y conserva los modificadores. Solo lo usa la subida de nivel.
- Preview(plano, porcentaje): cuánto valdría Current con ese modificador de más, sin aplicarlo.

Las pasivas y el parry usan `this` como origen. La activa de Blade crea uno por lanzamiento, para no pisarse a sí misma.

### SOPlayerClass

ScriptableObject que define:
- Armas iniciales.
- Estadísticas base.
- Modificadores.
- Nivel inicial.
- XP y oro.
- Focus máximo.
- Munición inicial (actualAmmo).
- ScriptableObject de pasiva (passive) y de activa (active).

Los assets están en Resources/Classes. GameMenu ofrece todos los que haya en esa carpeta.

### Niveles y pistas: SOProgression, Clue y ClueScreen

Están en la carpeta Progression.
- **SOProgression:** todos los números de la progresión, en Resources/Progression: nivel de enemigos y jefes por piso, su escalado, experiencia por nivel, vida y daño del jugador a cada nivel (GetPlayerHealthMultiplier y GetPlayerDamageMultiplier), rarezas y valores de las pistas, rareza de los objetos por piso (GetItemChance) y requisitos del herrero (GetEvolutionsAllowed). SOProgression.Current lo da desde cualquier sitio. Con scaleEnemies desactivado, todos los enemigos son de nivel 1.
- **Clue:** una pista ya sorteada. Roll(nivel) saca las de una elección. El propio objeto es el origen de su modificador en StatValue, así que dos iguales se suman.
- **ClueScreen:** dibuja las cartas y el botón de cambiarlas. La abre GameMenu.
- **Cambiar las cartas:** GameMenu.RerollClues() llama a PlayerStats.PayReroll(), que cobra RerollCost y lo encarece, y vuelve a sortear la misma elección. ApplyClue() y LoadClass() devuelven el precio al inicial (rerollCost y rerollCostGrowth en SOProgression).

Recorrido: OnEnemyKilled -> RunManager llama a GainXp() -> el nivel desde el que se sube entra en PendingClues -> Cleared -> RunManager.ChooseClues() espera clueDelay y a que no haya otro menú -> GameMenu.OpenClues() ofrece una elección por cada pendiente -> OpenDoors().

LoadClass() borra niveles y pistas. Una estadística nueva en las pistas necesita su valor en StatType, siempre al final porque los assets guardan su número, su línea en PlayerStats.GetStat(), sus tramos en SOProgression y un icono con el mismo nombre en Resources/StatIcons.

### Pistas clave: KeyClueScreen y GetUpgrades

- Van siempre en orden, así que basta con un número por habilidad: PassiveUpgrades y ActiveUpgrades, en PlayerStats. LoadClass() los pone a 0.
- Cada habilidad pregunta cuántas tiene justo cuando usa el valor, como stats.PassiveUpgrades >= 2 ? upgradedWound : woundPercent. Los valores mejorados son campos suyos, bajo "Pistas clave" en el Inspector. No se cambia el ScriptableObject: la mejora seguiría puesta en la run siguiente.
- GetUpgrades() da los 4 textos, escritos a partir de esos campos. null es una mejora por diseñar: el panel la enseña, pero no se puede elegir.
- Lo que hay que cambiar una sola vez va en SOClassActive.OnUpgraded(), como el focus máximo de Blade.
- El coste puede cambiar: se lee con GetFocusCost(stats), no con focusCost. Lo usan el HUD y las activas.
- **KeyClueScreen:** dibuja las 8 y solo deja pulsar la siguiente de cada lado.

Recorrido: Cleared -> RunManager.ChooseClues() -> GameMenu.OpenClues(), que sigue al momento si no hay pistas de nivel -> RunManager.ChooseKeyClue() -> si HasKeyClue, GameMenu.OpenKeyClue() -> OpenDoors(). keyClueFloor evita que un piso la dé dos veces.

### Objetos: SOItem, PlayerItems y PlayerEffects

Carpeta Items. Lista y reglas en DESIGN.md, sección 5.
- **SOItem:** nombre, build, rareza y estadísticas. Los assets están en Resources/Items. Roll() sortea uno que el jugador no lleve, para los maletines y el vendedor. Lo que se lleva es siempre una copia (CreateCopy), que puede guardar estado, como "gastado", sin tocar el asset.
- **Pasivas:** clases hijas de SOItem en Items/Passives, una por mecánica y no por objeto. Escriben PassiveText a partir de sus campos y solo los métodos que necesitan: Tick, OnHit, OnKill, OnDash, PreventDeath...
- **PlayerItems:** los 6 huecos. Es el único suscrito a CombatEvents, y se lo cuenta a cada objeto. También responde al combate: GetDamageMultiplier(), TryPreventDeath() y ExtraBrokenTime. Version sube con cada cambio, para la interfaz.
- **Orígenes de los modificadores:** las estadísticas usan el propio objeto; las mejoras de su pasiva, bonus (SetBonus y AddTimedBonus). Unequip() quita los dos y los que haya creado aparte.
- **PlayerEffects** (carpeta Player): mejoras y penalizaciones con duración que se ven en el HUD. Add(origen, icono, duración, esPositiva, alAcabar) añade o renueva una. Las activas y pasivas de clase, las pociones y los objetos avisan aquí; el modificador lo pone cada uno.
- PlayerDecoy es la copia de Máscara de Liar, y FadingVisual (carpeta Damage), los círculos y líneas que se desvanecen.

Para añadir un objeto: Create > Items > Item en Resources/Items y, si necesita una pasiva nueva, una clase hija de SOItem. LoadClass() los vacía.

### SOClassPassive

ScriptableObject abstracto para pasivas de personaje.

Métodos:
- Activate(PlayerStats stats).
- Deactivate(PlayerStats stats).
- GetMeter(PlayerStats stats): opcional. Devuelve un ClassMeter con lo que muestra la barra de la pasiva: nombre, valor, máximo, color y, si procede, segundos. Sin valor, no hay barra.

### SOClassActive

ScriptableObject abstracto para activas.
- focusCost.
- DisplayName y Description: textos de la ficha, por clave (Texts). La pasiva tiene los mismos.
- cooldown: segundos desde que se usa. Cada activa comprueba IsActiveReady() y, tras gastar el focus, llama a SetActiveCooldown(this, cooldown).
- Activar(PlayerStats stats).
- Deactivate(PlayerStats stats): opcional. Lo usan LeveeActive, XenoActive, CaelaActive y ZhexActive.
- CanStop(PlayerStats stats): opcional. Si pulsar otra vez la termina, como la de Xeno. PlayerHUD muestra entonces "Terminar".
- GetMissing(PlayerStats stats): opcional. Lo que falta para usarla, aparte de focus y cooldown, como el Ímpetu de Caela. PlayerHUD muestra "Falta ...".

PlayerStats llama a Deactivate de la activa y de la pasiva, detiene sus corrutinas y reinicia sus cooldowns al cambiar de clase y al destruir al jugador. El estado de una habilidad se guarda por jugador en un diccionario y se borra en Deactivate.

Las habilidades concretas se describen en la sección 12.

---

## 4. Input

### ControlBindings

Clase estática con las teclas del jugador. Las de fábrica están en PlayerInput.inputactions; los cambios se guardan en PlayerPrefs ("Controls.X") y se aplican encima con ApplyBindingOverride. PlayerInputController la llama en Awake (Register), porque cada recarga de la escena crea controles nuevos. Set() intercambia las teclas si la nueva ya se usa. GetKeyName() da el nombre para la interfaz, y Version sube con cada cambio, también de idioma, para que PlayerHUD, StatsPanel e Interactable vuelvan a escribirlo.

### PlayerInputController

Utiliza PlayerInputActions, generado mediante Unity Input System.

Centraliza:
- Move
- Dodge
- Parry
- MeleeAttack
- RangedAttack
- Ability: llama a PlayerStats.TryActivate()
- Potion (Q): PotionPressed es true solo en el frame en que se pulsa. La lee PlayerPotions
- Interact (Espacio): InteractPressed es true solo en el frame en que se pulsa. La lee Interactable
- InGameMenu (Escape): la lee GameMenu para la pausa

SetInputActive() activa o bloquea solo el mapa Gameplay. El mapa Ui queda activo, para que Escape responda también en los menús.

Expone valores y estados de input para otros componentes.

Los ataques se leen de forma continua para permitir mantener pulsado el botón.

---

## 5. Movimiento y habilidades defensivas

### PlayerMovement

Utiliza Rigidbody2D.

Responsabilidades:
- Movimiento mediante MoveInput, a WalkSpeed: moveSpeed por WeaponHandler.MoveMultiplier.
- Restricción a los límites de la sala.
- Dash.
- Parry.
- Cooldowns.

### Dash

Flujo:

1. Se recibe el input Dodge.
2. Se comprueba que el dash esté disponible y se consumen 20 de stamina.
3. Se obtiene la dirección del movimiento.
4. Se activa isDashing.
5. Se activa la invulnerabilidad mediante PlayerHealth (dashInvulnerability, 0,5 s) y se lanza OnDash.
6. Se aplica velocidad multiplicada.
7. Finaliza el dash.
8. Se aplica el cooldown común: dashCooldown (1 s) / dodgeSpeed.Current.

### Parry

Flujo:

1. Se recibe el input Parry.
2. Se comprueba disponibilidad y se consumen 30 de stamina (parryStaminaCost).
3. Se activa isParrying.
4. Se reduce la velocidad del jugador un 80 % durante 0,15 s.
5. PlayerHealth activa una ventana de invulnerabilidad de 0,3 s (parryInvulnerability).
6. Se recupera la velocidad.
7. Se aplica el cooldown común: parryCooldown (1 s). ShortenParryCooldown() la acorta con la espera ya en marcha: lo usa Caela tras un parry con éxito.

Dash libre: al contar un parry, PlayerHealth llama a GrantFreeDash(). Mientras SlowMotionController.IsActive, TryDash() no mira defenseReady ni isParrying, y DashRoutine() no toca defenseReady. Antes de salir termina con el parry (EndParryStance() y EndParryInvulnerability()) y con la cámara lenta (Cancel()). Como el parry ya no bloquea nada, no puede dar otro.

Dash y parry comparten defenseReady: mientras dura el cooldown de uno, tampoco se puede usar el otro. Cuenta desde que termina la acción. TryDash() y TryParry() devuelven si la acción ha empezado.

### PlayerPotions

Pociones del jugador. La crea PlayerStats, así que no está en el prefab: los valores se cambian en el script.
- TryDrink(): gasta una y empieza a beber. Devuelve false si no puede.
- IsDrinking: la consultan WeaponHandler.CanAttack, PlayerMovement.TryParry y PlayerStats.TryActivate para no actuar. La lentitud es un modificador de moveSpeed.
- Al terminar de beber, otra corrutina cura con PlayerHealth.Heal() un poco en cada frame.
- Refill(): la llaman Doctor y LoadClass().
- Cancel(): corta la bebida y la cura. La llama DeactivateClass(), al morir y al cambiar de clase.

### PlayerHealth

Controla:
- Vida del jugador.
- Invulnerabilidad.
- Parpadeo.
- Feedback visual.
- Interacción con parry.
- Regeneración de vida: hpRegen cada segundo, si ha pasado 1 s sin recibir daño.
- Robo de vida: TryApplyLifesteal(), con cooldown de 1 s. Un golpe sin robo de vida no lo gasta. lifestealPercent va en porcentaje (2.5 = 2,5 %).

Al perder vida lanza OnPlayerDamaged, con el daño recibido. Si llega a 0, antes pregunta a PlayerItems.TryPreventDeath().

Muerte (Die), al llegar a 0 de vida:
1. Marca IsDead: ya no recibe daño ni curación.
2. Detiene las habilidades (PlayerStats.DeactivateClass) y bloquea los controles (PlayerInputController.SetInputActive).
3. Detiene las corrutinas de PlayerMovement y lo desactiva junto con WeaponHandler, el movimiento y el collider.
4. Cancela la cámara lenta.
5. Lanza CombatEvents.OnPlayerDeath. GameMenu muestra la pantalla de muerte.

Estados: damageInvulUntil, dashInvulUntil, parryInvulUntil y skillInvulUntil guardan cuándo termina cada invulnerabilidad. Son independientes: ninguna corta otra, y volver a activar una nunca la acorta.

Al recibir un ataque, TakeDamage comprueba en este orden:
1. Parry activo: bloquea el ataque y cuenta el parry, aunque también haya dash o invulnerabilidad por daño.
2. Otra invulnerabilidad activa (daño, dash o habilidad): ignora el ataque.
3. Ninguna: aplica el daño.

Cada ataque cuenta una sola vez por parry. Un proyectil se identifica por sí mismo; el resto de ataques, por su enemigo. Con el mismo parry aún activo, el mismo enemigo vuelve a contar a los 0,9 s (parryRepeatInterval). EndParryInvulnerability() lo corta antes: lo usa la Represalia de Caela.

TakeDamage() devuelve si ha quitado vida. El tirón de Nhoi lo usa para no atraer a quien lo evita.

Cuando cuenta un parry:
- Marca y aturde al enemigo mediante EnemyCombat.SetParryAffected().
- Lanza CombatEvents.OnParrySuccess, con el enemigo.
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
- Aplicar spread y gestionar la precisión.
- Crear y destruir la pasiva de cada arma evolucionada (RefreshPassives).
- Instanciar prefabs.
- Lanzar OnPlayerAttack en melee (en ranged lo lanza Projectile).

TryMelee() y TryShoot() comprueban cadencia, stamina o munición y atacan; devuelven false si no pueden. Strike() da un golpe sin comprobar nada: lo usan las pasivas.

Cada golpe o disparo frena al andar: MoveMultiplier vale 1 - attackMoveSlow (0,2) durante attackSlowTime (0,5 s). No es un modificador de moveSpeed, para que no lo noten el dash, el panel de estadísticas ni las pasivas que la miran.

Cada ataque melee consume 15 / weaponMelee.attackSpeed de stamina (GetMeleeStaminaCost), al empezar. La munición inicial viene de SOPlayerClass.actualAmmo. SOWeapon.maxAmmo es el máximo al recogerla.

La cadencia se calcula mediante:

Melee:
1 / (weaponMelee.attackSpeed * atkSpeedCaC.Current)

Ranged:
1 / (weaponRanged.attackSpeed * atkSpeedDist.Current)

La pasiva puede cambiar attackSpeed en las armas a distancia (Fusil automático).

Precisión (accuracyLoss, de 0 a 1):
- La apertura del disparo es Lerp(minSpread, maxSpread, accuracyLoss).
- Cada disparo suma 1 / shotsToMaxSpread.
- Empieza a recuperarse 0,15 s después de que el arma pueda volver a disparar, y tarda spreadRecoveryTime en recuperarse del todo.
- Cambiar de arma a distancia la reinicia.

### SOWeapon

ScriptableObject de armas.

Contiene:
- DisplayName (por clave, Texts)
- category
- isEvolution
- damagePercent
- flatDamage
- stabilityBreak
- attackSpeed
- maxAmmo
- pellets: proyectiles por disparo
- meleeShape (Cone o Thrust), meleeAngle, meleeWidth y meleeReach (armas melee)
- minSpread, maxSpread, shotsToMaxSpread y spreadRecoveryTime (armas a distancia)
- weaponPrefab
- evolveOptionA
- evolveOptionB
- componentA
- componentB
- evolveOptionA y evolveOptionB: las dos evoluciones de un arma base. Las ofrece el herrero.
- evolutionPassivePrefab: prefab con el WeaponPassive de la evolución

Categorías:
- Melee
- Ranged

### WeaponPassive

Base abstracta de las pasivas de las evoluciones (carpeta Weapons/Passives). Cada una está en un prefab de Prefabs/WeaponPassives, donde se ajustan sus números. WeaponHandler crea una copia como hija del jugador al cambiar el arma, y la destruye al quitarla o al morir.

Details es el texto que se lee en el herrero. Se pide al prefab, sin equipar: solo puede usar los campos de la pasiva.

| Método | Cuándo se llama | Quién lo usa |
|---|---|---|
| BlocksAttacks | Antes de cada ataque | Katana, Claymore |
| BlocksStaminaRegen | En cada frame, antes de recuperar stamina | Claymore |
| StartAttack() | Al atacar cuerpo a cuerpo. Con true, sustituye al golpe normal | Katana, Claymore, Guadaña |
| PrepareHit(MeleeHit) | Antes de cada golpe, también de los ecos | Alabarda, Chakrams |
| OnMeleeHit() | Por cada enemigo golpeado | Chakrams |
| CanShoot, AttackSpeed | Antes y después de cada disparo | Magnum; Fusil |
| PrepareShot(Shot) | Una vez por disparo | Todas las de distancia menos la Destrozadora |
| OnShotHit() | Por cada proyectil que acierta | Escopeta automática, Destrozadora |

La Guadaña (ScythePassive) revisa en Update el recorrido de cada dash; StartAttack() da el giro de 360 grados si está listo. La Claymore escucha OnDash y OnParry para cancelar la carga. La Destrozadora es ShredderPassive.

MeleeHit y Shot son los datos de un golpe y de un disparo. Empiezan con los valores del arma y la pasiva los cambia: el asset nunca se modifica. Shot lo comparten todos los perdigones de un disparo.

ChakramBounce es el proyectil que rebota. PlayerMovement.Lunge() mueve al jugador en el dash de la Katana: activa isDashing, pero no gasta la esquiva ni lanza OnDash.

PlayerStats.EquipWeapon() cambia el arma de su categoría y recorta la munición al nuevo máximo.

### MeleeSlash

Golpe cuerpo a cuerpo del jugador. WeaponHandler.Strike() lo crea y le pasa el MeleeHit. Usa una MeleeArea en cada frame hasta que se destruye. No tiene collider, y se queda donde nace.

### MeleeArea

Golpe compartido por MeleeSlash y MeleeSlashEco, con las medidas de un MeleeHit.
- Cono: OverlapCircleAll, y descarta lo que queda fuera del ángulo. Basta con que toque una parte del cuerpo. Usa los bounds: es exacto con colliders rectangulares sin girar, como los actuales.
- Estocada: OverlapBoxAll con un rectángulo que sale del jugador.
- Rompe los bloques y golpea a los enemigos vivos con PlayerAttack, cada uno una sola vez por ataque (HashSet). Con singleTarget, solo al más cercano.
- Con outerStart menor que 1, quien llegue al borde exterior recibe outerDamagePercent.
- Dibuja la zona con AttackVisuals y la desvanece con Fade().

### MeleeSlashEco

Versión de MeleeSlash usada por los ecos de Blade: el golpe del arma, desde el eco y siempre en 360 grados, sin los efectos de la pasiva al acertar. Aplica un multiplicador de daño, puede sumar alcance (BladeEcho.extraReach) y no lanza OnPlayerAttack.

### BladeEcho

Eco de Blade. El golpe lo copia al momento. Los disparos los hace en LateUpdate con su propio ritmo: cada disparo del jugador suma 1 + fireRateBonus (1,375) a pendingShots, y cada uno suyo resta 1. Los perdigones que avisan en un mismo frame cuentan como un disparo. El radio, el daño y la estabilidad de Explode() son campos del prefab. La estabilidad es SOWeapon.StabilityPerSecond de las dos armas por explosionStability (1). BladePassive.CreateEcho() cambia en cada eco los que mejoran las pistas clave, y Explode() devuelve si ha roto la estabilidad de alguien. Sus golpes, balas y explosión llaman a BladePassive.OnEchoHit(), que premia las muertes.

### Projectile

Proyectil del jugador.

Responsabilidades:
- Movimiento lineal.
- Tiempo de vida.
- Detección de enemigos y golpe mediante PlayerAttack. En cada frame revisa con CircleCastAll todo el tramo que va a recorrer: a 90 unidades/s, esperar a OnTriggerEnter2D dejaba pasar enemigos pequeños.
- Se detiene en lo primero que golpea: un enemigo o un bloque. Con Shot.pierces atraviesa enemigos, pero no bloques.
- Los proyectiles de los ecos no tienen Shot: hacen el daño normal del arma por echoDamageMultiplier.
- Destrucción tras impacto.
- Lanzar OnPlayerAttack en Start, salvo si es un proyectil de eco.

### Armas especiales

Escopeta:
- Dispara cinco proyectiles (SOWeapon.pellets).
- Consume una sola unidad de munición.

Apertura en grados de cada arma (en su asset SOWeapon):

| Arma | Mínima | Máxima | Disparos hasta la máxima |
|---|---|---|---|
| Ballesta | 0 | 0 | - |
| Rifle | 0 | 8 | 8 |
| Pistola | 2 | 12 | 15 |
| Subfusil | 4 | 20 | 35 |
| Escopeta | 18 | 25 | 6 |

Ninguna puede pasar de 25 (SOWeapon.SpreadLimit), salvo la Escopeta automática: AutoShotgunPassive pone 60.

---

## 7. Sistema de daño

### PlayerAttack

Clase estática por la que pasan todos los ataques del jugador: MeleeSlash, MeleeSlashEco, Projectile y la explosión de BladeEcho.

- HitWithWeapon(): golpe con el arma melee o a distancia equipada, con un multiplicador opcional (1,25 en los ecos).
- SharedDamage: daño del jugador que comparten todos los impactos de un mismo ataque (enemigos de un melee o perdigones de un disparo). Lo fija el primer impacto, así que un bonus que se gasta con él vale para todo el ataque.
- Hit(): golpe con valores propios. Lo usan la explosión de Blade, que combina las dos armas, y el contraataque de Caela.
- HitDirect() y Explode(): daño de los objetos, a uno o a los que toque un círculo. No es un golpe: sin crítico, ni parry, ni estabilidad, ni OnPlayerHit. Así una pasiva no se activa a sí misma sin fin. Explode() puede ignorar a un enemigo.
- HitExact(): daño que ya es definitivo (DamageContext.isExact): no lo cambian los objetos ni los aumentos de daño que sufra el enemigo. Lo usan la herida y el Mordisco de Zhex.

En cada golpe: consume la marca de parry (que dobla la estabilidad que quita, ParryStabilityMultiplier), calcula el daño con DamageCalculator, llama a EnemyCombat.ReceiveHit e intenta el robo de vida.

### DamageCalculator

Clase estática que solo calcula. La usan PlayerAttack y, para daño ya calculado, StatusDot.

Método:
CalculatePlayerDamage()

Parámetros:
- playerStats
- flat
- percent
- playerDamage
- critChance
- critMult
- isParry
- parryMult
- stabilityBroken
- stabilityMult
- activeSource

Cálculo:

baseDamage = flat + ((percent / 100) * playerDamage)

critMultiplier:
- Si es crítico: critMult / 100.
- Si no: 1.

extraMultiplier:
- Máximo entre multiplicador de parry y multiplicador de rotura.
- Si ninguno está activo: 1.

finalDamage = baseDamage * critMultiplier * extraMultiplier

Devuelve DamageContext (clase, no struct):
- damage
- isCrit
- source: PlayerStats que origina el daño.
- activeSource: habilidad activa de origen (ahora siempre null).
- target: enemigo golpeado. Lo rellena EnemyCombat.ReceiveHit.
- attackType: Melee o Ranged en los golpes con un arma; null en el resto.
- isFinal: ya lleva los aumentos de daño de los objetos, y no se le vuelven a aplicar.
- triggersOnHit: true por defecto. Con false, el golpe no lanza OnPlayerHit (lo usa HitDirect, para el daño de los objetos y el que Levee reparte a la sala).

DamageCalculator solo calcula: no lanza eventos.

CreatePureDamage(): crea un DamageContext con un daño ya calculado. Lo usan HitDirect, HitExact y StatusDot.

DamageResult (SDamageResult.cs) sigue en el proyecto, pero ya no se utiliza.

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
- focusOnKill: solo los jefes. Los demás, EnemyCombat.FocusReward
- roomCost: por cuántos enemigos cuenta en una sala
- xpBase y xpPerLevel (XpReward es la suma según su nivel; si no es un jefe, por SOProgression.normalEnemyXp, 1,2). RollGold() hace lo mismo con el oro y normalEnemyGold, 1,2
- spawnsHidden: RoomCombat.FindPosition() le busca un sitio que no vea la cámara. Solo el Necromancer
- currentHealth
- currentStability
- stabilityBroken

InitializeFromLevel(nivel) escala vida, daño y estabilidad con los números de SOProgression y lo deja con la vida llena. Parte siempre de los valores del prefab, que guarda en Awake: llamarla varias veces no acumula. El nivel lo ponen RoomCombat y quien invoca.

### EnemyCombat

Centraliza:
- Recepción de daño.
- Rotura de estabilidad.
- Daño por contacto.
- Cooldown de contacto.
- Pausa de ataque tras hacer daño: CanAttack.
- Estado de parry.
- Textos de daño.
- Barras de vida y estabilidad (EnemyBars).
- Modificadores de daño recibido: AddDamageTakenModifier() y RemoveDamageTakenModifier().

ReceiveHit():

1. Comprueba que el enemigo no esté muerto ni sea un jefe invulnerable.
2. Reduce estabilidad.
3. Comprueba si se ha roto.
4. Multiplica el daño por los modificadores de daño recibido y por PlayerItems.GetDamageMultiplier(), salvo si es isFinal. A un jefe se lo limita hasta su siguiente umbral.
5. Aplica daño mediante EnemyHealth. Si se ha roto y sigue vivo, lo aturde breakStunTime (2 s).
6. Genera o acumula DamageText y muestra las barras.
7. Lanza OnPlayerHit con una copia del DamageContext que lleva el daño final y el enemigo.
8. Si el golpe lo ha matado, lanza OnEnemyKilled, y si le ha roto la estabilidad, OnStabilityBroken.

Antes de los eventos, GiveFocus() da el focus. Un enemigo normal reparte su FocusReward: un octavo por cada cuarto de vida máxima perdido por primera vez y la mitad al morir. En los jefes, las partes son de un 1 %, cada una sortea de 2 a 8, y al morir dan EnemyStats.focusOnKill. FocusReward lo pone RoomCombat.CreateEnemy(). Con givesRewards a false no da focus ni oro: así deja el Necromancer a los que invoca.

EnemyHealth.Kill() mata sin pasar por ReceiveHit: no da focus ni lanza eventos, y marca KilledByRoom. La activa de Levee lo consulta, porque premia la muerte sin usar OnEnemyKilled.

El focus y los eventos solo se dan si el DamageContext tiene source.

Al romperse, la estabilidad pasa a 0 y se rellena cada 0,1 s hasta su máximo en stabilityRegenDelay (5 s), más el ExtraBrokenTime de los objetos. Cada paso es una fracción de baseStability, así que todos los enemigos tardan lo mismo. Hasta completarse sigue rota: conserva el bonus de rotura y los golpes no la reducen. El golpe que la rompe no recibe el bonus de rotura.

Parry:
- SetParryAffected(): marca el enemigo, lo aturde parryStunTime (1 s) y muestra sus barras.
- ConsumeParryAffected(): consume la marca en el siguiente golpe del jugador.

Daño de contacto:
- OnTriggerStay2D.
- Aplica baseDamage al jugador.
- Tiene cooldown configurable.
- No depende de CanAttack.

Pausa de ataque:
- PlayerHealth llama a OnPlayerDamaged() cuando un contacto o ataque de ese enemigo quita vida. Un golpe parado o ignorado por invulnerabilidad no cuenta.
- CanAttack es false durante attackPauseAfterDamage (1,5 s). La IA de cada enemigo lo consulta antes de lanzar un ataque.

### EnemyMeleeAttack

Golpe canalizado de Bruiser, Trapper, Necromancer y Shooter. Ataca por su cuenta; la IA solo llama a Chase() para moverse.
- GetGap() mide la separación entre los bordes del enemigo y del jugador, no entre centros.
- Chase() acerca al enemigo hasta stopGap (0,6), rodeando los muros con RoomMap.
- Con un muro en medio (RoomMap.CanReach) no empieza a golpear, y el golpe no cuenta los puntos del jugador que tape.
- A startGap (1) empieza a canalizar durante windupTime (0,6 s) a windupSpeed (25 %) de su velocidad. La hitbox apunta al jugador en todo momento, también al golpear.
- La hitbox es un sector de attackAngle (90 grados) con la punta en el centro del enemigo. Su alcance (Range) cubre stopGap, el tamaño del jugador y behindMargin, multiplicado por rangeMultiplier (1,4).
- Al terminar, daña al jugador si alguna parte de él está dentro: se comprueban su centro, sus esquinas y su punto más cercano.
- Si hace daño por contacto mientras canaliza, pierde el golpe.
- Entre dos golpes espera al menos recoveryTime (0,5 s), aunque falle.
- Si no hace daño, por distancia, dash o invulnerabilidad, IsResting vale true durante un rato al azar entre los dos valores de missRestTime, y no se mueve ni golpea. De 1 a 2,5 s en el Bruiser y 0 en los demás.
- damageMultiplier es la parte del daño que hace: 0,5 en el Shooter y 1 en los demás.
- IsBlocked lo pone la IA para que no empiece un golpe, como el Shooter mientras apunta o se aleja.

### AttackFlash y EnemySeparation

- **AttackFlash:** la estrella amarilla que avisa de un ataque. AttackFlash.Get() da la del enemigo, y la crea si no la tiene. Cada script de ataque llama a Play(segundos) antes de atacar y a Stop() en OnDisable, por si lo aturden.
- **EnemySeparation:** uno para toda la sala, en el objeto de RunManager. En LateUpdate, después de moverse todos, aparta de cada pareja que se pisa al más lejano al jugador, hacia un lado y a la mitad de su velocidad (speedPart): se evitan, pero pueden atravesarse. No mueve a jefes, a quien no actúa (EnemyCombat.IsActing) ni a los que embisten, que son los únicos con velocidad en el Rigidbody.

### AttackVisuals

Clase estática (carpeta Damage) que crea por código los dibujos de los golpes: el sector (golpes del jugador y de los enemigos), la estrella de aviso y rectángulos. RoomCombat e Interactable usan sus rectángulos.
- GetMaterial() copia el material Resources/Materials/AttackVisual. No usar Shader.Find: funciona en el editor, pero en la build el shader no existe si ningún asset lo usa.

### EnemyBars

Barras de vida (roja) y estabilidad (blanca, fina) sobre el enemigo. EnemyCombat las crea en un objeto hijo con el primer golpe o parry y llama a Show() en cada uno.
- A su izquierda, un cuadrado con el nivel del enemigo.
- Muestran el valor actual sobre baseHealth y baseStability.
- Con la estabilidad rota, la vida pasa a dorado y la estabilidad a gris.
- Mientras el enemigo está marcado por un parry, la vida lleva un reborde amarillo oscuro.
- Se desvanecen tras visibleTime (3 s) sin golpes ni parry, o al morir el enemigo.
- Mantienen su tamaño sea cual sea la escala del enemigo.
- No reciben avisos de cambio: en cada LateUpdate leen los valores de EnemyStats y la marca de parry de EnemyCombat.
- Tamaños, colores y tiempos son campos del componente; sus valores por defecto están en EnemyBars.cs.

### EnemyHealth

Controla vida y muerte.

Al morir:
1. Marca isDead.
2. Detiene las coroutines de todos los scripts del enemigo.
3. Desactiva los demás MonoBehaviour del enemigo.
4. Detiene Rigidbody2D.
5. Desactiva colliders.
6. Ejecuta un fade de tres segundos.
7. Destruye el GameObject.

---

## 9. Inteligencia artificial de enemigos y salas

Cada tipo de enemigo tiene su propio script de comportamiento.

### EnemyMovement — Bruiser

- Persigue al jugador y golpea con EnemyMeleeAttack.
- El daño de contacto lo gestiona EnemyCombat.

### EnemyShooterAI — Shooter

- Se acerca al jugador, rodeando los muros.
- Se detiene a stopDistance, si ningún muro tapa la línea hasta el jugador.
- Pegado al jugador no dispara: golpea EnemyMeleeAttack, y al acabar se aleja retreatTime (1 s) con RoomMap.Flee(). Acorralado, vuelve a atacar.
- Dispara periódicamente. Empieza a apuntar warningTime (0,4 s) antes de que acabe el cooldown, con el destello y sin moverse.
- Utiliza EnemyProjectile, y le pone su propia velocidad (projectileSpeed). El prefab de la bala lo comparten el Gladiator y los árboles de Phel: cambiar su speed cambiaría también la del Gladiator.

### EnemyProjectile

- Movimiento lineal. Es alargado: Init lo gira hacia donde vuela, y halfSize es la mitad de su largo (escala x).
- Daño al jugador.
- Destrucción al impactar o alcanzar lifetime.
- Se destruye al llegar a una pared. La busca con LinecastAll (tag MapBoundary y no trigger), porque sin Rigidbody2D Unity no avisa del contacto. Los muros se los pregunta a RoomMap. Mide más que el grosor de un muro: antes de dañar comprueba que ninguno tape al jugador.

### EnemySquishyAI — Squishy

- Se acerca si está a más de maxDashDistance (11) o si un muro cortaría la embestida (RoomMap.CanDash).
- A menos de minDashDistance (7) se aleja con RoomMap.Flee(), que devuelve false si está acorralado. Entonces, o tras maxFleeTime (1 s en total) alejándose, embiste igual.
- En medio, espera parado chargeTime (0,5 s) con el destello y embiste. Termina al tocar al jugador, al chocar o al recorrer dashDistance (13).
- Si falla, restUntil lo deja quieto missRestTime (2 s). Es una hora y no una corrutina, porque un parry las corta. Si acierta, son hitRestTime (0,5 s), y se aleja durante el resto de la pausa que deja todo daño.

### EnemyTrapperAI — Trapper

- Persigue al jugador y golpea con EnemyMeleeAttack.
- Genera charcos tóxicos periódicamente.
- Transfiere baseDamage al charco.

### FallenAI — Enemigos de los Ángeles Caídos

En Enemy/FallenAngels. FallenAI guarda los componentes y mide la distancia al jugador; de ella heredan los tres:
- **EnemyGladiatorAI:** ChargeRoutine() carga y fija la dirección, y FixedUpdate() hace la embestida con la velocidad del Rigidbody, como el Squishy. Attacking cuenta los que atacan, para que no pasen de maxAttacking.
- **EnemyGuardianAI:** Shields tiene los que protegen. EnemyCombat.ReceiveHit() pregunta a TryBlockHit() y Projectile, a TryBlockShot(). La barrera no tiene collider: es una cuenta de una recta contra un arco. Un ataque nuevo del jugador que pase por ReceiveHit() ya la respeta. ProtectRoutine() lo lleva hasta el protegido con RoomMap.Walk(), que rodea los muros.
- **EnemyDivinityAI:** cada oleada es un BossVolley con LaunchAfter() y stopsAtWalls.

RunManager.Obsession dice qué grupos de enemigos pueden salir (SOEnemyGroups).

### EnemyKamikazeAI — Kamikaze

- Fases: Walk, Wait, Flee, Run y Lit. Las mide sumando los frames, sin corrutinas: un aturdimiento las pausa y después siguen.
- No daña por contacto (EnemyCombat.dealsContactDamage).
- Al llegar al jugador, o si muere en Run, crea una EnemyExplosion. Se entera de su muerte con EnemyHealth.Died, porque aturdido su script ya está apagado y OnDisable no se llama.

### EnemyExplosion

- Objeto aparte: marca la zona, espera la mecha y daña una vez al jugador (TakeDamage) y a los enemigos (PlayerAttack.HitExact, así que cuentan como bajas del jugador). Los muros tapan.
- Al explotar mata a quien la creó con Kill(), sin recompensa si seguía vivo.

### ToxicPuddle

- Zona de daño persistente.
- Aplica daño al jugador mediante OnTriggerStay2D.
- Se destruye al terminar lifetime o al morir su Trapper.

### EnemyNecromancerAI — Necromancer

- No se mueve: elige acción según la distancia al jugador.
- Si el jugador está lejos, canaliza una invocación.
- Invoca dos Bruisers cada summonTime (10 s), en sitios que da RoomMap.FindFreePoint().
- Los invocados heredan su nivel y no dan focus.
- Apunta cada uno con EnemyHealth.AddSummon(), y al morir EnemyHealth los mata a todos. Un invocador nuevo solo tiene que llamar a ese método.
- Si el jugador se acerca, cancela la invocación y golpea con EnemyMeleeAttack.

### EnemyAbominationAI — Abomination

Dos ataques:

1. Dash:
   - Espera chargeTime. El destello sale en el último medio segundo.
   - Calcula dirección hacia el jugador.
   - Aplica velocidad multiplicada.
   - Se detiene al tocar MapBoundary o antes de entrar en un muro (RoomMap.GetFreeDistance). El Squishy, igual.

2. AOE:
   - Instancia indicador visual.
   - Escala el indicador según aoeRadius.
   - Parpadea en rojo durante la carga.
   - Detecta jugadores mediante OverlapCircleAll, y descarta a los que tape un muro.
   - Aplica baseDamage.

Solo empieza a atacar si RoomMap.CanDash() dice que su cuerpo llega al jugador. Alterna aleatoriamente ambos ataques y utiliza attackCooldown. También guarda nextAttackTime, por si un parry corta la corrutina.

### Jefes: Boss, NhoiAI, WhusAI, RhakAI y PhelAI

Carpeta Enemy/Bosses. Boss (abstracta) tiene lo común a todos los jefes, y cada uno hereda de ella y añade sus ataques. Diseño y valores en DESIGN.md, sección 6.
- **Ataques:** AddAttack(nombre, canUse, run) registra uno. canUse recibe la distancia al jugador y el nombre del ataque anterior; run es su corrutina. Se elige al azar entre los posibles, sin repetir el anterior si hay otro.
- **Ritmo:** wait es lo que falta para atacar. No baja mientras el jefe está aturdido, porque el script está apagado.
- **Umbrales:** EnemyCombat.ReceiveHit llama a Boss.LimitDamage() antes del daño, para que un golpe no se salte ninguno, y a OnDamaged() después. PassGate() sube Phase (de 0 a 4), aturde al jefe y lo hace invulnerable. Mientras lo es, ReceiveHit no hace nada.
- **Interrupción:** Stun() apaga Boss, y OnDisable llama a FinishAttack(), que ejecuta el ClearAttack() de cada jefe.
- Haste multiplica velocidades y divide tiempos de carga desde el 40 %. IsUpgraded activa las mejoras del 60 %. Un ataque nuevo debe usar los dos.
- pauseAfterAttack es lo que espera quieto después de cada ataque, sorteado entre X e Y. Con 0, como Nhoi, solo cuenta attackInterval y se acerca al jugador. RollPause() hace el sorteo: Rhak la cambia tras las Cadenas. AttacksDone son los que lleva desde el último descanso.
- PassGate() pide a RoomCombat.AddAmmoBlocks() las cajas de munición del umbral. SORoomBoss pide otra cada ammoInterval (60 s, guardado en cada sala de jefe). Los dos miran antes RoomCombat.PlayerNeedsAmmo: menos del 25 % de la munición máxima.
- **Ayudas:** Strike() golpea al jugador si está entre unos colliders y dice si ha hecho daño o lo ha parado un parry. SetHidden() oculta al jefe, apaga su collider y lo hace invulnerable. OnStabilityBroken() aturde al jefe breakStunTime (2 s) y corta su ataque. Whus la cambia en el Acecho (3 s). Un ataque con espera debe ponerla al empezar, para que cuente aunque lo interrumpan. CreateMark(), Show() y Hide() manejan los dibujos de los avisos, y GetWallDistance() mide hasta la pared.
- NhoiAI (Ángel Caído: Nhoi) escribe sus cinco ataques. Todos sus valores están en el prefab Bosses/Nhoi.
- WhusAI (Ángel Fantasmal: Whus) escribe los suyos. En el prefab solo están los que cambian; el resto usa los del código. En el Acecho apaga EnemyCombat.dealsContactDamage, y cada parry llama a EnemyCombat.LoseStability() y alarga la espera hasta la siguiente embestida (huntParriedInterval). nextHunt impide repetirlo antes de tiempo. Warn() es el destello previo de los demás.
- RhakAI (Soberano: Rhak) escribe los suyos. En el prefab están los valores comunes y los que Joel ha cambiado al probarlo; el resto usa los del código. mustCharge obliga a embestir después de las Cadenas. Charge() es la embestida de Láseres y de Explosión: apaga el daño por contacto y golpea en todo el tramo de cada frame.
- PhelAI (Primordial Ascendido: Phel) escribe los suyos. En el prefab están los valores comunes; el resto usa los del código. Cambia IsResting para seguir andando entre sus dos ataques, OnGatePassed() para romper un muro y PreferredAttack para elegir el Barrido siempre que puede. ChargeRoutine() pregunta a RoomMap.GetFreeDistance() en cada frame para saber si choca.
- **Movimiento y muros:** FollowPlayer() acerca a cualquier jefe rodeando los muros. CanReachPlayer() dice si se ve al jugador desde un punto, y StrikePlayer() lo golpea cuando el ataque ya sabe que lo alcanza. Los ataques de Nhoi, Whus y Rhak no miran los muros: sus salas no tienen. Si algún día los tienen, hay que añadirlo.
- BossFireRing es el anillo de fuego que deja el Estallido de Whus.
- BossChains, BossNeedles y BossOrbs son lo que lanza Rhak: cadenas, agujas y orbes. Se mueven y golpean solos, así que siguen aunque se interrumpa el ataque. BossOrbs mueve todos los orbes con un solo script, mide distancias sin usar la física y reutiliza los dibujos.
- BossAntlers, BossBlasts y BossWaves son lo que lanza Phel: agujas que rebotan, círculos y ondas. Se mueven y golpean solos. BossBlasts y BossWaves desaparecen con el último cuando se llama a Finish().
- EnemyTurretAI es un enemigo quieto que dispara: los árboles de Phel (prefab Bosses/PhelTree). Los crea RoomCombat.Summon() y mueren con él por EnemyHealth.AddSummon().
- Boss.ClearLeftovers() quita todo lo anterior y las cuchillas al morir el jefe o cambiar de sala. Lo que lance un jefe nuevo hay que añadirlo ahí.

BossVolley es un grupo de cuchillas: Add() las crea, Aim() las recoloca antes de salir y Launch() las lanza. Dañan desde que aparecen, y el grupo entero cuenta como un solo ataque para el parry. Ya lanzadas, siguen aunque se interrumpa el ataque; BossVolley.Clear() las quita al morir el jefe o cambiar de sala.

Para añadir un jefe: una clase que herede de Boss, su prefab y un asset de SORoomBoss en Resources/Rooms, con su facción en faction y su puesto en bossOrder. RunManager.GetBossRoom() elige entre las de la facción actual la de puesto Obsession + 1.

### Salas: SORoom y RoomCombat

SORoom (ScriptableObject abstracto) tiene los datos comunes de una sala: nombre y color de la puerta, espera inicial, aviso y distancia al jugador. Cada tipo hereda de él y escribe la sala en la corrutina Run():
- **SORoomWaves (combate):** sortea cuántos enemigos (enemyCount, o upgradedCount con HasExtraCase) y una forma (shapes, o upgradedShapes), que es una lista de pesos con uno por oleada. Su propio Split() reparte los enemigos según esos pesos. Para cambiar cuántas oleadas hay o su tamaño basta con el asset Room_Basic. Marca y crea una oleada, espera a que EnemyCombat.Alive quede vacío, descansa timeBetweenWaves y sigue con la siguiente. Es la única sala con CanRepeat: puede salir después de sí misma.
- **SORoomSurvival (supervivencia):** elige al azar una Option (duración e intervalo), reparte enemyCount entre los grupos que caben en ese tiempo (GetGroupCount), lanza uno en cada intervalo y, al acabar el tiempo, llama a KillAll(). Sin enemigos vivos ni grupos por aparecer (RoomCombat.IsSpawning), el contador salta al siguiente grupo o al final. Con HasExtraCase ejecuta la sala de upgraded, sin cambiar de nombre.
- **SORoomCrimeScene (escena del crimen):** crea un grupo en cada zona (Zone) de su forma con RoomCombat.CreateEnemy() y lo duerme con EnemySleep.Sleep(), menos a los Necromancer. Crea también CrimeDarkness. Si en el centro de la zona hay un sitio de caja, se colocan en corro. Termina cuando EnemyCombat.Alive queda vacío.
- **SORoomSafe (sin enemigos):** coloca sus objetos con CreateContent() y termina al momento, así que las puertas se abren al entrar. SORoomStart, la inicial, añade el tablón del Peligro. SORoomLobby añade el cubo de cambiar de personaje y SORoomRest, el vendedor, el doctor y, si Blacksmith.CanEvolve(), el herrero. SORoomOffice (despacho) coloca de minBlocks a maxBlocks cajas.
- **SORoomBoss (jefe):** crea bossPrefab y termina cuando muere. KillAll() mata a los esbirros que queden.

placement dice en qué parte de un piso puede salir: Anywhere, al azar; EndOfOddFloor y EndOfEvenFloor, solo como última sala de un piso impar o par; Rest, solo donde toca descanso. RunManager.GetPlacement() dice cuál toca.

ClearedText es el texto que se lee con las puertas abiertas.

RoomCombat (carpeta Room) ejecuta la sala actual y ofrece lo que necesitan todas:
- SpawnGroup(): elige las posiciones, dentro de la sala y a 7 o más del jugador, las marca en el suelo durante warningTime (1,3 s) y crea los enemigos. RunManager.RollEnemyLevel() da el nivel de cada uno, y RunManager.BossLevel, el de un jefe. Con summonedLevel, los de un jefe: con ese nivel y sin recompensa.
- ShareFocus(unidades): sortea el focus de la sala (SORoom.focusRange, o caseFocusRange con HasExtraCase) y lo divide entre las unidades de todos los que van a salir. Lo llaman SORoomWaves, SORoomSurvival y SORoomCrimeScene antes de crear a nadie: una sala nueva con enemigos debe hacerlo también. Sin reparto, cada unidad vale DefaultFocusPerUnit.
- SetStatus(): texto de arriba a la derecha.
- SetRoom(): cambia de sala y elige su forma con SORoom.PickLayout(): una de largeLayouts si da maletín, o a veces sin él (largeChance), y si no, una de layouts. Por eso HasExtraCase se pone antes. Siempre antes de colocar al jugador y de StartRoom().
- GetCasePosition(): el sitio del maletín, a 4,5 de la pared de las puertas o, con un muro ahí, el libre más cercano.
- ClampInside(punto, margen): el punto de la sala más cercano. Lo usan los enemigos, EnemySeparation y lo que cae al suelo.
- SpawnBlocks() y AddAmmoBlocks(): colocan bloques. Si la forma tiene sitios marcados (SORoomLayout.boxes), en uno libre de esos; si no, en sitios libres al azar. TryFindBlockPosition() compara el rectángulo de la caja, con 1 de hueco, con los de GetFloorAreas(): muros, cajas, Pickup.Area, Interactable.Area, el jugador y el sitio del maletín. Algo nuevo que ocupe suelo debe añadirse ahí. Los bloques paran las balas del jugador. Al empezar la sala, RollBlockCount() sortea cuántos, si SORoom.hasBlocks lo permite, o usa SORoom.blockRange.
- KillAll(): mata a todos sin dar focus, experiencia ni bajas.
- Al terminar Run(), Complete() crea el maletín, si toca, y lanza el evento Cleared. Toca si la sala lo tiene siempre (SORoom.alwaysHasCase) o si RunManager puso HasExtraCase antes de empezarla. El oro es SORoom.caseGold.
- StartRoom() lanza OnRoomStarted.
- StartRoom() y Complete() paran CombatClock, y EnemyCombat.OnEnable lo pone en marcha. CombatClock.Now son los segundos de combate: lo usan LeveePassive, CaelaPassive y ZhexPassive para perder cargas. Los cooldowns usan Time.time.

- Lo crea RunManager, que le asigna cada sala.
- Las esperas usan el tiempo del juego: nada empieza hasta salir del menú.
- En FixedUpdate devuelve a la sala a los enemigos que se salen: una embestida que empieza tocando la pared puede atravesarla, y una sala de combate no terminaría. También saca a los que queden dentro de un muro.
- Desactiva los enemigos colocados en la escena. No modifica el archivo de la escena.
- EnemyCombat.Alive es la lista estática de enemigos vivos: entran en OnEnable y salen en OnDisable, que también se ejecuta al morir. Incluye a los invocados.

Para añadir un tipo de sala basta con otra clase que herede de SORoom.

### Grupos de enemigos: SOEnemyGroups y EnemySleep

- **SOEnemyGroups** (Resources/EnemyGroups): la lista de grupos que pueden salir juntos. Pick(tamaño) devuelve los prefabs de uno al azar. Si el tamaño pasa del mayor de la lista, junta varios, partidos al azar en trozos de 3 (MinPart) o más. El tamaño suma EnemyStats.roomCost: 1, o 2 en Abomination, Necromancer y Kamikaze. Los grupos con alguno de 2 son pesados y salen con heavyChance. Para añadir una combinación basta con el asset. Split() reparte un total en partes casi iguales, de 2 como mínimo. Un grupo con minObsession mayor que 0 solo sale contra su faction y desde ese nivel, con probabilidad factionChance. De los que tienen oncePerWave, solo uno en cada Pick(). PickWave(), la de SORoomWaves, hace lo mismo y, desde el piso mixedFromFloor (4), cambia dos enemigos de 1 por uno de 2 si todos cuentan 1.
- **CrimeDarkness:** la oscuridad de la escena del crimen. Un dibujo con un agujero sigue al jugador, en el orden 1 (el suelo es el 0) y recortado al suelo con un SpriteMask. A los enemigos lejanos les pone forceRenderingOff en todos sus Renderer. Algo nuevo que deba verse a oscuras necesita un orden mayor que 1. Se quita sola al completar la sala o cambiar de sala.
- **EnemySleep:** apaga los IEnemyBehaviour de un enemigo y pone EnemyCombat.IsAsleep. Despierta a todo su grupo si ve al jugador a WakeDistance (9, con RoomMap.CanReach), si pierde vida o estabilidad, o si muere. EnemyCombat.AwakeCount, los que no duermen, dice a SORoomCrimeScene si hay combate. El daño que se reparte se salta a los dormidos en FindNearest, PlayerAttack.Explode, LeveePassive y LeveeActive: uno nuevo que recorra EnemyCombat.Alive debe mirar IsAsleep.

### Forma de la sala: SORoomLayout y RoomMap

SORoomLayout (carpeta Resources/Layouts) guarda el tamaño de una sala, sus muros, como rectángulos medidos desde el centro, los sitios de sus cajas (boxes) y, en las escenas del crimen, las zonas de enemigos (zones). SORoom.layouts y largeLayouts dicen cuáles puede usar; vacío, la común. Para una forma nueva basta con otro asset y añadirlo a esas listas. RoomMap.Layout es la actual.

RoomMap aplica la forma y responde a todo lo que tiene que ver con los muros. Lo crea RunManager, y RoomMap.Current da el de la escena.
- Apply(): escala el objeto Room, con su suelo y sus límites, y crea los muros. El dibujo lo hace RoomArt. Quien use el tamaño de la sala debe leer los bounds en el momento, y no guardarlos.
- El collider de cada muro solo para al jugador. Los enemigos son triggers y se mueven con transform, así que todo lo demás se calcula con los rectángulos.
- half es la mitad del tamaño del cuerpo por el que se pregunta. GetHalf() da la de un enemigo.
- **Ver y chocar:** Blocks() (línea entre dos puntos), CanReach() (si se ve alguna parte de un cuerpo), CanDash() (si un cuerpo llega en línea recta a otro) y GetFreeDistance() (cuánto se puede avanzar).
- **Sitios:** Overlaps(), PushOut() y FindFreePoint().
- **Romper:** BreakRandomGroup() quita un muro al azar con todos los que lo tocan. Deja de parar y de tapar al momento.
- Bounce() mueve algo que rebota en muros y paredes. GetVisibleArea() da el borde de lo que se ve desde un punto, y AttackVisuals.CreateShape() lo dibuja.
- **Caminos:** Walk() mueve a un enemigo hacia un punto por el camino más corto. GetNextPoint() lo busca de esquina en esquina, con Dijkstra. Las esquinas se guardan por tamaño de enemigo.

Un enemigo nuevo debe moverse con Walk(), y un ataque que no deba atravesar muros, preguntar a CanReach() o a GetFreeDistance().

### Bloques y lo que sueltan: BreakableBlock, Pickup y AmmoVisuals

- BreakableBlock: caja con un collider trigger, que no estorba. RollContent() sortea su contenido (BlockContent: nada, munición, oro o las dos cosas). Break() la llaman MeleeArea y Projectile; la munición sale de RollAmmo(), entre MinAmmo y MaxAmmo de weaponRanged.maxAmmo, y el oro, entre MinGold y MaxGold. Los disparos enemigos no la rompen.
- Pickup (abstracta): algo en el suelo que se recoge al tocarlo, comparando rectángulos como Interactable. Cada tipo escribe Collect(). Create() lo coloca a 1 unidad de las paredes como mínimo; ItemPickup hace lo mismo.
- AmmoPickup: munición. Con la munición llena no se gasta. GoldPickup: oro.
- AmmoVisuals: genera por código los tres dibujos, provisionales. Usan AttackVisuals.GetMaterial(), que da un material por textura con el shader Sprite-Unlit-Default de URP. No usar Sprites/Default con varias texturas: el SRP Batcher puede dibujarlas todas iguales.
- Duran hasta cambiar de sala: RoomCombat.ClearBlocks().

### Objetos con los que se interactúa: Interactable

Interactable (abstracta, carpeta Room) es la base de RoomDoor, Vendor, Doctor, Blacksmith, ClassChanger, Briefcase e ItemPickup. Create<T>() hace el dibujo y el texto provisionales, y Update comprueba si el jugador está a 1 unidad o menos comparando rectángulos, sin collider. Si lo está, añade la tecla de interactuar al texto y, al pulsarlo, llama a Interact(), que escribe cada tipo.
- Vendor: abre GameMenu.OpenShop(). Tiene los precios y las compras (BuyAmmo, BuyClue y BuyItem). Al crearse sortea sus 3 objetos (Offers) con SOItem.Roll(), que recibe los ya sorteados para no repetirlos; ShopScreen solo los muestra. Cada sala crea uno nuevo, así que los precios vuelven al inicial. Cobra con PlayerStats.SpendGold(), que no reduce goldEarned.
- Doctor: llama a PlayerPotions.Refill().
- Blacksmith (herrero): abre GameMenu.OpenSmith(). CanEvolve() compara las evoluciones que se llevan (SOWeapon.isEvolution) con las que permite SOProgression; no se guarda ninguna cuenta. Evolve() llama a PlayerStats.EquipWeapon(). SmithScreen dibuja las cartas.
- ClassChanger: abre GameMenu.OpenClassChange().
- Briefcase (maletín): Open() da el oro y crea un ItemPickup al lado, con la rareza del piso. Abierto, CanInteract es false.
- ItemPickup: un objeto en el suelo. Take() lo recoge o, sin huecos, abre GameMenu.OpenReplace(). SwapWith() deja en su sitio el que sale.
- Con varios a su alcance responde solo el más cercano al jugador. All son todos los de la sala.
- RoomCombat.ClearInteractables() los quita al cambiar de sala, salvo las puertas, que son de RunManager.

Para añadir otro basta con heredar de Interactable y crearlo en CreateContent() de su sala.

### Run: RunManager y RoomDoor

RunManager lleva del lobby a la run y de sala en sala, dentro de la misma escena. Se crea solo al cargarla: volver al lobby la recarga y deja los datos a cero.
- Empieza en Resources/Rooms/Room_Lobby, con RunStarted a false y RoomNumber a 0. No cuenta el tiempo, así que EndRun() no guarda nada.
- El lobby tiene una sola puerta, a Room_Start. Al usarla, GameMenu.OpenFactions() muestra FactionScreen, que devuelve la facción o null con "Aleatoria". ChooseFaction() la guarda en Faction e IsRandomFaction. Para abrir una facción nueva: añadirla a FactionInfo.Open y poner su faction en sus SORoomBoss.
- Tras un jefe, la puerta abre GameMenu.OpenFactionChange() (FactionChangeScreen). ContinueFaction() sube Obsession y ChangeFaction() la pone a 0. Como el siguiente jefe sale de Obsession, no hay otro contador. Al abrir más facciones, ChangeFaction() tendrá que recibir la elegida.
- Al salir del lobby, BeginRun() pone RunStarted a true y vuelve a cargar la clase, para deshacer lo gastado allí.
- Las salas de la run son los otros SORoom de esa carpeta: para añadir una sala basta con crear su asset.
- Al recibir Cleared, si hay pistas pendientes se eligen primero y, al final de un piso impar, una pista clave (sección 3). Tras el último jefe no se eligen.
- Después crea de 1 a 3 puertas (RoomDoor) en la pared superior, a salas distintas de la actual (salvo combate, SORoom.CanRepeat) y de tipos distintos entre sí. El tipo es DisplayName: al elegir una sala, quita de las opciones las que se llaman igual. Si la siguiente es la última del piso o de descanso, crea una sola, a una sala con ese placement. Si hubiera varias, como más jefes, elige una al azar.
- Pisos: FloorSizes tiene las salas de cada uno. Solo se guarda RoomNumber, el número en toda la run; GetFloor() calcula de él el piso y la sala.
- Tras el último jefe (IsRunComplete), la única puerta llama a GameMenu.CompleteRun(). La pantalla es RunEnd con el título "Run completada".
- Al usar una puerta: bloquea los controles, quita restos (cadáveres, proyectiles, charcos, bloques, munición y objetos), funde a negro, coloca al jugador en la entrada inferior y arranca la sala elegida. El jugador conserva vida, focus, munición, nivel y clase.
- Maletines: PlaceCases() sortea, al llegar a un piso, en qué salas normales están (FloorCases). TakeCase() decide al entrar si esa sala lo tiene. Con uno sin abrir (HasClosedCase), EnterDoor() no deja pasar.
- Escena del crimen: PlaceCases() elige también la sala del piso en la que se ofrece (crimeNumber), desde crimeSceneFirstFloor. Es una de las puertas, como el despacho.
- Supervivencia: PlaceSurvivals() elige en qué salas del piso se ofrece (survivalsPerFloor).
- Las puertas se reparten en los 39,2 centrales, y FindDoorSide() las aparta de los muros y de otras puertas.
- Despacho: si la siguiente sala tiene maletín, con officeChance (35 %) una de las puertas lleva a officeRoom. Si el jugador elige otra, el maletín pasa a otra sala del piso (AddCaseAfter).
- EnemyLevel: nivel de los enemigos de la sala actual. Va del primero al último de su piso (DangerInfo.Current.enemyLevels), desde la segunda sala hasta la última sin jefe. BossLevel: el del jefe del piso (bossLevels). RollEnemyLevel(): el de un enemigo suelto, hasta SOProgression.levelSpread (1) por encima o por debajo de EnemyLevel, sin salirse de los de su piso. Con scaleEnemies apagado, los tres dan 1.
- Experiencia: OnEnemyKilled da XpReward, más el extra de ObsessionInfo.GetXpBonus(), al jugador, salvo si es un invocado.
- Oro: al morir, un enemigo puede soltar un GoldPickup según goldDropChance y RollGold() de su EnemyStats. Los invocados no (EnemyCombat.givesRewards). Con ammoDropChance suelta además un AmmoPickup, con la cantidad de BreakableBlock.RollAmmo().
- PlayerStats separa gold, lo que se tiene, de goldEarned, todo lo conseguido en la run. Knowledge es goldEarned / goldPerKnowledge (100), sin decimales.
- DamageDealt suma todo el daño del jugador con OnDamageDealt. Es el daño de los números en pantalla: cuenta también lo que sobra al matar.
- EndRun() guarda la run en SaveSystem, una sola vez. La llama GameMenu al morir el jugador y al terminarla desde la pausa, y RunManager al cerrar el juego.
- Datos: RoomNumber, Kills (con OnEnemyKilled) y RunTime (tiempo real, sin contar pausas). GetSummary() los da para la pausa.

### Obsesión: ObsessionInfo, ObsessionEffects y ObsessionTorrent

- **ObsessionInfo:** números y textos de cada nivel. Los textos usan los mismos números que el juego. Las desventajas son las de los Ángeles Caídos: con otra facción habrá que separarlas por facción.
- **ObsessionEffects:** en el objeto de RunManager. Con OnPlayerDamaged pone la lentitud (un modificador de moveSpeed que quita PlayerEffects) y llama a PlayerMovement.BreakWings(). Con la III crea un ObsessionTorrent cada TorrentInterval si la sala tiene enemigos y no está completada.
- **ObsessionTorrent:** llama a TakeDamage() en cada frame que toca al jugador. La invulnerabilidad de PlayerHealth decide cuántos golpes son.
- **RunIcon:** un icono bajo el objetivo de la sala y su panel con los efectos. RunManager crea dos: DangerIcon (desde el Peligro II) y ObsessionIcon, a su izquierda. Cada uno recibe de dónde leer su nivel, su número y su texto. En la pausa los escribe GameMenu (obsessionInfo).

### Peligro: DangerInfo, CaseBoard y DangerScreen

- **DangerInfo:** los números de cada nivel, los niveles de enemigos y jefes por piso, sus textos y las medallas que pide y da. Current es el de la run. RunManager.Danger vale 0 hasta que se elige, y cuenta como el I.
- **Quién lo aplica:** EnemyStats, al escalar vida y daño y en SpeedMultiplier; EnemyProjectile y los Create() de BossVolley, BossAntlers, BossNeedles, BossOrbs y BossWaves, la velocidad de lo que vuela; RunManager.Knowledge, el conocimiento.
- **Velocidad de ataque:** cada enemigo acorta sus tiempos en Awake con DangerInfo.Quicken(ref campo). **Un enemigo nuevo tiene que hacer lo mismo** con sus avisos y esperas. Un jefe, además, su velocidad de embestida con GetDashSpeed().
- **CaseBoard** (lo coloca SORoomStart) abre GameMenu.OpenDanger(), y RunManager.ChooseDanger() lo guarda. EnterDoor() no deja salir con Danger a 0.
- **Medallas:** RunManager.EndRun() llama a SaveData.RaiseMedal(). Las pruebas ponen el Peligro con SetDanger(), que no da medalla.

### Guardado: SaveSystem y SaveData

SaveData es lo que contiene un archivo: playTime (segundos de run), knowledge y classes, con la mejor medalla de cada personaje (ClassRecord). Su id es el nombre del asset de la clase: no se puede cambiar. SaveSystem (estático, carpeta Save) lo lee y lo escribe:
- 3 archivos JSON, save_1 a save_3, en Application.persistentDataPath. El 0 lo usa solo el comprobador.
- Select() pone uno en uso hasta cerrar el juego; AddRun() le suma una run y lo escribe.
- Write() escribe en un archivo temporal y después lo sustituye, para no perder el anterior si se corta.
- TryRead() devuelve datos a cero si el archivo no existe, y false si está dañado. Uno dañado no se puede elegir ni se sobrescribe.
- Para guardar algo más basta con añadir un campo a SaveData.

La configuración va aparte, en PlayerPrefs (GameSettings): es común a los 3 archivos.

---

## 10. Feedback visual

### PlayerHUD

Interfaz fija en la pantalla:
- Abajo a la izquierda: nivel en un rombo y, a su derecha, stamina, vida (de verde a rojo, pasando por amarillo y naranja) y experiencia. La de experiencia toca el rombo. Encima, las pociones que quedan.
- Abajo a la derecha: círculo de focus, con el texto focus actual / coste. Durante el cooldown de la activa se pone gris y muestra encima los segundos que quedan. A su izquierda, munición actual / máxima con un icono de bala provisional y, debajo, una moneda dorada con el oro o, en el lobby, una gris con el conocimiento del archivo en uso.
- Arriba a la derecha, el objetivo actual: lo muestra RoomCombat (SetStatus y SORoom.ClearedText).
- Alrededor de la pantalla y por detrás de todo, un borde rojo ("LowHealth"). Su opacidad es la de lowHealthColor por la vida perdida al cuadrado. Lo dibuja UIBuilder.SetEdges().

El círculo se llena hasta focusCost de la activa. El focus que lo supera se muestra en un reborde, sobre maxFocus - focusCost.

Funcionamiento:
- PlayerStats lo crea en Start con PlayerHUD.Create(). Todo se construye por código: no hay prefab ni objetos en la escena. El círculo y el reborde usan sprites generados.
- Usa un Canvas Overlay con CanvasScaler (referencia 1920 x 1080), que lo adapta a la ventana.
- En cada LateUpdate lee los valores de PlayerStats. SlantedBar.Ratio es la fracción valor actual / máximo de cada barra.
- En el nivel máximo, la barra de experiencia se queda llena y pone "Nivel máximo". Sobre las barras se lee cuántas pistas quedan por elegir.

### ItemsHUD, ItemBar e ItemPanel

- ItemsHUD, con su propio Canvas, lo crea PlayerStats en Start. Dibuja los 6 huecos (ItemBar), los efectos de PlayerEffects y el panel de un objeto (ItemPanel) al poner el ratón encima sin atacar: al momento en el suelo y tras 1 s en un hueco, en tiempo real.
- PassiveMeter, también creado por ItemsHUD, dibuja en cada frame el GetMeter() de la pasiva. Si hay barra, los efectos suben para dejarle sitio.
- ItemPanel.ShowAt() lo coloca junto al ratón, en el lado en el que quepa.
- PauseItems (en la pausa), ShopScreen (la tienda) y ReplaceScreen (cambiar un objeto) usan los mismos ItemBar e ItemPanel.
- RarityInfo da el nombre y el color de cada rareza, para objetos y pistas.

### BossBar

Barra del jefe, arriba a la izquierda. La crea Boss en Start y se destruye con él. En cada LateUpdate lee EnemyStats, Boss y EnemyCombat. Las marcas salen de Boss.Gates, y las superadas se apagan. La vida es celeste mientras el jefe es invulnerable; el resto de colores son los de EnemyBars, que los jefes no tienen.

### SlantedBar

Barra de interfaz con lados inclinados o en punta. Hereda de MaskableGraphic y dibuja un rectángulo por fila de píxeles en OnPopulateMesh. offsets da la forma, redondeada a UIBuilder.PixelSize: de ahí salen los escalones, y con border dibuja solo el reborde. Exige CanvasRenderer: sin él, Unity no la dibuja y no avisa. Se crea con UIBuilder.AddSlanted(), o con CreateSlantedBar(), que añade el fondo y el reborde.

### StatsPanel

Panel derecho con 11 estadísticas de PlayerStats, que la acción Stats del mapa Gameplay (TAB) saca y guarda. Lo crea PlayerStats en Start, con su propio Canvas. Compara los valores en cada frame y solo reescribe los que cambian. Una estadística nueva es una línea AddRow() en Build(), su texto "stat.X" y un icono en Resources/StatIcons (32 x 32 píxeles).

PlayerStats.focusGain multiplica todo el focus que se consigue (GainFocus). Vale 1 en todas las clases y lo suben las pistas.

### GameMenu

Pantallas del juego (MenuScreen): Main, SaveSelect, ClassSelect, Settings, Controls, Tutorial, Pause, Death, RunEnd, ClueSelect, ClassDetails, Shop, ItemReplace, Smith, KeyClue y None durante la partida.
- Se crea solo al abrir el juego, si la escena tiene jugador, y se conserva con DontDestroyOnLoad. No hay escena de menú: se muestra sobre Game con Time.timeScale a 0 y los controles bloqueados.
- SaveSelect muestra los 3 archivos de guardado. "Jugar" pasa por ella solo si no hay ninguno en uso; "Archivos de guardado" la abre para cambiarlo.
- Después, "Jugar" abre ClassSelect: 12 huecos que monta ClassSelectScreen, los primeros con las clases de Resources/Classes y el resto como desconocidos. La foto es SOPlayerClass.portrait. Pulsar una abre ClassDetails, la ficha. Extendida, usa GetDetails() de la pasiva y de la activa, que escriben sus textos a partir de sus campos; resumida, su Description, escrita a mano. La versión se guarda en GameSettings.ClassSummary. Las flechas y A y D llaman a StepClass(), que abre la ficha del siguiente. AbilityBox es el recuadro de una habilidad, con sus 4 pistas clave, y MarkSlot, el hueco de una marca. Al pulsar Jugar, ChooseClass() llama a LoadClass() y se entra en el lobby.
- Medals tiene el color y el dibujo (Resources/Medals) de cada medalla. Get() da la mejor de un personaje en el archivo en uso, o null.
- OpenClassChange() abre esa misma pantalla desde el lobby. Cerrarla sin elegir vuelve a él, y ClassWasChosen queda a false.
- OpenClues() pausa el juego y muestra ClueSelect hasta gastar PendingClues; al terminar llama a la función que recibe. Escape no la cierra.
- OpenKeyClue() muestra KeyClue para una sola elección y después llama a la función que recibe. Escape tampoco la cierra.
- OpenBoughtClue(), que llama Vendor.BuyClue() tras cobrar, muestra una sola elección en la misma pantalla, sin tocar PendingClues, y vuelve a la tienda. clueVendor distingue los dos casos.
- ItemReplace sirve para el suelo (OpenReplace) y para el vendedor (OpenBoughtItem). ReplaceScreen.Open() recibe qué hacer con el hueco elegido y adónde volver, así que no sabe quién la abre.
- "Volver al lobby" y "Menú principal" recargan la escena. screenAfterLoad guarda la pantalla que abre después OnSceneLoaded: la elección de personaje o el menú.
- **MenuLayout** da a todas el fondo opaco, el marco, el título, la descripción y la línea (CreateScreen), y coloca los botones de la columna izquierda, los de abajo y el panel de datos. El contenido va de -HalfWidth a HalfWidth y de Top hacia abajo. Una pantalla nueva debe usarlo en lugar de colocar su propio título.
- Settings y Tutorial se abren desde Main y desde Pause. homeScreen guarda a cuál vuelven.
- MenuLayout.AddBackground() pone una imagen de Resources detrás de una pantalla. La usan Main, ClassSelect, ClassDetails y Settings, con Backgrounds/ResearchDesk (640 x 360: cada píxel mide 3, como en el resto de la interfaz).
- SaveSelect y QuitConfirm se abren desde Main y desde ClassSelect. returnScreen guarda a cuál vuelven, y se cambia con ShowFrom().
- TutorialScreen escribe sus textos al abrirlos, con las teclas actuales y valores leídos del jugador y de SOProgression. Un apartado nuevo es una línea en sections y sus textos en Tutorial.txt.
- ChangeLanguage() cambia de idioma, destruye todas las pantallas y las construye otra vez: sus textos fijos se escriben en Build(). Lo que el menú recuerda está en sus campos y no se pierde.
- ControlsScreen cambia las teclas con ControlBindings. Mientras espera una (IsListening), GameMenu no hace caso a Escape.
- Escape pausa la partida, la reanuda desde la pausa y vuelve atrás desde la configuración, los controles, el tutorial, la elección de archivo y de personaje, la ficha, la tienda y el herrero. Con la pantalla de muerte no hace nada.
- Pausar cancela la cámara lenta: funciona en tiempo real y, al terminar, quitaría la pausa.
- La pausa muestra a la derecha tiempo, bajas, sala y conocimiento ganado, de RunManager.GetSummary(). En el lobby no hay run que terminar: el botón lleva al menú principal.
- Death y RunEnd son la misma pantalla con otro título: estadísticas de RunManager.GetStatistics(), volver al lobby y volver al menú. RunEnd sale al terminar la run desde la pausa.
- La pantalla de muerte aparece en deathFadeTime y después pausa el juego.

GameSettings guarda en PlayerPrefs pantalla completa, VSync, límite de FPS e idioma. UIBuilder contiene las piezas para crear interfaz por código que comparten GameMenu y PlayerHUD. El aspecto de píxeles sale de UIBuilder: sus dibujos son de pocos píxeles, sin suavizar, y cada uno mide PixelSize (3). Todos los botones de AddButton() llevan las esquinas en escalera, un canto oscuro abajo y un hijo "Border". AddKey() dibuja una tecla. PixelFont pone la letra a cualquier texto: AddText() ya la llama, y un TextMeshPro creado a mano tiene que llamarla. AddRow(), AddRowText() y AddRowIcon() hacen filas de textos e iconos que Unity coloca solas.

### Texts

Clase estática (carpeta UI) con todos los textos que lee el jugador. Lee de una vez los archivos .txt de Resources/Texts/es o Resources/Texts/en, y da igual en cuál esté cada clave: Menus, Partida, Personajes, Armas, Objetos y Tutorial.
- Get(clave, valores) devuelve el texto con sus huecos {0}, {1}... rellenos. Los float salen con dos decimales como mucho, salvo que el hueco diga otro formato, como {0:0}.
- Una clave que falta en inglés, o está vacía, sale en español. Si tampoco está ahí, se ve [la.clave] en pantalla y avisa en la consola. También avisa de claves repetidas, líneas mal escritas y huecos que no existen.
- *Entre asteriscos* va una palabra clave, que sale en dorado. Se cambia por la etiqueta de color al leer el archivo. RemoveHighlight() la quita donde el texto va apagado, como en las pistas clave bloqueadas.
- GameSettings.NextLanguage() guarda el idioma y llama a Reload(), que sube Version. GameMenu se reconstruye; Interactable, StatsPanel, PlayerHUD, BossBar y RunIcon comparan Version. Lo demás se escribe de nuevo al abrirse o en cada frame.
- Los nombres de los assets salen de su archivo: Item_Abyss usa "item.Abyss", Weapons_Sword "weapon.Sword", Room_Basic "room.Basic" y Class_Blade "class.Blade.name". Las habilidades y los jefes usan el nombre de su script: "BladeActive.name" y "boss.NhoiAI". Cambiar esos nombres obliga a cambiar la clave.
- Con contenido nuevo hay que añadir su clave. La prueba "textos e idioma" dice cuáles faltan.
- Un idioma nuevo es un valor en Language, su carpeta y su nombre en Texts.

### DamageTextSpawner

Singleton que instancia textos de daño.

### DotDamageTextSpawner

Equivalente para DoT, con SODamageTextConfig_Dot. No está colocado en la escena.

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
- Restaura los valores de tiempo previos después de duration, o antes con Cancel().

---

### Animaciones y dibujo de la sala (Scripts/Art)

- **SOCharacterArt** (Resources/Art): la imagen de un personaje, el tamaño de sus cuadros, cuántos hay por fila y dónde está su centro. GetFrame() los recorta en Play. Las filas están en DESIGN.md, sección 5, "Arte del juego".
- **CharacterAnimator:** base. Loop() repite una fila y PlayOnce() la reproduce una vez en una duración exacta. Solo cambia el sprite y flipX: el color sigue siendo de PlayerHealth, EnemyHealth y EnemySleep.
- **PlayerAnimator:** lo añade PlayerStats y usa SOPlayerClass.art. Sin arte, deja el cuadrado. Escucha OnPlayerAttack y OnPlayerDamaged, y mira el resto en cada frame. Con una evolución usa la imagen de SOPlayerClass.weaponArts; si la clase no tiene esa arma, las filas comunes. WeaponPassive.IsPreparing (cargar, recargar) e IsSpecialAttack (estocada, embestida) le dicen qué hace el arma.
- **EnemyAnimator:** va en el prefab de cada enemigo y es la base de sus animadores. Pone su orden en 89, por encima de los muros. El color del prefab tiene que ser blanco: otro teñiría el dibujo. EnemyMeleeAttack.Struck le avisa del golpe. Al morir se vuelve a activar para la caída.
- **Scripts/Art/Enemies:** un animador por cada enemigo con acciones propias. Bruiser y Trapper usan EnemyAnimator tal cual. Cada uno sobrescribe ChooseAction() y mira las propiedades y eventos de su IA (IsCharging, IsDashing, Shot, Slammed, Struck...). Usa Prepare() para un aviso, que se corta si el enemigo lo pierde; Repeat() para un estado que dura, y Strike() para un golpe. Una IA nueva solo tiene que enseñar lo que hace.
- **BossAnimator:** base de los animadores de los 4 jefes. Boss enseña CurrentAttack, Step (None, Windup, Dash o Channel) y el evento Struck. Cada hija traduce ataque y paso a una fila. **Un ataque nuevo empieza en Windup:** su corrutina cambia Step y llama a MarkStrike() al golpear, o el jefe se quedará cargando en el dibujo. ShowsHurt quita la animación de daño; la fila de daño es la de aturdido.
- **SpriteBurst:** tira de dibujos que se ve una vez, como la explosión del Kamikaze. EnemyProjectile.UseLightArrow() cambia el rectángulo de una bala por un dibujo sin tocar su collider.
- **RoomArt:** clase normal que crea RoomMap. Oculta el dibujo de la escena y repite las piezas de Resources/Art/Room. Un muro solo enseña su cara donde no tiene otro pegado debajo. Coloca las antorchas (Torch) en las cuatro paredes: arriba, entre las puertas; a los lados, repartidas, y abajo, solo junto a la entrada.
- **SpriteStrip:** recorta una imagen de una sola fila. Lo usa RoomDoor para la puerta y el portal. RunManager.UsesPortal decide cuál toca, e Interactable.SetArt() cambia el rectángulo provisional por dibujos.
- El collider, la escala y las medidas del combate no dependen del dibujo.

## 11. Flujo completo del combate

### Ataque del jugador

1. WeaponHandler detecta input.
2. Calcula dirección hacia el ratón.
3. Instancia MeleeSlash o Projectile y se lanza OnPlayerAttack.
4. El ataque busca enemigos en su camino (Projectile) o en su área (MeleeArea).
5. Descarta a los muertos. El proyectil golpea al primero; el melee, a todos.
6. PlayerAttack consume el estado de parry si existe.
7. DamageCalculator calcula el daño.
8. EnemyCombat.ReceiveHit recibe DamageContext.
9. Se reduce estabilidad.
10. Se aplican los modificadores de daño recibido.
11. EnemyHealth recibe el daño.
12. DamageText muestra o acumula el daño, y el jugador recibe focus si toca.
13. EnemyCombat lanza OnPlayerHit y, si el enemigo muere, OnEnemyKilled.
14. Se intenta aplicar el robo de vida.

### Parry exitoso

1. PlayerMovement inicia parry.
2. PlayerHealth activa invulnerabilidad especial.
3. El enemigo intenta causar daño.
4. PlayerHealth ignora el daño.
5. EnemyCombat queda marcado como afectado por parry y aturdido 1 s, salvo si es un jefe.
6. Se lanza OnParrySuccess.
7. SlowMotionController activa cámara lenta.
8. El siguiente ataque del jugador consume la marca.
9. DamageCalculator aplica el multiplicador de parry si corresponde.

### Muerte del enemigo

1. EnemyHealth detecta vida <= 0.
2. Desactiva IA y combate y detiene sus coroutines.
3. Detiene movimiento y colisiones.
4. Ejecuta fade.
5. Destruye el enemigo.

---

## 12. Clases y eventos

### Clases

| Clase | Pasiva | Activa | Coste / focus máximo |
|---|---|---|---|
| Levee | Los críticos dan cargas de velocidad, y la velocidad, crítico. Con 6, el siguiente disparo lleva Shot.firstImpact, que sustituye a su primer impacto por el definitivo | Llena la barra (LeveePassive.Fill) y marca al enemigo más cercano al cursor, o a varios: recibe más daño y lo reparte escuchando OnDamageDealt. Si muere uno, LeveePassive.SkipWait | 300 / 450 |
| Xeno | El daño recibido da coraza, y la coraza, daño | Gasta la coraza (XenoPassive.Consume), cura y mejora daño y alcance. Después quita vida, y una parte da coraza (XenoPassive.GainArmor), hasta un mínimo o hasta pulsarla otra vez. Tiene dos cooldowns: 5 s al empezar y 20 s al terminar | 500 / 600 |
| Blade | El dash deja un eco (BladeEcho) que imita los ataques, uno cada echoCooldown (5 s) | Teletransporte al eco más próximo a caducar con 0,5 s de invulnerabilidad (StartSkillInvulnerability), explosión y velocidad | 150 / 200 |
| Caela | Parry más barato. Cada parry con éxito da una carga de Ímpetu: daño y multiplicador de parry | Gasta las cargas (CaelaPassive.StartRetaliation, que conserva su efecto) y bloquea 1 s. Si la golpean, OnParrySuccess le dice quién, y contraataca y explota. Acaba con EndRetaliation, que devuelve cargas | 200 / 300 |
| Zhex | Los disparos dejan herida (WoundDot). El melee la contagia o, con el Hambre llena, la devora. Al morir, pasa a otro | 0,75 s quieto y después una zona en el cursor (ZhexRitualZone) que hiere, ralentiza y da Hambre | 250 / 400 |

### CombatEvents

| Evento | Quién lo lanza | Quién lo escucha |
|---|---|---|
| OnPlayerAttack | WeaponHandler (melee), Projectile (ranged) | BladePassive |
| OnPlayerShot | WeaponHandler, una vez por disparo y antes de crear los proyectiles. Se puede cambiar el Shot | LeveePassive |
| OnMeleeHit | MeleeArea, una vez con todos los enemigos golpeados en ese frame, después del daño. Si otro entra más tarde en la zona del golpe, se lanza de nuevo solo con él | ZhexPassive |
| OnPlayerHit | EnemyCombat.ReceiveHit | LeveePassive, ZhexPassive, PlayerItems |
| OnParrySuccess | PlayerHealth, con el enemigo que atacó | CaelaPassive, CaelaActive (solo en Represalia), PlayerItems |
| OnDash | PlayerMovement | BladePassive, ClaymorePassive, PlayerItems |
| OnParry | PlayerMovement | ClaymorePassive, CaelaPassive, PlayerItems |
| OnPotion | PlayerPotions, al empezar a beber | ClaymorePassive |
| OnDashEvade | Nadie | Nadie |
| OnEnemyKilled | EnemyCombat.ReceiveHit | RunManager (bajas, experiencia y oro), ZhexPassive, PlayerItems |
| OnDamageDealt | EnemyCombat.ReceiveHit | RunManager (daño total), PlayerItems, LeveeActive |
| OnStabilityBroken | EnemyCombat.ReceiveHit | PlayerItems |
| OnActiveUsed | PlayerStats.ConsumeFocus, con el focus gastado | PlayerItems |
| OnPlayerDamaged | PlayerHealth, si sigue vivo, con el daño | PlayerItems, XenoPassive |
| OnRoomStarted | RoomCombat.StartRoom | PlayerItems |
| OnPlayerDeath | PlayerHealth | GameMenu |

CombatEvents es estático y sobrevive a la recarga de escena: quien se suscribe debe desuscribirse. CombatDebug (temporal, solo en el editor) también puede escuchar estos eventos. Su menú de pruebas (F1) está en CombatDebugMenu.cs, agrupado por apartados: testGroups. Una prueba nueva se añade a la lista de su apartado. Las que solo puede juzgar una persona, como las del arte (CombatDebugArt.cs), preparan la escena y esperan una tecla.

### DoT

- BaseDotInstance: clase base con Tick(), IsPaused e IsFinished.
- EnemyDotController: lista de DoT de un enemigo. Ningún prefab lo tiene: se añade con el primer DoT. Apply() pone quemaduras y sangrados; AddWound(), GetWound() y ConsumeWound(), la herida de Zhex. HasAny() dice si tiene alguno, e IsSuffering(), si alguno le está haciendo daño ahora. Dibuja bajo el enemigo un punto que crece con la herida.
- StatusDot: quemadura o sangrado (DotType), un daño por segundo. Uno de cada tipo por enemigo; repetirlo renueva la duración, salvo que al que ya tiene le quede más daño por hacer. No es crítico, no lanza OnPlayerHit y no gasta la marca de parry. DamageContext.textColor da color a su número.
- WoundDot: herida de Zhex. Guarda una cantidad en vez de una duración: cada segundo hace una parte y la resta. Se pausa sola si nadie llama a Add() o KeepActive(). Los números están en ZhexPassive.
- EnemyBolts: virotes de la Destrozadora. Ralentiza y cambia el daño que recibe el enemigo.
- Ralentizar: EnemyStats.SetSlow(origen, parte) y RemoveSlow(origen), o RemoveSlowAfter(origen, segundos) para que se quite sola más tarde. Las de distintos orígenes se multiplican. Las IA usan EnemyStats.CurrentSpeed, no moveSpeed.

### Parálisis y aturdimiento

EnemyCombat.Paralyze() es la parálisis que causa el jugador (romper la estabilidad o un parry), y no afecta a los jefes. A ellos los aturde Boss.OnStabilityBroken() al romperse. Si coinciden varias, cuenta la que acabe más tarde. Usa Stun(), que los jefes también se aplican a sí mismos. Stun() apaga los scripts del enemigo que cumplen IEnemyBehaviour, detiene sus corrutinas y los enciende al terminar. Cada uno deja sus variables como al principio en OnDisable. Una IA nueva debe implementar IEnemyBehaviour. Mientras dura, el enemigo tampoco daña por contacto.

---

## 13. Deuda técnica y problemas conocidos

Los siguientes puntos deben revisarse antes de ampliar los sistemas.

### Prioridad de arquitectura

A. **Cálculo de daño repetido** (corregido)
   - Los cuatro scripts que lo repetían usan ahora PlayerAttack (sección 7).

B. **Invulnerabilidades que se pisan** (corregido)
   - Daño, dash y parry tienen ahora tiempos independientes, y cada ataque cuenta un solo parry (sección 5, PlayerHealth).

C. **Estado y limpieza de habilidades** (corregido)
   - El estado se guarda por jugador y se limpia al destruirlo o cambiar de clase (sección 3, SOClassActive).
   - Los modificadores de estadísticas se identifican por origen (sección 3, StatValue).

### Críticos / posibles bugs

1. **Multiplicadores de daño**
   - CalculatePlayerDamage utiliza el mayor multiplicador entre parry y rotura.
   - El parámetro playerStabilityMultiplier de ReceiveHit no se utiliza.
   - Elegir el mayor es una decisión de diseño (DESIGN.md, sección 2): no permitir acumulación.

2. **DamageCalculator**
   - Random.Range(0f, 100f) <= critChance puede producir una pequeña desviación en la probabilidad.
   - Conviene definir explícitamente el comportamiento para 0 % y 100 %.

3. **EnemyNecromancerAI** (corregido)
   - Golpeaba en cada Update. Ahora usa EnemyMeleeAttack.

4. **ToxicPuddle**
   - OnTriggerStay2D intenta aplicar daño en cada paso de física; solo lo limita la invulnerabilidad del jugador.
   - tickInterval existe, pero no se utiliza.
   - Necesita un temporizador real para controlar ticks.

5. **EnemySquishyAI**
   - Revisar gestión del estado de dash y colisiones.

6. **EnemyAbominationAI**
   - DashAttack activa isDashing, pero no tiene una condición interna para detenerlo tras alcanzar al jugador.
   - El comportamiento de movimiento depende de colisiones con MapBoundary.
   - Revisar limpieza de Rigidbody y estado de ataque.
   - La referencia a SpriteRenderer debería comprobarse antes de utilizarla.

7. **EnemyStats** (corregido)
   - Cambiar de nivel varias veces acumulaba el escalado. Ahora parte siempre de los valores del prefab.

8. **PlayerInputController**
   - Los callbacks lambda se registran en OnEnable sin desuscribirse individualmente.
   - Revisar suscripciones si el componente se habilita y deshabilita repetidamente.

9. **SlowMotionController**
    - Restaura los valores previos, pero calcula fixedDeltaTime a partir de 0.02 fijo.
    - Puede interferir con otros sistemas que utilicen modificaciones globales de tiempo.

10. **Zhex** (corregido)
    - Rehecho con el diseño nuevo. DotDamageTextSpawner se ha quedado sin uso en el código.

### Otros puntos de mejora

- DamageTextConfig contiene damageTextPrefab, pero DamageTextSpawner utiliza una referencia independiente al prefab.
- floatSpeed está definido, pero DamageText no implementa movimiento vertical.
- DamageTextSpawner no comprueba referencias nulas.
- PlayerMovement obtiene referencias mediante GetComponent sin validar todas ellas.
- Las búsquedas del jugador mediante FindGameObjectWithTag deberían gestionar la ausencia del jugador.
- WeaponHandler depende de Mouse.current y Camera.main.
- El movimiento de varios enemigos modifica transform.position directamente en lugar de utilizar Rigidbody2D.
- focusRegen no tiene efecto: el focus solo se recupera combatiendo.
- PlayerStats.maxAmmo está declarado, pero no se usa: el máximo está en el arma.
- baseCaCDmgRuntime y baseDistDmgRuntime de PlayerStats no los usa nadie.
- Assets/_Recovery/0.unity es una copia de recuperación de Unity y está en git.

---

## 14. Reglas para futuras modificaciones

- No duplicar el cálculo de daño fuera de DamageCalculator. Los ataques nuevos del jugador deben usar PlayerAttack.
- No implementar daño directo al enemigo ignorando EnemyCombat.
- No modificar vida del jugador fuera de PlayerHealth salvo inicialización. XenoActive ya incumple esta regla: quita vida sin pasar por TakeDamage, porque no es un golpe.
- No modificar estadísticas base para aplicar buffs runtime.
- Mantener los ScriptableObjects como configuración de datos.
- Mantener las IA separadas por tipo de enemigo.
- Comprobar referencias nulas y estados de muerte.
- Evitar aplicar daño directamente cada frame.
- Respetar los cooldowns existentes.
- Mantener compatibilidad entre parry, estabilidad y DamageCalculator.
- Revisar las dependencias antes de refactorizar.
- No asumir que los sistemas parcialmente preparados están terminados.