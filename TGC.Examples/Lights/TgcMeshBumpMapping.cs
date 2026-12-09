using SharpDX.Direct3D9;
using System;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using TGC.Core.MeshFactory;
using TGC.Core.SceneLoader;
using TGC.Core.Textures;

namespace TGC.Examples.Lights
{
    /// <summary>
    ///     Mesh para ser utilizado en efectos de BumpMapping.
    ///     El efecto de BumpMapping requiere que cada vertice tenga ademas de la normal, la tangente y la binormal.
    ///     Esta clase tiene utilidades para calcular estos dos vectores.
    ///     Extendemos de TgcMesh para poder redefinir el método Render() y agregar datos
    ///     de tangent y binormal al VertexBuffer que son necesarios para el efecto de BumpMapping
    /// </summary>
    public class TgcMeshBumpMapping : TgcMesh
    {
        /// <summary>
        ///     FVF para formato de malla con Bump Mapping
        /// </summary>
        public static readonly VertexElement[] BumpMappingVertexElements =
        {
            new VertexElement(0, 0, DeclarationType.Float3,
                DeclarationMethod.Default,
                DeclarationUsage.Position, 0),
            new VertexElement(0, 12, DeclarationType.Float3,
                DeclarationMethod.Default,
                DeclarationUsage.Normal, 0),
            new VertexElement(0, 24, DeclarationType.Color,
                DeclarationMethod.Default,
                DeclarationUsage.Color, 0),
            new VertexElement(0, 28, DeclarationType.Float2,
                DeclarationMethod.Default,
                DeclarationUsage.TextureCoordinate, 0),
            new VertexElement(0, 36, DeclarationType.Float3,
                DeclarationMethod.Default,
                DeclarationUsage.Tangent, 0),
            new VertexElement(0, 48, DeclarationType.Float3,
                DeclarationMethod.Default,
                DeclarationUsage.Binormal, 0),
            VertexElement.VertexDeclarationEnd
        };

        public TgcMeshBumpMapping(D3DMesh mesh, string name, MeshRenderType renderType)
            : base(mesh, name, renderType)
        {
        }

        public TgcMeshBumpMapping(string name, TgcMesh parentInstance, TGCVector3 translation, TGCVector3 rotation,
            TGCVector3 scale)
            : base(name, parentInstance, translation, rotation, scale)
        {
        }

        /// <summary>
        ///     Mapa de normales para BumpMapping, uno para cada subset del mesh
        /// </summary>
        public TGCTexture[] NormalMaps { get; set; }

        /// <summary>
        ///     Se redefine este método para agregar shaders.
        ///     Es el mismo código del Render() pero con la sección de "MeshRenderType.DIFFUSE_MAP" ampliada
        ///     para Shaders.
        /// </summary>
        public new void Render()
        {
            if (!enabled)
                return;

            //Aplicar transformacion de malla
            UpdateMeshTransform();

            //Cargar VertexDeclaration
            D3DDevice.Instance.Device.VertexDeclaration = vertexDeclaration;

            //Activar AlphaBlending
            activateAlphaBlend();

            //Cargar matrices para el shader
            setShaderMatrix();

            //Renderizar segun el tipo de render de la malla
            Effect.Technique = Technique;
            var numPasses = Effect.Begin(0);
            switch (renderType)
            {
                case MeshRenderType.VERTEX_COLOR:

                    throw new Exception("Caso no contemplado para BumpMapping");

                case MeshRenderType.DIFFUSE_MAP:

                    //Iniciar Shader e iterar sobre sus render passes
                    for (var n = 0; n < numPasses; n++)
                    {
                        //Dibujar cada subset con su Material y DiffuseMap correspondiente
                        for (var i = 0; i < materials.Length; i++)
                        {
                            D3DDevice.Instance.Device.Material = materials[i];

                            //Setear textura en shader
                            TexturesManager.Instance.shaderSet(Effect, "texDiffuseMap", diffuseMaps[i]);

                            //Setear normalMap en shader
                            TexturesManager.Instance.shaderSet(Effect, "texNormalMap", NormalMaps[i]);

                            //Iniciar pasada de shader
                            // guarda: Todos los SetValue tienen que ir ANTES del beginPass.
                            // si no hay que llamar effect.CommitChanges para que tome el dato!
                            Effect.BeginPass(n);
                            d3dMesh.DrawSubset(i);
                            Effect.EndPass();
                        }
                    }

                    //Finalizar shader
                    Effect.End();

                    break;

                case MeshRenderType.DIFFUSE_MAP_AND_LIGHTMAP:

                    throw new Exception("Caso no contemplado para BumpMappingo");
            }

            //Finalizar shader
            Effect.End();

            //Activar AlphaBlending
            resetAlphaBlend();
        }

