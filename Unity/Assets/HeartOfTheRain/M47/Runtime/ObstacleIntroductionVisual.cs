using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayHUD
    {
        const string ObstacleArchResource = "HOTR_ObstacleIntroduction/MuromDisplayArch";
        const float IntroductionWidth = 654f;
        const float ArtworkSill = 320f;
        const float CopyTop = 337f;
        const float InstructionTop = 450f;

        CanvasGroup introductionVisual;
        RectTransform introductionArtwork;
        Image introductionCountdown;
        Sprite introductionPaper;
        Sprite introductionRail;
        Texture2D introductionPaperTexture;
        bool introductionReducedMotion;
        float introductionArtworkBottom;

        void BuildObstacleIntroduction(ObstacleIntroductionCard card, Sprite obstacle, bool reducedMotion)
        {
            OpenModal(new Color(.055f, .14f, .13f, .69f));
            var panel = (RectTransform)GO("Dialog", modal).transform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(IntroductionWidth, 682f);
            panel.anchoredPosition = Vector2.zero;
            introductionVisual = panel.gameObject.AddComponent<CanvasGroup>();
            introductionReducedMotion = reducedMotion;

            EnsureIntroductionSprites();
            var copy = Picture(panel, null, 11f, CopyTop, 632f, 345f, true);
            copy.name = "Obstacle intro copy";
            copy.sprite = introductionPaper;

            var arch = Picture(panel, null, -9f, -49f, 672f, 448f);
            arch.name = "Obstacle intro arch";
            arch.sprite = Resources.Load<Sprite>(ObstacleArchResource);
            arch.enabled = arch.sprite != null;

            var sprite = obstacle ? obstacle : assets.Get(card.ArtKey);
            if (sprite)
            {
                var (width, height, tail) = card.Family switch
                {
                    "laser" => (126f, 366f, .038f),
                    "egg" => (296f, 366f, .11f),
                    "ghostbox" => (366f, 366f, .138f),
                    _ => (268f, 204f, -.015f)
                };
                float scale = Mathf.Min(width / sprite.rect.width, height / sprite.rect.height);
                Vector2 size = sprite.rect.size * scale;
                introductionArtworkBottom = ArtworkSill + size.x * tail;
                var icon = Picture(panel, null, 0f, 0f, size.x, size.y);
                icon.name = "Obstacle intro artwork";
                icon.sprite = sprite;
                introductionArtwork = icon.rectTransform;
                introductionArtwork.pivot = new Vector2(.5f, 0f);
                if (card.Family == "coop")
                {
                    float d = size.x;
                    Picture(introductionArtwork, "hen", d*.11f, d*.085f, d*.78f, d*.78f);
                    Picture(introductionArtwork, "goldenegg", d*.64f, d*.54f, d*.42f, d*.42f);
                }
                if (card.Family == "blueprint")
                {
                    // The instruction names the pins. Keep them attached to the
                    // sheet during its entrance, using the same artwork as the board.
                    float diameter = size.x * .16f;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float x = (corner & 1) == 0 ? 0 : size.x - diameter;
                        float y = (corner & 2) == 0 ? 0 : size.y - diameter;
                        Picture(introductionArtwork, "blueprint_pin", x, y, diameter, diameter);
                    }
                }
            }

            var title = IntroductionText(panel, "title", card.Title(GameLocale.Current),
                new Rect(51f, 367f, 552f, 72f), 50, 30, new Color32(32, 64, 57, 255));
            title.name = "Obstacle intro title";
            string instructions = card.Instruction(GameLocale.Current);
            var body = IntroductionText(panel, "body", instructions,
                new Rect(56f, InstructionTop, 542f, 184f), 29, 29, new Color32(38, 61, 51, 255));
            body.name = "Obstacle intro instructions";
            body.alignment = TextAnchor.UpperLeft;
            body.lineSpacing = 1.13f;
            body.resizeTextForBestFit = false;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            float bodyHeight = Mathf.Max(148f, Mathf.Ceil(body.preferredHeight + 22f));
            body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
            float railTop = InstructionTop + bodyHeight + 10f;
            float cardHeight = railTop + 34f;
            panel.sizeDelta = new Vector2(IntroductionWidth, cardHeight);
            copy.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, cardHeight - CopyTop);

            var rail = Picture(panel, null, 56f, railTop, 542f, 7f, true);
            rail.name = "Obstacle intro countdown track";
            rail.sprite = introductionRail;
            rail.color = new Color32(219, 202, 170, 255);
            introductionCountdown = Picture(panel, null, 56f, railTop, 542f, 7f);
            introductionCountdown.name = "Obstacle intro countdown";
            introductionCountdown.sprite = introductionRail;
            introductionCountdown.type = Image.Type.Filled;
            introductionCountdown.fillMethod = Image.FillMethod.Horizontal;
            introductionCountdown.preserveAspect = false;
            introductionCountdown.color = new Color32(169, 111, 58, 255);
            UpdateIntroductionVisual(panel, 0f, 1f);
        }

        Text IntroductionText(Transform parent, string role, string text, Rect bounds,
            int size, int minimumSize, Color color)
        {
            bool bold = role == "title";
            var label = Label(parent, text, bounds.x, bounds.y, bounds.width, bounds.height, size, color, bold);
            SetDialogText(label, role, text, bold);
            label.resizeTextMinSize = minimumSize;
            return label;
        }

        void UpdateIntroductionVisual(RectTransform panel, float reveal, float fraction)
        {
            float ease = introductionReducedMotion ? 1f : 1f - Mathf.Pow(1f - reveal, 3f);
            introductionVisual.alpha = Mathf.Lerp(.72f, 1f, ease);
            panel.localScale = Vector3.one * Mathf.Lerp(.97f, 1f, ease);
            introductionCountdown.fillAmount = fraction;
            if (introductionArtwork)
            {
                introductionArtwork.anchoredPosition = new Vector2(IntroductionWidth / 2f,
                    -introductionArtworkBottom - 11f * (1f - ease));
                introductionArtwork.localScale = Vector3.one * Mathf.Lerp(.95f, 1f, ease);
            }
        }

        void EnsureIntroductionSprites()
        {
            if (introductionPaper) return;
            const int size = 96;
            const float radius = 33f;
            introductionPaperTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Obstacle introduction panel geometry",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var bottom = new Color32(245, 231, 203, 255);
            var top = new Color32(253, 248, 233, 255);
            var edge = new Color32(173, 130, 82, 255);
            var innerEdge = new Color32(227, 196, 147, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float side = Mathf.Min(x + .5f, size - x - .5f);
                float dx = Mathf.Max(0f, radius - side);
                float dy = Mathf.Max(0f, radius - (y + .5f));
                float inset = Mathf.Min(side, radius - Mathf.Sqrt(dx * dx + dy * dy));
                Color color = Color32.Lerp(bottom, top, (float)y / (size - 1));
                if (inset < 7f) color = inset < 2f ? edge : inset < 5f ? top : innerEdge;
                color.a = Mathf.Clamp01(inset + .5f);
                pixels[y * size + x] = color;
            }
            introductionPaperTexture.SetPixels32(pixels);
            introductionPaperTexture.Apply(false, true);
            introductionPaper = Sprite.Create(introductionPaperTexture, new Rect(0, 0, size, size),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(34, 34, 34, 5));
            introductionRail = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));
        }

        void ClearIntroductionVisual()
        {
            introductionVisual = null;
            introductionArtwork = null;
            introductionCountdown = null;
        }

        void DisposeIntroductionSprites()
        {
            ReleaseIntroductionSprite(introductionRail);
            ReleaseIntroductionSprite(introductionPaper);
            ReleaseIntroductionSprite(introductionPaperTexture);
        }

        static void ReleaseIntroductionSprite(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
