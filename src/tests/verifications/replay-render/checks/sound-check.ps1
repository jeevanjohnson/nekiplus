param(
    [Parameter(Mandatory)][string]$Name,
    [int]$Seconds = 5
)

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class DeviceList { }

[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceList {
    int EnumAudioEndpoints();
    int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
}

[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {
    int Activate(ref Guid id, int context, IntPtr settings, [MarshalAs(UnmanagedType.IUnknown)] out object made);
}

[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessions {
    int GetAudioSessionControl();
    int GetSimpleAudioVolume();
    int GetSessionEnumerator(out ISessionList list);
}

[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessionList {
    int GetCount(out int count);
    int GetSession(int place, [MarshalAs(UnmanagedType.IUnknown)] out object session);
}

[Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISession {
    int GetState();
    int GetDisplayName();
    int SetDisplayName();
    int GetIconPath();
    int SetIconPath();
    int GetGroupingParam();
    int SetGroupingParam();
    int RegisterNotification();
    int UnregisterNotification();
    int GetSessionIdentifier();
    int GetSessionInstanceIdentifier();
    int GetProcessId(out int id);
}

[Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMeter {
    int GetPeakValue(out float peak);
}

public static class Sound {
    public static float Peak(int processId) {
        IDevice device;
        ((IDeviceList)new DeviceList()).GetDefaultAudioEndpoint(0, 1, out device);
        Guid id = typeof(ISessions).GUID;
        object made;
        device.Activate(ref id, 23, IntPtr.Zero, out made);
        ISessionList list;
        ((ISessions)made).GetSessionEnumerator(out list);
        int count;
        list.GetCount(out count);
        float loudest = 0;
        for (int place = 0; place < count; place++) {
            object session;
            list.GetSession(place, out session);
            int owner;
            ((ISession)session).GetProcessId(out owner);
            if (owner == processId) {
                float peak;
                ((IMeter)session).GetPeakValue(out peak);
                loudest = Math.Max(loudest, peak);
            }
        }
        return loudest;
    }
}
'@

foreach ($process in Get-Process $Name -ErrorAction Stop) {
    $peaks = @()
    $end = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $end) {
        $peaks += [Sound]::Peak($process.Id)
        Start-Sleep -Milliseconds 20
    }
    $loud = @($peaks | Where-Object { $_ -gt 0.0001 }).Count
    $most = ($peaks | Measure-Object -Maximum).Maximum
    '{0} {1}: loud in {2} of {3} looks, loudest {4:0.0000}' -f $Name, $process.Id, $loud, $peaks.Count, $most
}
