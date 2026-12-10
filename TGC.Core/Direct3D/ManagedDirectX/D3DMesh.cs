using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SharpDX;
using SharpDX.Direct3D9;

namespace TGC.Core.Direct3D.ManagedDirectX
{
    /// <summary>
    ///     Mesh de D3DX (ID3DXMesh) con la misma interfaz que el Mesh de Managed DirectX: constructor, Box, Sphere,
    ///     Teapot, FromFile, NumberFaces, NumberVertices, Declaration, LockVertexBuffer con arrays, ComputeNormals, etc.
    ///     Adentro usa el Mesh de SharpDX (SharpDXMesh). SharpDX 4.2 solo trae la interfaz del mesh, sin las funciones
    ///     de D3DX para crearlo o calcular normales, y varios de sus metodos tienen la firma mal generada, asi que se
    ///     llama a d3dx9_43.dll (la misma que usa SharpDX para Effect, Font y Sprite) y a la tabla de metodos COM.
    /// </summary>
    public class D3DMesh : IDisposable
    {
        //Largo maximo de una declaracion de vertices, con el elemento final (MAX_FVF_DECL_SIZE).
        private const int MaxDeclarationLength = 65;

        //Posiciones de los metodos en la tabla COM de ID3DXBaseMesh e ID3DXMesh (d3dx9mesh.h).
        private const int SlotGetNumFaces = 4;
        private const int SlotGetNumVertices = 5;
        private const int SlotGetDeclaration = 7;
        private const int SlotCloneMesh = 12;
        private const int SlotLockVertexBuffer = 15;
        private const int SlotUnlockVertexBuffer = 16;
        private const int SlotLockIndexBuffer = 17;
        private const int SlotUnlockIndexBuffer = 18;
        private const int SlotGenerateAdjacency = 22;
        private const int SlotLockAttributeBuffer = 24;
        private const int SlotUnlockAttributeBuffer = 25;

        private static readonly Dictionary<IntPtr, Delegate> Methods = new Dictionary<IntPtr, Delegate>();

        //Datos del buffer de atributos mientras esta bloqueado.
        private IntPtr lockedAttributes;

        /// <summary>
        ///     Crea un mesh vacio (D3DXCreateMesh).
        /// </summary>
        /// <param name="numFaces">Cantidad de triangulos.</param>
        /// <param name="numVertices">Cantidad de vertices.</param>
        /// <param name="options">Opciones de creacion.</param>
        /// <param name="declaration">Declaracion de vertices, terminada en VertexElement.VertexDeclarationEnd.</param>
        /// <param name="device">Device de Direct3D.</param>
        public D3DMesh(int numFaces, int numVertices, MeshFlags options, VertexElement[] declaration, Device device)
        {
            Check(NativeMethods.D3DXCreateMesh(numFaces, numVertices, (int)options, declaration, device.NativePointer, out var mesh));
            SharpDXMesh = new Mesh(mesh);
        }

        /// <summary>
        ///     Envuelve un mesh de SharpDX.
        /// </summary>
        /// <param name="mesh">Mesh de SharpDX.</param>
        public D3DMesh(Mesh mesh)
        {
            SharpDXMesh = mesh;
        }

        /// <summary>
        ///     El mesh de SharpDX, para usar lo que no esta en esta clase.
        /// </summary>
        public Mesh SharpDXMesh { get; private set; }

        //Device del mesh, pedido una sola vez (ver Device).
        private Device device;

        /// <summary>
        ///     Device con el que se creo el mesh.
        /// </summary>
        /// <remarks>
        ///     Como en Managed DirectX, devuelve siempre el mismo objeto y se libera con el mesh. El Mesh.Device de SharpDX
        ///     crea un objeto nuevo y suma una referencia al device en cada llamada.
        /// </remarks>
        public Device Device => device ?? (device = SharpDXMesh.Device);

        /// <summary>
        ///     Cantidad de triangulos.
        /// </summary>
        public int NumberFaces => Method<GetCountDelegate>(SlotGetNumFaces)(SharpDXMesh.NativePointer);

