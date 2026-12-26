using System;
using System.IO;
using FileAccess = Godot.FileAccess;

namespace OpenPKO.Client.Core;

public class FileAccessStream(FileAccess file) : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length => (long)file.GetLength();

    public override long Position
    {
        get => (long)file.GetPosition();
        set => file.Seek((ulong)value);
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var bytes = file.GetBuffer(count);

        bytes.CopyTo(buffer, offset);

        return bytes.Length;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        Position = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => Position + offset,
            _ => Length + offset,
        };

        return Position;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            file.Close();
            file.Dispose();
        }

        base.Dispose(disposing);
    }
}
