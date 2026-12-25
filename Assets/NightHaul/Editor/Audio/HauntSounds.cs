using System;
using System.IO;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// The sounds of the empty house and your own heart, made from scratch.
    /// The ghosts' voices are real recordings: see Tools/make_voices.py.
    /// </summary>
    static class HauntSounds
    {
        public static void WriteAll(string folder)
        {
            Directory.CreateDirectory(folder);
            string To(string name) => Path.Combine(folder, name + ".wav");

            Heartbeat().Save(To("Heartbeat"), 0.95);
            Creak().Save(To("Creak"), 0.6);
            EmptyHouse().Save(To("EmptyHouse"), 0.5, true);
        }

        static SoundTrack Heartbeat()
        {
            var track = new SoundTrack(0.55, 9);
            foreach (var (at, loud) in new[] { (0.01, 1.0), (0.2, 0.7) })
            {
                double strength = loud;
                track.Tone(at, 0.2, u => 88 - 40 * u, u => Math.Exp(-7 * u) * Math.Min(1, u * 30) * strength);
                // Phone speakers can't play the thump itself, so they need its overtones.
                track.Tone(at, 0.13, u => 190 - 70 * u, u => Math.Exp(-8 * u) * Math.Min(1, u * 30) * strength * 0.45);
            }
            return track;
        }

        /// <summary>Old floorboards taking weight.</summary>
        static SoundTrack Creak()
        {
            var track = new SoundTrack(2.2, 10);
            track.Sing(0.05, 0.75, u => 34 + 58 * Math.Sin(Math.PI * u), u => Swell(u, 0.3, 0.3), new Vowel(610, 1320, 2300, 3300, 0.7), new Vowel(720, 1500, 2500, 3500, 0.7), 0.05, 0.6, 1);
            track.Sing(0.95, 0.3, u => 70 - 30 * u, u => Swell(u, 0.2, 0.5) * 0.5, new Vowel(680, 1400, 2300, 3300, 0.7), new Vowel(560, 1250, 2300, 3300, 0.7), 0.05, 0.6, 1);
            track.Echo(1.4, 0.3);
            return track;
        }

        /// <summary>Wind in the gaps over a low drone. Repeats without a seam.</summary>
        static SoundTrack EmptyHouse()
        {
            const double length = 24;
            var track = new SoundTrack(length + 3, 11);
            var hollow = new Vowel(230, 520, 1100, 2100, 1.6);
            var whistle = new Vowel(420, 820, 1500, 2600, 0.9);
            for (double at = 0; at < length + 2; at += track.Next(2.2, 3.4))
            {
                double loud = track.Next(0.35, 1);
                bool high = track.Next(0, 1) > 0.55;
                track.Breathe(at, track.Next(4, 6), u => Math.Sin(Math.PI * u) * Math.Sin(Math.PI * u) * loud, hollow, high ? whistle : hollow);
            }
            foreach (double hz in new[] { 55.0, 58.3, 82.6, 110.4 })
            {
                double sway = track.Next(0.05, 0.11), offset = track.Next(0, 6);
                track.Tone(0, length + 3, u => hz, u => (0.6 + 0.4 * Math.Sin(u * (length + 3) * sway * 2 * Math.PI + offset)) * 0.14 * 55 / hz);
            }
            track.Loop(3);
            return track;
        }

        /// <summary>Rises over the first part, holds, and falls over the last part.</summary>
        static double Swell(double u, double rise, double fall)
        {
            double up = Math.Min(1, u / rise);
            double down = Math.Min(1, (1 - u) / fall);
            return up * up * (3 - 2 * up) * down * down * (3 - 2 * down);
        }
    }
}
