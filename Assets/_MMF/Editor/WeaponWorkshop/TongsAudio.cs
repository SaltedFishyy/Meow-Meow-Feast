using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Short filtered-noise effects for opening, clamping and retracting the jaws.</summary>
    internal static class TongsAudio
    {
        internal enum Cue { Open, Extend, Ready, Miss, Reel, Hit, Body, Lock, Crush }

        internal static AudioClip Get(Cue cue)
        {
            string path = "Assets/_MMF/Audio/Tongs" + cue + ".wav";
            if (!File.Exists(path))
            {
                Write(path, cue);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            return clip != null ? clip : throw new IOException("未能导入夹子音效 " + path);
        }

        private static void Write(string path, Cue cue)
        {
            const int rate = 44100;
            bool heavy = cue == Cue.Crush || cue == Cue.Reel;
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
                    Cue.Open => .30f * air + .42f * edge,
                    Cue.Extend => .68f * air + .25f * edge,
                    Cue.Ready => (.29f * tick + .32f * edge) * Mathf.Exp(-t * 30),
                    Cue.Miss => .55f * edge + .11f * tick * Mathf.Exp(-t * 70),
                    Cue.Reel => (.36f + .1f * Mathf.Sin(160 * t / (1 + 3 * t))) * air,
                    Cue.Lock => .8f * body + .62f * edge + .2f * tick * Mathf.Exp(-t * 50),
                    Cue.Body => .63f * body + .2f * air,
                    Cue.Crush => 1.25f * body + .95f * edge + .52f * air + .12f * tick * Mathf.Exp(-t * 45),
                    _ => body + .53f * edge + .24f * air
                };
                writer.Write((short)(short.MaxValue * System.Math.Tanh(sound) * Mathf.Clamp01((1 - u) * 14)));
            }
        }
    }
}