        /// <summary>
        ///     Crear un TgcMeshBumpMapping en base a un TgcMesh y su normalMap.
        ///     Solo esta soportado un TgcMehs MeshRenderType = DiffuseMap
        /// </summary>
        public static TgcMeshBumpMapping fromTgcMesh(TgcMesh mesh, TGCTexture[] normalMaps)
        {
            if (mesh.RenderType != MeshRenderType.DIFFUSE_MAP)
            {
                throw new Exception("Solo esta soportado MeshRenderType = DiffuseMap");
            }

            //Obtener vertexBuffer original
            var origVertexBuffer = (TgcSceneLoader.DiffuseMapVertex[])mesh.D3dMesh.LockVertexBuffer(
                typeof(TgcSceneLoader.DiffuseMapVertex), LockFlags.ReadOnly, mesh.D3dMesh.NumberVertices);
            mesh.D3dMesh.UnlockVertexBuffer();

            //Crear nuevo Mesh de DirectX
            var triCount = origVertexBuffer.Length / 3;
            var d3dMesh = new D3DMesh(triCount, origVertexBuffer.Length, MeshFlags.Managed, BumpMappingVertexElements,
                D3DDevice.Instance.Device);

            //Calcular normales recorriendo los triangulos
            var normals = new TGCVector3[origVertexBuffer.Length];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = TGCVector3.Empty;
            }
            for (var i = 0; i < triCount; i++)
            {
                //Los 3 vertices del triangulo
                var v1 = origVertexBuffer[i * 3];
                var v2 = origVertexBuffer[i * 3 + 1];
                var v3 = origVertexBuffer[i * 3 + 2];

                //Face-normal (left-handend)
                var a = v2.Position - v1.Position;
                var b = v3.Position - v1.Position;
                var n = TGCVector3.Cross(a, b);

                //Acumular normal del vertice segun todas sus Face-normal
                normals[i * 3] += n;
                normals[i * 3 + 1] += n;
                normals[i * 3 + 2] += n;
            }

            //Normalizar normales
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = TGCVector3.Normalize(normals[i]);
            }

            //Crear nuevo VertexBuffer
            using (var vb = d3dMesh.VertexBuffer)
            {
                //Iterar sobre triangulos
                var data = vb.Lock(0, 0, LockFlags.None);
                for (var i = 0; i < triCount; i++)
                {
                    //Vertices originales
                    var vOrig1 = origVertexBuffer[i * 3];
                    var vOrig2 = origVertexBuffer[i * 3 + 1];
                    var vOrig3 = origVertexBuffer[i * 3 + 2];

                    //Nuevo vertice 1
                    var v1 = new BumpMappingVertex();
                    v1.Position = vOrig1.Position;
                    v1.Color = vOrig1.Color;
                    v1.Tu = vOrig1.Tu;
                    v1.Tv = vOrig1.Tv;
                    v1.Normal = normals[i * 3];

                    //Nuevo vertice 2
                    var v2 = new BumpMappingVertex();
                    v2.Position = vOrig2.Position;
                    v2.Color = vOrig2.Color;
                    v2.Tu = vOrig2.Tu;
                    v2.Tv = vOrig2.Tv;
                    v2.Normal = normals[i * 3 + 1];

                    //Nuevo vertice 3
                    var v3 = new BumpMappingVertex();
                    v3.Position = vOrig3.Position;
                    v3.Color = vOrig3.Color;
                    v3.Tu = vOrig3.Tu;
                    v3.Tv = vOrig3.Tv;
                    v3.Normal = normals[i * 3 + 2];

                    //Calcular tangente y binormal para todo el triangulo y cargarlas en cada vertice
                    TGCVector3 tangent;
                    TGCVector3 binormal;
                    computeTangentBinormal(v1, v2, v3, out tangent, out binormal);
                    v1.Tangent = tangent;
                    v1.Binormal = binormal;
                    v2.Tangent = tangent;
                    v2.Binormal = binormal;
                    v3.Tangent = tangent;
                    v3.Binormal = binormal;

                    //Cargar VertexBuffer
                    data.Write(v1);
                    data.Write(v2);
                    data.Write(v3);
                }

                vb.Unlock();
            }

