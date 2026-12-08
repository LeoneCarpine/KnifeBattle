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

    // borda de dentro das paredes da Arena (metade da largura e da altura da área livre).
    // Paredes laterais: centro em x = ±9,5 e 1 de largura → borda em ±9.
    // Paredes de cima/baixo: centro em y = ±5,5 e 2 de altura → borda em ±4,5.
    [SerializeField] private Vector2 limiteArena = new Vector2(9f, 4.5f);

    private Rigidbody2D corpo;
    private Collider2D colisor;
    private ContactFilter2D filtroParedes;
    private readonly RaycastHit2D[] acertos = new RaycastHit2D[4];
    private JogadorRede rede;
    private Vector2 direcao;

    // empurrão: enquanto o tempo não acaba, as teclas são ignoradas
    private Vector2 velocidadeEmpurrao;
    private float tempoEmpurrao;
    private float duracaoEmpurrao;

    public bool SendoEmpurrado => tempoEmpurrao > 0f;
    public bool EhJogador2 => controles == TipoControle.Setas;

    // guarda o Rigidbody2D pra controlar a velocidade na física
    void Awake()
    {
        corpo = GetComponent<Rigidbody2D>();
        colisor = GetComponent<Collider2D>();
        rede = GetComponent<JogadorRede>();

        // o "olhar à frente" do empurrão ignora triggers (facas no chão)
        filtroParedes = new ContactFilter2D();
        filtroParedes.useTriggers = false;
        filtroParedes.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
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
        // cada um move o próprio personagem no seu PC, na hora, com WASD ou setas.
        // o host não mexe no J2 enquanto ainda não passou ele pro convidado.
        bool controladoPorMim = rede != null && rede.IsSpawned && rede.IsOwner
            && !(ModoJogo.SouHost && EhJogador2);

        direcao = controladoPorMim ? LerTeclado(true, true) : Vector2.zero;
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
        // no online, só o dono do personagem roda a física dele;
        // nos outros PCs a posição chega pronta pela rede (Network Transform)
        if (ModoJogo.Online && (rede == null || !rede.IsSpawned || !rede.IsOwner))
        {
            return;
        }

        if (SendoEmpurrado)
        {
            // começa com força total e vai perdendo força até parar
            float forcaRestante = tempoEmpurrao / duracaoEmpurrao;
            Vector2 velocidadeAgora = velocidadeEmpurrao * forcaRestante;

            // se tem parede no caminho deste passo, o empurrão acaba encostado nela
            if (ParedeNoCaminho(velocidadeAgora))
            {
                tempoEmpurrao = 0f;
                corpo.linearVelocity = Vector2.zero;
            }
            else
            {
                corpo.linearVelocity = velocidadeAgora;
                tempoEmpurrao -= Time.fixedDeltaTime;
            }

            ManterDentroDaArena();
            return;
        }

        corpo.linearVelocity = direcao * velocidade;
        ManterDentroDaArena();
    }

    // "Olha" na direção do movimento, a distância de um passo da física (mais uma folga).
    // As paredes não têm Rigidbody2D; o outro jogador tem, então ele não conta como parede.
    private bool ParedeNoCaminho(Vector2 velocidadeAgora)
    {
        if (velocidadeAgora.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        float distancia = velocidadeAgora.magnitude * Time.fixedDeltaTime + 0.05f;
        int quantidade = corpo.Cast(velocidadeAgora.normalized, filtroParedes, acertos, distancia);

        for (int i = 0; i < quantidade; i++)
        {
            if (acertos[i].rigidbody == null)
            {
                return true;
            }
        }

        return false;
    }

    // Trava de segurança: se, por qualquer motivo, o personagem passar da borda,
    // ele volta pra dentro (a conta usa o tamanho do colisor dele)
    private void ManterDentroDaArena()
    {
        Vector2 metade = colisor.bounds.extents;
        Vector2 posicao = corpo.position;
        Vector2 limitada = new Vector2(
            Mathf.Clamp(posicao.x, -limiteArena.x + metade.x, limiteArena.x - metade.x),
            Mathf.Clamp(posicao.y, -limiteArena.y + metade.y, limiteArena.y - metade.y));

        if (limitada != posicao)
        {
            corpo.position = limitada;
        }
    }

    public void Empurrar(Vector2 direcaoEmpurrao, float forca, float duracao)
    {
        // online: se este personagem é controlado no outro PC, manda o empurrão pra lá
        if (ModoJogo.Online && rede != null && rede.IsSpawned && !rede.IsOwner)
        {
            rede.EmpurrarRpc(direcaoEmpurrao, forca, duracao);
            return;
        }

        velocidadeEmpurrao = direcaoEmpurrao.normalized * forca;
        duracaoEmpurrao = duracao;
        tempoEmpurrao = duracao;
    }
}
