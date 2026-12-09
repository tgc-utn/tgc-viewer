using System.IO;
using SharpDX.Multimedia;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Lee archivos WAV para reproducirlos con XAudio2.
    /// </summary>
    internal static class WaveLoader
    {
        /// <summary>
        ///     Lee el contenido de un archivo WAV. Lo que no es PCM (por ejemplo MS-ADPCM, el formato de casi todos los
        ///     WAV de la Media) se convierte a PCM de 16 bits con el codec de Windows: XAudio2 reproduce MS-ADPCM solo con
        ///     bloques de hasta 512 muestras, y estos tienen más.
        /// </summary>
        /// <param name="path">Ruta del archivo WAV.</param>
        /// <param name="format">Formato de los datos devueltos.</param>
        /// <returns>Datos de audio listos para XAudio2.</returns>
        public static byte[] Load(string path, out WaveFormat format)
        {
            byte[] data;
            using (var stream = new SoundStream(File.OpenRead(path)))
            {
                format = stream.Format;
                data = new byte[stream.Length];
                var read = 0;
                while (read < data.Length)
                {
                    var count = stream.Read(data, read, data.Length - read);
                    if (count == 0)
                    {
                        break;
                    }

                    read += count;
                }
            }

            if (format.Encoding != WaveFormatEncoding.Pcm && format.Encoding != WaveFormatEncoding.IeeeFloat)
            {
                data = AcmConverter.ToPcm(format, data, out format);
            }

            return data;
        }
    }
}
