using TMPro;
using Unity.Netcode;
using UnityEngine;

// Ponte entre o jogador e a rede (só faz algo no modo online).
// O host escreve o estado (velocidade, faca, vida) e o cliente lê para desenhar igual.
// O cliente manda pro host só as teclas que está apertando.
public class JogadorRede : NetworkBehaviour
{
    private readonly NetworkVariable<Vector2> velocidade = new NetworkVariable<Vector2>();
    private readonly NetworkVariable<bool> empurrado = new NetworkVariable<bool>();
    private readonly NetworkVariable<float> fracaoFaca = new NetworkVariable<float>();
    private readonly NetworkVariable<int> vidas = new NetworkVariable<int>(3);

    [Header("Marcador \"VOCÊ\" (só aparece no online)")]
    [SerializeField] private TMP_FontAsset fonte;
    [SerializeField] private Material materialFonte;       // o preset com contorno
    [SerializeField] private float alturaMarcador = 0.9f;  // acima da barrinha da faca (que fica em 0.6)
    [SerializeField] private float tamanhoMarcador = 2.5f;

    private Rigidbody2D corpo;
    private MovimentoJogador movimento;
    private ArmaJogador arma;
    private VidaJogador vida;
    private CombateJogador combate;

    // no host: a direção que o cliente mandou
    public Vector2 DirecaoRemota { get; private set; }

    // no cliente: o que o host mandou
    public Vector2 Velocidade => velocidade.Value;
    public bool Empurrado => empurrado.Value;
    public float FracaoFaca => fracaoFaca.Value;

    void Awake()
    {
        corpo = GetComponent<Rigidbody2D>();
        movimento = GetComponent<MovimentoJogador>();
        arma = GetComponent<ArmaJogador>();
        vida = GetComponent<VidaJogador>();
        combate = GetComponent<CombateJogador>();
    }

    public override void OnNetworkSpawn()
    {
        // o host controla o J1 e o convidado o J2: marca o personagem de quem está jogando aqui
        bool controladoPorMim = IsServer ? !movimento.EhJogador2 : movimento.EhJogador2;
        if (controladoPorMim)
        {
            CriarMarcadorVoce();
        }

        if (IsServer)
        {
            return;
        }

        vida.DefinirVidasRemoto(vidas.Value);
        vidas.OnValueChanged += AoMudarVidas;
    }

    public override void OnNetworkDespawn()
    {
        vidas.OnValueChanged -= AoMudarVidas;
    }

    private void CriarMarcadorVoce()
    {
        // TextMeshPro (sem "UGUI") = texto que fica no mundo, junto do personagem, e não no Canvas
        GameObject marcador = new GameObject("MarcadorVoce");
        marcador.transform.SetParent(transform, false);
        marcador.transform.localPosition = new Vector3(0f, alturaMarcador, 0f);

        TextMeshPro texto = marcador.AddComponent<TextMeshPro>();

        if (fonte != null)
        {
            texto.font = fonte;
        }

        if (materialFonte != null)
        {
            texto.fontSharedMaterial = materialFonte;
        }

        texto.text = "VOCÊ";
        texto.fontSize = tamanhoMarcador;
        texto.color = combate.CorNome;                 // laranja no J1, azul no J2
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.rectTransform.sizeDelta = new Vector2(3f, 0.5f);
        texto.sortingOrder = 30;                       // na frente dos personagens (o maior deles é 21)
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
        {
            return;
        }

        // a NetworkVariable só manda pela rede quando o valor muda
        velocidade.Value = corpo.linearVelocity;
        empurrado.Value = movimento.SendoEmpurrado;
        fracaoFaca.Value = arma.FracaoRestante;
        vidas.Value = vida.Vidas;
    }

    private void AoMudarVidas(int anterior, int atual)
    {
        vida.DefinirVidasRemoto(atual);
    }

    // ---------- RPCs (chamadas de função pela rede) ----------

    // cliente → host: "estou apertando para esta direção"
    [Rpc(SendTo.Server)]
    public void EnviarDirecaoRpc(Vector2 direcao)
    {
        DirecaoRemota = Vector2.ClampMagnitude(direcao, 1f);
    }

    // host → cliente: o jogador parou (fim de partida)
    [Rpc(SendTo.NotServer)]
    public void PararRpc()
    {
        combate.Parar();
    }

    // host → cliente: o jogador morreu (toca a animação de morte)
    [Rpc(SendTo.NotServer)]
    public void MorrerRpc()
    {
        combate.Morrer();
    }
}
