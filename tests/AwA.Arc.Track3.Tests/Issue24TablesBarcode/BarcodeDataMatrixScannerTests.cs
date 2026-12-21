using System.Buffers.Binary;
using System.IO.Compression;
using AwA.Arc.Barcode;
using AwA.Arc.DataMatrix;
using AwA.Arc.Qr;
using AwA.Arc.QrCode;
using AwAUI;

namespace AwA.Arc.Track3.Tests.Issue24TablesBarcode;

[Collection("Track3Theme")]
public sealed class BarcodeDataMatrixScannerTests
{
    private static readonly byte[] s_pngSig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // ---- 1D Linear Barcodes ----

    [Fact]
    public void BarcodeEncoder_EncodesAllSevenSymbologies_AndValidatesCheckDigits()
    {
        // Code 128 Auto / B / C
        var c128Auto = BarcodeEncoder.Encode("ABC12345678", BarcodeSymbology.Code128);
        var c128B = BarcodeEncoder.Encode("ABC12345678", BarcodeSymbology.Code128B);
        Assert.True(c128Auto.ModuleCount < c128B.ModuleCount, "Auto should switch to Code C for trailing digit run.");
        Assert.True(c128Auto[0]); // Start bar dark
        Assert.True(c128Auto[c128Auto.ModuleCount - 1]); // Stop bar dark

        var c128C = BarcodeEncoder.Encode("12345678", BarcodeSymbology.Code128C);
        Assert.True(c128C.ModuleCount > 0);
        Assert.Equal(BarcodeEncodeError.OddLength, BarcodeEncoder.TryEncode("123", BarcodeSymbology.Code128C).Error);
        Assert.Equal(BarcodeEncodeError.InvalidCharacter, BarcodeEncoder.TryEncode("AB", BarcodeSymbology.Code128C).Error);

        // Code 39
        var c39 = BarcodeEncoder.Encode("AWA-ARC 2026", BarcodeSymbology.Code39);
        Assert.Equal("AWA-ARC 2026", c39.DisplayText);
        Assert.Equal(BarcodeEncodeError.InvalidCharacter, BarcodeEncoder.TryEncode("BAD*DATA", BarcodeSymbology.Code39).Error);

        // EAN-13 (known check digit: 400638133393 -> 1)
        var ean13 = BarcodeEncoder.Encode("400638133393", BarcodeSymbology.Ean13);
        Assert.Equal("4006381333931", ean13.DisplayText);
        Assert.Equal('1', ean13.CheckDigit);
        Assert.Equal(95, ean13.ModuleCount);
        Assert.True(BarcodeEncoder.Validate("4006381333931", BarcodeSymbology.Ean13));
        Assert.Equal(BarcodeEncodeError.InvalidCheckDigit, BarcodeEncoder.TryEncode("4006381333939", BarcodeSymbology.Ean13).Error);
        Assert.Equal(BarcodeEncodeError.InvalidLength, BarcodeEncoder.TryEncode("12345", BarcodeSymbology.Ean13).Error);

        // EAN-8 (known check digit: 9638507 -> 4)
        var ean8 = BarcodeEncoder.Encode("9638507", BarcodeSymbology.Ean8);
        Assert.Equal("96385074", ean8.DisplayText);
        Assert.Equal('4', ean8.CheckDigit);
        Assert.Equal(67, ean8.ModuleCount);
        Assert.Equal(BarcodeEncodeError.InvalidCheckDigit, BarcodeEncoder.TryEncode("96385070", BarcodeSymbology.Ean8).Error);

        // UPC-A (known check digit: 03600029145 -> 2)
        var upcA = BarcodeEncoder.Encode("03600029145", BarcodeSymbology.UpcA);
        Assert.Equal("036000291452", upcA.DisplayText);
        Assert.Equal('2', upcA.CheckDigit);
        Assert.Equal(95, upcA.ModuleCount);
        Assert.Equal(BarcodeEncodeError.InvalidCheckDigit, BarcodeEncoder.TryEncode("036000291459", BarcodeSymbology.UpcA).Error);

        // ITF (Interleaved 2 of 5)
        var itf = BarcodeEncoder.Encode("1234567890", BarcodeSymbology.Itf);
        Assert.True(itf.ModuleCount > 0);
        Assert.Equal(BarcodeEncodeError.OddLength, BarcodeEncoder.TryEncode("12345", BarcodeSymbology.Itf).Error);
        Assert.Equal(BarcodeEncodeError.InvalidCharacter, BarcodeEncoder.TryEncode("12AB", BarcodeSymbology.Itf).Error);

        // Codabar
        var codabar = BarcodeEncoder.Encode("12345-6", BarcodeSymbology.Codabar);
        Assert.Equal("A12345-6A", codabar.DisplayText);
        var codabarCustom = BarcodeEncoder.Encode("b12:34d", BarcodeSymbology.Codabar);
        Assert.Equal("B12:34D", codabarCustom.DisplayText);
        Assert.Equal(BarcodeEncodeError.InvalidLength, BarcodeEncoder.TryEncode("A12345", BarcodeSymbology.Codabar).Error);
        Assert.Equal(BarcodeEncodeError.InvalidCharacter, BarcodeEncoder.TryEncode("A12B34D", BarcodeSymbology.Codabar).Error);

        // Empty
        Assert.Equal(BarcodeEncodeError.Empty, BarcodeEncoder.TryEncode("", BarcodeSymbology.Code128).Error);
    }

