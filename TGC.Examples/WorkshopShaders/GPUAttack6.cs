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
    ///     Ejemplo GPUAttack6:
    ///     Unidades Involucradas:
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Shaders/WorkshopShaders/GPUAttack".
    ///     Muestra el mismo ataque de fuerza bruta pero con claves de 6 letras.
    ///     Un render target de 1024x1024 prueba todas las claves que empiezan con las mismas dos letras.
    ///     En cada cuadro se cambian las dos primeras letras, de AA a ZZ.
    ///     Autor: Mariano Banquiero
    /// </summary>
    public class GPUAttack6 : TGCExampleViewer
    {
        //1024 pixeles = 32 grupos de 32 en cada eje, y las letras 3 a 6 van de A a Z y 6 caracteres mas despues de la Z.
        private const int MAX_DS = 1024;
        private const int LETRAS = 26;

        private TGCIntervalModifier[] letraModifiers;
        private Effect effect;
        private Texture renderTarget;
        private Texture tempData;
        private Surface depthStencil;
        private VertexBuffer vertexBuffer;

        private string clave;
        private int[] hash;
        private List<string> encontradas;
        private int prefixX;
        private int prefixY;

        public GPUAttack6(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Shaders";
            Name = "Workshop-GPUAttack6";
            Description = "Fuerza bruta con la GPU para claves de 6 letras, donde cada dibujo prueba todas las claves que empiezan con las mismas dos letras.";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;

            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "WorkshopShaders\\GPUAttack.fx");

            renderTarget = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A8R8G8B8, Pool.Default);
            tempData = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.None, Format.A8R8G8B8, Pool.SystemMemory);
            depthStencil = d3dDevice.CreateDepthStencilSurface(MAX_DS, MAX_DS, DepthFormat.D24S8, MultiSampleType.None, 0, true);

            CustomVertex.PositionTextured[] vertices =
            {
                new CustomVertex.PositionTextured(-1, 1, 1, 0, 0),
                new CustomVertex.PositionTextured(1, 1, 1, 1, 0),
                new CustomVertex.PositionTextured(-1, -1, 1, 0, 1),
                new CustomVertex.PositionTextured(1, -1, 1, 1, 1)
            };
            vertexBuffer = new VertexBuffer(typeof(CustomVertex.PositionTextured), 4, d3dDevice, Usage.WriteOnly, CustomVertex.PositionTextured.Format, Pool.Default);
            vertexBuffer.SetData(vertices, 0, LockFlags.None);

            //Por defecto, CHARLY.
            letraModifiers = new[]
            {
                AddInterval("Letra 1", GPUAttack.Letras(LETRAS), 2),
                AddInterval("Letra 2", GPUAttack.Letras(LETRAS), 7),
                AddInterval("Letra 3", GPUAttack.Letras(LETRAS), 0),
                AddInterval("Letra 4", GPUAttack.Letras(LETRAS), 17),
                AddInterval("Letra 5", GPUAttack.Letras(LETRAS), 11),
                AddInterval("Letra 6", GPUAttack.Letras(LETRAS), 24)
            };

            clave = null;
            encontradas = new List<string>();

            //Calcula el hash de la clave por defecto antes del primer cuadro.
            Update();
        }

        public override void Update()
        {
            //Si cambio la clave elegida, la busqueda empieza de nuevo desde AA.
            var claveElegida = string.Concat(letraModifiers.Select(modifier => modifier.Value));
            if (claveElegida != clave)
            {
                clave = claveElegida;
                hash = GPUAttack.Hash(clave);
                effect.SetValue("hash_buscado6", hash);
                encontradas.Clear();
                prefixX = 0;
                prefixY = 0;
            }
        }

        public override void Render()
        {
            ClearTextures();
            var device = D3DDevice.Instance.Device;

            var buscando = prefixY < LETRAS;
            string estado;
            if (buscando)
            {
                estado = "Probando " + (char)('A' + prefixX) + (char)('A' + prefixY) + "AAAA a " + (char)('A' + prefixX) + (char)('A' + prefixY) + "````: dibujo " + (prefixY * LETRAS + prefixX + 1) + " de " + LETRAS * LETRAS;
                Buscar(device);
                if (++prefixX == LETRAS)
                {
                    prefixX = 0;
                    prefixY++;
                }
            }
            else
            {
                estado = "Busqueda terminada: " + LETRAS * LETRAS + " dibujos de 1024x1024 pixeles.";
            }

            device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            device.BeginScene();
            DrawText.drawText("Clave elegida: " + clave, 20, 40, Color.White);
            DrawText.drawText("Su hash: " + string.Join(", ", hash), 20, 60, Color.White);
            DrawText.drawText(estado, 20, 90, Color.White);
            DrawText.drawText("Claves con ese hash: " + string.Join(", ", encontradas), 20, 120, Color.Yellow);
            RenderAxis();
            RenderFPS();
            device.EndScene();
            device.Present();
        }

        /// <summary>
        ///     Dibuja el render target con la tecnica ComputeHash6 para las dos primeras letras actuales y anota las
        ///     claves de los pixeles que quedaron blancos.
        /// </summary>
        private void Buscar(Device device)
        {
            var pOldRT = device.GetRenderTarget(0);
            var pOldDS = device.DepthStencilSurface;
            var pSurf = renderTarget.GetSurfaceLevel(0);
            device.SetRenderTarget(0, pSurf);
            device.DepthStencilSurface = depthStencil;

            effect.SetValue("prefix_x", prefixX);
            effect.SetValue("prefix_y", prefixY);

            device.RenderState.ZBufferEnable = false;
            device.Clear(ClearFlags.Target, Color.Black, 1.0f, 0);
            device.BeginScene();
            effect.Technique = "ComputeHash6";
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

            var pDestSurf = tempData.GetSurfaceLevel(0);
            device.GetRenderTargetData(pSurf, pDestSurf);
            var fila = new int[MAX_DS];
            int pitch;
            var datos = pDestSurf.LockRectangle(LockFlags.ReadOnly, out pitch);
            for (var i = 0; i < MAX_DS; i++)
            {
                Marshal.Copy(datos.InternalData + i * pitch, fila, 0, MAX_DS);
                for (var j = 0; j < MAX_DS; j++)
                {
                    if ((fila[j] & 0xFFFFFF) == 0xFFFFFF)
                    {
                        encontradas.Add(new string(new[] { (char)('A' + prefixX), (char)('A' + prefixY), (char)('A' + j / 32), (char)('A' + i / 32), (char)('A' + j % 32), (char)('A' + i % 32) }));
                    }
                }
            }
            pDestSurf.UnlockRectangle();

            pDestSurf.Dispose();
            pSurf.Dispose();
            pOldRT.Dispose();
            pOldDS.Dispose();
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
