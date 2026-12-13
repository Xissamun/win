namespace WinHello.Core.Models;

/// <summary>Device profile targeted by a deployment run.</summary>
public enum DeviceProfile
{
    /// <summary>Rules that apply to every device.</summary>
    Common = 0,

    /// <summary>Desktop workstation.</summary>
    Desktop = 1,

    /// <summary>Laptop / portable device.</summary>
    Laptop = 2,
}
