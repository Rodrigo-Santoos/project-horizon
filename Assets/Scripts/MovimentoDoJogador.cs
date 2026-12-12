using UnityEngine;
using UnityEngine.InputSystem;

public class MovimentoDoJogador : MonoBehaviour
{
    [Header("Configurações de Movimento")]
    [SerializeField] private float velocidadeDeMovimento = 8f;
    [SerializeField] private float forcaDoPulo = 15f;

    [Header("Gravidade")]
    [SerializeField] private float gravidadeNormal = 4f;
    [SerializeField] private float gravidadeNaQueda = 7f;

    [Header("Ajudas do Pulo")]
    [SerializeField] private float cortePuloAoSoltar = 0.5f;
    [SerializeField] private float tempoCoyote = 0.1f;

    [Header("Chão")]
    [SerializeField] private Transform verificadorDeChao;
    [SerializeField] private Vector2 tamanhoDoVerificador = new Vector2(0.9f, 0.1f);
    [SerializeField] private LayerMask camadaDoChao;

    [Header("Dash")]
    [SerializeField] private float velocidadeDoDash = 18f;
    [SerializeField] private float duracaoDoDash = 0.35f;

    [Header("Parede")]
    [SerializeField] private float distanciaDaParede = 0.55f;
    [SerializeField] private Vector2 tamanhoDoVerificadorDeParede = new Vector2(0.1f, 0.8f);
    [SerializeField] private float velocidadeDeslizando = 2f;
    [SerializeField] private float forcaDoPuloDaParede = 14f;
    [SerializeField] private float empurraoDaParede = 10f;
    [SerializeField] private float tempoTravaAposPuloDaParede = 0.15f;

    // Componentes
    private Rigidbody2D corpo;

    // Chão e pulo
    private bool estaNoChao;
    private float contadorCoyote;

    // Entrada do jogador
    private float inputHorizontal;
    private int direcaoOlhando = 1; // 1 = direita, -1 = esquerda
    public int DirecaoOlhando => direcaoOlhando;

    // Dash
    private bool estaDandoDash;
    private float contadorDash;
    private bool puloComDash;
    private bool podeDashNoAr;
    private bool dashComecouNoAr;

    // Parede
    private bool encostadoNaParede;
    private bool estaDeslizandoNaParede;
    private float contadorTravaParede;

    

    void Start()
    {
        corpo = GetComponent<Rigidbody2D>();
    }

    // O Update é só o "resumo": chama cada etapa na ordem certa, a cada quadro.
    void Update()
    {
        VerificarChao();
        AtualizarCoyote();
        VerificarAterrissagem();
        LerInput();
        VerificarParede();
        AtualizarDeslizarNaParede();
        TentarComecarDash();
        AtualizarDash();
        AtualizarTravaParede();
        AplicarMovimentoHorizontal();
        TentarPular();
        CortarPuloSeSoltou();
        AjustarGravidade();
    }

    // 1. Estou no chão?
    private void VerificarChao()
    {
        estaNoChao = Physics2D.OverlapBox(verificadorDeChao.position, tamanhoDoVerificador, 0f, camadaDoChao) != null;
    }

    // 2. Cronômetro do coyote time: cheio no chão, esvaziando no ar.
    private void AtualizarCoyote()
    {
        if (estaNoChao)
        {
            contadorCoyote = tempoCoyote;
        }
        else
        {
            contadorCoyote -= Time.deltaTime;
        }
    }

    // 3. Aterrissou? Acaba o pulo com dash e recupera o dash no ar.
    private void VerificarAterrissagem()
    {
        if (estaNoChao && corpo.linearVelocity.y <= 0f)
        {
            puloComDash = false;
            podeDashNoAr = true;
        }
    }

