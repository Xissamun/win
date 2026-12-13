namespace WinHello.Core.Tweaks;

/// <summary>Logical grouping used by the UI and by filters.</summary>
public enum TweakCategory
{
    Privacy = 0,
    Telemetry = 1,
    Interface = 2,
    Power = 3,
    System = 4,
    Gaming = 5,
}

/// <summary>Registry value data type used by a tweak.</summary>
public enum TweakValueKind
{
    Dword = 0,
    Qword = 1,
    String = 2,
    ExpandString = 3,
    MultiString = 4,
    Binary = 5,
}

/// <summary>Supported registry hives.</summary>
public enum RegistryRoot
{
    Hkcr = 0,
    Hkcu = 1,
    Hklm = 2,
    Hku = 3,
    Hkcc = 4,
}

/// <summary>Registry view (32/64-bit) requested for an operation.</summary>
public enum RegistryViewEx
{
    Default = 0,
    Registry32 = 1,
    Registry64 = 2,
}
