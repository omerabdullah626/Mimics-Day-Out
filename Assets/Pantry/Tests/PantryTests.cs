using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MimicsDayOut.Tests
{
    public sealed class PantryTests
    {
        PantryGame game;
        Keyboard keys;
        InputSettings.BackgroundBehavior previousFocus;
        InputSettings.EditorInputBehaviorInPlayMode previousRouting;
        float best;
        int score;

        IEnumerator Hold(int frames, params Key[] buttons)
        {
            for (int i = 0; i < frames; i++)
            {
                InputSystem.QueueStateEvent(keys, new KeyboardState(buttons));
                yield return null;
            }
        }

        IEnumerator Place(float x, float z, float y = .03f)
        {
            game.chest.position = new Vector3(x,y,z);
            game.chest.linearVelocity = Vector3.zero;
            yield return Hold(8);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            best = PlayerPrefs.GetFloat(PantryGame.BestKey, -1);
            score = PlayerPrefs.GetInt("Pantry.Score", -1);
            previousFocus = InputSystem.settings.backgroundBehavior;
            previousRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys = InputSystem.AddDevice<Keyboard>();
            Time.captureDeltaTime = .02f;
            yield return SceneManager.LoadSceneAsync("01_KitchenPantry");
            game = Object.FindFirstObjectByType<PantryGame>();
            yield return Hold(10);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0;
            InputSystem.RemoveDevice(keys);
            InputSystem.settings.backgroundBehavior = previousFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
            if (best < 0) PlayerPrefs.DeleteKey(PantryGame.BestKey);
            else PlayerPrefs.SetFloat(PantryGame.BestKey, best);
            if (score < 0) PlayerPrefs.DeleteKey("Pantry.Score");
            else PlayerPrefs.SetInt("Pantry.Score", score);
            PlayerPrefs.Save();
            Time.timeScale = 1;
            yield return null;
        }

        IEnumerator EatBoth()
        {
            foreach (var item in game.cheese)
            {
                yield return Place(item.position.x, item.position.z-.8f);
                yield return Hold(2,Key.W, Key.E);
                Assert.IsTrue(keys.eKey.isPressed, "Synthetic keyboard did not reach the game");
                yield return Hold(3);
            }
            Assert.AreEqual(2, game.Held);
        }

        [UnityTest]
        public IEnumerator HeavyJumpFailsThenThrowAndRetrieve()
        {
            yield return EatBoth();
            yield return Place(0,-3.3f);
            yield return Hold(1,Key.Space,Key.W);
            yield return Hold(35,Key.W);
            Assert.Less(game.chest.position.y,.1f,"Two cheeses should be too heavy");
            Assert.Less(game.chest.position.z,-1.3f);

            yield return Place(0,-4.25f);
            yield return Hold(3,Key.W,Key.Q);
            Assert.IsTrue(game.Aiming);
            yield return Hold(55);
            Assert.AreEqual(1,game.Held);
            Assert.That(game.cheese[1].position.y,Is.InRange(1.2f,1.4f));
            yield return Hold(7,Key.W);
            yield return Hold(1,Key.W,Key.Space);
            yield return Hold(24,Key.W);
            yield return Hold(18);
            Assert.That(game.chest.position.y,Is.InRange(1f,1.1f),"One cheese clears the tabletop");
            Assert.AreEqual(10,game.Score);
            yield return Hold(1,Key.E,Key.W);
            Assert.AreEqual(2,game.Held,"Recover the thrown cheese");
            // Line up with the open approach in front of the brick pillars.
            for (int i = 0; i < 24; i++)
            {
                float dz = .24f - game.chest.position.z;
                if (Mathf.Abs(dz) < .13f) break;
                yield return Hold(1, dz > 0 ? Key.W : Key.S);
            }
            yield return Hold(2);
            yield return Hold(38,Key.D);
            Assert.IsTrue(game.Won, $"Finish via the tabletop from {game.chest.position}");
        }

        [UnityTest]
        public IEnumerator LockedDoorPauseAndRampEscape()
        {
            yield return Place(3.87f,.48f,1.08f);
            Assert.IsFalse(game.Won);
            yield return Hold(1,Key.Escape);
            yield return Hold(3);
            Assert.IsTrue(game.Paused);
            yield return Hold(1,Key.Escape);
            yield return Hold(3);
            Assert.IsFalse(game.Paused);
            yield return EatBoth();
            yield return Place(-7.44f,.32f);
            yield return Hold(55,Key.D);
            Assert.That(game.chest.position.y,Is.InRange(1f,1.1f),"Ramp should carry both cheeses");
            yield return Hold(50,Key.D);
            Assert.IsTrue(game.Won);
            game.Restart();
            yield return null;
            yield return null;
            game = Object.FindFirstObjectByType<PantryGame>();
            Assert.AreEqual(0,game.Held);
            Assert.AreEqual(0,game.Score);
            Assert.IsFalse(game.Won);
        }
    }
}
