using Diorama.Core.Filetypes.TEXTURES;
using Diorama.Editor;
using OpenTK.Graphics.OpenGL4;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diorama.Rendering
{
    public class RenderTexture
    {
        public int Handle;

        public string Name { get => Original?.Header?.Name=="UnnamedImage" && !string.IsNullOrEmpty(GscName)?GscName:Original?.Header?.Name ?? ""; }

        public string GscName;

        public bool Deleted { get; private set; } = false;

        public TextureTarget Target { get; private set; } = TextureTarget.Texture2D;

        public void Delete()
        {
            Original?.Header?.Name = "DELETED TEXTURE";
            Deleted = true;
        }

        public NuTexture Original;

        private static RenderTexture whiteTexture;
        public static RenderTexture GetWhiteTexture()
        {
            if (whiteTexture == null)
            {
                whiteTexture = new RenderTexture();
                whiteTexture.CreateWhiteTexture();
            }

            return whiteTexture;
        }

        private static RenderTexture invalidTexture;
        public static RenderTexture GetInvalidTexture()
        {
            if (invalidTexture == null)
            {
                invalidTexture = new RenderTexture();
                invalidTexture.CreateTextureFromData(new byte[] { 255, 0, 255, 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 0, 255, 255}, 2, 2); // pink/black checkerboard pattern
            }
            return invalidTexture;
        }

        public RenderTexture() : this(TextureTarget.Texture2D) { }
        private RenderTexture(TextureTarget target)
        {
            Target=target;
            Handle = GL.GenTexture();

            Use();
        }

        public void Use(TextureUnit unit = TextureUnit.Texture0)
        {
            GL.ActiveTexture(unit);
            if (Deleted)
            {
                GL.BindTexture(Target, GetInvalidTexture().Handle);
                return;
            }
            GL.BindTexture(Target, Handle);
        }

        private void CreateTextureFromData(byte[] data, int width, int height)
        {
            GL.TexImage2D(
                TextureTarget.Texture2D,
                0,
                PixelInternalFormat.Rgba8,
                width,
                height,
                0,
                PixelFormat.Rgba,
                PixelType.UnsignedByte,
                data);

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
        }

        private void CreateWhiteTexture() => CreateTextureFromData(new byte[] { 255, 255, 255, 255 }, 1, 1);

        public void Reload(NuTexture texture)
        {
            var requested=texture.IsCubemap ? TextureTarget.TextureCubeMap : TextureTarget.Texture2D;
            if(requested!=Target)throw new InvalidDataException("Use a matching 2D or cubemap texture slot.");
            Use();

            int blockSize = 0;
            int uncompressedPixelSize = 0;
            InternalFormat compressionFormat;
            // DDS_V65_UPLOAD: correctly match DDS FourCC, DX10 DXGI format, pixel layout and mip sizes.
            PixelFormat uploadPixelFormat = PixelFormat.Rgba;
            PixelType uploadPixelType = PixelType.UnsignedByte;
            switch (texture.FourCC)
            {
                case 0x31545844: // DXT1 / BC1
                    compressionFormat = texture.Discriminator1 == 0x48504c41
                        ? InternalFormat.CompressedRgbaS3tcDxt1Ext
                        : InternalFormat.CompressedRgbS3tcDxt1Ext;
                    blockSize = 8;
                    break;
                case 0x33545844: // DXT3 / BC2
                case 0x32545844: // DXT2 (premultiplied DXT3)
                    compressionFormat = InternalFormat.CompressedRgbaS3tcDxt3Ext;
                    blockSize = 16;
                    break;
                case 0x35545844: // DXT5 / BC3
                case 0x34545844: // DXT4 (premultiplied DXT5)
                    compressionFormat = InternalFormat.CompressedRgbaS3tcDxt5Ext;
                    blockSize = 16;
                    break;
                case 0x31495441: // ATI1 / BC4
                    compressionFormat = (InternalFormat)0x8DBB;
                    blockSize = 8;
                    break;
                case 0x32495441: // ATI2 / BC5
                    compressionFormat = (InternalFormat)0x8DBD;
                    blockSize = 16;
                    break;
                case 0x74: // Legacy float RGBA32
                    compressionFormat = InternalFormat.Rgba32f;
                    uncompressedPixelSize = 16;
                    uploadPixelType = PixelType.Float;
                    break;
                case 0: // Legacy uncompressed DDS: masks dictate BGRA versus RGBA.
                    if (texture.ImageHeader == null || texture.ImageHeader.Length < 108)
                        throw new NotSupportedException("DDS file has an incomplete pixel-format header.");
                    int bits = BitConverter.ToInt32(texture.ImageHeader, 88);
                    uint redMask = BitConverter.ToUInt32(texture.ImageHeader, 92);
                    if (bits == 32 || bits == 24)
                    {
                        compressionFormat = bits == 32 ? InternalFormat.Rgba8 : InternalFormat.Rgb8;
                        uncompressedPixelSize = bits / 8;
                        uploadPixelFormat = redMask == 0x00ff0000 ?
                            (bits == 32 ? PixelFormat.Bgra : PixelFormat.Bgr) :
                            (bits == 32 ? PixelFormat.Rgba : PixelFormat.Rgb);
                    }
                    else if (bits == 8)
                    {
                        compressionFormat = (InternalFormat)0x8229; // GL_R8
                        uncompressedPixelSize = 1;
                        uploadPixelFormat = PixelFormat.Red;
                    }
                    else
                        throw new NotSupportedException($"Uncompressed DDS with {bits}-bit pixels is not supported yet. Use RGBA8 / BGRA8, DXT1, DXT3 or DXT5.");
                    break;
                case 0x30315844: // DX10 DDS (DXGI_FORMAT)
                    switch (texture.Dx10Format)
                    {
                        case 70: case 71: case 72: // BC1
                            compressionFormat = (InternalFormat)0x83F1;
                            blockSize = 8;
                            break;
                        case 73: case 74: case 75: // BC2
                            compressionFormat = (InternalFormat)0x83F2;
                            blockSize = 16;
                            break;
                        case 76: case 77: case 78: // BC3
                            compressionFormat = (InternalFormat)0x83F3;
                            blockSize = 16;
                            break;
                        case 79: case 80: // BC4 UNORM
                            compressionFormat = (InternalFormat)0x8DBB;
                            blockSize = 8;
                            break;
                        case 81: // BC4 SNORM
                            compressionFormat = (InternalFormat)0x8DBC;
                            blockSize = 8;
                            break;
                        case 82: case 83: // BC5 UNORM
                            compressionFormat = (InternalFormat)0x8DBD;
                            blockSize = 16;
                            break;
                        case 84: // BC5 SNORM
                            compressionFormat = (InternalFormat)0x8DBE;
                            blockSize = 16;
                            break;
                        case 94: case 95: // BC6H unsigned float
                            compressionFormat = (InternalFormat)0x8E8F;
                            blockSize = 16;
                            break;
                        case 96: // BC6H signed float
                            compressionFormat = (InternalFormat)0x8E8E;
                            blockSize = 16;
                            break;
                        case 97: case 98: // BC7 UNORM
                            compressionFormat = (InternalFormat)0x8E8C;
                            blockSize = 16;
                            break;
                        case 99: // BC7 SRGB
                            compressionFormat = (InternalFormat)0x8E8D;
                            blockSize = 16;
                            break;
                        case 28: case 29: // RGBA8
                            compressionFormat = InternalFormat.Rgba8;
                            uncompressedPixelSize = 4;
                            break;
                        case 87: case 88: case 91: case 93: // BGRA8, BGRX8
                            compressionFormat = InternalFormat.Rgba8;
                            uncompressedPixelSize = 4;
                            uploadPixelFormat = PixelFormat.Bgra;
                            break;
                        case 61: // R8
                            compressionFormat = (InternalFormat)0x8229;
                            uncompressedPixelSize = 1;
                            uploadPixelFormat = PixelFormat.Red;
                            break;
                        case 10: // R16G16B16A16_FLOAT
                            compressionFormat = (InternalFormat)0x881A; // RGBA16F
                            uncompressedPixelSize = 8;
                            uploadPixelType = PixelType.HalfFloat;
                            break;
                        case 2: // R32G32B32A32_FLOAT
                            compressionFormat = InternalFormat.Rgba32f;
                            uncompressedPixelSize = 16;
                            uploadPixelType = PixelType.Float;
                            break;
                        default:
                            throw new NotSupportedException($"DX10 DDS format {texture.Dx10Format} is not supported by the preview renderer. Try BC1/BC3/BC7 or RGBA8.");
                    }
                    break;
                default:
                    throw new NotSupportedException($"Unknown DDS FourCC 0x{texture.FourCC:X8}; supported types include DXT1/3/5, BC formats, and uncompressed RGBA/BGRA.");
            }
            GL.TexParameter(Target, TextureParameterName.TextureBaseLevel, 0);
            GL.TexParameter(Target, TextureParameterName.TextureMaxLevel, Math.Max(0, texture.MipCount - 1));
            GL.TexParameter(Target, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            GL.TexParameter(Target, TextureParameterName.TextureMinFilter, (int)(texture.MipCount > 1 ? TextureMinFilter.LinearMipmapLinear : TextureMinFilter.Linear));
            GL.TexParameter(Target, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
            GL.TexParameter(Target, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

            if (Target == TextureTarget.TextureCubeMap)
            {
                GL.TexParameter(Target,TextureParameterName.TextureWrapS,(int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(Target,TextureParameterName.TextureWrapT,(int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(
                    Target,
                    TextureParameterName.TextureWrapR,
                    (int)TextureWrapMode.ClampToEdge);
            }

            if (Target == TextureTarget.Texture2D)
            {
                UploadFace(texture, Target, 0, compressionFormat, blockSize, uncompressedPixelSize, uploadPixelFormat, uploadPixelType);
            }
            else if (Target == TextureTarget.TextureCubeMap)
            {
                TextureTarget[] faces =
                [
                    TextureTarget.TextureCubeMapPositiveX,
                    TextureTarget.TextureCubeMapNegativeX,
                    TextureTarget.TextureCubeMapPositiveY,
                    TextureTarget.TextureCubeMapNegativeY,
                    TextureTarget.TextureCubeMapPositiveZ,
                    TextureTarget.TextureCubeMapNegativeZ
                ];

                int offset = 0;

                foreach (TextureTarget face in faces)
                {
                    offset = UploadFace(
                        texture,
                        face,
                        offset,
                        compressionFormat,
                        blockSize,
                        uncompressedPixelSize, uploadPixelFormat, uploadPixelType);
                }
            }
            // Build a filtered preview on the GPU only. Preserve supplied mip chains.
            if (Target == TextureTarget.TextureCubeMap && texture.MipCount <= 1 &&
                texture.Width > 1 && !texture.IsCompressed)
            {
                GL.TexParameter(Target, TextureParameterName.TextureMaxLevel, (int)Math.Log2(texture.Width));
                GL.GenerateMipmap(GenerateMipmapTarget.TextureCubeMap);
                GL.TexParameter(Target, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear);
            }
            Original = texture;
        }

        private int UploadFace(
            NuTexture texture,
            TextureTarget faceTarget,
            int offset,
            InternalFormat compressionFormat,
            int blockSize,
            int uncompressedPixelSize,
            PixelFormat uncompressedFormat,
            PixelType uncompressedType)
        {
            int width = texture.Width;
            int height = texture.Height;

            if (width == 0 && height == 0) return offset;

            for (int mip = 0; mip < texture.MipCount; mip++)
            {
                int w = Math.Max(1, width);
                int h = Math.Max(1, height);

                int mipSize;

                if (texture.IsCompressed)
                {
                    int bw = (w + 3) / 4;
                    int bh = (h + 3) / 4;

                    mipSize = bw * bh * blockSize;

                    GL.CompressedTexImage2D(
                        faceTarget,
                        mip,
                        compressionFormat,
                        w,
                        h,
                        0,
                        mipSize,
                        texture.Data.AsSpan(offset, mipSize).ToArray()
                    );
                }
                else
                {
                    mipSize = checked(w * h * uncompressedPixelSize);
                    GL.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
                    GL.TexImage2D(
                        faceTarget,
                        mip,
                        (PixelInternalFormat)compressionFormat,
                        w,
                        h,
                        0,
                        uncompressedFormat,
                        uncompressedType,
                        texture.Data.AsSpan(offset, mipSize).ToArray()
                    );
                    GL.PixelStore(PixelStoreParameter.UnpackAlignment, 4);
                }

                offset += mipSize;

                width /= 2;
                height /= 2;
            }

            return offset;
        }

        public static RenderTexture FromNuTexture(NuTexture texture)
        {
            RenderTexture renderTexture = new RenderTexture(texture.IsCubemap && texture.Data!=null ? TextureTarget.TextureCubeMap : TextureTarget.Texture2D);

            renderTexture.Original = texture;

            renderTexture.GscName = texture.Header.Name;

            

            if (texture.Data == null)
            {
                renderTexture.CreateWhiteTexture();
                return renderTexture;
            }

            renderTexture.Reload(texture);

            

            return renderTexture;
        }
    }
}
