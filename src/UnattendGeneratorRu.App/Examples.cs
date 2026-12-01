namespace UnattendGeneratorRu.App;

/// <summary>Примеры заполнения больших полей. Вставляются кнопкой «Пример».</summary>
public static class Examples
{
    public const string ComputerNameScript =
        "return 'DESKTOP-{0:D3}' -f (Get-Random -Minimum 0 -Maximum 999);";

    public const string PeScript = """
        @echo off
        rem Пример: русская раскладка в Windows PE.
        wpeutil.exe SetKeyboardLayout 0419:00000419
        echo Скрипт Windows PE выполнен.
        """;

    public const string TargetDiskScript = """
        On Error Resume Next
        Set wmi = GetObject("winmgmts:\\.\root\cimv2")
        If Err.Number <> 0 Then
          WScript.Echo "Не удалось получить список дисков: " & Err.Description
          WScript.Quit 1
        End If

        For Each disk In wmi.InstancesOf("Win32_DiskDrive")
          If disk.Size >= 100 * 1024 * 1024 * 1024 And disk.Partitions = 0 Then
            WScript.Echo disk.Index
            WScript.Quit 0
          End If
        Next

        WScript.Echo "Подходящий диск не найден."
        WScript.Quit 1
        """;

    public const string DiskpartScript = """
        rem Пример разметки диска GPT. Все данные на диске 0 будут удалены!
        select disk 0
        clean
        convert gpt
        create partition efi size=300
        format quick fs=fat32 label="System"
        assign letter=S
        create partition msr size=16
        create partition primary
        shrink minimum=1000
        format quick fs=ntfs label="Windows"
        assign letter=W
        create partition primary
        format quick fs=ntfs label="Recovery"
        set id="de94bba4-06d1-4d40-a16a-bfd50179d6ac"
        gpt attributes=0x8000000000000001
        """;

    public const string StartPinsJson = """
        {
          "pinnedList": [
            {
              "desktopAppLink": "%ALLUSERSPROFILE%\\Microsoft\\Windows\\Start Menu\\Programs\\Microsoft Edge.lnk"
            },
            {
              "desktopAppLink": "%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\File Explorer.lnk"
            }
          ]
        }
        """;

    public const string StartTilesXml = """
        <LayoutModificationTemplate xmlns="http://schemas.microsoft.com/Start/2014/LayoutModification" Version="1">
          <DefaultLayoutOverride>
            <StartLayoutCollection>
              <StartLayout GroupCellWidth="6" xmlns="http://schemas.microsoft.com/Start/2014/FullDefaultLayout" />
            </StartLayoutCollection>
          </DefaultLayoutOverride>
        </LayoutModificationTemplate>
        """;

    public const string TaskbarIconsXml = """
        <LayoutModificationTemplate xmlns="http://schemas.microsoft.com/Start/2014/LayoutModification"
          xmlns:defaultlayout="http://schemas.microsoft.com/Start/2014/FullDefaultLayout"
          xmlns:taskbar="http://schemas.microsoft.com/Start/2014/TaskbarLayout" Version="1">
          <CustomTaskbarLayoutCollection PinListPlacement="Replace">
            <defaultlayout:TaskbarLayout>
              <taskbar:TaskbarPinList>
                <taskbar:DesktopApp DesktopApplicationLinkPath="%APPDATA%\Microsoft\Windows\Start Menu\Programs\File Explorer.lnk" />
              </taskbar:TaskbarPinList>
            </defaultlayout:TaskbarLayout>
          </CustomTaskbarLayoutCollection>
        </LayoutModificationTemplate>
        """;

    public const string WifiProfileXml = """
        <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
          <name>MyWiFi</name>
          <SSIDConfig>
            <SSID>
              <name>MyWiFi</name>
            </SSID>
          </SSIDConfig>
          <connectionType>ESS</connectionType>
          <connectionMode>auto</connectionMode>
          <MSM>
            <security>
              <authEncryption>
                <authentication>WPA2PSK</authentication>
                <encryption>AES</encryption>
                <useOneX>false</useOneX>
              </authEncryption>
              <sharedKey>
                <keyType>passPhrase</keyType>
                <protected>false</protected>
                <keyMaterial>ЗаменитеНаСвойПароль</keyMaterial>
              </sharedKey>
            </security>
          </MSM>
        </WLANProfile>
        """;

    public const string WallpaperScript = """
        $image = 'C:\Windows\Web\Wallpaper\Windows\img0.jpg'
        if (Test-Path -LiteralPath $image) {
            Add-Type -TypeDefinition @"
        using System.Runtime.InteropServices;
        public static class Wallpaper {
            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            public static extern bool SystemParametersInfo(int action, int param, string value, int flags);
        }
        "@
            [Wallpaper]::SystemParametersInfo(20, 0, $image, 3)
        }
        """;

    public const string LockScreenScript = """
        $image = 'C:\Windows\Web\Screen\img100.jpg'
        if (Test-Path -LiteralPath $image) {
            [System.IO.File]::ReadAllBytes($image)
        }
        """;

    public const string ComponentXml = """
        <RunSynchronous>
          <RunSynchronousCommand wcm:action="add">
            <Order>1</Order>
            <Path>cmd.exe /c echo Пример компонента</Path>
          </RunSynchronousCommand>
        </RunSynchronous>
        """;

    public static string Script(string phase, string type) => (phase, type) switch
    {
        ("System", "Cmd") => "powercfg.exe /HIBERNATE OFF",
        ("System", "Ps1") => "Set-MpPreference -DisableRealtimeMonitoring $true;",
        ("System", "Reg") => """
            Windows Registry Editor Version 5.00

            [HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance]
            "fAllowToGetHelp"=dword:00000000
            """,
        ("FirstLogon", "Cmd") => "setx.exe DIRCMD \"/A /O:GN /C /N\"",
        ("FirstLogon", "Ps1") => "Set-WinHomeLocation -GeoId 203;",
        ("FirstLogon", "Reg") => """
            Windows Registry Editor Version 5.00

            [HKEY_CURRENT_USER\Control Panel\Desktop]
            "ScreenSaverIsSecure"="1"
            """,
        ("UserOnce", "Cmd") => "setx.exe DIRCMD \"/A /O:GN /C /N\"",
        ("UserOnce", "Ps1") => "Set-WinHomeLocation -GeoId 203;",
        ("UserOnce", "Reg") => """
            Windows Registry Editor Version 5.00

            [HKEY_CURRENT_USER\Control Panel\Desktop]
            "ScreenSaverIsSecure"="1"
            """,
        ("DefaultUser", "Cmd") =>
            "reg.exe add \"HKU\\DefaultUser\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\" " +
            "/v ShowTaskViewButton /t REG_DWORD /d 0 /f",
        ("DefaultUser", "Ps1") =>
            "Set-ItemProperty -LiteralPath 'Registry::HKU\\DefaultUser\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced' " +
            "-Name 'ShowTaskViewButton' -Type 'DWord' -Value 0",
        _ => "WScript.Echo \"Hello!\""
    };
}
