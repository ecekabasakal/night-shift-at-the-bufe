using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NightShift.PlayModeTests
{
    // Every screen of the real UI must stay inside the screen, with a small margin, at any aspect ratio,
    // and the world camera must draw exactly where the UI's 960 x 540 root is.
    // The Editor cannot change its own screen size in a test, so the test checks the real wiring at the
    // current size, then maps each screen's real UI rectangles to the listed resolutions with the same
    // fit (CanvasScaler Expand = GameLayout.FitScale, camera = GameLayout.LetterboxViewport).
    public class ScreenFitTests
    {
        private static readonly Vector2Int[] Resolutions =
        {
            new Vector2Int(960, 540),   // itch.io embed, 16:9
            new Vector2Int(1440, 900),  // MacBook, 16:10
            new Vector2Int(2880, 1800), // MacBook Retina full screen, 16:10
            new Vector2Int(1024, 768),  // 4:3
            new Vector2Int(2560, 1080), // 21:9
            new Vector2Int(1920, 1080), // 16:9
        };

        // Texts and buttons keep at least this many logical pixels from the left and right edges of the game area
        // (HUD texts fill the strip's full height and centre their line, so top and bottom only need to be inside).
        private const float EdgeMargin = 4f;

        private GameData data;
        private UIController ui;
        private RectTransform root;

        [UnitySetUp]
        public IEnumerator LoadMainScene()
        {
            data = GameData.LoadFromResources();
            GameBootstrap.NoteStoreOverride = new MemoryNoteStore();
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            ui = Object.FindFirstObjectByType<UIController>();
            root = (RectTransform)GameObject.Find("Canvas/Root").transform;
        }

        [TearDown]
        public void RemoveNoteStoreOverride()
        {
            GameBootstrap.NoteStoreOverride = null;
        }

        [UnityTest]
        public IEnumerator CanvasAndCamera_UseTheSameFittedGameArea()
        {
            yield return null;

            CanvasScaler scaler = root.GetComponentInParent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.Expand), "Expand keeps the 960 x 540 root inside the screen");
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(GameLayout.LogicalWidth, GameLayout.LogicalHeight)));
            Assert.That(root.rect.size, Is.EqualTo(new Vector2(GameLayout.LogicalWidth, GameLayout.LogicalHeight)), "root size");
            Assert.That(root.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.5f)), "root is centred");
            Assert.That(root.anchorMax, Is.EqualTo(new Vector2(0.5f, 0.5f)), "root is centred");

            // The real objects at the Editor's current screen size.
            Canvas canvas = root.GetComponentInParent<Canvas>();
            Assert.That(canvas.scaleFactor, Is.EqualTo(GameLayout.FitScale(Screen.width, Screen.height)).Within(0.001f), "canvas scale");
            Rect expected = GameLayout.LetterboxViewport(Screen.width, Screen.height);
            Rect actual = Camera.main.rect;
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.0001f), "camera viewport x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.0001f), "camera viewport y");
            Assert.That(actual.width, Is.EqualTo(expected.width).Within(0.0001f), "camera viewport width");
            Assert.That(actual.height, Is.EqualTo(expected.height).Within(0.0001f), "camera viewport height");

            foreach (Vector2Int size in Resolutions)
            {
                Rect viewport = GameLayout.LetterboxViewport(size.x, size.y);
                Rect pixels = new Rect(viewport.x * size.x, viewport.y * size.y, viewport.width * size.x, viewport.height * size.y);
                Rect uiArea = GameAreaInPixels(size);
                string at = size.x + "x" + size.y;

                Assert.That(pixels.xMin, Is.GreaterThanOrEqualTo(-0.01f), at);
                Assert.That(pixels.yMin, Is.GreaterThanOrEqualTo(-0.01f), at);
                Assert.That(pixels.xMax, Is.LessThanOrEqualTo(size.x + 0.01f), at);
                Assert.That(pixels.yMax, Is.LessThanOrEqualTo(size.y + 0.01f), at);
                Assert.That(pixels.width / pixels.height, Is.EqualTo(16f / 9f).Within(0.001f), at + ": camera keeps 16:9");
                Assert.That(pixels.x, Is.EqualTo(uiArea.x).Within(0.5f), at + ": world and UI line up (x)");
                Assert.That(pixels.y, Is.EqualTo(uiArea.y).Within(0.5f), at + ": world and UI line up (y)");
                Assert.That(pixels.width, Is.EqualTo(uiArea.width).Within(0.5f), at + ": world and UI line up (width)");
                Assert.That(pixels.height, Is.EqualTo(uiArea.height).Within(0.5f), at + ": world and UI line up (height)");
            }
        }

        [UnityTest]
        public IEnumerator EveryScreen_StaysInsideTheScreen_AtCommonResolutions()
        {
            CustomerData bekci = System.Array.Find(data.Customers, c => c.id == "c04_bekci"); // has the third (special) button
            Assert.That(bekci.specialActionKey, Is.Not.Empty);
            ui.SetMistakes(2, 3);
            ui.SetPreviousNote(data.Get(HandoverNotes.OptionKey(0)));

            ui.ShowTitle();
            yield return CheckScreen("title");

            ui.ShowIntroNote();
            yield return CheckScreen("intro note");

            ui.ShowCustomer(bekci);
            ui.SetShiftView(true);
            yield return CheckScreen("customer: HUD, dialogue, three buttons, Shift hint");

            GameObject.Find("Hud/NotebookButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(ui.IsNotebookOpen, Is.True, "notebook open");
            yield return CheckScreen("notebook with the previous shift's note");
            GameObject.Find("Notebook/Paper/CloseButton").GetComponent<Button>().onClick.Invoke();
            ui.SetShiftView(false);

            ui.ShowFeedback(bekci.wrongResultKey, false, MistakeExplanations.FeedbackLine(data, bekci));
            yield return CheckScreen("feedback");

            ui.ShowEnding(EndingId.Seen, ThreeMistakeLines());
            yield return CheckScreen("ending seen");
            ui.ShowEnding(EndingId.Fired, ThreeMistakeLines());
            yield return CheckScreen("ending fired");
            ui.ShowEndingWithHandover(EndingId.Changed);
            yield return CheckScreen("ending changed, handover choice");
            ui.ShowEndingWithHandover(EndingId.Morning);
            yield return CheckScreen("ending morning, handover choice");
            ui.ShowHandoverDone();
            yield return CheckScreen("ending morning, handover done");
        }

        // After every possible mistake the dialogue box shows the customer's feedback line plus the rule line;
        // the lost ending lists up to three mistakes. Unity's own text layout must fit all of it in the box.
        [UnityTest]
        public IEnumerator MistakeTexts_FitTheirBoxes()
        {
            foreach (CustomerData c in data.Customers)
            {
                ui.ShowCustomer(c);
                ui.ShowFeedback(c.wrongResultKey, false, MistakeExplanations.FeedbackLine(data, c));
                yield return null;
                AssertFits(GameObject.Find("DialogueBox/Body").GetComponent<Text>(), c.id + ": feedback + explanation");
            }

            ui.ShowEnding(EndingId.Fired, ThreeMistakeLines());
            yield return null;
            AssertFits(GameObject.Find("EndingScreen/MistakeList").GetComponent<Text>(), "ending mistake list");
            AssertFits(GameObject.Find("EndingScreen/Body").GetComponent<Text>(), "ending body above the list");
        }

        // Lays the text out with truncation instead of overflow: nothing may be cut off.
        private static void AssertFits(Text text, string what)
        {
            Vector2 size = text.rectTransform.rect.size;
            TextGenerationSettings settings = text.GetGenerationSettings(size);
            settings.verticalOverflow = VerticalWrapMode.Truncate;
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            TextGenerator truncated = new TextGenerator();
            truncated.Populate(text.text, settings);

            // The same font size with best fit off and overflow allowed lays out every character (best fit ignores overflow).
            settings.resizeTextForBestFit = false;
            settings.fontSize = truncated.fontSizeUsedForBestFit;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator full = new TextGenerator();
            full.Populate(text.text, settings);

            Assert.That(truncated.characterCountVisible, Is.EqualTo(full.characterCountVisible),
                what + ": text is cut off in a " + size + " box: '" + text.text + "'");
        }

        // The longest three list lines: the most a lost ending can show (fired at the third mistake).
        private string[] ThreeMistakeLines()
        {
            List<string> lines = new List<string>();
            foreach (CustomerData c in data.Customers) lines.Add(MistakeExplanations.ListLine(data, c));
            lines.Sort((a, b) => b.Length.CompareTo(a.Length));
            return lines.GetRange(0, 3).ToArray();
        }

        // Every visible UI element of the current screen, mapped to each resolution, must be on screen;
        // texts and buttons also keep EdgeMargin from the game area's left and right edges.
        private IEnumerator CheckScreen(string screenName)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();

            int checkedCount = 0;
            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(false))
            {
                if (graphic.name.StartsWith("Letterbox") || !graphic.enabled) continue;
                Rect logical = LogicalRect(graphic.rectTransform);
                bool needsMargin = graphic is Text || graphic.GetComponent<Selectable>() != null;
                string what = screenName + ": " + PathOf(graphic.transform);
                checkedCount++;

                float margin = needsMargin ? EdgeMargin : 0f;
                Assert.That(logical.xMin, Is.GreaterThanOrEqualTo(margin - 0.01f), what + " (left edge, logical " + logical + ")");
                Assert.That(logical.yMin, Is.GreaterThanOrEqualTo(-0.01f), what + " (bottom edge, logical " + logical + ")");
                Assert.That(logical.xMax, Is.LessThanOrEqualTo(GameLayout.LogicalWidth - margin + 0.01f), what + " (right edge, logical " + logical + ")");
                Assert.That(logical.yMax, Is.LessThanOrEqualTo(GameLayout.LogicalHeight + 0.01f), what + " (top edge, logical " + logical + ")");

                foreach (Vector2Int size in Resolutions)
                {
                    Rect area = GameAreaInPixels(size);
                    float scale = GameLayout.FitScale(size.x, size.y);
                    Rect pixels = new Rect(area.x + logical.x * scale, area.y + logical.y * scale, logical.width * scale, logical.height * scale);
                    string at = what + " at " + size.x + "x" + size.y + " (pixels " + pixels + ")";
                    Assert.That(pixels.xMin >= -0.5f && pixels.yMin >= -0.5f && pixels.xMax <= size.x + 0.5f && pixels.yMax <= size.y + 0.5f,
                        Is.True, at);
                }
            }
            Assert.That(checkedCount, Is.GreaterThan(0), screenName + ": nothing visible");
        }

        // Where the 960 x 540 root lands on a screen of the given size: scaled by FitScale and centred.
        private static Rect GameAreaInPixels(Vector2Int size)
        {
            float scale = GameLayout.FitScale(size.x, size.y);
            float width = GameLayout.LogicalWidth * scale;
            float height = GameLayout.LogicalHeight * scale;
            return new Rect((size.x - width) * 0.5f, (size.y - height) * 0.5f, width, height);
        }

        // A RectTransform's rectangle in the root's logical pixels (origin bottom-left of the 960 x 540 area),
        // independent of the real screen size.
        private Rect LogicalRect(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 corner in corners)
            {
                Vector3 local = root.InverseTransformPoint(corner);
                Vector2 p = new Vector2(local.x - root.rect.xMin, local.y - root.rect.yMin);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private string PathOf(Transform t)
        {
            List<string> names = new List<string>();
            for (Transform at = t; at != null && at != root; at = at.parent) names.Insert(0, at.name);
            return string.Join("/", names);
        }
    }
}
