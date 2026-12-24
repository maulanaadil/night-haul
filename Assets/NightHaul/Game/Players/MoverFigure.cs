using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>The chubby body a player wears: colours it and moves its bones to match its speed.</summary>
    public sealed class MoverFigure : MonoBehaviour
    {
        const float StepsPerMetre = 5.2f;
        const float FullStrideSpeed = 2.2f;
        const float ArmsDown = 26f;
        const float LyingHeight = 0.27f;

        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] Transform belly, head, eyes, leftArm, rightArm, leftForearm, rightForearm, leftLeg, rightLeg;

        Vector3 bellyRest;
        float stride;
        float speed;
        float nextBlink;
        bool lying;

        /// <summary>Metres per second, set by whoever owns the figure.</summary>
        public float Speed { get; set; }

        /// <summary>Keeps moving while the game is paused, for the colour picker.</summary>
        public bool IgnorePause { get; set; }

        public void Configure(SkinnedMeshRenderer renderer, Transform[] bones)
        {
            body = renderer;
            belly = bones[0];
            head = bones[1];
            eyes = bones[2];
            leftArm = bones[3];
            leftForearm = bones[4];
            rightArm = bones[5];
            rightForearm = bones[6];
            leftLeg = bones[7];
            rightLeg = bones[8];
        }

        void Awake()
        {
            bellyRest = belly.localPosition;
            Pose(0f, 0f);
        }

        /// <summary>The first two materials are the skin and its darker brow shade.</summary>
        public void SetColor(PlayerColor color)
        {
            var skin = color.ToUnity();
            var materials = body.materials;
            materials[0].SetColor("_BaseColor", skin);
            materials[1].SetColor("_BaseColor", Color.Lerp(skin, Color.black, 0.55f));
        }

        /// <summary>Drops the figure on its back with its eyes shut.</summary>
        public void LieDown()
        {
            lying = true;
            Pose(0f, 0f);
            transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            transform.localPosition = Vector3.up * LyingHeight;
            leftArm.localRotation = Quaternion.Euler(0f, 0f, -20f);
            rightArm.localRotation = Quaternion.Euler(0f, 0f, 20f);
            eyes.localScale = new Vector3(1f, 0.12f, 1f);
        }

        void Update()
        {
            if (lying)
            {
                return;
            }
            float delta = IgnorePause ? Time.unscaledDeltaTime : Time.deltaTime;
            float now = IgnorePause ? Time.unscaledTime : Time.time;
            speed = Mathf.Lerp(speed, Speed, 1f - Mathf.Exp(-10f * delta));
            stride += speed * StepsPerMetre * delta;
            Pose(Mathf.Clamp01(speed / FullStrideSpeed), now);

            if (now > nextBlink + 0.12f)
            {
                nextBlink = now + Random.Range(1.5f, 4.5f);
            }
            eyes.localScale = new Vector3(1f, now > nextBlink ? 0.1f : 1f, 1f);
        }

        void Pose(float walk, float now)
        {
            float swing = Mathf.Sin(stride) * walk;
            float breath = Mathf.Sin(now * 1.9f) * (1f - walk);
            belly.localPosition = bellyRest + Vector3.up * (Mathf.Abs(Mathf.Cos(stride)) * 0.035f * walk + breath * 0.004f);
            belly.localRotation = Quaternion.Euler(5f * walk, swing * 6f, swing * -7f);
            head.localRotation = Quaternion.Euler(-4f * walk + breath * 1.2f, swing * -5f, swing * 5f);
            leftLeg.localRotation = Quaternion.Euler(swing * 38f, 0f, swing * 5f);
            rightLeg.localRotation = Quaternion.Euler(-swing * 38f, 0f, swing * 5f);
            leftArm.localRotation = Quaternion.Euler(-swing * 34f, 0f, ArmsDown + breath * 2f);
            rightArm.localRotation = Quaternion.Euler(swing * 34f, 0f, -ArmsDown - breath * 2f);
            leftForearm.localRotation = Quaternion.Euler(-14f - 22f * walk, 0f, 0f);
            rightForearm.localRotation = Quaternion.Euler(-14f - 22f * walk, 0f, 0f);
        }
    }

    public static class PlayerColorConversions
    {
        public static Color ToUnity(this PlayerColor color) => new Color32(color.R, color.G, color.B, 255);
    }
}
