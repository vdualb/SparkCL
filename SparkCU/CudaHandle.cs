using System.Numerics;

using ManagedCuda;
using System.Diagnostics;

using SparkCompute;

namespace SparkCU;

public class CudaHandle : IComputeHandle
{
    internal PrimaryContext _context;

    public string DeviceName { get; }
    public string Name => "CUDA";
    public nuint Preferred1D { get; } = 32;

    private CudaHandle(PrimaryContext context)
    {
        _context = context;
        DeviceName = CudaContext.GetDeviceName(0);
    }

    public static bool IsAvailable
    {
        get
        {
            try
            {
                return CudaContext.GetDeviceCount() > 0;
            }
            catch (Exception ex) when (
                ex is DllNotFoundException or EntryPointNotFoundException)
            {
                return false;
            }
        }
    }

    public static CudaHandle Create()
    {
        Trace.Indent();

        var sw = Stopwatch.StartNew();
        int numDevices = CudaContext.GetDeviceCount();
        if (numDevices == 0)
        {
            throw new InvalidOperationException("Couldn't find a CUDA capable device");
        }
        Trace.WriteLine($"Get device count: {sw.ElapsedMilliseconds}ms");
        Console.WriteLine($"Found a CUDA capable devices. Count: {numDevices}");
        Trace.WriteLine($"Found a CUDA capable devices. Count: {numDevices}");
        int deviceNum = 0;
        sw.Restart();
        var context = new PrimaryContext(deviceNum);
        context.SetCurrent();
        Trace.WriteLine($"Init: {sw.ElapsedMilliseconds}ms");
        sw.Restart();

        var drv = CudaContext.GetDriverVersion();
        var device_name = CudaContext.GetDeviceName(deviceNum);
        var compute = CudaContext.GetDeviceComputeCapability(deviceNum);

        Trace.WriteLine($"Query info: {sw.ElapsedMilliseconds}ms");
        Console.WriteLine($"Driver version: {drv}");
        Trace.WriteLine($"Driver version: {drv}");
        Console.WriteLine($"Device: {device_name}");
        Trace.WriteLine($"Device: {device_name}");
        Console.WriteLine($"Compute capability: {compute}");
        Trace.WriteLine($"Compute capability: {compute}");

        Console.WriteLine("CUDA initialized");

        Trace.Unindent();

        return new CudaHandle(context);
    }

    public IComputeBuffer<T> CreateBuffer<T>(int length, BufferFlags flags)
        where T : unmanaged, INumber<T>
        => new ComputeBuffer<T>(length, flags);

    public IComputeBuffer<T> CreateBuffer<T>(ReadOnlySpan<T> init, BufferFlags flags)
        where T : unmanaged, INumber<T>
        => new ComputeBuffer<T>(init, flags);

    public IComputeProgram CreateProgram(string fileName, string prependSource = "")
        => ComputeProgram.FromFilename(fileName, prependSource);

    public void Finish()
    {
        _context.Synchronize();
    }

    protected virtual void Dispose(bool disposing)
    {
        _context.Dispose();
    }

    ~CudaHandle()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
