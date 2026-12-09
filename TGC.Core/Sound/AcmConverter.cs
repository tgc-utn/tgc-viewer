using System;
using System.Runtime.InteropServices;
using SharpDX.Multimedia;

namespace TGC.Core.Sound
{
    /// <summary>
    ///     Convierte audio comprimido (por ejemplo MS-ADPCM) a PCM de 16 bits con los codecs de Windows
    ///     (Audio Compression Manager, msacm32.dll), los mismos que usaba Managed DirectX al cargar un WAV.
    /// </summary>
    internal static class AcmConverter
    {
        private const int StreamOpenNonRealtime = 0x4;
        private const int StreamSizeSource = 0x0;
        private const int StreamConvertStart = 0x10;
        private const int StreamConvertEnd = 0x20;

        /// <summary>
        ///     Convierte los datos de un WAV a PCM de 16 bits, con la misma frecuencia y cantidad de canales.
        /// </summary>
        /// <param name="format">Formato de los datos, tal como viene en el archivo.</param>
        /// <param name="data">Datos de audio del archivo.</param>
        /// <param name="pcmFormat">Formato de los datos convertidos.</param>
        /// <returns>Datos convertidos a PCM.</returns>
        public static byte[] ToPcm(WaveFormat format, byte[] data, out WaveFormat pcmFormat)
        {
            pcmFormat = new WaveFormat(format.SampleRate, 16, format.Channels);
            var source = WaveFormat.MarshalToPtr(format);
            var destination = WaveFormat.MarshalToPtr(pcmFormat);
            try
            {
                Check(acmStreamOpen(out var stream, IntPtr.Zero, source, destination, IntPtr.Zero, IntPtr.Zero,
                    IntPtr.Zero, StreamOpenNonRealtime), format);
                try
                {
                    Check(acmStreamSize(stream, data.Length, out var outputSize, StreamSizeSource), format);
                    var output = new byte[outputSize];
                    var input = GCHandle.Alloc(data, GCHandleType.Pinned);
                    var result = GCHandle.Alloc(output, GCHandleType.Pinned);
                    var header = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(StreamHeader)));
                    try
                    {
                        Marshal.StructureToPtr(new StreamHeader
                        {
                            Size = Marshal.SizeOf(typeof(StreamHeader)),
                            Source = input.AddrOfPinnedObject(),
                            SourceLength = data.Length,
                            Destination = result.AddrOfPinnedObject(),
                            DestinationLength = output.Length
                        }, header, false);
                        Check(acmStreamPrepareHeader(stream, header, 0), format);
                        try
                        {
                            Check(acmStreamConvert(stream, header, StreamConvertStart | StreamConvertEnd), format);
                        }
                        finally
                        {
                            acmStreamUnprepareHeader(stream, header, 0);
                        }

                        var used = ((StreamHeader)Marshal.PtrToStructure(header, typeof(StreamHeader))).DestinationLengthUsed;
                        Array.Resize(ref output, used);
                        return output;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(header);
                        result.Free();
                        input.Free();
                    }
                }
                finally
                {
                    acmStreamClose(stream, 0);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(destination);
                Marshal.FreeHGlobal(source);
            }
        }

        private static void Check(int result, WaveFormat format)
        {
            if (result != 0)
            {
                throw new NotSupportedException("Windows no pudo convertir el formato " + format.Encoding +
                                                " a PCM (error ACM " + result + ").");
            }
        }

        /// <summary>
        ///     ACMSTREAMHEADER. El tamano fijo deja lugar a la parte reservada para el driver, en 32 y 64 bits.
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Size = 128)]
        private struct StreamHeader
        {
            public int Size;
            public int Status;
            public IntPtr User;
            public IntPtr Source;
            public int SourceLength;
            public int SourceLengthUsed;
            public IntPtr SourceUser;
            public IntPtr Destination;
            public int DestinationLength;
            public int DestinationLengthUsed;
            public IntPtr DestinationUser;
        }

        [DllImport("msacm32.dll")]
        private static extern int acmStreamOpen(out IntPtr stream, IntPtr driver, IntPtr sourceFormat,
            IntPtr destinationFormat, IntPtr filter, IntPtr callback, IntPtr instance, int flags);

        [DllImport("msacm32.dll")]
        private static extern int acmStreamSize(IntPtr stream, int inputBytes, out int outputBytes, int flags);

        [DllImport("msacm32.dll")]
        private static extern int acmStreamPrepareHeader(IntPtr stream, IntPtr header, int flags);

        [DllImport("msacm32.dll")]
        private static extern int acmStreamConvert(IntPtr stream, IntPtr header, int flags);

        [DllImport("msacm32.dll")]
        private static extern int acmStreamUnprepareHeader(IntPtr stream, IntPtr header, int flags);

        [DllImport("msacm32.dll")]
        private static extern int acmStreamClose(IntPtr stream, int flags);
    }
}
