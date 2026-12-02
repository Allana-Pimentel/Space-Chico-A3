using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceChico
{
    public class IntroShipCutscene : MonoBehaviour
    {
        private static bool jaMostrouIntro = false;

        private class PerspectivaStarWarsEffect : BaseMeshEffect
        {
            public float yOffset;
            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive()) return;
                UIVertex v = new UIVertex();
                for (int i = 0; i < vh.currentVertCount; i++)
                {
                    vh.PopulateUIVertex(ref v, i);
                    float yPlano = yOffset + v.position.y;
                    float u = Mathf.Clamp((yPlano + 520f) / 1040f, -0.25f, 1.25f);
                    v.position.x *= 1.32f / (1f + Mathf.Max(-0.30f, u) * 2.15f);
                    v.position.y = -490f + 860f * ((u * 1.85f) / (1f + Mathf.Max(0f, u) * 0.85f)) - yOffset;
                    Color32 c = v.color;
                    c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(1f - (u - 0.78f) / 0.22f) * Mathf.Clamp01((u + 0.05f) / 0.10f));
                    v.color = c;
                    vh.SetUIVertex(v, i);
                }
            }
        }

        private GameObject canvasObj, cockpitTerminalObj;
        private Image fundoImg, cockpitTerminalBg;
        private RectTransform logoRt, crawlRt, naveUiRt, planetaUiRt;
        private Text logoText, crawlText, cockpitTerminalText;
        private PerspectivaStarWarsEffect crawlPersp;
        private Texture2D texNaveComChico;
        private bool pulou;
        private static Sprite cachedStarSprite;

        public static bool DeveTocarIntro() => !jaMostrouIntro;
        public static void ResetarIntro() => jaMostrouIntro = false;

        public void IniciarCutscene()
        {
            jaMostrouIntro = true;
            CriarUI();
            StartCoroutine(RotinaCutscene());
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                pulou = true;
        }

        private static Sprite GetOrCreateStarSprite()
        {
            if (cachedStarSprite != null) return cachedStarSprite;
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color gold = new Color(1f, 0.92f, 0.22f, 1f);
            Color core = new Color(1f, 1f, 0.88f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs((x - s * 0.5f) / (s * 0.45f));
                    float ny = Mathf.Abs((y - s * 0.5f) / (s * 0.45f));
                    float d = Mathf.Pow(nx, 0.58f) + Mathf.Pow(ny, 0.58f);
                    if (d <= 0.45f)
                        tex.SetPixel(x, y, core);
                    else if (d <= 1.0f)
                    {
                        Color c = Color.Lerp(core, gold, (d - 0.45f) / 0.55f);
                        c.a = Mathf.Clamp01((1.0f - d) / 0.2f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            cachedStarSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 85f);
            return cachedStarSprite;
        }

        void CriarUI()
        {
            canvasObj = new GameObject("Canvas_Intro");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Font fonte = Resources.Load<Font>("Fonts/RussoOne-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            texNaveComChico = Resources.Load<Texture2D>("Intro/intro_ship_sprite");

            var bgObj = new GameObject("Fundo", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            fundoImg = bgObj.GetComponent<Image>();
            fundoImg.color = new Color(0.02f, 0.01f, 0.06f, 1f);
            fundoImg.rectTransform.anchorMin = Vector2.zero;
            fundoImg.rectTransform.anchorMax = Vector2.one;
            fundoImg.rectTransform.sizeDelta = Vector2.zero;

            var planObj = new GameObject("Planeta", typeof(RectTransform), typeof(RawImage));
            planObj.transform.SetParent(canvasObj.transform, false);
            planObj.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("Intro/intro_planet_sprite");
            planetaUiRt = planObj.GetComponent<RectTransform>();
            planetaUiRt.sizeDelta = new Vector2(260f, 260f);
            planetaUiRt.anchoredPosition = new Vector2(560f, -240f);

            var logoObj = new GameObject("Logo", typeof(RectTransform), typeof(Text));
            logoObj.transform.SetParent(canvasObj.transform, false);
            logoRt = logoObj.GetComponent<RectTransform>();
            logoRt.sizeDelta = new Vector2(1400f, 240f);
            logoText = logoObj.GetComponent<Text>();
            logoText.font = fonte;
            logoText.fontSize = 100;
            logoText.alignment = TextAnchor.MiddleCenter;
            logoText.color = new Color(1f, 0.88f, 0.2f, 1f);
            logoText.text = "SPACE CHICO";

            var txtObj = new GameObject("TextoStarWars", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(canvasObj.transform, false);
            crawlRt = txtObj.GetComponent<RectTransform>();
            crawlRt.sizeDelta = new Vector2(1260f, 900f);
            crawlRt.anchoredPosition = new Vector2(0f, -680f);
            crawlText = txtObj.GetComponent<Text>();
            crawlText.font = fonte;
            crawlText.fontSize = 38;
            crawlText.lineSpacing = 1.32f;
            crawlText.alignment = TextAnchor.UpperCenter;
            crawlText.color = new Color(1f, 0.85f, 0.16f, 1f);
            crawlText.text =
                "EPISÓDIO I\n" +
                "O PÂNTANO BIOLUMINESCENTE\n\n" +
                "O gatinho astronauta CHICO cruzava a galáxia\n" +
                "a bordo de sua nave exploradora.\n\n" +
                "De repente, uma pane no propulsor quântico\n" +
                "deixou a nave desgovernada pelo espaço!\n\n" +
                "Atraída pela gravidade de um planeta selvagem,\n" +
                "a nave agora cai rumo a um pouso forçado...";
            crawlPersp = txtObj.AddComponent<PerspectivaStarWarsEffect>();

            var naveObj = new GameObject("NaveUI", typeof(RectTransform), typeof(RawImage));
            naveObj.transform.SetParent(canvasObj.transform, false);
            naveObj.GetComponent<RawImage>().texture = texNaveComChico;
            naveUiRt = naveObj.GetComponent<RectTransform>();
            naveUiRt.sizeDelta = new Vector2(520f, 388f);
            naveUiRt.anchoredPosition = new Vector2(1450f, 400f);

            cockpitTerminalObj = new GameObject("TerminalBordo", typeof(RectTransform), typeof(Image));
            cockpitTerminalObj.transform.SetParent(canvasObj.transform, false);
            var termRt = cockpitTerminalObj.GetComponent<RectTransform>();
            termRt.anchorMin = new Vector2(0.5f, 0.5f);
            termRt.anchorMax = new Vector2(0.5f, 0.5f);
            termRt.pivot = new Vector2(0.5f, 0.5f);
            termRt.sizeDelta = new Vector2(980f, 480f);
            termRt.anchoredPosition = Vector2.zero;

            cockpitTerminalBg = cockpitTerminalObj.GetComponent<Image>();
            cockpitTerminalBg.color = new Color(0.03f, 0.08f, 0.16f, 0.94f);

            var borderObj = new GameObject("Border", typeof(RectTransform), typeof(Outline));
            borderObj.transform.SetParent(cockpitTerminalObj.transform, false);
            var bRt = borderObj.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.sizeDelta = Vector2.zero;

            var termTextObj = new GameObject("TextoTerminal", typeof(RectTransform), typeof(Text));
            termTextObj.transform.SetParent(cockpitTerminalObj.transform, false);
            var ttRt = termTextObj.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(40f, 30f);
            ttRt.offsetMax = new Vector2(-40f, -30f);
            cockpitTerminalText = termTextObj.GetComponent<Text>();
            cockpitTerminalText.font = fonte;
            cockpitTerminalText.fontSize = 28;
            cockpitTerminalText.lineSpacing = 1.35f;
            cockpitTerminalText.alignment = TextAnchor.MiddleCenter;
            cockpitTerminalText.color = new Color(0.35f, 0.95f, 1f, 1f);
            cockpitTerminalText.text =
                "⚠ ALERTA DO SISTEMA DE BORDO ⚠\n" +
                "----------------------------------------------\n" +
                "ESTADO DA ARMA: [ DESCARREGADA - 0 TIROS ]\n\n" +
                "DIRETRIZ DE COMBATE:\n" +
                "• Cristais Azuis são MUNIÇÃO para a Pistola Laser (1 Cristal = 1 Tiro).\n" +
                "• Sem cristais, pule na cabeça dos inimigos para atacá-los!\n" +
                "• A munição coletada é acumulativa para as próximas missões.\n\n" +
                "[ PRESSIONE QUALQUER TECLA PARA POUSAR ]";
            cockpitTerminalObj.SetActive(false);

            var skipObj = new GameObject("DicaPular", typeof(RectTransform), typeof(Text));
            skipObj.transform.SetParent(canvasObj.transform, false);
            var skipText = skipObj.GetComponent<Text>();
            skipText.font = fonte;
            skipText.fontSize = 24;
            skipText.alignment = TextAnchor.MiddleRight;
            skipText.color = new Color(0.85f, 0.92f, 1f, 0.7f);
            skipText.text = "[ ESPAÇO ] Pular Intro";
            var skipRt = skipObj.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 1f);
            skipRt.anchorMax = new Vector2(1f, 1f);
            skipRt.pivot = new Vector2(1f, 1f);
            skipRt.anchoredPosition = new Vector2(-40f, -28f);
            skipRt.sizeDelta = new Vector2(450f, 45f);
        }

        IEnumerator RotinaCutscene()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Cutscene);
            PlayerController player = GameManager.Instance != null ? GameManager.Instance.player : FindAnyObjectByType<PlayerController>();
            Rigidbody2D prb = player != null ? player.GetComponent<Rigidbody2D>() : null;

            float startX = player != null ? player.transform.position.x : 0f;
            RaycastHit2D hitChao = Physics2D.Raycast(new Vector2(startX, 3f), Vector2.down, 10f, Layers.GroundMask);
            float chaoY = hitChao.collider != null ? hitChao.point.y : -1.0f;
            Vector3 posPlayer = new Vector3(startX, chaoY, 0f);
            GameObject propShip = GameObject.Find("Prop_CrashedShip");
            SpriteRenderer shipSr = propShip != null ? propShip.GetComponent<SpriteRenderer>() : null;
            Sprite spriteNavePousada = shipSr != null ? shipSr.sprite : null;
            Vector3 posShip = propShip != null ? propShip.transform.position : new Vector3(-3.8f, 1.15f, 0f);
            Vector3 escShip = propShip != null ? propShip.transform.localScale : new Vector3(1.65f, 1.65f, 1f);

            if (prb != null)
            {
                prb.linearVelocity = Vector2.zero;
                prb.bodyType = RigidbodyType2D.Kinematic;
            }
            if (player != null) player.gameObject.SetActive(false);

            AudioManager.Play(Sfx.PowerUp, 0.85f);
            float t = 0f, yCrawl = -680f;
            while (t < 9.2f && !pulou)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float pLogo = Mathf.Clamp01(t / 2.8f);
                if (logoRt != null)
                {
                    logoRt.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.15f, pLogo);
                    logoRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 430f, pLogo));
                    logoText.color = new Color(1f, 0.88f, 0.2f, Mathf.Clamp01(1f - (pLogo - 0.65f) / 0.35f));
                }

                if (t > 0.7f && crawlRt != null)
                {
                    yCrawl += dt * 96f;
                    crawlRt.anchoredPosition = new Vector2(0f, yCrawl);
                    if (crawlPersp != null) crawlPersp.yOffset = yCrawl;
                    if (crawlText != null) crawlText.SetVerticesDirty();
                }
                yield return null;
            }

            t = 0f;
            if (crawlRt != null) crawlRt.gameObject.SetActive(false);
            if (logoRt != null) logoRt.gameObject.SetActive(false);
            AudioManager.Play(Sfx.Alert, 0.85f);

            while (t < 2.1f && !pulou)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 2.1f);
                if (naveUiRt != null)
                {
                    naveUiRt.anchoredPosition = Vector2.Lerp(new Vector2(1300f, 360f), new Vector2(220f, -140f), p);
                    naveUiRt.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.28f, p);
                    naveUiRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 18f, p));
                }
                if (planetaUiRt != null)
                {
                    planetaUiRt.sizeDelta = Vector2.one * Mathf.Lerp(260f, 1550f, p * p);
                    planetaUiRt.anchoredPosition = Vector2.Lerp(new Vector2(560f, -240f), Vector2.zero, p);
                }
                if (fundoImg != null && p > 0.62f)
                {
                    float fade = 1f - (p - 0.62f) / 0.38f;
                    fundoImg.color = new Color(0.02f, 0.01f, 0.06f, fade);
                }
                yield return null;
            }

            if (naveUiRt != null) naveUiRt.gameObject.SetActive(false);
            if (planetaUiRt != null) planetaUiRt.gameObject.SetActive(false);
            if (fundoImg != null) fundoImg.color = Color.clear;

            if (!pulou)
            {
                Sprite spriteComChico = null;
                if (texNaveComChico != null)
                {
                    spriteComChico = Sprite.Create(
                        texNaveComChico,
                        new Rect(0, 0, texNaveComChico.width, texNaveComChico.height),
                        new Vector2(0.5f, 0.5f),
                        128f
                    );
                }

                if (propShip != null)
                {
                    if (shipSr != null && spriteComChico != null) shipSr.sprite = spriteComChico;

                    Vector3 posCeu = posShip + new Vector3(3.4f, 6.8f, 0f);
                    propShip.transform.position = posCeu;
                    propShip.transform.localScale = escShip;
                    propShip.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);

                    for (float q = 0f; q < 0.72f && !pulou; q += Time.deltaTime)
                    {
                        float p = q / 0.72f;
                        float wobble = Mathf.Sin(p * Mathf.PI * 3f) * 6f * (1f - p);
                        propShip.transform.position = Vector3.Lerp(posCeu, posShip, p * p);
                        propShip.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(22f, 0f, p) + wobble);
                        yield return null;
                    }

                    propShip.transform.position = posShip;
                    propShip.transform.localRotation = Quaternion.identity;

                    if (shipSr != null && spriteNavePousada != null) shipSr.sprite = spriteNavePousada;
                }

                AudioManager.Play(Sfx.BossSlam, 0.9f);
                CameraFollow.Shake(0.35f, 0.3f);
                VFX.Burst(posShip + new Vector3(0.4f, -0.5f, 0f), new Color(0.85f, 0.92f, 1f), 16, 4.0f, 0.28f, 0.45f);

                if (player != null)
                {
                    player.gameObject.SetActive(true);
                    player.transform.localRotation = Quaternion.identity;
                    Vector3 origemCabine = posShip + new Vector3(0.25f, 0.75f, 0f);

                    for (float e = 0f; e < 0.62f && !pulou; e += Time.deltaTime)
                    {
                        float p = e / 0.62f;
                        player.transform.position = Vector3.Lerp(origemCabine, posPlayer, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * 2.5f);
                        if (player.spriteRenderer != null)
                        {
                            player.spriteRenderer.sprite = (p < 0.46f && player.spriteJump != null) ? player.spriteJump :
                                                           (player.spriteFall != null ? player.spriteFall : player.spriteIdle);
                        }
                        yield return null;
                    }

                    
                    player.transform.position = posPlayer;
                    if (player.spriteIdle != null && player.spriteRenderer != null)
                        player.spriteRenderer.sprite = player.spriteIdle;

                    AudioManager.Play(Sfx.Land, 1.0f);
                    VFX.Burst(posPlayer, new Color(0.82f, 0.95f, 1f), 10, 2.4f, 0.16f, 0.3f);

                    Sprite starSpr = GetOrCreateStarSprite();
                    Transform[] stars = new Transform[3];
                    for (int i = 0; i < 3; i++)
                    {
                        var stObj = new GameObject("DizzyStar_" + i);
                        var sr = stObj.AddComponent<SpriteRenderer>();
                        sr.sprite = starSpr;
                        sr.sortingOrder = 45;
                        stars[i] = stObj.transform;
                    }

                    Vector3 baseScale = player.transform.localScale;
                    const float durTonto = 1.05f;
                    for (float d = 0f; d < durTonto && !pulou; d += Time.deltaTime)
                    {
                        float fade = 1f - (d / durTonto);
                        float swayX = Mathf.Sin(d * 18f) * 0.06f * fade;
                        float tiltZ = Mathf.Sin(d * 18f) * 7f * fade;
                        float squash = Mathf.Sin(d * 12f) * 0.045f * fade;

                        player.transform.position = posPlayer + new Vector3(swayX, 0f, 0f);
                        player.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                        player.transform.localScale = new Vector3(baseScale.x * (1f + squash), baseScale.y * (1f - squash), 1f);

                        for (int i = 0; i < 3; i++)
                        {
                            float ang = d * 7.5f + i * (Mathf.PI * 2f / 3f);
                            float rx = Mathf.Cos(ang) * 0.52f;
                            float ry = Mathf.Sin(ang) * 0.16f;
                            stars[i].position = player.transform.position + new Vector3(rx, 1.62f + ry, 0f);
                            float stScale = (0.85f + 0.25f * Mathf.Sin(ang)) * Mathf.Clamp01(fade * 2.2f);
                            stars[i].localScale = new Vector3(stScale, stScale, 1f);
                            stars[i].localRotation = Quaternion.Euler(0f, 0f, d * 220f);
                        }
                        yield return null;
                    }

                    for (int i = 0; i < 3; i++)
                        if (stars[i] != null) Destroy(stars[i].gameObject);

                    player.transform.position = posPlayer;
                    player.transform.localRotation = Quaternion.identity;
                    player.transform.localScale = baseScale;

                    
                    if (!pulou && cockpitTerminalObj != null)
                    {
                        if (fundoImg != null) fundoImg.color = new Color(0.02f, 0.05f, 0.12f, 0.88f);
                        cockpitTerminalObj.SetActive(true);
                        AudioManager.Play(Sfx.PowerActivate, 0.95f);

                        float termTimer = 0f;
                        bool confirmouTerminal = false;
                        while (termTimer < 7.5f && !confirmouTerminal && !pulou)
                        {
                            termTimer += Time.unscaledDeltaTime;
                            if (cockpitTerminalText != null)
                            {
                                float glow = 0.8f + 0.2f * Mathf.Sin(termTimer * 6f);
                                cockpitTerminalText.color = new Color(0.35f, 0.95f, 1f, glow);
                            }
                            if (Input.anyKeyDown) confirmouTerminal = true;
                            yield return null;
                        }
                        AudioManager.Play(Sfx.PowerUp, 0.95f);
                        cockpitTerminalObj.SetActive(false);
                    }
                }
            }

            if (canvasObj != null) Destroy(canvasObj);

            if (propShip != null)
            {
                if (shipSr != null && spriteNavePousada != null) shipSr.sprite = spriteNavePousada;
                propShip.transform.position = posShip;
                propShip.transform.localRotation = Quaternion.identity;
                propShip.transform.localScale = escShip;
            }

            if (player != null)
            {
                player.gameObject.SetActive(true);
                player.transform.position = posPlayer;
                player.transform.localRotation = Quaternion.identity;
                if (player.spriteIdle != null && player.spriteRenderer != null)
                    player.spriteRenderer.sprite = player.spriteIdle;
            }

            if (prb != null)
            {
                prb.bodyType = RigidbodyType2D.Dynamic;
                prb.linearVelocity = Vector2.zero;
            }

            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Playing);
            Input.ResetInputAxes();
            Destroy(this);
        }
    }
}
