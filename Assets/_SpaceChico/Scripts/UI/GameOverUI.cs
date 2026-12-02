using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceChico
{
    public class GameOverUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Text reasonText;
        public Button restartButton;
        public Button quitButton;

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;
            if (restartButton != null) restartButton.onClick.AddListener(OnRestart);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
        }

        public void Show(string reason)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);
            if (reasonText != null) reasonText.text = reason;
            if (EventSystem.current != null && restartButton != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        private void Update()
        {
            if (panelRoot != null && !panelRoot.activeSelf) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) OnRestart();
            else if (Input.GetKeyDown(KeyCode.Escape)) OnQuit();
        }

        private void OnRestart()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        private void OnQuit()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitToMenu();
        }
    }
}
