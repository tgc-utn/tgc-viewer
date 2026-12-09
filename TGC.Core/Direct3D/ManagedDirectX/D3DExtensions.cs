using System;
using System.Drawing.Imaging;
using SharpDX;
using SharpDX.Direct3D9;
using SharpDX.Mathematics.Interop;
using TGC.Core.Mathematica;

namespace TGC.Core.Direct3D.ManagedDirectX
{
    /// <summary>
    ///     Atajos sobre SharpDX.Direct3D9 con la forma que tenian en Managed DirectX: colores de System.Drawing,
    ///     buffers que se llenan con un array y effects que devuelven los errores de compilacion.
    /// </summary>
    public static class D3DExtensions
    {
        /// <summary>
        ///     Convierte un color de System.Drawing al color de punto flotante que usan materiales, luces y shaders
        ///     (el ColorValue de Managed DirectX).
        /// </summary>
        /// <param name="color">Color a convertir.</param>
        /// <returns>Color con componentes entre 0 y 1.</returns>
        public static Color4 ToColor4(this System.Drawing.Color color)
        {
            return new Color4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
        }

        /// <summary>
        ///     Convierte un color de System.Drawing al color de 32 bits que reciben Clear, Font y Sprite.
        /// </summary>
        /// <param name="color">Color a convertir.</param>
        /// <returns>Color en formato BGRA, el mismo orden de bytes que un ARGB de 32 bits.</returns>
        public static ColorBGRA ToColorBGRA(this System.Drawing.Color color)
        {
            return new ColorBGRA(color.R, color.G, color.B, color.A);
        }

        /// <summary>
        ///     Limpia los buffers del device con un color de System.Drawing.
        /// </summary>
        /// <param name="device">Device de Direct3D.</param>
        /// <param name="flags">Buffers a limpiar.</param>
        /// <param name="color">Color con el que se limpia el render target.</param>
        /// <param name="zdepth">Valor con el que se limpia el Z buffer.</param>
        /// <param name="stencil">Valor con el que se limpia el stencil buffer.</param>
        public static void Clear(this Device device, ClearFlags flags, System.Drawing.Color color, float zdepth, int stencil)
        {
            device.Clear(flags, color.ToColorBGRA(), zdepth, stencil);
        }

        /// <summary>
        ///     Limpia los buffers del device con un color ARGB de 32 bits.
        /// </summary>
        /// <param name="device">Device de Direct3D.</param>
        /// <param name="flags">Buffers a limpiar.</param>
        /// <param name="color">Color ARGB con el que se limpia el render target.</param>
        /// <param name="zdepth">Valor con el que se limpia el Z buffer.</param>
        /// <param name="stencil">Valor con el que se limpia el stencil buffer.</param>
        public static void Clear(this Device device, ClearFlags flags, int color, float zdepth, int stencil)
        {
            device.Clear(flags, ColorBGRA.FromBgra(color), zdepth, stencil);
        }

        /// <summary>
        ///     Copia un array de vertices al vertex buffer.
        /// </summary>
        /// <typeparam name="T">Tipo de vertice.</typeparam>
        /// <param name="buffer">Vertex buffer.</param>
        /// <param name="data">Vertices a copiar.</param>
        /// <param name="offsetInBytes">Desplazamiento en bytes desde el principio del buffer.</param>
        /// <param name="flags">Flags con los que se bloquea el buffer.</param>
        public static void SetData<T>(this VertexBuffer buffer, T[] data, int offsetInBytes, LockFlags flags) where T : struct
        {
            var stream = buffer.Lock(offsetInBytes, data.Length * Utilities.SizeOf<T>(), flags);
            stream.WriteRange(data);
            buffer.Unlock();
        }

        /// <summary>
        ///     Copia un array de indices al index buffer.
        /// </summary>
        /// <typeparam name="T">Tipo de indice, short o int.</typeparam>
        /// <param name="buffer">Index buffer.</param>
        /// <param name="data">Indices a copiar.</param>
        /// <param name="offsetInBytes">Desplazamiento en bytes desde el principio del buffer.</param>
        /// <param name="flags">Flags con los que se bloquea el buffer.</param>
        public static void SetData<T>(this IndexBuffer buffer, T[] data, int offsetInBytes, LockFlags flags) where T : struct
        {
            var stream = buffer.Lock(offsetInBytes, data.Length * Utilities.SizeOf<T>(), flags);
            stream.WriteRange(data);
            buffer.Unlock();
        }

        /// <summary>
        ///     Compila un effect desde un archivo. Si tiene errores de compilacion devuelve null y los errores en
        ///     <paramref name="compilationErrors" />, en lugar de tirar una excepcion.
        /// </summary>
        /// <param name="device">Device de Direct3D.</param>
        /// <param name="path">Ruta del archivo .fx.</param>
        /// <param name="flags">Flags de compilacion.</param>
        /// <param name="compilationErrors">Errores de compilacion, o vacio si compilo.</param>
        /// <returns>El effect, o null si no compilo.</returns>
        public static Effect EffectFromFile(Device device, string path, ShaderFlags flags, out string compilationErrors)
        {
            try
            {
                compilationErrors = string.Empty;
                return Effect.FromFile(device, path, flags);
            }
            catch (CompilationException e)
            {
                compilationErrors = e.Message;
                return null;
            }
        }

