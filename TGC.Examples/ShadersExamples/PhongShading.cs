using SharpDX.Direct3D9;
using SharpDX.Mathematics.Interop;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Geometry;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Core.Shaders;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;
using Effect = SharpDX.Direct3D9.Effect;

namespace TGC.Examples.ShadersExamples
{
    /// <summary>
    ///     Ejemplo PhongShading:
    ///     Unidades Involucradas:
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Shaders/WorkshopShaders/BasicShader".
    ///     El phongShading es el hola mundo de los shaders
    ///     Aplica el mismo algoritmo de iluminacion standard del directX
    ///     pero por pixel. Es decir que la iluminacion se calcula pixel por pixel
    ///     a diferencia del fixed pipeline, en la cual se calcula solo en los vertices
    ///     y el color del pixel se obtiene interpolando.
    ///     Autor: Mariano Banquiero
    /// </summary>
    public class PhongShading : TGCExampleViewer
    {
        private TGCBooleanModifier viewportsModifier;
        private TGCVertex3fModifier lightPositionModifier;
        private TGCFloatModifier ambientModifier;
        private TGCFloatModifier diffuseModifier;
        private TGCFloatModifier specularModifier;
        private TGCFloatModifier specularPowerModifier;

        private Effect effect;
        private TGCBox lightBox;
        private TgcMesh mesh;
        private string MyMediaDir;
        private string MyShaderDir;
        private TgcScene scene;
        private RawViewport View1, View2, View3, ViewF;
        private Light light;

        public PhongShading(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Pixel Shaders";
            Name = "Phong Shading Custom con ViewPorts";
            Description = "Ejemplo trivial de iluminación por Pixel. [BARRA] -> Cambia de vista única a 3 vistas";
        }

        public override void Init()
        {
            MyMediaDir = MediaDir + "WorkshopShaders\\";
            MyShaderDir = ShadersDir + "WorkshopShaders\\";

            //Crear loader
            var loader = new TgcSceneLoader();

            // Cargo la escena del cornell box.
            scene = loader.loadSceneFromFile(MyMediaDir + "cornell_box\\cornell_box-TgcScene.xml");

            mesh = scene.Meshes[0];

            //Cargar Shader personalizado
            effect = TGCShaders.Instance.LoadEffect(MyShaderDir + "PhongShading.fx");

            // Pasos standard:
            // le asigno el efecto a la malla
            mesh.Effect = effect;
            mesh.Technique = "DefaultTechnique";

            viewportsModifier = AddBoolean("viewports", "See Viewports", false);
            lightPositionModifier = AddVertex3f("LightPosition", new TGCVector3(-100, -100, -100), new TGCVector3(100, 100, 100), new TGCVector3(0, 40, 0));
            ambientModifier = AddFloat("Ambient", 0, 1, 0.5f);
            diffuseModifier = AddFloat("Diffuse", 0, 1, 0.6f);
            specularModifier = AddFloat("Specular", 0, 1, 0.5f);
            specularPowerModifier = AddFloat("SpecularPower", 1, 100, 16);

            //Crear caja para indicar ubicacion de la luz
            lightBox = TGCBox.fromSize(new TGCVector3(5, 5, 5), Color.Yellow);

            // Creo 3 viewport, para mostrar una comparativa entre los metodos de iluminacion

            Camera = new TgcRotationalCamera(new TGCVector3(20, 20, 0), 200, Input);

            View1 = new RawViewport();
            View1.X = 0;
            View1.Y = 0;
            View1.Width = 400;
            View1.Height = 250;
            View1.MinDepth = 0;
            View1.MaxDepth = 1;

            View2 = new RawViewport();
            View2.X = 0;
            View2.Y = 250;
            View2.Width = 400;
            View2.Height = 250;
            View2.MinDepth = 0;
            View2.MaxDepth = 1;

            View3 = new RawViewport();
            View3.X = 400;
            View3.Y = 0;
            View3.Width = 400;
            View3.Height = 250;
            View3.MinDepth = 0;
            View3.MaxDepth = 1;

            ViewF = D3DDevice.Instance.Device.Viewport;

            // Creo la luz para el fixed pipeline
            light = new Light();
            light.Type = LightType.Point;
            light.Diffuse = Color.FromArgb(255, 255, 255, 255).ToColor4();
            light.Specular = Color.FromArgb(255, 255, 255, 255).ToColor4();
            light.Attenuation0 = 0.0f;
            light.Range = 50000.0f;
            D3DDevice.Instance.Device.EnableLight(0, true);
        }

