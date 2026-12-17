[CmdletBinding()]
param([string]$NativeTextureDirectory = '')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\ThreatMeterArtwork.cs') -Raw
$harness = @'
namespace EyesInTheDark
{
    public sealed class ThreatMeterNativeArtworkReport
    {
        public int Width;
        public int Height;
        public int VisiblePixels;
        public int TransparentPixels;
        public int SoftAlphaPixels;
        public int BackgroundVisiblePixels;
        public float HealthTop;
        public float StaminaBottom;
        public float TopGap;
        public float BottomGap;
        public byte[] Foreground;
        public byte[] Background;
    }

    public static class ThreatMeterArtworkContractHarness
    {
        public static int Checks;

        public static void Run()
        {
            TestDistinctRowsAndNativeSampling();
            TestNeutralDetailAndShapedBackground();
            TestMirroredEdgePlacement();
            TestInvalidInputs();
            TestMissingAndIncompatibleArtwork();
        }

        private static byte[] Rows(bool gradient)
        {
            byte[] pixels = new byte[100 * 100 * 4];
            for (int y = 0; y < 100; y++)
            {
                for (int x = 0; x < 100; x++)
                {
                    int offset = (y * 100 + x) * 4;
                    if (y < 20) Set(pixels, offset, 11, 210, 25, 255);
                    else if (y >= 75 && y < 90) Set(pixels, offset, 220, 17, 11, 255);
                    else if (y >= 29 && y < 56)
                    {
                        if (gradient) Set(pixels, offset, (byte)x, (byte)y, 0, 255);
                        else if (x >= 20 && x < 80 && !(x >= 40 && x < 46 && y >= 40 && y < 44))
                            Set(pixels, offset, 20, 70, 180, 255);
                    }
                }
            }
            return pixels;
        }

        private static byte[] Background(byte alpha)
        {
            byte[] pixels = new byte[100 * 100 * 4];
            for (int offset = 0; offset < pixels.Length; offset += 4)
                Set(pixels, offset, 123, 34, 89, alpha);
            return pixels;
        }

        private static void Set(byte[] pixels, int offset, byte red, byte green, byte blue, byte alpha)
        {
            pixels[offset] = red;
            pixels[offset + 1] = green;
            pixels[offset + 2] = blue;
            pixels[offset + 3] = alpha;
        }

        private static void TestDistinctRowsAndNativeSampling()
        {
            byte[] foreground = Rows(true);
            byte[] background = Background(128);
            byte[] foregroundBefore = (byte[])foreground.Clone();
            byte[] backgroundBefore = (byte[])background.Clone();
            ThreatMeterArtworkData art = ThreatMeterArtwork.Create(foreground, 100, 100,
                background, 100, 100, 0.25f, 0.75f);
            Ensure(art.Width == 60 && art.Height == 26, "native fill bounds and UV scale determine dimensions");
            Ensure(art.Foreground[0] == 60, "bottom-left samples mana through the native vertical UV transform");
            Ensure(art.Foreground[((art.Height - 1) * art.Width) * 4] == 110,
                "top-left samples the top mana row rather than HP");
            Ensure(art.Foreground[((art.Height - 1) * art.Width + art.Width - 1) * 4] == 162,
                "right edge applies the native horizontal UV scale and offset");
            for (int offset = 0; offset < art.Foreground.Length; offset += 4)
                Ensure(art.Foreground[offset] < 200, "HP and SP colors never leak into the extracted mana row");
            Near(art.MinimumX, 0.25f, "native minimum fill bound survives");
            Near(art.MaximumX, 0.75f, "native maximum fill bound survives");
            Near(art.HealthTop, 5f / 6f, "health top uses the inverse native UV transform");
            Near(art.StaminaBottom, 1f / 12f, "stamina bottom uses the inverse native UV transform");
            Near(art.TopGap, 19f / 120f, "health-to-mana gap uses artwork occupancy");
            Near(art.BottomGap, 1f / 12f, "mana-to-stamina gap uses artwork occupancy");
            Same(foreground, foregroundBefore, "foreground input remains unchanged");
            Same(background, backgroundBefore, "background input remains unchanged");
        }

