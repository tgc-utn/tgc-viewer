using SharpDX.Direct3D9;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Geometry;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Core.Shaders;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;

namespace TGC.Examples.Lights
{
    /// <summary>
    ///     Ejemplo EjemploHDR:
    ///     Unidades Involucradas:
    ///     # Unidad 4 - Texturas e Iluminacion - Iluminacion dinamica
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Lights/EjemploPointLight" y "Post Process Shaders/Gaussian Blur"
    ///     La escena se dibuja a un render target de punto flotante, asi la luz puede valer mas de 1.
    ///     Despues se calcula en GPU la luminance promedio de la escena (con varias pasadas de downsampling),
    ///     se queda con los pixels mas brillantes (bright-pass), los borronea para el bloom y en el render final
    ///     hace tone mapping: lleva la imagen al rango 0-1 segun la luminance promedio.
    ///     Autor: Matias Leone, Leandro Barbagallo
    /// </summary>
    public class EjemploHDR : TGCExampleViewer
    {
        private const int NUM_LUMINANCE_TEXTURES = 4;

        private TGCBooleanModifier toneMappingModifier;
        private TGCFloatModifier lightIntensityModifier;
        private TGCFloatModifier middleGrayModifier;
        private TGCVertex3fModifier lightPosModifier;

        private Texture bloomRT;
        private Texture bloomTempRT;
        private Texture brightPassRT;
        private Surface depthStencil;
        private Effect effect;
        private TGCBox lightMesh;
        private Texture[] luminanceRTs;
        private List<TgcMesh> meshes;
        private Texture scaledSceneRT;
        private Texture sceneRT;
        private TGCScreenQuad screenQuad;

        public EjemploHDR(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Lights";
            Name = "HDR";
            Description = "Iluminacion HDR: la escena se dibuja en punto flotante y se le aplica bloom y tone mapping segun la luminance promedio.";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;

            //Creamos un FullScreen Quad
            screenQuad = new TGCScreenQuad();

            //Crear RT con formato de floating point en vez del tipico formato de enteros
            var backBufferWidth = D3DDevice.Instance.PresentationParameters.BackBufferWidth;
            var backBufferHeight = D3DDevice.Instance.PresentationParameters.BackBufferHeight;
            sceneRT = new Texture(d3dDevice, backBufferWidth, backBufferHeight, 1, Usage.RenderTarget, Format.A16B16G16R16F, Pool.Default);

            //Depth stencil sin multisampling para dibujar a los render targets (el de la pantalla puede tener multisampling)
            depthStencil = d3dDevice.CreateDepthStencilSurface(backBufferWidth, backBufferHeight, Format.D24S8, MultisampleType.None, 0, true);

            //Crear RT para escalar sceneRT a un tamano menor, de 1/4 x 1/4 (y divisible por 8 para facilitar los calculos de sampleo)
            var cropWidth = (backBufferWidth - backBufferWidth % 8) / 4;
            var cropHeight = (backBufferHeight - backBufferHeight % 8) / 4;
            scaledSceneRT = new Texture(d3dDevice, cropWidth, cropHeight, 1, Usage.RenderTarget, Format.A16B16G16R16F, Pool.Default);

            //Crear RT para el bright-pass filter, de igual tamano que scaledSceneRT (formato comun)
            brightPassRT = new Texture(d3dDevice, cropWidth, cropHeight, 1, Usage.RenderTarget, Format.A8R8G8B8, Pool.Default);

            //Crear RT para el efecto bloom (formato comun). Son dos por la doble pasada del filtro gaussiano
            bloomRT = new Texture(d3dDevice, cropWidth, cropHeight, 1, Usage.RenderTarget, Format.A8R8G8B8, Pool.Default);
            bloomTempRT = new Texture(d3dDevice, cropWidth, cropHeight, 1, Usage.RenderTarget, Format.A8R8G8B8, Pool.Default);

            //Crear un RT por cada paso de downsampling necesario para obtener el average luminance (un solo canal de 16 bits)
            //Tamanos: 1x1, 4x4, 16x16 y 64x64
            luminanceRTs = new Texture[NUM_LUMINANCE_TEXTURES];
            for (var i = 0; i < luminanceRTs.Length; i++)
            {
                var iSampleLen = 1 << (2 * i);
                luminanceRTs[i] = new Texture(d3dDevice, iSampleLen, iSampleLen, 1, Usage.RenderTarget, Format.R16F, Pool.Default);
            }

            //Cargar shader con efectos de Post-Procesado
            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "HDR.fx");

