using System;
using System.Windows.Forms;
using SharpDX.Direct3D9;
using TGC.Core.Mathematica;
using TGC.Core.Textures;

namespace TGC.Core.Direct3D
{
    /// <summary>
    ///     Un dispositivo representa elementos primitivos, crea recursos, controla las variables de nivel de sistema, y
    ///     obtiene y establece paletas.
    /// </summary>
    public class D3DDevice
    {
        public static readonly Material DEFAULT_MATERIAL = new Material();
        private SharpDX.Direct3D9.Direct3D direct3D;
        private PresentParameters d3dpp;

        /// <summary>
        ///     Constructor privado para el Singleton
        /// </summary>
        private D3DDevice()
        {
        }

        /// <summary>
        ///     Permite acceder a la instancia del Singleton.
        /// </summary>
        public static D3DDevice Instance { get; } = new D3DDevice();

        /// <summary>
        ///     Device de DirectX 3D para crear primitivas
        /// </summary>
        public Device Device { get; set; }

        /// <summary>
        ///     Parametros con los que se creo el Device, con el tamano real del back buffer.
        /// </summary>
        public PresentParameters PresentationParameters { get; private set; }

        //Valores de configuracion de la matriz de Proyeccion
        public float FieldOfView { get; set; } = FastMath.ToRad(45.0f);

        public float AspectRatio { get; set; } = -1f;
        public float ZFarPlaneDistance { get; set; } = 10000f;
        public float ZNearPlaneDistance { get; set; } = 1f;
        public bool ParticlesEnabled { get; set; } = false;
        public int Width { get; set; }
        public int Height { get; set; }

        /// <summary>
        ///     Habilita la sincronizacion vertical.
        ///     Se tiene que setear antes de InitializeD3DDevice.
        /// </summary>
        public bool VSync { get; set; }

        /// <summary>
        ///     Antialiasing del back buffer, si la placa no lo soporta se usa None.
        ///     Se tiene que setear antes de InitializeD3DDevice.
        /// </summary>
        public MultisampleType MultiSample { get; set; } = MultisampleType.NonMaskable;

        /// <summary>
        ///     Si el garbage collector libera los objetos de DirectX a los que nadie les hizo Dispose, como hacia Managed
        ///     DirectX. Prendido por defecto. Se lee al crear el Device en InitializeD3DDevice: cambiarlo despues no tiene
        ///     efecto.
        /// </summary>
        /// <remarks>
        ///     Para liberarlos desde el thread del finalizer, el Device se crea con CreateFlags.Multithreaded, que cuesta
        ///     rendimiento: en los ejemplos, apagarlo da en promedio 3 % mas de cuadros por segundo, y hasta 20 % en
        ///     escenas con muchas llamadas de dibujo. Apagado, lo que no se libere con Dispose queda perdido hasta que
        ///     termina el proceso, sin ningun aviso: apagarlo solo si se libera todo.
        /// </remarks>
        public bool ReleaseOnFinalizer { get; set; } = true;

