using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menyimpan state game (skor, koin, waktu, menang/kalah) dan menggambar HUD.
/// HUD memakai OnGUI supaya tidak butuh setup Canvas/font tambahan.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Won, GameOver }

    public static GameManager Instance { get; private set; }

    [SerializeField] Player player;
    [SerializeField] int winBonus = 1000;

    [Header("HUD Icons")]
    [SerializeField] Texture2D heartIcon;
    [SerializeField] Texture2D coinIcon;
    [SerializeField] Texture2D boltIcon;

    public GameState State { get; private set; } = GameState.Playing;
    public int Score { get; private set; }
    public int CoinsCollected { get; private set; }
    public int TotalCoins { get; private set; }
    public float ElapsedTime { get; private set; }

    GUIStyle labelStyle;
    GUIStyle titleStyle;
    int cachedFontSize;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<Player>();
    }

    void Update()
    {
        if (State == GameState.Playing) ElapsedTime += Time.deltaTime;
        if (InputReader.RestartPressed) Restart();
    }

    public void RegisterCoin() => TotalCoins++;
    public void CollectCoin() => CoinsCollected++;

    public void AddScore(int amount)
    {
        if (State != GameState.Playing) return;
        Score += amount;
    }

    public void Win()
    {
        if (State != GameState.Playing) return;
        Score += winBonus + Mathf.Max(0, 300 - Mathf.FloorToInt(ElapsedTime)) * 5;
        State = GameState.Won;
        if (player != null) player.Freeze();
    }

    public void GameOver()
    {
        if (State != GameState.Playing) return;
        State = GameState.GameOver;
    }

    public void Restart()
    {
        int index = SceneManager.GetActiveScene().buildIndex;
        if (index >= 0) SceneManager.LoadScene(index);
        else Debug.LogWarning("Scene belum ada di Build Settings, tidak bisa restart.");
    }

    // ---------------------------------------------------------------- HUD

    void OnGUI()
    {
        float scale = Screen.height / 540f;
        EnsureStyles(Mathf.RoundToInt(22 * scale));

        float pad = 16f * scale;
        float icon = 28f * scale;

        // Health (hati)
        if (player != null && heartIcon != null)
        {
            for (int i = 0; i < player.MaxHealth; i++)
            {
                GUI.color = i < player.CurrentHealth ? Color.white : new Color(0f, 0f, 0f, 0.35f);
                GUI.DrawTexture(new Rect(pad + i * (icon + 4f * scale), pad, icon, icon), heartIcon);
            }
            GUI.color = Color.white;
        }

        // Koin
        float row2 = pad + icon + 8f * scale;
        if (coinIcon != null) GUI.DrawTexture(new Rect(pad, row2, icon, icon), coinIcon);
        ShadowLabel(new Rect(pad + icon + 8f * scale, row2, 300f * scale, icon), $"{CoinsCollected} / {TotalCoins}", labelStyle);

        // Speed boost
        if (player != null && player.SpeedBoostRemaining > 0f)
        {
            float row3 = row2 + icon + 8f * scale;
            if (boltIcon != null) GUI.DrawTexture(new Rect(pad, row3, icon, icon), boltIcon);
            ShadowLabel(new Rect(pad + icon + 8f * scale, row3, 300f * scale, icon), $"SPEED {player.SpeedBoostRemaining:0.0}s", labelStyle);
        }

        // Skor & waktu (kanan atas)
        var right = new GUIStyle(labelStyle) { alignment = TextAnchor.UpperRight };
        ShadowLabel(new Rect(Screen.width - 320f * scale - pad, pad, 320f * scale, icon), $"SCORE {Score:00000}", right);
        ShadowLabel(new Rect(Screen.width - 320f * scale - pad, row2, 320f * scale, icon), $"TIME {FormatTime(ElapsedTime)}", right);

        // Petunjuk kontrol
        var hint = new GUIStyle(labelStyle) { fontSize = Mathf.RoundToInt(15 * scale) };
        ShadowLabel(new Rect(pad, Screen.height - pad - 24f * scale, Screen.width, 24f * scale),
            "A/D or Arrow = Move   |   Space/W = Jump   |   R = Restart", hint);

        if (State != GameState.Playing) DrawEndScreen(scale);
    }

    void DrawEndScreen(float scale)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        bool won = State == GameState.Won;
        var title = new GUIStyle(titleStyle);
        title.normal.textColor = won ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.35f);

        float cy = Screen.height * 0.5f;
        ShadowLabel(new Rect(0, cy - 90f * scale, Screen.width, 70f * scale), won ? "LEVEL COMPLETE!" : "GAME OVER", title);

        var center = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };
        ShadowLabel(new Rect(0, cy - 10f * scale, Screen.width, 30f * scale),
            $"Score: {Score}    Coins: {CoinsCollected}/{TotalCoins}    Time: {FormatTime(ElapsedTime)}", center);
        ShadowLabel(new Rect(0, cy + 30f * scale, Screen.width, 30f * scale), "Press R to play again", center);
    }

    void EnsureStyles(int fontSize)
    {
        if (labelStyle != null && cachedFontSize == fontSize) return;
        cachedFontSize = fontSize;

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
        };
        labelStyle.normal.textColor = Color.white;

        titleStyle = new GUIStyle(labelStyle)
        {
            fontSize = fontSize * 3,
            alignment = TextAnchor.MiddleCenter,
        };
    }

    static void ShadowLabel(Rect rect, string text, GUIStyle style)
    {
        var shadow = new GUIStyle(style);
        shadow.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, shadow);
        GUI.Label(rect, text, style);
    }

    static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60:00}:{total % 60:00}";
    }
}
