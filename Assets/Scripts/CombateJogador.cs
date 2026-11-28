using UnityEngine;

public class CombateJogador : MonoBehaviour
{
    [SerializeField] private GerenciadorPartida partida;
    [SerializeField] private string nome = "Jogador 1";
    [SerializeField] private Color corNome = Color.white;

    public string Nome => nome;
    public Color CorNome => corNome;
    public float DuracaoMorte => GetComponent<AnimacaoPersonagem>().DuracaoMorte;
    public ArmaJogador Arma { get; private set; }
    public VidaJogador Vida { get; private set; }

    private JogadorRede rede;

    // online: distância máxima entre os colisores pra contar como "encostou".
    // 0.05 unidade = 1,6 pixel (a arena usa 32 pixels por unidade)
    [SerializeField] private float distanciaContatoOnline = 0.05f;
    private Collider2D meuColisor;
    private CombateJogador adversario;

    void Awake()
    {
        Arma = GetComponent<ArmaJogador>();
        Vida = GetComponent<VidaJogador>();
        rede = GetComponent<JogadorRede>();
        meuColisor = GetComponent<Collider2D>();
    }

    void Start()
    {
        // acha o outro jogador da cena
        foreach (CombateJogador jogador in FindObjectsByType<CombateJogador>(FindObjectsSortMode.None))
        {
            if (jogador != this)
            {
                adversario = jogador;
            }
        }
    }

    // No online, o personagem controlado no outro PC é movido pela rede (não pela física),
    // e aí o Unity nem sempre avisa a colisão. Então o host mede a distância entre os dois.
    void FixedUpdate()
    {
        if (!ModoJogo.SouHost || partida == null || adversario == null)
        {
            return;
        }

        ColliderDistance2D distancia = Physics2D.Distance(meuColisor, adversario.meuColisor);

        if (distancia.isValid && distancia.distance <= distanciaContatoOnline)
        {
            partida.ResolverContato(this, adversario);
        }
    }

    void OnCollisionEnter2D(Collision2D colisao)
    {
        VerificarContato(colisao);
    }

    void OnCollisionStay2D(Collision2D colisao)
    {
        VerificarContato(colisao);
    }

    private void VerificarContato(Collision2D colisao)
    {
        // no online, só o host decide quem acertou quem
        if (partida == null || !ModoJogo.TemAutoridade)
        {
            return;
        }

        CombateJogador adversario =
            colisao.gameObject.GetComponent<CombateJogador>();

        if (adversario == null)
        {
            return;
        }

        partida.ResolverContato(this, adversario);
    }

    public void Parar()
    {
        GetComponent<MovimentoJogador>().enabled = false;

        Rigidbody2D corpo = GetComponent<Rigidbody2D>();
        corpo.linearVelocity = Vector2.zero;
        corpo.simulated = false;

        Arma.RemoverFaca();

        // host: avisa o convidado pra parar este jogador também
        if (ModoJogo.SouHost && rede != null)
        {
            rede.PararRpc();
        }
    }

    public void Morrer()
    {
        Parar();
        GetComponent<AnimacaoPersonagem>().TocarMorte();

        if (ModoJogo.SouHost && rede != null)
        {
            rede.MorrerRpc();
        }
    }
}