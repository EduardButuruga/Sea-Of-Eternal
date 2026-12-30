using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    public static CoinManager instance;
    public Text coinText;
    public Text coinText2;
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
        if (PlayerHealth.Instance?.playerStats?.InVoyage == true || !Souls.TrySpend(cost))
            return false;
        VoyageSounds.Current?.Purchase();
        return true;
    }

    private void LateUpdate()
    {
        bool atSea = PlayerHealth.Instance?.playerStats?.InVoyage == true;
        int balance = WaveManager.Instance?.Run?.Gold.Balance ?? 0;
        if (atSea && coinText && shownBalance != balance)
        {
            shownBalance = balance;
            coinText.text = "x" + balance;
        }
        if (coinText2 && shownPort != Souls.Balance)
        {
            shownPort = Souls.Balance;
            coinText2.text = "x" + shownPort;
        }
    }
}
