using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using Unity.Netcode;
using UnityEngine.InputSystem;

// NetworkBehaviour = MonoBehaviour que também sabe mandar mensagens pela rede.
// No modo local ele funciona igual a antes.
public class GerenciadorPartida : NetworkBehaviour
{
    private const int SomGolpe = 0, SomMorte = 1, SomFacasAnuladas = 2;

    [SerializeField] private float pausaAntesDoResultado = 0.5f;
    [SerializeField] private GameObject painelResultado;
    [SerializeField] private TMP_Text textoVencedor;
    [SerializeField] private GameObject botaoReiniciar;   // escondido pro convidado no online

    [Header("Menu de pausa (Esc ou botão II)")]
    [SerializeField] private GameObject painelPausa;
    [SerializeField] private TMP_Text textoTituloPausa;
    [SerializeField] private TMP_Text textoBotaoSair;
    [SerializeField] private GameObject botaoPausa;
    [SerializeField] private AudioClip somAbrirPausa;   // ao abrir o menu (botão de pausa ou Esc)
    [SerializeField] private AudioClip somContinuar;    // ao fechar (CONTINUAR ou Esc de novo)
    private bool partidaEncerrada;
    public bool Encerrada => partidaEncerrada;
    private bool trocandoDeCena;  // evita clicar duas vezes enquanto o som toca
    [Header("Sons")]
    [SerializeField] private AudioSource fonteSom;
    [SerializeField] private AudioClip somGolpe;
    [SerializeField] private AudioClip somMorte;
    [SerializeField] private AudioClip somFacasAnuladas;

    [Header("Sons dos botões da tela de vitória")]
    [SerializeField] private AudioClip somReiniciar;
    [SerializeField] private AudioClip somMenu;

    [Header("Empurrão")]
    [SerializeField] private float forcaEmpurrao = 10f;     // velocidade inicial do empurrão
    [SerializeField] private float duracaoEmpurrao = 0.2f;  // quanto tempo ele dura

    void Awake()
    {
        partidaEncerrada = false;
        painelResultado.SetActive(false);

        // garante que o jogo não começa congelado (se alguém saiu com ele pausado)
        Time.timeScale = 1f;

        if (painelPausa != null)
        {
            painelPausa.SetActive(false);
        }
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;

        if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
        {
            AlternarPausa();
        }
    }

    // ---------- menu de pausa ----------

    // Esc ou botão II: abre o menu se estiver fechado, fecha se estiver aberto
    public void AlternarPausa()
    {
        if (painelPausa == null || partidaEncerrada || trocandoDeCena)
        {
            return;
        }

        if (painelPausa.activeSelf)
        {
            ContinuarPartida();
            return;
        }

        if (ModoJogo.Online)
        {
            // no online não dá pra congelar o jogo do outro: o menu abre, mas a partida continua
            textoTituloPausa.text = "MENU\n<size=45%>A partida continua rolando!</size>";
            textoBotaoSair.text = "ABANDONAR";
        }
        else
        {
            // timeScale 0 = o tempo do jogo para (física, facas caindo, contagem da faca)
            Time.timeScale = 0f;
            textoTituloPausa.text = "PAUSADO";
            textoBotaoSair.text = "SAIR DA PARTIDA";
        }

        // o som toca mesmo com o jogo pausado: o timeScale não afeta o áudio
        Tocar(somAbrirPausa);
        painelPausa.SetActive(true);
    }

    public void ContinuarPartida()
    {
        Tocar(somContinuar);
        Time.timeScale = 1f;
        painelPausa.SetActive(false);
    }

    // SAIR DA PARTIDA (local) ou ABANDONAR (online): os dois voltam pro menu inicial
    public void SairDaPartida()
    {
        Time.timeScale = 1f;   // o som do botão precisa do tempo andando pra terminar
        VoltarAoMenu();
    }

    // só é chamado no modo local ou no host (o CombateJogador já filtra)
    public void ResolverContato(
        CombateJogador jogadorA,
        CombateJogador jogadorB)
    {
        if (partidaEncerrada)
        {
            return;
        }

        bool aTemFaca = jogadorA.Arma.TemFaca;
        bool bTemFaca = jogadorB.Arma.TemFaca;

        if (aTemFaca && bTemFaca)
        {
            jogadorA.Arma.RemoverFaca();
            jogadorB.Arma.RemoverFaca();

            TocarParaTodos(SomFacasAnuladas);
            Empurrar(jogadorA, jogadorB);
            Empurrar(jogadorB, jogadorA);
            return;
        }

        if (aTemFaca)
        {
            Golpear(jogadorA, jogadorB);
        }
        else if (bTemFaca)
        {
            Golpear(jogadorB, jogadorA);
        }
    }

