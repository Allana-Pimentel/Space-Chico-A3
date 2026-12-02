using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceChico
{
    public class HUD : MonoBehaviour
    {
        public PlayerStats stats;
        public Transform heartsContainer;
        public GameObject heartPrefab;
        public Sprite fullHeartSprite, emptyHeartSprite;
        public Image oxygenFillImage, powerIcon;
        public Text oxygenText, crystalsText, powerLabel;

        private readonly List<Image> spawnedHearts = new List<Image>();
        private Text hpNumberText;
        private int lastCrystals = -1;
        private float pulseTimer;

        private RectTransform panelRt;
        private Transform heartsRowTransform;
        private Image chargeBarFill;
        private Text chargeLabel;
        private Text ammoValueText;
        private Image ammoIconImg;
        private PlayerController playerCtrl;

        private static Sprite cachedHeartFull;
        private static Sprite cachedHeartEmpty;
        private static Sprite cachedCrystalIcon;
        private static Sprite cachedCardBg;

        private static Sprite LoadSprite(string fileName, ref Sprite cache)
        {
            if (cache != null) return cache;
            string fullPath = System.IO.Path.Combine(Application.dataPath, "_SpaceChico/Art/UI/" + fileName + ".png");
            if (System.IO.File.Exists(fullPath))
            {
                byte[] data = System.IO.File.ReadAllBytes(fullPath);
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Bilinear;
                if (t.LoadImage(data))
                {
                    if (fileName.Contains("bg"))
                    {
                        Vector4 border = new Vector4(24, 24, 24, 24);
                        cache = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                    }
                    else
                    {
                        cache = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                    return cache;
                }
            }
            return null;
        }

        void Awake()
        {
            if (oxygenFillImage?.transform.parent != null) oxygenFillImage.transform.parent.gameObject.SetActive(false);
            if (oxygenText != null) oxygenText.gameObject.SetActive(false);
            if (powerIcon?.transform.parent != null) powerIcon.transform.parent.gameObject.SetActive(false);

            var guide = transform.Find("ControlsGuide") ?? transform.Find("HUD_Panel/ControlsGuide");
            if (guide != null) guide.gameObject.SetActive(false);

            var oldCard = transform.Find("PlayerStatusCard") ?? transform.Find("HUD_Panel/PlayerStatusCard");
            if (oldCard != null) oldCard.gameObject.SetActive(false);

            BuildCleanHUD();
        }

        void BuildCleanHUD()
        {
            Font fonte = Resources.Load<Font>("Fonts/RussoOne-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            cachedHeartFull = LoadSprite("ui_heart_hd", ref cachedHeartFull);
            cachedHeartEmpty = LoadSprite("ui_heart_empty_hd", ref cachedHeartEmpty);
            cachedCrystalIcon = LoadSprite("ui_crystal_hd", ref cachedCrystalIcon);
            cachedCardBg = LoadSprite("ui_card_bg", ref cachedCardBg);

            var panelObj = new GameObject("HUD_CompactPod", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(transform, false);
            panelRt = panelObj.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 1f);
            panelRt.anchorMax = new Vector2(0f, 1f);
            panelRt.pivot = new Vector2(0f, 1f);
            panelRt.anchoredPosition = new Vector2(24f, -20f);
            panelRt.sizeDelta = new Vector2(315f, 106f);

            var panelImg = panelObj.GetComponent<Image>();
            if (cachedCardBg != null)
            {
                panelImg.sprite = cachedCardBg;
                panelImg.type = Image.Type.Sliced;
                panelImg.color = Color.white;
            }
            else
            {
                panelImg.color = new Color(0.04f, 0.08f, 0.16f, 0.94f);
                var outline = panelObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.1f, 0.8f, 1f, 0.8f);
                outline.effectDistance = new Vector2(2f, -2f);
            }

            var heartsBoxObj = new GameObject("HeartsRow", typeof(RectTransform));
            heartsBoxObj.transform.SetParent(panelObj.transform, false);
            var hbRt = heartsBoxObj.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0f, 1f);
            hbRt.anchorMax = new Vector2(0f, 1f);
            hbRt.pivot = new Vector2(0f, 1f);
            hbRt.anchoredPosition = new Vector2(16f, -12f);
            hbRt.sizeDelta = new Vector2(200f, 28f);

            var hLayout = heartsBoxObj.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 6f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;
            heartsRowTransform = heartsBoxObj.transform;

            var hpNumObj = new GameObject("HP_Counter", typeof(RectTransform), typeof(Text));
            hpNumObj.transform.SetParent(panelObj.transform, false);
            var hpnRt = hpNumObj.GetComponent<RectTransform>();
            hpnRt.anchorMin = new Vector2(1f, 1f);
            hpnRt.anchorMax = new Vector2(1f, 1f);
            hpnRt.pivot = new Vector2(1f, 1f);
            hpnRt.anchoredPosition = new Vector2(-16f, -12f);
            hpnRt.sizeDelta = new Vector2(80f, 28f);

            hpNumberText = hpNumObj.GetComponent<Text>();
            hpNumberText.font = fonte;
            hpNumberText.fontSize = 16;
            hpNumberText.alignment = TextAnchor.MiddleRight;
            hpNumberText.color = new Color(0.9f, 0.95f, 1f, 0.9f);
            hpNumberText.text = "4 / 4";

            var iconObj = new GameObject("AmmoIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(panelObj.transform, false);
            var icRt = iconObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 1f);
            icRt.anchorMax = new Vector2(0f, 1f);
            icRt.pivot = new Vector2(0f, 1f);
            icRt.anchoredPosition = new Vector2(16f, -44f);
            icRt.sizeDelta = new Vector2(24f, 24f);

            ammoIconImg = iconObj.GetComponent<Image>();
            ammoIconImg.sprite = cachedCrystalIcon;
            ammoIconImg.color = Color.white;

            var ammoTxtObj = new GameObject("AmmoValue", typeof(RectTransform), typeof(Text));
            ammoTxtObj.transform.SetParent(panelObj.transform, false);
            var atRt = ammoTxtObj.GetComponent<RectTransform>();
            atRt.anchorMin = new Vector2(0f, 1f);
            atRt.anchorMax = new Vector2(1f, 1f);
            atRt.pivot = new Vector2(0f, 1f);
            atRt.anchoredPosition = new Vector2(46f, -43f);
            atRt.sizeDelta = new Vector2(-60f, 26f);

            ammoValueText = ammoTxtObj.GetComponent<Text>();
            ammoValueText.font = fonte;
            ammoValueText.fontSize = 17;
            ammoValueText.fontStyle = FontStyle.Bold;
            ammoValueText.alignment = TextAnchor.MiddleLeft;
            ammoValueText.color = new Color(0.2f, 0.95f, 1f, 1f);
            ammoValueText.text = "0 TIROS";

            if (crystalsText != null) crystalsText.gameObject.SetActive(false);

            var barBgObj = new GameObject("Charge_Track", typeof(RectTransform), typeof(Image));
            barBgObj.transform.SetParent(panelObj.transform, false);
            var cbRt = barBgObj.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0f, 0f);
            cbRt.anchorMax = new Vector2(1f, 0f);
            cbRt.pivot = new Vector2(0.5f, 0f);
            cbRt.anchoredPosition = new Vector2(0f, 10f);
            cbRt.sizeDelta = new Vector2(-32f, 8f);
            barBgObj.GetComponent<Image>().color = new Color(0.06f, 0.12f, 0.22f, 0.95f);

            var fillObj = new GameObject("Charge_Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(barBgObj.transform, false);
            var cfRt = fillObj.GetComponent<RectTransform>();
            cfRt.anchorMin = Vector2.zero;
            cfRt.anchorMax = Vector2.one;
            cfRt.sizeDelta = Vector2.zero;
            chargeBarFill = fillObj.GetComponent<Image>();
            chargeBarFill.color = new Color(0.15f, 1f, 0.8f, 1f);
            chargeBarFill.type = Image.Type.Filled;
            chargeBarFill.fillMethod = Image.FillMethod.Horizontal;
            chargeBarFill.fillOrigin = 0;
            chargeBarFill.fillAmount = 0f;

            var chargeLblObj = new GameObject("ChargeHint", typeof(RectTransform), typeof(Text));
            chargeLblObj.transform.SetParent(panelObj.transform, false);
            var clRt = chargeLblObj.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0f, 0f);
            clRt.anchorMax = new Vector2(1f, 0f);
            clRt.pivot = new Vector2(0.5f, 0f);
            clRt.anchoredPosition = new Vector2(0f, 22f);
            clRt.sizeDelta = new Vector2(-32f, 16f);
            chargeLabel = chargeLblObj.GetComponent<Text>();
            chargeLabel.font = fonte;
            chargeLabel.fontSize = 11;
            chargeLabel.alignment = TextAnchor.MiddleRight;
            chargeLabel.color = new Color(0.4f, 0.9f, 1f, 0.85f);
            chargeLabel.text = "SEGURE [E/F] P/ SUPER TIRO";
        }

        void Start()
        {
            if (GameManager.Instance?.player != null) playerCtrl = GameManager.Instance.player;
            if (stats == null && playerCtrl != null) stats = playerCtrl.Stats;
            if (stats != null)
            {
                stats.LifeChanged += UpdateLife;
                stats.CrystalsChanged += UpdateCrystals;
                UpdateLife(stats.CurrentLife, stats.MaxLife);
                UpdateCrystals(stats.Crystals);
            }
        }

        public void UpdateLife(int current, int max)
        {
            Transform container = heartsRowTransform != null ? heartsRowTransform : heartsContainer;
            if (container == null) return;

            while (spawnedHearts.Count < max)
            {
                var obj = new GameObject("Heart_" + spawnedHearts.Count, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(container, false);
                var rt = obj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(26f, 26f);
                var img = obj.GetComponent<Image>();
                img.sprite = cachedHeartFull;
                spawnedHearts.Add(img);
            }

            for (int i = 0; i < spawnedHearts.Count; i++)
            {
                spawnedHearts[i].gameObject.SetActive(i < max);
                bool cheio = i < current;
                spawnedHearts[i].sprite = cheio ? cachedHeartFull : (cachedHeartEmpty != null ? cachedHeartEmpty : cachedHeartFull);
                spawnedHearts[i].color = cheio ? Color.white : new Color(0.35f, 0.4f, 0.5f, 0.65f);
            }

            if (hpNumberText != null)
            {
                hpNumberText.text = $"{Mathf.Max(0, current)} / {max}";
                hpNumberText.color = current <= 1 ? new Color(1f, 0.35f, 0.35f, 1f) : new Color(0.9f, 0.95f, 1f, 0.9f);
            }
        }

        public void UpdateCrystals(int count)
        {
            if (ammoValueText != null)
            {
                if (count > 0)
                    ammoValueText.text = $"{count} {(count == 1 ? "TIRO" : "TIROS")}";
                else
                    ammoValueText.text = "SEM BALAS (PISÃO)";
            }

            if (lastCrystals >= 0 && count != lastCrystals) pulseTimer = 0.25f;
            lastCrystals = count;
        }

        void Update()
        {
            if (playerCtrl == null && GameManager.Instance?.player != null)
            {
                playerCtrl = GameManager.Instance.player;
                if (stats == null && playerCtrl != null)
                {
                    stats = playerCtrl.Stats;
                    if (stats != null)
                    {
                        stats.LifeChanged += UpdateLife;
                        stats.CrystalsChanged += UpdateCrystals;
                        UpdateLife(stats.CurrentLife, stats.MaxLife);
                        UpdateCrystals(stats.Crystals);
                    }
                }
            }

            if (playerCtrl != null && chargeBarFill != null)
            {
                float prog = playerCtrl.ShootChargeProgress;
                chargeBarFill.fillAmount = prog;

                if (prog >= 1.0f)
                {
                    float glow = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 14f);
                    chargeBarFill.color = new Color(0.1f, 1f, 0.85f, glow);
                    if (chargeLabel != null)
                    {
                        chargeLabel.text = "★ SUPER TIRO PRONTO! ★";
                        chargeLabel.color = new Color(0.2f, 1f, 0.85f, glow);
                    }
                }
                else if (prog > 0f)
                {
                    chargeBarFill.color = new Color(0.25f, 0.9f, 1f, 0.95f);
                    if (chargeLabel != null)
                    {
                        chargeLabel.text = $"CARGA: {Mathf.RoundToInt(prog * 100)}%";
                        chargeLabel.color = new Color(0.35f, 0.95f, 1f, 0.9f);
                    }
                }
                else
                {
                    chargeBarFill.color = new Color(0.15f, 0.5f, 0.8f, 0.4f);
                    if (chargeLabel != null)
                    {
                        if (lastCrystals >= 3)
                        {
                            chargeLabel.text = "SEGURE [TIRO] P/ SUPER PLASMA (3x)";
                            chargeLabel.color = new Color(0.35f, 0.85f, 1f, 0.75f);
                        }
                        else if (lastCrystals > 0)
                        {
                            chargeLabel.text = "TIRO NORMAL (1x)";
                            chargeLabel.color = new Color(1f, 0.85f, 0.3f, 0.75f);
                        }
                        else
                        {
                            chargeLabel.text = "CORPO A CORPO (STOMP)";
                            chargeLabel.color = new Color(1f, 0.45f, 0.45f, 0.85f);
                        }
                    }
                }
            }

            if (ammoValueText != null && lastCrystals >= 0)
            {
                if (lastCrystals == 0)
                {
                    float a = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.5f));
                    ammoValueText.color = new Color(1f, 0.35f, 0.35f, a);
                    if (ammoIconImg != null) ammoIconImg.color = new Color(1f, 0.4f, 0.4f, a);
                }
                else
                {
                    ammoValueText.color = new Color(0.2f, 0.95f, 1f);
                    if (ammoIconImg != null) ammoIconImg.color = Color.white;
                }

                if (pulseTimer > 0f) pulseTimer -= Time.unscaledDeltaTime;
                float s = 1f + Mathf.Max(0f, pulseTimer) * 0.25f;
                ammoValueText.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
