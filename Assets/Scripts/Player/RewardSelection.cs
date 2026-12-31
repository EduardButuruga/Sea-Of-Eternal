using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RewardSelection : MonoBehaviour
{
    public static event Action<Card> CardConfirmed;

    public GameObject rewardPanel;
    public Button[] rewardButtons;
    public Button confirmButton;
    [SerializeField] private VoyageScreens screens;
    public Text[] rewardDescriptions;
    public Text[] names;
    public Text[] rarity;
    public PlayerXp playerXP;
    public CardDatabase cardDatabase; // Referință către baza de date a cardurilor
    public PlayerStats playerStats;
    public WeaponUnlocks weaponUnlocks;
    public checkboxCtrl checkboxCtrl;
    public StateOfUI stateOfUI;
    private PlayerHealth health;
    private Card currentChosenCard;
    private List<Card> offered;
    private float previousSpeed;
    private WaveManager.VoyageTotals voyage;
    private VoyageChest activeChest;
    public int ChestPaid { get; private set; }
    private bool salvaged;
    private GameObject opening;
    private bool resolving;
    private Material burn;
    private CanvasGroup selectionGroup;
    public float ReturnProgress { get; private set; }
    public bool Choosing => offered != null;

    public bool HasChoices(VoyageChest chest) =>
        cardDatabase.allCards.Exists(card =>
            CardDatabase.IsAvailable(card, weaponUnlocks, checkboxCtrl, playerStats, chest.Minimum));
    private CardButtonBehavior[] cardViews;
    public bool cardChosen = false;

    private void Start()
    {
        if(playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        screens.Build(this);
        if (!rewardPanel.TryGetComponent(out selectionGroup))
            selectionGroup = rewardPanel.AddComponent<CanvasGroup>();
        health = playerXP.GetComponent<PlayerHealth>();
        health.VoyageEnded += EndSelection;
        rewardPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (health) health.VoyageEnded -= EndSelection;
    }

    private void EndSelection(PlayerHealth player)
    {
        if (offered != null) CloseSelection();
        screens.ShowReport(player);
    }

    public void ShowRewardSelection() => TryShowOffer(null);

    public bool TryShowChest(VoyageChest chest, bool fromWater = false) =>
        chest != null && TryShowOffer(chest, fromWater);

    private bool TryShowOffer(VoyageChest chest, bool fromWater = false)
    {
        if (offered != null || !playerStats.InVoyage || WaveManager.Instance?.Run == null) return false;
        bool purchase = chest != null && !fromWater;
        var manager = WaveManager.Instance;
        int price = purchase ? chest.PriceAt(manager.Run.Market.Wave) : 0;
        if (purchase && (!manager.Preparation.Shopping || manager.Run.Gold.Balance < price)) return false;
        var choices = Draw(chest);
        if (choices.Count == 0) return false;
        if (purchase && !manager.Run.Gold.TrySpend(price)) return false;
        ChestPaid = price;
        offered = choices;
        activeChest = chest;
        salvaged = fromWater;
        previousSpeed = Time.timeScale;
        voyage = WaveManager.Instance.Run;
        rewardPanel.SetActive(true);
        rewardPanel.transform.SetAsLastSibling();
        stateOfUI.SetLvlInterfaceTrue();
        Time.timeScale = 0f;
        ShowCards(choices);
        if (chest != null)
        {
            if (purchase) VoyageSounds.Current?.Purchase();
            opening = screens.OpenChest(rewardPanel.transform, chest);
            StartCoroutine(Reveal(opening));
        }
        return true;
    }

    private System.Collections.IEnumerator Reveal(GameObject animationRoot)
    {
        yield return screens.AnimateChest(animationRoot.transform, activeChest, rewardButtons, offered.Count);
        if (!animationRoot || animationRoot != opening) yield break;
        screens.RestoreOffer(rewardPanel);
        Destroy(opening);
        opening = null;
        foreach (var button in rewardButtons) button.image.raycastTarget = true;
        if (voyage != WaveManager.Instance?.Run) CloseSelection();
    }

    private List<Card> Draw(VoyageChest chest) =>
        cardDatabase.GetRandomCards(rewardButtons.Length, playerStats.luck, weaponUnlocks, checkboxCtrl,
            playerStats, chest?.Minimum ?? CardRarity.Common);

    private void ShowCards(List<Card> randomCards)
    {
        offered = randomCards;
        cardChosen = false;
        currentChosenCard = null;
        cardViews ??= new CardButtonBehavior[rewardButtons.Length];

        screens.Offer(this, randomCards.Count, activeChest, salvaged);
        screens.Highlight(names, -1);
        for (int i = 0; i < rewardButtons.Length; i++)
        {
            rewardButtons[i].gameObject.SetActive(i < randomCards.Count);
            if (i >= randomCards.Count) continue;
            rewardDescriptions[i].text = randomCards[i].Preview(playerStats);
            screens.ShowCard(i, randomCards[i], rarity[i]);
            if (!cardViews[i])
                cardViews[i] = rewardButtons[i].gameObject.AddComponent<CardButtonBehavior>();
            cardViews[i].ShowOffer();
            names[i].text = randomCards[i].cardName;
            rarity[i].text = $"{randomCards[i].RarityLabel}   /   {randomCards[i].Target}";
            
            int index = i;
            rewardButtons[i].onClick.RemoveAllListeners();
            rewardButtons[i].onClick.AddListener(() =>
            {
                SelectReward(randomCards[index]);
            });
        }
    }

    public void SelectReward(Card selectedCard)
    {
        if (opening || resolving || offered == null || !offered.Contains(selectedCard)) return;
        if (currentChosenCard != selectedCard)
            VoyageSounds.Current?.SelectCard(selectedCard);
        int index = offered.IndexOf(selectedCard);
        screens.Highlight(names, index);
        foreach (var view in cardViews)
            if (view) view.SetSelection(view == cardViews[index]);
        currentChosenCard = selectedCard;
        cardChosen = true;
        confirmButton.interactable = true;
    }

    public void Confirm()
    {
        if (opening || resolving || !cardChosen || offered == null || voyage != WaveManager.Instance?.Run) return;
        var card = currentChosenCard;
        if (!CardDatabase.IsAvailable(card, weaponUnlocks, checkboxCtrl, playerStats, activeChest?.Minimum ?? CardRarity.Common))
        {
            var choices = Draw(activeChest);
            if (choices.Count > 0) ShowCards(choices);
            else
            {
                if (activeChest != null && !salvaged) voyage.Gold.TryRefund(ChestPaid);
                CloseSelection();
            }
            return;
        }
        resolving = true;
        if (!card.ApplyEffect(playerStats)) { resolving = false; return; }
        voyage.Cards++;
        voyage.Log.Cards.Add(card.cardName + "   /   " + card.RarityLabel);
        CardConfirmed?.Invoke(card);
        if (activeChest != null)
            StartCoroutine(FinishChest(offered.IndexOf(card)));
        else CloseSelection();
    }

    private System.Collections.IEnumerator FinishChest(int kept)
    {
        confirmButton.interactable = false;
        selectionGroup.interactable = false;
        if (offered.Count > 1) yield return BurnOthers(kept);
        for (float t = 0; resolving && t < .45f; t += Time.unscaledDeltaTime)
        {
            ReturnProgress = Mathf.SmoothStep(0, 1, t / .45f);
            selectionGroup.alpha = 1 - ReturnProgress;
            yield return null;
        }
        if (resolving) CloseSelection();
    }

    private System.Collections.IEnumerator BurnOthers(int kept)
    {
        VoyageSounds.Current?.CardBurn();
        burn = new Material(Resources.Load<Shader>("Merchant/CardBurn"));
        var rect = rewardButtons[kept].image.rectTransform;
        var canvas = rewardButtons[kept].image.canvas.rootCanvas;
        float height = rect.rect.height * rect.parent.lossyScale.y;
        float center = RectTransformUtility.WorldToScreenPoint(
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.position).y;
        burn.SetVector("_Band", new Vector4(center / Screen.height, height / Screen.height, 0, 0));
        for (int i = 0; i < offered.Count; i++)
        {
            rewardButtons[i].image.raycastTarget = false;
            if (i != kept)
                foreach (var graphic in rewardButtons[i].GetComponentsInChildren<Graphic>(true))
                    graphic.material = burn;
        }
        for (float t = 0; burn && t < .85f; t += Time.unscaledDeltaTime)
        {
            burn.SetFloat("_Progress", Mathf.Clamp01(t / .72f));
            yield return null;
        }
    }

    private void CloseSelection()
    {
        resolving = false;
        ReturnProgress = 0;
        selectionGroup.alpha = 1;
        selectionGroup.interactable = true;
        foreach (var button in rewardButtons) button.image.raycastTarget = true;
        if (burn)
        {
            foreach (var button in rewardButtons)
                foreach (var graphic in button.GetComponentsInChildren<Graphic>(true))
                    if (graphic.material == burn) graphic.material = null;
            Destroy(burn);
            burn = null;
        }
        if (opening)
        {
            screens.RestoreOffer(rewardPanel);
            Destroy(opening);
        }
        opening = null;
        offered = null;
        activeChest = null;
        ChestPaid = 0;
        voyage = null;
        currentChosenCard = null;
        cardChosen = false;
        confirmButton.interactable = false;
        stateOfUI.SetGameTrue();
        rewardPanel.SetActive(false);
        Time.timeScale = previousSpeed;
    }

    public void Reroll()
    {
        if (opening || resolving || offered == null || voyage != WaveManager.Instance?.Run || playerStats.rerolls <= 0) return;
        var choices = Draw(activeChest);
        if (choices.Count == 0) return;
        playerStats.rerolls--;
        ShowCards(choices);
    }
}