    // 4. Lê as teclas de direção e lembra para onde o personagem está olhando.
    private void LerInput()
    {
        inputHorizontal = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) inputHorizontal -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) inputHorizontal += 1f;

        if (inputHorizontal != 0) direcaoOlhando = (int)inputHorizontal;
    }

    // 5. Apertou Shift e (está no chão OU ainda pode dar dash no ar)? Começa o dash.
    private void TentarComecarDash()
    {
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && (estaNoChao || podeDashNoAr))
        {
            estaDandoDash = true;
            contadorDash = duracaoDoDash;
            dashComecouNoAr = !estaNoChao;

            if (dashComecouNoAr)
            {
                podeDashNoAr = false;
            }
        }
    }

    // 6. Durante o dash: acabou o tempo ou soltou o botão? Sai do dash.
    private void AtualizarDash()
    {
        if (!estaDandoDash) return;

        contadorDash -= Time.deltaTime;

        if (contadorDash <= 0f || !Keyboard.current.leftShiftKey.isPressed)
        {
            estaDandoDash = false;
        }
    }

    // 7. Define a velocidade para os lados (dash, pulo com dash ou andar normal).
    private void AplicarMovimentoHorizontal()
    {
        if (contadorTravaParede > 0f) return;

        if (estaDandoDash)
        {
            float velocidadeY = dashComecouNoAr ? 0f : corpo.linearVelocity.y;
            corpo.linearVelocity = new Vector2(direcaoOlhando * velocidadeDoDash, velocidadeY);
        }
        else
        {
            float velocidadeAtual = puloComDash ? velocidadeDoDash : velocidadeDeMovimento;
            corpo.linearVelocity = new Vector2(inputHorizontal * velocidadeAtual, corpo.linearVelocity.y);
        }
    }

    // 8. Apertou Espaço e o coyote ainda tem tempo? Pula (e vira dash jump se estava no dash).
    // Apertou pulo? No chão (ou no coyote) pula normal; encostado na parede, chuta a parede.
    private void TentarPular()
    {
        if (!Keyboard.current.spaceKey.wasPressedThisFrame) return;

        if (contadorCoyote > 0f)
        {
            if (estaDandoDash)
            {
                puloComDash = true;
                estaDandoDash = false;
            }

            corpo.linearVelocity = new Vector2(corpo.linearVelocity.x, forcaDoPulo);
            contadorCoyote = 0f;
        }
        else if (encostadoNaParede)
        {
            PularDaParede();
        }
    }

    // 9. Pulo variável: soltou o Espaço ainda subindo? Corta a subida.
    private void CortarPuloSeSoltou()
    {
        if (Keyboard.current.spaceKey.wasReleasedThisFrame && corpo.linearVelocity.y > 0)
        {
            corpo.linearVelocity = new Vector2(corpo.linearVelocity.x, corpo.linearVelocity.y * cortePuloAoSoltar);
        }
    }

    // 10. Queda mais pesada: caindo usa gravidade maior.
    private void AjustarGravidade()
    {
        if (corpo.linearVelocity.y < 0)
        {
            corpo.gravityScale = gravidadeNaQueda;
        }
        else
        {
            corpo.gravityScale = gravidadeNormal;
        }
    }

    // Calcula onde fica a caixinha da parede: do lado para onde estou olhando.
    private Vector2 PosicaoDoVerificadorDeParede()
    {
        return (Vector2)transform.position + new Vector2(direcaoOlhando * distanciaDaParede, 0f);
    }

    // Estou encostado numa parede do lado que estou olhando?
    private void VerificarParede()
    {
        encostadoNaParede = Physics2D.OverlapBox(PosicaoDoVerificadorDeParede(), tamanhoDoVerificadorDeParede, 0f, camadaDoChao) != null;
    }
    // Caindo, encostado na parede e empurrando ela? Desliza devagar.
    private void AtualizarDeslizarNaParede()
    {
        bool empurrandoAParede = inputHorizontal != 0;
        estaDeslizandoNaParede = encostadoNaParede && !estaNoChao && empurrandoAParede && corpo.linearVelocity.y < 0f;

        if (estaDeslizandoNaParede)
        {
            corpo.linearVelocity = new Vector2(corpo.linearVelocity.x, Mathf.Max(corpo.linearVelocity.y, -velocidadeDeslizando));
            podeDashNoAr = true;
            puloComDash = false;
        }
    }

    // Diminui a trava de controle depois de chutar a parede.
    private void AtualizarTravaParede()
    {
        if (contadorTravaParede > 0f)
        {
            contadorTravaParede -= Time.deltaTime;
        }
    }
    // Chuta a parede: sobe e é empurrado para longe dela.
    private void PularDaParede()
    {
        puloComDash = Keyboard.current.leftShiftKey.isPressed;
        estaDandoDash = false;

        corpo.linearVelocity = new Vector2(-direcaoOlhando * empurraoDaParede, forcaDoPuloDaParede);
        contadorTravaParede = tempoTravaAposPuloDaParede;
    }

    // Desenha a caixinha do pé na Scene (verde = no chão, vermelho = no ar).
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = encostadoNaParede ? Color.green : Color.yellow;
        Gizmos.DrawWireCube(PosicaoDoVerificadorDeParede(), tamanhoDoVerificadorDeParede);

        if (verificadorDeChao == null) return;

        Gizmos.color = estaNoChao ? Color.green : Color.red;
        Gizmos.DrawWireCube(verificadorDeChao.position, tamanhoDoVerificador);
    }
}
