using System;

namespace AwA.Arc.Blocks;

internal static class ShowpieceWheel
{
    public const double WheelSensitivity = 0.0022;
    public const double PinchSensitivity = 0.012;
    public const double OrbitPinchSensitivity = 0.01;

    /// <summary>Zoom factor from a pixel deltaY (positive = scroll down = zoom out).</summary>
    public static double ZoomFactorFromWebDelta(double webDeltaY, double sensitivity)
        => Math.Exp(-webDeltaY * sensitivity);
}
