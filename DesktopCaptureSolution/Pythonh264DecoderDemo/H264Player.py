import av           #pip install av opencv-python
import cv2
import socket
import struct
import numpy as np

class H264Player:
    def __init__(self, host, port):
        self.host = host
        self.port = port
        self.sock = None
        self.running = False
        self.codec = None
        self.last_width = 0
        self.last_height = 0
        self.window_name = 'H.264 Player'

    def connect(self):
        self.sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        self.sock.connect((self.host, self.port))
        self.running = True
        print(f"已连接到 {self.host}:{self.port}")

    def recv_exact(self, size):
        data = b''
        while len(data) < size:
            chunk = self.sock.recv(size - len(data))
            if not chunk:
                raise ConnectionError("连接已断开")
            data += chunk
        return data

    def recv_frame(self):
        total_len_bytes = self.recv_exact(4)
        total_len = struct.unpack('<I', total_len_bytes)[0]
        raw = self.recv_exact(total_len)
        width = struct.unpack('<I', raw[0:4])[0]
        height = struct.unpack('<I', raw[4:8])[0]
        step = struct.unpack('<I', raw[8:12])[0]
        h264_data = raw[12:]
        return width, height, h264_data

    def init_codec(self):
        if self.codec:
            self.codec = None
        self.codec = av.CodecContext.create('h264', 'r')
        self.codec.thread_type = 'AUTO'

    def decode_and_display(self):
        self.init_codec()
        DISPLAY_WIDTH = 1280  # 固定显示宽度，可调整
        cv2.namedWindow(self.window_name, cv2.WINDOW_NORMAL)
        print("开始接收并解码流，按 'q' 退出...")

        while self.running:
            try:
                if cv2.getWindowProperty(self.window_name, 4) < 1:
                    print("窗口已关闭，退出...")
                    self.running = False
                    break
            except cv2.error:
                self.running = False
                break

            try:
                width, height, h264_data = self.recv_frame()

                if width != self.last_width or height != self.last_height:
                    print(f"分辨率变化: {width}x{height}")
                    self.last_width = width
                    self.last_height = height
                    self.init_codec()

                if not h264_data:
                    continue

                packet = av.Packet(h264_data)
                try:
                    for frame in self.codec.decode(packet):
                        img = frame.to_ndarray(format='bgr24')

                        # 计算等比例缩放尺寸
                        scale = DISPLAY_WIDTH / width
                        new_w = DISPLAY_WIDTH
                        new_h = int(height * scale)

                        # 缩放图像
                        resized = cv2.resize(img, (new_w, new_h))

                        # 强制窗口尺寸与缩放图像一致，禁止用户拉伸
                        cv2.resizeWindow(self.window_name, new_w, new_h)

                        cv2.imshow(self.window_name, resized)
                        if cv2.waitKey(1) & 0xFF == ord('q'):
                            self.running = False
                            break
                except av.error.InvalidDataError as e:
                    print("解码错误（无效数据）:", e)
                    continue
                except Exception as e:
                    print("解码其他错误:", e)
                    continue

            except (ConnectionError, socket.error) as e:
                print("网络错误:", e)
                break
            except Exception as e:
                print("处理异常:", e)
                continue

        cv2.destroyAllWindows()
        self.close()

    def close(self):
        self.running = False
        if self.sock:
            self.sock.close()

if __name__ == '__main__':
    player = H264Player('192.168.31.179', 11211)  # 修改为你的服务端地址
    player.connect()
    player.decode_and_display()