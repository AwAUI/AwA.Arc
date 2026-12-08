using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// The fluid engine of <see cref="InkFluid"/>: Stam's stable fluids on a velocity grid (semi-Lagrangian advection,
/// vorticity confinement, 20-step Jacobi pressure projection) carrying two shares of ink on a 2x finer grid — a neutral
/// share and an accent share that smoothly shifts into neutral ink as it spreads. Runs on the CPU with SIMD
/// <see cref="Vector128{T}"/> acceleration and row-span culling; <see cref="Compose"/> turns the ink field into
/// premultiplied BGRA8888 pixels with slope lighting and anti-banding dither.
/// </summary>
/// <remarks>
/// Grid coordinates are cell centres with y down; velocities are in velocity cells per second. Positions handed in from
/// outside are fractions of the field (0 to 1 on both axes).
/// </remarks>
internal sealed class InkFluidSolver
{
    /// <summary>The pressure solve runs 20 Jacobi iterations per step.</summary>
    public const int PressureIterations = 20;

    // How fast velocity and ink fade, per second (divided by 1 + rate * dt each step).
    private const float VelocityDissipation = 0.3f;
    private const float InkDissipation = 1.0f;

    // How fast accent ink turns neutral, per second.
    private const float TintFade = 0.25f;

    // Vorticity confinement: puts back the small swirls the coarse grid smears out.
    private const float CurlStrength = 16f;

    // The pressure of the last step is kept at this share as the next solve's starting guess.
    private const float PressureCarry = 0.8f;

    // Below this density a cell paints nothing.
    private const float EmptyDensity = 0.0004f;

    // Accent ink covers this much more than neutral ink at the same density.
    private const float AccentBoost = 1.7f;

    // Ink below this is invisible (the picture ignores density under 0.0004) and is dropped. Without it, exponential
    // fading never reaches zero: every cell stays live, and values sink into subnormals.
    private const float InkFloor = 1e-4f;

    // The same for velocity (cells per second) and pressure.
    private const float VelocityFloor = 1e-4f;
    private const float PressureFloor = 1e-6f;

    // Cost grows with cell count, so a wide banner would cost several times a card at the same quality. Past this
    // aspect the grids shrink to keep the cell count of this aspect; the cells stay square.
    private const double MaxCostAspect = 2.5;

    private static readonly float[] s_absorb = BuildAbsorb();

    private float[] _u = [];
    private float[] _v = [];
    private float[] _uNext = [];
    private float[] _vNext = [];
    private float[] _pressure = [];
    private float[] _pressureNext = [];
    private float[] _divergence = [];
    private float[] _curl = [];
    private float[] _neutral = [];
    private float[] _accent = [];
    private float[] _neutralNext = [];
    private float[] _accentNext = [];
    private float[] _density = [];
    private float[] _dither = [];

    // Per ink row, the first and last cell that may hold ink (first > last when none does); every cell outside is zero.
    private int[] _inkFirst = [];
    private int[] _inkLast = [];
    private int[] _nextFirst = [];
    private int[] _nextLast = [];

    // Advection's lookups: where each ink column falls on the velocity grid, and one velocity row at an ink row's height.
    private int[] _columnCell = [];
    private float[] _columnWeight = [];
    private float[] _rowU = [];
    private float[] _rowV = [];

    /// <summary>Velocity grid columns.</summary>
    public int Columns { get; private set; }

    /// <summary>Velocity grid rows.</summary>
    public int Rows { get; private set; }

    /// <summary>Ink grid columns (width of the composed pixel buffer).</summary>
    public int InkColumns { get; private set; }

    /// <summary>Ink grid rows (height of the composed pixel buffer).</summary>
    public int InkRows { get; private set; }

