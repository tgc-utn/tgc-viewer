using System;
using SharpDX;
using SharpDX.Multimedia;
using SharpDX.XAudio2;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Voz de XAudio2 con el contenido de un archivo WAV, que se reproduce como lo hacía un buffer de DirectSound:
    ///     Play no vuelve a empezar si ya está sonando, Stop pausa y el siguiente Play sigue desde ahí, y si el sonido ya
    ///     terminó, Play lo empieza de nuevo.
    /// </summary>
    internal sealed class WaveVoice : IDisposable
    {
        private readonly DataStream data;
        private bool looping;

        /// <summary>
        ///     Carga un archivo WAV en una voz nueva.
        /// </summary>
        /// <param name="device">Motor de XAudio2.</param>
        /// <param name="path">Ruta del archivo WAV.</param>
        public WaveVoice(XAudio2 device, string path)
        {
            var bytes = WaveLoader.Load(path, out var format);
            Format = format;
            data = DataStream.Create(bytes, true, false);
            Voice = new SourceVoice(device, format);
        }

        /// <summary>
        ///     Formato del sonido cargado.
        /// </summary>
        public WaveFormat Format { get; }

        /// <summary>
        ///     Voz de XAudio2 que reproduce el sonido.
        /// </summary>
        public SourceVoice Voice { get; private set; }

        /// <summary>
        ///     Cambia el volumen, en centésimas de decibel como en DirectSound: 0 es el volumen original y -10000 es
        ///     silencio.
        /// </summary>
        public void SetVolume(int volume)
        {
            Voice.SetVolume((float)Math.Pow(10, volume / 2000.0));
        }

        /// <summary>
        ///     Reproduce el sonido, o sigue desde donde se pausó.
        /// </summary>
        /// <param name="loop">TRUE para reproducir en loop.</param>
        public void Play(bool loop)
        {
            if (Voice.State.BuffersQueued == 0)
            {
                Submit(loop);
            }
            else if (looping && !loop)
            {
                //Termina la vuelta actual y se detiene
                Voice.ExitLoop();
                looping = false;
            }
            else if (!looping && loop)
            {
                //Cuando termine lo que está sonando, sigue en loop
                Submit(true);
            }

            Voice.Start();
        }

        /// <summary>
        ///     Pausa el sonido.
        /// </summary>
        public void Stop()
        {
            Voice.Stop();
        }

        private void Submit(bool loop)
        {
            Voice.SubmitSourceBuffer(new AudioBuffer
            {
                Stream = data,
                AudioBytes = (int)data.Length,
                LoopCount = loop ? AudioBuffer.LoopInfinite : 0
            }, null);
            looping = loop;
        }

        /// <summary>
        ///     Libera la voz y los datos del sonido.
        /// </summary>
        public void Dispose()
        {
            if (Voice != null)
            {
                Voice.DestroyVoice();
                Voice.Dispose();
                Voice = null;
            }

            data.Dispose();
        }
    }
}
