using Silk.NET.OpenCL;
using OCLHelper;
using System.Diagnostics;
using System.Numerics;

using SparkCompute;

namespace SparkCL;

public class ArgInfo
{
    public bool IsPointer { get; }
    public KernelArgAddressQualifier Qualifier { get; }
    public Type DataType { get; }
    public string TypeName { get; }

    public ArgInfo(string typeName, KernelArgAddressQualifier qualifier)
    {
        Qualifier = qualifier;
        TypeName = typeName;
        int base_end = typeName.LastIndexOf('*');
        if (base_end == typeName.Length - 1)
        {
            IsPointer = true;
            typeName = typeName[..base_end];
        } else {
            IsPointer = false;
        }

        DataType = typeName switch
        {
            "float" => typeof(float),
            "float4" => typeof(float),
            "double" => typeof(double),
            "int" => typeof(int),
            "uint" => typeof(uint),
            "uchar" => typeof(byte),
            "uchar4" => typeof(byte),
            "long" => typeof(long),
            _ => throw new NotImplementedException(),
        };
    }

    public bool IsEqualTo<T>(T some)
    where T: unmanaged, INumber<T>
    {
        return typeof(T) == DataType;
    }

    public bool IsEqualTo<T>(ComputeBuffer<T> _)
    where T: unmanaged, INumber<T>
    {
        return IsPointer && DataType == typeof(T);
    }
}

public class Kernel : IKernel
{
    private bool disposedValue;
    
    OCLHelper.Kernel Inner;
    CommandQueue _queue;
    public NDRange GlobalWork { get; set; }
    public NDRange LocalWork { get; set; }

    IEvent IKernel.Execute(bool blocking)
        => Execute(blocking);

    /// Blocking - Поставить ядро в очередь на выполнение и подождать его
    /// waitList - Список событий, которые должны быть выполнены перед выполнением ядра.
    public Event Execute(
        bool blocking = false,
        Event[]? waitList = null
    )
    {
        Trace.Indent();
        var sw = Stopwatch.StartNew();
        var waitList_ = waitList?.Select(val => val.inner).ToArray();
        _queue.EnqueueNDRangeKernel(Inner, [], GlobalWork.Sizes, LocalWork.Sizes, out var ev, waitList_);
        var evcl = new Event(ev);
        // Trace.WriteLine($"Enqueue: {sw.ElapsedMilliseconds}");
#if COLLECT_TIME
        Core.KernEvents.Add(evcl);
#endif
        if (blocking)
        {
            sw.Restart();       
            evcl.Wait();
            // Trace.WriteLine($"Wait: {sw.ElapsedMilliseconds}");
        }
        Trace.Unindent();
        return evcl;
    }

    public void SetArg<T>(
        uint idx,
        T arg
    )
    where T: unmanaged, INumber<T>
    {
        var info = GetArgInfo(idx);
        if (!info.IsEqualTo(arg))
        {
            throw new ArgumentException($"Expected \"{info.TypeName}\", got \"{typeof(T)}\"");
        }

        Inner.SetArg(idx, arg);
    }

    void IKernel.SetArg<T>(
        uint idx, IComputeBuffer<T> memory
    ) {
        if (memory is not ComputeBuffer<T> mem)
            throw new ArgumentException(
                "Buffer must be from the same backend", nameof(memory));

        SetArg(idx, mem);
    }
        
    public void SetArg<T>(
        uint idx,
        ComputeBuffer<T> mem)
    where T: unmanaged, INumber<T>
    {
        var info = GetArgInfo(idx);
        if (!info.IsEqualTo(mem))
        {
            throw new ArgumentException($"Expected \"{info.TypeName}\", got \"{typeof(T)}*\"");
        }

        Inner.SetArg(idx, mem._deviceBuffer!);
    }

    public void SetSize<T>(
        uint idx,
        nuint sz)
    where T: unmanaged
    {
        var info = GetArgInfo(idx);
        if (!info.IsEqualTo(sz))
        {
            throw new ArgumentException($"Expected \"{info.TypeName}\", got \"{typeof(T)}\"");
        }

        Inner.SetSize<T>(idx, sz);
    }

    public ArgInfo GetArgInfo(uint arg_index)
    {
        var name = Inner.GetArgTypeName(arg_index);
        var qual = Inner.GetArgAddressQualifier(arg_index);
        return new ArgInfo(name, qual);
    }

    internal Kernel(OCLHelper.Kernel kernel, CommandQueue queue, NDRange globalWork, NDRange localWork)
    {
        Inner = kernel;
        _queue = queue;
        GlobalWork = globalWork;
        LocalWork = localWork;
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            Inner.Dispose();
            disposedValue = true;
        }
    }

    ~Kernel()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