    /// <summary>
    /// Sizes the grids for a field of <paramref name="aspect"/> (width over height): the velocity grid has
    /// <paramref name="cells"/> on its short side, the ink grid <paramref name="inkCells"/>, both fewer on a field
    /// wider than <see cref="MaxCostAspect"/>. Clears the fluid.
    /// </summary>
    public void Resize(double aspect, int cells, int inkCells)
    {
        aspect = double.IsFinite(aspect) && aspect > 0.0 ? Math.Clamp(aspect, 0.1, 10.0) : 1.0;
        double stretch = aspect >= 1.0 ? aspect : 1.0 / aspect;
        double shrink = stretch > MaxCostAspect ? Math.Sqrt(MaxCostAspect / stretch) : 1.0;
        (Columns, Rows) = Fit(aspect, Math.Max(8, (int)Math.Round(cells * shrink)));
        (InkColumns, InkRows) = Fit(aspect, Math.Max(8, (int)Math.Round(inkCells * shrink)));

        int count = Columns * Rows;
        _u = new float[count];
        _v = new float[count];
        _uNext = new float[count];
        _vNext = new float[count];
        _pressure = new float[count];
        _pressureNext = new float[count];
        _divergence = new float[count];
        _curl = new float[count];

        int inkCount = InkColumns * InkRows;
        _neutral = new float[inkCount];
        _accent = new float[inkCount];
        _neutralNext = new float[inkCount];
        _accentNext = new float[inkCount];
        _density = new float[inkCount];
        _dither = new float[inkCount];
        for (int j = 0; j < InkRows; j++)
        {
            for (int i = 0; i < InkColumns; i++)
            {
                // A touch of noise in the coverage keeps faint gradients from banding.
                _dither[j * InkColumns + i] = (Hash(i, j) - 0.5f) / 255f;
            }
        }

        _inkFirst = new int[InkRows];
        _inkLast = new int[InkRows];
        _nextFirst = new int[InkRows];
        _nextLast = new int[InkRows];
        ResetInkSpans();

        _columnCell = new int[InkColumns];
        _columnWeight = new float[InkColumns];
        float toVelocity = (float)Columns / InkColumns;
        for (int i = 0; i < InkColumns; i++)
        {
            float x = Math.Clamp((i + 0.5f) * toVelocity - 0.5f, 0f, Columns - 1.001f);
            _columnCell[i] = (int)x;
            _columnWeight[i] = x - (int)x;
        }
        _rowU = new float[Columns];
        _rowV = new float[Columns];
    }

    /// <summary>The total ink on the field (both shares), for knowing when it has faded.</summary>
    public double TotalInk()
    {
        double sum = 0.0;
        for (int i = 0; i < _neutral.Length; i++)
        {
            sum += _neutral[i] + _accent[i];
        }
        return sum;
    }

    /// <summary>The accent share of the ink, summed over the field.</summary>
    public double TotalAccent()
    {
        double sum = 0.0;
        for (int i = 0; i < _accent.Length; i++)
        {
            sum += _accent[i];
        }
        return sum;
    }

    /// <summary>The fastest speed on the velocity grid, in cells per second.</summary>
    public double MaxSpeed()
    {
        double max = 0.0;
        for (int i = 0; i < _u.Length; i++)
        {
            max = Math.Max(max, Math.Abs(_u[i]) + Math.Abs(_v[i]));
        }
        return max;
    }

    /// <summary>Clears velocity, pressure and ink.</summary>
    public void Clear()
    {
        Array.Clear(_u);
        Array.Clear(_v);
        Array.Clear(_pressure);
        Array.Clear(_neutral);
        Array.Clear(_accent);
        ResetInkSpans();
    }

    /// <summary>
    /// Adds a soft blob of force and ink at (<paramref name="x"/>, <paramref name="y"/>) (fractions of the field):
    /// the velocity (<paramref name="forceX"/>, <paramref name="forceY"/>) in cells per second, and the two shares of
    /// ink, all falling off as a Gaussian of <paramref name="radius"/> (a fraction of the short side).
    /// </summary>
    public void Splat(double x, double y, double forceX, double forceY, double neutral, double accent, double radius)
    {
        if (Columns == 0)
        {
            return;
        }
        int shortCells = Math.Min(Columns, Rows);
        AddGaussian(_u, _v, Columns, Rows, x, y, radius * shortCells, (float)forceX, (float)forceY);
        int inkShort = Math.Min(InkColumns, InkRows);
        var (left, right, top, bottom) = AddGaussian(_neutral, _accent, InkColumns, InkRows, x, y, radius * inkShort, (float)neutral, (float)accent);
        for (int j = top; j <= bottom; j++)
        {
            _inkFirst[j] = Math.Min(_inkFirst[j], left);
            _inkLast[j] = Math.Max(_inkLast[j], right);
        }
    }

    /// <summary>Advances the fluid by <paramref name="dt"/> seconds.</summary>
    public void Step(double dt)
    {
        if (Columns == 0)
        {
            return;
        }
        float step = (float)Math.Clamp(dt, 0.0, 1.0 / 30.0);
        ConfineVorticity(step);
        Project();
        AdvectVelocity(step);
        AdvectInk(step);
    }

    private static (int Columns, int Rows) Fit(double aspect, int cells) =>
        aspect >= 1.0
            ? ((int)Math.Round(cells * aspect, MidpointRounding.AwayFromZero), cells)
            : (cells, (int)Math.Round(cells / aspect, MidpointRounding.AwayFromZero));

    private void ResetInkSpans()
    {
        Array.Fill(_inkFirst, InkColumns);
        Array.Fill(_inkLast, -1);
    }

