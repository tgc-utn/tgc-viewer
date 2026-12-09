using SharpDX.Direct3D9;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.SceneLoader;
using TGC.Core.SkeletalAnimation;

namespace TGC.Core.MeshFactory
{
    /// <summary>
    ///     Factory default que crea una instancia de la clase TgcMesh
    /// </summary>
    public class DefaultSkeletalMeshFactory : ISkeletalMeshFactory
    {
        public TgcMesh createNewMesh(D3DMesh d3dMesh, string meshName, TgcMesh.MeshRenderType renderType)
        {
            return new TgcMesh(d3dMesh, meshName, renderType);
        }

        public TgcSkeletalMesh createNewSkeletalMesh(D3DMesh d3dMesh, string meshName,
            TgcSkeletalMesh.MeshRenderType renderType, TgcSkeletalBone[] bones)
        {
            return new TgcSkeletalMesh(d3dMesh, meshName, renderType, bones);
        }
    }
}