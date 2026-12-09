using System;
using SharpDX.Mathematics.Interop;
using SharpDX.X3DAudio;
using SharpDX.XAudio2;
using TGC.Core.Mathematica;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Herramienta para reproducir un sonido WAV en 3D, variando como suena respecto de su posición
    ///     en el espacio.
    ///     Solo se pueden cargar sonidos WAV que sean MONO (1 channel).
    ///     Sonidos stereos (2 channels) no pueden ser utilizados.
    /// </summary>
    public class TGC3DSound : IDisposable
    {
        private TGCDirectSound directSound;
        private DspSettings dspSettings;
        private WaveVoice wave;

        /// <summary>
        ///     Crea un sonido 3D
        ///     Solo se pueden cargar sonidos WAV que sean MONO (1 channel).
        ///     Sonidos stereos (2 channels) no pueden ser utilizados.
        /// </summary>
        /// <param name="soundPath">Path del archivo WAV</param>
        /// <param name="position">Posicion del sonido en el espacio</param>
        public TGC3DSound(string soundPath, TGCVector3 position, XAudio2 device)
        {
            LoadSound(soundPath, device);
            Position = position;
        }

        /// <summary>
        ///     Voz de XAudio2 que reproduce el sonido cargado
        /// </summary>
        public SourceVoice Voice => wave?.Voice;

        /// <summary>
        ///     Emisor de X3DAudio: la parte 3D del sonido cargado
        /// </summary>
        public Emitter Emitter3d { get; private set; }

        /// <summary>
        ///     Posición del sonido dentro del espacio.
        ///     La forma de escuchar el sonido varia según esta ubicación y la posición
        ///     del Listener3D de sonidos.
        /// </summary>
        public TGCVector3 Position
        {
            get => new TGCVector3(Emitter3d.Position.X, Emitter3d.Position.Y, Emitter3d.Position.Z);
            set
            {
                Emitter3d.Position = new RawVector3(value.X, value.Y, value.Z);
                Apply3D();
            }
        }

        /// <summary>
        ///     Mínima distancia a partir de la cual el sonido 3D comienza a atenuarse respecto de la posicion
        ///     del Listener3D
        /// </summary>
        public float MinDistance
        {
            get => Emitter3d.CurveDistanceScaler;
            set
            {
                Emitter3d.CurveDistanceScaler = value;
                Apply3D();
            }
        }

        /// <summary>
        ///     Liberar recursos del sonido
        /// </summary>
        public void Dispose()
        {
            if (wave != null)
            {
                directSound.Sounds3d.Remove(this);
                wave.Dispose();
                wave = null;
            }
        }

        /// <summary>
        ///     Carga un archivo WAV de audio, indicando el volumen del mismo
        ///     Solo se pueden cargar sonidos WAV que sean MONO (1 channel).
        ///     Sonidos stereos (2 channels) no pueden ser utilizados.
        /// </summary>
        /// <param name="soundPath">Path del archivo WAV</param>
        /// <param name="volume">Volumen del mismo, en centésimas de decibel: 0 es el original y -10000 es silencio</param>
        public void LoadSound(string soundPath, int volume, XAudio2 device)
        {
            try
            {
                Dispose();

                directSound = TGCDirectSound.FromDevice(device);
                wave = new WaveVoice(device, soundPath);

                //Igual que DirectSound 3D: sin atenuación hasta MinDistance y después MinDistance / distancia
                var channels = wave.Format.Channels;
                Emitter3d = new Emitter
                {
                    ChannelCount = channels,
                    ChannelAzimuths = new float[channels],
                    CurveDistanceScaler = 50,
                    OrientFront = new RawVector3(0, 0, 1),
                    OrientTop = new RawVector3(0, 1, 0)
                };
                dspSettings = new DspSettings(channels, directSound.OutputChannels);
                directSound.Sounds3d.Add(this);

                if (volume != -1)
                {
                    wave.SetVolume(volume);
                }

                Apply3D();
            }
            catch (Exception ex)
            {
                throw new Exception("Error al cargar sonido estático WAV: " + soundPath, ex);
            }
        }

        /// <summary>
        ///     Carga un archivo WAV de audio, con el volumen default del mismo
        ///     Solo se pueden cargar sonidos WAV que sean MONO (1 channel).
        ///     Sonidos stereos (2 channels) no pueden ser utilizados.
        /// </summary>
        /// <param name="soundPath">Path del archivo WAV</param>
        public void LoadSound(string soundPath, XAudio2 device)
        {
            LoadSound(soundPath, -1, device);
        }

        /// <summary>
        ///     Calcula cuánto suena el sonido en cada parlante, según su posición y la del Listener3D.
        /// </summary>
        internal void Apply3D()
        {
            if (wave == null)
            {
                return;
            }

            directSound.X3DAudio.Calculate(directSound.Listener3d, Emitter3d, CalculateFlags.Matrix, dspSettings);

            //X3DAudio reparte el volumen entre los parlantes: un sonido al frente sale a la mitad en cada uno.
            //DirectSound 3D dejaba el parlante más cercano con el volumen que corresponde por la distancia y bajaba
            //los otros: se escala igual, para que suene tan fuerte como antes.
            var sources = dspSettings.SourceChannelCount;
            var outputs = dspSettings.DestinationChannelCount;
            var levels = dspSettings.MatrixCoefficients;
            for (var source = 0; source < sources; source++)
            {
                float sum = 0, max = 0;
                for (var output = 0; output < outputs; output++)
                {
                    sum += levels[output * sources + source];
                    max = Math.Max(max, levels[output * sources + source]);
                }

                for (var output = 0; output < outputs && max > 0; output++)
                {
                    levels[output * sources + source] *= sum / max;
                }
            }

            wave.Voice.SetOutputMatrix(dspSettings.SourceChannelCount, dspSettings.DestinationChannelCount,
                dspSettings.MatrixCoefficients);
        }

        /// <summary>
        ///     Reproduce el sonido, indicando si se hace con Loop.
        ///     Si ya se está reproduciedo, no vuelve a empezar.
        /// </summary>
        /// <param name="playLoop">TRUE para reproducir en loop</param>
        public void Play(bool playLoop)
        {
            wave.Play(playLoop);
        }

        /// <summary>
        ///     Reproduce el sonido, sin Loop.
        ///     Si ya se está reproduciedo, no vuelve a empezar.
        /// </summary>
        public void Play()
        {
            Play(false);
        }

        /// <summary>
        ///     Pausa la ejecución del sonido.
        ///     Si el sonido no se estaba ejecutando, no hace nada.
        ///     Si se hace Stop() y luego Play(), el sonido continua desde donde había dejado la última vez.
        /// </summary>
        public void Stop()
        {
            wave.Stop();
        }
    }
}
