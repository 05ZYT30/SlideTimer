using System;
using System.IO;
using System.Media;

namespace SlideTimer {
    internal static class ReminderTone {
        private static readonly SoundPlayer player = new SoundPlayer(new MemoryStream(CreateWave()));
        internal static void Play() { player.Play(); }

        internal static byte[] CreateWave() {
            const int rate = 44100, samples = rate * 140 / 1000, fade = rate / 100;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream)) {
                writer.Write("RIFF".ToCharArray());
                writer.Write(36 + samples * 2);
                writer.Write("WAVEfmt ".ToCharArray());
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write("data".ToCharArray());
                writer.Write(samples * 2);
                for (int i = 0; i < samples; i++) {
                    // Fade both ends to avoid clicks.
                    double gain = Math.Min(fade, Math.Min(i, samples - 1 - i)) / (double)fade;
                    writer.Write((short)(14000 * gain * Math.Sin(2 * Math.PI * 1000 * i / rate)));
                }
                return stream.ToArray();
            }
        }
    }
}
