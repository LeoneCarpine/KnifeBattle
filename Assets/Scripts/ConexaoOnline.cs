using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

// Cuida da conexão online: criar sala, entrar com código e sair.
// É criado sozinho na primeira vez que alguém clica em "Criar sala" ou "Entrar"
// e sobrevive às trocas de cena (DontDestroyOnLoad).
public class ConexaoOnline : MonoBehaviour
{
    // "dtls" = conexão UDP criptografada pelo Relay (serve pra PC)
    private const string TipoConexao = "dtls";
    private const string CenaArena = "Arena";
    private const string CenaMenu = "MenuInicial";

    // texto que o menu mostra quando a partida acaba por queda de conexão
    public static string MensagemParaMenu;

    private static ConexaoOnline instancia;

    private NetworkManager rede;
    private UnityTransport transporte;
    private bool saindoDeProposito;

    // ---------- chamadas pelo menu ----------

    public static async Task<string> CriarSala(GameObject prefabFaca)
    {
        ConexaoOnline conexao = Preparar(prefabFaca);
        await conexao.EsperarDesligar();
        await EntrarNosServicos();

        // pede ao Relay um espaço para 1 convidado e o código de convite dele
        Allocation alocacao = await RelayService.Instance.CreateAllocationAsync(1);
        string codigo = await RelayService.Instance.GetJoinCodeAsync(alocacao.AllocationId);

        conexao.transporte.SetRelayServerData(alocacao.ToRelayServerData(TipoConexao));
        conexao.saindoDeProposito = false;

        if (!conexao.rede.StartHost())
        {
            throw new Exception("O NetworkManager não conseguiu iniciar o host.");
        }

        return codigo;
    }

    public static async Task EntrarNaSala(string codigo, GameObject prefabFaca)
    {
        ConexaoOnline conexao = Preparar(prefabFaca);
        await conexao.EsperarDesligar();
        await EntrarNosServicos();

        // se o código estiver errado ou a sala não existir mais, dá erro aqui
        JoinAllocation alocacao = await RelayService.Instance.JoinAllocationAsync(codigo);

        conexao.transporte.SetRelayServerData(alocacao.ToRelayServerData(TipoConexao));
        conexao.saindoDeProposito = false;

        if (!conexao.rede.StartClient())
        {
            throw new Exception("O NetworkManager não conseguiu iniciar o cliente.");
        }
    }

    // fecha a conexão (botão Voltar, Menu inicial ou queda)
    public static void Desconectar()
    {
        if (instancia == null)
        {
            return;
        }

        instancia.saindoDeProposito = true;

        if (instancia.rede.IsListening)
        {
            instancia.rede.Shutdown();
        }
    }

    // ---------- preparação ----------

    private static ConexaoOnline Preparar(GameObject prefabFaca)
    {
        if (instancia != null)
        {
            return instancia;
        }

        // cria o objeto desligado, configura tudo e só depois liga,
        // assim o NetworkManager já acorda com o transporte certo
        GameObject objeto = new GameObject("ConexaoOnline");
        objeto.SetActive(false);
        DontDestroyOnLoad(objeto);

        instancia = objeto.AddComponent<ConexaoOnline>();
        instancia.transporte = objeto.AddComponent<UnityTransport>();
        instancia.rede = objeto.AddComponent<NetworkManager>();
        instancia.rede.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = instancia.transporte,
            // 60 atualizações por segundo (o padrão é 30): a posição do outro jogador
            // chega com metade do intervalo e aparece menos atrasada na tela
            TickRate = 60
        };

        objeto.SetActive(true);

        // a faca é criada pelo host durante a partida, então os dois lados precisam conhecê-la
        instancia.rede.AddNetworkPrefab(prefabFaca);

        instancia.rede.OnClientConnectedCallback += instancia.AoConectar;
        instancia.rede.OnClientDisconnectCallback += instancia.AoDesconectar;

        return instancia;
    }

    private static async Task EntrarNosServicos()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            // um "perfil" diferente a cada vez evita que dois jogadores no mesmo PC
            // (Multiplayer Play Mode) entrem com a mesma conta anônima
            InitializationOptions opcoes = new InitializationOptions();
            opcoes.SetProfile("jogador" + UnityEngine.Random.Range(0, 1000000));
            await UnityServices.InitializeAsync(opcoes);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    // se uma conexão anterior ainda está fechando, espera ela terminar
    private async Task EsperarDesligar()
    {
        while (rede.ShutdownInProgress || rede.IsListening)
        {
            await Task.Yield();
        }
    }

    // ---------- eventos da rede ----------

    private void AoConectar(ulong idCliente)
    {
        // o convidado chegou: o host leva os dois para a arena
        if (rede.IsServer && idCliente != NetworkManager.ServerClientId)
        {
            rede.SceneManager.LoadScene(CenaArena, LoadSceneMode.Single);
        }
    }

    private void AoDesconectar(ulong idCliente)
    {
        if (saindoDeProposito)
        {
            return;
        }

        MensagemParaMenu = rede.IsServer
            ? "O outro jogador saiu da partida."
            : "O host saiu ou a conexão caiu.";

        Desconectar();
        SceneManager.LoadScene(CenaMenu);
    }
}
