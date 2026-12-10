using SharpDX.Direct3D9;
using System.Collections.Generic;
using TGC.Core.BoundingVolumes;
using TGC.Core.Collision;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Core.Textures;

namespace TGC.Examples.Quake3Loader
{
    /// <summary>
    ///     Herramienta para renderizar un escenario BSP de Quake 3
    ///     Autor: Martin Giachetti
    /// </summary>
    public class BspMap
    {
        private readonly List<int> clusterVis;

        //Variables para visibilidad de clusters
        private int antCluster;

        private TGCMatrix mViewProj;
        private float time;

        public BspMap()
        {
            Meshes = new List<TgcMesh>();
            Data = new BspMapData();
            CollisionManager = new BspCollisionManager(this);

            antCluster = -2;
            clusterVis = new List<int>();
        }

        /// <summary>
        ///     Meshes de TGC que conforman el escenario
        /// </summary>
        public List<TgcMesh> Meshes { get; private set; }

        /// <summary>
        ///     BSP Data
        /// </summary>
        public BspMapData Data { get; private set; }

        /// <summary>
        ///     Utilidad para colisiones en el escenario BSP
        /// </summary>
        public BspCollisionManager CollisionManager { get; }

        /// <summary>
        ///     Configigurar visibilidad inicial de meshes
        /// </summary>
        public void initVisibility()
        {
            //Deshabilitar todas
            foreach (var mesh in Meshes)
            {
                if (mesh != null)
                {
                    mesh.Enabled = false;
                }
            }
        }

        /// <summary>
        ///     Renderizar escenario BSP utilizando matriz PVS para descartar clusters no visibles
        /// </summary>
        /// <param name="camPos">Posición actual de la camara</param>
        public void render(TGCVector3 camPos, TgcFrustum frustum, float elapsedTime)
        {
            time += elapsedTime;

            //Obtener leaf actual
            var actualLeaf = FindLeaf(camPos);

            //Obtener clusters visibles segun PVS
            var actualCluster = Data.leafs[actualLeaf].cluster;
            if (actualCluster != antCluster)
            {
                antCluster = actualCluster;
                clusterVis.Clear();
                for (var i = 0; i < Data.leafs.Length; i++)
                {
                    if (isClusterVisible(actualCluster, Data.leafs[i].cluster))
                        clusterVis.Add(i);
                }
            }

            //Actualizar volumen del Frustum con nuevos valores de camara;
            //TODO: esto creo que ya lo hace solo el example en el preupdate.
            frustum.updateVolume(TGCMatrix.FromMatrix(D3DDevice.Instance.Device.GetTransform(TransformState.View)), TGCMatrix.FromMatrix(D3DDevice.Instance.Device.GetTransform(TransformState.Projection)));

            foreach (var nleaf in clusterVis)
            {
                //Frustum Culling con el AABB del cluster
                var result = TgcCollisionUtils.classifyFrustumAABB(frustum, Data.leafs[nleaf].boundingBox);
                if (result == TgcCollisionUtils.FrustumResult.OUTSIDE)
                    continue;

                //Habilitar meshes de este leaf
                var currentLeaf = Data.leafs[nleaf];
                for (var i = currentLeaf.firstLeafSurface;
                    i < currentLeaf.firstLeafSurface + currentLeaf.numLeafSurfaces;
                    i++)
                {
                    var iMesh = Data.leafSurfaces[i];
                    var mesh = Meshes[iMesh];
                    if (mesh != null)
                    {
                        Meshes[iMesh].Enabled = true;
                    }
                }
            }

            //TODO: No deberia manipular Matrix de DX.
            //Renderizar meshes visibles
            mViewProj = TGCMatrix.FromMatrix(((SharpDX.Matrix)D3DDevice.Instance.Device.GetTransform(TransformState.View)) * D3DDevice.Instance.Device.GetTransform(TransformState.Projection));
            for (var i = 0; i < Meshes.Count; i++)
            {
                //Ignonar si no está habilitada
                var mesh = Meshes[i];
                if (mesh == null || !mesh.Enabled)
                {
                    continue;
                }

                var shader = Data.shaderXSurface[i];

                //Renderizado con shaders
                //TODO: Mejorar el renderizado de shaders. Por ahora esta deshabilitado
                if (shader != null && shader.Stages.Count > 0)
                {
                    renderShaderMesh(mesh, shader);
                }
                //Renderizado normal
                else
                {
                    //Render
                    mesh.Render();

                    //deshabilitar para la proxima vuelta
                    mesh.Enabled = false;
                }
            }
        }