    // ---- Data Matrix (ECC 200) ----

    [Fact]
    public void DataMatrixEncoder_EncodesMultipleSizes_VerifiesFinderTimingAndRoundTripRsSyndrome()
    {
        // Digit-pair compaction: 6 digits -> 3 codewords -> fits 10x10!
        var tiny = DataMatrixEncoder.Encode("123456");
        Assert.Equal(10, tiny.Width);
        Assert.Equal(10, tiny.Height);
        Assert.Equal(1, tiny.DataRegionsX);

        // Verify finder L-pattern and alternating timing borders on every region across sizes
        var payloads = new[]
        {
            "123456",                  // 10x10 (1x1)
            "HELLO",                   // 12x12 (1x1)
            "AwA.Arc DataMatrix 2026", // 20x20 or 22x22
            new string('A', 60),       // 32x32 (2x2)
            new string('B', 200),      // 52x52 (2x2, 2 blocks)
            new string('C', 320),      // 72x72 (4x4, 4 blocks)
            new string('D', 1500),     // 144x144 (6x6, 10 blocks)
        };

        foreach (string payload in payloads)
        {
            var sym = DataMatrixEncoder.Encode(payload);
            Assert.Equal(sym.Width, sym.Height);
            int regFull = sym.Width / sym.DataRegionsX;

            for (int ry = 0; ry < sym.DataRegionsY; ry++)
            {
                for (int rx = 0; rx < sym.DataRegionsX; rx++)
                {
                    int x0 = rx * regFull;
                    int y0 = ry * regFull;
                    for (int k = 0; k < regFull; k++)
                    {
                        Assert.True(sym[x0, y0 + k]); // Left solid finder
                        Assert.True(sym[x0 + k, y0 + regFull - 1]); // Bottom solid finder
                        Assert.Equal((k & 1) == 0, sym[x0 + k, y0]); // Top timing
                        Assert.Equal((k & 1) == 1, sym[x0 + regFull - 1, y0 + k]); // Right timing
                    }
                }
            }

            string svg = sym.ToSvg();
            Assert.StartsWith("<svg ", svg, StringComparison.Ordinal);
            Assert.EndsWith("</svg>", svg, StringComparison.Ordinal);
        }

        // Verify exact Utah decode + GF(256) RS syndrome == 0 for 10x10 ("123456") and 12x12 ("HELLO")
        VerifyDataMatrixSyndromeAndAscii(tiny, expectedData: [130 + 12, 130 + 34, 130 + 56], eccCount: 5);
        var hello = DataMatrixEncoder.Encode("HELLO");
        Assert.Equal(12, hello.Width);
        VerifyDataMatrixSyndromeAndAscii(hello, expectedData: [(byte)('H' + 1), (byte)('E' + 1), (byte)('L' + 1), (byte)('L' + 1), (byte)('O' + 1)], eccCount: 7);

        // Errors
        Assert.Equal(DataMatrixEncodeError.Empty, DataMatrixEncoder.TryEncode("").Error);
        Assert.Equal(DataMatrixEncodeError.DataTooLong, DataMatrixEncoder.TryEncode(new string('Z', 2000)).Error);
    }

