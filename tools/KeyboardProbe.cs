// ---------------------------------------------------------------------------
//  KeyboardProbe - ferramenta de diagnostico do protocolo SABI do teclado.
//
//  Nao faz parte do aplicativo. Serve para validar, em um modelo novo, qual
//  SASB/comando controla a retroiluminacao antes de ajustar SamsungSabi.cs.
//
//  Compilar (sem Visual Studio):
//    %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
//      /target:exe /out:KeyboardProbe.exe tools\KeyboardProbe.cs
//
//  Uso:
//    KeyboardProbe.exe          le o nivel atual
//    KeyboardProbe.exe 2        define o nivel 2 e le de volta
//    KeyboardProbe.exe cycle    percorre 0, 1, 2, 3 e volta para 0
// ---------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using System.Text;

internal static class KeyboardProbe
{
    private const uint IoctlSabi = 0x82774004;
    private const ushort SafnCsfi = 0x5843;
    private const byte SasbKeyboard = 0x78;
    private const byte GunmFeatureEnable = 0xBB;
    private const byte GudsFeatureEnable = 0xAA;
    private const byte GunmSet = 0x82;
    private const byte GunmGet = 0x81;

    private static readonly Guid Sam0426Interface =
        new Guid("53567919-4a93-414f-9772-7171da240ecf");

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, uint f);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr d, IntPtr i, ref Guid g,
        uint n, ref SP_DEVICE_INTERFACE_DATA data);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr d,
        ref SP_DEVICE_INTERFACE_DATA data, IntPtr det, uint sz, ref uint need, IntPtr info);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr d);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateFileW(string n, uint a, uint s, IntPtr sec,
        uint c, uint f, IntPtr t);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(IntPtr h, uint code, byte[] ib, uint isz,
        byte[] ob, uint osz, out uint ret, IntPtr ov);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr h);

    private static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "get";

        string path = FindDevicePath();
        Console.WriteLine("interface: " + (path ?? "(nao encontrada)"));
        if (path == null) return 2;

        IntPtr handle = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (handle == new IntPtr(-1))
        {
            Console.WriteLine("falha ao abrir o dispositivo (erro " + Marshal.GetLastWin32Error() + ")");
            return 3;
        }

        try
        {
            byte[] response;
            bool ok = Transaction(handle, GunmFeatureEnable, GudsFeatureEnable, out response);
            Console.WriteLine("handshake 0x78: ok=" + ok + "  " + Hex(response));
            if (!ok) return 4;

            if (mode == "get")
            {
                ReadLevel(handle);
                return 0;
            }

            if (mode == "cycle")
            {
                for (int level = 0; level <= 3; level++)
                {
                    SetLevel(handle, level);
                    ReadLevel(handle);
                }
                return 0;
            }

            int parsed;
            if (int.TryParse(mode, out parsed) && parsed >= 0 && parsed <= 3)
            {
                SetLevel(handle, parsed);
                ReadLevel(handle);
                return 0;
            }

            Console.WriteLine("uso: KeyboardProbe.exe [get|0|1|2|3|cycle]");
            return 1;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static void SetLevel(IntPtr handle, int level)
    {
        byte[] response;
        bool ok = Transaction(handle, GunmSet, (byte)level, out response);
        Console.WriteLine("set nivel " + level + ": ok=" + ok + "  " + Hex(response));
    }

    private static void ReadLevel(IntPtr handle)
    {
        byte[] response;
        bool ok = Transaction(handle, GunmGet, 0, out response);
        int max = response[6] > 1 ? response[6] - 1 : 3;
        Console.WriteLine("get: ok=" + ok + "  " + Hex(response) +
            "  nivel=" + response[5] + "  max=" + max);
    }

    private static bool Transaction(IntPtr handle, byte gunm, byte guds0, out byte[] response)
    {
        byte[] input = new byte[21];
        input[0] = (byte)(SafnCsfi & 0xFF);
        input[1] = (byte)(SafnCsfi >> 8);
        input[2] = SasbKeyboard;
        input[3] = 0;
        input[4] = 0;
        input[5] = gunm;
        input[6] = guds0;

        response = new byte[21];
        uint returned;
        bool ok = DeviceIoControl(handle, IoctlSabi, input, 21, response, 21, out returned, IntPtr.Zero);
        return ok && returned == 21 && response[4] == 0xAA;
    }

    private static string FindDevicePath()
    {
        Guid guid = Sam0426Interface;
        IntPtr devices = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (devices == new IntPtr(-1)) return null;

        try
        {
            SP_DEVICE_INTERFACE_DATA data = new SP_DEVICE_INTERFACE_DATA();
            data.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));

            for (uint i = 0; SetupDiEnumDeviceInterfaces(devices, IntPtr.Zero, ref guid, i, ref data); i++)
            {
                uint required = 0;
                SetupDiGetDeviceInterfaceDetail(devices, ref data, IntPtr.Zero, 0, ref required, IntPtr.Zero);
                if (required == 0) continue;

                IntPtr buffer = Marshal.AllocHGlobal((int)required);
                try
                {
                    Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(devices, ref data, buffer, required, ref required, IntPtr.Zero))
                        return Marshal.PtrToStringUni(new IntPtr(buffer.ToInt64() + 4));
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(devices);
        }

        return null;
    }

    private static string Hex(byte[] bytes)
    {
        StringBuilder text = new StringBuilder();
        for (int i = 0; i < bytes.Length; i++)
        {
            if (i > 0) text.Append(' ');
            text.Append(bytes[i].ToString("X2"));
        }
        return text.ToString();
    }
}
