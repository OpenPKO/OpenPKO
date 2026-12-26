using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Godot;
using Godot.Collections;
using Array = Godot.Collections.Array;

namespace OpenPKO.Client.Rendering.Models.Cache;

public static class SurfaceData
{
    private const double Epsilon = 0.00001;

    private const ulong FormatVersionMask = 0xFF;

    private const int WeightsPerGroup = 4;

    private const float TangentBias = 1f / 32767f;

    private static readonly int FormatVersionShift = (int)Mesh.ArrayFormat.CompressFlagsBase + 10;

    private static readonly Vector3 SmallSize = new Vector3((float)Epsilon, (float)Epsilon, (float)Epsilon);

    public static Dictionary? CreateFromArrays(Mesh.PrimitiveType primitive, Array arrays,
        Mesh.ArrayFormat compressFormat)
    {
        if (arrays.Count != (int)Mesh.ArrayType.Max
            || arrays[(int)Mesh.ArrayType.Vertex].VariantType != Variant.Type.PackedVector3Array)
        {
            return null;
        }

        var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();

        if (vertices.Length == 0
            || ReadFormat(arrays, vertices.Length, (ulong)compressFormat) is not { } format)
        {
            return null;
        }

        var indexCount = arrays[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil
            ? 0
            : arrays[(int)Mesh.ArrayType.Index].AsInt32Array().Length;
        var layout = new Layout(format, vertices.Length, indexCount);
        var surface = new Surface(layout);

        if (!surface.Write(arrays, vertices))
        {
            return null;
        }

        var data = new Dictionary
        {
            ["format"] = format,
            ["primitive"] = (int)primitive,
            ["vertex_data"] = surface.VertexData,
            ["vertex_count"] = vertices.Length,
        };

        if (surface.SkinData.Length > 0)
        {
            data["skin_data"] = surface.SkinData;
        }

        if (surface.AttributeData.Length > 0)
        {
            data["attribute_data"] = surface.AttributeData;
        }

        data["aabb"] = surface.Bounds;
        data["uv_scale"] = surface.UvScale;

        if (indexCount > 0)
        {
            data["index_data"] = surface.IndexData;
            data["index_count"] = indexCount;
        }

        if (surface.BoneBounds.Count > 0)
        {
            data["bone_aabbs"] = new Array(surface.BoneBounds.ConvertAll(bounds => (Variant)bounds));
        }

        return data;
    }

    private static ulong? ReadFormat(Array arrays, int vertexCount, ulong compressFormat)
    {
        var format = 0UL;

        for (var i = 0; i < arrays.Count; i++)
        {
            if (arrays[i].VariantType == Variant.Type.Nil)
            {
                continue;
            }

            if (i is >= (int)Mesh.ArrayType.Custom0 and <= (int)Mesh.ArrayType.Custom3)
            {
                return null;
            }

            format |= 1UL << i;

            switch ((Mesh.ArrayType)i)
            {
                case Mesh.ArrayType.Normal when arrays[(int)Mesh.ArrayType.Tangent].VariantType == Variant.Type.Nil:
                    format |= (ulong)Mesh.ArrayFormat.FormatTangent;

                    break;
                case Mesh.ArrayType.Bones:
                    if (arrays[i].VariantType != Variant.Type.PackedInt32Array)
                    {
                        return null;
                    }

                    if (arrays[i].AsInt32Array().Length / (WeightsPerGroup * 2) == vertexCount)
                    {
                        format |= (ulong)Mesh.ArrayFormat.FlagUse8BoneWeights;
                    }

                    break;
            }
        }

        const ulong arrayMask = (1UL << (int)Mesh.ArrayType.Max) - 1UL;

        format |= ~arrayMask & compressFormat;
        format &= ~(FormatVersionMask << FormatVersionShift);
        format |= 1UL << FormatVersionShift;

        var isCompressed = (format & (ulong)Mesh.ArrayFormat.FlagCompressAttributes) != 0;

        if ((format & (ulong)Mesh.ArrayFormat.FlagUse2DVertices) != 0
            || (isCompressed && (format & (ulong)Mesh.ArrayFormat.FormatNormal) == 0
                             && (format & (ulong)Mesh.ArrayFormat.FormatTangent) != 0))
        {
            return null;
        }

        return format;
    }

    private static bool Has(ulong format, Mesh.ArrayFormat flag)
    {
        return (format & (ulong)flag) != 0;
    }

    private static Vector3 ToVector3(Vector4 vector)
    {
        return new Vector3(vector.X, vector.Y, vector.Z);
    }

    private static ushort ToUnorm16(float value)
    {
        return (ushort)Math.Clamp(value * 65535f, 0f, 65535f);
    }

    private static Vector2 EncodeTangent(Vector3 tangent, float sign)
    {
        var encoded = tangent.OctahedronEncode();

        encoded.Y = encoded.Y > TangentBias ? encoded.Y : TangentBias;
        encoded.Y = encoded.Y * 0.5f + 0.5f;
        encoded.Y = sign >= 0f ? encoded.Y : 1 - encoded.Y;

        return encoded;
    }

    private static Vector4 CreateTangent(Vector3 normal)
    {
        var tangent = new Vector3(normal.Z, -normal.X, normal.Y).Cross(normal.Normalized()).Normalized();

        return new Vector4(tangent.X, tangent.Y, tangent.Z, 1f);
    }

    private static void GetAxisAngle(Vector3 normal, Vector4 tangent, out float angle, out Vector3 axis)
    {
        var rows = new Vector3[3];

        rows[2] = normal.Normalized();
        rows[0] = new Vector3(tangent.X, tangent.Y, tangent.Z).Normalized();
        rows[1] = rows[2].Cross(rows[0]).Normalized();

        GetBasisAxisAngle(rows, out axis, out var rotation);

        angle = tangent.W < 0f
            ? (float)Math.Clamp((1.0 - rotation / Math.PI) * 0.5, 0.0, 0.49999)
            : (float)Math.Clamp(rotation / Math.PI * 0.5 + 0.5, 0.500008, 1.0);
    }

    private static bool IsZeroApprox(float value)
    {
        return Math.Abs(value) < Epsilon;
    }

    private static void GetBasisAxisAngle(Vector3[] rows, out Vector3 axis, out float angle)
    {
        if (IsZeroApprox(rows[0][1] - rows[1][0]) && IsZeroApprox(rows[0][2] - rows[2][0])
                                                  && IsZeroApprox(rows[1][2] - rows[2][1]))
        {
            if (IsZeroApprox(rows[0][1]) && IsZeroApprox(rows[0][2]) && IsZeroApprox(rows[1][0])
                && IsZeroApprox(rows[1][2]) && IsZeroApprox(rows[2][0]) && IsZeroApprox(rows[2][1])
                && Math.Abs(rows[0][0] + rows[1][1] + rows[2][2] - 3) < 3 * Epsilon)
            {
                axis = new Vector3(0, 1, 0);
                angle = 0;

                return;
            }

            axis = ReadHalfTurnAxis(rows);
            angle = (float)Math.PI;

            return;
        }

        double length = MathF.Sqrt((rows[2][1] - rows[1][2]) * (rows[2][1] - rows[1][2])
                                   + (rows[0][2] - rows[2][0]) * (rows[0][2] - rows[2][0])
                                   + (rows[1][0] - rows[0][1]) * (rows[1][0] - rows[0][1]));

        if (Math.Abs(length) < Epsilon)
        {
            length = 1;
        }

        axis = new Vector3((float)((rows[2][1] - rows[1][2]) / length), (float)((rows[0][2] - rows[2][0]) / length),
            (float)((rows[1][0] - rows[0][1]) / length));

        var cosine = (rows[0][0] + rows[1][1] + rows[2][2] - 1) / 2;

        angle = cosine < -1 ? (float)Math.PI : cosine > 1 ? 0 : (float)Math.Acos(cosine);
    }

    private static Vector3 ReadHalfTurnAxis(Vector3[] rows)
    {
        const float halfSqrtTwo = (float)0.7071067811865475244008443621048490;
        var xx = (rows[0][0] + 1) / 2;
        var yy = (rows[1][1] + 1) / 2;
        var zz = (rows[2][2] + 1) / 2;
        var xy = (rows[0][1] + rows[1][0]) / 4;
        var xz = (rows[0][2] + rows[2][0]) / 4;
        var yz = (rows[1][2] + rows[2][1]) / 4;

        if (xx > yy && xx > zz)
        {
            if (xx < Epsilon)
            {
                return new Vector3(0, halfSqrtTwo, halfSqrtTwo);
            }

            var x = MathF.Sqrt(xx);

            return new Vector3(x, xy / x, xz / x);
        }

        if (yy > zz)
        {
            if (yy < Epsilon)
            {
                return new Vector3(halfSqrtTwo, 0, halfSqrtTwo);
            }

            var y = MathF.Sqrt(yy);

            return new Vector3(xy / y, y, yz / y);
        }

        if (zz < Epsilon)
        {
            return new Vector3(halfSqrtTwo, halfSqrtTwo, 0);
        }

        var z = MathF.Sqrt(zz);

        return new Vector3(xz / z, yz / z, z);
    }

    private record Layout
    {
        public Layout(ulong format, int vertexCount, int indexCount)
        {
            Format = format;
            VertexCount = vertexCount;
            IndexCount = indexCount;
            IsCompressed = SurfaceData.Has(format, Mesh.ArrayFormat.FlagCompressAttributes);
            BoneCount = SurfaceData.Has(format, Mesh.ArrayFormat.FlagUse8BoneWeights) ? WeightsPerGroup * 2 : WeightsPerGroup;
            VertexStride = SurfaceData.Has(format, Mesh.ArrayFormat.FormatVertex) ? (IsCompressed ? 2 : 3) * sizeof(float) : 0;
            NormalOffset = VertexStride * vertexCount;

            if (SurfaceData.Has(format, Mesh.ArrayFormat.FormatNormal))
            {
                NormalStride += 4;
            }

            TangentOffset = NormalOffset + NormalStride;

            if (SurfaceData.Has(format, Mesh.ArrayFormat.FormatTangent))
            {
                NormalStride += IsCompressed ? 0 : 4;
            }

            ColorOffset = AttributeStride;
            AttributeStride += SurfaceData.Has(format, Mesh.ArrayFormat.FormatColor) ? 4 : 0;
            UvOffset = AttributeStride;
            AttributeStride += SurfaceData.Has(format, Mesh.ArrayFormat.FormatTexUV) ? IsCompressed ? 4 : 8 : 0;
            Uv2Offset = AttributeStride;
            AttributeStride += SurfaceData.Has(format, Mesh.ArrayFormat.FormatTexUV2) ? IsCompressed ? 4 : 8 : 0;
            WeightsOffset = SurfaceData.Has(format, Mesh.ArrayFormat.FormatBones) ? sizeof(ushort) * BoneCount : 0;
            SkinStride = WeightsOffset + (SurfaceData.Has(format, Mesh.ArrayFormat.FormatWeights) ? sizeof(ushort) * BoneCount : 0);
            IndexStride = vertexCount <= 1 << 16 ? 2 : 4;
        }

        public ulong Format { get; }

        public int VertexCount { get; }

        public int IndexCount { get; }

        public bool IsCompressed { get; }

        public int BoneCount { get; }

        public int VertexStride { get; }

        public int NormalOffset { get; }

        public int TangentOffset { get; }

        public int NormalStride { get; }

        public int ColorOffset { get; }

        public int UvOffset { get; }

        public int Uv2Offset { get; }

        public int AttributeStride { get; }

        public int WeightsOffset { get; }

        public int SkinStride { get; }

        public int IndexStride { get; }

        public bool Has(Mesh.ArrayFormat flag)
        {
            return SurfaceData.Has(Format, flag);
        }
    }

    private class Surface(Layout layout)
    {
        public byte[] VertexData { get; } =
            new byte[(layout.VertexStride + layout.NormalStride) * layout.VertexCount];

        public byte[] AttributeData { get; } = new byte[layout.AttributeStride * layout.VertexCount];

        public byte[] SkinData { get; } = new byte[layout.SkinStride * layout.VertexCount];

        public byte[] IndexData { get; } = new byte[layout.IndexStride * layout.IndexCount];

        public Aabb Bounds { get; private set; }

        public Vector4 UvScale { get; private set; }

        public List<Aabb> BoneBounds { get; } = [];

        public bool Write(Array arrays, Vector3[] vertices)
        {
            if (layout.IsCompressed)
            {
                MeasureUvScale(arrays);
            }

            Bounds = MeasureBounds(vertices);

            if (!WriteVertices(arrays, vertices)
                || !WriteNormals(arrays)
                || !WriteTangents(arrays)
                || !WriteColors(arrays)
                || !WriteUvs(arrays, Mesh.ArrayType.TexUV, layout.UvOffset, new Vector2(UvScale.X, UvScale.Y))
                || !WriteUvs(arrays, Mesh.ArrayType.TexUV2, layout.Uv2Offset, new Vector2(UvScale.Z, UvScale.W))
                || !WriteWeights(arrays)
                || !WriteBones(arrays, out var maxBone)
                || !WriteIndices(arrays))
            {
                return false;
            }

            return !layout.Has(Mesh.ArrayFormat.FormatBones) || MeasureBoneBounds(arrays, vertices, maxBone);
        }

        private static Aabb MeasureBounds(Vector3[] vertices)
        {
            var min = vertices[0];
            var max = vertices[0];

            for (var i = 1; i < vertices.Length; i++)
            {
                min = min.Min(vertices[i]);
                max = max.Max(vertices[i]);
            }

            return new Aabb(min, (max - min).Max(SmallSize));
        }

        private static Vector2[]? ReadUvs(Array arrays, Mesh.ArrayType type)
        {
            return arrays[(int)type].VariantType == Variant.Type.PackedVector2Array
                ? arrays[(int)type].AsVector2Array()
                : null;
        }

        private void MeasureUvScale(Array arrays)
        {
            var uvs = layout.Has(Mesh.ArrayFormat.FormatTexUV) ? ReadUvs(arrays, Mesh.ArrayType.TexUV) : null;
            var uvs2 = layout.Has(Mesh.ArrayFormat.FormatTexUV2) ? ReadUvs(arrays, Mesh.ArrayType.TexUV2) : null;

            if (uvs == null && uvs2 == null)
            {
                return;
            }

            var max = Vector2.Zero;
            var min = Vector2.Zero;
            var max2 = Vector2.Zero;
            var min2 = Vector2.Zero;

            for (var i = 0; i < layout.VertexCount; i++)
            {
                if (uvs != null)
                {
                    max = max.Max(uvs[i]);
                    min = min.Min(uvs[i]);
                }

                if (uvs2 != null)
                {
                    max2 = max2.Max(uvs2[i]);
                    min2 = min2.Min(uvs2[i]);
                }
            }

            max = max.Abs().Max(min.Abs());
            max2 = max2.Abs().Max(min2.Abs());

            UvScale = min.X >= 0 && min2.X >= 0 && max.X <= 1 && max2.X <= 1
                      && min.Y >= 0 && min2.Y >= 0 && max.Y <= 1 && max2.Y <= 1
                ? Vector4.Zero
                : new Vector4(max.X, max.Y, max2.X, max2.Y) * 2f;
        }

        private static void WriteUnorm16(byte[] target, int offset, float value)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(target.AsSpan(offset), ToUnorm16(value));
        }

        private void WriteOctahedron(int offset, Vector2 encoded, bool isTangent)
        {
            var x = ToUnorm16(encoded.X);
            var y = ToUnorm16(encoded.Y);

            if (isTangent && x == 0 && y == 65535)
            {
                x = 65535;
            }

            BinaryPrimitives.WriteUInt16LittleEndian(VertexData.AsSpan(offset), x);
            BinaryPrimitives.WriteUInt16LittleEndian(VertexData.AsSpan(offset + 2), y);
        }

        private static float[]? ReadTangents(Array arrays)
        {
            return arrays[(int)Mesh.ArrayType.Tangent].VariantType switch
            {
                Variant.Type.PackedFloat32Array => arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array(),
                Variant.Type.PackedFloat64Array => System.Array.ConvertAll(
                    arrays[(int)Mesh.ArrayType.Tangent].AsFloat64Array(), value => (float)value),
                _ => null,
            };
        }

        private bool WriteVertices(Array arrays, Vector3[] vertices)
        {
            if (!layout.IsCompressed)
            {
                for (var i = 0; i < vertices.Length; i++)
                {
                    var span = VertexData.AsSpan(i * layout.VertexStride);

                    BinaryPrimitives.WriteSingleLittleEndian(span, vertices[i].X);
                    BinaryPrimitives.WriteSingleLittleEndian(span[4..], vertices[i].Y);
                    BinaryPrimitives.WriteSingleLittleEndian(span[8..], vertices[i].Z);
                }

                return true;
            }

            Vector3[]? normals = null;
            float[]? tangents = null;

            if (layout.Has(Mesh.ArrayFormat.FormatNormal))
            {
                if (arrays[(int)Mesh.ArrayType.Normal].VariantType != Variant.Type.PackedVector3Array)
                {
                    return false;
                }

                normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                tangents = ReadTangents(arrays);

                if (normals.Length != vertices.Length
                    || (tangents != null && tangents.Length != vertices.Length * 4)
                    || (tangents == null && arrays[(int)Mesh.ArrayType.Tangent].VariantType != Variant.Type.Nil))
                {
                    return false;
                }
            }

            for (var i = 0; i < vertices.Length; i++)
            {
                var position = (vertices[i] - Bounds.Position) / Bounds.Size;
                var angle = 0f;
                var offset = i * layout.VertexStride;

                if (normals != null)
                {
                    var tangent = tangents != null
                        ? new Vector4(tangents[i * 4], tangents[i * 4 + 1], tangents[i * 4 + 2], tangents[i * 4 + 3])
                        : CreateTangent(normals[i]);

                    GetAxisAngle(normals[i], tangent, out angle, out var axis);
                    WriteOctahedron(layout.NormalOffset + i * layout.NormalStride, axis.OctahedronEncode(), false);
                }

                WriteUnorm16(VertexData, offset, position.X);
                WriteUnorm16(VertexData, offset + 2, position.Y);
                WriteUnorm16(VertexData, offset + 4, position.Z);
                WriteUnorm16(VertexData, offset + 6, angle);
            }

            return true;
        }

        private bool WriteNormals(Array arrays)
        {
            if (!layout.Has(Mesh.ArrayFormat.FormatNormal) || layout.IsCompressed)
            {
                return true;
            }

            if (arrays[(int)Mesh.ArrayType.Normal].VariantType != Variant.Type.PackedVector3Array)
            {
                return false;
            }

            var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();

            if (normals.Length != layout.VertexCount)
            {
                return false;
            }

            for (var i = 0; i < normals.Length; i++)
            {
                WriteOctahedron(layout.NormalOffset + i * layout.NormalStride, normals[i].OctahedronEncode(), false);
            }

            return true;
        }

        private bool WriteTangents(Array arrays)
        {
            if (!layout.Has(Mesh.ArrayFormat.FormatTangent) || layout.IsCompressed)
            {
                return true;
            }

            var tangents = ReadTangents(arrays);

            if (tangents != null)
            {
                if (tangents.Length != layout.VertexCount * 4)
                {
                    return false;
                }

                for (var i = 0; i < layout.VertexCount; i++)
                {
                    var tangent = new Vector3(tangents[i * 4], tangents[i * 4 + 1], tangents[i * 4 + 2]);

                    WriteOctahedron(layout.TangentOffset + i * layout.NormalStride,
                        EncodeTangent(tangent, tangents[i * 4 + 3]), true);
                }

                return true;
            }

            if (arrays[(int)Mesh.ArrayType.Tangent].VariantType != Variant.Type.Nil
                || arrays[(int)Mesh.ArrayType.Normal].VariantType != Variant.Type.PackedVector3Array)
            {
                return false;
            }

            var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();

            if (normals.Length != layout.VertexCount)
            {
                return false;
            }

            for (var i = 0; i < normals.Length; i++)
            {
                WriteOctahedron(layout.TangentOffset + i * layout.NormalStride,
                    EncodeTangent(ToVector3(CreateTangent(normals[i])), 1f), true);
            }

            return true;
        }

        private bool WriteColors(Array arrays)
        {
            if (!layout.Has(Mesh.ArrayFormat.FormatColor))
            {
                return true;
            }

            if (arrays[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.PackedColorArray)
            {
                return false;
            }

            var colors = arrays[(int)Mesh.ArrayType.Color].AsColorArray();

            if (colors.Length != layout.VertexCount)
            {
                return false;
            }

            for (var i = 0; i < colors.Length; i++)
            {
                var offset = layout.ColorOffset + i * layout.AttributeStride;

                AttributeData[offset] = ToUnorm8(colors[i].R);
                AttributeData[offset + 1] = ToUnorm8(colors[i].G);
                AttributeData[offset + 2] = ToUnorm8(colors[i].B);
                AttributeData[offset + 3] = ToUnorm8(colors[i].A);
            }

            return true;
        }

        private static byte ToUnorm8(float value)
        {
            return (byte)Math.Clamp(value * 255.0, 0.0, 255.0);
        }

        private bool WriteUvs(Array arrays, Mesh.ArrayType type, int offset, Vector2 scale)
        {
            if (!layout.Has(type == Mesh.ArrayType.TexUV ? Mesh.ArrayFormat.FormatTexUV : Mesh.ArrayFormat.FormatTexUV2))
            {
                return true;
            }

            if (ReadUvs(arrays, type) is not { } uvs || uvs.Length != layout.VertexCount)
            {
                return false;
            }

            var isScaled = !UvScale.IsZeroApprox();

            for (var i = 0; i < uvs.Length; i++)
            {
                var at = offset + i * layout.AttributeStride;

                if (layout.IsCompressed)
                {
                    var uv = isScaled ? uvs[i] / scale + new Vector2(0.5f, 0.5f) : uvs[i];

                    WriteUnorm16(AttributeData, at, uv.X);
                    WriteUnorm16(AttributeData, at + 2, uv.Y);
                }
                else
                {
                    BinaryPrimitives.WriteSingleLittleEndian(AttributeData.AsSpan(at), uvs[i].X);
                    BinaryPrimitives.WriteSingleLittleEndian(AttributeData.AsSpan(at + 4), uvs[i].Y);
                }
            }

            return true;
        }

        private static float[]? ReadWeights(Array arrays)
        {
            return arrays[(int)Mesh.ArrayType.Weights].VariantType switch
            {
                Variant.Type.PackedFloat32Array => arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array(),
                Variant.Type.PackedFloat64Array => System.Array.ConvertAll(
                    arrays[(int)Mesh.ArrayType.Weights].AsFloat64Array(), value => (float)value),
                _ => null,
            };
        }

        private bool WriteWeights(Array arrays)
        {
            if (!layout.Has(Mesh.ArrayFormat.FormatWeights))
            {
                return true;
            }

            if (ReadWeights(arrays) is not { } weights || weights.Length != layout.VertexCount * layout.BoneCount)
            {
                return false;
            }

            for (var i = 0; i < weights.Length; i++)
            {
                var at = layout.WeightsOffset + i / layout.BoneCount * layout.SkinStride
                                              + i % layout.BoneCount * sizeof(ushort);

                WriteUnorm16(SkinData, at, weights[i]);
            }

            return true;
        }

        private bool WriteBones(Array arrays, out int maxBone)
        {
            maxBone = 0;

            if (!layout.Has(Mesh.ArrayFormat.FormatBones))
            {
                return true;
            }

            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();

            if (bones.Length != layout.VertexCount * layout.BoneCount)
            {
                return false;
            }

            for (var i = 0; i < bones.Length; i++)
            {
                var bone = (ushort)bones[i];
                var at = i / layout.BoneCount * layout.SkinStride + i % layout.BoneCount * sizeof(ushort);

                maxBone = Math.Max(bone, maxBone);
                BinaryPrimitives.WriteUInt16LittleEndian(SkinData.AsSpan(at), bone);
            }

            return true;
        }

        private bool WriteIndices(Array arrays)
        {
            if (!layout.Has(Mesh.ArrayFormat.FormatIndex))
            {
                return true;
            }

            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();

            if (indices.Length == 0 || indices.Length != layout.IndexCount)
            {
                return false;
            }

            for (var i = 0; i < indices.Length; i++)
            {
                if (layout.IndexStride == 2)
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(IndexData.AsSpan(i * 2), (ushort)indices[i]);
                }
                else
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(IndexData.AsSpan(i * 4), (uint)indices[i]);
                }
            }

            return true;
        }

        private bool MeasureBoneBounds(Array arrays, Vector3[] vertices, int maxBone)
        {
            var boneCount = maxBone + 1;
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = ReadWeights(arrays) ?? [];
            var anyValid = false;

            for (var i = 0; i < boneCount; i++)
            {
                BoneBounds.Add(new Aabb(Vector3.Zero, new Vector3(-1, -1, -1)));
            }

            if (bones.Length == vertices.Length * layout.BoneCount && weights.Length == bones.Length)
            {
                for (var i = 0; i < bones.Length; i++)
                {
                    var bone = bones[i];

                    if (weights[i] == 0)
                    {
                        continue;
                    }

                    if (bone < 0 || bone >= boneCount)
                    {
                        return false;
                    }

                    var vertex = vertices[i / layout.BoneCount];

                    if (BoneBounds[bone].Size.X < 0)
                    {
                        BoneBounds[bone] = new Aabb(vertex, SmallSize);
                        anyValid = true;
                    }
                    else
                    {
                        BoneBounds[bone] = BoneBounds[bone].Expand(vertex);
                    }
                }
            }

            if (!anyValid)
            {
                BoneBounds.Clear();
            }

            return true;
        }
    }
}