    private static void VerifyDataMatrixSyndromeAndAscii(DataMatrixSymbol sym, byte[] expectedData, int eccCount)
    {
        int n = sym.Width - 2; // 1x1 region mapping size
        var map = new byte[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                map[y * n + x] = sym[x + 1, y + 1] ? (byte)1 : (byte)0;

        // Read codewords back using Annex F traversal
        var visited = new bool[n * n];
        var cws = new List<byte>();
        int row = 4, col = 0;
        byte Bit(int r, int c)
        {
            if (r < 0) { r += n; c += 4 - ((n + 4) % 8); }
            if (c < 0) { c += n; r += 4 - ((n + 4) % 8); }
            visited[r * n + c] = true;
            return map[r * n + c];
        }
        byte ReadUtah(int r, int c)
            => (byte)((Bit(r - 2, c - 2) << 7) | (Bit(r - 2, c - 1) << 6) | (Bit(r - 1, c - 2) << 5) | (Bit(r - 1, c - 1) << 4)
                    | (Bit(r - 1, c) << 3) | (Bit(r, c - 2) << 2) | (Bit(r, c - 1) << 1) | Bit(r, c));

        do
        {
            if (row == n && col == 0)
                cws.Add((byte)((Bit(n - 1, 0) << 7) | (Bit(n - 1, 1) << 6) | (Bit(n - 1, 2) << 5) | (Bit(0, n - 2) << 4) | (Bit(0, n - 1) << 3) | (Bit(1, n - 1) << 2) | (Bit(2, n - 1) << 1) | Bit(3, n - 1)));
            if (row == n - 2 && col == 0 && (n % 4) != 0)
                cws.Add((byte)((Bit(n - 3, 0) << 7) | (Bit(n - 2, 0) << 6) | (Bit(n - 1, 0) << 5) | (Bit(0, n - 4) << 4) | (Bit(0, n - 3) << 3) | (Bit(0, n - 2) << 2) | (Bit(0, n - 1) << 1) | Bit(1, n - 1)));
            if (row == n - 2 && col == 0 && (n % 8) == 4)
                cws.Add((byte)((Bit(n - 3, 0) << 7) | (Bit(n - 2, 0) << 6) | (Bit(n - 1, 0) << 5) | (Bit(0, n - 2) << 4) | (Bit(0, n - 1) << 3) | (Bit(1, n - 1) << 2) | (Bit(2, n - 1) << 1) | Bit(3, n - 1)));
            if (row == n + 4 && col == 2 && (n % 8) == 0)
                cws.Add((byte)((Bit(n - 1, 0) << 7) | (Bit(n - 1, n - 1) << 6) | (Bit(0, n - 3) << 5) | (Bit(0, n - 2) << 4) | (Bit(0, n - 1) << 3) | (Bit(1, n - 3) << 2) | (Bit(1, n - 2) << 1) | Bit(1, n - 1)));
            do { if (row < n && col >= 0 && !visited[row * n + col]) cws.Add(ReadUtah(row, col)); row -= 2; col += 2; } while (row >= 0 && col < n);
            row += 1; col += 3;
            do { if (row >= 0 && col < n && !visited[row * n + col]) cws.Add(ReadUtah(row, col)); row += 2; col -= 2; } while (row < n && col >= 0);
            row += 3; col += 1;
        } while (row < n || col < n);

        Assert.Equal(expectedData.Length + eccCount, cws.Count);
        for (int i = 0; i < expectedData.Length; i++) Assert.Equal(expectedData[i], cws[i]);

        // Evaluate polynomial over GF(256) poly 0x12D at roots alpha^1..alpha^eccCount => every syndrome MUST be 0!
        var exp = new byte[512];
        var log = new byte[256];
        for (int i = 0, v = 1; i < 255; i++)
        {
            exp[i] = exp[i + 255] = (byte)v;
            log[v] = (byte)i;
            v <<= 1;
            if ((v & 0x100) != 0) v ^= 0x12D;
        }
        byte Mul(byte a, byte b) => (a == 0 || b == 0) ? (byte)0 : exp[log[a] + log[b]];

        for (int r = 1; r <= eccCount; r++)
        {
            byte root = exp[r];
            byte val = 0;
            for (int i = 0; i < cws.Count; i++)
            {
                val = (byte)(Mul(val, root) ^ cws[i]);
            }
            Assert.Equal(0, val);
        }
    }

    // ---- Pure-.NET PNG Export (RGB24 & RGBA32) ----

    [Fact]
    public void PngEncoder_ExportsValidCrc32AndAdler32Pngs_ForQrBarcodeAndDataMatrix()
    {
        var qr = new QrCode.QrCode { Value = "https://awaui.com", Caption = "AwA.Arc" };
        byte[] qrPng = qr.ToPng()!;
        AssertValidPng(qrPng, expectedColorType: 2, out int qrW, out int qrH);
        Assert.Equal(qrW, qrH);

        byte[] qrRgba = qr.ToPng(new QrPngOptions { ModuleSize = 4, BackgroundRgba = 0xFFFFFF00u })!;
        AssertValidPng(qrRgba, expectedColorType: 6, out _, out _);

        var bc = new QrCode.Barcode { Value = "400638133393", Symbology = BarcodeSymbology.Ean13, ShowText = true };
        byte[] bcPng = bc.ToPng()!;
        AssertValidPng(bcPng, expectedColorType: 2, out int bcW, out int bcH);
        Assert.True(bcW > bcH);

        var dm = new QrCode.DataMatrix { Value = "DM-2026", Caption = "Lot #42" };
        byte[] dmPng = dm.ToPng()!;
        AssertValidPng(dmPng, expectedColorType: 2, out int dmW, out int dmH);
        Assert.Equal(dmW, dmH);
    }

    private static void AssertValidPng(byte[] png, byte expectedColorType, out int width, out int height)
    {
        Assert.True(png.Length > 45);
        Assert.Equal(s_pngSig, png[..8]);

        width = 0;
        height = 0;
        var idat = new List<byte>();
        int offset = 8;
        bool sawIend = false;

        while (offset < png.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, 4));
            var type = png.AsSpan(offset + 4, 4);
            var data = png.AsSpan(offset + 8, (int)len);
            uint storedCrc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + 8 + (int)len, 4));
            uint computedCrc = PngEncoder.ComputeCrc32(png.AsSpan(offset + 4, 4 + (int)len));
            Assert.Equal(computedCrc, storedCrc);

            if (type.SequenceEqual("IHDR"u8))
            {
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(data[0..4]);
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(data[4..8]);
                Assert.Equal(8, data[8]);
                Assert.Equal(expectedColorType, data[9]);
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                idat.AddRange(data.ToArray());
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                sawIend = true;
            }
            offset += 12 + (int)len;
        }

        Assert.True(sawIend);
        Assert.True(width > 0 && height > 0);

        // Verify zlib decompression + Adler-32 trailer using BCL ZLibStream
        byte[] idatBytes = idat.ToArray();
        using var ms = new MemoryStream(idatBytes);
        using var zlib = new ZLibStream(ms, CompressionMode.Decompress);
        using var outMs = new MemoryStream();
        zlib.CopyTo(outMs);
        int bpp = expectedColorType == 6 ? 4 : 3;
        Assert.Equal(height * (1 + width * bpp), (int)outMs.Length);
        uint storedAdler = BinaryPrimitives.ReadUInt32BigEndian(idatBytes.AsSpan(idatBytes.Length - 4, 4));
        Assert.Equal(PngEncoder.ComputeAdler32(outMs.ToArray()), storedAdler);
    }

    // ---- Controls Rendering (Barcode, DataMatrix, QrCode Caption) ----

    [Fact]
    public void BarcodeAndDataMatrixAndQrCaption_RenderPixelsAndErrorOverlays()
    {
        using var host = new Track3Host(width: 640f, height: 480f);

        var bc = new QrCode.Barcode
        {
            Value = "AWA-2026",
            Symbology = BarcodeSymbology.Code128,
            ShowText = true,
            TextAlignment = BarcodeTextAlignment.Left,
            TextScale = 1.2f,
        };
        Assert.NotNull(bc.ToSvg());
        host.Mount(bc);
        var textEl = host.FindBySlot("arc-barcode-text");
        Assert.NotNull(textEl);
        Assert.Equal("left", textEl!.GetAttribute("data-align"));
        using (var bmp = host.RenderBitmap(Color.White))
            Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        // Invalid EAN-13 shows error overlay
        host.Mount(new QrCode.Barcode { Value = "4006381333939", Symbology = BarcodeSymbology.Ean13 });
        Assert.Equal("error", host.FindBySlot("arc-barcode")!.GetAttribute("data-status"));
        Assert.NotNull(host.FindBySlot("arc-barcode-overlay"));

        // DataMatrix + caption
        host.Mount(new QrCode.DataMatrix { Value = "DM-TEST", Caption = "Part 99" });
        Assert.NotNull(host.FindBySlot("arc-datamatrix"));
        Assert.NotNull(host.FindBySlot("arc-datamatrix-caption"));
        using (var bmp = host.RenderBitmap(Color.White))
            Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        // QrCode with caption
        host.Mount(new QrCode.QrCode { Value = "https://awaui.com", Caption = "Scan me" });
        Assert.NotNull(host.FindBySlot("arc-qr-caption"));
    }

    // ---- BarcodeScannerInput ----

    private sealed class StubCameraProvider(
        bool isSupported,
        BarcodeCameraPermissionResult perm = BarcodeCameraPermissionResult.Granted,
        Func<CancellationToken, Task<BarcodeCameraScanResult>>? scan = null) : IBarcodeCameraProvider
    {
        public bool IsSupported => isSupported;
        public Task<BarcodeCameraPermissionResult> RequestPermissionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(perm);
        public Task<BarcodeCameraScanResult> ScanAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
            => scan is not null ? scan(cancellationToken) : Task.FromResult(new BarcodeCameraScanResult(BarcodeCameraState.Idle, "4006381333931"));
    }

    [Fact]
    public void BarcodeScannerInput_BurstPrefixSuffixValidationDedupeAndHistory()
    {
        using var host = new Track3Host(width: 640f, height: 640f);
        var now = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
        BarcodeScannerInput? scanner = null;
        var accepted = new List<BarcodeScanRecord>();
        var invalid = new List<BarcodeScanRecord>();
        var dupes = new List<BarcodeScanRecord>();
        BarcodeScanRecord? selectedRec = null;

        host.Mount(new BarcodeScannerInput
        {
            Prefix = "]C1",
            Suffix = "$",
            BurstThresholdMs = 40,
            MinScanLength = 4,
            ExpectedSymbology = BarcodeSymbology.Ean13,
            DuplicateCooldown = TimeSpan.FromSeconds(5),
            Clock = () => now,
            MaxHistoryItems = 4,
            Validator = v => v.StartsWith("999", StringComparison.Ordinal) ? "Blocked prefix" : null,
            OnScan = r => accepted.Add(r),
            OnInvalidScan = r => invalid.Add(r),
            OnDuplicateScan = r => dupes.Add(r),
            OnHistorySelect = r => selectedRec = r,
            OnReady = s => scanner = s,
        });

        Assert.NotNull(scanner);

        // 1. Rapid HID burst with prefix "]C1" and suffix "$" -> Scanner source, stripped, accepted!
        string burst = "]C14006381333931$";
        foreach (char c in burst)
        {
            scanner!.ProcessKey(c.ToString(), now);
            now = now.AddMilliseconds(10);
        }
        var r1 = scanner!.ProcessKey("Enter", now);
        Assert.NotNull(r1);
        Assert.Equal(BarcodeScanSource.Scanner, r1!.Source);
        Assert.Equal(BarcodeScanStatus.Accepted, r1.Status);
        Assert.Equal("4006381333931", r1.Value);

        // 2. Duplicate within 5s cooldown -> Duplicate
        now = now.AddSeconds(2);
        var r2 = scanner.SubmitScan("4006381333931", BarcodeScanSource.Manual);
        Assert.Equal(BarcodeScanStatus.Duplicate, r2.Status);
        Assert.Single(dupes);

        // 3. After cooldown expires -> Accepted again
        now = now.AddSeconds(5);
        var r3 = scanner.SubmitScan("4006381333931", BarcodeScanSource.Manual);
        Assert.Equal(BarcodeScanStatus.Accepted, r3.Status);
        Assert.Equal(2, accepted.Count);

        // 4. Slow keyboard entry with bad check digit -> Keyboard source, Invalid
        now = now.AddSeconds(1);
        foreach (char c in "4006381333939")
        {
            scanner.ProcessKey(c.ToString(), now);
            now = now.AddMilliseconds(180);
        }
        var r4 = scanner.ProcessKey("Enter", now);
        Assert.Equal(BarcodeScanSource.Keyboard, r4!.Source);
        Assert.Equal(BarcodeScanStatus.Invalid, r4.Status);
        Assert.Single(invalid);

        // 5. History capped at 4, select / delete / clear work
        Assert.Equal(4, scanner.History.Count);
        scanner.SelectHistoryItem(r1.Id);
        Assert.Equal(r1.Id, selectedRec?.Id);
        scanner.RemoveHistoryItem(r2.Id);
        Assert.Equal(3, scanner.History.Count);

        host.Frame();
        using (var bmp = host.RenderBitmap(Color.White))
            Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        host.Click(host.FindBySlot("arc-scanner-history-clear")!);
        Assert.Empty(scanner.History);
    }

    [Fact]
    public async Task BarcodeScannerInput_CameraProvider_HandlesUnsupportedDeniedTimeoutErrorAndSuccess()
    {
        using var host = new Track3Host(width: 640f, height: 520f);
        BarcodeScannerInput? scanner = null;
        BarcodeScanRecord? lastAccepted = null;

        // No provider -> graceful Unsupported without crash
        host.Mount(new BarcodeScannerInput { OnReady = s => scanner = s });
        await scanner!.TriggerCameraScanAsync();
        Assert.Equal(BarcodeCameraState.Unsupported, scanner.CameraState);

        // Denied permission
        host.Mount(new BarcodeScannerInput
        {
            CameraProvider = new StubCameraProvider(isSupported: true, BarcodeCameraPermissionResult.Denied),
            OnReady = s => scanner = s,
        });
        await scanner.TriggerCameraScanAsync();
        Assert.Equal(BarcodeCameraState.PermissionDenied, scanner.CameraState);

        // Timeout
        host.Mount(new BarcodeScannerInput
        {
            CameraTimeout = TimeSpan.FromMilliseconds(40),
            CameraProvider = new StubCameraProvider(isSupported: true, scan: async ct =>
            {
                await Task.Delay(5000, ct);
                return new BarcodeCameraScanResult(BarcodeCameraState.Idle, "never");
            }),
            OnReady = s => scanner = s,
        });
        await scanner.TriggerCameraScanAsync();
        Assert.Equal(BarcodeCameraState.Timeout, scanner.CameraState);

        // Provider throws -> Error state, never crashes
        host.Mount(new BarcodeScannerInput
        {
            CameraProvider = new StubCameraProvider(isSupported: true, scan: _ => Task.FromException<BarcodeCameraScanResult>(new InvalidOperationException("HW fault"))),
            OnReady = s => scanner = s,
        });
        await scanner.TriggerCameraScanAsync();
        Assert.Equal(BarcodeCameraState.Error, scanner.CameraState);
        Assert.Equal("HW fault", scanner.StatusMessage);

        // Granted + valid scan -> accepted into history with Camera source
        host.Mount(new BarcodeScannerInput
        {
            ExpectedSymbology = BarcodeSymbology.Ean13,
            CameraProvider = new StubCameraProvider(isSupported: true),
            OnScan = r => lastAccepted = r,
            OnReady = s => scanner = s,
        });
        await scanner.TriggerCameraScanAsync();
        Assert.Equal(BarcodeCameraState.Idle, scanner.CameraState);
        Assert.NotNull(lastAccepted);
        Assert.Equal(BarcodeScanSource.Camera, lastAccepted!.Source);
        Assert.Equal("4006381333931", lastAccepted.Value);
    }
}