            //Cargamos un escenario
            var loader = new TgcSceneLoader();
            var scene = loader.loadSceneFromFile(MediaDir + "MeshCreator\\Scenes\\Deposito\\Deposito-TgcScene.xml");
            meshes = scene.Meshes;

            //Aplicar a cada mesh el shader de luz custom
            foreach (var mesh in meshes)
            {
                mesh.Effect = effect;
                mesh.Technique = "LightPass";
            }

            //Mesh para la luz
            lightMesh = TGCBox.fromSize(new TGCVector3(10, 10, 10), Color.Red);
            lightMesh.Effect = effect;
            lightMesh.Technique = "DrawLightSource";

            //Camara en 1ra persona
            Camera = new TgcFpsCamera(new TGCVector3(-20, 80, 450), 400f, 300f, Input);

            //Modifiers de la luz
            toneMappingModifier = AddBoolean("toneMapping", "toneMapping", true);
            lightIntensityModifier = AddFloat("lightIntensity", 0, 100, 5);
            middleGrayModifier = AddFloat("middleGray", 0.1f, 1, 0.72f);
            lightPosModifier = AddVertex3f("lightPos", new TGCVector3(-400, -200, -400), new TGCVector3(400, 300, 500), new TGCVector3(60, 35, 250));
        }

        public override void Update()
        {
            //Actualizar posicion de la luz
            lightMesh.Position = lightPosModifier.Value;
            lightMesh.Transform = TGCMatrix.Translation(lightMesh.Position);
        }

        public override void Render()
        {
            var d3dDevice = D3DDevice.Instance.Device;
            ClearTextures();

            //Guardar RT y depth stencil originales, y usar el depth stencil sin multisampling
            var pOldRT = d3dDevice.GetRenderTarget(0);
            var pOldDS = d3dDevice.DepthStencilSurface;
            d3dDevice.DepthStencilSurface = depthStencil;

            //Dibujamos la escena al RT en floating point
            drawSceneToRenderTarget(d3dDevice);

            //Generar version reducida de la imagen original de la escena
            scaleScene(d3dDevice);

            //Buscar luminance promedio de la escena
            findAverageLuminance(d3dDevice);

            //Hacer bright-pass para quedarse con los pixels mas luminosos
            brightPass(d3dDevice);

            //Hacer blur de bright-pass para generar efecto de bloom
            bloomPass(d3dDevice);

            //Final render
            d3dDevice.DepthStencilSurface = pOldDS;
            finalRender(d3dDevice, pOldRT);

            d3dDevice.BeginScene();
            RenderAxis();
            RenderFPS();
            d3dDevice.EndScene();
            d3dDevice.Present();

            //GetRenderTarget y DepthStencilSurface suman una referencia: se liberan las que se pidieron arriba
            pOldRT.Dispose();
            pOldDS.Dispose();
        }

        /// <summary>
        ///     Dibujamos toda la escena pero en vez de a la pantalla, la dibujamos al Render Target con floating point.
        ///     De esa forma todos los calculos de iluminacion que superen 1.0 no son clampeados
        /// </summary>
        private void drawSceneToRenderTarget(Device d3dDevice)
        {
            var pSurf = sceneRT.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, pSurf);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            //Arrancamos el renderizado
            d3dDevice.BeginScene();

            //Cargar variables shader de la luz (todos los meshes usan el mismo effect)
            effect.SetValue("lightPosition", TGCVector3.TGCVector3ToFloat4Array(lightMesh.Position));
            effect.SetValue("eyePosition", TGCVector3.TGCVector3ToFloat4Array(Camera.Position));
            effect.SetValue("lightIntensity", lightIntensityModifier.Value);

            //Cargar variables de shader de Material
            effect.SetVector("materialAmbientColor", Color.DarkGray.ToColor4());
            effect.SetValue("materialSpecularExp", 9f);

            //Renderizar meshes
            foreach (var mesh in meshes)
            {
                mesh.Render();
            }

