using SharpDX.Direct3D9;
using System;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;

namespace TGC.Examples.ShadersExamples
{
    public class EjemploVideoPostProcess : TGCExampleViewer
    {
        private int cant_frames;

        private int cur_frame;
        private Effect effect;
        private Texture g_pRenderTarget;

        // Render Target pasadas
        private Texture g_pRenderTarget_A;

        private Texture g_pRenderTarget_ant;

        private Texture g_pRenderTarget_B;
        private Texture g_pRenderTarget_C;
        private VertexBuffer g_pVB;
        private Texture[] g_pVideoBuffer;
        private Texture g_pVideoFrame;
        private string MyMediaDir;
        private string MyShaderDir;
        private Surface pOldRT;

        //private Surface pOldDS;
        private Surface pSurf;

        private float time;

        public EjemploVideoPostProcess(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Post Process Shaders";
            Name = "Video Edge detection";
            Description = "Procesamiento de imagenes";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;

            MyMediaDir = MediaDir + "WorkshopShaders\\";
            MyShaderDir = ShadersDir + "WorkshopShaders\\";

            cur_frame = 0;
            time = 0;
            g_pVideoBuffer = new Texture[500];

            Camera = new TgcRotationalCamera(TGCVector3.Empty, 100, Input);

            // Quad
            CustomVertex.PositionTextured[] vertices =
            {
                new CustomVertex.PositionTextured(-1, 1, 1, 0, 0),
                new CustomVertex.PositionTextured(1, 1, 1, 1, 0),
                new CustomVertex.PositionTextured(-1, -1, 1, 0, 1),
                new CustomVertex.PositionTextured(1, -1, 1, 1, 1)
            };

            //vertex buffer de los triangulos
            g_pVB = new VertexBuffer(d3dDevice, 4 * SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>(), Usage.Dynamic | Usage.WriteOnly, CustomVertex.PositionTextured.Format, Pool.Default);
            g_pVB.SetData(vertices, 0, LockFlags.None);

            // inicializo el render target
            g_pRenderTarget = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget, Format.X8R8G8B8,
                Pool.Default);
            g_pRenderTarget_ant = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget, Format.X8R8G8B8,
                Pool.Default);
            g_pRenderTarget_A = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget, Format.X8R8G8B8,
                Pool.Default);
            g_pRenderTarget_B = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget, Format.X8R8G8B8,
                Pool.Default);
            g_pRenderTarget_C = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget, Format.X8R8G8B8,
                Pool.Default);

            //Cargar Shader de post.procesado de imagenes
            string compilationErrors;
            effect = D3DExtensions.EffectFromFile(d3dDevice, MyShaderDir + "ImageProccesing.fx", ShaderFlags.None, out compilationErrors);
            if (effect == null)
            {
                throw new Exception("Error al cargar shader. Errores: " + compilationErrors);
            }
            //Configurar Technique
            // Resolucion de pantalla
            effect.SetValue("screen_dx", D3DDevice.Instance.PresentationParameters.BackBufferWidth);
            effect.SetValue("screen_dy", D3DDevice.Instance.PresentationParameters.BackBufferHeight);
            effect.SetValue("screen_inc_x", 1.0f / D3DDevice.Instance.PresentationParameters.BackBufferWidth);
            effect.SetValue("screen_inc_y", 1.0f / D3DDevice.Instance.PresentationParameters.BackBufferHeight);

            cant_frames = 400;

            // parche: convierto todos los bmps a jpgs:
            /*
            for (int i = 0; i < cant_frames; ++i)
            {
                string fname = "c:\\msdev\\varios\\videoana\\" + string.Format("snap{0:D}.bmp", i);
                Bitmap b = (Bitmap)Bitmap.FromFile(fname);
                string fname_jpg = "c:\\msdev\\varios\\videoana\\" + string.Format("snap{0:D}.jpg", i);
                b.Save(fname_jpg, System.Drawing.Imaging.ImageFormat.Jpeg);
                b.Dispose();
            }*/

            /*
            for (int i = 0; i < cant_frames; ++i)
            {
                string fname = "c:\\msdev\\varios\\videoana\\" + string.Format("snap{0:D}.jpg", i*6);
                Bitmap b = (Bitmap)Bitmap.FromFile(fname);
                g_pVideoBuffer[i] = D3DExtensions.TextureFromBitmap(d3dDevice, b, Usage.None, Pool.Managed);
                b.Dispose();
            }*/
        }

        public override void Update()
        {
            //  Se debe escribir toda la lógica de computo del modelo, así como también verificar entradas del usuario y reacciones ante ellas.
        }

        public override void Render()
        {
            ClearTextures();

            var d3dDevice = D3DDevice.Instance.Device;

            time += ElapsedTime;
            var ant_frame = cur_frame;
            //cur_frame = (int)(time * 24);      // 24 fps?
            cur_frame += 2;
            if (cur_frame >= cant_frames)
                cur_frame = 0; // reinicio

            if (cur_frame != ant_frame)
            {
                if (g_pVideoFrame != null)
                    g_pVideoFrame.Dispose();

                // cargo y proceso el frame:
                // Cargo el frame en una texture
                var fname = MyMediaDir + "video\\" + string.Format("snap{0:D}.jpg", cur_frame);
                var b = (Bitmap)Image.FromFile(fname);
                g_pVideoFrame = D3DExtensions.TextureFromBitmap(d3dDevice, b, Usage.None, Pool.Managed);
                b.Dispose();
            }

            // seteos varios
            d3dDevice.SetTransform(TransformState.View, TGCMatrix.Identity.ToMatrix());
            d3dDevice.SetTransform(TransformState.World, TGCMatrix.Identity.ToMatrix());
            d3dDevice.SetTransform(TransformState.Projection, TGCMatrix.Identity.ToMatrix());
            d3dDevice.VertexFormat = CustomVertex.PositionTextured.Format;
            d3dDevice.SetStreamSource(0, g_pVB, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());

            // dibujo la escena una textura
            effect.Technique = "ImageFilter";
            pOldRT = d3dDevice.GetRenderTarget(0);
            pSurf = g_pRenderTarget_A.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, pSurf);
            effect.SetTexture("base_Tex", g_pVideoFrame);

            //1-era pasada: calculo la intensidad
            // imagen-->rendertarget_A
            d3dDevice.BeginScene();
            effect.Begin(0);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            effect.BeginPass(0);
            d3dDevice.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();

            //2-da pasada: aplico el erotion filter
            // rendertarget_A--->rendertarget_B
            pSurf.Dispose();
            pSurf = g_pRenderTarget_B.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, pSurf);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            effect.SetTexture("base_Tex", g_pRenderTarget_A);
            effect.BeginPass(1);
            d3dDevice.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();

            //3-da pasada: aplico el filtro sobel
            // rendertarget_B->rendertarget_C
            pSurf.Dispose();
            pSurf = g_pRenderTarget_C.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, pSurf);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            effect.SetTexture("base_Tex", g_pRenderTarget_B);
            effect.BeginPass(2);
            d3dDevice.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();

            //4-da pasada: gaussian blur
            // rendertarget_C->rendertarget
            pSurf.Dispose();
            pSurf = g_pRenderTarget.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, pSurf);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            effect.SetTexture("base_Tex", g_pRenderTarget_C);
            effect.BeginPass(3);
            d3dDevice.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();
            effect.End();
            d3dDevice.EndScene();

            // restuaro el render target
            d3dDevice.SetRenderTarget(0, pOldRT);
            //GetRenderTarget y GetSurfaceLevel suman una referencia: se liberan las que se pidieron arriba
            pOldRT.Dispose();
            pSurf.Dispose();
            d3dDevice.BeginScene();
            effect.Technique = "motionDetect";
            effect.SetTexture("base_Tex", g_pVideoFrame);
            effect.SetTexture("g_RenderTarget", g_pRenderTarget);
            effect.SetTexture("g_RenderTarget_ant", g_pRenderTarget_ant);
            effect.Begin(0);
            effect.BeginPass(0);
            d3dDevice.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();
            effect.End();
            d3dDevice.EndScene();
            d3dDevice.Present();

            // cambio los render Targets
            var p_aux = g_pRenderTarget_ant;
            g_pRenderTarget_ant = g_pRenderTarget;
            g_pRenderTarget = p_aux;
        }

        /// <summary>
        ///     Metodo que se llama cuando termina la ejecucion del ejemplo.
        ///     Hacer Dispose() de todos los objetos creados.
        /// </summary>
        public override void Dispose()
        {
            //for (int i = 0; i < cant_frames; ++i)
            //  g_pVideoBuffer[i].Dispose();

            if (g_pVideoFrame != null)
                g_pVideoFrame.Dispose();
            effect.Dispose();
            g_pVB.Dispose();
            g_pRenderTarget.Dispose();
            g_pRenderTarget_ant.Dispose();
            g_pRenderTarget_A.Dispose();
            g_pRenderTarget_B.Dispose();
            g_pRenderTarget_C.Dispose();
        }
    }
}