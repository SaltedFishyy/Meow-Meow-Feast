using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Short filtered-noise effects for a blade moving through air and contacting soft food.</summary>
    internal static class KnifeAudio
    {
        internal enum Cue { Swish, Cut, Slice, Chop, Ready, Sweep, Finish }

        internal static AudioClip Get(Cue cue)
        {
            string path = "Assets/_MMF/Audio/Knife" + cue + ".wav";
            if (!File.Exists(path))
            {
                Write(path, cue);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            return clip != null ? clip : throw new IOException("未能导入菜刀音效 " + path);
        }

        private static void Write(string path, Cue cue)
        {
            const int rate = 44100;
            bool heavy = cue == Cue.Finish || cue == Cue.Sweep;
            int count = rate * (heavy ? 24 : cue == Cue.Ready ? 16 : 10) / 100;
            using var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + 2 * count);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(count * 2);
            var random = new System.Random(1653 + (int)cue);
            float high = 0, mid = 0, low = 0;
            for (int i = 0; i < count; ++i)
            {
                float t = i / (float)rate, u = i / (float)count;
                float white = (float)random.NextDouble() * 2 - 1;
                high += (white - high) * (.65f - .46f * u);
                mid += (high - mid) * (.12f - .09f * u);
                low += (mid - low) * .034f;
                float air = (high - mid) * Mathf.Sin(Mathf.PI * u);
                float edge = (white - high) * Mathf.Exp(-t * 120);
                float tick = Mathf.Sin(t * 23123) + .57f * Mathf.Sin(t * 32973);
                float body = (4 * low + .45f * Mathf.Sin(1450 * t / (1 + 17 * t))) * Mathf.Exp(-t * (heavy ? 25 : 52));
                float sound = cue switch
                {
                    Cue.Swish => air * .83f,
                    Cue.Ready => (.27f * tick + .35f * edge) * Mathf.Exp(-t * 27),
                    Cue.Finish => body + .6f * air + .7f * edge + .19f * tick * Mathf.Exp(-t * 32),
                    Cue.Sweep => .85f * body + .65f * air + .75f * edge,
                    _ => (.3f + .14f * (int)cue) * body + .85f * edge + .35f * air
                };
                writer.Write((short)(short.MaxValue * System.Math.Tanh(sound) * Mathf.Clamp01((1 - u) * 14)));
            }
        }
    }
}
