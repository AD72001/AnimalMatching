using TMPro;
using UnityEngine;

// Shows the coins of the player.
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class CoinLabel : MonoBehaviour
{
    private void OnEnable()
    {
        SaveData.CoinsChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => SaveData.CoinsChanged -= Refresh;

    private void Refresh() => GetComponent<TextMeshProUGUI>().SetText("{0}", SaveData.Coins);
}
