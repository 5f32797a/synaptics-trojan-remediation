using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace FakeEternalReturn
{
    static class Program
    {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        static extern ushort RegisterClassA(ref WNDCLASSA lpWndClass);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        static extern ushort RegisterClassW(ref WNDCLASSW lpWndClass);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        static extern IntPtr CreateWindowExA(
            uint dwExStyle,
            string lpClassName,
            string lpWindowName,
            uint dwStyle,
            int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        static extern bool UpdateWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern int GetMessageA(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        static extern IntPtr DispatchMessageA(ref MSG lpMsg);

        [DllImport("user32.dll")]
        static extern IntPtr DefWindowProcA(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetModuleHandleA(string lpModuleName);

        [DllImport("kernel32.dll")]
        static extern IntPtr VirtualAlloc(IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        delegate IntPtr WndProcDelegate(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        struct WNDCLASSA
        {
            public uint style;
            public WndProcDelegate lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WNDCLASSW
        {
            public uint style;
            public WndProcDelegate lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public POINT pt;
        }

        static IntPtr WndProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam)
        {
            if (uMsg == 0x0002)
            {
                Environment.Exit(0);
            }
            return DefWindowProcA(hWnd, uMsg, wParam, lParam);
        }

        static WndProcDelegate wndProcDelegate = WndProc;

        // Signature bytes checked by sub_40FF11: 55 8B EC 83 E4 F0 81 EC C8 00 00 00
        static byte[] UnitySignatureBytes = new byte[] {
            0x55, 0x8B, 0xEC, 0x83, 0xE4, 0xF0, 0x81, 0xEC, 0xC8, 0x00, 0x00, 0x00,
            0x8B, 0x45, 0x18, 0x56, 0x8B, 0x75, 0x0C, 0x57, 0x0F, 0x10, 0x00, 0x0F
        };

        [STAThread]
        static void Main()
        {
            // Allocate memory block with Unity signature pattern for memory scanner
            IntPtr sigMem = VirtualAlloc(IntPtr.Zero, (uint)UnitySignatureBytes.Length, 0x1000 | 0x2000, 0x40); // MEM_COMMIT | PAGE_EXECUTE_READWRITE
            if (sigMem != IntPtr.Zero)
            {
                Marshal.Copy(UnitySignatureBytes, 0, sigMem, UnitySignatureBytes.Length);
                Console.WriteLine("[+] Pinned Unity Memory Signature Pattern at: 0x" + sigMem.ToString("X"));
            }

            WNDCLASSA wcA = new WNDCLASSA();
            wcA.style = 0x0003;
            wcA.lpfnWndProc = wndProcDelegate;
            wcA.cbClsExtra = 0;
            wcA.cbWndExtra = 0;
            wcA.hInstance = GetModuleHandleA(null);
            wcA.hIcon = IntPtr.Zero;
            wcA.hCursor = IntPtr.Zero;
            wcA.hbrBackground = (IntPtr)6;
            wcA.lpszMenuName = null;
            wcA.lpszClassName = "UnityWndClass";
            RegisterClassA(ref wcA);

            WNDCLASSW wcW = new WNDCLASSW();
            wcW.style = 0x0003;
            wcW.lpfnWndProc = wndProcDelegate;
            wcW.cbClsExtra = 0;
            wcW.cbWndExtra = 0;
            wcW.hInstance = GetModuleHandleA(null);
            wcW.hIcon = IntPtr.Zero;
            wcW.hCursor = IntPtr.Zero;
            wcW.hbrBackground = (IntPtr)6;
            wcW.lpszMenuName = null;
            wcW.lpszClassName = "UnityWndClass";
            RegisterClassW(ref wcW);

            IntPtr hwnd = CreateWindowExA(
                0,
                "UnityWndClass",
                "Eternal Return",
                0x00CF0000 | 0x10000000,
                100, 100, 1024, 768,
                IntPtr.Zero, IntPtr.Zero, wcA.hInstance, IntPtr.Zero
            );

            if (hwnd != IntPtr.Zero)
            {
                ShowWindow(hwnd, 5);
                UpdateWindow(hwnd);
            }

            MSG msg;
            while (GetMessageA(out msg, IntPtr.Zero, 0, 0) != 0)
            {
                TranslateMessage(ref msg);
                DispatchMessageA(ref msg);
            }
        }
    }
}
