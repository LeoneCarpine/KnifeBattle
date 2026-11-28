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
        if (coletada)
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
            Destroy(gameObject);
        }
    }
}