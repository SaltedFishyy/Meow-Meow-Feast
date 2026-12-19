using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Builds short dry wood impacts from filtered noise. Existing clips are never replaced.</summary>
    internal static class BoardImpactAudio
    {
        internal static AudioClip Get(bool push)
        {
            const string folder = "Assets/_MMF/Audio";
            string path = folder + (push ? "/BoardPush.wav" : "/BoardSlam.wav");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_MMF", "Audio");
            if (!File.Exists(path))
            {
                Write(path, push);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new IOException("无法导入砧板撞击音效 " + path);
            return clip;
        }

        private static void Write(string path, bool push)
        {
            const int rate = 44100;
            int samples = push ? rate / 7 : rate / 4;
            using var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + 2 * samples);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);

            var random = new System.Random(push ? 19 : 37);
            float low = 0, body = 0;
            for (int i = 0; i < samples; ++i)
            {
                float time = (float)i / rate;
                float noise = (float)random.NextDouble() * 2 - 1;
                low += (noise - low) * (push ? .22f : .11f);
                body += (low - body) * (push ? .085f : .04f);
                float edge = (noise - low) * .48f * Mathf.Exp(-time * 180);
                float thump = body * 4.5f * Mathf.Exp(-time * (push ? 45 : 24));
                float crack = (low - body) * .7f * Mathf.Exp(-time * 70);
                writer.Write((short)(short.MaxValue * System.Math.Tanh(edge + thump + crack)));
            }
        }
    }
}
