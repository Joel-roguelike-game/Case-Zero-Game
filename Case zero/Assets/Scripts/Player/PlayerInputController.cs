using UnityEngine;
using UnityEngine.InputSystem;

/*
 * PlayerInputController
 * 
 * Centraliza y expone los inputs del jugador.
 * Usa el sistema de Input Actions de Unity.
 */
public class PlayerInputController : MonoBehaviour
{
    public PlayerInputActions inputActions;

    public Vector2 MoveInput { get; private set; }
    public bool DodgePressed { get; private set; }
    public bool ParryPressed { get; private set; }
    public bool MeleePressed { get; private set; }
    public bool RangedPressed { get; private set; }

    // Solo en el frame en que se pulsa: mantenerla no repite la acción
    public bool InteractPressed => inputActions.Gameplay.Interact.WasPressedThisFrame();
    public bool StatsPressed => inputActions.Gameplay.Stats.WasPressedThisFrame();
    public bool PotionPressed => inputActions.Gameplay.Potion.WasPressedThisFrame();

    /*
     * Inicializa el sistema de input.
     */
    private void Awake()
    {
        inputActions = new PlayerInputActions();
        ControlBindings.Register(inputActions);
    }

    /*
     * Habilita los mapas de input y sus callbacks.
     */
    private void OnEnable()
    {
        inputActions.Enable();

        // Gameplay map
        inputActions.Gameplay.Move.performed += OnMove;
        inputActions.Gameplay.Move.canceled += OnMove;

        inputActions.Gameplay.Dodge.performed += ctx => DodgePressed = true;
        inputActions.Gameplay.Dodge.canceled += ctx => DodgePressed = false;

        inputActions.Gameplay.Parry.performed += ctx => ParryPressed = true;
        inputActions.Gameplay.Parry.canceled += ctx => ParryPressed = false;

        inputActions.Gameplay.MeleeAttack.performed += ctx => MeleePressed = true;
        inputActions.Gameplay.MeleeAttack.canceled += ctx => MeleePressed = false;

        inputActions.Gameplay.RangedAttack.performed += ctx => RangedPressed = true;
        inputActions.Gameplay.RangedAttack.canceled += ctx => RangedPressed = false;

        inputActions.Gameplay.Ability.performed += ctx => OnActive();
    }

    /*
     * Deshabilita el sistema de input.
     */
    private void OnDisable()
    {
        inputActions.Disable();
    }

    /*
     * Activa o bloquea los controles de juego, por ejemplo en los menús. El mapa Ui
     * sigue activo para que la tecla de pausa responda siempre. No se hace con
     * enabled porque OnEnable volvería a registrar los callbacks.
     */
    public void SetInputActive(bool active)
    {
        if (active)
            inputActions.Gameplay.Enable();
        else
            inputActions.Gameplay.Disable();
    }

    /*
     * Actualiza el input de movimiento.
     */
    private void OnMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }
    
    private void OnActive()
    {
        GetComponent<PlayerStats>().TryActivate();
    }

}
