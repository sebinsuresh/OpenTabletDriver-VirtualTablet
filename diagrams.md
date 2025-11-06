Overall:

```mermaid
flowchart LR
  %% Devices
  subgraph PhysicalDevices["Physical / External Sources"]
    USBDevice[/"USB HID / WinUSB Device"/]
    HIDDevice[/"HID Device (HidSharp)"/]
  end

  subgraph VirtualSources["Virtual / Local Sources"]
    VirtualApp["Your .NET app (Named Pipe)"]
  end

  %% Hubs
  subgraph Hubs["Device Hubs (per-platform)"]
    WinRoot["WinUSBRootHub<br/>(SetupDi + CM notifications)"]
    HidRoot["HidSharpDeviceRootHub<br/>(HidSharp)"]
    VirtualHub["VirtualDeviceHub<br/>(custom, [DeviceHub])"]
  end

  %% Aggregator
  RootHub["RootHub (ICompositeDeviceHub)\n• Aggregates hubs\n• Exposes GetDevices()\n• Raises DevicesChanged"]

  %% DI / Discovery
  DeviceHubsProvider["DeviceHubsProvider\n(reflection: [DeviceHub] types)"]
  DriverServiceCollection["DriverServiceCollection\n(wires DeviceHubsProvider → RootHub)"]

  %% Endpoint & stream
  WinInterface["WinUSBInterface\n(device path, descriptors)"]
  WinStream["WinUSBInterfaceStream\n(ReadPipe / WritePipe / ControlTransfer)"]
  HidEndpoint["HidSharpEndpoint\n(Open() → stream)"]
  VirtualEndpoint["VirtualDeviceEndpoint\n(Open() → VirtualDeviceEndpointStream)"]
  VirtualStream["VirtualDeviceEndpointStream\n(Named pipe client)\nRead() → frames"]

  %% Driver pipeline
  Driver["Driver\n• Detect()\n• Matches endpoints → TabletConfiguration\n• Builds InputDeviceTree / InputDevice"]
  ReportParser["ReportParser\n(Parse raw HID report → IDeviceReport)"]
  InputDevice["InputDevice / InputDeviceTree\n• Open endpoint stream\n• Read() loop → feed ReportParser"]

  %% Daemon / UX
  DriverDaemon["DriverDaemon\n(daemon main, RPC host)"]
  UX["Desktop UX / Apps\n(via IPC/RPC)"]

  %% Connections: devices -> hubs
  USBDevice -->|enumerate/notify| WinRoot
  HIDDevice -->|enumerate/notify| HidRoot
  VirtualApp -->|provides frames| VirtualHub

  %% Hubs -> RootHub (aggregation)
  WinRoot -->|"GetDevices()/DevicesChanged"| RootHub
  HidRoot -->|"GetDevices()/DevicesChanged"| RootHub
  VirtualHub -->|"GetDevices()/DevicesChanged"| RootHub

  %% DI discovery path
  DeviceHubsProvider -->|Assembly scan + instantiate| WinRoot
  DeviceHubsProvider -->|...| HidRoot
  DeviceHubsProvider -->|...| VirtualHub
  DriverServiceCollection -->|registers| DeviceHubsProvider
  DriverServiceCollection -->|registers| RootHub

  %% RootHub -> Driver
  RootHub -->|"GetDevices() aggregated"| Driver
  RootHub -.->|"DevicesChanged event (hotplug)"| Driver

  %% Endpoint specifics (example WinUSB)
  WinRoot -->|"TryAdd(DevicePath)"| WinInterface
  WinInterface -->|"Open()"| WinStream
  WinStream -->|"ReadPipe()/ControlTransfer"| InputDevice

  %% HID and Virtual endpoints
  HidRoot -->|creates| HidEndpoint
  HidEndpoint -->|"Open()"| InputDevice

  VirtualHub -->|creates| VirtualEndpoint
  VirtualEndpoint -->|"Open()"| VirtualStream
  VirtualStream -->|"Read() framed HID reports"| InputDevice

  %% Driver pipeline flow
  InputDevice -->|raw bytes| ReportParser
  ReportParser -->|IDeviceReport events| Driver
  Driver -->|exposes tablets| DriverDaemon
  DriverDaemon -->|RPC / IPC| UX

  %% Programmatic hook
  subgraph Notes
    A["Programmatic option:\nRootHub.ConnectDeviceHub(...)"]
    B["Matching rules:\nVendorID/ProductID, report lengths,\ndevice strings & attributes (from config JSON)"]
  end

  A -.-> RootHub
  B -.-> Driver

  style DeviceHubsProvider fill:#f3f4f6,stroke:#333,stroke-width:1px
  style DriverServiceCollection fill:#f3f4f6,stroke:#333,stroke-width:1px
  style RootHub fill:#fff4cc,stroke:#b8860b
  style Driver fill:#e6f4ff,stroke:#1f78b4
  style DriverDaemon fill:#e8ffe6,stroke:#2b8f2b
```

