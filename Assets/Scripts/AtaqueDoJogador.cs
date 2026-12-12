using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueDoJogador : MonoBehaviour
{
    [Header("Golpe")]
    [SerializeField] private int dano = 1;
    [SerializeField] private float distanciaDoGolpe = 0.9f;
    [SerializeField] private Vector2 tamanhoDoGolpe = new Vector2(1.4f, 1.2f);
    [SerializeField] private float duracaoDoGolpe = 0.25f;
    [SerializeField] private LayerMask camadaDosInimigos;

    [Header("Combo")]
    [SerializeField] private int danoDoGolpeFinal = 2;
    [SerializeField] private Vector2 tamanhoDoGolpeFinal = new Vector2(1.8f, 1.4f);
    [SerializeField] private float pausaAposCombo = 0.3f;

    [Header("Visual provisório")]
    [SerializeField] private SpriteRenderer visualDoCorte;
    [SerializeField] private float tempoVisivel = 0.08f;

    private MovimentoDoJogador movimento;
    private int etapaDoCombo;          // 0 = não está atacando; 1, 2 ou 3 = golpe atual
    private bool proximoGolpePedido;
    private float contadorGolpe;
    private float contadorPausa;
    private float contadorVisual;

    void Awake()
    {
        movimento = GetComponent<MovimentoDoJogador>();
    }

    void Update()
    {
        LerAtaque();
        AtualizarGolpe();
        AtualizarPausa();
        AtualizarVisual();
    }

    // Apertou J? Começa o combo, ou anota o pedido do próximo golpe.
    private void LerAtaque()
    {
        if (!Keyboard.current.jKey.wasPressedThisFrame) return;

        if (etapaDoCombo == 0 && contadorPausa <= 0f)
        {
            ComecarGolpe(1);
        }
        else if (etapaDoCombo > 0 && etapaDoCombo < 3)
        {
            proximoGolpePedido = true;
        }
    }

    // Quando o golpe atual termina: emenda o próximo ou encerra o combo.
    private void AtualizarGolpe()
    {
        if (etapaDoCombo == 0) return;

        contadorGolpe -= Time.deltaTime;
        if (contadorGolpe > 0f) return;

        if (proximoGolpePedido)
        {
            ComecarGolpe(etapaDoCombo + 1);
        }
        else
        {
            TerminarCombo();
        }
    }

    // Começa o golpe da etapa pedida e aplica o dano na hitbox.
    private void ComecarGolpe(int etapa)
    {
        etapaDoCombo = etapa;
        proximoGolpePedido = false;
        contadorGolpe = duracaoDoGolpe;

        bool golpeFinal = etapa == 3;
        int danoAtual = golpeFinal ? danoDoGolpeFinal : dano;
        Vector2 tamanhoAtual = golpeFinal ? tamanhoDoGolpeFinal : tamanhoDoGolpe;
        Vector2 posicao = PosicaoDoGolpe();

        Collider2D[] atingidos = Physics2D.OverlapBoxAll(posicao, tamanhoAtual, 0f, camadaDosInimigos);

        foreach (Collider2D alvo in atingidos)
        {
            if (alvo.TryGetComponent(out IDanificavel danificavel))
            {
                danificavel.ReceberDano(danoAtual);
            }
        }

        MostrarCorte(posicao, tamanhoAtual);
    }

    // Volta ao estado parado. Depois do golpe 3, ativa a pausinha.
    private void TerminarCombo()
    {
        if (etapaDoCombo == 3)
        {
            contadorPausa = pausaAposCombo;
        }

        etapaDoCombo = 0;
        proximoGolpePedido = false;
    }

    private void AtualizarPausa()
    {
        if (contadorPausa > 0f)
        {
            contadorPausa -= Time.deltaTime;
        }
    }

    private void AtualizarVisual()
    {
        if (contadorVisual > 0f)
        {
            contadorVisual -= Time.deltaTime;

            if (contadorVisual <= 0f)
            {
                visualDoCorte.enabled = false;
            }
        }
    }

    // A hitbox fica na frente do Yoru, do lado para onde ele está olhando.
    private Vector2 PosicaoDoGolpe()
    {
        int direcao = movimento != null ? movimento.DirecaoOlhando : 1;
        return (Vector2)transform.position + new Vector2(direcao * distanciaDoGolpe, 0f);
    }

    // Liga o retângulo ciano no lugar e no tamanho do golpe, por um instante.
    private void MostrarCorte(Vector2 posicao, Vector2 tamanho)
    {
        visualDoCorte.transform.position = posicao;
        visualDoCorte.transform.localScale = tamanho;
        visualDoCorte.enabled = true;
        contadorVisual = tempoVisivel;
    }

    // Desenha a hitbox na Scene.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(PosicaoDoGolpe(), tamanhoDoGolpe);
    }
}