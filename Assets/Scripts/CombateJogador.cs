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

    void Awake()
    {
        Arma = GetComponent<ArmaJogador>();
        Vida = GetComponent<VidaJogador>();
        rede = GetComponent<JogadorRede>();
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