        /// <summary>
        ///     Compila un effect desde su codigo fuente. Si tiene errores de compilacion devuelve null y los errores en
        ///     <paramref name="compilationErrors" />, en lugar de tirar una excepcion.
        /// </summary>
        /// <param name="device">Device de Direct3D.</param>
        /// <param name="sourceData">Codigo fuente del effect.</param>
        /// <param name="flags">Flags de compilacion.</param>
        /// <param name="compilationErrors">Errores de compilacion, o vacio si compilo.</param>
        /// <returns>El effect, o null si no compilo.</returns>
        public static Effect EffectFromString(Device device, string sourceData, ShaderFlags flags, out string compilationErrors)
        {
            try
            {
                compilationErrors = string.Empty;
                return Effect.FromString(device, sourceData, flags);
            }
            catch (CompilationException e)
            {
                compilationErrors = e.Message;
                return null;
            }
        }

        /// <summary>
        ///     Carga un vector en un parametro del effect con SetVector de D3DX, que lo adapta al tipo del parametro
        ///     (float3, float4...), como el SetValue de Managed DirectX. El SetValue generico de SharpDX, que es el que
        ///     elige el compilador para Vector4 o Color4, copia los bytes tal cual.
        /// </summary>
        public static void SetVector(this BaseEffect effect, EffectHandle parameter, Vector4 value)
        {
            effect.SetValue(parameter, (RawVector4)value);
        }

        /// <summary>
        ///     Carga un color (r, g, b, a) en un parametro del effect con SetVector de D3DX.
        /// </summary>
        public static void SetVector(this BaseEffect effect, EffectHandle parameter, Color4 value)
        {
            effect.SetValue(parameter, new RawVector4(value.Red, value.Green, value.Blue, value.Alpha));
        }

        /// <summary>
        ///     Carga un vector en un parametro del effect con SetVector de D3DX.
        /// </summary>
        public static void SetVector(this BaseEffect effect, EffectHandle parameter, TGCVector4 value)
        {
            effect.SetVector(parameter, (Vector4)value);
        }

        /// <summary>
        ///     Carga un array de vectores con SetVectorArray de D3DX, que respeta el tipo de cada elemento (por
        ///     ejemplo float3[]); el SetValue generico de SharpDX los copiaria de a 16 bytes.
        /// </summary>
        public static void SetVectorArray(this BaseEffect effect, EffectHandle parameter, Vector4[] values)
        {
            effect.SetValue(parameter, Array.ConvertAll(values, v => (RawVector4)v));
        }

        /// <summary>
        ///     Carga un array de colores (r, g, b, a) con SetVectorArray de D3DX.
        /// </summary>
        public static void SetVectorArray(this BaseEffect effect, EffectHandle parameter, Color4[] values)
        {
            effect.SetValue(parameter, Array.ConvertAll(values, c => new RawVector4(c.Red, c.Green, c.Blue, c.Alpha)));
        }

        /// <summary>
        ///     Carga una matriz con SetMatrix de D3DX, que la adapta al tipo del parametro (float4x4, float4x3...),
        ///     como el SetValue de Managed DirectX.
        /// </summary>
        public static void SetMatrix(this BaseEffect effect, EffectHandle parameter, Matrix value)
        {
            effect.SetValue(parameter, (RawMatrix)value);
        }

        /// <summary>
        ///     Carga una matriz con SetMatrix de D3DX.
        /// </summary>
        public static void SetMatrix(this BaseEffect effect, EffectHandle parameter, TGCMatrix value)
        {
            effect.SetMatrix(parameter, value.ToMatrix());
        }

        /// <summary>
        ///     Carga un array de matrices con SetMatrixArray de D3DX, que respeta el tipo de cada elemento (por ejemplo
        ///     float4x3[] para los huesos de un mesh con skinning); el SetValue generico de SharpDX las copiaria de a
        ///     64 bytes.
        /// </summary>
        public static void SetMatrixArray(this BaseEffect effect, EffectHandle parameter, Matrix[] values)
        {
            effect.SetValue(parameter, Array.ConvertAll(values, m => (RawMatrix)m));
        }