startup and discovery of devices:

```mermaid
sequenceDiagram
  autonumber
  participant Main as Program.Main
  participant Instance as Instance (singleton guard)
  participant Rpc as RpcHost<DriverDaemon>
  participant Builder as DriverBuilder
  participant DI as DriverServiceCollection / DI
  participant HubsProv as DeviceHubsProvider
  participant Root as RootHub (ICompositeDeviceHub)
  participant WinRoot as WinUSBRootHub
  participant HidRoot as HidSharpDeviceRootHub
  participant VirtualHub as VirtualDeviceHub (optional)
  participant Driver as Driver
  participant ConfigProv as DeviceConfigurationProvider
  participant ParserProv as ReportParserProvider
  participant Device as IDeviceEndpoint (WinUSBInterface/HidSharpEndpoint/VirtualDeviceEndpoint)
  participant Stream as IDeviceEndpointStream (WinUSBInterfaceStream/VirtualDeviceEndpointStream)
  participant InputDev as InputDevice / InputDeviceTree

  Main->>Instance: Start (Instance guard)
  Main->>Rpc: Create RPC host
  Main->>Builder: new DriverBuilder()
  Builder->>DI: Build default services (DriverServiceCollection)
  DI->>HubsProv: instantiate DeviceHubsProvider(serviceProvider)
  HubsProv->>HubsProv: Assembly scan for [DeviceHub] types
  HubsProv->>WinRoot: instantiate WinUSBRootHub
  HubsProv->>HidRoot: instantiate HidSharpDeviceRootHub
  alt VirtualHub present with [DeviceHub]
    HubsProv->>VirtualHub: instantiate VirtualDeviceHub
  end
  DI->>Root: register RootHub (WithProvider(hubsProvider))
  Builder->>Driver: Build<Driver>(out services) (adds IDriver)
  Main->>Rpc: host.Run(new DriverDaemon(driver))
  Rpc->>DriverDaemon: DriverDaemon ctor (receives Driver)
  DriverDaemon->>Driver: Driver.Detect()  (initial detection)
  Driver->>Root: CompositeDeviceHub.GetDevices() / subscribe DevicesChanged
  Root->>WinRoot: call GetDevices()
  WinRoot->>WinRoot: enumerate SetupDi + create WinUSBInterface per device
  WinRoot-->>Root: return list of WinUSBInterface endpoints
  Root->>HidRoot: call GetDevices()
  HidRoot->>HidRoot: enumerate HidSharp devices -> create HidSharpEndpoint
  HidRoot-->>Root: return list of HidSharpEndpoint endpoints
  alt VirtualHub instantiated
    Root->>VirtualHub: call GetDevices()
    VirtualHub-->>Root: return VirtualDeviceEndpoint
  end
  Root-->>Driver: aggregated list of endpoints
  Driver->>ConfigProv: load TabletConfigurations
  Driver->>Driver: Match endpoints to TabletConfiguration (VendorID/ProductID, report lengths, device strings, attributes)
  alt match found
    Driver->>InputDev: instantiate InputDevice(InputDeviceTree) with endpoint.Open()
    InputDev->>Device: Device.Open() -> returns Stream
    InputDev->>Stream: Start read loop (Read() -> raw bytes)
    Stream-->>InputDev: raw HID report bytes
    InputDev->>ParserProv: Submit raw bytes to ReportParser -> IDeviceReport
    InputDev->>DriverDaemon: Report events -> daemon -> RPC -> UX
  else no match
    Driver->>Driver: device ignored (no matching configuration)
  end
  %% Hotplug flow
  WinRoot->>Root: when device arrival/removal: DevicesChanged event
  Root->>Driver: Deliver DevicesChanged -> Driver.Detect() / update InputDevice trees
```
