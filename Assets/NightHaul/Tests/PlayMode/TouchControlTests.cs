using System.Collections;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>Simulates several fingers at once on the on-screen controls.</summary>
    public class TouchControlTests : GameTestBase
    {
        protected override bool ShowTouchControls => true;

        static PointerEventData Finger(int id, Vector2 position)
        {
            return new PointerEventData(EventSystem.current) { pointerId = id, position = position, pressPosition = position };
        }

        static Vector2 ScreenPoint(Component c) => RectTransformUtility.WorldToScreenPoint(null, c.transform.position);

        [UnityTest]
        public IEnumerator Moving_looking_and_pressing_a_button_at_the_same_time()
        {
            var touch = Session.Hud.Touch;
            Assert.IsTrue(touch.isActiveAndEnabled, "Touch controls are on screen.");
            Player.Teleport(new Vector3(0f, 0.05f, 1.5f), 0f);
            yield return Frames(2);
            var start = PlayerAgent.transform.position;
            float startYaw = Player.Yaw;
            Assert.IsTrue(PlayerAgent.FlashlightOn);

            var moveRect = (RectTransform)touch.Joystick.transform;
            var lookRect = (RectTransform)touch.LookPad.transform;
            var left = Finger(1, ScreenPoint(moveRect));
            var right = Finger(2, ScreenPoint(lookRect));
            ExecuteEvents.Execute(touch.Joystick.gameObject, left, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(touch.LookPad.gameObject, right, ExecuteEvents.pointerDownHandler);

            float radius = 130f * touch.GetComponentInParent<Canvas>().scaleFactor;
            left.position += new Vector2(0f, radius * 0.6f);
            ExecuteEvents.Execute(touch.Joystick.gameObject, left, ExecuteEvents.dragHandler);
            Assert.Greater(touch.Joystick.Value.y, 0.3f);
            Assert.IsFalse(touch.Joystick.AtEdge, "Part way is walking, not running.");

            float end = Time.time + 0.8f;
            bool pressedLight = false;
            while (Time.time < end)
            {
                right.delta = new Vector2(150f * Time.deltaTime, 0f);
                right.position += right.delta;
                ExecuteEvents.Execute(touch.LookPad.gameObject, right, ExecuteEvents.dragHandler);
                if (!pressedLight && Time.time > end - 0.4f)
                {
                    pressedLight = true;
                    var third = Finger(3, ScreenPoint(touch.Flashlight));
                    ExecuteEvents.Execute(touch.Flashlight.gameObject, third, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(touch.Flashlight.gameObject, third, ExecuteEvents.pointerUpHandler);
                }
                yield return null;
            }

            Assert.Greater((PlayerAgent.transform.position - start).magnitude, 0.3f, "Left thumb moved the player.");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(startYaw, Player.Yaw)), 2f, "Right thumb turned the view.");
            Assert.IsFalse(PlayerAgent.FlashlightOn, "A third finger toggled the flashlight while moving and looking.");

            left.position += new Vector2(0f, radius * 2f);
            ExecuteEvents.Execute(touch.Joystick.gameObject, left, ExecuteEvents.dragHandler);
            yield return Frames(2);
            Assert.IsTrue(touch.Joystick.AtEdge);
            Assert.IsTrue(Player.IsRunning, "Pushing the stick to the edge runs.");

            ExecuteEvents.Execute(touch.Joystick.gameObject, left, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(touch.LookPad.gameObject, right, ExecuteEvents.pointerUpHandler);
            yield return Frames(2);
            Assert.AreEqual(Vector2.zero, touch.Joystick.Value);
        }

        [UnityTest]
        public IEnumerator Context_button_label_follows_what_you_aim_at()
        {
            var touch = Session.Hud.Touch;
            var item = Item("candlestick");
            yield return StandAndAim(new Vector3(-6f, 0.05f, 4.1f), item.transform.position);
            Assert.AreEqual("GRAB", touch.Context.Label.text);

            var finger = Finger(4, ScreenPoint(touch.Context));
            ExecuteEvents.Execute(touch.Context.gameObject, finger, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(touch.Context.gameObject, finger, ExecuteEvents.pointerUpHandler);
            yield return Frames(3);
            Assert.AreSame(item, Carrier.Held);
            Assert.AreEqual("DROP", touch.Context.Label.text);
            Assert.AreEqual("THROW", touch.Action.Label.text);
        }
    }
}
