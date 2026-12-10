using System;
using System.Runtime.InteropServices;

namespace OdysseyLed.Hardware
{
    /// <summary>Resultado de uma operacao enviada ao driver Samsung.</summary>
    public enum SabiStatus
    {
        Success = 0,
        InvalidArgument = 1,
        InterfaceNotFound = 2,
        DeviceOpenFailed = 3,
        FirmwareRejected = 4
    }

    public struct KeyboardState
    {
        public int Level;
        public int MaxLevel;
    }

    /// <summary>
    /// Camada de comunicacao com o Samsung System Event Controller
    /// (ACPI\SAM0426). Nao depende da interface grafica.
    ///
    /// Protocolo SABI:
    ///   - IOCTL 0x82774004
    ///   - buffer de 21 bytes: SAFN (2), SASB (1), rflg (1), gunm (1), guds (16)
    ///   - SASB 0x7A controla o LED do logo da tampa
    ///   - SASB 0x78 controla a retroiluminacao do teclado
    /// </summary>
    public static class SamsungSabi
    {
        private const uint IoctlSabi = 0x82774004;
        private const ushort SafnCsfi = 0x5843;

        private const byte SasbLogo = 0x7A;
        private const byte SasbKeyboard = 0x78;

        private const byte GunmFeatureEnable = 0xBB;
        private const byte GudsFeatureEnable = 0xAA;
        private const byte GunmSet = 0x82;
        private const byte GunmGet = 0x81;

        // LED do logo da tampa.
        private const byte LogoItem = 0xA6;
        private const byte LogoSet = 0x14;
        private const byte LogoOn = 0x82;
        private const byte LogoOff = 0x81;

        private const byte RflgSuccess = 0xAA;
        private const int MaxKeyboardLevel = 3;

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
        private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator,
            IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr devInfo, IntPtr deviceInfo,
            ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA data);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr devInfo,
            ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, uint detailSize, ref uint requiredSize,
            IntPtr deviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr devInfo);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security,
            uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(IntPtr handle, uint code, byte[] input, uint inputSize,
            byte[] output, uint outputSize, out uint returned, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        /// <summary>Liga ou desliga o LED do logo na tampa.</summary>
        public static SabiStatus SetLid(bool on)
        {
            IntPtr handle;
            SabiStatus status = OpenDevice(out handle);
            if (status != SabiStatus.Success) return status;

            try
            {
                if (!EnableFeature(handle, SasbLogo)) return SabiStatus.FirmwareRejected;
                if (!SetLogo(handle, on)) return SabiStatus.FirmwareRejected;
                return SabiStatus.Success;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        /// <summary>Define o nivel da retroiluminacao do teclado (0 a 3).</summary>
        public static SabiStatus SetKeyboard(int level)
        {
            if (level < 0 || level > MaxKeyboardLevel) return SabiStatus.InvalidArgument;

            IntPtr handle;
            SabiStatus status = OpenDevice(out handle);
            if (status != SabiStatus.Success) return status;

            try
            {
                if (!EnableFeature(handle, SasbKeyboard)) return SabiStatus.FirmwareRejected;
                if (!SetKeyboardLevel(handle, level)) return SabiStatus.FirmwareRejected;
                return SabiStatus.Success;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        /// <summary>
        /// Le o nivel atual da retroiluminacao do teclado.
        /// O firmware responde com o nivel em guds[0] e a quantidade de
        /// niveis em guds[1] (4 niveis: 0 a 3 neste modelo).
        /// </summary>
        public static SabiStatus GetKeyboard(out KeyboardState state)
        {
            state = new KeyboardState { Level = 0, MaxLevel = MaxKeyboardLevel };

            IntPtr handle;
            SabiStatus status = OpenDevice(out handle);
            if (status != SabiStatus.Success) return status;

            try
            {
                if (!EnableFeature(handle, SasbKeyboard)) return SabiStatus.FirmwareRejected;

                byte[] payload = new byte[16];
                payload[0] = GunmGet;

                byte[] response;
                if (!Transaction(handle, SasbKeyboard, payload, out response))
                    return SabiStatus.FirmwareRejected;

                int max = response[6] > 1
                    ? Math.Min(MaxKeyboardLevel, response[6] - 1)
                    : MaxKeyboardLevel;

                int level = response[5];
                if (level < 0) level = 0;
                if (level > max) level = max;

                state.Level = level;
                state.MaxLevel = max;
                return SabiStatus.Success;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        private static SabiStatus OpenDevice(out IntPtr handle)
        {
            handle = new IntPtr(-1);

            string path = FindDevicePath();
            if (path == null) return SabiStatus.InterfaceNotFound;

            handle = CreateFileW(path, 0xC0000000, 0x00000003, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (handle == new IntPtr(-1)) return SabiStatus.DeviceOpenFailed;

            return SabiStatus.Success;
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

        private static bool EnableFeature(IntPtr handle, byte sasb)
        {
            byte[] payload = new byte[16];
            payload[0] = GunmFeatureEnable;
            payload[1] = GudsFeatureEnable;

            byte[] response;
            if (!Transaction(handle, sasb, payload, out response)) return false;
            return response[5] == 0xDD && response[6] == 0xCC;
        }

        private static bool SetLogo(IntPtr handle, bool on)
        {
            byte[] payload = new byte[16];
            payload[0] = GunmSet;
            payload[1] = LogoItem;
            payload[2] = LogoSet;
            payload[3] = on ? LogoOn : LogoOff;

            byte[] response;
            return Transaction(handle, SasbLogo, payload, out response);
        }

        /// <summary>
        /// GUNM_SET (0x82) + nivel em guds[0]. Mapeado e validado no
        /// NP800G5M: 0x80 = desligado, 0x81/0x82/0x83 = niveis 1/2/3.
        /// </summary>
        private static bool SetKeyboardLevel(IntPtr handle, int level)
        {
            byte[] payload = new byte[16];
            payload[0] = GunmSet;
            payload[1] = (byte)level;

            byte[] response;
            return Transaction(handle, SasbKeyboard, payload, out response);
        }

        private static bool Transaction(IntPtr handle, byte sasb, byte[] payload, out byte[] response)
        {
            byte[] input = new byte[21];
            input[0] = (byte)(SafnCsfi & 0xFF);
            input[1] = (byte)(SafnCsfi >> 8);
            input[2] = sasb;
            input[3] = 0;
            input[4] = 0;
            Array.Copy(payload, 0, input, 5, 16);

            response = new byte[21];
            uint returned;
            bool ok = DeviceIoControl(handle, IoctlSabi, input, 21, response, 21, out returned, IntPtr.Zero);
            if (!ok || returned != 21) return false;
            return response[4] == RflgSuccess;
        }
    }
}
