using SharpDX.Direct3D9;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;

namespace TGC.Examples.ShadersExamples
{
    /// <summary>
    ///     Ejemplo EfectoGaussianBlur:
    ///     Unidades Involucradas:
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "PostProcess/EfectoBlur"
    ///     Muestra como utilizar la tenica de render target para lograr efectos de Post-Procesado.
    ///     Toda la escena no se dibuja a pantalla sino que se dibuja a una textura auxiliar.
    ///     Luego esa textura es renderizada con una pasada de Gaussian blur horizontal.
    ///     Y por ultimo se hace otra pasada mas de Gaussian blur pero vertical.
    ///     Autor: Mariano, Banquiero.
    /// </summary>
    public class GaussianBlur : TGCExampleViewer
    {
        private TGCBooleanModifier activarEfectoModifier;
        private TGCBooleanModifier separableModifier;
        private TGCIntModifier cantPasadasModifier;

        private Effect effect;
        private Surface g_pDepthStencil; // Depth-stencil buffer
        private Texture g_pRenderTarget, g_pRenderTarget4, g_pRenderTarget4Aux;
        private VertexBuffer g_pVBV3D;
        private List<TgcMesh> meshes;
        private string MyShaderDir;

        public GaussianBlur(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Post Process Shaders";
            Name = "Gaussian Blur";
            Description = "Graba la escena a un render target y luego con un pixel shader se borronea la imagen con Gaussian Blur.";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;
            MyShaderDir = ShadersDir + "WorkshopShaders\\";

            //Cargamos un escenario
            var loader = new TgcSceneLoader();
            var scene = loader.loadSceneFromFile(MediaDir + "MeshCreator\\Scenes\\Deposito\\Deposito-TgcScene.xml");
            meshes = scene.Meshes;

            //Cargar Shader personalizado
            string compilationErrors;
            effect = D3DExtensions.EffectFromFile(d3dDevice, MyShaderDir + "GaussianBlur.fx", ShaderFlags.PreferFlowControl, out compilationErrors);
            if (effect == null)
            {
                throw new Exception("Error al cargar shader. Errores: " + compilationErrors);
            }
            //Configurar Technique dentro del shader
            effect.Technique = "DefaultTechnique";

            //Camara en primera persona
            Camera = new TgcFpsCamera(new TGCVector3(250, 160, -570), Input);

            g_pDepthStencil = d3dDevice.CreateDepthStencilSurface(D3DDevice.Instance.PresentationParameters.BackBufferWidth,
                D3DDevice.Instance.PresentationParameters.BackBufferHeight,
                Format.D24S8, MultisampleType.None, 0, true);

            // inicializo el render target
            g_pRenderTarget = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight, 1, Usage.RenderTarget,
                Format.X8R8G8B8, Pool.Default);

            g_pRenderTarget4 = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth / 4
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight / 4, 1, Usage.RenderTarget,
                Format.X8R8G8B8, Pool.Default);

            g_pRenderTarget4Aux = new Texture(d3dDevice, D3DDevice.Instance.PresentationParameters.BackBufferWidth / 4
                , D3DDevice.Instance.PresentationParameters.BackBufferHeight / 4, 1, Usage.RenderTarget,
                Format.X8R8G8B8, Pool.Default);

            effect.SetTexture("g_RenderTarget", g_pRenderTarget);

            // Resolucion de pantalla
            effect.SetValue("screen_dx", D3DDevice.Instance.PresentationParameters.BackBufferWidth);
            effect.SetValue("screen_dy", D3DDevice.Instance.PresentationParameters.BackBufferHeight);

            //Creamos un FullScreen Quad
            CustomVertex.PositionTextured[] vertices =
            {
                new CustomVertex.PositionTextured(-1, 1, 1, 0, 0),
                new CustomVertex.PositionTextured(1, 1, 1, 1, 0),
                new CustomVertex.PositionTextured(-1, -1, 1, 0, 1),
                new CustomVertex.PositionTextured(1, -1, 1, 1, 1)
            };
            //vertex buffer de los triangulos
            g_pVBV3D = new VertexBuffer(d3dDevice, 4 * SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>(), Usage.Dynamic | Usage.WriteOnly, CustomVertex.PositionTextured.Format, Pool.Default);
            g_pVBV3D.SetData(vertices, 0, LockFlags.None);

