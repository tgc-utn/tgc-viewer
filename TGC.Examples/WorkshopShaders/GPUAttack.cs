using Microsoft.DirectX.Direct3D;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TGC.Core.Direct3D;
using TGC.Core.Shaders;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;
using CustomVertex = TGC.Core.Direct3D.ManagedDirectX.CustomVertex;

namespace TGC.Examples.WorkshopShaders
{
    /// <summary>
    ///     Ejemplo GPUAttack:
    ///     Unidades Involucradas:
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Shaders/WorkshopShaders/BasicShader".
    ///     Muestra como usar la GPU para hacer calculos, con un ataque de fuerza bruta a una clave de 4 letras.
    ///     Cada pixel de un render target de 512x512 es una clave y el pixel shader calcula su hash.
    ///     Los pixeles con el hash buscado se pintan de blanco y luego la CPU lee el render target para encontrarlos.
    ///     Autor: Mariano Banquiero
    /// </summary>
    public class GPUAttack : TGCExampleViewer
    {
        //512 pixeles = 16 grupos de 32 en cada eje. Las dos primeras letras salen del grupo (A a P) y las dos ultimas de
        //la posicion dentro del grupo (A a Z, y 6 caracteres mas despues de la Z).
        private const int MAX_DS = 512;

        //Constantes del hash (las mismas que en GPUAttack.fx).
        private const int a = 33;
        private const int c = 213;
        private const int m = 251;

        private TGCIntervalModifier[] letraModifiers;
        private Effect effect;
        private Texture renderTarget;
        private Texture tempData;
        private Surface depthStencil;
        private VertexBuffer vertexBuffer;

        private string clave;
        private int[] hash;
        private List<string> encontradas;
        private bool buscado;

        public GPUAttack(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Shaders";
            Name = "Workshop-GPUAttack";
            Description = "Fuerza bruta con la GPU que busca la clave de 4 letras que tiene el hash de la clave elegida. Cada pixel prueba una clave.";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;

            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "WorkshopShaders\\GPUAttack.fx");

