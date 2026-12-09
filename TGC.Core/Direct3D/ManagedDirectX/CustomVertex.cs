using System.Runtime.InteropServices;
using Microsoft.DirectX;
using Microsoft.DirectX.Direct3D;

namespace TGC.Core.Direct3D.ManagedDirectX
{
    /// <summary>
    ///     Formatos de vertice predefinidos, con los mismos nombres, campos y memoria que los de Managed DirectX.
    ///     El color es un int ARGB, como devuelve Color.ToArgb().
    /// </summary>
    public static class CustomVertex
    {
        /// <summary>
        ///     Vertice con posicion y color.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PositionColored
        {
            /// <summary>Formato de vertice (FVF) para Device.VertexFormat.</summary>
            public const VertexFormats Format = VertexFormats.Position | VertexFormats.Diffuse;

            /// <summary>Posicion en X.</summary>
            public float X;

            /// <summary>Posicion en Y.</summary>
            public float Y;

            /// <summary>Posicion en Z.</summary>
            public float Z;

            /// <summary>Color ARGB, como devuelve Color.ToArgb().</summary>
            public int Color;

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionColored(float x, float y, float z, int color)
            {
                X = x;
                Y = y;
                Z = z;
                Color = color;
            }

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionColored(Vector3 position, int color) : this(position.X, position.Y, position.Z, color)
            {
            }

            /// <summary>Tamano del vertice en bytes.</summary>
            public static int StrideSize => Marshal.SizeOf(typeof(PositionColored));

            /// <summary>Posicion del vertice.</summary>
            public Vector3 Position
            {
                get => new Vector3(X, Y, Z);
                set
                {
                    X = value.X;
                    Y = value.Y;
                    Z = value.Z;
                }
            }
        }

        /// <summary>
        ///     Vertice con posicion y coordenadas de textura.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PositionTextured
        {
            /// <summary>Formato de vertice (FVF) para Device.VertexFormat.</summary>
            public const VertexFormats Format = VertexFormats.Position | VertexFormats.Texture1;

            /// <summary>Posicion en X.</summary>
            public float X;

            /// <summary>Posicion en Y.</summary>
            public float Y;

            /// <summary>Posicion en Z.</summary>
            public float Z;

            /// <summary>Coordenada de textura U.</summary>
            public float Tu;

            /// <summary>Coordenada de textura V.</summary>
            public float Tv;

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionTextured(float x, float y, float z, float u, float v)
            {
                X = x;
                Y = y;
                Z = z;
                Tu = u;
                Tv = v;
            }

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionTextured(Vector3 position, float u, float v) : this(position.X, position.Y, position.Z, u, v)
            {
            }

            /// <summary>Tamano del vertice en bytes.</summary>
            public static int StrideSize => Marshal.SizeOf(typeof(PositionTextured));

            /// <summary>Posicion del vertice.</summary>
            public Vector3 Position
            {
                get => new Vector3(X, Y, Z);
                set
                {
                    X = value.X;
                    Y = value.Y;
                    Z = value.Z;
                }
            }
        }

        /// <summary>
        ///     Vertice con posicion, color y coordenadas de textura.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PositionColoredTextured
        {
            /// <summary>Formato de vertice (FVF) para Device.VertexFormat.</summary>
            public const VertexFormats Format = VertexFormats.Position | VertexFormats.Diffuse | VertexFormats.Texture1;

            /// <summary>Posicion en X.</summary>
            public float X;

            /// <summary>Posicion en Y.</summary>
            public float Y;

            /// <summary>Posicion en Z.</summary>
            public float Z;

            /// <summary>Color ARGB, como devuelve Color.ToArgb().</summary>
            public int Color;

            /// <summary>Coordenada de textura U.</summary>
            public float Tu;

            /// <summary>Coordenada de textura V.</summary>
            public float Tv;

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionColoredTextured(float x, float y, float z, int color, float u, float v)
            {
                X = x;
                Y = y;
                Z = z;
                Color = color;
                Tu = u;
                Tv = v;
            }

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionColoredTextured(Vector3 position, int color, float u, float v)
                : this(position.X, position.Y, position.Z, color, u, v)
            {
            }

            /// <summary>Tamano del vertice en bytes.</summary>
            public static int StrideSize => Marshal.SizeOf(typeof(PositionColoredTextured));

            /// <summary>Posicion del vertice.</summary>
            public Vector3 Position
            {
                get => new Vector3(X, Y, Z);
                set
                {
                    X = value.X;
                    Y = value.Y;
                    Z = value.Z;
                }
            }
        }

