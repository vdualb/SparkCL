using OCLHelper;

using SparkCompute;

namespace SparkCL;
public class ComputeProgram : IComputeProgram
{
    private bool disposedValue;

    Program program;
    Context _context;
    Device _device;
    CommandQueue _queue;

    public ComputeProgram(string fileName)
    {
        _context = Core.context!;
        _device = Core.device!;
        _queue = Core.queue!;
        program = Program.FromFilename(_context, _device, fileName);
    }

    internal ComputeProgram(
        OpenCLHandle handle,
        string fileName, string prependSource = ""
    ) {
        _context = handle._context;
        _device = handle._device;
        _queue = handle._queue;

        using var sr = new StreamReader(fileName);
        string clStr = prependSource + "\n" + sr.ReadToEnd();

        program = Build(_context, _device, clStr);
    }

    ComputeProgram(Program _program, Context context, Device device, CommandQueue queue)
    {
        program = _program;
        _context = context;
        _device = device;
        _queue = queue;
    }

    static Program Build(Context context, Device device, string clStr)
    {
        var program = Program.CreateWithSource(context, [clStr]);

        var options = "-cl-kernel-arg-info"u8;

        try
        {
            program.Build(options);
        } catch (Exception)
        {
            string? build_log = program.GetBuildLog(device);

            //Console.WriteLine("Error in kernel: ");
            Console.WriteLine("=============== OpenCL Program Build Info ================");
            Console.WriteLine(build_log);
            Console.WriteLine("==========================================================");

            throw;
        }

        return program;
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="fileName"></param>
    /// <param name="prependSource">Prepend given string to program source. Might be useful for adding '#define's. Additional newline is inserted after <paramref name="prependSource"/>. </param>
    /// <returns></returns>
    public static ComputeProgram FromFilename(string fileName, string prependSource = "")
    {
        using var sr = new StreamReader(fileName);
        string clStr = prependSource + "\n" + sr.ReadToEnd();

        var context = Core.context!;
        var device = Core.device!;
        var queue = Core.queue!;

        return new ComputeProgram(Build(context, device, clStr), context, device, queue);
    }

    IKernel IComputeProgram.GetKernel(string kernelName, NDRange globalWork, NDRange localWork)
        => GetKernel(kernelName, globalWork, localWork);

    public SparkCL.Kernel GetKernel(string kernelName, NDRange globalWork, NDRange localWork)
    {
        var oclKernel = new OCLHelper.Kernel(program, kernelName);
        return new Kernel(oclKernel, _queue, globalWork, localWork);
    }

    public byte[][] GetBinaries()
    {
        return program.GetBinaries();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            program.Dispose();
            disposedValue = true;
        }
    }

    ~ComputeProgram()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
