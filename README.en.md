# Desktop Capture Solution

A powerful cross-platform desktop capture and remote transmission solution, supporting multiple capture modes (H.264 encoding), network transmission (TCP/WebSocket), and multiple clients (WPF/WinForms/Avalonia).

## Project Introduction

DesktopCaptureSolution is a complete desktop capture and remote desktop transmission system featuring a modular design that supports various screen capture technologies:

- **DXGI Capture** - High-performance screen capture using DirectX Graphics Infrastructure
- **GDI Capture** - Traditional screen capture using Graphics Device Interface
- **WGC Capture** - Windows Graphics Capture API (Windows 10+)

### Main Features

- 🎥 Support for multiple screen capture modes
- 📦 H.264 video encoding compression
- 🌐 Dual protocol support: TCP and WebSocket
- 🖥️ Multi-platform clients (WPF, WinForms, Avalonia)
- 📡 Remote control (Mouse, Keyboard)
- 🔄 Real-time frame rate display

## Project Structure

```
DesktopCaptureSolution/
├── AvaloniaClient/              # Avalonia Cross-platform Client
├── CommonLibrary/               # Common Library
│   ├── Commons/                 # Core Functions
│   │   ├── MonitorSerivce.cs    # Monitor Service
│   │   ├── MonitorTcpDesktopService.cs   # TCP Desktop Service
│   │   ├── MonitorWebDesktopService.cs   # WebSocket Desktop Service
│   │   └── ControlManager.cs    # Control Command Management
│   ├── FFMpegs/                 # FFmpeg Codec
│   │   ├── DynamicH264Encoder.cs   # H.264 Encoder
│   │   └── DynamicH264Decoder.cs   # H.264 Decoder
│   └── Models/                  # Data Models
├── ConsoleServer/               # Console Server
├── DXGIScreenCaptureLibrary/    # DXGI Capture Library
├── DesktopRemoteServerApp/      # WPF Remote Server
├── GdiCaptureLibrary/           # GDI Capture Library
├── ModelLibrary/                # Model Library
├── RemoteClientApp/             # WPF Remote Client
├── ScreenManagerLibrary/        # Screen Manager
├── WGCCaptureLibrary/           # WGC Capture Library
├── WinFormsAppDemo/             # WinForms Demo
└── WpfAppDemo/                  # WPF Demo
```

## Technology Stack

- **.NET 8.0**
- **Avalonia UI** - Cross-platform UI Framework
- **WPF** - Windows Presentation Foundation
- **WinForms** - Windows Forms
- **FFmpeg** - Video Codec
- **SharpDX** - DirectX Wrapper

## Quick Start

### Environment Requirements

- .NET 8.0 SDK
- Windows 10/11 (Required for some features)
- FFmpeg (Optional, for advanced encoding)

### Building the Project

```bash
cd DesktopCaptureSolution
dotnet build
```

### Running the Server

1. Build the `DesktopRemoteServerApp` project
2. Run the generated executable
3. Select capture mode (DXGI/GDI/WGC)
4. Set the port number and click Start Capture

### Running the Client

#### WPF Client

1. Build and run `RemoteClientApp`
2. Enter the server IP address
3. Enter the capture port number and control port number
4. Click Connect

#### Web Client

Simply open the `WebClientDemo.html` file directly in a browser.

## Usage Instructions

### Capture Modes

The project supports three screen capture modes:

| Mode | Description | Platform Requirement |
|------|-------------|----------------------|
| DXGI | Uses DirectX capture, best performance | Windows 7+ |
| GDI | Traditional GDI capture, best compatibility | Windows XP+ |
| WGC | Windows 10 new API | Windows 10+ |

### Network Protocols

- **TCP** - Traditional TCP sockets transmission
- **WebSocket** - Browser-friendly, supports `WebClientDemo.html`

### Remote Control

Clients can remotely control the server desktop:
- Mouse movement, click
- Keyboard input
- Scroll wheel scrolling

## Example Code

### Server-side Capture

```csharp
var desktopCapture = new DesktopCaptureManager();
desktopCapture.FrameArrived += (sender, frame) => {
    // Handle captured frame
};
desktopCapture.StartCapture(CaptureMode.DXGI);
```

### Client Connection

```csharp
var client = new RemoteCaptureClient();
client.FrameEvent += (sender, data) => {
    // Display received frame
};
client.Start("192.168.1.100", 9000);
```

## Performance Optimization

- H.264 hardware encoding support
- CPU affinity settings (multi-core optimization)
- Frame buffer management
- Bandwidth adaptation

## License

This project is for learning and research purposes only.