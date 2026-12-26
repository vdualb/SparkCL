using System.Numerics;

namespace SparkCompute
{
    [Flags]
    public enum BufferFlags
    {
        OnHost          = 1,
        OnDevice        = 1<<1,
        OnHostAndDevice = OnHost | OnDevice,
    }

    public class NDRange
    {
        public static nuint PaddedTo(int initial, int multiplier)
        {
            if (initial % multiplier == 0)
            {
                return (nuint)initial;
            }
            else
            {
                return ((nuint)(initial / multiplier) + 1) * (nuint)multiplier;
            }
        }

        public NDRange PadTo(NDRange multiplier)
        {
            for (int i = 0; i < Dimensions; i++)
            {
                Sizes[i] = PaddedTo((int)Sizes[i], (int)multiplier[i]);
            }

            return this;
        }

        public NDRange PadTo(int multiplier)
        {
            for (int i = 0; i < Dimensions; i++)
            {
                Sizes[i] = PaddedTo((int)Sizes[i], multiplier);
            }

            return this;
        }

        public NDRange PadTo(nuint multiplier)
        {
            for (int i = 0; i < Dimensions; i++)
            {
                Sizes[i] = PaddedTo((int)Sizes[i], (int)multiplier);
            }

            return this;
        }

        public uint Dimensions { get; }
        public nuint[] Sizes { get; } = new nuint[3];

        public NDRange()
        {
            Dimensions = 0;
            Sizes[0] = 0;
            Sizes[1] = 0;
            Sizes[2] = 0;
        }
        public NDRange(nuint size0)
        {
            Dimensions = 1;
            Sizes[0] = size0;
            Sizes[1] = 1;
            Sizes[2] = 1;
        }
        public NDRange(
            nuint size0,
            nuint size1)
        {
            Dimensions = 2;
            Sizes[0] = size0;
            Sizes[1] = size1;
            Sizes[2] = 1;
        }
        public NDRange(
            nuint size0,
            nuint size1,
            nuint size2)
        {
            Dimensions = 3;
            Sizes[0] = size0;
            Sizes[1] = size1;
            Sizes[2] = size2;
        }

        public nuint this[int i]
        {
            get => Sizes[i];
        }
    }

    /// <summary>
    /// Provide as much program sources as you like. CUDA <pre>.cu</pre> or OpenCL C .cl.
    /// .cl works with OpenCL and sometimes on CUDA backend.
    /// .cu only works on CUDA backend.
    /// </summary>
    public class ProgramSource
    {
        public string? SourceCuda;
        public string? SourceCl;

        public ProgramSource AddCl(string fileName)
        {
            if (SourceCl == null)
            {
                SourceCl = fileName;
            } else
            {
                throw new InvalidOperationException("CL source was already set");
            }

            return this;
        }

        public ProgramSource AddCuda(string fileName)
        {
            if (SourceCuda == null)
            {
                SourceCuda = fileName;
            }
            else
            {
                throw new InvalidOperationException("Cuda source was already set");
            }

            return this;
        }

        public ProgramSource() {}
    }

    public interface IEvent : IDisposable
    {
        void Wait();
        ulong ElapsedMilliseconds { get; }
    }

    public interface IKernel : IDisposable
    {
        IEvent Execute (bool blocking = false);

        NDRange GlobalWork { get; set; }
        NDRange LocalWork { get; set; }

        void SetArg<T> (uint idx, T arg)
            where T : unmanaged, INumber<T>;

        void SetArg<T>(uint idx, IComputeBuffer<T> mem)
            where T: unmanaged, INumber<T>;
    }

    public interface IComputeProgram : IDisposable
    {
        IKernel GetKernel(string kernelName, NDRange globalWork, NDRange localWork);
        byte[][] GetBinaries();
    }

    public interface IComputeBuffer<T> : IDisposable
        where T : unmanaged, INumber<T>
    {
        int Length { get; }
        
        IEvent HostReadTo(Span<T> destination);
        IEvent DeviceReadTo(Span<T> destination);
        IEvent? ToDevice(bool blocking = true);
        IEvent? ToHost(bool blocking = true);
        IEvent CopyHostTo(IComputeBuffer<T> destination, bool blocking = true);
        IEvent CopyDeviceTo(IComputeBuffer<T> destination, bool blocking = false);
    }

    /// <summary>
    /// Device handle: owns the context/queue of one backend and creates
    /// buffers, programs and such on it. Everything created by a handle
    /// lives and dies with it.
    /// </summary>
    public interface IComputeHandle : IDisposable
    {
        /// <summary>Whether the backend can be initialized on this machine (driver/device present).</summary>
        static abstract bool IsAvailable { get; }

        string Name { get; }
        string DeviceName { get; }

        /// <summary>Preferred local work size for 1D kernels on this device.</summary>
        nuint Preferred1D { get; }

        IComputeBuffer<T> CreateBuffer<T>(int length, BufferFlags flags)
            where T : unmanaged, INumber<T>;

        IComputeBuffer<T> CreateBuffer<T>(ReadOnlySpan<T> init, BufferFlags flags)
            where T : unmanaged, INumber<T>;

        /// <summary>Compile a .cl file, work on both CUDA and OpenCL backends.</summary>
        IComputeProgram CreateProgram(string fileName, string prependSource = "");

        /// <summary>Block until everything enqueued through this handle completes.</summary>
        void Finish();
    }

    /// <summary>
    /// Global storage of the main compute handle. One backend at a time;
    /// SetMainHandle disposes the previous handle, so buffers/programs/kernels
    /// created on it become invalid. Static caches must subscribe to OnDeinit
    /// (fired before the old handle is disposed) to survive a switch.
    /// </summary>
    public static class MainHandle
    {
        static IComputeHandle? _scHandle;

        public static IComputeHandle SCHandle =>
            _scHandle ?? throw new InvalidOperationException(
                "Handle.SetMainHandle must be called before any SparkCompute usage");

        public static event Action? OnDeinit;

        public static void SetMainHandle(IComputeHandle handle)
        {
            if (_scHandle is not null)
            {
                OnDeinit?.Invoke();
                OnDeinit = null;
                _scHandle.Dispose();
            }
            _scHandle = handle;
        }
    }
}
