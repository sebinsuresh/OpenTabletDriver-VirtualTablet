using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using OpenTabletDriver.Plugin.Devices;

namespace OpenTabletDriver.Devices.VirtualDevice
{
    public class VirtualDeviceEndpointStream : IDeviceEndpointStream
    {
        private string pipeName;
        private int maxReportLength;
        private byte[] lengthBuf = new byte[4];

        private NamedPipeClientStream pipe;

        public VirtualDeviceEndpointStream(string pipeName, int maxReportLength)
        {
            this.pipeName = pipeName;
            this.maxReportLength = maxReportLength;
            this.pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.In, PipeOptions.Asynchronous);
            this.pipe.Connect(1000);
            this.pipe.ReadMode = PipeTransmissionMode.Byte;
        }

        public byte[] Read()
        {
            ReadExact(this.lengthBuf, 0, 4);
            // TODO: implication of little/big endian?
            var len = BinaryPrimitives.ReadInt32LittleEndian(lengthBuf);
            if (len <= 0 || len > Math.Max(this.maxReportLength, 4096))
            {
                throw new InvalidDataException("Invalid frame length from virtual input: " + len);
            }

            var buf = new byte[len];
            ReadExact(buf, 0, len);
            return buf;
        }

        private void ReadExact(byte[] buf, int offset, int count)
        {
            var read = 0;
            while (read < count)
            {
                var n = pipe.Read(buf, offset + read, count - read);
                if (n == 0)
                {
                    throw new EndOfStreamException("Virtual pipe closed");
                }
                read += n;
            }
        }

        public void Write(byte[] buffer)
        {
            // TODO: Implement write if needed
            throw new System.NotImplementedException();

            // // Copilot:
            // if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            // // simple framing for replies: length-prefix + payload
            // var lenBuf = new byte[4];
            // BinaryPrimitives.WriteInt32LittleEndian(lenBuf, buffer.Length);
            // pipe.Write(lenBuf, 0, 4);
            // pipe.Write(buffer, 0, buffer.Length);
            // pipe.Flush();
        }

        public void GetFeature(byte[] buffer)
        {
            // TODO: Implement feature if needed
            throw new System.NotImplementedException();
        }

        public void SetFeature(byte[] buffer)
        {
            // TODO: Implement feature if needed
            throw new System.NotImplementedException();
        }

        public void Dispose()
        {
            pipe.Flush();
            pipe.Dispose();
        }
    }
}