    /// <summary>Adds the Gaussian blob; returns the cell rectangle it may have touched.</summary>
    private static (int Left, int Right, int Top, int Bottom) AddGaussian(
        float[] first,
        float[] second,
        int columns,
        int rows,
        double x,
        double y,
        double sigma,
        float a,
        float b)
    {
        sigma = Math.Max(0.5, sigma);
        double cx = x * columns - 0.5;
        double cy = y * rows - 0.5;
        int reach = (int)Math.Ceiling(sigma * 3.0);
        int left = Math.Max(0, (int)Math.Floor(cx) - reach);
        int right = Math.Min(columns - 1, (int)Math.Ceiling(cx) + reach);
        int top = Math.Max(0, (int)Math.Floor(cy) - reach);
        int bottom = Math.Min(rows - 1, (int)Math.Ceiling(cy) + reach);
        double inverse = 1.0 / (2.0 * sigma * sigma);
        for (int j = top; j <= bottom; j++)
        {
            double dy = j - cy;
            int row = j * columns;
            for (int i = left; i <= right; i++)
            {
                double dx = i - cx;
                float weight = (float)Math.Exp(-(dx * dx + dy * dy) * inverse);
                if (weight < 0.001f)
                {
                    continue;
                }
                first[row + i] += a * weight;
                second[row + i] += b * weight;
            }
        }
        return (left, right, top, bottom);
    }

    private void ConfineVorticity(float dt)
    {
        int w = Columns, h = Rows;
        float[] u = _u;
        float[] v = _v;
        float[] curl = _curl;
        for (int j = 0; j < h; j++)
        {
            int up = Math.Max(0, j - 1) * w;
            int down = Math.Min(h - 1, j + 1) * w;
            int row = j * w;
            for (int i = 0; i < w; i++)
            {
                int l = Math.Max(0, i - 1);
                int r = Math.Min(w - 1, i + 1);
                curl[row + i] = 0.5f * (v[row + r] - v[row + l] - (u[down + i] - u[up + i]));
            }
        }
        for (int j = 1; j < h - 1; j++)
        {
            int row = j * w;
            for (int i = 1; i < w - 1; i++)
            {
                float gx = 0.5f * (MathF.Abs(curl[row + i + 1]) - MathF.Abs(curl[row + i - 1]));
                float gy = 0.5f * (MathF.Abs(curl[row + w + i]) - MathF.Abs(curl[row - w + i]));
                float length = MathF.Sqrt(gx * gx + gy * gy) + 1e-5f;
                float c = curl[row + i] * CurlStrength * dt / length;
                u[row + i] += gy * c;
                v[row + i] -= gx * c;
            }
        }
    }

    private void Project()
    {
        int w = Columns, h = Rows;
        ComputeDivergence();

        float[] pressure = _pressure;
        float[] next = _pressureNext;
        for (int k = 0; k < pressure.Length; k++)
        {
            float carried = pressure[k] * PressureCarry;
            pressure[k] = MathF.Abs(carried) < PressureFloor ? 0f : carried;
        }
        for (int iteration = 0; iteration < PressureIterations; iteration++)
        {
            for (int j = 0; j < h; j++)
            {
                JacobiRow(pressure, next, j * w, w, j > 0 ? -w : 0, j < h - 1 ? w : 0);
            }
            (pressure, next) = (next, pressure);
        }
        _pressure = pressure;
        _pressureNext = next;

        for (int j = 0; j < h; j++)
        {
            SubtractGradientRow(pressure, j * w, w, j > 0 ? -w : 0, j < h - 1 ? w : 0);
        }
    }

