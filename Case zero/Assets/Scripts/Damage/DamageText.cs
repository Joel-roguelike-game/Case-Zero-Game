using UnityEngine;
using TMPro;
/*gestiona el texto de daño con su configuracion. */
public class DamageText : MonoBehaviour
{
    [SerializeField] private TextMeshPro text;

    // Uno para todos los números oscuros
    private static Material outlinedMaterial;
    private float timer;
    private float lifetime;
    private int accumulatedDamage;

    public void Initialize(
        int damage,
        bool isCrit,
        SODamageTextConfig config
    )
    {
        if (text == null)
        {
            Debug.LogError("DamageText: TextMeshPro no asignado");
            return;
        }

        PixelFont.ApplyDamage(text);
        accumulatedDamage = damage;
        lifetime = config.lifeTime;
        timer = 0f;

        ApplyVisual(isCrit, config);
        UpdateText();
    }
    
    /*Texto de un solo color, para el daño con el tiempo. */
    public void Initialize(int damage, Color color, SODamageTextConfig config)
    {
        Initialize(damage, false, config);
        text.color = color;

        // El negro de Zhex no se leería sobre el fondo de la sala
        if (color == Color.black)
            text.fontSharedMaterial = GetOutlinedMaterial(text.fontSharedMaterial);
    }

    private static Material GetOutlinedMaterial(Material original)
    {
        if (outlinedMaterial == null)
        {
            outlinedMaterial = new Material(original);
            outlinedMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outlinedMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.white);
            outlinedMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
        }

        return outlinedMaterial;
    }

    /*Acumula daño en el texto */
    public void AddDamage(
        int damage,
        bool isCrit,
        SODamageTextConfig config
    )
    {
        accumulatedDamage += damage;
        timer = 0f; // reset lifetime

        ApplyVisual(isCrit, config);
        UpdateText();
    }

    /*Muestra texto blanco con daño normal, meustra texto amarillo con daño critico. */
    private void ApplyVisual(bool isCrit, SODamageTextConfig config)
    {
        text.color = isCrit ? config.critColor : config.normalColor;
        text.fontSize = isCrit ? config.critScale : config.normalScale;
    }
    /*Daño acumulativo. */
    private void UpdateText()
    {
        text.text = accumulatedDamage.ToString();
    }
    /*controla el tiempo de vida del texto. */
    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= lifetime)
            Destroy(gameObject);
    }
    /*si es daño acumulado, esto ajusta otra vez la posicion del texto */
    public void SetWorldPosition(Vector3 pos)
    {
        transform.position = pos;
    }

}