using SharpDX.Direct3D9;
using System.Windows.Forms;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Direct3D;
using TGC.Core.Mathematica;
using TGC.Core.Textures;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;

namespace TGC.Examples.MeshExamples
{
    /// <summary>
    ///     EjemploBatchPrimitivesDx
    /// </summary>
    public class EjemploBatchPrimitivesDx : TGCExampleViewer
    {
        private TGCEnumModifier renderMethodModifier;

        private const float boxSize = 3f;
        private const int boxPerSquare = 50;
        private readonly int totalBoxes = boxPerSquare * boxPerSquare;
        private TGCTexture box1Texture;
        private TGCTexture box2Texture;
        private TGCTexture box3Texture;
        private RenderMethod currentRenderMethod;
        private D3DMesh[] meshes;

        public EjemploBatchPrimitivesDx(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Mesh Examples";
            Name = "Texture primitive Mesh render order";
            Description = "En este ejemplo podemos ver como afecta el orden de renderisado cuando tenemos un mismo mesh" +
                " con diferentes texturas. si realizamos multiples render set se nota el costo que tiene. en cambio si " +
                "asignamos la textura y luego renderisamos todos los mesh de esa textura tiene menos costo.";
        }

        public override void Init()
        {
            box1Texture = TGCTexture.CreateTexture(D3DDevice.Instance.Device, MediaDir + "Texturas\\pasto.jpg");
            box2Texture = TGCTexture.CreateTexture(D3DDevice.Instance.Device, MediaDir + "Texturas\\tierra.jpg");
            box3Texture = TGCTexture.CreateTexture(D3DDevice.Instance.Device, MediaDir + "Texturas\\madera.jpg");

            renderMethodModifier = AddEnum("Render Method", typeof(RenderMethod), RenderMethod.Unsorted);
            createMeshes(D3DDevice.Instance.Device);

            Camera.SetCamera(new TGCVector3(40f, 20f, -70f), new TGCVector3(40f, 20f, -60f));
        }

        private void createMeshes(Device d3dDevice)
        {
            meshes = new D3DMesh[totalBoxes];
            for (var i = 0; i < meshes.Length; i++)
            {
                meshes[i] = D3DMesh.Box(d3dDevice, boxSize, boxSize, boxSize);
            }
        }

        private void doRender(RenderMethod renderMethod)
        {
            if (currentRenderMethod != renderMethod)
            {
                currentRenderMethod = renderMethod;
            }

            switch (currentRenderMethod)
            {
                case RenderMethod.Unsorted:
                    doUnsortedRender();
                    break;

                case RenderMethod.Texture_Sort:
                    doTextureSortRender();
                    break;
            }
        }

        /// <summary>
        ///     Renderizar haciendo que se tenga que alternar la textura a proposito
        /// </summary>
        private void doUnsortedRender()
        {
            for (var i = 0; i < boxPerSquare; i++)
            {
                for (var j = 0; j < boxPerSquare; j++)
                {
                    //GetTexture suma una referencia a la textura: se libera enseguida
                    D3DDevice.Instance.Device.GetTexture(0)?.Dispose();

                    //Forzar a proposito el cambio de textura
                    D3DDevice.Instance.Device.SetTexture(0, null);
                    D3DDevice.Instance.Device.SetTexture(1, null);
                    D3DDevice.Instance.Device.SetTexture(0, box3Texture.D3DTexture);
                    D3DDevice.Instance.Device.SetTexture(0, box2Texture.D3DTexture);
                    D3DDevice.Instance.Device.SetTexture(0, box1Texture.D3DTexture);

                    D3DDevice.Instance.Device.SetTexture(0, box1Texture.D3DTexture);

                    D3DDevice.Instance.Device.SetTransform(TransformState.World, TGCMatrix.Translation(boxSize * 2 * i, 0, boxSize * 2 * j).ToMatrix());
                    meshes[i].DrawSubset(0);
                }
            }
        }

        /// <summary>
        ///     Renderizar primero las de la textura 1 y despues la de textura 2, para minimizar los Texture State Change
        /// </summary>
        private void doTextureSortRender()
        {
            //Un solo texture change
            D3DDevice.Instance.Device.SetTexture(0, null);
            D3DDevice.Instance.Device.SetTexture(1, null);
            D3DDevice.Instance.Device.SetTexture(0, box1Texture.D3DTexture);

            for (var i = 0; i < boxPerSquare; i++)
            {
                for (var j = 0; j < boxPerSquare; j++)
                {
                    D3DDevice.Instance.Device.SetTransform(TransformState.World, TGCMatrix.Translation(boxSize * 2 * i, 0, boxSize * 2 * j).ToMatrix());
                    meshes[i].DrawSubset(0);
                }
            }
        }

        public override void Update()
        {
            //  Se debe escribir toda la lógica de computo del modelo, así como también verificar entradas del usuario y reacciones ante ellas.
        }

        public override void Render()
        {
            PreRender();

            var renderMethod = (RenderMethod)renderMethodModifier.Value;
            doRender(renderMethod);

            PostRender();
        }

        public override void Dispose()
        {
            currentRenderMethod = RenderMethod.Unsorted;
            disposeCajas();
            box1Texture.Dispose();
            box2Texture.Dispose();
            box3Texture.Dispose();
        }

        /// <summary>
        ///     Liberar recursos de cajas
        /// </summary>
        private void disposeCajas()
        {
            for (var i = 0; i < meshes.Length; i++)
            {
                meshes[i].Dispose();
            }
        }

        private enum RenderMethod
        {
            Unsorted,
            Texture_Sort
        }
    }
}