    private void ComputeDivergence()
    {
        int w = Columns, h = Rows;
        Vector128<float> half = Vector128.Create(0.5f);
        ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
        ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
        ref float divergence = ref MemoryMarshal.GetArrayDataReference(_divergence);
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            bool inner = j > 0 && j < h - 1;
            int i = 0;
            if (inner && w > 1)
            {
                Unsafe.Add(ref divergence, row) = DivergenceAt(ref u, ref v, row, 0, j, w, h);
                i = 1;
                if (Vector128.IsHardwareAccelerated)
                {
                    for (; i + 4 <= w - 1; i += 4)
                    {
                        int center = row + i;
                        Vector128<float> du = Load(ref u, center + 1) - Load(ref u, center - 1);
                        Vector128<float> dv = Load(ref v, center + w) - Load(ref v, center - w);
                        Store(half * (du + dv), ref divergence, center);
                    }
                }
            }
            for (; i < w; i++)
            {
                Unsafe.Add(ref divergence, row + i) = DivergenceAt(ref u, ref v, row, i, j, w, h);
            }
        }
    }

    private static float DivergenceAt(ref float u, ref float v, int row, int i, int j, int w, int h)
    {
        int center = row + i;
        float here = Unsafe.Add(ref u, center);
        float hereV = Unsafe.Add(ref v, center);
        // Walls: the velocity just outside mirrors the velocity at the edge, so nothing flows through.
        float left = i > 0 ? Unsafe.Add(ref u, center - 1) : -here;
        float right = i < w - 1 ? Unsafe.Add(ref u, center + 1) : -here;
        float top = j > 0 ? Unsafe.Add(ref v, center - w) : -hereV;
        float bottom = j < h - 1 ? Unsafe.Add(ref v, center + w) : -hereV;
        return 0.5f * (right - left + bottom - top);
    }

    /// <summary>One Jacobi sweep of a row; the walls repeat the pressure at the edge (up and down are 0 on the outer rows).</summary>
    private void JacobiRow(float[] pressureArray, float[] nextArray, int row, int w, int up, int down)
    {
        ref float pressure = ref MemoryMarshal.GetArrayDataReference(pressureArray);
        ref float next = ref MemoryMarshal.GetArrayDataReference(nextArray);
        ref float divergence = ref MemoryMarshal.GetArrayDataReference(_divergence);
        Unsafe.Add(ref next, row) = JacobiAt(ref pressure, ref divergence, row, 0, w, up, down);
        int i = 1;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> quarter = Vector128.Create(0.25f);
            for (; i + 4 <= w - 1; i += 4)
            {
                int center = row + i;
                Vector128<float> sum =
                    Load(ref pressure, center - 1) + Load(ref pressure, center + 1) +
                    Load(ref pressure, center + up) + Load(ref pressure, center + down) -
                    Load(ref divergence, center);
                Store(quarter * sum, ref next, center);
            }
        }
        for (; i < w; i++)
        {
            Unsafe.Add(ref next, row + i) = JacobiAt(ref pressure, ref divergence, row, i, w, up, down);
        }
    }

    private static float JacobiAt(ref float pressure, ref float divergence, int row, int i, int w, int up, int down)
    {
        int center = row + i;
        float here = Unsafe.Add(ref pressure, center);
        float left = i > 0 ? Unsafe.Add(ref pressure, center - 1) : here;
        float right = i < w - 1 ? Unsafe.Add(ref pressure, center + 1) : here;
        return 0.25f * (left + right + Unsafe.Add(ref pressure, center + up) + Unsafe.Add(ref pressure, center + down) - Unsafe.Add(ref divergence, center));
    }

    private void SubtractGradientRow(float[] pressureArray, int row, int w, int up, int down)
    {
        ref float pressure = ref MemoryMarshal.GetArrayDataReference(pressureArray);
        ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
        ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
        SubtractGradientAt(ref pressure, ref u, ref v, row, 0, w, up, down);
        int i = 1;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> half = Vector128.Create(0.5f);
            for (; i + 4 <= w - 1; i += 4)
            {
                int center = row + i;
                Store(Load(ref u, center) - half * (Load(ref pressure, center + 1) - Load(ref pressure, center - 1)), ref u, center);
                Store(Load(ref v, center) - half * (Load(ref pressure, center + down) - Load(ref pressure, center + up)), ref v, center);
            }
        }
        for (; i < w; i++)
        {
            SubtractGradientAt(ref pressure, ref u, ref v, row, i, w, up, down);
        }
    }

    private static void SubtractGradientAt(ref float pressure, ref float u, ref float v, int row, int i, int w, int up, int down)
    {
        int center = row + i;
        float here = Unsafe.Add(ref pressure, center);
        float left = i > 0 ? Unsafe.Add(ref pressure, center - 1) : here;
        float right = i < w - 1 ? Unsafe.Add(ref pressure, center + 1) : here;
        Unsafe.Add(ref u, center) -= 0.5f * (right - left);
        Unsafe.Add(ref v, center) -= 0.5f * (Unsafe.Add(ref pressure, center + down) - Unsafe.Add(ref pressure, center + up));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Load(ref float start, int index) => Vector128.LoadUnsafe(ref Unsafe.Add(ref start, index));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Store(Vector128<float> value, ref float start, int index) => value.StoreUnsafe(ref Unsafe.Add(ref start, index));

    private void AdvectVelocity(float dt)
    {
        int w = Columns, h = Rows;
        float keep = 1f / (1f + VelocityDissipation * dt);
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            for (int i = 0; i < w; i++)
            {
                int center = row + i;
                Sample2(_u, _v, w, h, i - dt * _u[center], j - dt * _v[center], out float u, out float v);
                u *= keep;
                v *= keep;
                _uNext[center] = MathF.Abs(u) < VelocityFloor ? 0f : u;
                _vNext[center] = MathF.Abs(v) < VelocityFloor ? 0f : v;
            }
        }
        (_u, _uNext) = (_uNext, _u);
        (_v, _vNext) = (_vNext, _v);
    }

    private void AdvectInk(float dt)
    {
        int w = InkColumns, h = InkRows;
        float toVelocityX = (float)Columns / w;
        float toVelocityY = (float)Rows / h;
        float keep = 1f / (1f + InkDissipation * dt);
        float fade = MathF.Min(1f, TintFade * dt);
        // The velocity is in velocity cells per second; one velocity cell spans 1 / toVelocity ink cells.
        float scaleX = dt / toVelocityX;
        float scaleY = dt / toVelocityY;
        int reach = InkReach(scaleX, scaleY);
        float maxX = w - 1.001f;
        float maxY = h - 1.001f;
        ref float neutral = ref MemoryMarshal.GetArrayDataReference(_neutral);
        ref float accent = ref MemoryMarshal.GetArrayDataReference(_accent);
        ref float rowU = ref MemoryMarshal.GetArrayDataReference(_rowU);
        ref float rowV = ref MemoryMarshal.GetArrayDataReference(_rowV);
        ref int columnCell = ref MemoryMarshal.GetArrayDataReference(_columnCell);
        ref float columnWeight = ref MemoryMarshal.GetArrayDataReference(_columnWeight);
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            Span<float> neutralRow = _neutralNext.AsSpan(row, w);
            Span<float> accentRow = _accentNext.AsSpan(row, w);

            // A cell can only receive ink from within the reach of where it is, so only those cells are computed.
            int from = w;
            int to = -1;
            int sourceEnd = Math.Min(h - 1, j + reach);
            for (int source = Math.Max(0, j - reach); source <= sourceEnd; source++)
            {
                from = Math.Min(from, _inkFirst[source]);
                to = Math.Max(to, _inkLast[source]);
            }
            if (from > to)
            {
                neutralRow.Clear();
                accentRow.Clear();
                _nextFirst[j] = w;
                _nextLast[j] = -1;
                continue;
            }
            from = Math.Max(0, from - reach);
            to = Math.Min(w - 1, to + reach);
            neutralRow[..from].Clear();
            accentRow[..from].Clear();
            neutralRow[(to + 1)..].Clear();
            accentRow[(to + 1)..].Clear();

            LoadVelocityRow((j + 0.5f) * toVelocityY - 0.5f);
            ref float neutralNext = ref MemoryMarshal.GetReference(neutralRow);
            ref float accentNext = ref MemoryMarshal.GetReference(accentRow);
            int first = w;
            int last = -1;
            for (int i = from; i <= to; i++)
            {
                int cell = Unsafe.Add(ref columnCell, i);
                float blend = Unsafe.Add(ref columnWeight, i);
                float u = Unsafe.Add(ref rowU, cell) + (Unsafe.Add(ref rowU, cell + 1) - Unsafe.Add(ref rowU, cell)) * blend;
                float v = Unsafe.Add(ref rowV, cell) + (Unsafe.Add(ref rowV, cell + 1) - Unsafe.Add(ref rowV, cell)) * blend;

                float x = i - scaleX * u;
                float y = j - scaleY * v;
                x = x < 0f ? 0f : x > maxX ? maxX : x;
                y = y < 0f ? 0f : y > maxY ? maxY : y;
                int x0 = (int)x;
                int y0 = (int)y;
                float fx = x - x0;
                float fy = y - y0;
                int i00 = y0 * w + x0;
                int i01 = i00 + w;
                float top = 1f - fy;
                float w00 = (1f - fx) * top;
                float w10 = fx * top;
                float w01 = (1f - fx) * fy;
                float w11 = fx * fy;
                float n = (Unsafe.Add(ref neutral, i00) * w00 + Unsafe.Add(ref neutral, i00 + 1) * w10 +
                           Unsafe.Add(ref neutral, i01) * w01 + Unsafe.Add(ref neutral, i01 + 1) * w11) * keep;
                float a = (Unsafe.Add(ref accent, i00) * w00 + Unsafe.Add(ref accent, i00 + 1) * w10 +
                           Unsafe.Add(ref accent, i01) * w01 + Unsafe.Add(ref accent, i01 + 1) * w11) * keep;
                float moved = a * fade;
                n += moved;
                a -= moved;
                if (n < InkFloor)
                {
                    n = 0f;
                }
                if (a < InkFloor)
                {
                    a = 0f;
                }
                Unsafe.Add(ref neutralNext, i) = n;
                Unsafe.Add(ref accentNext, i) = a;
                if (n + a > 0f)
                {
                    first = Math.Min(first, i);
                    last = i;
                }
            }
            _nextFirst[j] = first;
            _nextLast[j] = last;
        }
        (_neutral, _neutralNext) = (_neutralNext, _neutral);
        (_accent, _accentNext) = (_accentNext, _accent);
        (_inkFirst, _nextFirst) = (_nextFirst, _inkFirst);
        (_inkLast, _nextLast) = (_nextLast, _inkLast);
    }

    /// <summary>The most ink cells any ink can travel this step, plus the sampling footprint.</summary>
    private int InkReach(float scaleX, float scaleY)
    {
        float maxU = 0f, maxV = 0f;
        for (int k = 0; k < _u.Length; k++)
        {
            maxU = MathF.Max(maxU, MathF.Abs(_u[k]));
            maxV = MathF.Max(maxV, MathF.Abs(_v[k]));
        }
        return (int)MathF.Ceiling(MathF.Max(maxU * scaleX, maxV * scaleY)) + 2;
    }

    /// <summary>Interpolates the velocity field to one row at <paramref name="y"/> (velocity cells).</summary>
    private void LoadVelocityRow(float y)
    {
        int w = Columns, h = Rows;
        y = Math.Clamp(y, 0f, h - 1.001f);
        int row = (int)y * w;
        float blend = y - (int)y;
        LerpRow(_u, _rowU, row, w, blend);
        LerpRow(_v, _rowV, row, w, blend);
    }

    private static void LerpRow(float[] field, float[] output, int row, int w, float blend)
    {
        ref float above = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(field), row);
        ref float below = ref Unsafe.Add(ref above, w);
        ref float target = ref MemoryMarshal.GetArrayDataReference(output);
        int i = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> amount = Vector128.Create(blend);
            for (; i + 4 <= w; i += 4)
            {
                Vector128<float> start = Load(ref above, i);
                Store(start + (Load(ref below, i) - start) * amount, ref target, i);
            }
        }
        for (; i < w; i++)
        {
            float start = Unsafe.Add(ref above, i);
            Unsafe.Add(ref target, i) = start + (Unsafe.Add(ref below, i) - start) * blend;
        }
    }

    /// <summary>
    /// Bilinear samples of two fields of the same size at cell coordinates (x, y), clamped to the edges;
    /// the two share the index and weight arithmetic.
    /// </summary>
    private static void Sample2(float[] first, float[] second, int w, int h, float x, float y, out float a, out float b)
    {
        x = Math.Clamp(x, 0f, w - 1.001f);
        y = Math.Clamp(y, 0f, h - 1.001f);
        int x0 = (int)x;
        int y0 = (int)y;
        float fx = x - x0;
        float fy = y - y0;
        int i00 = y0 * w + x0;
        int i10 = i00 + (x0 < w - 1 ? 1 : 0);
        int i01 = i00 + (y0 < h - 1 ? w : 0);
        int i11 = i01 + (i10 - i00);
        float w00 = (1f - fx) * (1f - fy);
        float w10 = fx * (1f - fy);
        float w01 = (1f - fx) * fy;
        float w11 = fx * fy;
        a = first[i00] * w00 + first[i10] * w10 + first[i01] * w01 + first[i11] * w11;
        b = second[i00] * w00 + second[i10] * w10 + second[i01] * w01 + second[i11] * w11;
    }

    /// <summary>
    /// Writes the ink as premultiplied BGRA8888 pixels (<see cref="InkColumns"/> x <see cref="InkRows"/>, row by row):
    /// neutral ink in <paramref name="ink"/>, accent ink in <paramref name="accent"/>, each covering more the denser
    /// it is up to <paramref name="strength"/>, with soft upper-left slope lighting so wisps look rounded.
    /// </summary>
    public void Compose(int[] pixels, Color ink, Color accent, double strength)
    {
        int w = InkColumns, h = InkRows;
        if (pixels.Length < w * h)
        {
            return;
        }
        var look = new ComposeLook(ink, accent, (float)Math.Clamp(strength, 0.0, 1.0));
        ComputeDensity();
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            int from = _inkFirst[j];
            int to = _inkLast[j];
            Span<int> line = pixels.AsSpan(row, w);
            if (from > to)
            {
                line.Clear();
                continue;
            }
            line[..from].Clear();
            line[(to + 1)..].Clear();
            ComposeRow(pixels, look, row, j, from, to);
        }
    }

    private void ComputeDensity()
    {
        int count = _density.Length;
        ref float neutral = ref MemoryMarshal.GetArrayDataReference(_neutral);
        ref float accent = ref MemoryMarshal.GetArrayDataReference(_accent);
        ref float density = ref MemoryMarshal.GetArrayDataReference(_density);
        int k = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            for (; k + 4 <= count; k += 4)
            {
                Store(Load(ref neutral, k) + Load(ref accent, k), ref density, k);
            }
        }
        for (; k < count; k++)
        {
            Unsafe.Add(ref density, k) = Unsafe.Add(ref neutral, k) + Unsafe.Add(ref accent, k);
        }
    }

    /// <summary>Composes the cells <paramref name="from"/> to <paramref name="to"/> of one ink row.</summary>
    private void ComposeRow(int[] pixels, in ComposeLook look, int row, int j, int from, int to)
    {
        int w = InkColumns;
        int up = j > 0 ? -w : 0;
        int down = j < InkRows - 1 ? w : 0;
        int i = from;
        if (i == 0)
        {
            pixels[row] = ComposeCell(look, row, 0, up, down);
            i = 1;
        }
        if (Vector128.IsHardwareAccelerated)
        {
            ref float density = ref MemoryMarshal.GetArrayDataReference(_density);
            ref float neutral = ref MemoryMarshal.GetArrayDataReference(_neutral);
            ref float accent = ref MemoryMarshal.GetArrayDataReference(_accent);
            ref float dither = ref MemoryMarshal.GetArrayDataReference(_dither);
            ref int output = ref MemoryMarshal.GetArrayDataReference(pixels);
            int last = Math.Min(to, w - 2);
            Vector128<float> empty = Vector128.Create(EmptyDensity);
            Vector128<int> zeroInt = Vector128<int>.Zero;
            for (; i + 3 <= last; i += 4)
            {
                int center = row + i;
                Vector128<float> here = Load(ref density, center);
                Vector128<float> skip = Vector128.LessThan(here, empty);
                if (Vector128.EqualsAll(skip.AsInt32(), Vector128<int>.AllBitsSet))
                {
                    zeroInt.StoreUnsafe(ref Unsafe.Add(ref output, center));
                    continue;
                }
                // The coverage table has no gather on Vector128, so it alone is read cell by cell.
                ref float n = ref Unsafe.Add(ref neutral, center);
                ref float a = ref Unsafe.Add(ref accent, center);
                Vector128<float> neutralCover = Vector128.Create(
                    Cover(n), Cover(Unsafe.Add(ref n, 1)), Cover(Unsafe.Add(ref n, 2)), Cover(Unsafe.Add(ref n, 3))) * look.Cap;
                Vector128<float> accentCover = Vector128.Min(
                    look.One,
                    Vector128.Create(Cover(a), Cover(Unsafe.Add(ref a, 1)), Cover(Unsafe.Add(ref a, 2)), Cover(Unsafe.Add(ref a, 3))) * look.AccentCap);
                Vector128<float> alpha = neutralCover + accentCover * (look.One - neutralCover);
                Vector128<float> share = accentCover / Vector128.Max(neutralCover + accentCover, look.MinCover);

                Vector128<float> slopeX = Load(ref density, center + 1) - Load(ref density, center - 1);
                Vector128<float> slopeY = Load(ref density, center + down) - Load(ref density, center + up);
                Vector128<float> light = (look.LightX * slopeX + look.LightY * slopeY) * look.LightGain + look.LightBase;
                light = Vector128.Min(look.One, Vector128.Max(Vector128<float>.Zero, light));
                Vector128<float> shade = look.ShadeBase + look.ShadeGain * light;

                alpha = Vector128.Min(look.One, Vector128.Max(Vector128<float>.Zero, alpha + Load(ref dither, center)));
                Vector128<int> a8 = Vector128.ConvertToInt32(alpha * look.Scale + look.Half);
                Vector128<float> colorScale = shade * alpha;
                Vector128<int> r8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkR + look.DeltaR * share) * colorScale + look.Half)));
                Vector128<int> g8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkG + look.DeltaG * share) * colorScale + look.Half)));
                Vector128<int> b8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkB + look.DeltaB * share) * colorScale + look.Half)));
                Vector128<int> packed = Vector128.ShiftLeft(a8, 24) | Vector128.ShiftLeft(r8, 16) | Vector128.ShiftLeft(g8, 8) | b8;
                Vector128.AndNot(packed, skip.AsInt32()).StoreUnsafe(ref Unsafe.Add(ref output, center));
            }
        }
        for (; i <= to; i++)
        {
            pixels[row + i] = ComposeCell(look, row, i, up, down);
        }
    }

    private int ComposeCell(in ComposeLook look, int row, int i, int up, int down)
    {
        int center = row + i;
        float here = _density[center];
        if (here < EmptyDensity)
        {
            return 0;
        }
        float neutralCover = Cover(_neutral[center]) * look.CapValue;
        // Accent ink reads a little stronger than neutral ink, so fresh strokes carry colour before they settle.
        float accentCover = MathF.Min(1f, Cover(_accent[center]) * look.CapValue * AccentBoost);
        float alpha = neutralCover + accentCover * (1f - neutralCover);
        float share = accentCover / MathF.Max(neutralCover + accentCover, 1e-4f);

        // Light from the upper left on the ink's slope: dense ridges catch it, their far sides fall into shade.
        float left = i > 0 ? _density[center - 1] : here;
        float right = i < InkColumns - 1 ? _density[center + 1] : here;
        float slopeX = right - left;
        float slopeY = _density[center + down] - _density[center + up];
        float light = (-0.45f * slopeX - 0.55f * slopeY) * 2.2f + 0.6f;
        float shade = 0.84f + 0.28f * Math.Clamp(light, 0f, 1f);

        alpha = Math.Clamp(alpha + _dither[center], 0f, 1f);
        float colorScale = shade * alpha;
        int a8 = (int)(alpha * 255f + 0.5f);
        int r8 = Math.Clamp((int)((look.InkRValue + look.DeltaRValue * share) * colorScale + 0.5f), 0, a8);
        int g8 = Math.Clamp((int)((look.InkGValue + look.DeltaGValue * share) * colorScale + 0.5f), 0, a8);
        int b8 = Math.Clamp((int)((look.InkBValue + look.DeltaBValue * share) * colorScale + 0.5f), 0, a8);
        return (a8 << 24) | (r8 << 16) | (g8 << 8) | b8;
    }

    /// <summary>The picture's constants, scalar and broadcast to all SIMD lanes.</summary>
    private readonly struct ComposeLook
    {
        public readonly float CapValue, InkRValue, InkGValue, InkBValue, DeltaRValue, DeltaGValue, DeltaBValue;
        public readonly Vector128<float> Cap, AccentCap, InkR, InkG, InkB, DeltaR, DeltaG, DeltaB;
        public readonly Vector128<float> One = Vector128.Create(1f);
        public readonly Vector128<float> Half = Vector128.Create(0.5f);
        public readonly Vector128<float> Scale = Vector128.Create(255f);
        public readonly Vector128<float> MinCover = Vector128.Create(1e-4f);
        public readonly Vector128<float> LightX = Vector128.Create(-0.45f);
        public readonly Vector128<float> LightY = Vector128.Create(-0.55f);
        public readonly Vector128<float> LightGain = Vector128.Create(2.2f);
        public readonly Vector128<float> LightBase = Vector128.Create(0.6f);
        public readonly Vector128<float> ShadeBase = Vector128.Create(0.84f);
        public readonly Vector128<float> ShadeGain = Vector128.Create(0.28f);

        public ComposeLook(Color ink, Color accent, float cap)
        {
            CapValue = cap;
            InkRValue = Math.Clamp(ink.R, 0f, 1f) * 255f;
            InkGValue = Math.Clamp(ink.G, 0f, 1f) * 255f;
            InkBValue = Math.Clamp(ink.B, 0f, 1f) * 255f;
            DeltaRValue = Math.Clamp(accent.R, 0f, 1f) * 255f - InkRValue;
            DeltaGValue = Math.Clamp(accent.G, 0f, 1f) * 255f - InkGValue;
            DeltaBValue = Math.Clamp(accent.B, 0f, 1f) * 255f - InkBValue;
            Cap = Vector128.Create(cap);
            AccentCap = Vector128.Create(cap * AccentBoost);
            InkR = Vector128.Create(InkRValue);
            InkG = Vector128.Create(InkGValue);
            InkB = Vector128.Create(InkBValue);
            DeltaR = Vector128.Create(DeltaRValue);
            DeltaG = Vector128.Create(DeltaGValue);
            DeltaB = Vector128.Create(DeltaBValue);
        }
    }

    /// <summary>How much of the background a density covers: 1 - e^(-1.4 * density), from a lookup table.</summary>
    private static float Cover(float density)
    {
        if (density <= 0f)
        {
            return 0f;
        }
        float position = density * 128f;
        if (position >= s_absorb.Length - 1)
        {
            return s_absorb[^1];
        }
        int index = (int)position;
        return s_absorb[index] + (s_absorb[index + 1] - s_absorb[index]) * (position - index);
    }

    private static float[] BuildAbsorb()
    {
        float[] table = new float[1025];
        for (int i = 0; i < table.Length; i++)
        {
            table[i] = (float)(1.0 - Math.Exp(-1.4 * i / 128.0));
        }
        return table;
    }

    private static float Hash(int x, int y)
    {
        uint n = (uint)(x * 374761393 + y * 668265263);
        n = (n ^ (n >> 13)) * 1274126177u;
        return (n ^ (n >> 16)) / (float)uint.MaxValue;
    }
}