            //Renderizar mesh de luz: devuelve el color de la intensidad de la luz, que puede ser mayor a 1
            lightMesh.Render();

            d3dDevice.EndScene();

            pSurf.Dispose();
        }

        /// <summary>
        ///     Generar imagen reducida del RT de HDR original de la escena.
        ///     Lo reducimos a una textura de 1/4 x 1/4 de la original.
        ///     El shader lee 4x4 texels y los promedia
        /// </summary>
        private void scaleScene(Device d3dDevice)
        {
            d3dDevice.BeginScene();

            var backBufferWidth = D3DDevice.Instance.PresentationParameters.BackBufferWidth;
            var backBufferHeight = D3DDevice.Instance.PresentationParameters.BackBufferHeight;
            var sampleOffsets = TGCPostProcessingUtils.computeDownScaleOffsets4x4(backBufferWidth, backBufferHeight);

            effect.Technique = "DownScale4x4";
            effect.SetTexture("texSceneRT", sceneRT);
            effect.SetValue("sampleOffsets", TGCVector2.Vector2ArrayToFloat2Array(sampleOffsets));
            var scaledSceneS = scaledSceneRT.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, scaledSceneS);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);

            d3dDevice.EndScene();

            scaledSceneS.Dispose();
        }

        /// <summary>
        ///     Recorremos toda la imagen de scaledSceneRT y calculamos el promedio de luminance.
        ///     Lo hacemos en GPU, con varias pasadas de downsampling, hasta llegar a una textura de 1x1.
        /// </summary>
        private void findAverageLuminance(Device d3dDevice)
        {
            d3dDevice.BeginScene();

            //Obtener surfaces de todos los luminanceRTs
            var luminanceSurfaces = new Surface[luminanceRTs.Length];
            for (var i = 0; i < luminanceRTs.Length; i++)
            {
                luminanceSurfaces[i] = luminanceRTs[i].GetSurfaceLevel(0);
            }

            var curTexture = luminanceRTs.Length - 1;
            var surfWidth = luminanceSurfaces[curTexture].Description.Width;
            var surfHeight = luminanceSurfaces[curTexture].Description.Height;

            //Calcular los offsets de la primera pasada de downsampling de luminance (3x3)
            var tU = 1.0f / (3.0f * surfWidth);
            var tV = 1.0f / (3.0f * surfHeight);
            var index = 0;
            var sampleOffsets = new TGCVector2[16];
            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    sampleOffsets[index] = new TGCVector2(x * tU, y * tV);
                    index++;
                }
            }

            //Primera pasada de luminance: calculamos el promedio de log(luminance) de 3x3
            effect.Technique = "SampleAvgLuminance_Init";
            effect.SetTexture("texSceneRT", scaledSceneRT);
            effect.SetValue("sampleOffsets", TGCVector2.Vector2ArrayToFloat2Array(sampleOffsets));
            d3dDevice.SetRenderTarget(0, luminanceSurfaces[curTexture]);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);
            curTexture--;

            //Hacer pasadas de downsampling intermedio
            while (curTexture > 0)
            {
                //Calcular offsets de esta pasada de downsampling, segun el tamano de la textura que se lee
                surfWidth = luminanceSurfaces[curTexture + 1].Description.Width;
                surfHeight = luminanceSurfaces[curTexture + 1].Description.Height;
                sampleOffsets = TGCPostProcessingUtils.computeDownScaleOffsets4x4(surfWidth, surfHeight);

                //Hacer downsampling
                effect.Technique = "SampleAvgLuminance_Intermediate";
                effect.SetTexture("texSceneRT", luminanceRTs[curTexture + 1]);
                effect.SetValue("sampleOffsets", TGCVector2.Vector2ArrayToFloat2Array(sampleOffsets));
                d3dDevice.SetRenderTarget(0, luminanceSurfaces[curTexture]);
                d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                screenQuad.Render(effect);
                curTexture--;
            }

            //Hacer downsampling final de 1x1
            surfWidth = luminanceSurfaces[1].Description.Width;
            surfHeight = luminanceSurfaces[1].Description.Height;
            sampleOffsets = TGCPostProcessingUtils.computeDownScaleOffsets4x4(surfWidth, surfHeight);

            //Esta ultima pasada hace un promedio de 4x4 y luego hace exp para quitar el log y obtener el promedio de luminance de toda la escena
            effect.Technique = "SampleAvgLuminance_End";
            effect.SetTexture("texSceneRT", luminanceRTs[1]);
            effect.SetValue("sampleOffsets", TGCVector2.Vector2ArrayToFloat2Array(sampleOffsets));
            d3dDevice.SetRenderTarget(0, luminanceSurfaces[0]);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);

            //Liberar todos los surfaces usados
            for (var i = 0; i < luminanceSurfaces.Length; i++)
            {
                luminanceSurfaces[i].Dispose();
            }

            d3dDevice.EndScene();
        }

        /// <summary>
        ///     Quedarse con los pixels de scaledSceneRT que superan un cierto nivel de brillo
        /// </summary>
        private void brightPass(Device d3dDevice)
        {
            d3dDevice.BeginScene();

            effect.Technique = "BrightPass";
            effect.SetTexture("texSceneRT", scaledSceneRT);
            effect.SetTexture("texLuminanceRT", luminanceRTs[0]);
            effect.SetValue("middleGray", middleGrayModifier.Value);
            var brightPassS = brightPassRT.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, brightPassS);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);

            brightPassS.Dispose();
            d3dDevice.EndScene();
        }

        /// <summary>
        ///     Hacer blur de bright-pass para generar efecto de bloom
        /// </summary>
        private void bloomPass(Device d3dDevice)
        {
            d3dDevice.BeginScene();

            //Gaussian blur horizontal
            TGCVector2[] texCoordOffsets;
            float[] colorWeights;
            var bloomTempS = bloomTempRT.GetSurfaceLevel(0);
            TGCPostProcessingUtils.computeGaussianBlurSampleOffsets15(bloomTempS.Description.Width, 1, 1, true, out texCoordOffsets, out colorWeights);
            effect.Technique = "BloomPass";
            effect.SetTexture("texBloomRT", brightPassRT);
            effect.SetValue("gauss_offsets", TGCVector2.Vector2ArrayToFloat2Array(texCoordOffsets));
            effect.SetValue("gauss_weights", colorWeights);
            d3dDevice.SetRenderTarget(0, bloomTempS);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);

            //Gaussian blur vertical
            TGCPostProcessingUtils.computeGaussianBlurSampleOffsets15(bloomTempS.Description.Height, 1, 1, false, out texCoordOffsets, out colorWeights);
            effect.Technique = "BloomPass";
            effect.SetTexture("texBloomRT", bloomTempRT);
            effect.SetValue("gauss_offsets", TGCVector2.Vector2ArrayToFloat2Array(texCoordOffsets));
            effect.SetValue("gauss_weights", colorWeights);
            var bloomS = bloomRT.GetSurfaceLevel(0);
            d3dDevice.SetRenderTarget(0, bloomS);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            screenQuad.Render(effect);

            bloomTempS.Dispose();
            bloomS.Dispose();

            d3dDevice.EndScene();
        }

        /// <summary>
        ///     Render final donde une todo
        /// </summary>
        private void finalRender(Device d3dDevice, Surface screen)
        {
            effect.Technique = toneMappingModifier.Value ? "FinalRender" : "FinalRenderNoToneMapping";
            effect.SetTexture("texSceneRT", sceneRT);
            effect.SetTexture("texLuminanceRT", luminanceRTs[0]);
            effect.SetTexture("texBloomRT", bloomRT);
            effect.SetValue("middleGray", middleGrayModifier.Value);
            d3dDevice.SetRenderTarget(0, screen);
            d3dDevice.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);

            d3dDevice.BeginScene();
            screenQuad.Render(effect);
            d3dDevice.EndScene();
        }

        public override void Dispose()
        {
            foreach (var m in meshes)
            {
                m.Dispose();
            }
            lightMesh.Dispose();
            effect.Dispose();
            screenQuad.Dispose();
            sceneRT.Dispose();
            depthStencil.Dispose();
            scaledSceneRT.Dispose();
            brightPassRT.Dispose();
            bloomRT.Dispose();
            bloomTempRT.Dispose();
            for (var i = 0; i < luminanceRTs.Length; i++)
            {
                luminanceRTs[i].Dispose();
            }
        }
    }
}
