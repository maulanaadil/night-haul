using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Buttons sink a little under the finger and knock like old wood. Works while the game is paused.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        const float Sunk = 0.96f;

        static AudioSource knock;

        Button button;
        float goal = 1f;

        void Awake() => button = GetComponent<Button>();

        void OnDisable()
        {
            goal = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!button.interactable)
            {
                return;
            }
            goal = Sunk;
            Knock();
        }

        public void OnPointerUp(PointerEventData e) => goal = 1f;

        void Update()
        {
            float scale = Mathf.Lerp(transform.localScale.x, goal, 1f - Mathf.Exp(-28f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        static void Knock()
        {
            if (knock == null)
            {
                knock = new GameObject("Button Knock").AddComponent<AudioSource>();
                knock.ignoreListenerPause = true;
            }
            knock.PlayOneShot(SoundBank.Click, 0.7f);
        }
    }
}
