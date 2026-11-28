using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [SerializeField] private AudioSource fonteSom;
    [SerializeField] private AudioClip somJogar;
    [SerializeField] private AudioClip somSair;
    [SerializeField] private AudioSource musica;

    [Header("Painéis")]
    [SerializeField] private GameObject painelComoJogar;
    [SerializeField] private GameObject painelCreditos;
    [SerializeField] private GameObject painelModo;     // LOCAL ou ONLINE
    [SerializeField] private GameObject painelOnline;   // criar sala / entrar com código

    private bool acaoEmAndamento; // evita clicar duas vezes enquanto o som toca

    void Awake()
    {
        // os painéis sempre começam fechados, mesmo se ficaram abertos no editor
        FecharPaineis();
    }

    // botão JOGAR: agora pergunta o modo
    public void Jogar()
    {
        AbrirPainel(painelModo);
    }

    // botão LOCAL: os dois no mesmo teclado, como antes
    public void JogarLocal()
    {
        if (acaoEmAndamento) return;
        StartCoroutine(JogarComSom());
    }

    // botão ONLINE: troca o painel de modo pelo painel online
    public void AbrirOnline()
    {
        if (acaoEmAndamento) return;
        TocarClique();
        MostrarPainelOnline();
    }

    // abre o painel online sem som (usado também quando a conexão cai)
    public void MostrarPainelOnline()
    {
        FecharPaineis();
        painelOnline.SetActive(true);
    }

    public void AbrirComoJogar()
    {
        AbrirPainel(painelComoJogar);
    }

    public void AbrirCreditos()
    {
        AbrirPainel(painelCreditos);
    }

    // chamado pelo botão VOLTAR dos painéis
    public void Voltar()
    {
        fonteSom.PlayOneShot(somSair);
        FecharPaineis();
    }

    public void TocarClique()
    {
        fonteSom.PlayOneShot(somJogar);
    }

    private void AbrirPainel(GameObject painel)
    {
        if (acaoEmAndamento) return;
        TocarClique();
        painel.SetActive(true);
    }

    private void FecharPaineis()
    {
        painelComoJogar.SetActive(false);
        painelCreditos.SetActive(false);
        painelModo.SetActive(false);
        painelOnline.SetActive(false);
    }

    public void Sair()
    {
        if (acaoEmAndamento) return;
        StartCoroutine(SairComSom());
    }

    private IEnumerator JogarComSom()
    {
        acaoEmAndamento = true;
        fonteSom.PlayOneShot(somJogar);

        float duracao = somJogar.length;
        float volumeInicial = musica.volume;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += Time.deltaTime;
            // vai de volumeInicial até 0 conforme o tempo passa
            musica.volume = Mathf.Lerp(volumeInicial, 0f, tempo / duracao);
            yield return null; // espera só 1 frame e repete
        }

        SceneManager.LoadScene("Arena");
    }

    private IEnumerator SairComSom()
    {
        acaoEmAndamento = true;
        fonteSom.PlayOneShot(somSair);

        yield return new WaitForSeconds(somSair.length);

        Debug.Log("Botao Sair acionado.");
        Application.Quit();
    }
}
