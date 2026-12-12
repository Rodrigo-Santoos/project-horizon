using UnityEngine;

public class BonecoDeTreino : MonoBehaviour, IDanificavel
{
    [SerializeField] private int vidaMaxima = 5;
    [SerializeField] private float tempoDoPiscar = 0.1f;
    [SerializeField] private Color corDoPiscar = Color.white;

    private SpriteRenderer desenho;
    private Color corOriginal;
    private int vidaAtual;
    private float contadorPiscar;

    void Awake()
    {
        desenho = GetComponent<SpriteRenderer>();
        corOriginal = desenho.color;
        vidaAtual = vidaMaxima;
    }

    void Update()
    {
        // Cronômetro do piscar: quando acaba, volta para a cor original.
        if (contadorPiscar > 0f)
        {
            contadorPiscar -= Time.deltaTime;

            if (contadorPiscar <= 0f)
            {
                desenho.color = corOriginal;
            }
        }
    }

    // Cumpre o contrato da interface IDanificavel.
    public void ReceberDano(int dano)
    {
        vidaAtual -= dano;
        desenho.color = corDoPiscar;
        contadorPiscar = tempoDoPiscar;

        Debug.Log($"Boneco levou {dano} de dano. Vida: {vidaAtual}/{vidaMaxima}");

        if (vidaAtual <= 0)
        {
            Debug.Log("Boneco derrotado! Vida restaurada.");
            vidaAtual = vidaMaxima;
        }
    }
}
