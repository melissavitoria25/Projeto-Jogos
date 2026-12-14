using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class GerenciadorPause : MonoBehaviour
{
    [Header("Painel de pausa")]
    [SerializeField] GameObject painelPause;

    [Header("Controle do jogador")]
    [SerializeField] PlayerInput entradaJogador;

    bool jogoPausado = false;

    void Start()
    {
        // Garante que a cena começa sem pausa.
        Time.timeScale = 1f;

        jogoPausado = false;

        if (painelPause != null)
        {
            painelPause.SetActive(false);
        }
    }

    // Abre a tela de pausa.
    public void Pausar()
    {
        if (jogoPausado)
            return;

        jogoPausado = true;

        painelPause.SetActive(true);

        if (entradaJogador != null)
        {
            entradaJogador.DeactivateInput();
        }

        Time.timeScale = 0f;
    }

    // Fecha a tela e retoma o jogo.
    public void Retomar()
    {
        jogoPausado = false;

        painelPause.SetActive(false);

        if (entradaJogador != null)
        {
            entradaJogador.ActivateInput();
        }

        Time.timeScale = 1f;
    }

    // Retorna ao menu inicial.
    public void Sair()
    {
        Time.timeScale = 1f;

        jogoPausado = false;

        SceneManager.LoadScene("MenuInicial");
    }
}