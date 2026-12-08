using Unity.Netcode;

// Responde "em que modo estamos?" para os outros scripts.
// Local: tudo roda nesta máquina, como sempre foi.
// Online: o HOST decide tudo (facas, golpes, vida) e o CLIENTE só mostra o que o host manda.
public static class ModoJogo
{
    // true quando existe uma partida online rodando (host ou cliente)
    public static bool Online
    {
        get
        {
            NetworkManager rede = NetworkManager.Singleton;
            return rede != null && rede.IsListening;
        }
    }

    // true no PC de quem criou a sala
    public static bool SouHost => Online && NetworkManager.Singleton.IsServer;

    // quem "manda" no jogo: no modo local é esta máquina; no online, só o host
    public static bool TemAutoridade => !Online || NetworkManager.Singleton.IsServer;
}