        /// <summary>
        ///     Cantidad de vertices.
        /// </summary>
        public int NumberVertices => Method<GetCountDelegate>(SlotGetNumVertices)(SharpDXMesh.NativePointer);

        /// <summary>
        ///     Declaracion de vertices, incluido el elemento final.
        /// </summary>
        public VertexElement[] Declaration
        {
            get
            {
                var declaration = new VertexElement[MaxDeclarationLength];
                Check(Method<GetDeclarationDelegate>(SlotGetDeclaration)(SharpDXMesh.NativePointer, declaration));
                var end = VertexElement.VertexDeclarationEnd;
                var length = Array.FindIndex(declaration, e => e.Stream == end.Stream && e.Type == end.Type) + 1;
                Array.Resize(ref declaration, length);
                return declaration;
            }
        }

        /// <summary>
        ///     Vertex buffer del mesh. Hay que liberarlo (Dispose) despues de usarlo.
        /// </summary>
        public VertexBuffer VertexBuffer => SharpDXMesh.VertexBuffer;

        /// <summary>
        ///     Index buffer del mesh. Hay que liberarlo (Dispose) despues de usarlo.
        /// </summary>
        public IndexBuffer IndexBuffer => SharpDXMesh.IndexBuffer;

        /// <summary>
        ///     Indica si el mesh ya fue liberado.
        /// </summary>
        public bool Disposed => SharpDXMesh == null;

        /// <summary>
        ///     Se dispara al llamar a Dispose, antes de liberar el mesh.
        /// </summary>
        public event EventHandler Disposing;

        /// <summary>
        ///     Libera el mesh.
        /// </summary>
        public void Dispose()
        {
            if (SharpDXMesh == null)
            {
                return;
            }

            Disposing?.Invoke(this, EventArgs.Empty);
            device?.Dispose();
            device = null;
            SharpDXMesh.Dispose();
            SharpDXMesh = null;
        }

        /// <summary>
        ///     Crea una caja centrada en el origen (D3DXCreateBox).
        /// </summary>
        public static D3DMesh Box(Device device, float width, float height, float depth)
        {
            Check(NativeMethods.D3DXCreateBox(device.NativePointer, width, height, depth, out var mesh, IntPtr.Zero));
            return new D3DMesh(new Mesh(mesh));
        }

        /// <summary>
        ///     Crea una esfera centrada en el origen (D3DXCreateSphere).
        /// </summary>
        public static D3DMesh Sphere(Device device, float radius, int slices, int stacks)
        {
            Check(NativeMethods.D3DXCreateSphere(device.NativePointer, radius, slices, stacks, out var mesh, IntPtr.Zero));
            return new D3DMesh(new Mesh(mesh));
        }

        /// <summary>
        ///     Crea una tetera (D3DXCreateTeapot).
        /// </summary>
        public static D3DMesh Teapot(Device device)
        {
            Check(NativeMethods.D3DXCreateTeapot(device.NativePointer, out var mesh, IntPtr.Zero));
            return new D3DMesh(new Mesh(mesh));
        }

        /// <summary>
        ///     Carga un mesh de un archivo .x (D3DXLoadMeshFromX).
        /// </summary>
        public static D3DMesh FromFile(string filename, MeshFlags options, Device device)
        {
            Check(NativeMethods.D3DXLoadMeshFromXW(filename, (int)options, device.NativePointer, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out var mesh));
            return new D3DMesh(new Mesh(mesh));
        }

        /// <summary>
        ///     Dibuja un subset del mesh.
        /// </summary>
        public void DrawSubset(int attributeId)
        {
            SharpDXMesh.DrawSubset(attributeId);
        }

        /// <summary>
        ///     Bloquea el vertex buffer y devuelve una copia de sus vertices. Hay que llamar a UnlockVertexBuffer despues.
        /// </summary>
        /// <param name="typeVertex">Tipo de vertice.</param>
        /// <param name="flags">Flags de bloqueo.</param>
        /// <param name="ranks">Cantidad de vertices a leer.</param>
        /// <returns>Array de vertices del tipo indicado.</returns>
        public Array LockVertexBuffer(Type typeVertex, LockFlags flags, int ranks)
        {
            Check(Method<LockDelegate>(SlotLockVertexBuffer)(SharpDXMesh.NativePointer, (int)flags, out var data));
            return CopyToArray(data, typeVertex, ranks);
        }

