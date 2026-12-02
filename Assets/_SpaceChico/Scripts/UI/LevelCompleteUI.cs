using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceChico
{
    public class LevelCompleteUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Text titleText;
        public Text partRecoveredText;
        public Text statsSummaryText;
        public Text bonusLifeText;
        public Button continueButton;

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
        }

        public void Show(string levelName, int crystals, float timeSeconds, int newMaxLife)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);

            if (titleText != null) titleText.text = $"{levelName} Concluído!";
            if (partRecoveredText != null) partRecoveredText.text = "★ Propulsor Quântico Recuperado! ★";

            int minutes = Mathf.FloorToInt(timeSeconds / 60f);
            int seconds = Mathf.FloorToInt(timeSeconds % 60f);

            if (statsSummaryText != null)
            {
                statsSummaryText.text = $"Munição (Cristais): {crystals}\nTempo: {minutes:D2}:{seconds:D2}";
            }

            if (bonusLifeText != null)
            {
                bonusLifeText.text = $"Recompensa: +1 Vida Máxima (Total: {newMaxLife} corações)";
            }

            if (EventSystem.current != null && continueButton != null)
                EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
        }

        private void Update()
        {
            if (panelRoot != null && !panelRoot.activeSelf) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
                OnContinue();
        }

        private void OnContinue()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitToMenu();
        }
    }
}
