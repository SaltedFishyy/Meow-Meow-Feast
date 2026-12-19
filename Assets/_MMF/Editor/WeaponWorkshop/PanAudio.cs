using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>One-shot air swishes, a rim tick and inharmonic skillet impacts.</summary>
    internal static class PanAudio
    {
        internal enum Cue { Swish, Ready, Clang, Slam }

        internal static AudioClip Get(Cue cue)
        {
            const string folder = "Assets/_MMF/Audio";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_MMF", "Audio");
            string path = folder + "/Pan" + cue + ".wav";
            if (!File.Exists(path))
            {
                Write(path, cue);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new IOException("未能导入平底锅音效 " + path);
            return clip;
        }

        private static void Write(string path, Cue cue)
        {
            const int rate = 44100;
            bool heavy = cue == Cue.Slam;
            int samples = rate * (heavy ? 46 : cue == Cue.Clang ? 28 : 14) / 100;
            using var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + 2 * samples);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2);
            writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            var random = new System.Random(633 + (int)cue);
            float filtered = 0, low = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate, u = (float)i / samples;
                float noise = (float)random.NextDouble() * 2 - 1;
                filtered += (noise - filtered) * (.32f - u * .26f);
                low += (filtered - low) * .055f;
                float air = (filtered - low) * Mathf.Sin(Mathf.PI * u) * 1.25f;
                float attack = noise * Mathf.Exp(-t * 150);
                float rim = Mathf.Sin(16236 * t) + .65f * Mathf.Sin(23371 * t);
                float body = (Mathf.Sin(3765 * t) + .7f * Mathf.Sin(6457 * t) + .52f * Mathf.Sin(11246 * t))
                    * Mathf.Exp(-t * (heavy ? 10 : 17));
                float sample = cue switch
                {
                    Cue.Swish => air,
                    Cue.Ready => .38f * rim * Mathf.Exp(-t * 38) + .23f * attack,
                    _ => .72f * attack + .22f * rim * Mathf.Exp(-t * 29) + .38f * body +
                        (heavy ? (4 * low + .6f * Mathf.Sin(1143 * t)) * Mathf.Exp(-t * 22) : 0)
                };
                writer.Write((short)(short.MaxValue * System.Math.Tanh(sample) * Mathf.Clamp01((1 - u) * 12)));
            }
        }
    }
}
