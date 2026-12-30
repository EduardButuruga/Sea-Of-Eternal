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
    private bool salvaged;
    private CardButtonBehavior[] cardViews;
    public bool cardChosen = false;

    private void Start()
    {
        if(playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats>();
        }
        screens.Build(this);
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
        var choices = Draw(chest);
        if (choices.Count == 0) return false;
        activeChest = chest;
        salvaged = fromWater;
        previousSpeed = Time.timeScale;
        voyage = WaveManager.Instance.Run;
        rewardPanel.SetActive(true);
        rewardPanel.transform.SetAsLastSibling();
        stateOfUI.SetLvlInterfaceTrue();
        Time.timeScale = 0f;
        ShowCards(choices);
        return true;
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
        if (offered == null || !offered.Contains(selectedCard)) return;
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
        if (!cardChosen || offered == null || voyage != WaveManager.Instance?.Run) return;
        var card = currentChosenCard;
        if (!CardDatabase.IsAvailable(card, weaponUnlocks, checkboxCtrl, playerStats))
        {
            var choices = Draw(activeChest);
            if (choices.Count > 0) ShowCards(choices);
            else CloseSelection();
            return;
        }
        if (!card.ApplyEffect(playerStats)) return;
        voyage.Cards++;
        CloseSelection();
        CardConfirmed?.Invoke(card);
    }

    private void CloseSelection()
    {
        offered = null;
        activeChest = null;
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
        if (offered == null || voyage != WaveManager.Instance?.Run || playerStats.rerolls <= 0) return;
        var choices = Draw(activeChest);
        if (choices.Count == 0) return;
        playerStats.rerolls--;
        ShowCards(choices);
    }
}
