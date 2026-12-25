using System;
using System.IO;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Every voice of the three kuntilanak and the sounds of the empty house, made from scratch.
    /// Putih giggles and weeps, Merah snarls and tears, Hitam hums and whispers.
    /// </summary>
    static class HauntSounds
    {
        public static void WriteAll(string folder)
        {
            Directory.CreateDirectory(folder);
            string To(string name) => Path.Combine(folder, name + ".wav");

            Laugh(21, 840, 1.0, 0.5, 0.06, 0.45).Save(To("LaughPutih"), 0.85);
            Laugh(34, 610, 0.92, 0.32, 0.5, 0.85, 0.35).Save(To("LaughMerah"), 0.9);
            Laugh(55, 390, 1.45, 1.1, 0.22, 0.2, 0.3).Save(To("LaughHitam"), 0.85);

            Weeping().Save(To("MurmurPutih"), 0.7);
            Snarling().Save(To("MurmurMerah"), 0.75);
            Lullaby().Save(To("MurmurHitam"), 0.7);

            Shriek(8, 760, 1720, 0.45, Vowel.Eh, 0.55, 0).Save(To("ShriekPutih"), 0.8);
            Shriek(13, 520, 1280, 0.85, Vowel.Ah, 0.3, 0.45).Save(To("ShriekMerah"), 0.98);
            Shriek(29, 300, 880, 0.7, Vowel.Ah, 1.3, 0.8).Save(To("ShriekHitam"), 0.95);

            Gasp().Save(To("Gasp"), 0.75);
            Caught().Save(To("Caught"), 0.98);
            Heartbeat().Save(To("Heartbeat"), 0.95);
            Creak().Save(To("Creak"), 0.6);
            EmptyHouse().Save(To("EmptyHouse"), 0.5, true);
        }

        /// <summary>"Hiiii-hi-hi-hi-hi": one long note, then a tumble of giggles that slows and sinks, twice.</summary>
        static VoiceTrack Laugh(int seed, double pitch, double pace, double breath, double rough, double press, double undertone = 0)
        {
            var track = new VoiceTrack(4.3 * pace + 1.6, seed);
            double at = 0.12;
            Giggle(track, ref at, pitch * 1.02, 0.42 * pace, pitch * 1.3, 0.85, breath, rough, press);
            Tumble(track, ref at, 9, pitch * 1.24, pitch * 0.74, pace, 1.0, breath, rough, press);
            track.Breathe(at + 0.06, 0.32 * pace, u => Math.Sin(Math.PI * u) * 0.5, Vowel.Ee, Vowel.Eh);
            at += 0.46 * pace;
            Tumble(track, ref at, 6, pitch * 1.05, pitch * 0.66, pace * 1.12, 0.8, breath, rough, press);
            Giggle(track, ref at, pitch * 0.72, 0.62 * pace, pitch * 0.5, 0.6, breath * 1.3, rough, press);
            if (undertone > 0)
            {
                track.AddUndertone(undertone);
            }
            track.Echo(1.5, 0.1);
            return track;
        }

        static void Tumble(VoiceTrack track, ref double at, int count, double from, double to, double pace, double loud, double breath, double rough, double press)
        {
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)(count - 1);
                double pitch = from * Math.Pow(to / from, t) * ((i & 1) == 0 ? 1.05 : 0.95) * track.Next(0.97, 1.03);
                Giggle(track, ref at, pitch, (0.085 + 0.025 * t) * pace, pitch * 0.86, loud * (1 - 0.45 * t) * track.Next(0.8, 1), breath, rough, press);
                at += (0.045 + 0.05 * t) * pace * track.Next(0.8, 1.25);
            }
        }

        /// <summary>One "hi": a puff of air, then the voice.</summary>
        static void Giggle(VoiceTrack track, ref double at, double from, double length, double to, double loud, double breath, double rough, double press)
        {
            const double puff = 0.05;
            track.Breathe(at, puff * 1.7, u => Math.Sin(Math.PI * Math.Pow(u, 0.7)) * loud * 0.8, Vowel.Eh, Vowel.Ee);
            at += puff;
            double shiver = length > 0.3 ? 0.028 : 0;
            track.Sing(at, length, u => from * Math.Pow(to / from, u) * (1 + shiver * Math.Sin(u * length * 2 * Math.PI * 6.5)),
                u => Swell(u, 0.12, 0.45) * loud, Vowel.Ee, Vowel.Ee, breath, rough, press);
            at += length;
        }

        /// <summary>Crying behind a wall: moans that break into sobs, with caught breaths between them.</summary>
        static VoiceTrack Weeping()
        {
            var track = new VoiceTrack(7.2, 3);
            double at = 0.2;
            foreach (var (top, bottom, sobs) in new[] { (560.0, 415.0, 3), (620.0, 440.0, 4), (500.0, 350.0, 2) })
            {
                double length = track.Next(0.75, 0.95);
                double high = top, low = bottom;
                track.Sing(at, length, u => (high + (low - high) * u * u) * (1 + 0.022 * Math.Sin(u * length * 2 * Math.PI * 5.8)),
                    u => Swell(u, 0.3, 0.4) * 0.8, Vowel.Oo, Vowel.Eh, 0.55, 0.12, 0.25);
                at += length + 0.05;
                for (int i = 0; i < sobs; i++)
                {
                    double note = low * track.Next(0.96, 1.14);
                    track.Breathe(at, 0.09, u => Math.Sin(Math.PI * u) * 0.45, Vowel.Oo, Vowel.Eh);
                    track.Sing(at + 0.05, 0.13, u => note * (1.08 - 0.2 * u), u => Swell(u, 0.15, 0.5) * (0.65 - i * 0.1), Vowel.Eh, Vowel.Oo, 0.7, 0.18, 0.25);
                    at += track.Next(0.21, 0.27);
                }
                track.Breathe(at + 0.05, 0.38, u => u * Math.Sin(Math.PI * u) * 0.55, Vowel.Oo, Vowel.Ee);
                at += 0.62;
            }
            track.Echo(2.1, 0.16);
            return track;
        }

        /// <summary>Breath dragged through a torn throat, with a low growl under it.</summary>
        static VoiceTrack Snarling()
        {
            var track = new VoiceTrack(5.8, 4);
            double at = 0.15;
            for (int i = 0; i < 3; i++)
            {
                double low = track.Next(92, 118);
                track.Breathe(at, 0.55, u => Swell(u, 0.5, 0.2) * 0.55, Vowel.Eh, Vowel.Ah);
                at += 0.6;
                double length = track.Next(0.85, 1.05);
                track.Sing(at, length, u => low * (1.25 - 0.4 * u), u => Swell(u, 0.2, 0.5) * 1.2, Vowel.Ah, Vowel.Oo, 0.5, 0.95, 0.95);
                track.Sing(at + 0.04, length * 0.8, u => low * 3.1 * (1.1 - 0.25 * u), u => Swell(u, 0.3, 0.5) * 0.4, Vowel.Ah, Vowel.Eh, 0.8, 0.9, 0.6);
                at += length + track.Next(0.04, 0.12);
            }
            track.Distort(1.7);
            track.Echo(1.5, 0.13);
            return track;
        }

        /// <summary>A slow tune of her own, hummed to a child that isn't there, with whispers around it.</summary>
        static VoiceTrack Lullaby()
        {
            var track = new VoiceTrack(9.6, 5);
            double[] tune = { 7, 8, 7, 3, 1, 3, 0, 1, -4, 0 };
            double[] beats = { 1, 0.5, 1.2, 1, 0.5, 0.7, 1.6, 0.5, 0.8, 1.9 };
            double at = 0.2, previous = tune[0];
            for (int i = 0; i < tune.Length; i++)
            {
                double length = beats[i] * 0.82, from = Note(previous), to = Note(tune[i]);
                track.Sing(at, length + 0.06, u => (from + (to - from) * Math.Min(1, u * length / 0.13)) * (1 + 0.012 * Math.Sin(u * length * 2 * Math.PI * 5)),
                    u => Swell(u, 0.12, 0.25) * 0.9, Vowel.Mm, i % 3 == 2 ? Vowel.Oo : Vowel.Mm, 0.3, 0.05, 0.15);
                previous = tune[i];
                at += length;
            }
            Vowel[] shapes = { Vowel.Ee, Vowel.Ah, Vowel.Oo, Vowel.Eh };
            for (double when = 0.9; when < 7.6; when += track.Next(0.13, 0.24))
            {
                var from = shapes[(int)track.Next(0, 3.99)];
                var to = shapes[(int)track.Next(0, 3.99)];
                double loud = 0.3 * Math.Max(0, Math.Sin(when * 1.9)) + 0.03;
                track.Breathe(when, track.Next(0.09, 0.19), u => Math.Sin(Math.PI * u) * loud, from, to);
            }
            track.Echo(2.6, 0.18);
            return track;

            double Note(double semitones) => 294 * Math.Pow(2, semitones / 12);
        }

        /// <summary>The scream when she comes for you: leaps up, tears, then falls away.</summary>
        static VoiceTrack Shriek(int seed, double from, double top, double rough, Vowel mouth, double breath, double undertone)
        {
            var track = new VoiceTrack(2.7, seed);
            Func<double, double> leap = u => u < 0.14
                ? from * Math.Pow(top / from, Math.Pow(u / 0.14, 0.6))
                : top * (1 - 0.38 * Math.Pow((u - 0.14) / 0.86, 2.2)) * (1 + 0.03 * Math.Sin(u * 1.5 * 2 * Math.PI * 7.5));
            track.Sing(0.02, 1.5, leap, u => Swell(u, 0.05, 0.4), mouth, Vowel.Eh, breath, rough, 1);
            // A second throat, slightly out of tune, makes the two beat against each other.
            track.Sing(0.05, 1.42, u => leap(u) * 1.062, u => Swell(u, 0.08, 0.45) * 0.6, Vowel.Ee, mouth, breath, rough, 0.9);
            if (undertone > 0)
            {
                track.AddUndertone(undertone);
            }
            track.Distort(1.3 + rough * 1.6);
            track.Echo(1.9, 0.14);
            return track;
        }

        /// <summary>She has noticed something: a sharp breath in.</summary>
        static VoiceTrack Gasp()
        {
            var track = new VoiceTrack(1.3, 6);
            track.Breathe(0.02, 0.5, u => Math.Pow(u, 0.6) * Swell(u, 0.1, 0.12), Vowel.Oo, Vowel.Ee);
            track.Sing(0.1, 0.34, u => 520 + 420 * u, u => Swell(u, 0.4, 0.3) * 0.3, Vowel.Oo, Vowel.Ee, 1.2, 0.3, 0.2);
            track.Echo(1.4, 0.15);
            return track;
        }

        /// <summary>The moment she has you.</summary>
        static VoiceTrack Caught()
        {
            var track = new VoiceTrack(3.4, 7);
            track.Sing(0.55, 1.35, u => 1500 * (1 - 0.45 * u) * (1 + 0.04 * Math.Sin(u * 80)), u => Swell(u, 0.02, 0.5), Vowel.Ah, Vowel.Ee, 0.6, 0.8, 1);
            track.Sing(0.56, 1.3, u => 1010 * (1 - 0.5 * u), u => Swell(u, 0.02, 0.5) * 0.8, Vowel.Eh, Vowel.Ah, 0.6, 1, 1);
            track.Sing(0.58, 1.5, u => 140 * (1 - 0.35 * u), u => Swell(u, 0.02, 0.6), Vowel.Ah, Vowel.Oo, 0.5, 1, 1);
            track.Distort(2.4);
            track.Tone(0.55, 1.2, u => 95 * (1 - 0.6 * u), u => Math.Exp(-4 * u) * 0.9);
            track.Foreshadow(1.1, 0.2);
            track.Echo(2.2, 0.15);
            return track;
        }

        static VoiceTrack Heartbeat()
        {
            var track = new VoiceTrack(0.55, 9);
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
        static VoiceTrack Creak()
        {
            var track = new VoiceTrack(2.2, 10);
            track.Sing(0.05, 0.75, u => 34 + 58 * Math.Sin(Math.PI * u), u => Swell(u, 0.3, 0.3), new Vowel(610, 1320, 2300, 3300, 0.7), new Vowel(720, 1500, 2500, 3500, 0.7), 0.05, 0.6, 1);
            track.Sing(0.95, 0.3, u => 70 - 30 * u, u => Swell(u, 0.2, 0.5) * 0.5, new Vowel(680, 1400, 2300, 3300, 0.7), new Vowel(560, 1250, 2300, 3300, 0.7), 0.05, 0.6, 1);
            track.Echo(1.4, 0.3);
            return track;
        }

        /// <summary>Wind in the gaps over a low drone. Repeats without a seam.</summary>
        static VoiceTrack EmptyHouse()
        {
            const double length = 24;
            var track = new VoiceTrack(length + 3, 11);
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