        public override void Update()
        {
            //  Se debe escribir toda la lógica de computo del modelo, así como también verificar entradas del usuario y reacciones ante ellas.
        }

        public override void Render()
        {
            ClearTextures();

            D3DDevice.Instance.Device.BeginScene();

            var lightPosition = lightPositionModifier.Value;

            //Cargar variables de shader
            effect.SetValue("fvLightPosition", TGCVector3.TGCVector3ToFloat3Array(lightPosition));
            effect.SetValue("fvEyePosition", TGCVector3.TGCVector3ToFloat3Array(Camera.Position));
            effect.SetValue("k_la", ambientModifier.Value);
            effect.SetValue("k_ld", diffuseModifier.Value);
            effect.SetValue("k_ls", specularModifier.Value);
            effect.SetValue("fSpecularPower", specularPowerModifier.Value);

            //Mover mesh que representa la luz
            lightBox.Position = lightPosition;
            lightBox.Transform = TGCMatrix.Translation(lightBox.Position);

            if (!viewportsModifier.Value)
            {
                // solo una vista
                D3DDevice.Instance.Device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                D3DDevice.Instance.Device.Viewport = ViewF;
                foreach (var m in scene.Meshes)
                {
                    m.Effect = effect;
                    m.Technique = "DefaultTechnique";
                    m.UpdateMeshTransform();
                    m.Render();
                }
                lightBox.Render();
            }
            else
            {
                // 3 vistas:
                // 1- vista: usando el shader
                D3DDevice.Instance.Device.Viewport = View1;
                D3DDevice.Instance.Device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                foreach (var m in scene.Meshes)
                {
                    m.Effect = effect;
                    m.Technique = "DefaultTechnique";
                    m.UpdateMeshTransform();
                    m.Render();
                }
                lightBox.Render();

                // 2- vista: fixed pipeline con iluminacion dinamica
                D3DDevice.Instance.Device.Viewport = View2;
                D3DDevice.Instance.Device.SetRenderState(RenderState.Lighting, true);
                D3DDevice.Instance.Device.SetRenderState(RenderState.SpecularEnable, true);
                light.Position = (SharpDX.Vector3)lightPosition;
                D3DDevice.Instance.Device.SetLight(0, ref light);

                D3DDevice.Instance.Device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                foreach (var m in scene.Meshes)
                {
                    m.Effect = TGCShaders.Instance.TgcMeshShader;
                    m.RenderType = TgcMesh.MeshRenderType.DIFFUSE_MAP;
                    m.Technique = TGCShaders.Instance.GetTGCMeshTechnique(m.RenderType);
                    m.UpdateMeshTransform();
                    m.Render();
                }

                lightBox.Render();

                // 3- vista: fixed pipeline con iluminacion estatica
                D3DDevice.Instance.Device.Viewport = View3;
                D3DDevice.Instance.Device.SetRenderState(RenderState.Lighting, false);
                D3DDevice.Instance.Device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
                foreach (var m in scene.Meshes)
                {
                    m.Effect = TGCShaders.Instance.TgcMeshShader;
                    m.RenderType = TgcMesh.MeshRenderType.DIFFUSE_MAP;
                    m.Technique = TGCShaders.Instance.GetTGCMeshTechnique(m.RenderType);
                    m.UpdateMeshTransform();
                    m.Render();
                }

                lightBox.Render();
            }
            RenderFPS();
            RenderAxis();
            D3DDevice.Instance.Device.EndScene();
            D3DDevice.Instance.Device.Present();
        }

        public override void Dispose()
        {
            effect.Dispose();
            scene.DisposeAll();
            lightBox.Dispose();

            D3DDevice.Instance.Device.Viewport = ViewF;
        }
    }
}