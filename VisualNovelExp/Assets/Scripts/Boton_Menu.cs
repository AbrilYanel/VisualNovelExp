using UnityEngine;
using UnityEngine.UI;

public class BotonMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    private void Start()
    {
        panel.SetActive(false); // El panel arranca cerrado

        openButton.onClick.AddListener(OpenPanel);
        closeButton.onClick.AddListener(ClosePanel);
    }

    public void OpenPanel() => panel.SetActive(true);
    public void ClosePanel() => panel.SetActive(false);
}