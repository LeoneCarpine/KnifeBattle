using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class MovimentoJogador : MonoBehaviour
{
    public enum TipoControle
    {
        WASD,
        Setas
    }

    // no modo local: WASD = Jogador 1, Setas = Jogador 2
    // no online o mesmo campo diz quem é quem: WASD = host, Setas = convidado
    [SerializeField] private TipoControle controles = TipoControle.WASD;
    [SerializeField] private float velocidade = 4f;

    private Rigidbody2D corpo;
    private JogadorRede rede;
    private Vector2 direcao;
    private Vector2 ultimaDirecaoEnviada;

    // empurrão: enquanto o tempo não acaba, as teclas são ignoradas
    private Vector2 velocidadeEmpurrao;
    private float tempoEmpurrao;
    private float duracaoEmpurrao;

    public bool SendoEmpurrado => tempoEmpurrao > 0f;
    private bool EhJogador2 => controles == TipoControle.Setas;

    // guarda o Rigidbody2D pra controlar a velocidade na física
    void Awake()
    {
        corpo = GetComponent<Rigidbody2D>();
        rede = GetComponent<JogadorRede>();
    }

    void Update()
    {
        if (ModoJogo.Online)
        {
            AtualizarOnline();
            return;
        }

        bool wasd = controles == TipoControle.WASD;
        direcao = LerTeclado(wasd, !wasd);
    }

    private void AtualizarOnline()
    {
        // o host controla o J1 e o convidado controla o J2; os dois usam WASD ou setas
        bool controladoPorMim = ModoJogo.SouHost ? !EhJogador2 : EhJogador2;
        Vector2 entrada = controladoPorMim ? LerTeclado(true, true) : Vector2.zero;

        if (ModoJogo.SouHost)
        {
            // o J2 anda com a direção que chegou do convidado
            direcao = EhJogador2 && rede != null ? rede.DirecaoRemota : entrada;
            return;
        }

        // convidado: não move nada aqui, só avisa o host quando a direção muda
        direcao = Vector2.zero;

        if (controladoPorMim && rede != null && rede.IsSpawned && entrada != ultimaDirecaoEnviada)
        {
            rede.EnviarDirecaoRpc(entrada);
            ultimaDirecaoEnviada = entrada;
        }
    }

    private Vector2 LerTeclado(bool usarWasd, bool usarSetas)
    {
        Vector2 resultado = Vector2.zero;
        Keyboard teclado = Keyboard.current;

        if (teclado == null)
        {
            return resultado;
        }

        if ((usarWasd && teclado[Key.W].isPressed) || (usarSetas && teclado[Key.UpArrow].isPressed))
        {
            resultado.y += 1f;
        }

        if ((usarWasd && teclado[Key.S].isPressed) || (usarSetas && teclado[Key.DownArrow].isPressed))
        {
            resultado.y -= 1f;
        }

        if ((usarWasd && teclado[Key.A].isPressed) || (usarSetas && teclado[Key.LeftArrow].isPressed))
        {
            resultado.x -= 1f;
        }

        if ((usarWasd && teclado[Key.D].isPressed) || (usarSetas && teclado[Key.RightArrow].isPressed))
        {
            resultado.x += 1f;
        }

        return Vector2.ClampMagnitude(resultado, 1f);
    }

    //config velocidade nos intervalos da simulação física
    void FixedUpdate()
    {
        // no online, a física só roda no host; o convidado recebe a posição pronta
        if (!ModoJogo.TemAutoridade)
        {
            return;
        }

        if (SendoEmpurrado)
        {
            // começa com força total e vai perdendo força até parar
            float forcaRestante = tempoEmpurrao / duracaoEmpurrao;
            corpo.linearVelocity = velocidadeEmpurrao * forcaRestante;
            tempoEmpurrao -= Time.fixedDeltaTime;
            return;
        }

        corpo.linearVelocity = direcao * velocidade;
    }

    public void Empurrar(Vector2 direcaoEmpurrao, float forca, float duracao)
    {
        velocidadeEmpurrao = direcaoEmpurrao.normalized * forca;
        duracaoEmpurrao = duracao;
        tempoEmpurrao = duracao;
    }
}
