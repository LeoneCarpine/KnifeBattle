using Unity.Netcode;
using UnityEngine;

public class FacaColetavel : MonoBehaviour
{
    private bool coletada;

    void OnTriggerEnter2D(Collider2D outro)
    {
        TentarColetar(outro);
    }

    // continua tentando enquanto o jogador estiver em cima:
    // se ele já tinha uma faca e ela acabar, pega esta sem precisar sair e voltar
    void OnTriggerStay2D(Collider2D outro)
    {
        TentarColetar(outro);
    }

    private void TentarColetar(Collider2D outro)
    {
        // no online, só o host decide quem pegou a faca
        if (coletada || !ModoJogo.TemAutoridade)
        {
            return;
        }

        ArmaJogador jogador = outro.GetComponent<ArmaJogador>();

        if (jogador == null)
        {
            return;
        }

        if (jogador.TentarPegarFaca())
        {
            coletada = true;

            if (ModoJogo.Online)
            {
                GetComponent<NetworkObject>().Despawn();   // some nos dois PCs
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}