            //Cargar IndexBuffer en forma plana
            using (var ib = d3dMesh.IndexBuffer)
            {
                var indices = new short[origVertexBuffer.Length];
                for (var i = 0; i < indices.Length; i++)
                {
                    indices[i] = (short)i;
                }
                ib.SetData(indices, 0, LockFlags.None);
            }

            //Clonar texturas y materials
            var diffuseMaps = new TGCTexture[mesh.DiffuseMaps.Length];
            var materials = new Material[mesh.Materials.Length];
            for (var i = 0; i < mesh.DiffuseMaps.Length; i++)
            {
                diffuseMaps[i] = mesh.DiffuseMaps[i].Clone();
                materials[i] = D3DDevice.DEFAULT_MATERIAL;
            }

            //Cargar attributeBuffer
            if (diffuseMaps.Length > 1)
            {
                var origAttributeBuffer = mesh.D3dMesh.LockAttributeBufferArray(LockFlags.None);
                var newAttributeBuffer = d3dMesh.LockAttributeBufferArray(LockFlags.None);
                Array.Copy(origAttributeBuffer, newAttributeBuffer, origAttributeBuffer.Length);
                mesh.D3dMesh.UnlockAttributeBuffer();
                d3dMesh.UnlockAttributeBuffer(newAttributeBuffer);
            }

            //Crear mesh de BumpMapping Mesh
            var bumpMesh = new TgcMeshBumpMapping(d3dMesh, mesh.Name, mesh.RenderType);
            bumpMesh.diffuseMaps = diffuseMaps;
            bumpMesh.materials = materials;
            bumpMesh.NormalMaps = normalMaps;
            bumpMesh.layer = mesh.Layer;
            bumpMesh.AlphaBlendEnable = mesh.AlphaBlendEnable;
            bumpMesh.UserProperties = mesh.UserProperties;
            bumpMesh.boundingBox = mesh.BoundingBox.clone();
            bumpMesh.enabled = true;

