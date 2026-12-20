using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace W0ltDriverInstaller.Services;

/// <summary>WinVerifyTrust ile dosyanın Authenticode imzasını (dosya özeti dahil) doğrular.</summary>
public static class AuthenticodeVerifier
{
    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustFileInfo
    {
        public uint cbStruct;
        [MarshalAs(UnmanagedType.LPWStr)] public string pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustData
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid action, IntPtr data);

    /// <summary>İmza geçerliyse true döner; <paramref name="subject"/> imzalayanın sertifika konusudur.</summary>
    public static bool IsTrusted(string path, out string subject)
    {
        subject = string.Empty;
        try
        {
            using var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
            subject = cert.Subject;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false; // imzasız dosya
        }

        var fileInfo = new WinTrustFileInfo
        {
            cbStruct = (uint)Marshal.SizeOf<WinTrustFileInfo>(),
            pcwszFilePath = path
        };
        var fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
        var dataPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustData>());
        try
        {
            Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);
            var data = new WinTrustData
            {
                cbStruct = (uint)Marshal.SizeOf<WinTrustData>(),
                dwUIChoice = 2,            // WTD_UI_NONE
                fdwRevocationChecks = 0,   // WTD_REVOKE_NONE
                dwUnionChoice = 1,         // WTD_CHOICE_FILE
                pFile = fileInfoPtr,
                dwStateAction = 1,         // WTD_STATEACTION_VERIFY
                dwProvFlags = 0x10         // WTD_REVOCATION_CHECK_NONE (çevrimdışı da çalışsın)
            };
            Marshal.StructureToPtr(data, dataPtr, false);
            var invalidHandle = new IntPtr(-1); // arayüz gösterme
            var result = WinVerifyTrust(invalidHandle, GenericVerifyV2, dataPtr);

            // Durum verisini serbest bırak
            data.dwStateAction = 2;        // WTD_STATEACTION_CLOSE
            data = Marshal.PtrToStructure<WinTrustData>(dataPtr);
            data.dwStateAction = 2;
            Marshal.StructureToPtr(data, dataPtr, false);
            _ = WinVerifyTrust(invalidHandle, GenericVerifyV2, dataPtr);
            return result == 0;
        }
        finally
        {
            Marshal.DestroyStructure<WinTrustFileInfo>(fileInfoPtr);
            Marshal.FreeHGlobal(fileInfoPtr);
            Marshal.FreeHGlobal(dataPtr);
        }
    }
}
