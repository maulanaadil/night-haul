using System.IO;
using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Records <see cref="HauntSounds"/> to files, and sets how phones load them and the real recordings.</summary>
    static class AudioBaker
    {
        const string Folder = "Assets/NightHaul/Art/Generated/Audio";
        const string RecordingFolder = "Assets/NightHaul/Art/ThirdParty/FSD50K";

        public static void Bake(HousePalette p)
        {
            HauntSounds.WriteAll(Folder);
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.wav").Concat(Directory.GetFiles(RecordingFolder, "*.wav")))
            {
                Import(path.Replace('\\', '/'));
            }
            p.GhostGasp = LoadRecording("Gasp");
            p.Audio = new HauntAudio
            {
                EmptyHouse = Load("EmptyHouse"),
                Heartbeat = Load("Heartbeat"),
                Caught = LoadRecording("Caught"),
                MenuLaugh = LoadRecording("LaughPutih"),
                DoorSlam = LoadRecording("DoorSlam"),
                DoorCreak = LoadRecording("DoorCreak"),
                StepsWood = LoadTakes("StepWood"),
                StepsRunning = LoadTakes("StepRun"),
                StepsStairs = LoadTakes("StepStairs"),
                StepsHard = LoadTakes("StepHard"),
                StepsGarden = LoadTakes("StepGarden"),
                Creaks = LoadTakes("Creak"),
                Knocks = LoadTakes("Knock"),
                Falls = LoadTakes("Fall"),
                Whispers = LoadTakes("Whisper"),
                Rats = LoadTakes("Rat"),
                Rocking = LoadTakes("Rocking"),
            };
        }

        /// <summary>Every take of one kind of sound: name-1, name-2 and so on.</summary>
        static AudioClip[] LoadTakes(string name) =>
            Directory.GetFiles(RecordingFolder, name + "-*.wav").OrderBy(path => path, System.StringComparer.Ordinal)
                .Select(path => LoadRecording(Path.GetFileNameWithoutExtension(path))).ToArray();

        public static AudioClip LoadRecording(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{RecordingFolder}/{name}.wav");

        static AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        static void Import(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            // Voices are unpacked up front, because a hitch at the moment of a scream would spoil it. The long wind loop stays packed.
            bool isLong = path.EndsWith("EmptyHouse.wav");
            // Everything is mono already. Forcing it would also make Unity change how loud each file is.
            importer.forceToMono = false;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.6f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                preloadAudioData = true,
            };
            importer.SaveAndReimport();
        }
    }
}