        private static void TestNeutralDetailAndShapedBackground()
        {
            ThreatMeterArtworkData art = ThreatMeterArtwork.Create(Rows(false), 100, 100,
                Background(128), 100, 100, 0.25f, 0.75f);
            int center = ((art.Height / 2) * art.Width + art.Width / 2) * 4;
            Ensure(art.Foreground[center] == 255 && art.Foreground[center + 1] == 255
                && art.Foreground[center + 2] == 255, "blue detail becomes white with bounded brightness correction");
            Ensure(art.Foreground[center + 3] == 255, "opaque interior alpha survives neutralization");
            Ensure(art.Background[center] == 29 && art.Background[center + 1] == 29
                && art.Background[center + 2] == 29, "empty artwork uses subdued neutral detail rather than background RGB");
            Ensure(art.Background[center + 3] == 128, "native soft background alpha survives inside the silhouette");
            int transparent = 0;
            int visible = 0;
            int soft = 0;
            for (int offset = 0; offset < art.Foreground.Length; offset += 4)
            {
                byte alpha = art.Foreground[offset + 3];
                Ensure(art.Foreground[offset] == art.Foreground[offset + 1]
                    && art.Foreground[offset] == art.Foreground[offset + 2], "all foreground detail is neutral");
                Ensure(art.Background[offset + 3] <= alpha, "background opacity cannot exceed the foreground silhouette");
                if (alpha == 0)
                {
                    transparent++;
                    Ensure(art.Background[offset + 3] == 0, "empty background cannot fill transparent silhouette pixels");
                }
                else visible++;
                if (alpha > 0 && alpha < 255) soft++;
            }
            Ensure(transparent > 0 && visible > 0, "shaped artwork contains both transparent and visible pixels");
            Ensure(soft > 0, "bilinear sampling retains soft silhouette edges");
            int hole = ((art.Height / 2) * art.Width + 21) * 4;
            Ensure(art.Foreground[hole + 3] == 0 && art.Background[hole + 3] == 0,
                "an internal alpha hole remains transparent in the fill and empty background");
        }

        private static void TestMirroredEdgePlacement()
        {
            byte[] foreground = Rows(true);
            // Leave unused rows at both ends of the mana band. Their mirrored
            // padding must not consume the clear gap beside the native bars.
            Array.Clear(foreground, 29 * 100 * 4, 7 * 100 * 4);
            Array.Clear(foreground, 50 * 100 * 4, 6 * 100 * 4);
            ThreatMeterArtworkData art = ThreatMeterArtwork.Create(foreground, 100, 100,
                Background(128), 100, 100, 0.25f, 0.75f);
            float halfHeight = ThreatMeterArtwork.ManaHeight * ThreatMeterArtwork.HeightScale * 0.5f;
            float visibleBottom = ThreatMeterArtwork.CenterY(art, false) - halfHeight
                + ThreatMeterArtwork.HeightScale * (ThreatMeterArtwork.ManaTop - art.ManaVisibleTop);
            float visibleTop = ThreatMeterArtwork.CenterY(art, true) + halfHeight
                - ThreatMeterArtwork.HeightScale * (art.ManaVisibleBottom - ThreatMeterArtwork.ManaBottom);
            Near(visibleBottom - art.HealthTop, art.TopGap, "above placement preserves the visible health gap");
            Near(art.StaminaBottom - visibleTop, art.BottomGap, "below placement preserves the visible stamina gap");
            Ensure(art.ManaVisibleTop < ThreatMeterArtwork.ManaTop
                && art.ManaVisibleBottom > ThreatMeterArtwork.ManaBottom, "fixture exercises padding at both edges");
            foreach (float resourceHeight in new float[] { 48f, 95.2f, 190.4f })
            {
                Near((visibleBottom - art.HealthTop) * resourceHeight, art.TopGap * resourceHeight,
                    "visible gap scales with the native resource image");
                Near(halfHeight * 2f * resourceHeight,
                    ThreatMeterArtwork.ManaHeight * 0.9f * resourceHeight, "thickness follows the native HUD scale");
            }
        }

