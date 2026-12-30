using UnityEngine;

/*
 * CharacterAnimator
 *
 * Reproduce las animaciones de un SOCharacterArt. Solo cambia el sprite y hacia dónde mira: no
 * mueve nada ni toca el combate, y deja el color a los scripts que ya lo usan para avisar.
 *
 * Hay dos formas de animar:
 * - Loop: se repite mientras dure un estado, como andar.
 * - PlayOnce: una vez, con una duración exacta, como un golpe. Mientras dura tapa a las que se repiten.
 *
 * Quién decide qué se ve en cada momento son sus hijas, en Choose.
 */
[RequireComponent(typeof(SpriteRenderer))]
public abstract class CharacterAnimator : MonoBehaviour
{
    // Filas que tienen todos. Las siguientes son de cada tipo
    protected const int Idle = 0;
    protected const int Walk = 1;
    protected const int Attack = 2;
    protected const int Hurt = 3;
    protected const int Death = 4;

    private const float IdleSpeed = 2.5f;
    protected const float WalkSpeed = 9f;

    protected SpriteRenderer sr;
    protected SOCharacterArt art;

    // La imagen que se está viendo: art u otra, como la de un arma
    private SOCharacterArt sheet;

    private int row = -1;
    private float elapsed;

    // Dibujos por segundo de la que se repite
    private float speed;

    // Lo que dura la de una sola vez. 0 si se está repitiendo una
    private float duration;

    protected bool IsShowing(int askedRow) => row == askedRow;
    protected bool IsPlayingOnce => duration > 0f && elapsed < duration;

    protected virtual void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    protected void SetArt(SOCharacterArt newArt)
    {
        art = newArt;
        sheet = newArt;
        row = -1;
        duration = 0f;
    }

    // Después de que todos se hayan movido
    private void LateUpdate()
    {
        if (art == null)
            return;

        elapsed += DeltaTime;
        Choose();
        Draw();
    }

    // Pide la animación que toca con Loop o PlayOnce
    protected abstract void Choose();

    protected virtual float DeltaTime => Time.deltaTime;

    protected void LoopIdleOrWalk(bool isWalking)
    {
        if (isWalking)
            Loop(Walk, WalkSpeed);
        else
            Loop(Idle, IdleSpeed);
    }

    // Se puede pedir en cada frame: si ya es la actual, sigue por donde iba. Sin otra imagen usa art
    protected void Loop(int newRow, float framesPerSecond, SOCharacterArt otherSheet = null)
    {
        SOCharacterArt newSheet = otherSheet != null ? otherSheet : art;

        if (row == newRow && sheet == newSheet && duration == 0f)
            return;

        sheet = newSheet;
        row = newRow;
        speed = framesPerSecond;
        duration = 0f;
        elapsed = 0f;
    }

    // Empieza desde el principio aunque sea la actual: dos golpes seguidos son dos animaciones
    protected void PlayOnce(int newRow, float seconds, SOCharacterArt otherSheet = null)
    {
        sheet = otherSheet != null ? otherSheet : art;
        row = newRow;
        duration = seconds;
        elapsed = 0f;
    }

    // Los dibujos miran a la derecha. Con x = 0 se queda como estaba
    protected void Face(float x)
    {
        if (x != 0f)
            sr.flipX = x < 0f;
    }

    /*
     * La que se repite vuelve al primer dibujo con el resto de la división. La de una sola vez
     * reparte su duración entre sus dibujos y se queda en el último.
     */
    private void Draw()
    {
        int count = sheet.frameCounts[row];
        int frame = duration > 0f
            ? Mathf.Min((int)(elapsed / duration * count), count - 1)
            : (int)(elapsed * speed) % count;

        sr.sprite = sheet.GetFrame(row, frame, transform.localScale.x);
    }
}
