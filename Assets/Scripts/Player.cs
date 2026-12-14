using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Player : MonoBehaviour
{
    Rigidbody2D playerRB;
    Animator playerAnimator;
    BoxCollider2D playerFeet;

    Collider2D[] colisoesPersonagem;

    float gravidadeOriginal;
    float xDir;
    float direcaoOlhar = 1f;

    Vector2 entradaMovimento;

    [Header("Movimentação")]
    [SerializeField] float xSpeed = 5f;
    [SerializeField] float jumpIntensity = 6f;

    [Header("Dash")]
    //velocidade do dash

    // Indica se o personagem atingiu uma parede durante o dash.
    bool colidiuComParede;

    // Tempo que o personagem ficará grudado na parede.
    [SerializeField] float tempoAderidoParede = 0.25f;

    [SerializeField] float dashSpeed = 15f;
    //tempo que dura o dash
    [SerializeField] float dashDuration = 0.15f;

    //controla se o player pode executar outro dash
    bool podeDash = true;
    //indica se o player está realizando o dash
    bool estaDashando;
    //identifica se o personagem já saiu do chão depois de executar o dash
    bool saiuDoChaoAposDash;
    //Guarda a direção do dash em andamento
    Vector2 direcaoDashAtual;
    //Registra quando o dash começou
    float inicioDash;
    //Permite interromper e transferir a Coroutine
    Coroutine rotinaDash;

    float duracaoDashAtual;

    bool canDoubleJump;

    [Header("Referências")]
    [SerializeField] Transform outroPlayer;
    Player outroScript;

    [Header("Identificação")]
    [SerializeField] bool ehPlayer1;
    
    [SerializeField] GerenciadorCenario gerenciadorCenario;
    [SerializeField] Transform pontoRespawn;

    //define a altura abaixo da qual o personagem será considerado morto
    [Header("Morte e Respawn")]
    [SerializeField] float limiteQueda = -10f;

    [Header("Seguidor")]
    [SerializeField] float distanciaSeguidor = 1.2f;
    [SerializeField] float alturaSeguidor = 0.6f;
    [SerializeField] float velocidadeSeguidor = 8f;

    // Identifica quem está sendo controlado
    bool isPrincipal;

    void Awake()
    {
        // Obtém os componentes do próprio personagem
        playerRB = GetComponent<Rigidbody2D>();

        playerAnimator = GetComponentInChildren<Animator>();

        playerFeet = GetComponentInChildren<BoxCollider2D>(true);

        colisoesPersonagem = GetComponentsInChildren<Collider2D>(true);

        gravidadeOriginal = playerRB.gravityScale;

        // Identifica o personagem principal inicial
        isPrincipal = CompareTag("Principal");

        // Obtém o script do outro personagem
        if (outroPlayer != null)
        {
            outroScript = outroPlayer.GetComponent<Player>();
        }

        // Configura a física conforme o papel inicial
        AplicarPapel();
    }

    void FixedUpdate()
    {
        if (isPrincipal)
        {
            // Verifica se o personagem caiu abaixo do limite.
            if (playerRB.position.y < limiteQueda)
            {
                ReiniciarDupla();
                return;
            }

            Movimentar();
            VerificarRecargaDash();
        }
        else
        {
            SeguirPrincipal();
        }
    }

    bool EstaNoChao()
    {
        Bounds limites = playerFeet.bounds;

        // Três pontos de verificação abaixo dos pés.
        float margem = Mathf.Min(0.05f, limites.extents.x * 0.5f);

        float[] posicoesX =
        {
            limites.min.x + margem,
            limites.center.x,
            limites.max.x - margem
        };

        int camadaGround = LayerMask.GetMask("Ground");

        foreach (float x in posicoesX)
        {
            Vector2 origem = new Vector2(
                x,
                limites.min.y + 0.02f
            );

            RaycastHit2D[] resultados = Physics2D.RaycastAll(
                origem,
                Vector2.down,
                0.12f,
                camadaGround
            );

            foreach (RaycastHit2D resultado in resultados)
            {
                if (resultado.collider == null)
                    continue;

                // Ignora os próprios colisores do personagem.
                if (resultado.collider.attachedRigidbody == playerRB)
                    continue;

                // Só considera superfícies horizontais abaixo dos pés.
                if (resultado.normal.y > 0.5f)
                    return true;
            }
        }

        return false;
    }

    void VerificarRecargaDash()
    {
        bool estaNoChao = EstaNoChao();

        // Registra que o personagem saiu do chão
        if (!estaNoChao && !estaDashando)
        {
            saiuDoChaoAposDash = true;
        }

        // Recupera o dash quando aterrissar
        if (estaNoChao && saiuDoChaoAposDash)
        {
            podeDash = true;
            saiuDoChaoAposDash = false;

            Debug.Log("Dash recarregado!");
        }
    }

    // Recebe os comandos horizontais do teclado
    void OnMove(InputValue inputValue)
    {
        Vector2 direcao = inputValue.Get<Vector2>();

        // Descobre quem deve receber o comando
        Player controlado = isPrincipal ? this : outroScript;

        if (controlado != null)
        {
            controlado.entradaMovimento = direcao;
            controlado.xDir = direcao.x;
        }
    }

    // Movimenta o personagem principal
    void Movimentar()
    {
        if (estaDashando)
        {
            return;
        }

        playerRB.linearVelocityX = xDir * xSpeed;

        bool isRunning = Mathf.Abs(xDir) > 0.01f;

        playerAnimator.SetBool("IsRunning", isRunning);

        if (isRunning)
        {
            direcaoOlhar = Mathf.Sign(xDir);
            FlipSprite(direcaoOlhar);
        }
    }

    // Inverte somente o visual
    void FlipSprite(float direcao)
    {
        Vector3 escala = playerAnimator.transform.localScale;

        escala.x = Mathf.Abs(escala.x) * Mathf.Sign(direcao);

        playerAnimator.transform.localScale = escala;
    }

    // Detecta o início de uma colisão.
    void OnCollisionEnter2D(Collision2D collision)
    {
        VerificarContatoComParede(collision);
    }

    // Continua verificando enquanto houver contato.
    void OnCollisionStay2D(Collision2D collision)
    {
        VerificarContatoComParede(collision);
    }

    // Identifica se o contato aconteceu na lateral do personagem.
    void VerificarContatoComParede(Collision2D collision)
    {
        if (!estaDashando || colidiuComParede)
        {
            return;
        }

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;

            // Normal horizontal indica contato lateral.
            if (Mathf.Abs(normal.x) > 0.7f)
            {
                colidiuComParede = true;
                break;
            }
        }
    }

    // Faz o player seguidor flutuar atrás do principal
    void SeguirPrincipal()
    {
        if (outroScript == null || outroPlayer == null)
        {
            return;
        }

        // Calcula a posição desejada atrás e acima do principal
        Vector2 posicaoAlvo = (Vector2)outroPlayer.position;

        posicaoAlvo.x -= outroScript.direcaoOlhar * distanciaSeguidor;
        posicaoAlvo.y += alturaSeguidor;

        // Aproxima o seguidor da posição desejada
        Vector2 novaPosicao = Vector2.MoveTowards(
            playerRB.position,
            posicaoAlvo,
            velocidadeSeguidor * Time.fixedDeltaTime
        );

        playerRB.MovePosition(novaPosicao);

        // O seguidor não precisa executar animação de corrida
        playerAnimator.SetBool("IsRunning", false);

        // Mantém a orientação visual do principal
        FlipSprite(outroScript.direcaoOlhar);
    }

    // Recebe o comando de pulo
    void OnJump()
    {
        Player controlado = isPrincipal ? this : outroScript;

        if (controlado != null)
        {
            controlado.ExecutarPulo();
        }
    }

    // Recebe o comando de dash
    void OnSprint()
    {
        // Identifica qual personagem está sendo controlado.
        Player controlado = isPrincipal ? this : outroScript;

        if (controlado == null ||
            !controlado.podeDash ||
            controlado.estaDashando)
        {
            return;
        }

        // Obtém a direção escolhida pelo jogador.
        Vector2 direcao = controlado.entradaMovimento.normalized;

        // Se nenhuma direção foi pressionada, usa a direção do olhar.
        if (direcao == Vector2.zero)
        {
            direcao = new Vector2(controlado.direcaoOlhar, 0f);
        }

        // Executa o dash no personagem que está como principal.
        controlado.rotinaDash = controlado.StartCoroutine(
            controlado.ExecutarDash(
                direcao,
                controlado.dashDuration
            )
        );
    }

    IEnumerator ExecutarDash(Vector2 direcaoDash, float duracao)
    {
        estaDashando = true;
        podeDash = false;
        colidiuComParede = false;

        direcaoDashAtual = direcaoDash;
        inicioDash = Time.time;
        duracaoDashAtual = duracao;

        // Guarda a gravidade original.
        float gravidadeAnterior = playerRB.gravityScale;

        // Atualiza a orientação do personagem.
        if (Mathf.Abs(direcaoDash.x) > 0.01f)
        {
            direcaoOlhar = Mathf.Sign(direcaoDash.x);
            FlipSprite(direcaoOlhar);
        }

        // Desativa a gravidade durante o dash.
        playerRB.gravityScale = 0f;

        // Aplica a velocidade do dash.
        playerRB.linearVelocity = direcaoDash * dashSpeed;

        // Aguarda o fim do dash ou o contato com uma parede.
        float fimDash = Time.time + duracao;

        while (Time.time < fimDash && !colidiuComParede)
        {
            yield return null;
        }

        // Se atingiu uma parede, permanece parado por um instante.
        if (colidiuComParede)
        {
            playerRB.linearVelocity = Vector2.zero;

            yield return new WaitForSeconds(tempoAderidoParede);
        }

        // Finaliza o dash e restaura a gravidade.
        playerRB.linearVelocity = Vector2.zero;
        playerRB.gravityScale = gravidadeAnterior;

        estaDashando = false;
        colidiuComParede = false;
        rotinaDash = null;

        Debug.Log("Dash finalizado!");
    }

    // Executa o primeiro pulo ou o pulo duplo
    void ExecutarPulo()
    {
        bool estaNoChao = EstaNoChao();

        if (estaNoChao)
        {
            playerRB.linearVelocityY = jumpIntensity;

            canDoubleJump = true;

            return;
        }

        if (canDoubleJump)
        {
            playerRB.linearVelocityY = jumpIntensity;

            canDoubleJump = false;
        }
    }

    // Troca instantaneamente os personagens
    void OnSwap()
    {
        if (outroScript == null || gerenciadorCenario == null)
        {
            Debug.LogError("Referências da troca não configuradas!");
            return;
        }

        // Identifica quem é o principal antes da troca.
        // Isso funciona mesmo quando o Input System
        // envia o comando pelo Player que está seguindo.
        Player principalAtual = isPrincipal ? this : outroScript;
        Player novoPrincipal = isPrincipal ? outroScript : this;

        // Captura o estado do dash antes da troca.
        bool estavaDashando = principalAtual.estaDashando;
        Vector2 direcaoDashTransferida = principalAtual.direcaoDashAtual;

        float tempoRestanteDash = Mathf.Max(
            0f,
            principalAtual.duracaoDashAtual - (Time.time - principalAtual.inicioDash)
        );

        // Guarda o estado de recarga do dash.
        bool dashDisponivel = principalAtual.podeDash;
        bool saiuDoChao = principalAtual.saiuDoChaoAposDash;

        // Interrompe o dash no personagem que era o principal.
        if (estavaDashando && principalAtual.rotinaDash != null)
        {
            principalAtual.StopCoroutine(principalAtual.rotinaDash);
            principalAtual.rotinaDash = null;
            principalAtual.estaDashando = false;
        }

        // Guarda as posições dos dois personagens.
        Vector2 minhaPosicao = playerRB.position;
        Vector2 outraPosicao = outroScript.playerRB.position;

        // Guarda o movimento do principal atual.
        Vector2 velocidadeAtual = principalAtual.playerRB.linearVelocity;
        float direcaoAtual = principalAtual.direcaoOlhar;

        float movimentoAtual = principalAtual.xDir;
        Vector2 entradaAtual = principalAtual.entradaMovimento;

        bool puloDuploAtual = principalAtual.canDoubleJump;

        // Troca as posições exatamente.
        playerRB.position = outraPosicao;
        outroScript.playerRB.position = minhaPosicao;

        // Inverte os papéis.
        principalAtual.isPrincipal = false;
        novoPrincipal.isPrincipal = true;

        // Atualiza as Tags.
        AtualizarTag();
        outroScript.AtualizarTag();

        // Atualiza física e colisores.
        AplicarPapel();
        outroScript.AplicarPapel();

        // Transfere o movimento para o novo principal.
        novoPrincipal.xDir = movimentoAtual;
        novoPrincipal.entradaMovimento = entradaAtual;


        novoPrincipal.direcaoOlhar = direcaoAtual;
        novoPrincipal.canDoubleJump = puloDuploAtual;

        novoPrincipal.playerRB.linearVelocity = velocidadeAtual;

        // Transfere o estado de recarga do dash.
        novoPrincipal.podeDash = dashDisponivel;
        novoPrincipal.saiuDoChaoAposDash = saiuDoChao;

        // Se o personagem antigo estava realizando um dash,
        // inicia a continuação no novo personagem principal.
        if (estavaDashando && tempoRestanteDash > 0f)
        {
            novoPrincipal.rotinaDash = novoPrincipal.StartCoroutine(
                novoPrincipal.ExecutarDash(
                    direcaoDashTransferida,
                    tempoRestanteDash
                )
            );
        }

        // O antigo principal agora é o seguidor.
        principalAtual.xDir = 0;
        principalAtual.canDoubleJump = false;

        principalAtual.estaDashando = false;
        principalAtual.rotinaDash = null;

        // Atualiza o cenário.
        gerenciadorCenario.TrocarMundo();

        // Sincroniza as posições e colisões.
        Physics2D.SyncTransforms();

        // Verifica se o novo personagem principal ficou
        // sobreposto à plataforma do mundo ativado.
        if (gerenciadorCenario.EstaDentroDaPlataforma(novoPrincipal))
        {
            Debug.LogWarning(
                "Troca inválida: personagem dentro da plataforma. Respawn!"
            );

            ReiniciarDupla();
            return;
        }

        Debug.Log("Personagens trocados com continuidade de movimento!");
    }

    // Atualiza a Tag conforme o papel do personagem
    void AtualizarTag()
    {
        gameObject.tag = isPrincipal ? "Principal" : "Seguidor";
    }

    // Configura a física conforme o papel atual
    void AplicarPapel()
    {
        if (isPrincipal)
        {
            // Personagem principal utiliza física normal
            playerRB.bodyType = RigidbodyType2D.Dynamic;
            playerRB.gravityScale = gravidadeOriginal;

            // Ativa os colliders
            foreach (Collider2D colisor in colisoesPersonagem)
            {
                colisor.enabled = true;
            }
        }
        else
        {
            // Seguidor flutua sem gravidade
            playerRB.linearVelocity = Vector2.zero;
            playerRB.bodyType = RigidbodyType2D.Kinematic;
            playerRB.gravityScale = 0f;

            // Desativa todos os colliders do seguidor
            foreach (Collider2D colisor in colisoesPersonagem)
            {
                colisor.enabled = false;
            }
        }
    }

    // Reinicia os dois personagens após uma queda.
    void ReiniciarDupla()
    {
        if (outroScript == null || gerenciadorCenario == null)
        {
            Debug.LogError("Referências para o respawn não configuradas!");
            return;
        }

        // Identifica permanentemente os dois personagens.
        Player player1 = ehPlayer1 ? this : outroScript;
        Player player2 = ehPlayer1 ? outroScript : this;

        // Player 1 sempre será o personagem principal.
        player1.ReiniciarPersonagem(true);

        // Player 2 sempre será o personagem seguidor.
        player2.ReiniciarPersonagem(false);

        // Retorna cada personagem ao seu ponto inicial.
        player1.Respawn();
        player2.Respawn();

        // Restaura o Mundo 1 e seus elementos.
        gerenciadorCenario.ReiniciarCenario();

        Physics2D.SyncTransforms();

        Debug.Log("Respawn concluído! Player 1 principal e Mundo 1 ativo.");
    }

    // Retorna o personagem ao ponto inicial
    public void Respawn()
    {
        playerRB.linearVelocity = Vector2.zero;

        xDir = 0;

        if (pontoRespawn != null)
        {
            playerRB.position = pontoRespawn.position;
        }

        canDoubleJump = false;

        playerAnimator.SetBool("IsRunning", false);
    }

    // Restaura o papel de cada personagem
    public void ReiniciarPersonagem(bool principal)
    {
        StopAllCoroutines();

        isPrincipal = principal;

        xDir = 0;
        entradaMovimento = Vector2.zero;

        playerRB.linearVelocity = Vector2.zero;

        canDoubleJump = false;

        // Reinicia o Dash.
        podeDash = true;
        estaDashando = false;
        saiuDoChaoAposDash = false;
        colidiuComParede = false;

        direcaoDashAtual = Vector2.zero;
        inicioDash = 0f;
        duracaoDashAtual = 0f;
        rotinaDash = null;

        playerAnimator.SetBool("IsRunning", false);

        AtualizarTag();
        AplicarPapel();
    }
}