        private static void TestInvalidInputs()
        {
            byte[] foreground = Rows(true);
            byte[] background = Background(128);
            Reject(delegate { ThreatMeterArtwork.Create(null, 100, 100, background, 100, 100, 0.25f, 0.75f); }, "null foreground");
            Reject(delegate { ThreatMeterArtwork.Create(foreground, 100, 100, null, 100, 100, 0.25f, 0.75f); }, "null background");
            Reject(delegate { ThreatMeterArtwork.Create(new byte[4], 100, 100, background, 100, 100, 0.25f, 0.75f); }, "short foreground");
            Reject(delegate { ThreatMeterArtwork.Create(foreground, 100, 100, new byte[0], 100, 100, 0.25f, 0.75f); }, "empty background");
            Reject(delegate { ThreatMeterArtwork.Create(foreground, 0, 100, background, 100, 100, 0.25f, 0.75f); }, "zero dimension");
            Reject(delegate { ThreatMeterArtwork.Create(foreground, 100, -1, background, 100, 100, 0.25f, 0.75f); }, "negative dimension");
            Reject(delegate { ThreatMeterArtwork.Create(foreground, 2049, 100, background, 100, 100, 0.25f, 0.75f); }, "oversized dimension");
            foreach (float[] bounds in new float[][] {
                new float[] { float.NaN, 0.75f }, new float[] { 0.25f, float.NaN },
                new float[] { float.NegativeInfinity, 0.75f }, new float[] { 0.25f, float.PositiveInfinity },
                new float[] { -0.01f, 0.75f }, new float[] { 0.25f, 1.01f },
                new float[] { 0.75f, 0.25f }, new float[] { 0.25f, 0.25f }, new float[] { 0.25f, 0.30f } })
            {
                Reject(delegate { ThreatMeterArtwork.Create(foreground, 100, 100,
                    background, 100, 100, bounds[0], bounds[1]); }, "invalid fill bounds");
            }
        }

        private static void TestMissingAndIncompatibleArtwork()
        {
            byte[] background = Background(255);
            Reject(delegate { ThreatMeterArtwork.Create(new byte[40000], 100, 100,
                background, 100, 100, 0.25f, 0.75f); }, "empty native artwork");
            byte[] missingHealth = Rows(true);
            Array.Clear(missingHealth, 75 * 100 * 4, 15 * 100 * 4);
            Reject(delegate { ThreatMeterArtwork.Create(missingHealth, 100, 100,
                background, 100, 100, 0.25f, 0.75f); }, "missing HP row");
            byte[] missingMana = Rows(true);
            Array.Clear(missingMana, 29 * 100 * 4, 27 * 100 * 4);
            Reject(delegate { ThreatMeterArtwork.Create(missingMana, 100, 100,
                background, 100, 100, 0.25f, 0.75f); }, "missing MP row");
            byte[] missingStamina = Rows(true);
            Array.Clear(missingStamina, 0, 20 * 100 * 4);
            Reject(delegate { ThreatMeterArtwork.Create(missingStamina, 100, 100,
                background, 100, 100, 0.25f, 0.75f); }, "missing SP row");
            byte[] isolatedManaPixel = Rows(true);
            Array.Clear(isolatedManaPixel, 29 * 100 * 4, 27 * 100 * 4);
            Set(isolatedManaPixel, (43 * 100 + 52) * 4, 20, 70, 180, 255);
            Reject(delegate { ThreatMeterArtwork.Create(isolatedManaPixel, 100, 100,
                background, 100, 100, 0.25f, 0.75f); }, "insufficient extracted mana coverage");
        }