        /// <summary>
        ///     Valores default del Direct3d Device
        /// </summary>
        public void DefaultValues()
        {
            //Frustum values
            Device.SetTransform(TransformState.Projection, TGCMatrix.PerspectiveFovLH(FieldOfView, AspectRatio, ZNearPlaneDistance,
                ZFarPlaneDistance).ToMatrix());

            //Render state
            Device.SetRenderState(RenderState.SpecularEnable, false);
            Device.SetRenderState(RenderState.FillMode, FillMode.Solid);
            Device.SetRenderState(RenderState.CullMode, Cull.None);
            Device.SetRenderState(RenderState.ShadeMode, ShadeMode.Gouraud);
            Device.SetRenderState(RenderState.MultisampleAntialias, true);
            Device.SetRenderState(RenderState.SlopeScaleDepthBias, -0.1f);
            Device.SetRenderState(RenderState.DepthBias, 0f);
            Device.SetRenderState(RenderState.ColorVertex, true);
            Device.SetRenderState(RenderState.Lighting, false);
            Device.SetRenderState(RenderState.ZEnable, true);
            Device.SetRenderState(RenderState.FogEnable, false);

            //Alpha Blending
            Device.SetRenderState(RenderState.AlphaBlendEnable, false);
            Device.SetRenderState(RenderState.AlphaTestEnable, false);
            Device.SetRenderState(RenderState.AlphaRef, 50); //verificar un valor optimo.
            Device.SetRenderState(RenderState.AlphaFunc, Compare.Greater);
            Device.SetRenderState(RenderState.BlendOperation, BlendOperation.Add);
            Device.SetRenderState(RenderState.SourceBlend, Blend.SourceAlpha);
            Device.SetRenderState(RenderState.DestinationBlend, Blend.InverseSourceAlpha);

            //Texture Filtering
            Device.SetSamplerState(0, SamplerState.MinFilter, (int)TextureFilter.Linear);
            Device.SetSamplerState(0, SamplerState.MagFilter, (int)TextureFilter.Linear);
            Device.SetSamplerState(0, SamplerState.MipFilter, (int)TextureFilter.Linear);

            Device.SetSamplerState(1, SamplerState.MinFilter, (int)TextureFilter.Linear);
            Device.SetSamplerState(1, SamplerState.MagFilter, (int)TextureFilter.Linear);
            Device.SetSamplerState(1, SamplerState.MipFilter, (int)TextureFilter.Linear);

            //Clear lights
            for (var i = 0; i < Device.Capabilities.MaxActiveLights; i++)
            {
                Device.EnableLight(i, false);
            }

            //Limpiar todas las texturas
            TexturesManager.Instance.clearAll();

            //Reset Material
            Device.Material = DEFAULT_MATERIAL;

            //Limpiar IndexBuffer
            Device.Indices = null;

            EnableParticles();
        }

        /// <summary>
        ///     Habilita los points sprites.
        ///     Estaba este comentario antes, asi que lo dejo con default false.
        ///     INEXPLICABLE PERO ESTO HACE QUE MI NOTEBOOK SE CUELGUE CON LA PANTALLA EN NEGRO!!!!!!!!!!
        /// </summary>
        public void EnableParticles()
        {
            if (ParticlesEnabled)
            {
                //PointSprite
                Device.SetRenderState(RenderState.PointSpriteEnable, true);
                Device.SetRenderState(RenderState.PointScaleEnable, true);
                Device.SetRenderState(RenderState.PointScaleA, 1.0f);
                Device.SetRenderState(RenderState.PointScaleB, 1.0f);
                Device.SetRenderState(RenderState.PointScaleC, 0.0f);
            }
        }

        /// <summary>
        ///     Inicializa el Device de DirectX con lo parametros del Control.
        /// </summary>
        /// <param name="control"> Control donde va a ejecutar el Device.</param>
        public void InitializeD3DDevice(Control control)
        {
            AspectRatio = (float)control.Width / control.Height;
            Width = control.Width;
            Height = control.Height;

            //Como en Managed DirectX, el garbage collector libera los objetos de DirectX a los que nadie les hizo Dispose.
            //Sin esto SharpDX los pierde: la memoria de video crece cada vez que se recrea algo sin liberarlo.
            //Necesita el Device con CreateFlags.Multithreaded, porque los libera el thread del finalizer.
            SharpDX.Configuration.EnableReleaseOnFinalizer = ReleaseOnFinalizer;

            direct3D = new SharpDX.Direct3D9.Direct3D();
            var caps = direct3D.GetDeviceCaps(0, DeviceType.Hardware);
            Console.WriteLine("Max primitive count:" + caps.MaxPrimitiveCount);

            CreateFlags flags;
            if ((caps.DeviceCaps & DeviceCaps.HWTransformAndLight) != 0)
            {
                flags = CreateFlags.HardwareVertexProcessing;
            }
            else
            {
                flags = CreateFlags.SoftwareVertexProcessing;
            }

            //Managed DirectX agregaba este flag siempre. Hace falta porque el garbage collector libera los objetos de
            //DirectX desde otro thread (ver ReleaseOnFinalizer); sin esa liberacion no hace falta, y sin el flag cada
            //llamada al Device es mas rapida.
            if (ReleaseOnFinalizer)
            {
                flags |= CreateFlags.Multithreaded;
            }

            d3dpp = CreatePresentationParameters();

            //Crear Graphics Device
            Device = new Device(direct3D, 0, DeviceType.Hardware, control.Handle, flags, d3dpp);
            UpdatePresentationParameters();
        }

