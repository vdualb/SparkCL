using System.Diagnostics;
using System.Numerics;

using OCLHelper;
using Silk.NET.OpenCL;

using SparkCompute;

namespace SparkCL;

public class OpenCLHandle : IComputeHandle
{
    internal Context _context;
    internal CommandQueue _queue;
    internal Device _device;

    public string DeviceName { get; }
    public string Name => "OpenCL";
    public nuint Preferred1D { get; } = Core.Prefered1D;

    private OpenCLHandle(Context context, CommandQueue queue, Device device)
    {
        _context = context;
        _queue = queue;
        _device = device;

        DeviceName = _device.GetName();
    }

    public static bool IsAvailable
    {
        get
        {
            try
            {
                var platforms = Platform.GetDiscovered();
                foreach (var platform in platforms)
                {
                    if (platform.GetDevicesOfType(DeviceType.Gpu).Length > 0)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex) when (
                ex is DllNotFoundException or EntryPointNotFoundException)
            {
                return false;
            }
        }
    }

    public static OpenCLHandle Create()
    {
        var platforms = Platform.GetDiscovered();

        Platform platform;
        // Avoid Clover if possible
        if (platforms[0].GetName() == "Clover" && platforms.Length > 1)
        {
            platform = platforms[1];
        } else {
            platform = platforms[0];
        }

        Console.WriteLine($"Platform: {platform.GetName()}");
        Trace.WriteLine($"Platform: {platform.GetName()}");
        Console.WriteLine($"Version: {platform.GetVersion()}");
        Trace.WriteLine($"Version: {platform.GetVersion()}");

        Device device;
        var gpus = platform.GetDevicesOfType(DeviceType.Gpu);
        if (gpus.Length > 0)
        {
            device = gpus.First();
        } else {
            device = platform.GetDevicesOfType(DeviceType.Cpu).First();
            Console.WriteLine("Attention: using CPU as an OpenCL device!");
        }

        Console.WriteLine($"Device: {device.GetName()}");
        Trace.WriteLine($"Device: {device.GetName()}");

        var context = Context.ForDevices([device]);

        CommandQueueProperties properties = CommandQueueProperties.None;
#if COLLECT_TIME
        properties |= CommandQueueProperties.ProfilingEnable;
#endif
        var queue = new CommandQueue(context, device, properties);

        return new OpenCLHandle(context, queue, device);
    }

    public IComputeBuffer<T> CreateBuffer<T>(int length, BufferFlags flags)
        where T : unmanaged, INumber<T>
        => new ComputeBuffer<T>(this, length, flags);

    public IComputeBuffer<T> CreateBuffer<T>(ReadOnlySpan<T> in_array, BufferFlags flags)
        where T : unmanaged, INumber<T>
        => new ComputeBuffer<T>(this, in_array, flags);

    public IComputeProgram CreateProgram(string fileName, string prependSource = "")
        => new ComputeProgram(this, fileName, prependSource);

    public void Finish()
    {
        _queue.Finish();
    }

    protected virtual void Dispose(bool disposing)
    {
        _queue.Dispose();
        _context.Dispose();
        _device.Dispose();
    }

    ~OpenCLHandle()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