        public static ThreatMeterNativeArtworkReport InspectNative(byte[] foreground, int foregroundWidth,
            int foregroundHeight, byte[] background, int backgroundWidth, int backgroundHeight,
            float minimumX, float maximumX)
        {
            byte[] foregroundBefore = (byte[])foreground.Clone();
            byte[] backgroundBefore = (byte[])background.Clone();
            ThreatMeterArtworkData art = ThreatMeterArtwork.Create(foreground, foregroundWidth, foregroundHeight,
                background, backgroundWidth, backgroundHeight, minimumX, maximumX);
            ThreatMeterNativeArtworkReport report = new ThreatMeterNativeArtworkReport {
                Width = art.Width, Height = art.Height, HealthTop = art.HealthTop,
                StaminaBottom = art.StaminaBottom, TopGap = art.TopGap, BottomGap = art.BottomGap,
                Foreground = art.Foreground, Background = art.Background
            };
            for (int offset = 0; offset < art.Foreground.Length; offset += 4)
            {
                byte alpha = art.Foreground[offset + 3];
                Ensure(art.Foreground[offset] == art.Foreground[offset + 1]
                    && art.Foreground[offset] == art.Foreground[offset + 2], "native fill is neutral");
                Ensure(art.Background[offset] == art.Background[offset + 1]
                    && art.Background[offset] == art.Background[offset + 2], "native empty artwork is neutral");
                Ensure(art.Background[offset + 3] <= alpha, "native background stays within the native silhouette");
                if (alpha == 0) report.TransparentPixels++;
                else report.VisiblePixels++;
                if (alpha > 0 && alpha < 255) report.SoftAlphaPixels++;
                if (art.Background[offset + 3] > 0) report.BackgroundVisiblePixels++;
            }
            Ensure(report.TransparentPixels > 0 && report.VisiblePixels > 0, "native output retains a shaped alpha silhouette");
            Ensure(report.BackgroundVisiblePixels > 0, "native empty background remains visible");
            Ensure(art.HealthTop > ThreatMeterArtwork.ManaTop && art.StaminaBottom < ThreatMeterArtwork.ManaBottom,
                "native row geometry brackets mana");
            Same(foreground, foregroundBefore, "native foreground input remains unchanged");
            Same(background, backgroundBefore, "native background input remains unchanged");
            return report;
        }

        private static void Near(float actual, float expected, string message)
        {
            Ensure(Math.Abs(actual - expected) < 0.00001f, message + ": actual=" + actual + ", expected=" + expected);
        }

        private static void Same(byte[] actual, byte[] expected, string message)
        {
            Ensure(actual.Length == expected.Length, message);
            for (int i = 0; i < actual.Length; i++)
                if (actual[i] != expected[i]) throw new Exception(message + " at byte " + i);
        }

        private static void Reject(Action action, string message)
        {
            try { action(); }
            catch (ArgumentException) { Checks++; return; }
            throw new Exception("invalid artwork accepted: " + message);
        }

        private static void Ensure(bool condition, string message)
        {
            Checks++;
            if (!condition) throw new Exception("Threat meter artwork contract failed: " + message);
        }
    }
}
'@

Add-Type -TypeDefinition ($source + [Environment]::NewLine + $harness)
[EyesInTheDark.ThreatMeterArtworkContractHarness]::Run()
Write-Host 'Eyes in the Dark executable threat-meter artwork contracts passed.'

if (![string]::IsNullOrWhiteSpace($NativeTextureDirectory)) {
    $repoRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
    $scratchPrefix = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp')).TrimEnd('\') + '\'
    $directory = [IO.Path]::GetFullPath($NativeTextureDirectory)
    if (!$directory.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Native artwork inspection inputs and outputs must stay under repository .codex-temp.'
    }
    $metadata = Get-Content -LiteralPath (Join-Path $directory 'native-texture-inputs.json') -Raw | ConvertFrom-Json
    $foreground = [IO.File]::ReadAllBytes((Join-Path $directory 'native-foreground.rgba'))
    $background = [IO.File]::ReadAllBytes((Join-Path $directory 'native-background.rgba'))
    $report = [EyesInTheDark.ThreatMeterArtworkContractHarness]::InspectNative(
        $foreground, $metadata.ForegroundWidth, $metadata.ForegroundHeight,
        $background, $metadata.BackgroundWidth, $metadata.BackgroundHeight,
        $metadata.MinimumX, $metadata.MaximumX)
    [IO.File]::WriteAllBytes((Join-Path $directory 'extracted-foreground.rgba'), $report.Foreground)
    [IO.File]::WriteAllBytes((Join-Path $directory 'extracted-background.rgba'), $report.Background)
    $report | Select-Object Width, Height, VisiblePixels, TransparentPixels, SoftAlphaPixels,
        BackgroundVisiblePixels, HealthTop, StaminaBottom, TopGap, BottomGap |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $directory 'native-artwork-contract-report.json') -Encoding UTF8
    Write-Host "Native artwork pixel inspection passed: $($report.Width) x $($report.Height)."
}
Write-Host "Assertions passed: $([EyesInTheDark.ThreatMeterArtworkContractHarness]::Checks)"
