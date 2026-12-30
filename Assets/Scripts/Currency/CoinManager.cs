using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    public static CoinManager instance;
    public Text coinText;
    public Text coinText2;
    public int coins;
    public SoulWallet Souls { get; } = new();

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Update()
    {
        UpdateCoinText();
    }
    void Start()
    {     
        UpdateCoinText();
    }

    public void AddCoin(int amount)
    {
        coins += amount;
        if (amount > 0 && WaveManager.Instance?.Run is { } run)
            run.Coins += amount;
        if (amount < 0) VoyageSounds.Current?.Purchase();
        UpdateCoinText();
    }

    public int GetCoins()
    {
        return coins;
    }

    private void UpdateCoinText()
    {
        if (coinText != null)
        {
            coinText2.text = "x" + coins;
            coinText.text = "x" + coins;
        }
    }
}
