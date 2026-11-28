using UnityEngine;

public class ArmaJogador : MonoBehaviour
{
    [SerializeField] private GameObject facaNaMao;
    [SerializeField] private float duracaoFaca = 5f;

    private float tempoRestante;
    private JogadorRede rede;
    private float fracaoRemota;   // no convidado: quanto da faca o host disse que resta

    public bool TemFaca { get; private set; }

    // de 1 (acabou de pegar) até 0 (vai sumir)
    public float FracaoRestante
    {
        get
        {
            if (!ModoJogo.TemAutoridade)
            {
                return fracaoRemota;
            }

            return TemFaca ? tempoRestante / duracaoFaca : 0f;
        }
    }

    void Awake()
    {
        rede = GetComponent<JogadorRede>();
        RemoverFaca();
    }

    void Update()
    {
        if (!ModoJogo.TemAutoridade)
        {
            CopiarDoHost();
            return;
        }

        if (!TemFaca)
        {
            return;
        }

        tempoRestante -= Time.deltaTime;

        if (tempoRestante <= 0f)
        {
            RemoverFaca();
        }
    }

    // convidado: só mostra a faca na mão quando o host diz que ele tem
    private void CopiarDoHost()
    {
        fracaoRemota = rede != null ? rede.FracaoFaca : 0f;
        TemFaca = fracaoRemota > 0f;

        if (facaNaMao.activeSelf != TemFaca)
        {
            facaNaMao.SetActive(TemFaca);
        }
    }

    public bool TentarPegarFaca()
    {
        if (TemFaca)
        {
            return false;
        }

        TemFaca = true;
        tempoRestante = duracaoFaca;
        facaNaMao.SetActive(true);

        return true;
    }

    public void RemoverFaca()
    {
        TemFaca = false;
        tempoRestante = 0f;
        facaNaMao.SetActive(false);
    }
}
