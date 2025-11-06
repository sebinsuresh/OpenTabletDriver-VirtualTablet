using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Threading;
using OpenTabletDriver.Plugin.Devices;

namespace OpenTabletDriver.Devices.VirtualDevice
{
    public class VirtualDeviceEndpointStream : IDeviceEndpointStream
    {
        private readonly Random rng;
        private readonly int maxReportLength;
        private readonly Stopwatch runningSinceLastPause;
        private readonly int sampleDelayMs = 8; // ~125Hz
        private readonly int runWindowMs = 10_000; // run for 10 seconds
        private readonly int pauseMs = 5_000; // then pause 5 seconds

        public VirtualDeviceEndpointStream(string pipeName, int maxReportLength)
        {
            // Named pipe path replaced by a mock provider for testing.
            // Keep signature compatible with VirtualDeviceEndpoint.
            this.maxReportLength = Math.Max(1, maxReportLength);
            this.rng = new Random();
            this.runningSinceLastPause = Stopwatch.StartNew();
        }

        public byte[] Read()
        {
            // Throttle generation to simulate a real device and avoid flooding the system.
            if (runningSinceLastPause.ElapsedMilliseconds >= runWindowMs)
            {
                // pause for a while to avoid continuous, non-stop firing
                Thread.Sleep(pauseMs);
                runningSinceLastPause.Restart();
            }
            else
            {
                // small delay between samples to emulate sample rate
                Thread.Sleep(sampleDelayMs);
            }

            // Return a mock report. Use fixed length equal to the configured maxReportLength
            // to be compatible with callers that expect a consistent report size.
            var len = maxReportLength;
            var buf = new byte[len];

            // Random x and y
            var x = 200 + rng.Next(34419 / 4);
            var y = 200 + rng.Next(19461 / 4);
            // var x = 34419;
            // var y = 19461;

            buf[2] = (byte)x;
            buf[3] = (byte)(x >> 8);
            buf[4] = (byte)y;
            buf[5] = (byte)(y >> 8);
            
            // set pen buttons to all 0:
            buf[1] = 0b00000000;

            return buf;
        }

        public void Write(byte[] buffer)
        {
            // Mock stream does not support writing to a device. No-op.
            return;
        }

        public void GetFeature(byte[] buffer)
        {
            // Not supported on the mock provider. Fill with zeros to avoid exceptions in callers that expect data.
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            Array.Clear(buffer, 0, buffer.Length);
        }

        public void SetFeature(byte[] buffer)
        {
            // No-op for mock provider.
            return;
        }

        public void Dispose()
        {
            // Nothing to dispose for the mock provider.
        }
    }
}