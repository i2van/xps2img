using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Xps2Img.Utils
{
    public static partial class ProcessorAffinity
    {
        private static readonly IntPtr CurrentProcess = new IntPtr(-1);

        private const int CpuSetInformation = 0;

        private readonly record struct CpuSet(uint Id, ushort Group, byte LogicalProcessorIndex);

        // Processor index is a system-wide one: processors are ordered by group, then by index within the group.
        public static void Set(IEnumerable<int> processors)
        {
            var cpuSets = GetCpuSets();

            CpuSet[] selectedCpuSets = [.. processors.Distinct().Where(p => p >= 0 && p < cpuSets.Length).Select(p => cpuSets[p])];

            if (selectedCpuSets.Length == 0)
            {
                return;
            }

            // Hard affinity mask covers only a single processor group up to the pointer size bits.
            if (cpuSets.All(static c => c.Group == 0 && c.LogicalProcessorIndex < IntPtr.Size * 8))
            {
                using var process = Process.GetCurrentProcess();
                process.ProcessorAffinity = new IntPtr(selectedCpuSets.Aggregate(0L, static (mask, c) => mask | (1L << c.LogicalProcessorIndex)));
                return;
            }

            // CPU Sets span all processor groups, so more than 64 processors are supported.
            uint[] cpuSetIds = [.. selectedCpuSets.Select(static c => c.Id)];

            if (!SetProcessDefaultCpuSets(CurrentProcess, cpuSetIds, (uint)cpuSetIds.Length))
            {
                throw new Win32Exception();
            }
        }

        private static unsafe CpuSet[] GetCpuSets()
        {
            GetSystemCpuSetInformation(null, 0, out var length, CurrentProcess, 0);

            var buffer = new byte[length];

            fixed (byte* information = buffer)
            {
                if (!GetSystemCpuSetInformation(information, length, out length, CurrentProcess, 0))
                {
                    throw new Win32Exception();
                }
            }

            List<CpuSet> cpuSets = [];

            // SYSTEM_CPU_SET_INFORMATION: Size(4), Type(4), Id(4), Group(2), LogicalProcessorIndex(1), ...
            for (var offset = 0; offset + 15 <= length;)
            {
                var entry = buffer.AsSpan(offset);
                var size = BinaryPrimitives.ReadInt32LittleEndian(entry);

                if (size <= 0)
                {
                    break;
                }

                if (BinaryPrimitives.ReadInt32LittleEndian(entry[4..]) == CpuSetInformation)
                {
                    cpuSets.Add(new CpuSet(
                        BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]),
                        BinaryPrimitives.ReadUInt16LittleEndian(entry[12..]),
                        entry[14]));
                }

                offset += size;
            }

            return [.. cpuSets.OrderBy(static c => c.Group).ThenBy(static c => c.LogicalProcessorIndex)];
        }

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static unsafe partial bool GetSystemCpuSetInformation(byte* information, uint bufferLength, out uint returnedLength, IntPtr process, uint flags);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool SetProcessDefaultCpuSets(IntPtr process, uint[] cpuSetIds, uint cpuSetIdCount);
    }
}
