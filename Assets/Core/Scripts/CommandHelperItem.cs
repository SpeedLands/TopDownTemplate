using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class CommandHelperItem : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text commandNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button addButton;

    private string commandKeyword;
    private Action<string> onAddCallback;

    public void Initialize(Comand commandData, Action<string> callback)
    {
        if (commandData == null) return;

        commandKeyword = commandData.comandKeyword;
        onAddCallback = callback;

        if (iconImage != null) iconImage.sprite = commandData.icon;
        if (commandNameText != null) commandNameText.text = commandData.comandKeyword;
        if (descriptionText != null) descriptionText.text = commandData.description;

        if (addButton != null)
        {
            addButton.onClick.RemoveAllListeners();
            addButton.onClick.AddListener(OnAddClicked);
        }
    }

    private void OnAddClicked()
    {
        onAddCallback?.Invoke(commandKeyword);
    }
}