        /// <summary>
        ///     Desbloquea el vertex buffer.
        /// </summary>
        public void UnlockVertexBuffer()
        {
            Check(Method<UnlockDelegate>(SlotUnlockVertexBuffer)(SharpDXMesh.NativePointer));
        }

        /// <summary>
        ///     Bloquea el index buffer y devuelve una copia de sus indices. Hay que llamar a UnlockIndexBuffer despues.
        /// </summary>
        /// <param name="typeIndex">Tipo de indice, short o int.</param>
        /// <param name="flags">Flags de bloqueo.</param>
        /// <param name="ranks">Cantidad de indices a leer.</param>
        /// <returns>Array de indices del tipo indicado.</returns>
        public Array LockIndexBuffer(Type typeIndex, LockFlags flags, int ranks)
        {
            Check(Method<LockDelegate>(SlotLockIndexBuffer)(SharpDXMesh.NativePointer, (int)flags, out var data));
            return CopyToArray(data, typeIndex, ranks);
        }

        /// <summary>
        ///     Desbloquea el index buffer.
        /// </summary>
        public void UnlockIndexBuffer()
        {
            Check(Method<UnlockDelegate>(SlotUnlockIndexBuffer)(SharpDXMesh.NativePointer));
        }

        /// <summary>
        ///     Copia un array de vertices al vertex buffer.
        /// </summary>
        public void SetVertexBufferData(object data, LockFlags flags)
        {
            Check(Method<LockDelegate>(SlotLockVertexBuffer)(SharpDXMesh.NativePointer, (int)flags, out var buffer));
            CopyFromArray((Array)data, buffer);
            UnlockVertexBuffer();
        }

        /// <summary>
        ///     Copia un array de indices al index buffer.
        /// </summary>
        public void SetIndexBufferData(object data, LockFlags flags)
        {
            Check(Method<LockDelegate>(SlotLockIndexBuffer)(SharpDXMesh.NativePointer, (int)flags, out var buffer));
            CopyFromArray((Array)data, buffer);
            UnlockIndexBuffer();
        }

        /// <summary>
        ///     Bloquea el buffer de atributos y devuelve una copia: el subset de cada triangulo. Hay que llamar a
        ///     UnlockAttributeBuffer despues; con el array como parametro, guarda los cambios.
        /// </summary>
        public int[] LockAttributeBufferArray(LockFlags flags)
        {
            Check(Method<LockDelegate>(SlotLockAttributeBuffer)(SharpDXMesh.NativePointer, (int)flags, out lockedAttributes));
            return (int[])CopyToArray(lockedAttributes, typeof(int), NumberFaces);
        }

        /// <summary>
        ///     Guarda en el buffer de atributos el array obtenido con LockAttributeBufferArray y lo desbloquea.
        /// </summary>
        public void UnlockAttributeBuffer(int[] attributeBuffer)
        {
            CopyFromArray(attributeBuffer, lockedAttributes);
            UnlockAttributeBuffer();
        }

        /// <summary>
        ///     Desbloquea el buffer de atributos sin cambiarlo.
        /// </summary>
        public void UnlockAttributeBuffer()
        {
            Check(Method<UnlockDelegate>(SlotUnlockAttributeBuffer)(SharpDXMesh.NativePointer));
        }

        /// <summary>
        ///     Calcula la adyacencia de los triangulos: tres enteros por triangulo.
        /// </summary>
        /// <param name="epsilon">Distancia por debajo de la cual dos vertices se consideran iguales.</param>
        /// <param name="adjacency">Array de tamano tres veces la cantidad de triangulos, donde se escribe el resultado.</param>
        public void GenerateAdjacency(float epsilon, int[] adjacency)
        {
            Check(Method<GenerateAdjacencyDelegate>(SlotGenerateAdjacency)(SharpDXMesh.NativePointer, epsilon, adjacency));
        }