            return bumpMesh;
        }

        /// <summary>
        ///     Calcular Tangent y Binormal en base a los 3 vertices de un triangulo y la normal del primero de ellos
        ///     Basado en: http://www.dhpoware.com/demos/d3d9NormalMapping.html
        /// </summary>
        public static void computeTangentBinormal(BumpMappingVertex v1, BumpMappingVertex v2, BumpMappingVertex v3,
            out TGCVector3 tangent, out TGCVector3 binormal)
        {
            // Given the 3 vertices (position and texture coordinates) of a triangle
            // calculate and return the triangle's tangent vector. The handedness of
            // the local coordinate system is stored in tangent.w. The bitangent is
            // then: float3 bitangent = cross(normal, tangent.xyz) * tangent.w.

            // Create 2 vectors in object space.
            //
            // edge1 is the vector from vertex positions v1 to v2.
            // edge2 is the vector from vertex positions v1 to v3.
            var edge1 = v2.Position - v1.Position;
            var edge2 = v3.Position - v1.Position;
            edge1.Normalize();
            edge2.Normalize();

            // Create 2 vectors in tangent (texture) space that point in the same
            // direction as edge1 and edge2 (in object space).
            //
            // texEdge1 is the vector from texture coordinates texCoord1 to texCoord2.
            // texEdge2 is the vector from texture coordinates texCoord1 to texCoord3.
            var texEdge1 = new TGCVector2(v2.Tu - v1.Tu, v2.Tv - v1.Tv);
            var texEdge2 = new TGCVector2(v3.Tu - v1.Tu, v3.Tv - v1.Tv);
            texEdge1.Normalize();
            texEdge2.Normalize();

            // These 2 sets of vectors form the following system of equations:
            //
            //  edge1 = (texEdge1.x * tangent) + (texEdge1.y * bitangent)
            //  edge2 = (texEdge2.x * tangent) + (texEdge2.y * bitangent)
            //
            // Using matrix notation this system looks like:
            //
            //  [ edge1 ]     [ texEdge1.x  texEdge1.y ]  [ tangent   ]
            //  [       ]  =  [                        ]  [           ]
            //  [ edge2 ]     [ texEdge2.x  texEdge2.y ]  [ bitangent ]
            //
            // The solution is:
            //
            //  [ tangent   ]        1     [ texEdge2.y  -texEdge1.y ]  [ edge1 ]
            //  [           ]  =  -------  [                         ]  [       ]
            //  [ bitangent ]      det A   [-texEdge2.x   texEdge1.x ]  [ edge2 ]
            //
            //  where:
            //        [ texEdge1.x  texEdge1.y ]
            //    A = [                        ]
            //        [ texEdge2.x  texEdge2.y ]
            //
            //    det A = (texEdge1.x * texEdge2.y) - (texEdge1.y * texEdge2.x)
            //
            // From this solution the tangent space basis vectors are:
            //
            //    tangent = (1 / det A) * ( texEdge2.y * edge1 - texEdge1.y * edge2)
            //  bitangent = (1 / det A) * (-texEdge2.x * edge1 + texEdge1.x * edge2)
            //     normal = cross(tangent, bitangent)

            var det = texEdge1.X * texEdge2.Y - texEdge1.Y * texEdge2.X;

            if (FastMath.Abs(det) < 0.0001f) // almost equal to zero
            {
                tangent = new TGCVector3(1.0f, 0.0f, 0.0f);
                binormal = new TGCVector3(0.0f, 1.0f, 0.0f);
            }
            else
            {
                det = 1.0f / det;

                tangent = TGCVector3.Empty;
                tangent.X = (texEdge2.Y * edge1.X - texEdge1.Y * edge2.X) * det;
                tangent.Y = (texEdge2.Y * edge1.Y - texEdge1.Y * edge2.Y) * det;
                tangent.Z = (texEdge2.Y * edge1.Z - texEdge1.Y * edge2.Z) * det;
                //tangent.W = 0.0f;

                binormal = TGCVector3.Empty;
                binormal.X = (-texEdge2.X * edge1.X + texEdge1.X * edge2.X) * det;
                binormal.Y = (-texEdge2.X * edge1.Y + texEdge1.X * edge2.Y) * det;
                binormal.Z = (-texEdge2.X * edge1.Z + texEdge1.X * edge2.Z) * det;

                tangent.Normalize();
                binormal.Normalize();
            }

            // Calculate the handedness of the local tangent space.
            // The bitangent vector is the cross product between the triangle face
            // normal vector and the calculated tangent vector. The resulting bitangent
            // vector should be the same as the bitangent vector calculated from the
            // set of linear equations above. If they point in different directions
            // then we need to invert the cross product calculated bitangent vector.
            var b = TGCVector3.Cross(v1.Normal, tangent);
            var w = TGCVector3.Dot(b, binormal) < 0.0f ? -1.0f : 1.0f;
            binormal = b * w;
        }

        /// <summary>
        ///     Estructura de Vertice para formato de malla con Bump Mapping
        /// </summary>
        public struct BumpMappingVertex
        {
            public TGCVector3 Position;
            public TGCVector3 Normal;
            public int Color;
            public float Tu;
            public float Tv;
            public TGCVector3 Tangent;
            public TGCVector3 Binormal;
        }
    }

    /// <summary>
    ///     Factory customizado para poder crear clase TgcMeshBumpMapping
    /// </summary>
    public class TgcMeshBumpMappingFactory : IMeshFactory
    {
        public TgcMesh createNewMesh(D3DMesh d3dMesh, string meshName, TgcMesh.MeshRenderType renderType)
        {
            return new TgcMeshBumpMapping(d3dMesh, meshName, renderType);
        }

        public TgcMesh createNewMeshInstance(string meshName, TgcMesh originalMesh, TGCVector3 translation,
            TGCVector3 rotation, TGCVector3 scale)
        {
            return new TgcMeshBumpMapping(meshName, originalMesh, translation, rotation, scale);
        }
    }
}