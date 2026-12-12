using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The 3D math of <see cref="CubeMascot"/>: the eight corners of a unit cube are rotated (yaw, roll, pitch, then the fixed
/// 32 degree camera) and projected orthographically; the silhouette is their convex hull; each face gets its normal in
/// view space, its shading against a light from the upper left, depth-sorted draw order, and (for all faces) an affine
/// <see cref="Matrix3x2"/> frame that maps face coordinates (-0.5 to 0.5, y down) onto the screen. All buffers are
/// allocated once; <see cref="Update"/> allocates nothing.
/// </summary>
internal sealed class CubeMascotScene
{
    /// <summary>Face indices: the four sides clockwise seen from above starting at the face side, then top and bottom.</summary>
    public const int Front = 0;

    public const int Right = 1;

    public const int Back = 2;

    public const int Left = 3;

    public const int Top = 4;

    public const int Bottom = 5;

    public const int FaceCount = 6;

    // Corner i has x = ±0.5 by bit 0, y by bit 1, z by bit 2.
    private static readonly int[][] s_faceCorners =
    [
        [4, 5, 7, 6], // +z (front)
        [1, 3, 7, 5], // +x (right)
        [0, 2, 3, 1], // -z (back)
        [0, 4, 6, 2], // -x (left)
        [2, 6, 7, 3], // +y (top)
        [0, 1, 5, 4], // -y (bottom)
    ];

    private static readonly double[][] s_normals =
    [
        [0, 0, 1], [1, 0, 0], [0, 0, -1], [-1, 0, 0], [0, 1, 0], [0, -1, 0],
    ];

    // Each face's "right" and "down" directions in its plane: the sides seen from outside the cube (down is always -y),
    // then the top and bottom (any pair that spans the face works for them; nothing is painted there).
    private static readonly double[][] s_faceRight =
    [
        [1, 0, 0], [0, 0, -1], [-1, 0, 0], [0, 0, 1], [1, 0, 0], [1, 0, 0],
    ];

    private static readonly double[][] s_faceDown =
    [
        [0, -1, 0], [0, -1, 0], [0, -1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1],
    ];

    /// <summary>Each side's angle from the face side (degrees): the front is 0, the next side to arrive (left) is -90.</summary>
    private static readonly double[] s_sideAngle = [0, 90, 180, -90];

    // The light, in view space: from the upper left and toward the viewer.
    private static readonly double s_lx;
    private static readonly double s_ly;
    private static readonly double s_lz;

    private static readonly double s_cosCam = Math.Cos(CubeMascotPose.CameraPitch * Math.PI / 180.0);
    private static readonly double s_sinCam = Math.Sin(CubeMascotPose.CameraPitch * Math.PI / 180.0);

    /// <summary>The light term of the top, front and shaded side at rest: the three shading anchors.</summary>
    public static readonly double TopAnchor;

    public static readonly double FrontAnchor;

    public static readonly double SideAnchor;

    private readonly double[] _m = new double[9];
    private readonly double[] _cx = new double[8];
    private readonly double[] _cy = new double[8];
    private readonly int[] _order = new int[8];
    private readonly int[] _chain = new int[17];

    static CubeMascotScene()
    {
        var len = Math.Sqrt(0.42 * 0.42 + 0.78 * 0.78 + 0.46 * 0.46);
        s_lx = -0.42 / len;
        s_ly = 0.78 / len;
        s_lz = 0.46 / len;
        var rest = new CubeMascotScene();
        rest.Update(CubeMascotPose.HomeYaw, 0, 0, 0, 0, 1, default);
        TopAnchor = rest.Light[Top];
        FrontAnchor = rest.Light[Front];
        SideAnchor = rest.Light[Right];
    }

    /// <summary>The projected corners (px).</summary>
    public Point[] Corners { get; } = new Point[8];

    /// <summary>The corners of the silhouette (convex hull), counterclockwise on screen; <see cref="HullCount"/> are used.</summary>
    public Point[] Hull { get; } = new Point[8];

    /// <summary>How many points of <see cref="Hull"/> are used (4 or 6 for a cube).</summary>
    public int HullCount { get; private set; }

    /// <summary>The view-space z of each face's normal: positive faces the viewer (visible).</summary>
    public double[] Facing { get; } = new double[FaceCount];

    /// <summary>Each face's light term (its normal against the light).</summary>
    public double[] Light { get; } = new double[FaceCount];

    /// <summary>Visible face indices sorted back-to-front by view-space depth (<see cref="VisibleFaceCount"/> entries).</summary>
    public int[] VisibleFaceOrder { get; } = new int[FaceCount];

    /// <summary>Number of visible faces in <see cref="VisibleFaceOrder"/>.</summary>
    public int VisibleFaceCount { get; private set; }

    /// <summary>
    /// Each face's affine frame: face coordinates (-0.5 to 0.5, y down) to screen px. The projection is orthographic, so
    /// the unit square drawn through a frame is exactly the face's projected quad.
    /// </summary>
    public Matrix3x2[] FaceFrames { get; } = new Matrix3x2[FaceCount];

    /// <summary>Each side's affine frame (the first four of <see cref="FaceFrames"/>): the painted face is drawn through it.</summary>
    public ReadOnlySpan<Matrix3x2> SideFrames => FaceFrames.AsSpan(0, 4);

    /// <summary>Each side's angle from the front position (degrees, wrapped): 0 in front, negative while arriving.</summary>
    public double[] SideAngles { get; } = new double[4];

    /// <summary>The projected center of the cube (px).</summary>
    public Point Center { get; private set; }

    /// <summary>The corner indices of face <paramref name="face"/>.</summary>
    public static ReadOnlySpan<int> FaceCorners(int face) => s_faceCorners[face];

    /// <summary>
    /// Rotates and projects the cube: <paramref name="yaw"/>, <paramref name="roll"/> and <paramref name="pitch"/> in
    /// degrees, <paramref name="lift"/> and <paramref name="shift"/> in cube units, <paramref name="unit"/> px per cube
    /// unit and <paramref name="origin"/> the screen point of the cube's center at rest.
    /// </summary>
    public void Update(double yaw, double roll, double pitch, double lift, double shift, double unit, Point origin)
    {
        // Precompute rotation trig once per frame (instead of 3× per basis vector).
        double yr = yaw * (Math.PI / 180.0);
        double cy = Math.Cos(yr), sy = Math.Sin(yr);
        double rr = roll * (Math.PI / 180.0);
        double cr = Math.Cos(rr), sr = Math.Sin(rr);
        double pr = pitch * (Math.PI / 180.0);
        double cp = Math.Cos(pr), sp = Math.Sin(pr);

        // Columns of M = Camera · Pitch · Roll · Yaw, built by rotating the basis vectors.
        for (var j = 0; j < 3; j++)
        {
            var x = j == 0 ? 1.0 : 0.0;
            var y = j == 1 ? 1.0 : 0.0;
            var z = j == 2 ? 1.0 : 0.0;
            Rotate(cy, sy, cr, sr, cp, sp, ref x, ref y, ref z);
            _m[j] = x;
            _m[3 + j] = y;
            _m[6 + j] = z;
        }

        double centerX = origin.X + shift * unit;
        double centerY = origin.Y - lift * s_cosCam * unit;
        Center = new Point((float)centerX, (float)centerY);

        for (var i = 0; i < 8; i++)
        {
            var bx = (i & 1) != 0 ? 0.5 : -0.5;
            var by = (i & 2) != 0 ? 0.5 : -0.5;
            var bz = (i & 4) != 0 ? 0.5 : -0.5;
            Transform(bx, by, bz, out var sx, out var sy2, out _);
            _cx[i] = centerX + sx * unit;
            _cy[i] = centerY - sy2 * unit;
            Corners[i] = new Point((float)_cx[i], (float)_cy[i]);
        }

        int visCount = 0;
        for (var f = 0; f < FaceCount; f++)
        {
            var n = s_normals[f];
            Transform(n[0], n[1], n[2], out var nx, out var ny, out var nz);
            Facing[f] = nz;
            Light[f] = nx * s_lx + ny * s_ly + nz * s_lz;

            var r = s_faceRight[f];
            var d = s_faceDown[f];
            Transform(r[0], r[1], r[2], out var ux, out var uy, out _);
            Transform(d[0], d[1], d[2], out var vx, out var vy, out _);
            double fcx = nx * 0.5;
            double fcy = ny * 0.5;
            FaceFrames[f] = new Matrix3x2(
                (float)(ux * unit),
                (float)(-uy * unit),
                (float)(vx * unit),
                (float)(-vy * unit),
                (float)(centerX + fcx * unit),
                (float)(centerY - fcy * unit));

            if (nz > 0.001)
            {
                // Insertion sort visible faces ascending by Facing[f] (back-to-front painter's order).
                int insertAt = visCount;
                while (insertAt > 0 && Facing[VisibleFaceOrder[insertAt - 1]] > nz)
                {
                    VisibleFaceOrder[insertAt] = VisibleFaceOrder[insertAt - 1];
                    insertAt--;
                }
                VisibleFaceOrder[insertAt] = f;
                visCount++;
            }
        }
        VisibleFaceCount = visCount;

        for (var s = 0; s < 4; s++)
        {
            SideAngles[s] = CubeMascotPose.WrapSigned(yaw - CubeMascotPose.HomeYaw + s_sideAngle[s]);
        }

        BuildHull();
    }

    /// <summary>Projects a point on the ground (y = -0.5) by the camera alone (the floor does not lean with the cube).</summary>
    public static Point Ground(double x, double z, double unit, Point origin, double shift)
    {
        const double y = -0.5;
        var vy = y * s_cosCam - z * s_sinCam;
        return new Point((float)(origin.X + (x + shift) * unit), (float)(origin.Y - vy * unit));
    }

    private void Transform(double x, double y, double z, out double rx, out double ry, out double rz)
    {
        rx = _m[0] * x + _m[1] * y + _m[2] * z;
        ry = _m[3] * x + _m[4] * y + _m[5] * z;
        rz = _m[6] * x + _m[7] * y + _m[8] * z;
    }

    private static void Rotate(
        double cy, double sy,
        double cr, double sr,
        double cp, double sp,
        ref double x, ref double y, ref double z)
    {
        // Yaw about the vertical axis.
        var x1 = x * cy + z * sy;
        var z1 = -x * sy + z * cy;
        x = x1;
        z = z1;

        // Roll about the view axis (positive leans left).
        x1 = x * cr - y * sr;
        var y1 = x * sr + y * cr;
        x = x1;
        y = y1;

        // Pitch about the horizontal axis (positive tips the front down and shows the top).
        y1 = y * cp - z * sp;
        z1 = y * sp + z * cp;
        y = y1;
        z = z1;

        // Camera pitch about the horizontal axis.
        y1 = y * s_cosCam - z * s_sinCam;
        z1 = y * s_sinCam + z * s_cosCam;
        y = y1;
        z = z1;
    }

    // Andrew's monotone chain over the eight projected corners, into Hull (counterclockwise on screen).
    private void BuildHull()
    {
        for (var i = 0; i < 8; i++)
        {
            _order[i] = i;
        }
        for (var i = 1; i < 8; i++)
        {
            var k = _order[i];
            var j = i - 1;
            while (j >= 0 && Less(k, _order[j]))
            {
                _order[j + 1] = _order[j];
                j--;
            }
            _order[j + 1] = k;
        }
        var count = 0;
        for (var i = 0; i < 8; i++)
        {
            var p = _order[i];
            while (count >= 2 && Cross(_chain[count - 2], _chain[count - 1], p) <= 1e-9)
            {
                count--;
            }
            _chain[count++] = p;
        }
        var lower = count + 1;
        for (var i = 6; i >= 0; i--)
        {
            var p = _order[i];
            while (count >= lower && Cross(_chain[count - 2], _chain[count - 1], p) <= 1e-9)
            {
                count--;
            }
            _chain[count++] = p;
        }
        count--;
        count = Math.Min(count, Hull.Length);
        for (var i = 0; i < count; i++)
        {
            Hull[i] = Corners[_chain[i]];
        }
        HullCount = count;
    }

    private bool Less(int a, int b) => _cx[a] < _cx[b] - 1e-9 || (Math.Abs(_cx[a] - _cx[b]) <= 1e-9 && _cy[a] < _cy[b]);

    private double Cross(int o, int a, int b) =>
        (_cx[a] - _cx[o]) * (_cy[b] - _cy[o]) - (_cy[a] - _cy[o]) * (_cx[b] - _cx[o]);
}
