using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GeradorFacas : MonoBehaviour
{
    [SerializeField] private GerenciadorPartida partida;
    [SerializeField] private FacaColetavel prefabFaca;

    [SerializeField] private float intervaloMinimo = 3f;
    [SerializeField] private float intervaloMaximo = 10f;
    [SerializeField] private int maximoFacas = 3;

    [SerializeField] private float alcanceHorizontal = 10f;
    [SerializeField] private float alcanceVertical = 5f;

    private float tempoRestante;

    // no online as facas não ficam dentro do gerador, então a contagem é feita por esta lista
    private readonly List<GameObject> facasOnline = new List<GameObject>();

    void Start()
    {
        SortearIntervalo();
    }

    void Update()
    {
        // no online, só o host cria facas
        if (partida.Encerrada || !ModoJogo.TemAutoridade)
        {
            return;
        }

        tempoRestante -= Time.deltaTime;

        if (tempoRestante > 0f)
        {
            return;
        }

        if (QuantidadeDeFacas() < maximoFacas)
        {
            CriarFaca();
        }

        SortearIntervalo();
    }

    private int QuantidadeDeFacas()
    {
        if (!ModoJogo.Online)
        {
            return transform.childCount;
        }

        facasOnline.RemoveAll(faca => faca == null);   // tira as que já foram pegas
        return facasOnline.Count;
    }

    private void SortearIntervalo()
    {
        tempoRestante = Random.Range(
            intervaloMinimo,
            intervaloMaximo);
    }

    private void CriarFaca()
    {
        float x = Random.Range(
            -alcanceHorizontal,
            alcanceHorizontal);

        float y = Random.Range(
            -alcanceVertical,
            alcanceVertical);

        Vector3 posicao = new Vector3(x, y, 0f);

        if (!ModoJogo.Online)
        {
            Instantiate(
                prefabFaca,
                posicao,
                Quaternion.identity,
                transform);
            return;
        }

        // online: cria sem "pai" (a rede não aceita) e manda aparecer nos dois PCs
        FacaColetavel faca = Instantiate(prefabFaca, posicao, Quaternion.identity);
        // destroyWithScene: true = a faca some quando a arena é recarregada (Jogar novamente).
        // Sem isso, o Netcode mantém objetos criados por código vivos na troca de cena.
        faca.GetComponent<NetworkObject>().Spawn(true);
        facasOnline.Add(faca.gameObject);
    }
}