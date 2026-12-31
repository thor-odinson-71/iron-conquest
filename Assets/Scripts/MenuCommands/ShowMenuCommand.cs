using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class MenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button toggleMenuButton;

    private void Awake()
    {
        if (toggleMenuButton != null)
        {
            toggleMenuButton.onClick.RemoveAllListeners();
            toggleMenuButton.onClick.AddListener(ToggleMenu);
        }
    }
    public void ToggleMenu()
    {
        GameManager.Instance?.ToggleMainMenu();
    }
    public void SetMenuButtonInteractable(bool interactable)
    {
        if (toggleMenuButton != null)
        {
            toggleMenuButton.interactable = interactable;
        }
    }
}
