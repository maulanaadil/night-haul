using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>The local player's own hands in their colour: around what they carry, or holding the flashlight.</summary>
    public sealed class FirstPersonHands : MonoBehaviour
    {
        const float GripGap = 0.035f;
        const float SettleSpeed = 14f;

        // Shrinking the hands towards the eye looks the same on screen, but keeps them inside the player's own space, so walls can't swallow them.
        const float TorchScale = 0.4f;

        static readonly Vector3 TorchHand = new Vector3(0.25f, -0.25f, 0.52f);
        static readonly Vector3 LeftShoulder = new Vector3(-0.34f, -0.62f, -0.1f);
        static readonly Vector3 RightShoulder = new Vector3(0.4f, -0.62f, -0.1f);

        // Carried things are further from the light than the flashlight hand, and nothing else lights them.
        const float CarryGlow = 4f;

        [SerializeField] Transform leftHand, leftArm, rightHand, rightArm, torchHand, torchArm;
        [SerializeField] GameObject lens;
        [SerializeField] Renderer[] skin;
        [SerializeField] Light glow;

        PlayerAgent agent;
        float stride;
        float fullGlow;

        public void Configure(Transform[] parts, GameObject torchLens, Renderer[] skinParts, Light handLight)
        {
            leftHand = parts[0];
            leftArm = parts[1];
            rightHand = parts[2];
            rightArm = parts[3];
            torchHand = parts[4];
            torchArm = parts[5];
            lens = torchLens;
            skin = skinParts;
            glow = handLight;
        }

        void Awake()
        {
            agent = GetComponentInParent<PlayerAgent>();
            fullGlow = glow.intensity;
            torchHand.localPosition = TorchHand;
        }

        public void SetColor(PlayerColor color)
        {
            foreach (var part in skin)
            {
                part.material.SetColor("_BaseColor", color.ToUnity());
            }
        }

        void LateUpdate()
        {
            bool visible = !agent.IsDead && !agent.IsHidden;
            var held = agent.Carrier.Held;
            Show(leftHand, leftArm, visible && held != null);
            Show(rightHand, rightArm, visible && held != null);
            Show(torchHand, torchArm, visible && held == null);
            if (!visible)
            {
                return;
            }
            float scale = held != null ? 1f : TorchScale;
            transform.localScale = Vector3.one * scale;
            glow.intensity = fullGlow * (held != null ? CarryGlow : scale * scale);
            if (held != null)
            {
                float half = held.Definition.SizeX * 0.5f + GripGap;
                var item = transform.InverseTransformPoint(held.transform.position);
                Reach(leftHand, leftArm, LeftShoulder, item + Vector3.left * half);
                Reach(rightHand, rightArm, RightShoulder, item + Vector3.right * half);
                return;
            }
            lens.SetActive(agent.FlashlightOn);
            var velocity = agent.GetComponent<CharacterController>().velocity.Flat().magnitude;
            stride += velocity * 2.6f * Time.deltaTime;
            var sway = new Vector3(Mathf.Sin(stride) * 0.012f, -Mathf.Abs(Mathf.Cos(stride)) * 0.014f, 0f) * Mathf.Clamp01(velocity / 3f);
            var place = Vector3.Lerp(torchHand.localPosition, TorchHand + sway, SettleSpeed * Time.deltaTime);
            torchHand.localPosition = place;
            Stretch(torchArm, RightShoulder, place + new Vector3(0.035f, -0.01f, -0.045f), 0.72f);
        }

        static void Show(Transform hand, Transform arm, bool on)
        {
            hand.gameObject.SetActive(on);
            arm.gameObject.SetActive(on);
        }

        static void Reach(Transform hand, Transform arm, Vector3 shoulder, Vector3 target)
        {
            var direction = (target - shoulder).normalized;
            var facing = Quaternion.LookRotation(Vector3.Lerp(direction, Vector3.forward, 0.5f));
            var wrist = target - facing * Vector3.forward * 0.07f;
            hand.localPosition = wrist;
            hand.localRotation = facing;
            Stretch(arm, shoulder, wrist);
        }

        static void Stretch(Transform arm, Vector3 shoulder, Vector3 wrist, float thickness = 1f)
        {
            arm.localPosition = wrist;
            arm.localRotation = Quaternion.LookRotation(wrist - shoulder);
            arm.localScale = new Vector3(thickness, thickness, Vector3.Distance(shoulder, wrist));
        }
    }
}
