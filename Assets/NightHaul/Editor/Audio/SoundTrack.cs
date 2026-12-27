using System;
using System.IO;

namespace NightHaul.EditorTools
{
    /// <summary>The resonances of a mouth held in one shape: centre frequencies in Hz, and how wide they are.</summary>
    readonly struct Vowel
    {
        public readonly double F1, F2, F3, F4, Width;

        public Vowel(double f1, double f2, double f3, double f4, double width = 1.0)
        {
            F1 = f1;
            F2 = f2;
            F3 = f3;
            F4 = f4;
            Width = width;
        }

        public static Vowel Between(Vowel a, Vowel b, double t) =>
            new Vowel(Mix(a.F1, b.F1, t), Mix(a.F2, b.F2, t), Mix(a.F3, b.F3, t), Mix(a.F4, b.F4, t), Mix(a.Width, b.Width, t));

        static double Mix(double a, double b, double t) => a + (b - a) * t;
    }

    /// <summary>
    /// A mono recording that sounds are drawn into. Creaks and wind are a buzz or plain air shaped by four resonances,
    /// the way a mouth or a hollow wall shapes them.
    /// </summary>
    sealed class SoundTrack
    {
        public const int Rate = 32000;

        readonly Random random;
        double[] samples;

        public SoundTrack(double seconds, int seed)
        {
            samples = new double[(int)(seconds * Rate)];
            random = new Random(seed);
        }

        public double Next(double from, double to) => from + (to - from) * random.NextDouble();

        /// <summary>Sings one note. The curves run from 0 to 1 over its length; pitch is in Hz.</summary>
        /// <param name="breath">Air mixed into the tone.</param>
        /// <param name="rough">How much the vocal folds stutter: 0 is clean, 1 is a tearing scream.</param>
        /// <param name="press">0 is soft and flute-like, 1 is hard and bright.</param>
        public void Sing(double at, double length, Func<double, double> pitch, Func<double, double> loud, Vowel from, Vowel to,
            double breath, double rough, double press)
        {
            int start = (int)(at * Rate);
            int count = (int)(length * Rate);
            var mouth = new Mouth();
            double phase = 0, wobble = 0, stutter = 1, stutterGoal = 1, tilt = 2.1 - press * 1.1;
            double lastCycle = 0;
            for (int i = 0; i < count; i++)
            {
                double u = i / (double)count;
                wobble += (random.NextDouble() * 2 - 1 - wobble) * 0.004;
                double hz = pitch(u) * (1 + wobble * (0.25 + rough * 0.9));
                phase += hz / Rate;
                if (Math.Floor(phase) > lastCycle)
                {
                    lastCycle = Math.Floor(phase);
                    // Each beat of the folds differs a little; in a scream every other one nearly fails.
                    stutterGoal = 1 - rough * (((int)lastCycle & 1) * 0.55 + random.NextDouble() * 0.45);
                }
                stutter += (stutterGoal - stutter) * 0.12;

                double buzz = 0;
                int overtones = Math.Min(28, (int)(Rate * 0.44 / hz));
                for (int k = 1; k <= overtones; k++)
                {
                    buzz += Math.Sin(2 * Math.PI * phase * k) * Math.Pow(k, -tilt);
                }
                double air = (random.NextDouble() * 2 - 1) * breath * (0.65 + 0.35 * Math.Sin(2 * Math.PI * phase));
                double shaped = mouth.Shape(buzz * stutter + air, Vowel.Between(from, to, u), hz);
                Add(start + i, shaped * loud(u));
            }
        }

        /// <summary>Air alone through a mouth shape: an "h", a gasp or a whisper.</summary>
        public void Breathe(double at, double length, Func<double, double> loud, Vowel from, Vowel to)
        {
            int start = (int)(at * Rate);
            int count = (int)(length * Rate);
            var mouth = new Mouth();
            for (int i = 0; i < count; i++)
            {
                double u = i / (double)count;
                Add(start + i, mouth.Shape(random.NextDouble() * 2 - 1, Vowel.Between(from, to, u), 0) * loud(u) * 0.9);
            }
        }

