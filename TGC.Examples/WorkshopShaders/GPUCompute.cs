using SharpDX.Direct3D9;
using SharpDX.Mathematics.Interop;
using System.Drawing;
using System.Windows.Forms;
using TGC.Core.Direct3D;
using TGC.Core.Direct3D.ManagedDirectX;
using TGC.Core.Mathematica;
using TGC.Core.SceneLoader;
using TGC.Core.Shaders;
using TGC.Core.Terrain;
using TGC.Examples.Camara;
using TGC.Examples.Example;
using TGC.Examples.UserControls;
using TGC.Examples.UserControls.Modifier;

namespace TGC.Examples.WorkshopShaders
{
    /// <summary>
    ///     Ejemplo GPUCompute:
    ///     Unidades Involucradas:
    ///     # Unidad 8 - Adaptadores de Video - Shaders
    ///     Ejemplo avanzado. Ver primero ejemplo "Shaders/WorkshopShaders/BasicShader".
    ///     Muestra como simular particulas en la GPU, con 512x512 esferas que caen sobre un terreno y ruedan.
    ///     La velocidad y la posicion de cada esfera se guardan en un pixel de dos texturas de punto flotante.
    ///     En cada cuadro un pixel shader calcula las nuevas y la CPU las lee para dibujar las esferas como point sprites.
    ///     Autor: Mariano Banquiero
    /// </summary>
    public class GPUCompute : TGCExampleViewer
    {
        //Una particula por pixel, 512x512 = 262144 particulas.
        private const int MAX_DS = 512;

        private const float SCALE_XZ = 100f;
        private const float SCALE_Y = 6f;

        private TGCBooleanModifier dibujarTerrenoModifier;
        private Effect effect;
        private TGCSimpleTerrain terrain;
        private Texture heightmap;

        //Velocidad y posicion, que se leen de una y se escriben en la otra (Out) y despues se intercambian.
        private Texture velocidad;
        private Texture velocidadOut;
        private Texture posicion;
        private Texture posicionOut;
        private Texture tempPosicion;
        private Surface depthStencil;

        private VertexBuffer quadVertexBuffer;
        private VertexBuffer particulasVertexBuffer;
        private CustomVertex.PositionColored[] particulas;
        private RawVector4[] fila;
        private float esferaRadio;

        public GPUCompute(string mediaDir, string shadersDir, TgcUserVars userVars, Panel modifiersPanel)
            : base(mediaDir, shadersDir, userVars, modifiersPanel)
        {
            Category = "Shaders";
            Name = "Workshop-GPUCompute";
            Description = "262144 esferas que caen sobre un terreno y ruedan, simuladas en la GPU con texturas de punto flotante. Click y arrastrar para rotar, rueda para acercarse.";
        }

