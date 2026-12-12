using Microsoft.DirectX.Direct3D;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Geometry;
using TGC.Core.Mathematica;
using TGC.Core.Shaders;
using TGC.Core.Textures;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;

namespace TGC.Examples.Lights
{
    /// <summary>
    ///     Ejemplo EjemploBumpMapping:
    ///     Unidades Involucradas:
    ///     # Unidad 4 - Texturas e Iluminacion - Iluminacion dinamica
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Lights/EjemploPointLight"
    ///     Muestra como dibujar un mesh con efecto de BumpMapping, utilizando iluminacion dinamica con una luz PointLight
    ///     BumpMapping no usa la normal de cada vertice para iluminar, sino que utiliza una textura auxiliar denominada
    ///     NormalMap.
    ///     El NormalMap es una textura que cada pixel RGB corresponde a un vector normal (XYZ)
    ///     Crear un buen NormalMap para un mesh es una tarea de diseno. Existen herramientas para generar automaticamente un
    ///     NormalMap a partir de una textura. Ejemplo: http://sourceforge.net/projects/ssbumpgenerator/
    ///     Pero no se logra el mismo resultado que con una textura hecha por un artista.
    ///     Autor: Matias Leone, Leandro Barbagallo
    /// </summary>
    public class EjemploBumpMapping : TGCExampleViewer
    {
        private TGCFloatModifier bumpinessModifier;
        private TGCVertex3fModifier lightPosModifier;
        private TGCColorModifier lightColorModifier;
        private TGCFloatModifier lightIntensityModifier;
        private TGCFloatModifier lightAttenuationModifier;
        private TGCFloatModifier specularExModifier;
        private TGCBooleanModifier showNormalsModifier;
        private TGCBooleanModifier showTangentsModifier;
        private TGCBooleanModifier showBinormalsModifier;
        private TGCColorModifier mEmissiveModifier;
        private TGCColorModifier mAmbientModifier;
        private TGCColorModifier mDiffuseModifier;
        private TGCColorModifier mSpecularModifier;

        private List<TgcArrow> binormals;
        private Effect effect;
        private TGCBox lightMesh;
        private List<TgcMeshBumpMapping> meshes;
        private TGCTexture normalMap;
        private List<TgcArrow> normals;
        private List<TgcArrow> tangents;

        public EjemploBumpMapping(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Lights";
            Name = "Bump Mapping";
            Description = "Efecto de Bump Mapping utilizando una textura de NormalMap en TangentSpace.";
        }

        public override void Init()
        {
            //Crear 3 paredes y un piso con textura comun y textura de normalMap
            var diffuseMap = TGCTexture.CreateTexture(MediaDir + "Texturas//BM_DiffuseMap_pared.jpg");
            normalMap = TGCTexture.CreateTexture(MediaDir + "Texturas//BM_NormalMap.jpg");
            TGCTexture[] normalMapArray = { normalMap };

            var paredSur = TGCBox.fromExtremes(new TGCVector3(-200, 0, -210), new TGCVector3(200, 100, -200), diffuseMap);
            paredSur.Transform = TGCMatrix.Translation(paredSur.Position);

            var paredOeste = TGCBox.fromExtremes(new TGCVector3(-210, 0, -200), new TGCVector3(-200, 100, 200), diffuseMap);
            paredOeste.Transform = TGCMatrix.Translation(paredOeste.Position);

            var paredEste = TGCBox.fromExtremes(new TGCVector3(200, 0, -200), new TGCVector3(210, 100, 200), diffuseMap);
            paredEste.Transform = TGCMatrix.Translation(paredEste.Position);

            var piso = TGCBox.fromExtremes(new TGCVector3(-200, -1, -200), new TGCVector3(200, 0, 200), diffuseMap);
            piso.Transform = TGCMatrix.Translation(piso.Position);

            //Convertir TgcBox a TgcMesh
            var m1 = paredSur.ToMesh("paredSur");
            var m2 = paredOeste.ToMesh("paredOeste");
            var m3 = paredEste.ToMesh("paredEste");
            var m4 = piso.ToMesh("piso");

            //Convertir TgcMesh a TgcMeshBumpMapping
            meshes = new List<TgcMeshBumpMapping>();
            meshes.Add(TgcMeshBumpMapping.fromTgcMesh(m1, normalMapArray));
            meshes.Add(TgcMeshBumpMapping.fromTgcMesh(m2, normalMapArray));
            meshes.Add(TgcMeshBumpMapping.fromTgcMesh(m3, normalMapArray));
            meshes.Add(TgcMeshBumpMapping.fromTgcMesh(m4, normalMapArray));

            //Borrar TgcMesh y TgcBox, ya no se usan
            paredSur.Dispose();
            paredOeste.Dispose();
            paredEste.Dispose();
            piso.Dispose();
            m1.Dispose();
            m2.Dispose();
            m3.Dispose();
            m4.Dispose();

            //Crear flechas de debug
            tangents = new List<TgcArrow>();
            normals = new List<TgcArrow>();
            binormals = new List<TgcArrow>();
            foreach (var mesh in meshes)
            {
                loadDebugArrows(mesh);
            }

            //Camara en 1ra persona
            Camera = new TgcFpsCamera(new TGCVector3(0, 50, 100), Input);

            //Cargar Shader personalizado de BumpMapping. Solo soporta meshes de tipo DiffuseMap
            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "BumpMapping.fx");

