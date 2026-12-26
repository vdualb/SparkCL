using ManagedCuda.BasicTypes;
using ManagedCuda.NVRTC;
using static ManagedCuda.DriverAPINativeMethods.ModuleManagement;

using SparkCompute;

namespace SparkCU;

public class ComputeProgram : IComputeProgram
{
    private bool disposedValue;

    CUmodule program;
    readonly byte[] source;

    ComputeProgram(byte[] _ptx_or_cubin)
    {
        source = _ptx_or_cubin;
        var res = cuModuleLoadData(ref program, _ptx_or_cubin);

        if (res != CUResult.Success)
        {
            throw new Exception($"Couldn't create CUModule from .cu source, code: {res}");
        }
    }

    public static ComputeProgram FromChoice(ProgramSource src)
    {
        if (src.SourceCuda != null)
        {

        }
        throw new NotImplementedException();
    }

    public static ComputeProgram FromString(string source)
    {
        using var rtc = new CudaRuntimeCompiler(source, null);
        string log;
        try
        {
            rtc.Compile([
                "--gpu-architecture=compute_20",
            ]);
        }
        catch (NVRTCException)
        {
            log = rtc.GetLogAsString();
            Console.WriteLine($"Compile error: " + log);
            throw;
        }
        log = rtc.GetLogAsString();
        Console.WriteLine($"Compile log: " + (log.Length > 0 ? log : "<empty>"));
        
        return new ComputeProgram(rtc.GetPTX());
    }

    static ComputeProgram FromCudaSource(string fileName, string prependSource = "")
    {
        string cuStr = prependSource + "\n" + File.ReadAllText(fileName);

        throw new NotImplementedException();
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="fileName"></param>
    /// <param name="prependSource">Prepend given string to program source. Might be useful for adding '#define's. Additional newline is inserted after <paramref name="prependSource"/>. </param>
    /// <returns></returns>
    public static ComputeProgram FromFilename(string fileName, string prependSource = "")
    {
        var main_content = File.ReadAllText(fileName);

        var has_non_ascii = System.Text.Encoding.UTF8.GetByteCount(main_content) != main_content.Length;
        if (has_non_ascii) {
            Console.WriteLine($"WARNING: '{fileName}' contains non ascii symbols, which can cause unexpected errors on old NVRTC versions");
        }
        
        var contents = prependSource + File.ReadAllText("opencl_to_cuda.h") + main_content;
        var rtc = new CudaRuntimeCompiler(contents, fileName);
        try
        {
            rtc.Compile([]);
        }
        catch (NVRTCException)
        {
            var log = rtc.GetLogAsString();
            Console.WriteLine($"Compile error: " + log);
            Console.WriteLine($"Program source: ```\n{contents}\n```");
            throw;
        }

        byte[] bin = rtc.GetPTX();

        /*
        var file_ptx = $"{fileName}.ptx";
        var file_cubin = $"{fileName}.cubin";

        if (File.Exists(file_cubin))
        {
            Console.WriteLine($"Using local cubin");
            bin = File.ReadAllBytes(file_cubin);
        }
        else if (File.Exists(file_ptx))
        {
            Console.WriteLine($"Using local ptx");
            bin = File.ReadAllBytes(file_ptx);
        }
        else
        {
            throw new Exception($"Couldn't find `{fileName}`");
        }
        */

        return new ComputeProgram(bin);
    }

    public byte[][] GetBinaries()
    {
       return [source];
    }

    IKernel IComputeProgram.GetKernel(string kernelName, NDRange globalWork, NDRange localWork)
        => GetKernel(kernelName, globalWork, localWork);

    public SparkCU.Kernel GetKernel(string kernelName, NDRange globalWork, NDRange localWork)
    {
        CUfunction func = new();
        var res = cuModuleGetFunction(ref func, program, kernelName);

        if (res != CUResult.Success)
        {
            throw new Exception($"Couldn't get kernel '{kernelName}' from cuda program: {res}");
        }

        return new Kernel(func, globalWork, localWork);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            //program.Dispose();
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
