using UnityEngine;

// Faz este RectTransform ocupar exatamente a parte da tela onde a arena aparece.
// É a mesma conta que a Pixel Perfect Camera faz no modo Stretch Fill:
// aumenta a arena até encostar na borda da tela (sem deformar), e o que sobrar
// vira barra preta, dividida igualmente dos dois lados.
[RequireComponent(typeof(RectTransform))]
public class AreaArenaUI : MonoBehaviour
{
    // precisam ser iguais ao Reference Resolution da Pixel Perfect Camera
    [SerializeField] private int resolucaoX = 640;
    [SerializeField] private int resolucaoY = 360;

    private RectTransform area;
    private int larguraAnterior;
    private int alturaAnterior;

    void Awake()
    {
        area = GetComponent<RectTransform>();
    }

    void Update()
    {
        // só recalcula quando o tamanho da tela muda (ex.: janela redimensionada)
        if (Screen.width == larguraAnterior && Screen.height == alturaAnterior)
        {
            return;
        }

        larguraAnterior = Screen.width;
        alturaAnterior = Screen.height;

        // quanto dá pra aumentar a arena sem passar da tela (pode ser quebrado, tipo 2,5x).
        // o "f" faz a divisão com casas decimais; sem ele, 1600 / 640 daria 2 em vez de 2,5
        float zoom = Mathf.Min((float)Screen.width / resolucaoX, (float)Screen.height / resolucaoY);
        float larguraArena = resolucaoX * zoom;
        float alturaArena = resolucaoY * zoom;

        // tamanho de cada barra preta, em fração da tela (0 = sem barra)
        float margemX = Mathf.Max(0f, (Screen.width - larguraArena) / 2f / Screen.width);
        float margemY = Mathf.Max(0f, (Screen.height - alturaArena) / 2f / Screen.height);

        // as âncoras vão de uma borda da arena até a outra
        area.anchorMin = new Vector2(margemX, margemY);
        area.anchorMax = new Vector2(1f - margemX, 1f - margemY);
        area.offsetMin = Vector2.zero;
        area.offsetMax = Vector2.zero;
    }
}
