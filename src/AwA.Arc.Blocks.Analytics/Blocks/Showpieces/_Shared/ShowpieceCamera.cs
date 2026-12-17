using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Blocks;

internal interface IShowpieceCamera
{
    bool IsMoving { get; }
    ArcMotionLevel MotionLevel { get; set; }
    ShowpieceSize Viewport { get; }
    void SetViewport(ShowpieceSize size);
    bool Advance(double dt);
    event Action? Changed;
    int Version { get; }
}

internal enum ShowpieceBoundsMode
{
    Immediate,
    AfterGesture
}

internal enum ShowpieceZoomOverflow
{
    Clamp,
    RubberBand
}

internal enum ShowpieceFlightMode
{
    Spring,
    VanWijk
}
