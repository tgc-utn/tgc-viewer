using Microsoft.DirectX.Direct3D;
using System;
using System.Drawing;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using Font = System.Drawing.Font;

namespace TGC.Core.Text
{
    public class TGCText2D : IDisposable
    {
        /// <summary>
        ///     Alternativas de alineación del texto
        /// </summary>
        public enum TextAlign
        {
            LEFT,
            RIGHT,
            CENTER
        }

        //font default.
        public static readonly Font VERDANA_10 = new Font("Verdana", 10, FontStyle.Regular, GraphicsUnit.Pixel);

        private TextAlign align;

        private Rectangle rectangle;

        public TGCText2D()
        {
            TextSprite = new Sprite(D3DDevice.Instance.Device);
            changeTextAlign(TextAlign.CENTER);
            changeFont(VERDANA_10);
            Color = Color.Black;

            //var viewport = D3DDevice.Instance.Device.Viewport;
            rectangle = new Rectangle(0, 0, D3DDevice.Instance.Width, D3DDevice.Instance.Height);
        }

        private Sprite TextSprite { get; }

        /// <summary>
        ///     Fuente de Direct3D para la letra del texto
        /// </summary>
        public Microsoft.DirectX.Direct3D.Font D3dFont { get; private set; }

        /// <summary>
        ///     Color del texto
        /// </summary>
        public Color Color { get; set; }

        /// <summary>
        ///     Posicion del texto
        /// </summary>
        public Point Position
        {
            get { return rectangle.Location; }
            set { rectangle.Location = value; }
        }

        /// <summary>
        ///     Tamaño maximo del recuadro del texto
        /// </summary>
        public Size Size
        {
            get { return rectangle.Size; }
            set { rectangle.Size = value; }
        }

        /// <summary>
        ///     Texto a renderizar
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        ///     Formato de renderizado del texto.
        ///     Si se cambia a mano el formato, no se respeta la alineacion del texto que se haya configurado.
        /// </summary>
        public DrawTextFormat Format { get; set; }

        /// <summary>
        ///     Transformacion del texto en pantalla, como la de los sprites. Por defecto es la identidad. Sirve, por ejemplo,
        ///     para escalar todo el 2D a otra resolucion con la misma matriz que los sprites: la posicion y el tamano del
        ///     texto quedan en las coordenadas de antes de escalar.
        /// </summary>
        public TGCMatrix Transform { get; set; } = TGCMatrix.Identity;

        /// <summary>
        ///     Alineación del texto
        /// </summary>
        public TextAlign Align
        {
            get { return align; }
            set { changeTextAlign(value); }
        }

        public void Dispose()
        {
            D3dFont.Dispose();
            TextSprite.Dispose();
        }

        public void Render()
        {
            TextSprite.Begin(SpriteFlags.AlphaBlend);
            TextSprite.Transform = Transform.ToMatrix();
            D3dFont.DrawText(TextSprite, Text, rectangle, Format, Color);
            TextSprite.End();
        }

        /// <summary>
        ///     Cambia la fuente del texto
        /// </summary>
        /// <param name="font">Fuente del sistema</param>
        public void changeFont(Font font)
        {
            if (D3dFont != null && !D3dFont.Disposed)
                D3dFont.Dispose();
            D3dFont = new Microsoft.DirectX.Direct3D.Font(D3DDevice.Instance.Device, font);
        }

        /// <summary>
        ///     Cambia la fuente del texto, con el alto de la letra en pixeles de la pantalla. A diferencia de
        ///     changeFont(Font), el alto no se multiplica por la escala de Windows (por ejemplo, 150 % o 200 %) cuando la
        ///     aplicacion es DPI aware.
        /// </summary>
        /// <param name="familyName">Nombre de la fuente, por ejemplo "Verdana"</param>
        /// <param name="pixelHeight">Alto de la letra en pixeles (como una Font de System.Drawing con GraphicsUnit.Pixel)</param>
        /// <param name="style">Estilo: solo se usan Bold e Italic</param>
        public void changeFont(string familyName, int pixelHeight, FontStyle style = FontStyle.Regular)
        {
            if (D3dFont != null && !D3dFont.Disposed)
                D3dFont.Dispose();

            var description = new FontDescription();
            description.FaceName = familyName;
            //Negativo: alto de la letra, sin el espacio interno de la celda (igual que Font.ToLogFont)
            description.Height = -pixelHeight;
            description.Weight = (style & FontStyle.Bold) != 0 ? FontWeight.Bold : FontWeight.Normal;
            description.IsItalic = (style & FontStyle.Italic) != 0;
            D3dFont = new Microsoft.DirectX.Direct3D.Font(D3DDevice.Instance.Device, description);
        }

        /// <summary>
        ///     Cambiar TextAlign y configurar DrawTextFormat
        /// </summary>
        private void changeTextAlign(TextAlign align)
        {
            this.align = align;
            var fAlign = DrawTextFormat.None;
            switch (align)
            {
                case TextAlign.LEFT:
                    fAlign = DrawTextFormat.Left;
                    break;

                case TextAlign.RIGHT:
                    fAlign = DrawTextFormat.Right;
                    break;

                case TextAlign.CENTER:
                    fAlign = DrawTextFormat.Center;
                    break;
            }
            Format = DrawTextFormat.NoClip | DrawTextFormat.ExpandTabs | DrawTextFormat.WordBreak | fAlign;
        }

        /// <summary>
        ///     Dibujar un texto en la posición indicada, con el color indicado.
        ///     Utilizar la fuente default del Framework.
        /// </summary>
        /// <param name="text">Texto a dibujar</param>
        /// <param name="x">Posición X de la pantalla</param>
        /// <param name="y">Posición Y de la pantalla</param>
        /// <param name="color">Color del texto</param>
        public void drawText(string text, int x, int y, Color color)
        {
            TextSprite.Begin(SpriteFlags.AlphaBlend);
            TextSprite.Transform = Transform.ToMatrix();
            D3dFont.DrawText(TextSprite, text, x, y, color);
            TextSprite.End();
        }
    }
}