        //private bool first = true;

        /// <summary>
        ///     Ejecuta el shader original de formato propio de Quake 3 convertido a una version similar de HLSL en DirectX.
        ///     Estado experimental. Desabilitado por el momento.
        /// </summary>
        private void renderShaderMesh(TgcMesh mesh, QShaderData shader)
        {
            // if ((shader.Stages[0].HasBlendFunc) ^ (pass == 1))
            // {
            //tiene es opaco se tiene que renderizar en la primer pasada
            //tiene alpha blending se tiene que renderizar en la segunda pasada
            //    return;
            //}

            var fx = shader.Fx;
            fx.Technique = "tec0";
            fx.SetMatrix("g_mWorld", TGCMatrix.Identity);
            fx.SetMatrix("g_mViewProj", mViewProj);
            fx.SetValue("g_time", time);

            TGCTexture originalTexture = null;

            if (mesh.DiffuseMaps != null)
                originalTexture = mesh.DiffuseMaps[0];

            fx.Begin(FX.None);

            for (var j = 0; j < shader.Stages.Count; j++)
            {
                fx.BeginPass(j);
                if (shader.Stages[j].Textures.Count > 0)
                {
                    mesh.DiffuseMaps[0] = shader.Stages[j].Textures[0];
                }

                //mesh.Render();
                D3DDevice.Instance.Device.SetTexture(0, mesh.DiffuseMaps[0].D3DTexture);
                if (mesh.LightMap != null)
                    D3DDevice.Instance.Device.SetTexture(1, mesh.LightMap.D3DTexture);
                else
                    D3DDevice.Instance.Device.SetTexture(1, null);

                mesh.D3dMesh.DrawSubset(0);

                fx.EndPass();
            }

            fx.End();

            if (mesh.DiffuseMaps != null)
                mesh.DiffuseMaps[0] = originalTexture;
        }

        /// <summary>
        ///     Encontrar la hoja actual del arbol BP
        /// </summary>
        private int FindLeaf(TGCVector3 pos)
        {
            var index = 0;

            while (index >= 0)
            {
                var node = Data.nodes[index];
                var plane = Data.planes[node.planeNum];

                // Distance from point to a plane
                var distance = TGCVector3.Dot(plane.normal, pos) - plane.dist;

                if (distance >= 0)
                {
                    //front
                    index = node.children[0];
                }
                else
                {
                    //back
                    index = node.children[1];
                }
            }

            //~ => bitwise complement operation
            return ~index;
        }

        /// <summary>
        ///     Indica si un cluster es visible en la matriz PVS
        /// </summary>
        private bool isClusterVisible(int visCluster, int testCluster)
        {
            if ((Data.visData == null) || (visCluster < 0))
            {
                return true;
            }

            var i = visCluster * Data.visData.sizeVec + (testCluster >> 3);
            var visSet = Data.visData.data[i];

            return (visSet & (1 << (testCluster & 7))) != 0;
        }

        /// <summary>
        ///     Liberar recursos
        /// </summary>
        public void dispose()
        {
            foreach (var mesh in Meshes)
            {
                if (mesh != null)
                {
                    mesh.Dispose();
                }
            }
            Meshes = null;
            foreach (var shader in Data.shaderXSurface)
            {
                //Varias superficies comparten el shader: liberar dos veces no hace nada
                shader?.DisposeTextures();
                if (shader != null && shader.Fx != null)
                {
                    shader.Fx.Dispose();
                }
            }
            Data = null;
        }
    }
}