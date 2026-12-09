using System;
using System.Collections.Generic;
using System.Windows.Forms;
using SharpDX.Mathematics.Interop;
using SharpDX.Multimedia;
using SharpDX.X3DAudio;
using SharpDX.XAudio2;
using TGC.Core.SceneLoader;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Herramienta para manipular el motor de sonido.
    ///     Usa XAudio2 y X3DAudio; conserva el nombre de cuando usaba DirectSound.
    /// </summary>
    public class TGCDirectSound : IDisposable
    {
        private static readonly Dictionary<XAudio2, TGCDirectSound> instances = new Dictionary<XAudio2, TGCDirectSound>();

        /// <summary>
        ///     Motor de XAudio2 (antes, el Device de DirectSound)
        /// </summary>
        public XAudio2 DsDevice { get; set; }

        /// <summary>
        ///     Voz de XAudio2 que mezcla todos los sonidos y los manda a los parlantes
        /// </summary>
        public MasteringVoice MasteringVoice { get; private set; }

        /// <summary>
        ///     Representa el objeto central del universo 3D que escucha todos los demás sonidos.
        ///     En base a su posición varía la captación de todos los demas sonidos 3D.
        /// </summary>
        public Listener Listener3d { get; set; }

        /// <summary>
        ///     Objeto al cual el Listener3D va a seguir para variar su posición en cada cuadro.
        ///     Solo puede haber un objeto que está siendo seguido por el Listener3D a la vez.
        ///     En caso de haber configurado un objeto a seguir, el Listener3D actualiza su posición en forma
        ///     automática en cada cuadro.
        /// </summary>
        public ITransformObject ListenerTracking { get; set; }

        /// <summary>
        ///     Calcula cómo suena cada sonido 3D según su posición y la del Listener3D
        /// </summary>
        internal X3DAudio X3DAudio { get; private set; }

        /// <summary>
        ///     Cantidad de canales de salida (2 con parlantes estéreo)
        /// </summary>
        internal int OutputChannels { get; private set; }

        /// <summary>
        ///     Sonidos 3D cargados, que se recalculan cuando se mueve el Listener3D
        /// </summary>
        internal List<TGC3DSound> Sounds3d { get; } = new List<TGC3DSound>();

        /// <summary>
        ///     Actualiza la posición del Listener3D en base al ListenerTracking
        /// </summary>
        public void UpdateListener3d()
        {
            if (ListenerTracking != null)
            {
                var position = ListenerTracking.Position;
                Listener3d.Position = new RawVector3(position.X, position.Y, position.Z);
            }

            foreach (var sound in Sounds3d)
            {
                sound.Apply3D();
            }
        }

        /// <summary>
        ///     Crea el motor de sonido. XAudio2 no necesita la ventana: el parámetro queda por compatibilidad.
        /// </summary>
        public void InitializeD3DDevice(Control control)
        {
            //Crear motor de XAudio2. SharpDX 4.2 llega hasta la 2.8, que viene con Windows desde Windows 8
            DsDevice = new XAudio2(XAudio2Flags.None, ProcessorSpecifier.DefaultProcessor, XAudio2Version.Default);
            MasteringVoice = new MasteringVoice(DsDevice);
            OutputChannels = MasteringVoice.VoiceDetails.InputChannelCount;
            X3DAudio = new X3DAudio((Speakers)MasteringVoice.ChannelMask);
            instances[DsDevice] = this;

            //Crear Listener3D
            Listener3d = new Listener();
            Listener3d.Position = new RawVector3(0, 0, 0);
            Listener3d.OrientFront = new RawVector3(1, 0, 0);
            Listener3d.OrientTop = new RawVector3(0, 1, 0);
        }

        /// <summary>
        ///     Busca el TGCDirectSound que creó un motor de XAudio2.
        /// </summary>
        internal static TGCDirectSound FromDevice(XAudio2 device)
        {
            if (device == null || !instances.TryGetValue(device, out var directSound))
            {
                throw new ArgumentException("El device de sonido no fue creado con TGCDirectSound.InitializeD3DDevice",
                    nameof(device));
            }

            return directSound;
        }

        /// <summary>
        ///     Libera el motor de sonido
        /// </summary>
        public void Dispose()
        {
            if (DsDevice == null)
            {
                return;
            }

            instances.Remove(DsDevice);
            MasteringVoice.DestroyVoice();
            MasteringVoice.Dispose();
            MasteringVoice = null;
            DsDevice.Dispose();
            DsDevice = null;
        }
    }
}
