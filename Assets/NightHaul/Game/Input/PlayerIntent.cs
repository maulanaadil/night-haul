using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>One frame of player input, the same whether it came from touch, keyboard or a test.</summary>
    public struct PlayerIntent
    {
        public Vector2 Move;
        public Vector2 LookDegrees;
        public bool Run;
        public bool Crouch;
        public bool Context;
        public bool Action;
        public bool Flashlight;
        public bool Leave;
        public bool NextSpectate;

        public void Merge(in PlayerIntent other)
        {
            Move += other.Move;
            LookDegrees += other.LookDegrees;
            Run |= other.Run;
            Crouch |= other.Crouch;
            Context |= other.Context;
            Action |= other.Action;
            Flashlight |= other.Flashlight;
            Leave |= other.Leave;
            NextSpectate |= other.NextSpectate;
        }
    }

    public interface IIntentSource
    {
        void Collect(ref PlayerIntent intent);
    }

    /// <summary>Merges every active input source once per frame.</summary>
    public static class InputHub
    {
        static readonly List<IIntentSource> Sources = new List<IIntentSource>();
        static int cachedFrame = -1;
        static PlayerIntent cached;

        public const string SensitivityKey = "nighthaul.lookSensitivity";

        public static float LookSensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
            set => PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.2f, 3f));
        }

        public static void Register(IIntentSource source)
        {
            if (!Sources.Contains(source))
            {
                Sources.Add(source);
            }
        }

        public static void Unregister(IIntentSource source) => Sources.Remove(source);

        public static PlayerIntent Read()
        {
            if (cachedFrame == Time.frameCount)
            {
                return cached;
            }
            var intent = new PlayerIntent();
            for (int i = 0; i < Sources.Count; i++)
            {
                Sources[i].Collect(ref intent);
            }
            intent.Move = Vector2.ClampMagnitude(intent.Move, 1f);
            cached = intent;
            cachedFrame = Time.frameCount;
            return cached;
        }
    }
}
