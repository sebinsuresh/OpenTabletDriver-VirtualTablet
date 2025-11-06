using System;
using System.Collections.Generic;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Devices;

namespace OpenTabletDriver.Devices.VirtualDevice
{
    [DeviceHub]
    public class VirtualDeviceHub : IDeviceHub
    {
        public event EventHandler<DevicesChangedEventArgs> DevicesChanged;
        private readonly List<IDeviceEndpoint> devices;

        public VirtualDeviceHub()
        {
            var endpoint = new VirtualDeviceEndpoint(VirtualDeviceConstants.PipeName, inputReportLength: 64);
            this.devices = new List<IDeviceEndpoint> { endpoint };
        }

        public IEnumerable<IDeviceEndpoint> GetDevices()
        {
            // RootHub calls this during startup enumeration
            return this.devices;
        }
    }
}
