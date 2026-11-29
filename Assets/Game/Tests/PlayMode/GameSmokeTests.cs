using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NightShift.PlayModeTests
{
    // Smoke test of the real game: loads the Main scene and plays it by pressing the on-screen buttons, as a player's clicks would.
    // Any exception or error log during the run fails the test (Unity Test Framework default).
    // Shift cannot be simulated through the legacy Input class, so Shift vision is not covered here.
    public class GameSmokeTests
    {
        // Object paths created by the UI and Art code.
        private const string StartButton = "TitleScreen/StartButton";
        private const string NoteContinueButton = "NoteScreen/Paper/ContinueButton";
        private const string SellButton = "Actions/SellButton";
        private const string RefuseButton = "Actions/RefuseButton";
        private const string SpecialButton = "Actions/SpecialButton";
        private const string FeedbackContinueButton = "Actions/ContinueButton";
        private const string PlayAgainButton = "EndingScreen/PlayAgainButton";
        private const string HandoverPrompt = "EndingScreen/HandoverPrompt";
        private const string HandoverButtonPrefix = "EndingScreen/HandoverButton"; // + 1..3
        private const string HandoverDone = "EndingScreen/HandoverDone";
        private const string NotebookButton = "Hud/NotebookButton";
        private const string NotebookCloseButton = "Notebook/Paper/CloseButton";
        private const string PreviousNoteHeading = "Notebook/Paper/PreviousNoteHeading";
        private const string PreviousNote = "Notebook/Paper/PreviousNote";

        private const int ChosenNoteIndex = 1; // the second of the three handover notes

        private GameData data;
        private MemoryNoteStore noteStore;

        [UnitySetUp]
        public IEnumerator LoadMainScene()
        {
            data = GameData.LoadFromResources();
            // Before the scene creates GameBootstrap: the tests must never write the developer's PlayerPrefs.
            noteStore = new MemoryNoteStore();
            GameBootstrap.NoteStoreOverride = noteStore;
            SceneManager.LoadScene("Main");
            yield return WaitFrames(3);
        }

        [TearDown]
        public void RemoveNoteStoreOverride()
        {
            GameBootstrap.NoteStoreOverride = null;
        }

        [UnityTest]
        public IEnumerator CleanNight_ReachesMorning_ThenPlayAgainStartsAFreshNight()
        {
            AssertOneOfEach();
            AssertOnlyTitleIsShown();
            yield return Screenshot("1-title");

            yield return Click(StartButton);
            Assert.That(IsShown("NoteScreen"), Is.True, "The note should follow the Start button");
            Assert.That(IsShown("TitleScreen"), Is.False);
            yield return Screenshot("2-note");

            yield return Click(NoteContinueButton);

            for (int i = 0; i < data.Customers.Length; i++)
            {
                CustomerData customer = data.Customers[i];
                AssertCustomerIsShown(customer);
                if (i == 0)
                {
                    yield return Screenshot("3-customer");

                    // Nobody has left a note yet: the notebook has no previous-note block.
                    yield return Click(NotebookButton);
                    Assert.That(IsShown("Notebook"), Is.True, "notebook after its button");
                    Assert.That(IsShown(PreviousNoteHeading), Is.False, "previous-note heading without a saved note");
                    Assert.That(IsShown(PreviousNote), Is.False, "previous note without a saved note");
                    yield return Click(NotebookCloseButton);
                    Assert.That(IsShown("Notebook"), Is.False, "notebook after Close");
                }

                yield return Click(ButtonFor(customer.GetCorrectAction()));

                Assert.That(TextOf("DialogueBox/Body"), Is.EqualTo(data.Get(customer.correctResultKey)), customer.id + ": feedback line");
                Assert.That(RedMistakeMarks(), Is.EqualTo(0), customer.id + ": a correct decision is not a mistake");
                if (i == 0) yield return Screenshot("4-feedback");

                yield return Click(FeedbackContinueButton);
            }

            // A good ending first asks for a handover note; Play again only comes after one is chosen.
            AssertEndingIsShown(EndingId.Morning);
            Assert.That(IsShown("EndingScreen/MistakeList"), Is.False, "no mistake list on a good ending");
            AssertHandoverChoiceIsShown();
            Assert.That(noteStore.Load(), Is.EqualTo(""), "nothing is saved before a note is chosen");
            yield return Screenshot("5-ending");

            string chosenKey = HandoverNotes.OptionKey(ChosenNoteIndex);
            yield return Click(HandoverButtonPrefix + (ChosenNoteIndex + 1));

            AssertEndingIsShown(EndingId.Morning);
            AssertHandoverDoneIsShown();
            Assert.That(noteStore.Load(), Is.EqualTo(chosenKey), "the store keeps the key of the chosen note");
            yield return Screenshot("6-handover-done");

            // A fast second click (a double click on the note) must not skip the confirmation line.
            yield return Click(PlayAgainButton);
            AssertHandoverDoneIsShown();

            yield return WaitForEndingConfirmDelay();
            yield return Click(PlayAgainButton);
            AssertOnlyTitleIsShown();
            AssertOneOfEach();

            // Second, short run: the first customer again, served, and the second one arrives.
            yield return Click(StartButton);
            yield return Click(NoteContinueButton);
            AssertCustomerIsShown(data.Customers[0]);
            AssertHudIsReset();

            // The note left this morning is now in the notebook, after the rules.
            yield return Click(NotebookButton);
            Assert.That(TextOf(PreviousNoteHeading), Is.EqualTo(data.Get("ui.previousNote")), "previous-note heading");
            Assert.That(TextOf(PreviousNote), Is.EqualTo(data.Get(chosenKey)), "previous note");
            yield return Screenshot("7-notebook-note");
            yield return Click(NotebookCloseButton);

            yield return Click(ButtonFor(data.Customers[0].GetCorrectAction()));
            yield return Click(FeedbackContinueButton);
            AssertCustomerIsShown(data.Customers[1]);

            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WrongChoices_ReachFired_ThenPlayAgainResetsTheMistakes()
        {
            int maxMistakes = data.Balance.maxMistakes;
            int mistakes = 0;
            System.Collections.Generic.List<string> mistakeLines = new System.Collections.Generic.List<string>();

            yield return Click(StartButton);
            yield return Click(NoteContinueButton);

            for (int i = 0; i < data.Customers.Length && mistakes < maxMistakes; i++)
            {
                CustomerData customer = data.Customers[i];
                AssertCustomerIsShown(customer);

                bool wrong = customer.wrongOutcome == "mistake";
                PlayerAction action = customer.GetCorrectAction();
                if (wrong) action = action == PlayerAction.Sell ? PlayerAction.Refuse : PlayerAction.Sell;

                yield return Click(ButtonFor(action));

                if (wrong) mistakes++;
                if (wrong) mistakeLines.Add(MistakeExplanations.ListLine(data, customer));
                string expectedBody = wrong
                    ? data.Get(customer.wrongResultKey) + "\n" + MistakeExplanations.FeedbackLine(data, customer)
                    : data.Get(customer.correctResultKey);
                Assert.That(TextOf("DialogueBox/Body"), Is.EqualTo(expectedBody), customer.id + ": feedback line and, after a mistake, which rule was broken");
                Assert.That(RedMistakeMarks(), Is.EqualTo(mistakes), customer.id + ": red mistake marks in the HUD");

                yield return Click(FeedbackContinueButton);
            }

            Assert.That(mistakes, Is.EqualTo(maxMistakes), "The data should allow enough ordinary mistakes to get fired");
            AssertEndingIsShown(EndingId.Fired);
            AssertNoHandoverIsShown();
            Assert.That(TextOf("EndingScreen/MistakeList"),
                Is.EqualTo(data.Get(MistakeExplanations.ListHeadingKey) + "\n" + string.Join("\n", mistakeLines.ToArray())),
                "the fired ending lists the night's mistakes, one line each");
            Assert.That(noteStore.Load(), Is.EqualTo(""), "a lost night leaves no note");

            yield return WaitForEndingConfirmDelay();
            yield return Click(PlayAgainButton);
            AssertOnlyTitleIsShown();

            yield return Click(StartButton);
            yield return Click(NoteContinueButton);
            AssertCustomerIsShown(data.Customers[0]);
            AssertHudIsReset();

            LogAssert.NoUnexpectedReceived();
        }

        // ---------- What should be on screen ----------

        private static void AssertOneOfEach()
        {
            Assert.That(CountInScene<Camera>(), Is.EqualTo(1), "cameras");
            Assert.That(CountInScene<AudioListener>(), Is.EqualTo(1), "audio listeners");
            Assert.That(CountInScene<EventSystem>(), Is.EqualTo(1), "event systems");
            Assert.That(CountInScene<Canvas>(), Is.EqualTo(1), "canvases");
        }

        private void AssertOnlyTitleIsShown()
        {
            Assert.That(IsShown("TitleScreen"), Is.True, "title screen");
            Assert.That(IsShown("NoteScreen"), Is.False, "note");
            Assert.That(IsShown("Hud"), Is.False, "HUD");
            Assert.That(IsShown("DialogueBox"), Is.False, "dialogue box");
            Assert.That(IsShown("Actions"), Is.False, "action buttons");
            Assert.That(IsShown("EndingScreen"), Is.False, "ending screen");
            Assert.That(IsShown("Notebook"), Is.False, "notebook");
            Assert.That(RendererOf("KioskView/EndingPicture").enabled, Is.False, "ending picture");
            Assert.That(RendererOf("KioskView/Shaken/Customer").enabled, Is.False, "customer picture");
            Assert.That(TextOf("TitleScreen/ShiftHintBox/ShiftHint"), Is.EqualTo(data.Get("ui.shiftHint")), "the Shift instruction on the title screen");
        }

        private void AssertCustomerIsShown(CustomerData customer)
        {
            Assert.That(IsShown("Hud"), Is.True, customer.id + ": HUD");
            Assert.That(TextOf("Hud/Clock"), Is.EqualTo(GameData.FormatClock(customer.arrivalMinute)), customer.id + ": clock");
            Assert.That(TextOf("DialogueBox/Name"), Is.EqualTo(data.Get(customer.nameKey)), customer.id + ": name");
            Assert.That(TextOf("DialogueBox/Body"), Is.EqualTo(data.Get(customer.greetingKey) + "\n" + data.Get(customer.requestKey)), customer.id + ": lines");
            // Shift is never held in this test: the hint line shows the dim reminder, not what the customer really is.
            Assert.That(TextOf("DialogueBox/ShiftHint"), Is.EqualTo(data.Get("ui.shiftHint")), customer.id + ": Shift reminder in the hint line");
            Assert.That(TextOf("DialogueBox/ShiftHint"), Is.Not.EqualTo(data.Get(customer.shiftHintKey)), customer.id + ": the customer's Shift hint must not show without Shift");
            Assert.That(IsShown(SellButton), Is.True, customer.id + ": Sell button");
            Assert.That(IsShown(RefuseButton), Is.True, customer.id + ": Refuse button");
            Assert.That(IsShown(SpecialButton), Is.EqualTo(customer.HasSpecialAction()), customer.id + ": third button");
            Assert.That(IsShown(FeedbackContinueButton), Is.False, customer.id + ": Continue button");

            SpriteRenderer picture = RendererOf("KioskView/Shaken/Customer");
            Assert.That(picture.enabled && picture.sprite != null, Is.True, customer.id + ": customer picture");
        }

        private void AssertEndingIsShown(EndingId ending)
        {
            Assert.That(IsShown("EndingScreen"), Is.True, "ending screen");
            Assert.That(IsShown("Hud"), Is.False, "HUD on the ending screen");
            Assert.That(TextOf("EndingScreen/Title"), Is.EqualTo(data.Get(DataParsing.EndingTitleKey(ending))));
            Assert.That(TextOf("EndingScreen/Body"), Is.EqualTo(data.Get(DataParsing.EndingBodyKey(ending))));

            SpriteRenderer picture = RendererOf("KioskView/EndingPicture");
            Assert.That(picture.enabled && picture.sprite != null, Is.True, "ending picture");
        }

        // Good ending, before a note is chosen: the prompt and the three notes, no Play again.
        private void AssertHandoverChoiceIsShown()
        {
            Assert.That(TextOf(HandoverPrompt), Is.EqualTo(data.Get("ui.handoverPrompt")), "handover prompt");
            for (int i = 0; i < HandoverNotes.OptionCount; i++)
            {
                string button = HandoverButtonPrefix + (i + 1);
                Assert.That(IsShown(button), Is.True, button);
                Assert.That(TextOf(button + "/Label"), Is.EqualTo("[" + (i + 1) + "] " + data.Get(HandoverNotes.OptionKey(i))), button + " label");
            }
            Assert.That(IsShown(HandoverDone), Is.False, "handover confirmation before a note is chosen");
            Assert.That(IsShown(PlayAgainButton), Is.False, "Play again before a note is chosen");
        }

        // Good ending, after a note is chosen: the confirmation line and Play again.
        private void AssertHandoverDoneIsShown()
        {
            AssertNoHandoverChoiceIsShown();
            Assert.That(TextOf(HandoverDone), Is.EqualTo(data.Get("ui.handoverDone")), "handover confirmation");
            Assert.That(IsShown(PlayAgainButton), Is.True, "Play again after a note is chosen");
        }

        // Bad ending: the plain ending screen.
        private void AssertNoHandoverIsShown()
        {
            AssertNoHandoverChoiceIsShown();
            Assert.That(IsShown(HandoverDone), Is.False, "handover confirmation on a lost night");
            Assert.That(IsShown(PlayAgainButton), Is.True, "Play again on a lost night");
        }

        private static void AssertNoHandoverChoiceIsShown()
        {
            Assert.That(IsShown(HandoverPrompt), Is.False, "handover prompt");
            for (int i = 0; i < HandoverNotes.OptionCount; i++)
            {
                Assert.That(IsShown(HandoverButtonPrefix + (i + 1)), Is.False, HandoverButtonPrefix + (i + 1));
            }
        }

        private void AssertHudIsReset()
        {
            Assert.That(RedMistakeMarks(), Is.EqualTo(0), "mistake marks after Play again");
            Assert.That(Find("Hud/MistakeMarks").transform.childCount, Is.EqualTo(data.Balance.maxMistakes), "one mark per allowed mistake");
            float fillWidth = ((RectTransform)Find("Hud/NoticedBar/NoticedFill").transform).sizeDelta.x;
            Assert.That(fillWidth, Is.EqualTo(0f).Within(0.01f), "Noticed meter after Play again");
        }

        // ---------- Helpers ----------

        private static string ButtonFor(PlayerAction action)
        {
            switch (action)
            {
                case PlayerAction.Sell: return SellButton;
                case PlayerAction.Refuse: return RefuseButton;
                default: return SpecialButton;
            }
        }

        // Presses a visible button, then waits a frame (the UI accepts one press per frame).
        private static IEnumerator Click(string path)
        {
            Button button = Find(path).GetComponent<Button>();
            Assert.That(button != null && button.IsInteractable(), Is.True, "'" + path + "' is not a usable button");
            button.onClick.Invoke();
            yield return null;
        }

        // Play again ignores clicks for the first second (UIController.EndingConfirmDelay); the UI counts clamped frame time.
        private static IEnumerator WaitForEndingConfirmDelay()
        {
            float elapsed = 0f;
            while (elapsed < 1.2f)
            {
                elapsed += Mathf.Min(Time.deltaTime, 0.1f);
                yield return null;
            }
        }

        // GameObject.Find only returns objects that are active, which here means "on screen".
        private static bool IsShown(string path)
        {
            GameObject found = GameObject.Find(path);
            return found != null && found.activeInHierarchy;
        }

        private static GameObject Find(string path)
        {
            GameObject found = GameObject.Find(path);
            Assert.That(found != null, Is.True, "'" + path + "' is not on screen");
            return found;
        }

        private static string TextOf(string path)
        {
            return Find(path).GetComponent<Text>().text;
        }

        private static SpriteRenderer RendererOf(string path)
        {
            return Find(path).GetComponent<SpriteRenderer>();
        }

        private static int RedMistakeMarks()
        {
            int red = 0;
            foreach (Image mark in Find("Hud/MistakeMarks").GetComponentsInChildren<Image>())
            {
                if (mark.color == UITheme.Danger) red++;
            }
            return red;
        }

        private static int CountInScene<T>() where T : Component
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                foreach (GameObject root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                {
                    count += root.GetComponentsInChildren<T>(true).Length;
                }
            }
            return count;
        }

        private static IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        // Saves a picture of the screen to <project>/Logs/screens/. Never fails the test.
        private static IEnumerator Screenshot(string name)
        {
            try
            {
                string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "screens");
                Directory.CreateDirectory(folder);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            }
            catch (Exception exception)
            {
                Debug.Log("Screenshot '" + name + "' was not taken: " + exception.Message);
            }
            yield return WaitFrames(2);
        }
    }
}