            //Render target donde cada pixel es una clave, y una copia en memoria del sistema para leerlo desde la CPU.
            renderTarget = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A8R8G8B8, Pool.Default);
            tempData = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.None, Format.A8R8G8B8, Pool.SystemMemory);
            depthStencil = d3dDevice.CreateDepthStencilSurface(MAX_DS, MAX_DS, DepthFormat.D24S8, MultiSampleType.None, 0, true);

            //2 triangulos que cubren todo el render target, con las posiciones ya transformadas de -1 a 1.
            CustomVertex.PositionTextured[] vertices =
            {
                new CustomVertex.PositionTextured(-1, 1, 1, 0, 0),
                new CustomVertex.PositionTextured(1, 1, 1, 1, 0),
                new CustomVertex.PositionTextured(-1, -1, 1, 0, 1),
                new CustomVertex.PositionTextured(1, -1, 1, 1, 1)
            };
            vertexBuffer = new VertexBuffer(typeof(CustomVertex.PositionTextured), 4, d3dDevice, Usage.WriteOnly, CustomVertex.PositionTextured.Format, Pool.Default);
            vertexBuffer.SetData(vertices, 0, LockFlags.None);

            //La clave se elige letra por letra. Por defecto, CASA.
            letraModifiers = new[]
            {
                AddInterval("Letra 1", Letras(16), 2),
                AddInterval("Letra 2", Letras(16), 0),
                AddInterval("Letra 3", Letras(26), 18),
                AddInterval("Letra 4", Letras(26), 0)
            };

            clave = null;
            encontradas = new List<string>();

            //Calcula el hash de la clave por defecto antes del primer cuadro.
            Update();
        }

        public override void Update()
        {
            //Si cambio la clave elegida, se calcula su hash en la CPU y se vuelve a buscar en la GPU.
            var claveElegida = string.Concat(letraModifiers.Select(modifier => modifier.Value));
            if (claveElegida != clave)
            {
                clave = claveElegida;
                hash = Hash(clave);
                effect.SetValue("hash_buscado", hash);
                buscado = false;
            }
        }

        public override void Render()
        {
            ClearTextures();
            var device = D3DDevice.Instance.Device;

            if (!buscado)
            {
                Buscar(device);
                buscado = true;
            }

            device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            device.BeginScene();
            DrawText.drawText("Clave elegida: " + clave, 20, 40, Color.White);
            DrawText.drawText("Su hash: " + string.Join(", ", hash), 20, 60, Color.White);
            DrawText.drawText("La GPU probo 262144 claves (de AAAA a PP``) en un solo dibujo de 512x512 pixeles.", 20, 90, Color.White);
            DrawText.drawText("Claves con ese hash: " + string.Join(", ", encontradas), 20, 120, Color.Yellow);
            RenderAxis();
            RenderFPS();
            device.EndScene();
            device.Present();
        }

        /// <summary>
        ///     Dibuja el render target con la tecnica ComputeHash y anota las claves de los pixeles que quedaron blancos.
        /// </summary>
        private void Buscar(Device device)
        {
            var pOldRT = device.GetRenderTarget(0);
            var pOldDS = device.DepthStencilSurface;
            var pSurf = renderTarget.GetSurfaceLevel(0);
            device.SetRenderTarget(0, pSurf);
            device.DepthStencilSurface = depthStencil;

            device.RenderState.ZBufferEnable = false;
            device.Clear(ClearFlags.Target, Color.Black, 1.0f, 0);
            device.BeginScene();
            effect.Technique = "ComputeHash";
            device.VertexFormat = CustomVertex.PositionTextured.Format;
            device.SetStreamSource(0, vertexBuffer, 0);
            effect.Begin(FX.None);
            effect.BeginPass(0);
            device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();
            effect.End();
            device.EndScene();
            device.RenderState.ZBufferEnable = true;

            device.SetRenderTarget(0, pOldRT);
            device.DepthStencilSurface = pOldDS;

            //Se copia el render target a memoria del sistema y se lee fila por fila.
            var pDestSurf = tempData.GetSurfaceLevel(0);
            device.GetRenderTargetData(pSurf, pDestSurf);
            encontradas.Clear();
            var fila = new int[MAX_DS];
            int pitch;
            var datos = pDestSurf.LockRectangle(LockFlags.ReadOnly, out pitch);
            for (var i = 0; i < MAX_DS; i++)
            {
                Marshal.Copy(datos.InternalData + i * pitch, fila, 0, MAX_DS);
                for (var j = 0; j < MAX_DS; j++)
                {
                    //Blanco es R, G y B en 255.
                    if ((fila[j] & 0xFFFFFF) == 0xFFFFFF)
                    {
                        encontradas.Add(ClaveDelPixel(j, i));
                    }
                }
            }
            pDestSurf.UnlockRectangle();

            //Liberar las referencias que suman GetRenderTarget, DepthStencilSurface y GetSurfaceLevel.
            pDestSurf.Dispose();
            pSurf.Dispose();
            pOldRT.Dispose();
            pOldDS.Dispose();
        }

        /// <summary>
        ///     La clave que prueba el pixel (x, y), igual que en PSComputeHash.
        /// </summary>
        private static string ClaveDelPixel(int x, int y)
        {
            return new string(new[] { (char)('A' + x / 32), (char)('A' + y / 32), (char)('A' + x % 32), (char)('A' + y % 32) });
        }

        /// <summary>
        ///     El mismo hash que calcula el shader.
        /// </summary>
        public static int[] Hash(string clave)
        {
            var buffer = new int[clave.Length];
            var k = clave.Sum(letra => letra) % 256;
            for (var i = 0; i < clave.Length; ++i)
            {
                k = (a * k + c) % m;
                buffer[i] = k;
                k += clave[i];
            }
            return buffer;
        }

        /// <summary>
        ///     Las primeras cantidad letras desde la A, para elegir la clave.
        /// </summary>
        public static object[] Letras(int cantidad)
        {
            return Enumerable.Range(0, cantidad).Select(i => (object)((char)('A' + i)).ToString()).ToArray();
        }

        public override void Dispose()
        {
            effect.Dispose();
            renderTarget.Dispose();
            tempData.Dispose();
            depthStencil.Dispose();
            vertexBuffer.Dispose();
        }
    }
}
