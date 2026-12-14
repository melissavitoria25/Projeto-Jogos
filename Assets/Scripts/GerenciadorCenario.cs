using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GerenciadorCenario : MonoBehaviour
{
    [Header("Interface")]
    [SerializeField] TMP_Text textoStatus;

    [SerializeField] Color corTextoMundo1 = Color.white;
    [SerializeField] Color corTextoMundo2 = Color.black;

    [Header("Fundos")]
    [SerializeField] GameObject fundoPlayer1;
    [SerializeField] GameObject fundoPlayer2;

    [Header("Plataformas")]
    [SerializeField] GameObject plataformaPlayer1;
    [SerializeField] GameObject plataformaPlayer2;

    [Header("Espinhos")]
    [SerializeField] GameObject espinhosPlayer1;
    [SerializeField] GameObject espinhosPlayer2;

    [Header("Itens e saída")]
    [SerializeField] GameObject chavePlayer1;
    [SerializeField] GameObject portaPlayer2;

    [Header("Transparência")]
    [Range(0f, 1f)]
    [SerializeField] float alphaMundoInativo = 0.35f;

    bool mundoPlayer1 = true;

    void Start()
    {
        AtualizarCenario();
    }

    public void TrocarMundo()
    {
        mundoPlayer1 = !mundoPlayer1;
        AtualizarCenario();
    }

    public void ReiniciarCenario()
    {
        mundoPlayer1 = true;
        AtualizarCenario();
    }

    // Verifica se o personagem está dentro da plataforma do mundo ativo.
    public bool EstaDentroDaPlataforma(Player personagem)
    {
        if (personagem == null)
            return false;

        // Identifica a plataforma do mundo atualmente ativo.
        GameObject plataformaAtiva = mundoPlayer1
            ? plataformaPlayer1
            : plataformaPlayer2;

        if (plataformaAtiva == null)
            return false;

        Collider2D[] colisoesPlayer =
            personagem.GetComponentsInChildren<Collider2D>(true);

        Collider2D[] colisoesPlataforma =
            plataformaAtiva.GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D colPlayer in colisoesPlayer)
        {
            if (!colPlayer.enabled || colPlayer.isTrigger)
                continue;

            foreach (Collider2D colPlataforma in colisoesPlataforma)
            {
                if (!colPlataforma.enabled || colPlataforma.isTrigger)
                    continue;

                ColliderDistance2D distancia =
                    Physics2D.Distance(colPlayer, colPlataforma);

                // Considera somente uma sobreposição real,
                // ignorando o simples contato com a superfície.
                if (distancia.isOverlapped && distancia.distance < -0.02f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    void AtualizarCenario()
    {
        // Fundos: somente o mundo ativo será exibido
        ConfigurarFundo(fundoPlayer1, mundoPlayer1);
        ConfigurarFundo(fundoPlayer2, !mundoPlayer1);

        // Plataformas
        ConfigurarElemento(plataformaPlayer1, mundoPlayer1);
        ConfigurarElemento(plataformaPlayer2, !mundoPlayer1);

        // Espinhos
        ConfigurarElemento(espinhosPlayer1, mundoPlayer1);
        ConfigurarElemento(espinhosPlayer2, !mundoPlayer1);

        // Chave somente no mundo do Player1
        ConfigurarElemento(chavePlayer1, mundoPlayer1);

        // Porta somente no mundo do Player2
        ConfigurarElemento(portaPlayer2, !mundoPlayer1);

        // Atualiza a cor do texto conforme o mundo ativo.
        if (textoStatus != null)
        {
            textoStatus.color = mundoPlayer1
                ? corTextoMundo1
                : corTextoMundo2;
        }
    }

    void ConfigurarFundo(GameObject fundo, bool ativo){
        if (fundo == null)
        {
            return;
        }

        SpriteRenderer sprite = fundo.GetComponent<SpriteRenderer>();

        if (sprite != null)
        {
            sprite.enabled = ativo;
        }
    }
    void ConfigurarElemento(GameObject elemento, bool ativo)
    {
        if (elemento == null)
        {
            return;
        }

        float alpha = ativo ? 1f : alphaMundoInativo;

        // Atualiza a transparência da Tilemap
        Tilemap tilemap = elemento.GetComponent<Tilemap>();

        if (tilemap != null)
        {
            Color cor = tilemap.color;
            cor.a = alpha;
            tilemap.color = cor;
        }

        // Atualiza a transparência dos Sprites
        SpriteRenderer sprite = elemento.GetComponent<SpriteRenderer>();

        if (sprite != null)
        {
            Color cor = sprite.color;
            cor.a = alpha;
            sprite.color = cor;
        }

        // Ativa ou desativa as colisões
        Collider2D colisor = elemento.GetComponent<Collider2D>();

        if (colisor != null)
        {
            colisor.enabled = ativo;
        }
    }
}
