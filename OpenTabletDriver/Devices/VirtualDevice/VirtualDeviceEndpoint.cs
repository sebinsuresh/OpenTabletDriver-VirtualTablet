using System;
using System.Collections.Generic;
using OpenTabletDriver.Plugin.Devices;

namespace OpenTabletDriver.Devices.VirtualDevice
{
    public unsafe class VirtualDeviceEndpoint : IDeviceEndpoint
    {
        private string pipeName;

        public int InputReportLength { get; }

        public int ProductID => 420;

        public int VendorID => 420;

        public int OutputReportLength => 64;

        public int FeatureReportLength => 64;

        public string Manufacturer => "Virtual";

        public string ProductName => "Tablet";

        public string FriendlyName => "Virtual Tablet Device";

        public string SerialNumber => Guid.NewGuid().ToString();

        public string DevicePath => "//@VirtualTabletDevice";

        public bool CanOpen => true;

        public IDictionary<string, string> DeviceAttributes => new Dictionary<string, string>();

        public VirtualDeviceEndpoint(string pipeName, int inputReportLength = 64)
        {
            this.pipeName = pipeName;
            this.InputReportLength = inputReportLength;
        }

        public string GetDeviceString(byte index)
        {
            // TODO: Implement something if this would be needed
            throw new System.NotImplementedException();
        }

        public IDeviceEndpointStream Open()
        {
            return new VirtualDeviceEndpointStream(this.pipeName, this.InputReportLength);
        }
    }
}
