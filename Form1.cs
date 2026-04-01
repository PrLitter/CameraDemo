using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace CameraDemo
{
    public partial class Form1 : Form
    {
        public static int Start = 0;
        private int m_lUserID = -1;
        private bool isStartMonitor = false;
        private bool isLogin = false;
        private bool isSdkInitialized = false;

        // 回调委托实例
        private CHCNetSDK.LOGINRESULTCALLBACK loginCallback;

        public CHCNetSDK.NET_DVR_PTZPOS m_struPtzCfg;
        public CHCNetSDK.NET_DVR_USER_LOGIN_INFO struLogInfo;
        public CHCNetSDK.NET_DVR_DEVICEINFO_V40 DeviceInfo;
        public CHCNetSDK.NET_DVR_DEVICEINFO_V30 DeviceInfoV30;

        public Form1()
        {
            InitializeComponent();

            // 1. 初始化回调委托
            loginCallback = new CHCNetSDK.LOGINRESULTCALLBACK(LoginCallback);

            // 2. 初始化SDK
            InitializeSdk();
        }

        // 登录回调函数（同步登录时不会被调用，但必须有）
        private void LoginCallback(int lUserID, int dwResult, IntPtr lpDeviceInfo, IntPtr pUser)
        {
            // 由于我们使用同步登录(bUseAsynLogin = false)，这个回调不会被调用
            // 但必须存在，因为结构体需要这个委托实例
            Console.WriteLine($"登录回调被调用，用户ID: {lUserID}, 结果: {dwResult}");
        }

        private void InitializeSdk()
        {
            try
            {
                // 初始化SDK
                isSdkInitialized = CHCNetSDK.NET_DVR_Init();

                if (isSdkInitialized)
                {
                    currentState.Text = "SDK初始化成功";

                    // 设置SDK日志路径（可选）
                    CHCNetSDK.NET_DVR_SetLogToFile(3, @"E:\SdkLog\", true);
                }
                else
                {
                    uint error = CHCNetSDK.NET_DVR_GetLastError();
                    currentState.Text = $"SDK初始化失败，错误代码: {error}";
                    MessageBox.Show($"SDK初始化失败，错误代码: {error}");
                }
            }
            catch (Exception ex)
            {
                currentState.Text = $"SDK初始化异常: {ex.Message}";
                MessageBox.Show($"SDK初始化异常: {ex.Message}");
            }
        }

        public void Login()
        {
            // 检查SDK是否已初始化
            if (!isSdkInitialized)
            {
                currentState.Text = "SDK未初始化";
                MessageBox.Show("SDK未初始化，请检查SDK文件");
                return;
            }

            if (isLogin)
            {
                currentState.Text = "用户已登录";
                MessageBox.Show("用户已登录");
                return;
            }

            if (string.IsNullOrEmpty(IPText.Text) || string.IsNullOrEmpty(PortText.Text) ||
                string.IsNullOrEmpty(UserNameText.Text) || string.IsNullOrEmpty(PasswordText.Text))
            {
                currentState.Text = "请输入完整登录信息";
                MessageBox.Show("请设置好ip、端口号、用户名和密码");
                isLogin = false;
                return;
            }
            try
            {
                // 先尝试V30接口
                bool loginSuccess = TryV30Login();

                if (!loginSuccess)
                {
                    // 如果V30失败，尝试V40
                    loginSuccess = TryV40Login();
                }

                if (!loginSuccess)
                {
                    // 两个接口都失败，显示详细错误
                    ShowLoginFailure();
                }
            }
            catch (Exception ex)
            {
                currentState.Text = $"登录异常: {ex.Message}";
                MessageBox.Show($"登录过程异常: {ex.Message}", "异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 尝试V30登录
        private bool TryV30Login()
        {
            try
            {
                DeviceInfoV30 = new CHCNetSDK.NET_DVR_DEVICEINFO_V30();

                m_lUserID = CHCNetSDK.NET_DVR_Login_V30(
                    IPText.Text.Trim(),
                    short.Parse(PortText.Text.Trim()),
                    UserNameText.Text.Trim(),
                    PasswordText.Text.Trim(),
                    ref DeviceInfoV30);

                if (m_lUserID >= 0)
                {
                    isLogin = true;
                    currentState.Text = $"V30登录成功，用户ID: {m_lUserID}";
                    return true;
                }
                else
                {
                    uint v30Error = CHCNetSDK.NET_DVR_GetLastError();
                    Console.WriteLine($"V30登录失败，错误码: {v30Error}");
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        // 尝试V40登录
        private bool TryV40Login()
        {
            try
            {
                struLogInfo = new CHCNetSDK.NET_DVR_USER_LOGIN_INFO();
                DeviceInfo = new CHCNetSDK.NET_DVR_DEVICEINFO_V40();

                // 设备IP地址
                byte[] byIP = System.Text.Encoding.ASCII.GetBytes(IPText.Text.Trim());
                struLogInfo.sDeviceAddress = new byte[129];
                byIP.CopyTo(struLogInfo.sDeviceAddress, 0);

                // 设备用户名
                byte[] byUserName = System.Text.Encoding.ASCII.GetBytes(UserNameText.Text.Trim());
                struLogInfo.sUserName = new byte[64];
                byUserName.CopyTo(struLogInfo.sUserName, 0);

                // 设备密码
                byte[] byPassword = System.Text.Encoding.ASCII.GetBytes(PasswordText.Text.Trim());
                struLogInfo.sPassword = new byte[64];
                byPassword.CopyTo(struLogInfo.sPassword, 0);

                struLogInfo.wPort = ushort.Parse(PortText.Text.Trim());
                struLogInfo.bUseAsynLogin = false;
                struLogInfo.cbLoginResult = loginCallback;
                struLogInfo.pUser = IntPtr.Zero;

                m_lUserID = CHCNetSDK.NET_DVR_Login_V40(ref struLogInfo, ref DeviceInfo);

                if (m_lUserID >= 0)
                {
                    isLogin = true;
                    currentState.Text = $"V40登录成功，用户ID: {m_lUserID}";
                    return true;
                }
                else
                {
                    uint v40Error = CHCNetSDK.NET_DVR_GetLastError();
                    Console.WriteLine($"V40登录失败，错误码: {v40Error}");
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        // 显示登录失败详细信息
        private void ShowLoginFailure()
        {
            // 获取最后的错误码（可能是V30或V40的）
            uint lastError = CHCNetSDK.NET_DVR_GetLastError();
            string errorMsg = GetLoginErrorMsg(lastError);

            string detailedMsg = $"登录失败\n错误代码: {lastError}\n错误描述: {errorMsg}";

            if (lastError == 7)
            {
                detailedMsg += "\n\n可能的解决方案：\n" +
                              "1. 通过Web界面登录摄像头，检查在线用户\n" +
                              "2. 断开其他不必要的连接\n" +
                              "3. 等待几分钟让摄像头自动释放连接\n" +
                              "4. 重启摄像头（如果允许）\n" +
                              "5. 检查是否有其他程序在使用此摄像头";
            }

            currentState.Text = $"登录失败: {errorMsg}";
            ConnectInfoText.Text = detailedMsg;
        }

        // 修改错误信息解释方法
        private string GetLoginErrorMsg(uint errorCode)
        {
            switch (errorCode)
            {
                case 1: return "用户名或密码错误";
                case 2: return "权限不足";
                case 3: return "SDK初始化失败";
                case 4: return "设备不在线或IP地址错误";
                case 5: return "设备添加失败";
                case 6: return "设备已存在";
                case 7: return "设备连接数已满";
                case 8: return "设备不在线或网络不可达";
                case 9: return "设备忙";
                case 10: return "设备类型不匹配";
                case 11: return "设备资源不足";
                case 12: return "设备操作失败";
                case 13: return "设备不支持此操作";
                case 14: return "设备已满";
                case 15: return "设备已存在";
                case 16: return "设备操作超时";
                case 17: return "设备参数错误";
                case 18: return "设备密码错误";
                case 19: return "设备不存在";
                default: return $"未知错误，错误码: {errorCode}";
            }
        }

        // 检查DLL完整性的方法
        private bool CheckDllFiles()
        {
            string appPath = AppDomain.CurrentDomain.BaseDirectory;
            string[] requiredFiles = new string[]
            {
            "HCNetSDK.dll",
            "HCCore.dll",
            "libcrypto-1_1-x64.dll",
            "libssl-1_1-x64.dll",
            "PlayCtrl.dll",
            "SuperRender.dll"
            };

            List<string> missingFiles = new List<string>();

            foreach (string file in requiredFiles)
            {
                string fullPath = Path.Combine(appPath, file);
                if (!File.Exists(fullPath))
                {
                    missingFiles.Add(file);
                }
            }

            // 检查HCNetSDKCom文件夹
            string hcNetSdkComPath = Path.Combine(appPath, "HCNetSDKCom");
            if (!Directory.Exists(hcNetSdkComPath))
            {
                missingFiles.Add("HCNetSDKCom文件夹");
            }
            else if (Directory.GetFiles(hcNetSdkComPath, "*.dll").Length == 0)
            {
                missingFiles.Add("HCNetSDKCom文件夹为空");
            }

            if (missingFiles.Count > 0)
            {
                string msg = "缺少以下必需的DLL文件:\n\n" + string.Join("\n", missingFiles);
                msg += "\n\n请从海康威视官网下载完整SDK开发包，并复制所有DLL到程序目录。";
                currentState.Text = "缺少DLL文件";
                MessageBox.Show(msg, "DLL文件缺失", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }

        // 开始服务
        public void StartService()
        {
            if (isLogin && isSdkInitialized)
            {
                currentState.Text = "摄像头服务启动成功";

                // 启动监控线程
                Thread monitorThread = new Thread(MonitorSignal);
                monitorThread.IsBackground = true;
                monitorThread.Start();
                isStartMonitor = true;

                MessageBox.Show("摄像头服务启动成功");
            }
            else
            {
                currentState.Text = "摄像头服务启动失败";
                if (!isLogin)
                {
                    MessageBox.Show("请先登录设备");
                }
                if (!isSdkInitialized)
                {
                    MessageBox.Show("SDK未初始化");
                }
            }
        }

        // 监控信号线程
        private void MonitorSignal()
        {
            int lastSignal = 0;

            while (isStartMonitor)
            {
                try
                {
                    // 从静态变量读取信号
                    int currentSignal = Form1.Start;

                    // 更新状态
                    this.Invoke(new Action(() => {
                        currentState.Text = $"当前信号: {currentSignal}, 上次信号: {lastSignal}";
                    }));

                    // 信号从0变为1时触发抓图
                    if (lastSignal == 0 && currentSignal == 1)
                    {
                        this.Invoke(new Action(() => {
                            currentState.Text = "检测到抓图信号，开始抓图...";
                        }));

                        bool result = CaptureImage();

                        this.Invoke(new Action(() => {
                            currentState.Text = result ? "抓图完成" : "抓图失败";
                        }));
                    }

                    lastSignal = currentSignal;
                    Thread.Sleep(1000);  // 1秒检查一次
                }
                catch (Exception ex)
                {
                    this.Invoke(new Action(() => {
                        currentState.Text = $"监控异常: {ex.Message}";
                    }));
                    Thread.Sleep(5000);
                }
            }
        }

        // 停止服务
        public void StopService()
        {
            // 停止监控线程
            isStartMonitor = false;

            // 注销登录
            if (m_lUserID >= 0)
            {
                CHCNetSDK.NET_DVR_Logout(m_lUserID);
                m_lUserID = -1;
                isLogin = false;
                currentState.Text = "摄像头已注销";
            }

            // 清理SDK
            if (isSdkInitialized)
            {
                CHCNetSDK.NET_DVR_Cleanup();
                isSdkInitialized = false;
            }

            MessageBox.Show("摄像头服务已停止");
        }

        // 抓图方法
        public bool CaptureImage()
        {
            if (m_lUserID < 0)
            {
                MessageBox.Show("未登录设备，无法抓图");
                return false;
            }

            try
            {
                // 创建按日期分组的目录
                string basePath = @"E:\CameraSnap\";
                string dateFolder = DateTime.Now.ToString("yyyyMMdd");
                string savePath = Path.Combine(basePath, dateFolder);

                // 确保目录存在
                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                // 生成文件名
                string fileName = $"snap_{DateTime.Now:yyyyMMdd_HHmmssfff}.jpg";
                string fullPath = Path.Combine(savePath, fileName);

                CHCNetSDK.NET_DVR_JPEGPARA jpegPara = new CHCNetSDK.NET_DVR_JPEGPARA
                {
                    wPicSize = 0xff,    // 自动分辨率
                    wPicQuality = 2     // 图片质量
                };

                bool result = CHCNetSDK.NET_DVR_CaptureJPEGPicture(
                    m_lUserID,
                    1,  // 通道号
                    ref jpegPara,
                    fullPath);

                if (result)
                {
                    // 验证文件是否生成
                    if (File.Exists(fullPath))
                    {
                        FileInfo fileInfo = new FileInfo(fullPath);
                        currentState.Text = $"抓图成功: {fileInfo.Length}字节";
                        return true;
                    }
                    else
                    {
                        currentState.Text = "抓图成功但文件未生成";
                        return false;
                    }
                }
                else
                {
                    uint error = CHCNetSDK.NET_DVR_GetLastError();
                    currentState.Text = $"抓图失败，错误码: {error}";
                    return false;
                }
            }
            catch (Exception ex)
            {
                currentState.Text = $"抓图异常: {ex.Message}";
                return false;
            }
        }

        // 按钮事件
        private void button1_Click(object sender, EventArgs e)
        {
            if (Start == 1)
            {
                Start = 0;
                btnStart.Text = "开始抓图";
                currentState.Text = "抓图信号已关闭";
            }
            else
            {
                Start = 1;
                btnStart.Text = "停止抓图";
                currentState.Text = "抓图信号已开启";
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            // 先检查DLL文件
            if (!CheckDllFiles())
            {
                return;
            }

            // 如果SDK未初始化，尝试初始化
            if (!isSdkInitialized)
            {
                InitializeSdk();
                if (!isSdkInitialized)
                {
                    return;
                }
            }

            Login();

            if (isLogin && !isStartMonitor)
            {
                StartService();
            }
        }

        private void btnLogOut_Click(object sender, EventArgs e)
        {
            StopService();
        }

        // 窗体关闭事件
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopService();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // 设置默认值
            IPText.Text = "192.168.0.85";
            PortText.Text = "80";
            UserNameText.Text = "admin";
            PasswordText.Text = "LIUZHOU12";
        }
    }
}
