using System.Collections.Generic;
using UnityEngine;


public class ModalRootUI : MonoBehaviour
{
    [SerializeField] private GameObject modalBlocker;
    [SerializeField] private List<GameObject> modalPanels = new();

    private readonly Dictionary<string, GameObject> modalsByName = new();

    public bool IsOpen => modalBlocker != null && modalBlocker.activeInHierarchy;

    private void Awake()
    {
        BuildModalDictionary();
        HideAll();
    }

    public GameObject Show(string modalName)
    {
        if (!modalsByName.TryGetValue(modalName, out GameObject modal))
        {
            Debug.LogWarning($"Modal nicht gefunden: {modalName}");
            return null;
        }

        modalBlocker.SetActive(true);
        HidePanelsOnly();
        modal.SetActive(true);
        GameManager.Instance?.DisplayMenu();
        return modal;
    }
    public void Hide(string modalName)
    {
        if (!modalsByName.TryGetValue(modalName, out GameObject modal))
        {
            Debug.LogWarning($"Modal nicht gefunden: {modalName}");
            return;
        }

        modal.SetActive(false);

        // Überprüfen, ob noch andere Modals aktiv sind
        bool anyModalActive = false;
        foreach (GameObject m in modalsByName.Values)
        {
            if (m.activeInHierarchy)
            {
                anyModalActive = true;
                break;
            }
        }

        // Wenn kein Modal mehr aktiv ist, Blocker deaktivieren
        if (!anyModalActive)
        {
            modalBlocker.SetActive(false);
        }
        GameManager.Instance?.DisplayMenu();
    }
    public void HideAll()
    {
        HidePanelsOnly();

        if (modalBlocker != null)
            modalBlocker.SetActive(false);
        GameManager.Instance?.DisplayMenu();
    }

    public void AllowMenuRequestThroughBlocker(RectTransform menuButton, System.Func<bool> allowed)
    {
        if (modalBlocker == null || menuButton == null) return;
        var filter = modalBlocker.GetComponent<ModalMenuRaycastFilter>();
        if (filter == null) filter = modalBlocker.AddComponent<ModalMenuRaycastFilter>();
        filter.Configure(menuButton, allowed);
    }

    // Register a code-built panel alongside the serialized panels.
    // It uses the same blocker and visibility/state management as SettingsPanel.
    public bool RegisterRuntimePanel(GameObject panel)
    {
        if (panel == null || modalBlocker == null
            || modalsByName.ContainsKey(panel.name))
            return false;

        panel.SetActive(false);
        panel.transform.SetParent(modalBlocker.transform, false);
        modalPanels.Add(panel);
        modalsByName.Add(panel.name, panel);
        return true;
    }

    private void HidePanelsOnly()
    {
        foreach (GameObject modal in modalsByName.Values)
        {
            if (modal != null)
                modal.SetActive(false);
        }
    }

    private void BuildModalDictionary()
    {
        modalsByName.Clear();

        foreach (GameObject modal in modalPanels)
        {
            if (modal == null)
                continue;

            modalsByName[modal.name] = modal;
        }
    }
    public T GetModalComponent<T>(string modalName) where T : Component
    {
        if (!modalsByName.TryGetValue(modalName, out GameObject modal))
            return null;

        return modal.GetComponent<T>();
    }
}