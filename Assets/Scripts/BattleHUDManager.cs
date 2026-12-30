using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class BattleHUDManager : MonoBehaviour
{
    [Header("Player")]
    public PlayerCombatController player1;
    public PlayerCombatController player2;

    [Header("Bar Player 1 (Kiri Atas)")]
    public Image p1HealthFill;
    public Image p1StaminaFill;

    [Header("Bar Player 2 (Kanan Atas)")]
    public Image p2HealthFill;
    public Image p2StaminaFill;

    [Header("Timer & Skor (First to 3)")]
    public float roundDuration = 60f;
    public int roundsToWin = 3;
    public Text timerText;
    public Text scoreText;

    [Header("Panel Menang / Kalah")]
    public GameObject winPanel;
    public Text winnerText;
    public GameObject rematchButton;
    public GameObject menuButton;

    public static int p1Score = 0;
    public static int p2Score = 0;

    private float timeLeft;
    private bool roundOver;
    private bool matchOver;

    void Start()
    {
        Time.timeScale = 1f;
        timeLeft = roundDuration;
        if (winPanel != null) winPanel.SetActive(false);
        UpdateScoreUI();
    }

    void Update()
    {
        if (player1 != null)
        {
            if (p1HealthFill != null) p1HealthFill.fillAmount = player1.currentHealth / player1.maxHealth;
            if (p1StaminaFill != null) p1StaminaFill.fillAmount = player1.currentStamina / player1.maxStamina;
        }

        if (player2 != null)
        {
            if (p2HealthFill != null) p2HealthFill.fillAmount = player2.currentHealth / player2.maxHealth;
            if (p2StaminaFill != null) p2StaminaFill.fillAmount = player2.currentStamina / player2.maxStamina;
        }

        if (roundOver || matchOver) return;

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        if (timerText != null)
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();

        if (player1 != null && player2 != null)
        {
            if (player1.IsDead())
                EndRound(2);
            else if (player2.IsDead())
                EndRound(1);
            else if (timeLeft <= 0f)
            {
                if (player1.currentHealth > player2.currentHealth)
                    EndRound(1);
                else if (player2.currentHealth > player1.currentHealth)
                    EndRound(2);
                else
                    EndRound(0);
            }
        }
    }

    void EndRound(int winner)
    {
        roundOver = true;

        if (winner == 1) p1Score++;
        else if (winner == 2) p2Score++;

        UpdateScoreUI();

        if (p1Score >= roundsToWin || p2Score >= roundsToWin)
        {
            // Sudah ada pemenang (skor 3) -> tampilkan tombol Rematch & Main Menu
            matchOver = true;
            if (winnerText != null)
                winnerText.text = p1Score >= roundsToWin ? "SI BIRU CHAMPION!" : "SI MERAH CHAMPION!";
            if (rematchButton != null) rematchButton.SetActive(true);
            if (menuButton != null) menuButton.SetActive(true);
            if (winPanel != null) winPanel.SetActive(true);
        }
        else
        {
            // Belum skor 3 -> sembunyikan tombol & otomatis lanjut ronde berikutnya
            if (winnerText != null)
            {
                if (winner == 1) winnerText.text = "SI BIRU MENANG RONDE!";
                else if (winner == 2) winnerText.text = "SI MERAH MENANG RONDE!";
                else winnerText.text = "RONDE SERI!";
            }
            if (rematchButton != null) rematchButton.SetActive(false);
            if (menuButton != null) menuButton.SetActive(false);
            if (winPanel != null) winPanel.SetActive(true);
            StartCoroutine(NextRoundRoutine());
        }
    }

    IEnumerator NextRoundRoutine()
    {
        yield return new WaitForSecondsRealtime(2.2f);
        if (!matchOver)
            SceneManager.LoadScene("GameArena");
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = p1Score + " - " + p2Score;
    }

    public void Rematch()
    {
        p1Score = 0;
        p2Score = 0;
        Time.timeScale = 1f;
        SceneManager.LoadScene("GameArena");
    }

    public void BackToMenu()
    {
        p1Score = 0;
        p2Score = 0;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}