            //Cargar shader en meshes
            foreach (var m in meshes)
            {
                m.Effect = effect;
                m.Technique = "BumpMappingTechnique";
            }

            //Mesh para la luz
            lightMesh = TGCBox.fromSize(new TGCVector3(10, 10, 10), Color.Red);

            bumpinessModifier = AddFloat("bumpiness", 0, 1, 1f);
            lightPosModifier = AddVertex3f("lightPos", new TGCVector3(-200, 0, -200), new TGCVector3(200, 100, 200), new TGCVector3(0, 80, 0));
            lightColorModifier = AddColor("lightColor", Color.White);
            lightIntensityModifier = AddFloat("lightIntensity", 0, 150, 20);
            lightAttenuationModifier = AddFloat("lightAttenuation", 0.1f, 2, 0.3f);
            specularExModifier = AddFloat("specularEx", 0, 20, 9f);
            showNormalsModifier = AddBoolean("showNormals", "showNormals", false);
            showTangentsModifier = AddBoolean("showTangents", "showTangents", false);
            showBinormalsModifier = AddBoolean("showBinormals", "showBinormals", false);

            mEmissiveModifier = AddColor("mEmissive", Color.Black);
            mAmbientModifier = AddColor("mAmbient", Color.White);
            mDiffuseModifier = AddColor("mDiffuse", Color.White);
            mSpecularModifier = AddColor("mSpecular", Color.White);
        }

        public override void Update()
        {
            //Actualizar posicion de la luz
            lightMesh.Position = lightPosModifier.Value;
            lightMesh.Transform = TGCMatrix.Translation(lightMesh.Position);
        }

        /// <summary>
        ///     Crear flechas de debug para normales, tangentes y binormales
        /// </summary>
        private void loadDebugArrows(TgcMeshBumpMapping mesh)
        {
            //Obtener vertexBuffer
            var vertexBuffer = (TgcMeshBumpMapping.BumpMappingVertex[])mesh.D3dMesh.LockVertexBuffer(
                typeof(TgcMeshBumpMapping.BumpMappingVertex), LockFlags.ReadOnly, mesh.D3dMesh.NumberVertices);
            mesh.D3dMesh.UnlockVertexBuffer();

            for (var i = 0; i < vertexBuffer.Length; i++)
            {
                var v = vertexBuffer[i];
                normals.Add(TgcArrow.fromDirection(v.Position, v.Normal * 50, Color.Blue, Color.Yellow, 0.5f, new TGCVector2(2f, 4f)));
                tangents.Add(TgcArrow.fromDirection(v.Position, v.Tangent * 50, Color.Red, Color.Yellow, 0.5f, new TGCVector2(2f, 4f)));
                binormals.Add(TgcArrow.fromDirection(v.Position, v.Binormal * 50, Color.Green, Color.Yellow, 0.5f, new TGCVector2(2f, 4f)));
            }
        }

        public override void Render()
        {
            PreRender();

            var eyePosition = Camera.Position;

            //Renderizar meshes
            foreach (var mesh in meshes)
            {
                //Cargar variables shader de la luz
                mesh.Effect.SetValue("lightColor", ColorValue.FromColor(lightColorModifier.Value));
                mesh.Effect.SetValue("lightPosition", TGCVector3.TGCVector3ToFloat4Array(lightMesh.Position));
                mesh.Effect.SetValue("eyePosition", TGCVector3.TGCVector3ToFloat4Array(eyePosition));
                mesh.Effect.SetValue("lightIntensity", lightIntensityModifier.Value);
                mesh.Effect.SetValue("lightAttenuation", lightAttenuationModifier.Value);
                mesh.Effect.SetValue("bumpiness", bumpinessModifier.Value);

                //Material
                mesh.Effect.SetValue("materialEmissiveColor", ColorValue.FromColor(mEmissiveModifier.Value));
                mesh.Effect.SetValue("materialAmbientColor", ColorValue.FromColor(mAmbientModifier.Value));
                mesh.Effect.SetValue("materialDiffuseColor", ColorValue.FromColor(mDiffuseModifier.Value));
                mesh.Effect.SetValue("materialSpecularColor", ColorValue.FromColor(mSpecularModifier.Value));
                mesh.Effect.SetValue("materialSpecularExp", specularExModifier.Value);

                //Renderizar modelo
                mesh.Render();
            }

            //Renderizar mesh de luz
            lightMesh.Render();

            //Dibujar flechas de debug
            var showNormals = showNormalsModifier.Value;
            var showTangents = showTangentsModifier.Value;
            var showBinormals = showBinormalsModifier.Value;
            for (var i = 0; i < normals.Count; i++)
            {
                if (showNormals)
                {
                    normals[i].Render();
                }
                if (showTangents)
                {
                    tangents[i].Render();
                }
                if (showBinormals)
                {
                    binormals[i].Render();
                }
            }

            PostRender();
        }

        public override void Dispose()
        {
            effect.Dispose();
            foreach (var m in meshes)
            {
                m.Dispose();
            }
            for (var i = 0; i < normals.Count; i++)
            {
                normals[i].Dispose();
                tangents[i].Dispose();
                binormals[i].Dispose();
            }
            lightMesh.Dispose();
            //Los TgcMeshBumpMapping comparten el normal map y no lo liberan
            normalMap.Dispose();
        }
    }
}