        /// <summary>
        ///     Vertice con posicion y normal.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PositionNormal
        {
            /// <summary>Formato de vertice (FVF) para Device.VertexFormat.</summary>
            public const VertexFormats Format = VertexFormats.Position | VertexFormats.Normal;

            /// <summary>Posicion en X.</summary>
            public float X;

            /// <summary>Posicion en Y.</summary>
            public float Y;

            /// <summary>Posicion en Z.</summary>
            public float Z;

            /// <summary>Normal en X.</summary>
            public float Nx;

            /// <summary>Normal en Y.</summary>
            public float Ny;

            /// <summary>Normal en Z.</summary>
            public float Nz;

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionNormal(float x, float y, float z, float nx, float ny, float nz)
            {
                X = x;
                Y = y;
                Z = z;
                Nx = nx;
                Ny = ny;
                Nz = nz;
            }

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionNormal(Vector3 position, Vector3 normal)
                : this(position.X, position.Y, position.Z, normal.X, normal.Y, normal.Z)
            {
            }

            /// <summary>Tamano del vertice en bytes.</summary>
            public static int StrideSize => Marshal.SizeOf(typeof(PositionNormal));

            /// <summary>Posicion del vertice.</summary>
            public Vector3 Position
            {
                get => new Vector3(X, Y, Z);
                set
                {
                    X = value.X;
                    Y = value.Y;
                    Z = value.Z;
                }
            }

            /// <summary>Normal del vertice.</summary>
            public Vector3 Normal
            {
                get => new Vector3(Nx, Ny, Nz);
                set
                {
                    Nx = value.X;
                    Ny = value.Y;
                    Nz = value.Z;
                }
            }
        }

        /// <summary>
        ///     Vertice con posicion, normal y coordenadas de textura.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PositionNormalTextured
        {
            /// <summary>Formato de vertice (FVF) para Device.VertexFormat.</summary>
            public const VertexFormats Format = VertexFormats.Position | VertexFormats.Normal | VertexFormats.Texture1;

            /// <summary>Posicion en X.</summary>
            public float X;

            /// <summary>Posicion en Y.</summary>
            public float Y;

            /// <summary>Posicion en Z.</summary>
            public float Z;

            /// <summary>Normal en X.</summary>
            public float Nx;

            /// <summary>Normal en Y.</summary>
            public float Ny;

            /// <summary>Normal en Z.</summary>
            public float Nz;

            /// <summary>Coordenada de textura U.</summary>
            public float Tu;

            /// <summary>Coordenada de textura V.</summary>
            public float Tv;

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionNormalTextured(float x, float y, float z, float nx, float ny, float nz, float u, float v)
            {
                X = x;
                Y = y;
                Z = z;
                Nx = nx;
                Ny = ny;
                Nz = nz;
                Tu = u;
                Tv = v;
            }

            /// <summary>Crea un vertice con los valores indicados.</summary>
            public PositionNormalTextured(Vector3 position, Vector3 normal, float u, float v)
                : this(position.X, position.Y, position.Z, normal.X, normal.Y, normal.Z, u, v)
            {
            }

            /// <summary>Tamano del vertice en bytes.</summary>
            public static int StrideSize => Marshal.SizeOf(typeof(PositionNormalTextured));

            /// <summary>Posicion del vertice.</summary>
            public Vector3 Position
            {
                get => new Vector3(X, Y, Z);
                set
                {
                    X = value.X;
                    Y = value.Y;
                    Z = value.Z;
                }
            }

            /// <summary>Normal del vertice.</summary>
            public Vector3 Normal
            {
                get => new Vector3(Nx, Ny, Nz);
                set
                {
                    Nx = value.X;
                    Ny = value.Y;
                    Nz = value.Z;
                }
            }
        }
    }
}
