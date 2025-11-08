using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Threading;
using OpenTabletDriver.Plugin.Devices;
using System.Runtime.InteropServices;

namespace OpenTabletDriver.Devices.VirtualDevice
{
    public class VirtualDeviceEndpointStream : IDeviceEndpointStream
    {
        private readonly Random rng;
        private readonly int maxReportLength;
        private readonly Stopwatch runningSinceLastPause;
        private readonly int sampleDelayMs = 8;
        private readonly int runWindowMs = 10_000; // run for 10 seconds
        private readonly int pauseMs = 5_000; // then pause 5 seconds


        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int vKey);

        // From https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
        const int LSHIFT = 0xA0;
        const int LCTRL = 0xA2;
        const int W = 0x57;
        const int A = 0x41;
        const int S = 0x53;
        const int D = 0x44;
        const int P = 0x50;
        const int R = 0x52;

        private int currX = 100 * (34419 / 3440);
        private int currY = 200 * (19461 / 1440);
        private bool isPressureActive = false;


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
            // if (runningSinceLastPause.ElapsedMilliseconds >= runWindowMs)
            // {
            //     // pause for a while to avoid continuous, non-stop firing
            //     Thread.Sleep(pauseMs);
            //     runningSinceLastPause.Restart();
            // }
            // else
            // {
            //     // small delay between samples to emulate sample rate
            //     Thread.Sleep(sampleDelayMs);
            // }
            Thread.Sleep(sampleDelayMs);

            // Return a mock report. Use fixed length equal to the configured maxReportLength
            // to be compatible with callers that expect a consistent report size.
            var len = maxReportLength;
            var buf = new byte[len];

            // Random x and y
            // var x = 200 + rng.Next(34419 / 6);
            // var y = (200 * (19461 / 1440)) + rng.Next(19461 / 6);
            // var x = 34419;
            // var y = 19461;

            if (IsKeyPressed(W))
            {
                currY -= 10 * (19461 / 1440);
                currY = Math.Max(currY, 0);
            }
            if (IsKeyPressed(S))
            {
                currY += 10 * (19461 / 1440);
                currY = Math.Min(currY, 19461);
            }
            if (IsKeyPressed(A))
            {
                currX -= 10 * (34419 / 3440);
                currX = Math.Max(currX, 0);
            }
            if (IsKeyPressed(D))
            {
                currX += 10 * (34419 / 3440);
                currX = Math.Min(currX, 34419);
            }

            buf[2] = (byte)currX;
            buf[3] = (byte)(currX >> 8);
            buf[4] = (byte)currY;
            buf[5] = (byte)(currY >> 8);

            // set pen buttons to all 0:
            buf[1] = 0b00000000;

            // TODO: should only toggle after key release and press again
            if (IsKeyPressed(R) && isPressureActive)
            {
                isPressureActive = false;
            }
            else if (IsKeyPressed(R) && !isPressureActive)
            {
                isPressureActive = true;
            }
            // set pen pressure:
            var pressure = isPressureActive ? 1000 : 0;
            buf[6] = (byte)pressure;
            buf[7] = (byte)(pressure >> 8);

            return buf;
        }

        private static bool IsKeyPressed(int keyCode)
        {
            return (GetAsyncKeyState(keyCode) & 0x8000) != 0;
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