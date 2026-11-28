using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Botões do painel "JOGAR ONLINE": criar sala, entrar com código e voltar.
public class MenuOnline : MonoBehaviour
{
    [SerializeField] private MenuController menu;
    [SerializeField] private GameObject prefabFaca;   // a FacaChao: os dois PCs precisam conhecer

    [Header("Painel online")]
    [SerializeField] private TMP_Text textoStatus;
    [SerializeField] private TMP_InputField campoCodigo;
    [SerializeField] private Button botaoCriar;
    [SerializeField] private Button botaoEntrar;

    private const string TextoInicial =
        "Crie uma sala e mande o código pro seu amigo,\nou digite o código que ele te mandou.";

    void Start()
    {
        // voltou pro menu porque a conexão caiu? abre o painel online e explica o motivo
        if (!string.IsNullOrEmpty(ConexaoOnline.MensagemParaMenu))
        {
            menu.MostrarPainelOnline();
            MostrarStatus($"<color=#E24A3B>{ConexaoOnline.MensagemParaMenu}</color>");
            ConexaoOnline.MensagemParaMenu = null;
        }
        else
        {
            MostrarStatus(TextoInicial);
        }
    }

    public async void CriarSala()
    {
        menu.TocarClique();
        TravarBotoes(true);
        MostrarStatus("Criando sala...");

        try
        {
            string codigo = await ConexaoOnline.CriarSala(prefabFaca);

            if (this == null) return;   // a cena mudou enquanto esperava
            MostrarStatus($"Código da sala:\n<size=200%><color=#FFD447>{codigo}</color></size>\n\nAguardando o outro jogador...");
        }
        catch (Exception erro)
        {
            Debug.LogException(erro);
            ConexaoOnline.Desconectar();

            if (this == null) return;
            MostrarStatus("<color=#E24A3B>Não deu pra criar a sala.\nConfira sua internet e tente de novo.</color>");
            TravarBotoes(false);
        }
    }

    public async void EntrarNaSala()
    {
        // os códigos do Relay são letras maiúsculas e números
        string codigo = campoCodigo.text.Trim().ToUpperInvariant();

        if (codigo.Length == 0)
        {
            MostrarStatus("<color=#E24A3B>Digite o código da sala.</color>");
            return;
        }

        menu.TocarClique();
        TravarBotoes(true);
        MostrarStatus("Entrando na sala...");

        try
        {
            await ConexaoOnline.EntrarNaSala(codigo, prefabFaca);

            if (this == null) return;
            MostrarStatus("Conectado! Indo para a arena...");
        }
        catch (Exception erro)
        {
            Debug.LogException(erro);
            ConexaoOnline.Desconectar();

            if (this == null) return;
            MostrarStatus("<color=#E24A3B>Código inválido ou a sala não existe mais.</color>");
            TravarBotoes(false);
        }
    }

    // botão VOLTAR do painel online: cancela a sala (se tiver) e fecha o painel
    public void Voltar()
    {
        ConexaoOnline.Desconectar();
        TravarBotoes(false);
        MostrarStatus(TextoInicial);
        menu.Voltar();
    }

    private void TravarBotoes(bool travar)
    {
        botaoCriar.interactable = !travar;
        botaoEntrar.interactable = !travar;
        campoCodigo.interactable = !travar;
    }

    private void MostrarStatus(string texto)
    {
        textoStatus.text = texto;
    }
}