    private void Golpear(CombateJogador atacante, CombateJogador alvo)
    {
        // alvo ainda piscando: o golpe não conta, e o atacante continua com a faca
        if (alvo.Vida.Invencivel)
        {
            return;
        }

        atacante.Arma.RemoverFaca();

        bool morreu = alvo.Vida.TomarDano();
        if (morreu)
        {
            TocarParaTodos(SomMorte);
            EncerrarPartida(atacante, alvo);
        }
        else
        {
            TocarParaTodos(SomGolpe);
            Empurrar(atacante, alvo);
        }
    }

    private void Empurrar(CombateJogador atacante, CombateJogador alvo)
    {
        // direção: de quem bateu para quem apanhou (o alvo é jogado para longe)
        Vector2 direcao = alvo.transform.position - atacante.transform.position;
        alvo.GetComponent<MovimentoJogador>().Empurrar(direcao, forcaEmpurrao, duracaoEmpurrao);
    }

    private void EncerrarPartida(CombateJogador vencedor, CombateJogador perdedor)
    {
        partidaEncerrada = true;

        vencedor.Parar();
        perdedor.Morrer();

        float espera = perdedor.DuracaoMorte + pausaAntesDoResultado;
        string cor = ColorUtility.ToHtmlStringRGB(vencedor.CorNome);
        string texto = $"<color=#{cor}>{vencedor.Nome}</color>\nVENCEU!";

        StartCoroutine(MostrarResultado(texto, espera));

        if (ModoJogo.SouHost)
        {
            MostrarResultadoRpc(texto, espera);
        }
    }

    // host → convidado: mostra a mesma tela de vitória
    [Rpc(SendTo.NotServer)]
    private void MostrarResultadoRpc(string texto, float espera)
    {
        partidaEncerrada = true;
        StartCoroutine(MostrarResultado(texto, espera));
    }

    private IEnumerator MostrarResultado(string texto, float espera)
    {
        // deixa a animação de morte terminar antes de cobrir a tela
        yield return new WaitForSeconds(espera);

        // no online, só o host pode reiniciar (ele leva os dois juntos para a nova partida)
        bool convidado = ModoJogo.Online && !ModoJogo.SouHost;

        if (botaoReiniciar != null)
        {
            botaoReiniciar.SetActive(!convidado);
        }

        if (convidado)
        {
            texto += "\n<size=50%>Aguardando o host...</size>";
        }

        // fim de partida: fecha o menu de pausa (se estava aberto) e some com o botão II
        if (painelPausa != null)
        {
            Time.timeScale = 1f;
            painelPausa.SetActive(false);
        }

        if (botaoPausa != null)
        {
            botaoPausa.SetActive(false);
        }

        textoVencedor.text = texto;
        painelResultado.SetActive(true);
    }

    public void ReiniciarPartida()
    {
        if (trocandoDeCena) return;
        StartCoroutine(TrocarCenaComSom(somReiniciar, "Arena"));
    }

    public void VoltarAoMenu()
    {
        if (trocandoDeCena) return;
        StartCoroutine(TrocarCenaComSom(somMenu, "MenuInicial"));
    }

    // toca o som do botão e só troca de cena quando ele termina
    // (se trocar na hora, a cena some e o som é cortado no meio)
    private IEnumerator TrocarCenaComSom(AudioClip som, string cena)
    {
        trocandoDeCena = true;
        Tocar(som);

        if (som != null)
        {
            yield return new WaitForSeconds(som.length);
        }

        if (!ModoJogo.Online)
        {
            SceneManager.LoadScene(cena);
            yield break;
        }

        if (cena == "MenuInicial")
        {
            // sair da partida online: fecha a conexão e volta sozinho pro menu
            ConexaoOnline.Desconectar();
            SceneManager.LoadScene(cena);
        }
        else if (ModoJogo.SouHost)
        {
            // reiniciar online: o host carrega a arena pela rede e o convidado vem junto
            NetworkManager.SceneManager.LoadScene(cena, LoadSceneMode.Single);
        }
    }

    // som de jogo: toca aqui e, se for o host, manda o convidado tocar também
    private void TocarParaTodos(int idSom)
    {
        Tocar(SomPorId(idSom));

        if (ModoJogo.SouHost)
        {
            TocarSomRpc(idSom);
        }
    }

    [Rpc(SendTo.NotServer)]
    private void TocarSomRpc(int idSom)
    {
        Tocar(SomPorId(idSom));
    }

    private AudioClip SomPorId(int idSom)
    {
        switch (idSom)
        {
            case SomGolpe: return somGolpe;
            case SomMorte: return somMorte;
            default: return somFacasAnuladas;
        }
    }

    private void Tocar(AudioClip som)
    {
        // se algum campo ficou vazio no Inspector, só não toca (sem dar erro)
        if (fonteSom != null && som != null)
        {
            fonteSom.PlayOneShot(som);
        }
    }
}
