using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ponte entre o jogador e a rede (só faz algo no modo online).
// Cada um move o PRÓPRIO personagem no seu PC (sem esperar o host), e a posição vai pela rede.
// O host continua decidindo o jogo: facas, golpes, vida e fim de partida.
public class JogadorRede : NetworkBehaviour
{
    // escritas pelo DONO do personagem (quem controla ele)
    private readonly NetworkVariable<Vector2> velocidade = new NetworkVariable<Vector2>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<bool> empurrado = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    // escritas pelo HOST (regras do jogo)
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

    // o que o dono do personagem mandou (usado por quem só assiste)
    public Vector2 Velocidade => velocidade.Value;
    public bool Empurrado => empurrado.Value;

    // o que o host mandou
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
            // o J2 começa sendo do host; quando o convidado terminar de carregar a arena,
            // o host passa o J2 pra ele (aí o PC do convidado move o J2 na hora)
            if (movimento.EhJogador2)
            {
                NetworkManager.SceneManager.OnLoadEventCompleted += AoTerminarDeCarregar;
            }
            return;
        }

        vida.DefinirVidasRemoto(vidas.Value);
        vidas.OnValueChanged += AoMudarVidas;
    }

    public override void OnNetworkDespawn()
    {
        vidas.OnValueChanged -= AoMudarVidas;

        if (IsServer && NetworkManager != null && NetworkManager.SceneManager != null)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted -= AoTerminarDeCarregar;
        }
    }

    private void AoTerminarDeCarregar(string cena, LoadSceneMode modo,
        List<ulong> clientesQueCarregaram, List<ulong> clientesAtrasados)
    {
        NetworkManager.SceneManager.OnLoadEventCompleted -= AoTerminarDeCarregar;

        foreach (ulong idCliente in clientesQueCarregaram)
        {
            if (idCliente != NetworkManager.ServerClientId)
            {
                NetworkObject.ChangeOwnership(idCliente);
                return;
            }
        }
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
        if (!IsSpawned)
        {
            return;
        }

        // a NetworkVariable só manda pela rede quando o valor muda
        if (IsOwner)
        {
            velocidade.Value = corpo.linearVelocity;
            empurrado.Value = movimento.SendoEmpurrado;
        }

        if (IsServer)
        {
            fracaoFaca.Value = arma.FracaoRestante;
            vidas.Value = vida.Vidas;
        }
    }

    private void AoMudarVidas(int anterior, int atual)
    {
        vida.DefinirVidasRemoto(atual);
    }

    // ---------- RPCs (chamadas de função pela rede) ----------

    // host → dono do personagem: "você foi empurrado" (só o dono mexe na física dele)
    [Rpc(SendTo.Owner)]
    public void EmpurrarRpc(Vector2 direcao, float forca, float duracao)
    {
        movimento.Empurrar(direcao, forca, duracao);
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
