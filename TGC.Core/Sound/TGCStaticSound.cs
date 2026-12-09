using System;
using SharpDX.XAudio2;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Herramienta para reproducir un sonido WAV estatico
    /// </summary>
    public class TGCStaticSound : IDisposable
    {
        private WaveVoice wave;

        /// <summary>
        ///     Voz de XAudio2 que reproduce el sonido cargado
        /// </summary>
        public SourceVoice Voice => wave?.Voice;

        /// <summary>
        ///     Liberar recursos del sonido
        /// </summary>
        public void Dispose()
        {
            if (wave != null)
            {
                wave.Dispose();
                wave = null;
            }
        }

        /// <summary>
        ///     Carga un archivo WAV de audio, indicando el volumen del mismo
        /// </summary>
        /// <param name="soundPath">Path del archivo WAV</param>
        /// <param name="volume">Volumen del mismo, en centésimas de decibel: 0 es el original y -10000 es silencio</param>
        public void LoadSound(string soundPath, int volume, XAudio2 device)
        {
            try
            {
                Dispose();

                wave = new WaveVoice(device, soundPath);

                if (volume != -1)
                {
                    wave.SetVolume(volume);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al cargar sonido estático WAV: " + soundPath, ex);
            }
        }

        /// <summary>
        ///     Carga un archivo WAV de audio, con el volumen default del mismo
        /// </summary>
        /// <param name="soundPath">Path del archivo WAV</param>
        public void LoadSound(string soundPath, XAudio2 device)
        {
            LoadSound(soundPath, -1, device);
        }

        /// <summary>
        ///     Reproduce el sonido, indicando si se hace con Loop.
        ///     Si ya se esta reproduciendo, no vuelve a empezar.
        /// </summary>
        /// <param name="playLoop">TRUE para reproducir en loop</param>
        public void Play(bool playLoop)
        {
            wave.Play(playLoop);
        }

        /// <summary>
        ///     Reproduce el sonido, sin Loop.
        ///     Si ya se esta reproduciedo, no vuelve a empezar.
        /// </summary>
        public void Play()
        {
            Play(false);
        }

        /// <summary>
        ///     Pausa la ejecucion del sonido.
        ///     Si el sonido no se estaba ejecutando, no hace nada.
        ///     Si se hace Stop() y luego Play(), el sonido continua desde donde habaa dejado la ultima vez.
        /// </summary>
        public void Stop()
        {
            wave.Stop();
        }
    }
}
