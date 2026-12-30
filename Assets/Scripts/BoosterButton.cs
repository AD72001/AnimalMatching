using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// What the player can buy during a level. None of them costs a move.
public enum BoosterType
{
    Hammer,   // smashes one cell.
    Shuffle,  // mixes the animals.
    Fish,     // a few fish swim to the cells that help the objectives most.
    FreeSwap, // swaps two neighbors, even if they don't match.
    Wand,     // turns an animal into the rainbow pig.
}

// A button that uses a booster, with its price in coins.
[RequireComponent(typeof(Button))]
public sealed class BoosterButton : MonoBehaviour
{
    [SerializeField] private BoosterType type;
    [SerializeField, Min(0)] private int price;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private GameObject activeMark; // shown while the player has to pick a cell.

    public event Action<BoosterButton> Clicked;

    public BoosterType Type => type;
    public int Price => price;

    public bool IsInteractable { set => GetComponent<Button>().interactable = value; }
    public bool IsActive { set => activeMark.SetActive(value); }

    private void Awake()
    {
        priceText.SetText("{0}", price);
        GetComponent<Button>().onClick.AddListener(() => Clicked?.Invoke(this));
    }
}
