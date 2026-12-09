using SharpDX.Direct3D9;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Geometry;
using TGC.Core.Interpolation;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Core.Shaders;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;
using TGC.Core.Direct3D;
using SharpDX;
using Color = System.Drawing.Color;

namespace TGC.Examples.Lights
{
    /// <summary>
    ///     Ejemplo EjemploMultiDiffuseLights:
    ///     Unidades Involucradas:
    ///     # Unidad 4 - Texturas e Iluminacion - Iluminacion dinamica
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Lights/EjemploMultipleLights".
    ///     Muestra como aplicar iluminacion dinamica con PhongShading por pixel en un Pixel Shader.
    ///     Utiliza varias luces para un mismo objeto, en una misma pasada de Shaders.
    ///     Solo calcula el componente Diffuse, para acelerar los circulos.
    ///     Las luces poseen atenuacion por la distancia.
    ///     Autor: Matias Leone, Leandro Barbagallo
    /// </summary>
    public class EjemploMultiDiffuseLights : TGCExampleViewer
    {
        private TGCBooleanModifier lightEnableModifier;
        private TGCBooleanModifier lightMoveModifier;
        private TGCFloatModifier lightIntensityModifier;
        private TGCFloatModifier lightAttenuationModifier;
        private TGCColorModifier mEmissiveModifier;
        private TGCColorModifier mDiffuseModifier;

        private Effect effect;
        private InterpoladorVaiven interp;
        private TGCBox[] lightMeshes;
        private TGCVector3[] origLightPos;
        private TgcScene scene;

        public EjemploMultiDiffuseLights(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Pixel Shaders";
            Name = "Multiple Diffuse Lights";
            Description = "Iluminacion dinamicas con 4 luces Diffuse a la vez para un mismo mesh.";
        }

        public override void Init()
        {
            //Cargar escenario
            var loader = new TgcSceneLoader();
            scene = loader.loadSceneFromFile(MediaDir + "MeshCreator\\Scenes\\Deposito\\Deposito-TgcScene.xml");

            //Camara en 1ra persona
            Camera = new TgcFpsCamera(new TGCVector3(260f, 170f, 390f), 400f, 300f, Input);

            //Cargar Shader personalizado de MultiDiffuseLights
            /*
             * Cargar Shader personalizado de MultiDiffuseLights
             * Este Shader solo soporta TgcMesh con RenderType DIFFUSE_MAP (que son las unicas utilizadas en este ejemplo)
             * El shader toma 4 luces a la vez para iluminar un mesh.
             * Pero como hacer 4 veces los calculos en el shader es costoso, de cada luz solo calcula el componente Diffuse.
             */
            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "MultiDiffuseLights.fx");

            //Crear 4 mesh para representar las 4 para la luces. Las ubicamos en distintas posiciones del escenario, cada una con un color distinto.
            lightMeshes = new TGCBox[4];
            origLightPos = new TGCVector3[lightMeshes.Length];
            var c = new Color[4] { Color.Red, Color.Blue, Color.Green, Color.Yellow };

            for (var i = 0; i < lightMeshes.Length; i++)
            {
                var co = c[i % c.Length];
                lightMeshes[i] = TGCBox.fromSize(new TGCVector3(10, 10, 10), co);
                origLightPos[i] = new TGCVector3(-40, 20 + i * 20, 400);
            }

            //Modifiers
            lightEnableModifier = AddBoolean("lightEnable", "lightEnable", true);
            lightMoveModifier = AddBoolean("lightMove", "lightMove", true);
            lightIntensityModifier = AddFloat("lightIntensity", 0, 150, 38);
            lightAttenuationModifier = AddFloat("lightAttenuation", 0.1f, 2, 0.15f);

            mEmissiveModifier = AddColor("mEmissive", Color.Black);
            mDiffuseModifier = AddColor("mDiffuse", Color.White);

            //Interpolador para mover las luces de un lado para el otro
            interp = new InterpoladorVaiven();
            interp.Min = -200f;
            interp.Max = 200f;
            interp.Speed = 100f;
            interp.Current = 0f;
        }

        public override void Update()
        {
            //  Se debe escribir toda la lógica de computo del modelo, así como también verificar entradas del usuario y reacciones ante ellas.
        }

        public override void Render()
        {
            PreRender();

            //Habilitar luz
            var lightEnable = lightEnableModifier.Value;
            Effect currentShader;
            string currentTechnique;
            if (lightEnable)
            {
                //Shader personalizado de iluminacion
                currentShader = effect;
                currentTechnique = "MultiDiffuseLightsTechnique";
            }
            else
            {
                //Sin luz: Restaurar shader default
                currentShader = TGCShaders.Instance.TgcMeshShader;
                currentTechnique = TGCShaders.Instance.GetTGCMeshTechnique(TgcMesh.MeshRenderType.DIFFUSE_MAP);
            }

            //Aplicar a cada mesh el shader actual
            foreach (var mesh in scene.Meshes)
            {
                mesh.Effect = currentShader;
                mesh.Technique = currentTechnique;
            }

            //Configurar los valores de cada luz
            var move = new TGCVector3(0, 0, lightMoveModifier.Value ? interp.update(ElapsedTime) : 0);
            var lightColors = new Color4[lightMeshes.Length];
            var pointLightPositions = new TGCVector4[lightMeshes.Length];
            var pointLightIntensity = new float[lightMeshes.Length];
            var pointLightAttenuation = new float[lightMeshes.Length];
            for (var i = 0; i < lightMeshes.Length; i++)
            {
                var lightMesh = lightMeshes[i];
                lightMesh.Position = origLightPos[i] + TGCVector3.Scale(move, i + 1);
                lightMesh.Transform = TGCMatrix.Translation(lightMesh.Position);

                lightColors[i] = lightMesh.Color.ToColor4();
                pointLightPositions[i] = TGCVector3.TGCVector3ToTGCVector4(lightMesh.Position);
                pointLightIntensity[i] = lightIntensityModifier.Value;
                pointLightAttenuation[i] = lightAttenuationModifier.Value;
            }

            //Renderizar meshes
            foreach (var mesh in scene.Meshes)
            {
                mesh.UpdateMeshTransform();
                if (lightEnable)
                {
                    //Cargar variables de shader
                    mesh.Effect.SetVectorArray("lightColor", lightColors);
                    mesh.Effect.SetVectorArray("lightPosition", TGCVector4.TGCVector4ArrayToVector4Array(pointLightPositions));
                    mesh.Effect.SetValue("lightIntensity", pointLightIntensity);
                    mesh.Effect.SetValue("lightAttenuation", pointLightAttenuation);
                    mesh.Effect.SetVector("materialEmissiveColor", mEmissiveModifier.Value.ToColor4());
                    mesh.Effect.SetVector("materialDiffuseColor", mDiffuseModifier.Value.ToColor4());
                }

                //Renderizar modelo
                mesh.Render();
            }

            //Renderizar meshes de luz
            for (var i = 0; i < lightMeshes.Length; i++)
            {
                var lightMesh = lightMeshes[i];
                lightMesh.Render();
            }

            PostRender();
        }

        public override void Dispose()
        {
            scene.DisposeAll();
            effect.Dispose();
            for (var i = 0; i < lightMeshes.Length; i++)
            {
                var lightMesh = lightMeshes[i];
                lightMesh.Dispose();
            }
        }
    }
}