        /// <summary>A plain sine that glides, for thumps and drones.</summary>
        public void Tone(double at, double length, Func<double, double> pitch, Func<double, double> loud)
        {
            int start = (int)(at * Rate);
            int count = (int)(length * Rate);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                double u = i / (double)count;
                phase += pitch(u) / Rate;
                Add(start + i, Math.Sin(2 * Math.PI * phase) * loud(u));
            }
        }

        /// <summary>The sound of an empty house: a cloud of echoes that lose their highs.</summary>
        public void Echo(double seconds, double wet)
        {
            int[] delays = { 1163, 1373, 1607, 1801, 2087, 2311, 2657, 2999 };
            var lines = new double[delays.Length][];
            var gains = new double[delays.Length];
            var dull = new double[delays.Length];
            for (int d = 0; d < delays.Length; d++)
            {
                lines[d] = new double[delays[d]];
                gains[d] = Math.Pow(10, -3.0 * delays[d] / (seconds * Rate));
            }
            for (int i = 0; i < samples.Length; i++)
            {
                double sum = 0, tail = 0;
                for (int d = 0; d < delays.Length; d++)
                {
                    double value = lines[d][i % delays[d]];
                    dull[d] += (value - dull[d]) * 0.5;
                    sum += dull[d];
                    tail += (d & 1) == 0 ? dull[d] : -dull[d];
                }
                for (int d = 0; d < delays.Length; d++)
                {
                    lines[d][i % delays[d]] = samples[i] + (dull[d] - sum * 2.0 / delays.Length) * gains[d];
                }
                samples[i] += tail * wet;
            }
        }

        /// <summary>Folds the last seconds over the start, so the sound can repeat without a seam.</summary>
        public void Loop(double overlap)
        {
            int fold = (int)(overlap * Rate);
            var looped = new double[samples.Length - fold];
            Array.Copy(samples, looped, looped.Length);
            for (int i = 0; i < fold; i++)
            {
                double t = i / (double)fold;
                looped[i] = looped[i] * Math.Sqrt(t) + samples[looped.Length + i] * Math.Sqrt(1 - t);
            }
            samples = looped;
        }

        public void Level(double peak)
        {
            double top = 1e-9;
            foreach (double s in samples)
            {
                top = Math.Max(top, Math.Abs(s));
            }
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= peak / top;
            }
        }

        /// <summary>Writes a 16-bit WAV file.</summary>
        public void Save(string path, double peak, bool loop = false)
        {
            Level(peak);
            int fade = loop ? 0 : (int)(0.02 * Rate);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + samples.Length * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(samples.Length * 2);
                for (int i = 0; i < samples.Length; i++)
                {
                    double end = fade > 0 ? Math.Min(1, (samples.Length - i) / (double)fade) : 1;
                    writer.Write((short)(Math.Max(-1, Math.Min(1, samples[i] * end)) * 32767));
                }
            }
        }

        void Add(int index, double value)
        {
            if (index >= 0 && index < samples.Length)
            {
                samples[index] += value;
            }
        }

        /// <summary>Four resonances in a row.</summary>
        sealed class Mouth
        {
            readonly double[] y1 = new double[4];
            readonly double[] y2 = new double[4];
            double last;

            public double Shape(double x, Vowel v, double pitch)
            {
                // A high voice opens the jaw so that the first resonance never falls below the note.
                x = Resonate(0, x, Math.Max(v.F1, pitch * 1.05), 90 * v.Width);
                x = Resonate(1, x, v.F2, 130 * v.Width);
                x = Resonate(2, x, v.F3, 190 * v.Width);
                x = Resonate(3, x, v.F4, 280 * v.Width);
                // Sound leaves the lips brighter than it was inside the mouth.
                double open = x - last * 0.94;
                last = x;
                return open * 4;
            }

            double Resonate(int n, double x, double hz, double width)
            {
                double c = -Math.Exp(-2 * Math.PI * width / Rate);
                double b = 2 * Math.Exp(-Math.PI * width / Rate) * Math.Cos(2 * Math.PI * hz / Rate);
                double y = (1 - b - c) * x + b * y1[n] + c * y2[n];
                y2[n] = y1[n];
                y1[n] = y;
                return y;
            }
        }
    }
}
