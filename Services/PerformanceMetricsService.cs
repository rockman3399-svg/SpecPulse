using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace SpecPulse.Services;

public sealed class PerformanceSnapshot
{
    public int ProcessCount { get; init; }
    public int ThreadCount { get; init; }
    public int HandleCount { get; init; }
    public TimeSpan Uptime { get; init; }

    public double MemoryTotalGb { get; init; }
    public double MemoryUsedGb { get; init; }
    public double MemoryAvailableGb { get; init; }
    public double MemoryCommittedGb { get; init; }
    public double MemoryCommitLimitGb { get; init; }
    public double MemoryCommitPeakGb { get; init; }
    public double SystemCacheGb { get; init; }
    public double KernelPagedMb { get; init; }
    public double KernelNonpagedMb { get; init; }
    public uint MemoryLoadPercent { get; init; }

    public double NetworkRxKbps { get; init; }
    public double NetworkTxKbps { get; init; }
}

public sealed class PerformanceMetricsService
{
    private long _lastRxBytes;
    private long _lastTxBytes;
    private DateTime _lastNetTime = DateTime.MinValue;

    public PerformanceSnapshot Collect()
    {
        var procs = Process.GetProcesses();
        var threadCount = 0;
        var handleCount = 0;
        foreach (var p in procs)
        {
            try
            {
                threadCount += p.Threads.Count;
                handleCount += p.HandleCount;
            }
            catch { }
            finally
            {
                p.Dispose();
            }
        }

        double totalGb = 0, usedGb = 0, availGb = 0, commitUsedGb = 0, commitLimitGb = 0;
        uint loadPct = 0;
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref mem))
        {
            totalGb = mem.ullTotalPhys / (1024.0 * 1024 * 1024);
            availGb = mem.ullAvailPhys / (1024.0 * 1024 * 1024);
            usedGb = Math.Max(0, totalGb - availGb);
            commitLimitGb = mem.ullTotalPageFile / (1024.0 * 1024 * 1024);
            var commitAvailGb = mem.ullAvailPageFile / (1024.0 * 1024 * 1024);
            commitUsedGb = Math.Max(0, commitLimitGb - commitAvailGb);
            loadPct = mem.dwMemoryLoad;
        }

        var (rxKbps, txKbps) = ReadNetworkThroughput();

        double commitPeakGb = 0, sysCacheGb = 0, kernelPagedMb = 0, kernelNonpagedMb = 0;
        var pi = new PERFORMANCE_INFORMATION { cb = (uint)Marshal.SizeOf<PERFORMANCE_INFORMATION>() };
        if (GetPerformanceInfo(out pi, pi.cb))
        {
            double pageSize = (double)pi.PageSize;
            commitPeakGb = pi.CommitPeak.ToUInt64() * pageSize / (1024.0 * 1024 * 1024);
            sysCacheGb = pi.SystemCache.ToUInt64() * pageSize / (1024.0 * 1024 * 1024);
            kernelPagedMb = pi.KernelPaged.ToUInt64() * pageSize / (1024.0 * 1024);
            kernelNonpagedMb = pi.KernelNonpaged.ToUInt64() * pageSize / (1024.0 * 1024);
        }

        return new PerformanceSnapshot
        {
            ProcessCount = procs.Length,
            ThreadCount = threadCount,
            HandleCount = handleCount,
            Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64),
            MemoryTotalGb = totalGb,
            MemoryUsedGb = usedGb,
            MemoryAvailableGb = availGb,
            MemoryCommittedGb = commitUsedGb,
            MemoryCommitLimitGb = commitLimitGb,
            MemoryCommitPeakGb = commitPeakGb,
            SystemCacheGb = sysCacheGb,
            KernelPagedMb = kernelPagedMb,
            KernelNonpagedMb = kernelNonpagedMb,
            MemoryLoadPercent = loadPct,
            NetworkRxKbps = rxKbps,
            NetworkTxKbps = txKbps
        };
    }

    private (double RxKbps, double TxKbps) ReadNetworkThroughput()
    {
        long totalRx = 0, totalTx = 0;
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()
                         .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                                     n.NetworkInterfaceType != NetworkInterfaceType.Loopback))
            {
                var stats = nic.GetIPStatistics();
                totalRx += stats.BytesReceived;
                totalTx += stats.BytesSent;
            }
        }
        catch { return (0, 0); }

        var now = DateTime.UtcNow;
        if (_lastNetTime == DateTime.MinValue)
        {
            _lastRxBytes = totalRx;
            _lastTxBytes = totalTx;
            _lastNetTime = now;
            return (0, 0);
        }

        var elapsedSec = (now - _lastNetTime).TotalSeconds;
        var rxKbps = elapsedSec > 0 ? Math.Max(0, (totalRx - _lastRxBytes) * 8.0 / 1000.0 / elapsedSec) : 0;
        var txKbps = elapsedSec > 0 ? Math.Max(0, (totalTx - _lastTxBytes) * 8.0 / 1000.0 / elapsedSec) : 0;

        _lastRxBytes = totalRx;
        _lastTxBytes = totalTx;
        _lastNetTime = now;
        return (rxKbps, txKbps);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PERFORMANCE_INFORMATION
    {
        public uint cb;
        public UIntPtr CommitTotal;
        public UIntPtr CommitLimit;
        public UIntPtr CommitPeak;
        public UIntPtr PhysicalTotal;
        public UIntPtr PhysicalAvailable;
        public UIntPtr SystemCache;
        public UIntPtr KernelTotal;
        public UIntPtr KernelPaged;
        public UIntPtr KernelNonpaged;
        public UIntPtr PageSize;
        public uint HandleCount;
        public uint ProcessCount;
        public uint ThreadCount;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, uint cb);
}