        /// <summary>
        ///     Crea una textura con los pixeles de un Bitmap, como Texture.FromBitmap de Managed DirectX: mismo tamano
        ///     que el Bitmap, formato A8R8G8B8 y un solo nivel, salvo que se pida AutoGenerateMipMap.
        /// </summary>
        public static Texture TextureFromBitmap(Device device, System.Drawing.Bitmap bitmap, Usage usage, Pool pool)
        {
            var levels = (usage & Usage.AutoGenerateMipMap) != 0 ? 0 : 1;
            var texture = new Texture(device, bitmap.Width, bitmap.Height, levels, usage, Format.A8R8G8B8, pool);
            var bits = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var rect = texture.LockRectangle(0, LockFlags.None);
                for (var y = 0; y < bitmap.Height; y++)
                {
                    Utilities.CopyMemory(rect.DataPointer + y * rect.Pitch, bits.Scan0 + y * bits.Stride, bitmap.Width * 4);
                }

                texture.UnlockRectangle(0);
            }
            finally
            {
                bitmap.UnlockBits(bits);
            }

            return texture;
        }

        /// <summary>
        ///     Crea un Font de Direct3D a partir de un Font de System.Drawing, con los mismos parametros que el
        ///     constructor de Managed DirectX: alto de caracter de Size puntos a los DPI de la pantalla (sin mirar la
        ///     unidad del Font), negrita o normal, y el resto por defecto.
        /// </summary>
        public static Font CreateFont(Device device, System.Drawing.Font font)
        {
            int dpi;
            using (var graphics = System.Drawing.Graphics.FromHwnd(IntPtr.Zero))
            {
                dpi = (int)graphics.DpiY;
            }

            var height = (int)(font.Size * dpi * (-1f / 72f));
            return new Font(device, height, 0, font.Bold ? FontWeight.Bold : FontWeight.Normal, 0, font.Italic,
                FontCharacterSet.Default, FontPrecision.Default, FontQuality.Default, FontPitchAndFamily.Default, font.Name);
        }

        /// <summary>
        ///     Dibuja texto dentro de un rectangulo con un color de System.Drawing. Un texto vacio no dibuja nada: el
        ///     DrawText de SharpDX tira una excepcion cuando D3DX devuelve 0, y Managed DirectX no.
        /// </summary>
        public static int DrawText(this Font font, Sprite sprite, string text, System.Drawing.Rectangle rect, FontDrawFlags flags, System.Drawing.Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return font.DrawText(sprite, text, new RawRectangle(rect.Left, rect.Top, rect.Right, rect.Bottom), flags, color.ToColorBGRA());
        }

        /// <summary>
        ///     Dibuja texto en una posicion con un color de System.Drawing. Un texto vacio no dibuja nada.
        /// </summary>
        public static int DrawText(this Font font, Sprite sprite, string text, int x, int y, System.Drawing.Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return font.DrawText(sprite, text, x, y, color.ToColorBGRA());
        }

        /// <summary>
        ///     Mide el rectangulo que ocupa un texto, como Font.MeasureString de Managed DirectX.
        /// </summary>
        public static System.Drawing.Rectangle MeasureString(this Font font, Sprite sprite, string text, FontDrawFlags flags, System.Drawing.Color color)
        {
            var rect = font.MeasureText(sprite, text, flags);
            return System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        /// <summary>
        ///     Dibuja una textura con un sprite, como en Managed DirectX: Rectangle.Empty dibuja la textura entera.
        /// </summary>
        public static void Draw(this Sprite sprite, Texture texture, System.Drawing.Rectangle sourceRect, TGCVector3 center, TGCVector3 position, System.Drawing.Color color)
        {
            RawRectangle? source = null;
            if (sourceRect != System.Drawing.Rectangle.Empty)
            {
                source = new RawRectangle(sourceRect.Left, sourceRect.Top, sourceRect.Right, sourceRect.Bottom);
            }

            sprite.Draw(texture, color.ToColorBGRA(), source, (Vector3)center, (Vector3)position);
        }

        /// <summary>
        ///     Dibuja una textura entera con un sprite y un color ARGB, como en Managed DirectX.
        /// </summary>
        public static void Draw(this Sprite sprite, Texture texture, TGCVector3 center, TGCVector3 position, int argb)
        {
            sprite.Draw(texture, ColorBGRA.FromBgra(argb), null, (Vector3)center, (Vector3)position);
        }

        /// <summary>
        ///     Dibuja una linea que pasa por los puntos, con un color de System.Drawing.
        /// </summary>
        public static void Draw(this Line line, Vector2[] vertices, System.Drawing.Color color)
        {
            line.Draw(vertices, color.ToColorBGRA());
        }

        /// <summary>
        ///     Cambia una matriz de transformacion del device a partir de una TGCMatrix.
        /// </summary>
        public static void SetTransform(this Device device, TransformState state, TGCMatrix matrix)
        {
            device.SetTransform(state, matrix.ToMatrix());
        }

        /// <summary>
        ///     Crea una superficie de profundidad, como Device.CreateDepthStencilSurface de Managed DirectX.
        /// </summary>
        public static Surface CreateDepthStencilSurface(this Device device, int width, int height, Format format, MultisampleType multisample, int multisampleQuality, bool discard)
        {
            return Surface.CreateDepthStencil(device, width, height, format, multisample, multisampleQuality, discard);
        }
    }
}