            activarEfectoModifier = AddBoolean("activar_efecto", "Activar efecto", true);
            separableModifier = AddBoolean("separable", "Separable Blur", true);
            cantPasadasModifier = AddInt("cant_pasadas", 1, 10, 1);
        }

        public override void Update()
        {
            //  Se debe escribir toda la lógica de computo del modelo, así como también verificar entradas del usuario y reacciones ante ellas.
        }

        public override void Render()
        {
            ClearTextures();
            var device = D3DDevice.Instance.Device;

            var activar_efecto = activarEfectoModifier.Value;

            //Cargar variables de shader

            // dibujo la escena una textura
            effect.Technique = "DefaultTechnique";
            // guardo el render target anterior y seteo la textura como render target
            var pOldRT = device.GetRenderTarget(0);
            var pSurf = g_pRenderTarget.GetSurfaceLevel(0);
            if (activar_efecto)
                device.SetRenderTarget(0, pSurf);
            // hago lo mismo con el depthbuffer, necesito el que no tiene multisampling
            var pOldDS = device.DepthStencilSurface;
            // Probar de comentar esta linea, para ver como se produce el fallo en el ztest
            // por no soportar usualmente el multisampling en el render to texture.
            if (activar_efecto)
                device.DepthStencilSurface = g_pDepthStencil;

            device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);

            device.BeginScene();

            //Dibujamos todos los meshes del escenario
            foreach (var m in meshes)
            {
                m.Render();
            }
            device.EndScene();
            //Si quisieramos ver que se dibujo, podemos guardar el resultado a una textura en un archivo para debugear su resultado (ojo, es lento)
            //BaseTexture.ToFile(renderTarget2D, this.ShadersDir + "render_target.bmp", ImageFileFormat.Bmp);
            pSurf.Dispose();

            if (activar_efecto)
            {
                var separable = separableModifier.Value;
                var cant_pasadas = cantPasadasModifier.Value;

                if (separable)
                {
                    // 1er pasada: downfilter x 4
                    // -----------------------------------------------------
                    pSurf = g_pRenderTarget4.GetSurfaceLevel(0);
                    device.SetRenderTarget(0, pSurf);
                    device.BeginScene();

                    effect.Technique = "DownFilter4";
                    device.VertexFormat = CustomVertex.PositionTextured.Format;
                    device.SetStreamSource(0, g_pVBV3D, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());
                    effect.SetTexture("g_RenderTarget", g_pRenderTarget);

                    device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                    effect.Begin(FX.None);
                    effect.BeginPass(0);
                    device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
                    effect.EndPass();
                    effect.End();
                    pSurf.Dispose();

                    device.EndScene();

                    //Si quisieramos ver que se dibujo, podemos guardar el resultado a una textura en un archivo para debugear su resultado (ojo, es lento)
                    // BaseTexture.ToFile(g_pRenderTarget4, "scene.bmp", ImageFileFormat.Bmp);
                    device.DepthStencilSurface = pOldDS;

                    // Pasadas de blur
                    for (var P = 0; P < cant_pasadas; ++P)
                    {
                        // Gaussian blur Horizontal
                        // -----------------------------------------------------
                        pSurf = g_pRenderTarget4Aux.GetSurfaceLevel(0);
                        device.SetRenderTarget(0, pSurf);
                        // dibujo el quad pp dicho :
                        device.BeginScene();

                        effect.Technique = "GaussianBlurSeparable";
                        device.VertexFormat = CustomVertex.PositionTextured.Format;
                        device.SetStreamSource(0, g_pVBV3D, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());
                        effect.SetTexture("g_RenderTarget", g_pRenderTarget4);

                        device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                        effect.Begin(FX.None);
                        effect.BeginPass(0);
                        device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
                        effect.EndPass();
                        effect.End();
                        pSurf.Dispose();

                        device.EndScene();
                        //Si quisieramos ver que se dibujo, podemos guardar el resultado a una textura en un archivo para debugear su resultado (ojo, es lento)
                        //BaseTexture.ToFile(g_pRenderTarget4Aux, "blurH.bmp", ImageFileFormat.Bmp);

                        if (P < cant_pasadas - 1)
                        {
                            pSurf = g_pRenderTarget4.GetSurfaceLevel(0);
                            device.SetRenderTarget(0, pSurf);
                            pSurf.Dispose();
                            device.BeginScene();
                        }
                        else
                            // Ultima pasada vertical va sobre la pantalla pp dicha
                            device.SetRenderTarget(0, pOldRT);

                        //  Gaussian blur Vertical
                        // -----------------------------------------------------

                        effect.Technique = "GaussianBlurSeparable";
                        device.VertexFormat = CustomVertex.PositionTextured.Format;
                        device.SetStreamSource(0, g_pVBV3D, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());
                        effect.SetTexture("g_RenderTarget", g_pRenderTarget4Aux);

                        device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                        effect.Begin(FX.None);
                        effect.BeginPass(1);
                        device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
                        effect.EndPass();
                        effect.End();
                        if (P < cant_pasadas - 1)
                        {
                            device.EndScene();
                        }
                        //Si quisieramos ver que se dibujo, podemos guardar el resultado a una textura en un archivo para debugear su resultado (ojo, es lento)
                        //BaseTexture.ToFile(g_pRenderTarget4, "blurV.bmp", ImageFileFormat.Bmp);
                    }
                }
                else
                {
                    // Naive Gaussian blur
                    // restuaro el render target y el stencil
                    device.DepthStencilSurface = pOldDS;
                    device.SetRenderTarget(0, pOldRT);

                    // dibujo el quad pp dicho :
                    device.BeginScene();

                    effect.Technique = "GaussianBlur";
                    device.VertexFormat = CustomVertex.PositionTextured.Format;
                    device.SetStreamSource(0, g_pVBV3D, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());
                    effect.SetTexture("g_RenderTarget", g_pRenderTarget);

                    device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                    effect.Begin(FX.None);
                    effect.BeginPass(0);
                    device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
                    effect.EndPass();
                    effect.End();
                    device.EndScene();
                }
            }

            device.BeginScene();
            RenderAxis();
            RenderFPS();
            device.EndScene();
            device.Present();

            //GetRenderTarget y DepthStencilSurface suman una referencia: se liberan las que se pidieron arriba
            pOldRT.Dispose();
            pOldDS.Dispose();
        }

        public override void Dispose()
        {
            foreach (var m in meshes)
            {
                m.Dispose();
            }
            effect.Dispose();
            g_pRenderTarget.Dispose();
            g_pRenderTarget4Aux.Dispose();
            g_pRenderTarget4.Dispose();
            g_pVBV3D.Dispose();
            g_pDepthStencil.Dispose();
        }
    }
}