        public override void Init()
        {
            var d3dDevice = D3DDevice.Instance.Device;

            //Terreno con el mismo heightmap de altura y de textura.
            var heightmapPath = MediaDir + "Heighmaps\\Heightmap2.jpg";
            terrain = new TGCSimpleTerrain();
            terrain.LoadHeightmap(heightmapPath, SCALE_XZ, SCALE_Y, TGCVector3.Empty);
            terrain.LoadTexture(heightmapPath);
            //Ancho del heightmap en pixeles (tiene que ser cuadrado).
            float mapSize = terrain.HeightmapData.GetLength(0);

            //Radio de la esfera de ModelosTgc a la mitad de su tamano.
            var scene = new TgcSceneLoader().loadSceneFromFile(MediaDir + "ModelosTgc\\Sphere\\Sphere-TgcScene.xml");
            esferaRadio = FastMath.Abs(scene.Meshes[0].BoundingBox.calculateSize().Y) * 0.5f / 2;
            scene.DisposeAll();

            effect = TGCShaders.Instance.LoadEffect(ShadersDir + "WorkshopShaders\\GPUcompute.fx");
            heightmap = Texture.FromFile(d3dDevice, heightmapPath);
            effect.SetTexture("height_map", heightmap);
            effect.SetValue("map_size", mapSize);
            effect.SetValue("map_desf", 0.5f / mapSize);
            effect.SetValue("currentScaleXZ", SCALE_XZ);
            effect.SetValue("currentScaleY", SCALE_Y);
            //Cuanto gira una esfera por unidad recorrida.
            effect.SetValue("Kp", esferaRadio * FastMath.PI / 2);

            Camera = new TgcRotationalCamera(new TGCVector3(0, 0, -1000), 7000, Input);
            //Mirando desde arriba, inclinada unos 45 grados.
            ((TgcRotationalCamera)Camera).DiffY = 0.8f * FastMath.PI;
            //Se aleja el far plane porque las esferas empiezan muy alto.
            d3dDevice.SetTransform(TransformState.Projection, TGCMatrix.PerspectiveFovLH(D3DDevice.Instance.FieldOfView, D3DDevice.Instance.AspectRatio,
                D3DDevice.Instance.ZNearPlaneDistance, 40000f).ToMatrix());

            //Texturas de punto flotante para velocidad y posicion, y una copia en memoria del sistema para leer posiciones.
            velocidad = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A32B32G32R32F, Pool.Default);
            velocidadOut = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A32B32G32R32F, Pool.Default);
            posicion = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A32B32G32R32F, Pool.Default);
            posicionOut = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.RenderTarget, Format.A32B32G32R32F, Pool.Default);
            tempPosicion = new Texture(d3dDevice, MAX_DS, MAX_DS, 1, Usage.None, Format.A32B32G32R32F, Pool.SystemMemory);
            depthStencil = d3dDevice.CreateDepthStencilSurface(MAX_DS, MAX_DS, Format.D24S8, MultisampleType.None, 0, true);

            //2 triangulos que cubren todo el render target, con las posiciones ya transformadas.
            CustomVertex.PositionTextured[] vertices =
            {
                new CustomVertex.PositionTextured(-1, 1, 1, 0, 0),
                new CustomVertex.PositionTextured(1, 1, 1, 1, 0),
                new CustomVertex.PositionTextured(-1, -1, 1, 0, 1),
                new CustomVertex.PositionTextured(1, -1, 1, 1, 1)
            };
            quadVertexBuffer = new VertexBuffer(d3dDevice, 4 * SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>(), Usage.WriteOnly, CustomVertex.PositionTextured.Format, Pool.Default);
            quadVertexBuffer.SetData(vertices, 0, LockFlags.None);

            particulas = new CustomVertex.PositionColored[MAX_DS * MAX_DS];
            fila = new RawVector4[MAX_DS];
            particulasVertexBuffer = new VertexBuffer(d3dDevice, particulas.Length * SharpDX.Utilities.SizeOf<CustomVertex.PositionColored>(), Usage.Dynamic | Usage.WriteOnly, CustomVertex.PositionColored.Format, Pool.Default);

            //Pasada 0 de ComputeVel para la velocidad y posicion iniciales.
            Simular(0);

            dibujarTerrenoModifier = AddBoolean("dibujar_terreno", "Dibujar terreno", true);
        }

        public override void Update()
        {
        }

        public override void Render()
        {
            ClearTextures();
            var device = D3DDevice.Instance.Device;

            //Pasada 1 de ComputeVel para un paso de la simulacion.
            effect.SetValue("elapsedTime", ElapsedTime);
            Simular(1);
            LeerPosiciones(device);

            device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            device.BeginScene();

            if (dibujarTerrenoModifier.Value)
            {
                terrain.Render();
            }

            //Las esferas como point sprites sin textura, con el tamano en unidades del mundo (PointScaleEnable y PointScaleC = 1).
            particulasVertexBuffer.SetData(particulas, 0, LockFlags.Discard);
            device.VertexFormat = CustomVertex.PositionColored.Format;
            device.SetStreamSource(0, particulasVertexBuffer, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionColored>());
            device.SetTexture(0, null);
            device.SetRenderState(RenderState.PointSize, 2 * esferaRadio);
            device.SetRenderState(RenderState.PointScaleA, 0f);
            device.SetRenderState(RenderState.PointScaleB, 0f);
            device.SetRenderState(RenderState.PointScaleC, 1f);
            device.SetRenderState(RenderState.PointScaleEnable, true);
            device.SetRenderState(RenderState.PointSpriteEnable, true);
            device.DrawPrimitives(PrimitiveType.PointList, 0, particulas.Length);
            device.SetRenderState(RenderState.PointSpriteEnable, false);
            device.SetRenderState(RenderState.PointScaleEnable, false);
            device.SetRenderState(RenderState.PointSize, 1f);

            RenderAxis();
            RenderFPS();
            device.EndScene();
            device.Present();
        }

        /// <summary>
        ///     Dibuja un quad en las texturas de salida de velocidad (COLOR0) y posicion (COLOR1) con la pasada indicada de
        ///     ComputeVel, donde 0 las inicializa y 1 avanza la simulacion leyendo las de entrada. Despues las intercambia.
        /// </summary>
        private void Simular(int pasada)
        {
            var device = D3DDevice.Instance.Device;

            var pOldRT = device.GetRenderTarget(0);
            var pOldDS = device.DepthStencilSurface;
            var pSurfVelocidad = velocidadOut.GetSurfaceLevel(0);
            var pSurfPosicion = posicionOut.GetSurfaceLevel(0);
            device.SetRenderTarget(0, pSurfVelocidad);
            device.SetRenderTarget(1, pSurfPosicion);
            device.DepthStencilSurface = depthStencil;
            device.SetRenderState(RenderState.AlphaBlendEnable, false);

            device.Clear(ClearFlags.Target | ClearFlags.ZBuffer, Color.Black, 1.0f, 0);
            device.BeginScene();
            effect.Technique = "ComputeVel";
            effect.SetTexture("g_pVelocidad", velocidad);
            effect.SetTexture("g_pPos", posicion);
            device.VertexFormat = CustomVertex.PositionTextured.Format;
            device.SetStreamSource(0, quadVertexBuffer, 0, SharpDX.Utilities.SizeOf<CustomVertex.PositionTextured>());
            effect.Begin(FX.None);
            effect.BeginPass(pasada);
            device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
            effect.EndPass();
            effect.End();
            device.EndScene();

            device.SetRenderTarget(0, pOldRT);
            device.SetRenderTarget(1, null);
            device.DepthStencilSurface = pOldDS;

            pSurfVelocidad.Dispose();
            pSurfPosicion.Dispose();
            pOldRT.Dispose();
            pOldDS.Dispose();

            //Lo que se acaba de escribir pasa a ser la entrada del proximo paso.
            var aux = velocidad;
            velocidad = velocidadOut;
            velocidadOut = aux;
            aux = posicion;
            posicion = posicionOut;
            posicionOut = aux;
        }

        /// <summary>
        ///     Copia la textura de posiciones a memoria del sistema y arma un vertice por esfera. Cada pixel tiene
        ///     (x, z, altura, angulo rodado).
        /// </summary>
        private void LeerPosiciones(Device device)
        {
            var pSurf = posicion.GetSurfaceLevel(0);
            var pDestSurf = tempPosicion.GetSurfaceLevel(0);
            device.GetRenderTargetData(pSurf, pDestSurf);
            var rect = pDestSurf.LockRectangle(LockFlags.ReadOnly);
            var color = Color.Blue.ToArgb();
            for (var i = 0; i < MAX_DS; i++)
            {
                //4 floats por pixel con x, z, altura y angulo rodado.
                SharpDX.Utilities.Read(rect.DataPointer + i * rect.Pitch, fila, 0, MAX_DS);
                for (var j = 0; j < MAX_DS; j++)
                {
                    particulas[i * MAX_DS + j] = new CustomVertex.PositionColored(fila[j].X, fila[j].Z + esferaRadio, fila[j].Y, color);
                }
            }
            pDestSurf.UnlockRectangle();
            pDestSurf.Dispose();
            pSurf.Dispose();
        }

        public override void Dispose()
        {
            effect.Dispose();
            terrain.Dispose();
            heightmap.Dispose();
            velocidad.Dispose();
            velocidadOut.Dispose();
            posicion.Dispose();
            posicionOut.Dispose();
            tempPosicion.Dispose();
            depthStencil.Dispose();
            quadVertexBuffer.Dispose();
            particulasVertexBuffer.Dispose();
        }
    }
}
