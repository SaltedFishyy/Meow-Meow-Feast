using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Dry air, metal and impact transients, generated once for the demo.</summary>
    internal static class ForkAudio
    {
        internal enum Cue { Throw, Ready, Pierce, Stop }

        internal static AudioClip Get(Cue cue)
        {
            const string folder = "Assets/_MMF/Audio";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_MMF", "Audio");
            string path = folder + "/Fork" + cue + ".wav";
            if (!File.Exists(path))
            {
                Write(path, cue);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new IOException("无法导入叉子音效 " + path);
            return clip;
        }

        private static void Write(string path, Cue cue)
        {
            const int rate = 44100;
            int samples = rate / (cue == Cue.Pierce ? 9 : cue == Cue.Throw ? 6 : 4);
            using var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + 2 * samples);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2);
            writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            var random = new System.Random(217 + (int)cue);
            float low = 0, body = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate, u = (float)i / samples;
                float noise = (float)random.NextDouble() * 2 - 1;
                low += (noise - low) * (cue == Cue.Throw ? .28f - .22f * u : .31f);
                body += (low - body) * .052f;
                float air = (low - body) * 1.8f * Mathf.Sin(Mathf.PI * u) * (1 - u);
                float edge = (noise - low) * Mathf.Exp(-t * 169);
                float steel = (Mathf.Sin(12341 * t) + .46f * Mathf.Sin(21717 * t) + .28f * Mathf.Sin(31277 * t)) * Mathf.Exp(-t * 26);
                float sample = cue switch
                {
                    Cue.Throw => air + edge * .16f,
                    Cue.Ready => .34f * steel + .21f * edge,
                    Cue.Pierce => .54f * edge + (low - body) * Mathf.Exp(-t * 62) + .12f * steel,
                    _ => .68f * edge + 4 * body * Mathf.Exp(-t * 24) + .32f * steel
                };
                writer.Write((short)(short.MaxValue * System.Math.Tanh(sample) * Mathf.Clamp01((1 - u) * 12)));
            }
        }
    }
}
