using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class CommandHelperUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Transform contentContainer;
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private Button closeButton;

    private bool isInitialized = false;

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Hide);
        }
        
        // Start hidden
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void Initialize(List<Comand> commands, Action<string> onCommandSelected)
    {
        if (isInitialized) return; // Avoid re-populating if already done

        // Clear existing items just in case
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var cmd in commands)
        {
            GameObject newItemObj = Instantiate(itemPrefab, contentContainer);
            CommandHelperItem itemScript = newItemObj.GetComponent<CommandHelperItem>();
            
            if (itemScript != null)
            {
                itemScript.Initialize(cmd, onCommandSelected);
            }
        }

        isInitialized = true;
    }

    public void Toggle()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(!panelRoot.activeSelf);
        }
    }

    public void Show()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}
