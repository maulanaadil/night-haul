using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightHaul.Game
{
    /// <summary>Recorded sounds the session plays. Filled in by the scene baker.</summary>
    [Serializable]
    public sealed class HauntAudio
    {
        public AudioClip EmptyHouse;
        public AudioClip Heartbeat;
        public AudioClip Caught;
        public AudioClip MenuLaugh;
        public AudioClip DoorSlam;
        public AudioClip DoorCreak;
        public AudioClip[] StepsWood;
        public AudioClip[] StepsRunning;
        public AudioClip[] StepsStairs;
        public AudioClip[] StepsHard;
        public AudioClip[] StepsGarden;
        public AudioClip[] Creaks;
        public AudioClip[] Knocks;
        public AudioClip[] Falls;
        public AudioClip[] Whispers;
        public AudioClip[] Rats;
        public AudioClip[] Rocking;

        public AudioClip[] StepsOn(Surface surface, bool running)
        {
            switch (surface)
            {
                case Surface.Hard: return StepsHard;
                case Surface.Garden: return StepsGarden;
                case Surface.Stairs when !running: return StepsStairs;
                default: return running ? StepsRunning : StepsWood;
            }
        }
    }

    /// <summary>The empty house itself: wind and a drone all the time, and now and then a floorboard near you.</summary>
    public sealed class HouseSounds : MonoBehaviour
    {
        AudioClip[] creaks;
        Transform listener;
        float nextCreak;

        public static void Create(GameObject owner, HauntAudio audio, Transform listener)
        {
            var house = owner.AddComponent<HouseSounds>();
            house.creaks = audio.Creaks;
            house.listener = listener;
            house.nextCreak = Time.time + Random.Range(8f, 16f);
            var wind = owner.AddComponent<AudioSource>();
            wind.clip = audio.EmptyHouse;
            wind.loop = true;
            wind.volume = 0.6f;
            wind.Play();
        }

        void Update()
        {
            if (Time.time < nextCreak)
            {
                return;
            }
            nextCreak = Time.time + Random.Range(16f, 38f);
            var direction = Random.insideUnitCircle.normalized * Random.Range(4f, 9f);
            SoundBank.PlayAt(creaks[Random.Range(0, creaks.Length)], listener.position + new Vector3(direction.x, 0.4f, direction.y), Random.Range(0.4f, 0.8f), Random.Range(0.85f, 1.1f));
        }
    }
}
