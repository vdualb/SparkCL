using Silk.NET.OpenCL;
using SparkCompute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SparkCL;

public class Event : IEvent
{
    internal OCLHelper.Event inner;
    private bool disposedValue;

    internal Event(OCLHelper.Event inner)
    {
        this.inner = inner;
    }

    public ulong ElapsedMilliseconds {
        get {
            var s = inner.GetProfilingInfo(ProfilingInfo.Start);
            var c = inner.GetProfilingInfo(ProfilingInfo.End);

            return (c - s) / 1_000_000;
        }
    }

    public void Wait()
    {
        inner.Wait();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
                
            }

            // release event
            disposedValue = true;
        }
    }

    ~Event()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        // Не изменяйте этот код. Разместите код очистки в методе "Dispose(bool disposing)".
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
