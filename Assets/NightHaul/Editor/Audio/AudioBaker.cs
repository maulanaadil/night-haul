using System.IO;
using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Records <see cref="HauntSounds"/> to files, and sets how phones load them and the ghosts' recorded voices.</summary>
    static class AudioBaker
    {
        const string Folder = "Assets/NightHaul/Art/Generated/Audio";
        const string VoiceFolder = "Assets/NightHaul/Art/ThirdParty/FSD50K";

        public static void Bake(HousePalette p)
        {
            HauntSounds.WriteAll(Folder);
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.wav").Concat(Directory.GetFiles(VoiceFolder, "*.wav")))
            {
                Import(path.Replace('\\', '/'));
            }
            p.GhostGasp = LoadVoice("Gasp");
            p.Audio = new HauntAudio
            {
                EmptyHouse = Load("EmptyHouse"),
                Heartbeat = Load("Heartbeat"),
                Caught = LoadVoice("Caught"),
                Creak = Load("Creak"),
                MenuLaugh = LoadVoice("LaughPutih"),
            };
        }

        public static AudioClip LoadVoice(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{VoiceFolder}/{name}.wav");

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
