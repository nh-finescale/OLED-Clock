using System.ComponentModel;
using System.Runtime.InteropServices;

namespace OledStats;

public sealed class Ssd1306Display : IDisposable
{
    private const int Width = 128;
    private const int Height = 64;
    private const int FrameSize = Width * Height / 8;
    private const uint I2cSlave = 0x0703;
    private int _fileDescriptor;

    public Ssd1306Display(string devicePath, int address)
    {
        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("The SSD1306 I2C driver requires Linux.");
        }

        _fileDescriptor = NativeMethods.Open(devicePath, 2);
        if (_fileDescriptor < 0)
        {
            throw NativeError($"Could not open I2C device '{devicePath}'.");
        }

        if (NativeMethods.Ioctl(_fileDescriptor, I2cSlave, address) < 0)
        {
            var error = Marshal.GetLastPInvokeError();
            NativeMethods.Close(_fileDescriptor);
            _fileDescriptor = -1;
            throw new Win32Exception(error, $"Could not select I2C address 0x{address:X2}.");
        }
    }

    public void Initialize()
    {
        WriteCommands(
            0xAE,       // Display off
            0xD5, 0x80, // Clock divide
            0xA8, 0x3F, // Multiplex ratio
            0xD3, 0x00, // Display offset
            0x40,       // Start line
            0x8D, 0x14, // Charge pump
            0x20, 0x02, // Page addressing mode
            0xA1,       // Segment remap
            0xC8,       // COM scan direction
            0xDA, 0x12, // COM pins
            0x81, 0xCF, // Contrast
            0xD9, 0xF1, // Pre-charge period
            0xDB, 0x40, // VCOMH deselect level
            0xA4,       // Resume RAM display
            0xA6,       // Normal display
            0xAF);      // Display on

        Clear();
    }

    public void Show(byte[] frame)
    {
        ObjectDisposedException.ThrowIf(_fileDescriptor < 0, this);
        if (frame.Length != FrameSize)
        {
            throw new ArgumentException($"A 128x64 frame must contain {FrameSize} bytes.", nameof(frame));
        }

        for (var page = 0; page < Height / 8; page++)
        {
            WriteCommands((byte)(0xB0 + page), 0x00, 0x10);
            var data = new byte[Width + 1];
            data[0] = 0x40;
            Array.Copy(frame, page * Width, data, 1, Width);
            Write(data);
        }
    }

    public void Clear() => Show(new byte[FrameSize]);

    public void Dispose()
    {
        if (_fileDescriptor >= 0)
        {
            NativeMethods.Close(_fileDescriptor);
            _fileDescriptor = -1;
        }
    }

    private void WriteCommands(params byte[] commands)
    {
        var data = new byte[commands.Length + 1];
        data[0] = 0x00;
        Array.Copy(commands, 0, data, 1, commands.Length);
        Write(data);
    }

    private void Write(byte[] data)
    {
        ObjectDisposedException.ThrowIf(_fileDescriptor < 0, this);
        var written = NativeMethods.Write(_fileDescriptor, data, (nuint)data.Length);
        if (written < 0)
        {
            throw NativeError("Could not write to the SSD1306 I2C device.");
        }

        if (written != data.Length)
        {
            throw new IOException($"Short write to SSD1306: {written} of {data.Length} bytes.");
        }
    }

    private static Win32Exception NativeError(string message) =>
        new(Marshal.GetLastPInvokeError(), message);

    private static class NativeMethods
    {
        [DllImport("libc", EntryPoint = "open", SetLastError = true)]
        internal static extern int Open(string path, int flags);

        [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
        internal static extern int Ioctl(int fileDescriptor, uint request, int argument);

        [DllImport("libc", EntryPoint = "write", SetLastError = true)]
        internal static extern nint Write(int fileDescriptor, byte[] buffer, nuint count);

        [DllImport("libc", EntryPoint = "close", SetLastError = true)]
        internal static extern int Close(int fileDescriptor);
    }
}
