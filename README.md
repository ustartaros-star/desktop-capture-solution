# 桌面捕获解决方案

一个功能强大的跨平台桌面捕获与远程传输解决方案，支持多种捕获模式（H.264编码）、网络传输（TCP/WebSocket）和多种客户端（WPF/WinForms/Avalonia）。

## 项目简介

DesktopCaptureSolution 是一个完整的桌面捕获与远程桌面传输系统，采用模块化设计，支持多种屏幕捕获技术：

- **DXGI 捕获** - 使用 DirectX Graphics Infrastructure 进行高性能屏幕捕获
- **GDI 捕获** - 使用 Graphics Device Interface 进行传统屏幕捕获
- **WGC 捕获** - 使用 Windows Graphics Capture API（Windows 10+）

### 主要特性

- 🎥 多种屏幕捕获模式支持
- 📦 H.264 视频编码压缩
- 🌐 TCP 与 WebSocket 双协议支持
- 🖥️ 多平台客户端（WPF、WinForms、Avalonia）
- 📡 远程控制（鼠标、键盘）
- 🔄 实时帧率显示

## 项目结构

```
DesktopCaptureSolution/
├── AvaloniaClient/              # Avalonia 跨平台客户端
├── CommonLibrary/               # 公共类库
│   ├── Commons/                 # 核心功能
│   │   ├── MonitorSerivce.cs    # 监控服务
│   │   ├── MonitorTcpDesktopService.cs   # TCP 桌面服务
│   │   ├── MonitorWebDesktopService.cs   # WebSocket 桌面服务
│   │   └── ControlManager.cs    # 控制指令管理
│   ├── FFMpegs/                 # FFmpeg 编解码
│   │   ├── DynamicH264Encoder.cs   # H.264 编码器
│   │   └── DynamicH264Decoder.cs   # H.264 解码器
│   └── Models/                  # 数据模型
├── ConsoleServer/               # 控制台服务器
├── DXGIScreenCaptureLibrary/    # DXGI 捕获库
├── DesktopRemoteServerApp/      # WPF 远程服务器
├── GdiCaptureLibrary/           # GDI 捕获库
├── ModelLibrary/                # 模型库
├── RemoteClientApp/             # WPF 远程客户端
├── ScreenManagerLibrary/        # 屏幕管理器
├── WGCCaptureLibrary/           # WGC 捕获库
├── WinFormsAppDemo/             # WinForms 示例
└── WpfAppDemo/                  # WPF 示例
```

## 技术栈

- **.NET 8.0**
- **Avalonia UI** - 跨平台 UI 框架
- **WPF** - Windows Presentation Foundation
- **WinForms** - Windows Forms
- **FFmpeg** - 视频编解码
- **SharpDX** - DirectX 封装

## 快速开始

### 环境要求

- .NET 8.0 SDK
- Windows 10/11（部分功能需要）
- FFmpeg（可选，用于高级编码）

### 编译项目

```bash
cd DesktopCaptureSolution
dotnet build
```

### 运行服务器

1. 编译 `DesktopRemoteServerApp` 项目
2. 运行生成的可执行文件
3. 选择捕获模式（DXGI/GDI/WGC）
4. 设置端口号并点击开始捕获

### 运行客户端

#### WPF 客户端

1. 编译并运行 `RemoteClientApp`
2. 输入服务器 IP 地址
3. 输入捕获端口号和控制端口号
4. 点击连接

#### Web 客户端

直接用浏览器打开 `WebClientDemo.html` 文件即可。

## 使用说明

### 捕获模式

项目支持三种屏幕捕获模式：

| 模式 | 说明 | 平台要求 |
|------|------|----------|
| DXGI | 使用 DirectX 捕获，性能最佳 | Windows 7+ |
| GDI | 传统 GDI 捕获，兼容性最好 | Windows XP+ |
| WGC | Windows 10 新 API | Windows 10+ |

### 网络协议

- **TCP** - 传统 TCP  sockets 传输
- **WebSocket** - 浏览器友好，支持 `WebClientDemo.html`

### 远程控制

客户端可以远程控制服务器桌面：
- 鼠标移动、点击
- 键盘输入
- 滚轮滚动

## 示例代码

### 服务器端捕获

```csharp
var desktopCapture = new DesktopCaptureManager();
desktopCapture.FrameArrived += (sender, frame) => {
    // 处理捕获的帧
};
desktopCapture.StartCapture(CaptureMode.DXGI);
```

### 客户端连接

```csharp
var client = new RemoteCaptureClient();
client.FrameEvent += (sender, data) => {
    // 显示接收到的帧
};
client.Start("192.168.1.100", 9000);
```

## 性能优化

- H.264 硬件编码支持
- CPU 亲和性设置（多核优化）
- 帧缓冲管理
- 带宽自适应

## 许可证

本项目仅供学习研究使用。