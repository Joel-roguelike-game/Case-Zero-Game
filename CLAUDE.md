# CLAUDE.md

Case Zero es un roguelike de acción top-down 2D hecho en Unity con C#. El core previsto es evolucionar armas a mitad de run.
Versión de Unity: **6000.2.15f1**. El proyecto de Unity está en `Case zero/` y los scripts, en `Case zero/Assets/Scripts/`.

## Documentos

| Documento | Para qué sirve | Cuándo leerlo |
|---|---|---|
| [TASKS.md](TASKS.md) | Tareas, roadmap, decisiones que bloquean y sesiones | Al empezar y al terminar |
| [CONTEXT.md](CONTEXT.md) | Estado del juego y normas de trabajo | Antes de modificar código |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Cómo funciona el código y su deuda técnica | Antes de tocar un sistema |
| [DESIGN.md](DESIGN.md) | Qué debe ser el juego y alcance aprobado | Antes de crear o corregir una mecánica |
| [ESTUDIO.md](ESTUDIO.md) | Guía de aprendizaje de los últimos cambios | Cuando Joel quiera repasar cómo se hizo algo |

Cada dato vive en un solo documento. En los demás se enlaza, no se copia.

## Convenciones del código

Las generales están en CONTEXT.md, sección 4; los sistemas delicados, en su sección 5; las reglas de arquitectura, en ARCHITECTURE.md, sección 14. Además, el código ya sigue estas:
- Clases y métodos en `PascalCase`; campos en `camelCase`, sin guion bajo inicial.
- Prefijo `SO` en las clases base de ScriptableObject (`SOWeapon`). Las habilidades se llaman `<Clase>Active` y `<Clase>Passive`.
- Llaves en su propia línea y sin namespaces.
- Comentario de bloque en español al inicio de la clase y de los métodos importantes.
- Referencias a componentes propios con `GetComponent` en `Awake`.
- Las habilidades reaccionan al combate mediante `CombatEvents`.

## Al empezar una sesión

1. Lee en TASKS.md "Ahora" y la última entrada del registro.
2. Dile a Joel en 3 líneas por dónde vamos.

## Durante el trabajo

- No marques una tarea como hecha hasta que Joel confirme que la ha probado. Mientras tanto, anótala como "pendiente de probar".
- Si surge una idea o un fallo ajeno a la tarea actual, apúntalo en TASKS.md y no lo arregles sin preguntar.
- Si algo no está claro, o un documento no coincide con el código, no lo inventes: dilo.
- cuando hagas una feature, haz una explicación detallada de como lo hiciste para el estudio y aprendizaje de Joel

## Al terminar una tarea o cuando Joel diga "cierra sesión"

Actualiza TASKS.md:
1. **Tareas:** quita las confirmadas y sube las siguientes a "Ahora" (máximo 3).
2. **Roadmap:** revisa el estado de la fase.
3. **Registro:** una entrada por sesión, la más reciente arriba y de 5 líneas como máximo: fecha, hecho, probado, commits y siguiente paso.

Si el cambio afecta a lo que dicen CONTEXT.md, ARCHITECTURE.md o DESIGN.md, actualiza también ese documento.
