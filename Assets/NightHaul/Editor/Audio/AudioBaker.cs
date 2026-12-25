using System.IO;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Records <see cref="HauntSounds"/> to files and sets how phones load them.</summary>
    static class AudioBaker
    {
        const string Folder = "Assets/NightHaul/Art/Generated/Audio";

        public static void Bake(HousePalette p)
        {
            HauntSounds.WriteAll(Folder);
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.wav"))
            {
                Import(path.Replace('\\', '/'));
            }
            p.GhostGasp = Load("Gasp");
            p.Audio = new HauntAudio
            {
                EmptyHouse = Load("EmptyHouse"),
                Heartbeat = Load("Heartbeat"),
                Caught = Load("Caught"),
                Creak = Load("Creak"),
                MenuLaugh = Load("LaughPutih"),
            };
        }

        public static AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        static void Import(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            // Voices are unpacked up front, because a hitch at the moment of a scream would spoil it. The long wind loop stays packed.
            bool isLong = path.EndsWith("EmptyHouse.wav");
            importer.forceToMono = true;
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