        /// <summary>
        ///     Resetea el Device con otros parametros. Antes hay que liberar los recursos de Pool.Default.
        /// </summary>
        /// <param name="presentParameters">Nuevos parametros de presentacion.</param>
        public void Reset(PresentParameters presentParameters)
        {
            d3dpp = presentParameters;
            Device.Reset(d3dpp);
            UpdatePresentationParameters();
        }

        private void UpdatePresentationParameters()
        {
            using (var swapChain = Device.GetSwapChain(0))
            {
                PresentationParameters = swapChain.PresentParameters;
            }
        }

        private PresentParameters CreatePresentationParameters()
        {
            d3dpp = new PresentParameters();
            d3dpp.BackBufferFormat = Format.Unknown;
            d3dpp.SwapEffect = SwapEffect.Discard;
            d3dpp.Windowed = true;
            d3dpp.EnableAutoDepthStencil = true;
            d3dpp.AutoDepthStencilFormat = Format.D24S8;
            d3dpp.PresentationInterval = PresentInterval.Immediate;
            if (VSync)
            {
                d3dpp.PresentationInterval = PresentInterval.One;
            }

            //Antialiasing
            if (MultiSample != MultisampleType.None && direct3D.CheckDeviceMultisampleType(0, DeviceType.Hardware,
                    direct3D.GetAdapterDisplayMode(0).Format, true, MultiSample))
            {
                d3dpp.MultiSampleType = MultiSample;
                d3dpp.MultiSampleQuality = 0;
            }
            else
            {
                d3dpp.MultiSampleType = MultisampleType.None;
            }

            return d3dpp;
        }

        public void UpdateAspectRatioAndProjection(int width, int height)
        {
            AspectRatio = (float)width / height;
            Width = width;
            Height = height;
            //hay que actualizar tambien la matriz de proyeccion, sino sigue viendo mal.
            Device.SetTransform(TransformState.Projection, TGCMatrix
                .PerspectiveFovLH(FieldOfView, AspectRatio, ZNearPlaneDistance, ZFarPlaneDistance).ToMatrix());
            //FALTA TODO ESTO DE ABAJO....
            //DefaultValues();
            //Device.Reset(d3dpp);

            /*Viewport v = new Viewport();
            v.MaxZ = Device.Viewport.MaxZ;
            v.MinZ = Device.Viewport.MinZ;
            v.X = Device.Viewport.X;
            v.Y = Device.Viewport.Y;
            v.Width = Width;
            v.Height = Height;
            Device.Viewport = v;*/
        }

        public void FillModeWireFrame()
        {
            Device.SetRenderState(RenderState.FillMode, FillMode.Wireframe);
        }

        public void FillModeWireSolid()
        {
            Device.SetRenderState(RenderState.FillMode, FillMode.Solid);
        }

        /// <summary>
        ///     Guarda el back buffer en un archivo de imagen, y conviene llamarlo despues del EndScene y antes del
        ///     Present, que puede descartar su contenido.
        /// </summary>
        /// <param name="path">Archivo de imagen.</param>
        /// <param name="format">Formato de la imagen.</param>
        public void SaveScreenshot(string path, ImageFileFormat format)
        {
            var backBuffer = Device.GetBackBuffer(0, 0);
            var width = backBuffer.Description.Width;
            var height = backBuffer.Description.Height;

            //Se pasa a una superficie sin antialiasing antes de guardar, que es lo que documenta DirectX para leer un back buffer con multisample.
            var resolved = Surface.CreateRenderTarget(Device, width, height, backBuffer.Description.Format, MultisampleType.None, 0, false);
            Device.StretchRectangle(backBuffer, resolved, TextureFilter.None);
            Surface.ToFile(resolved, path, format);

            resolved.Dispose();
            backBuffer.Dispose();
        }

        public void Dispose()
        {
            Device.Dispose();
            direct3D?.Dispose();
            direct3D = null;
        }
    }
}
