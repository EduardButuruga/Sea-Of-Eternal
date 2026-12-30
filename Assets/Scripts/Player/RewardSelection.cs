using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        health.VoyageEnded += screens.ShowReport;
        rewardPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (health) health.VoyageEnded -= screens.ShowReport;
    }

    public void ShowRewardSelection()
    {
        rewardPanel.SetActive(true);
        cardChosen = false;
        stateOfUI.SetLvlInterfaceTrue();
        Time.timeScale = 0f;

        currentChosenCard = null;
        cardViews ??= new CardButtonBehavior[rewardButtons.Length];
        List<Card> randomCards = cardDatabase.GetRandomCards(rewardButtons.Length, playerStats.luck, weaponUnlocks, checkboxCtrl, playerStats);

        screens.Offer(this, randomCards.Count);
        screens.Highlight(names, -1);
        for (int i = 0; i < rewardButtons.Length; i++)
        {
            rewardButtons[i].gameObject.SetActive(i < randomCards.Count);
            if (i >= randomCards.Count) continue;
            rewardDescriptions[i].text = randomCards[i].description;
            screens.ShowCard(i, randomCards[i], rarity[i]);
            if (!cardViews[i])
                cardViews[i] = rewardButtons[i].gameObject.AddComponent<CardButtonBehavior>();
            cardViews[i].ShowOffer();
            names[i].text = randomCards[i].cardName;
            rarity[i].text = randomCards[i].RarityLabel;
            
            int index = i;
            rewardButtons[i].onClick.RemoveAllListeners();
            rewardButtons[i].onClick.AddListener(() =>
            {
                SelectReward(randomCards[index]);
                screens.Highlight(names, index);
                foreach (var view in cardViews)
                    if (view) view.SetSelection(view == cardViews[index]);
            });
        }
    }

    public void SelectReward(Card selectedCard)
    {
        if (selectedCard && currentChosenCard != selectedCard)
            VoyageSounds.Current?.SelectCard(selectedCard);
        currentChosenCard = selectedCard;
        cardChosen = true;
        confirmButton.interactable = true;
    }

    public void Confirm()
    {
        if(cardChosen)
        {
            cardChosen = false;
            currentChosenCard.ApplyEffect(playerStats);
            if (WaveManager.Instance?.Run is { } run) run.Cards++;
            CardConfirmed?.Invoke(currentChosenCard);
            stateOfUI.SetGameTrue();
            rewardPanel.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    public void Reroll()
    {
        if(playerStats.rerolls > 0)
        {
            playerStats.rerolls--;
            ShowRewardSelection();
        }
    }
}
