using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    public static CoinManager instance;
    public Text coinText;
    public Text coinText2;
    // Keep the original scene and save value until the port migration.
    [SerializeField] private int coins;
    public int PortCoins => coins;
    public SoulWallet Souls { get; } = new();
    private int shownPort = -1;
    private int shownBalance = -1;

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

    public bool TrySpendInPort(int cost)
    {
        if (cost <= 0 || cost > coins || PlayerHealth.Instance?.playerStats?.InVoyage == true)
            return false;
        coins -= cost;
        VoyageSounds.Current?.Purchase();
        return true;
    }

    internal void RestorePortCoins(int savedCoins)
    {
        coins = savedCoins;
    }

    private void LateUpdate()
    {
        bool atSea = PlayerHealth.Instance?.playerStats?.InVoyage == true;
        int balance = atSea ? WaveManager.Instance?.Run?.Gold.Balance ?? 0 : coins;
        if (coinText && shownBalance != balance)
        {
            shownBalance = balance;
            coinText.text = "x" + balance;
        }
        if (coinText2 && shownPort != coins)
        {
            shownPort = coins;
            coinText2.text = "x" + coins;
        }
    }
}