        /// <summary>
        ///     Calcula las normales de los vertices (D3DXComputeNormals).
        /// </summary>
        public void ComputeNormals()
        {
            Check(NativeMethods.D3DXComputeNormals(SharpDXMesh.NativePointer, null));
        }

        /// <summary>
        ///     Calcula las normales de los vertices usando la adyacencia de los triangulos (D3DXComputeNormals).
        /// </summary>
        public void ComputeNormals(int[] adjacency)
        {
            Check(NativeMethods.D3DXComputeNormals(SharpDXMesh.NativePointer, adjacency));
        }

        /// <summary>
        ///     Crea una copia del mesh con otra declaracion de vertices u otras opciones.
        /// </summary>
        public D3DMesh Clone(MeshFlags options, VertexElement[] declaration, Device device)
        {
            Check(Method<CloneMeshDelegate>(SlotCloneMesh)(SharpDXMesh.NativePointer, (int)options, declaration, device.NativePointer, out var clone));
            return new D3DMesh(new Mesh(clone));
        }

        private T Method<T>(int slot) where T : class
        {
            var table = Marshal.ReadIntPtr(SharpDXMesh.NativePointer);
            var function = Marshal.ReadIntPtr(table, slot * IntPtr.Size);
            lock (Methods)
            {
                if (!Methods.TryGetValue(function, out var method))
                {
                    method = Marshal.GetDelegateForFunctionPointer(function, typeof(T));
                    Methods[function] = method;
                }

                return (T)(object)method;
            }
        }

        private static Array CopyToArray(IntPtr source, Type elementType, int count)
        {
            var array = Array.CreateInstance(elementType, count);
            var handle = GCHandle.Alloc(array, GCHandleType.Pinned);
            try
            {
                Utilities.CopyMemory(handle.AddrOfPinnedObject(), source, count * Marshal.SizeOf(elementType));
            }
            finally
            {
                handle.Free();
            }

            return array;
        }

        private static void CopyFromArray(Array array, IntPtr destination)
        {
            var handle = GCHandle.Alloc(array, GCHandleType.Pinned);
            try
            {
                Utilities.CopyMemory(destination, handle.AddrOfPinnedObject(), array.Length * Marshal.SizeOf(array.GetType().GetElementType()));
            }
            finally
            {
                handle.Free();
            }
        }

        private static void Check(int result)
        {
            new Result(result).CheckError();
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetCountDelegate(IntPtr self);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDeclarationDelegate(IntPtr self, [Out] VertexElement[] declaration);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int LockDelegate(IntPtr self, int flags, out IntPtr data);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int UnlockDelegate(IntPtr self);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GenerateAdjacencyDelegate(IntPtr self, float epsilon, [Out] int[] adjacency);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CloneMeshDelegate(IntPtr self, int options, VertexElement[] declaration, IntPtr device, out IntPtr cloneMesh);

        private static class NativeMethods
        {
            private const string D3DX = "d3dx9_43.dll";

            [DllImport(D3DX)]
            public static extern int D3DXCreateMesh(int numFaces, int numVertices, int options, VertexElement[] declaration, IntPtr device, out IntPtr mesh);

            [DllImport(D3DX)]
            public static extern int D3DXCreateBox(IntPtr device, float width, float height, float depth, out IntPtr mesh, IntPtr adjacency);

            [DllImport(D3DX)]
            public static extern int D3DXCreateSphere(IntPtr device, float radius, int slices, int stacks, out IntPtr mesh, IntPtr adjacency);

            [DllImport(D3DX)]
            public static extern int D3DXCreateTeapot(IntPtr device, out IntPtr mesh, IntPtr adjacency);

            [DllImport(D3DX, CharSet = CharSet.Unicode)]
            public static extern int D3DXLoadMeshFromXW(string filename, int options, IntPtr device, IntPtr adjacency, IntPtr materials, IntPtr effectInstances, IntPtr numMaterials, out IntPtr mesh);

            [DllImport(D3DX)]
            public static extern int D3DXComputeNormals(IntPtr mesh, int[] adjacency);
        }
    }
}
