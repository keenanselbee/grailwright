using System;

namespace EyesInTheDark
{
    internal sealed class ThreatMeterArtworkData
    {
        internal int Width;
        internal int Height;
        internal byte[] Foreground;
        internal byte[] Background;
        internal float MinimumX;
        internal float MaximumX;
        internal float HealthTop;
        internal float StaminaBottom;
        internal float ManaVisibleTop;
        internal float ManaVisibleBottom;
        internal float TopGap;
        internal float BottomGap;
    }

    // Sampling geometry for TG/Canvas/ProgressBar/HeroBars. Buffers use Unity's
    // bottom-left texture origin, rather than exported PNG row coordinates.
    internal static class ThreatMeterArtwork
    {
        internal const float ManaBottom = 0.33f;
        internal const float ManaTop = 0.55f;
        internal const float ManaHeight = ManaTop - ManaBottom;
        internal const float HeightScale = 0.9f;
        // The old flipped white artwork sits slightly left of the current
        // mana crop. Express its reference correction in native image units.
        internal const float HorizontalAlignment = -0.015f;

        internal static ThreatMeterArtworkData Create(
            byte[] foreground, int foregroundWidth, int foregroundHeight,
            byte[] background, int backgroundWidth, int backgroundHeight,
            float minimumX, float maximumX)
        {
            ValidateBuffer(foreground, foregroundWidth, foregroundHeight);
            ValidateBuffer(background, backgroundWidth, backgroundHeight);
            if (float.IsNaN(minimumX) || float.IsInfinity(minimumX)
                || float.IsNaN(maximumX) || float.IsInfinity(maximumX)
                || minimumX < 0f || maximumX > 1f || maximumX - minimumX < 0.1f)
            {
                throw new ArgumentException("the native mana fill bounds are invalid");
            }

            float healthBottom = 1f;
            float healthTop = 0f;
            float manaTop = 0f;
            float manaBottom = 1f;
            float staminaBottom = 1f;
            float staminaTop = 0f;
            float halfRow = 0.5f / foregroundHeight / 1.2f;
            for (int y = 0; y < foregroundHeight; y++)
            {
                bool occupied = false;
                for (int x = 0; x < foregroundWidth; x++)
                {
                    if (foreground[(y * foregroundWidth + x) * 4 + 3] > 8)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied) continue;
                float uv = ((y + 0.5f) / foregroundHeight + 0.1f) / 1.2f;
                if (uv >= ManaTop)
                {
                    healthBottom = Math.Min(healthBottom, uv - halfRow);
                    healthTop = Math.Max(healthTop, uv + halfRow);
                }
                else if (uv >= ManaBottom)
                {
                    manaTop = Math.Max(manaTop, uv + halfRow);
                    manaBottom = Math.Min(manaBottom, uv - halfRow);
                }
                else if (uv <= 0.30f)
                {
                    staminaBottom = Math.Min(staminaBottom, uv - halfRow);
                    staminaTop = Math.Max(staminaTop, uv + halfRow);
                }
            }
            if (healthTop <= healthBottom || manaTop <= ManaBottom
                || staminaTop <= staminaBottom)
            {
                throw new ArgumentException("the native resource artwork does not contain the expected three rows");
            }

            ThreatMeterArtworkData result = new ThreatMeterArtworkData
            {
                Width = Math.Max(1, (int)Math.Round(foregroundWidth * (maximumX - minimumX) * 1.2f)),
                Height = Math.Max(1, (int)Math.Round(foregroundHeight * ManaHeight * 1.2f)),
                MinimumX = minimumX,
                MaximumX = maximumX,
                HealthTop = Math.Min(1f, healthTop),
                StaminaBottom = Math.Max(0f, staminaBottom),
                ManaVisibleTop = Math.Min(ManaTop, manaTop),
                ManaVisibleBottom = Math.Max(ManaBottom, manaBottom),
                TopGap = Math.Max(0.02f, healthBottom - manaTop),
                BottomGap = Math.Max(0.02f, Math.Max(ManaBottom, manaBottom) - staminaTop)
            };
            result.Foreground = new byte[result.Width * result.Height * 4];
            result.Background = new byte[result.Foreground.Length];
            int visible = 0;
            for (int y = 0; y < result.Height; y++)
            {
                float v = ManaBottom + (y + 0.5f) / result.Height * ManaHeight;
                for (int x = 0; x < result.Width; x++)
                {
                    float u = minimumX + (x + 0.5f) / result.Width * (maximumX - minimumX);
                    int offset = (y * result.Width + x) * 4;
                    byte red = Sample(foreground, foregroundWidth, foregroundHeight, u * 1.2f - 0.08f, v * 1.2f - 0.1f, 0);
                    byte green = Sample(foreground, foregroundWidth, foregroundHeight, u * 1.2f - 0.08f, v * 1.2f - 0.1f, 1);
                    byte blue = Sample(foreground, foregroundWidth, foregroundHeight, u * 1.2f - 0.08f, v * 1.2f - 0.1f, 2);
                    byte alpha = Sample(foreground, foregroundWidth, foregroundHeight, u * 1.2f - 0.08f, v * 1.2f - 0.1f, 3);
                    byte intensity = Math.Max(red, Math.Max(green, blue));
                    // The current atlas is already mana-blue. Removing hue
                    // alone leaves its dark RGB baked into the white artwork.
                    // Lift that detail for a single-tinted fill; keep the empty
                    // track at its original dark intensity.
                    byte whiteDetail = (byte)Math.Min(255, intensity * 2);
                    result.Foreground[offset] = whiteDetail;
                    result.Foreground[offset + 1] = whiteDetail;
                    result.Foreground[offset + 2] = whiteDetail;
                    result.Foreground[offset + 3] = alpha;
                    if (alpha > 8) visible++;

                    // The combined background spans several rows. Constrain its
                    // soft opacity to the mana silhouette so empty threat cannot
                    // recreate the broad rectangular strip from the fallback.
                    byte backgroundAlpha = Sample(background, backgroundWidth, backgroundHeight, u, v, 3);
                    byte emptyIntensity = (byte)Math.Round(intensity * 0.16f);
                    result.Background[offset] = emptyIntensity;
                    result.Background[offset + 1] = emptyIntensity;
                    result.Background[offset + 2] = emptyIntensity;
                    result.Background[offset + 3] = (byte)((alpha * backgroundAlpha + 127) / 255);
                }
            }
            if (visible < result.Width)
            {
                throw new ArgumentException("the extracted mana artwork is empty or incompatible");
            }
            return result;
        }

        internal static float CenterY(ThreatMeterArtworkData artwork, bool below)
        {
            // Both-axis mirroring moves the mana band's unused top rows below
            // the visible threat shape. Place its visible edge, not its quad.
            return below
                ? artwork.StaminaBottom - artwork.BottomGap
                    - HeightScale * (ManaHeight * 0.5f - (artwork.ManaVisibleBottom - ManaBottom))
                : artwork.HealthTop + artwork.TopGap
                    + HeightScale * (ManaHeight * 0.5f - (ManaTop - artwork.ManaVisibleTop));
        }

        private static void ValidateBuffer(byte[] pixels, int width, int height)
        {
            if (width < 1 || height < 1 || width > 2048 || height > 2048
                || pixels == null || pixels.Length != width * height * 4)
            {
                throw new ArgumentException("the native resource texture dimensions or RGBA data are invalid");
            }
        }

        private static byte Sample(byte[] pixels, int width, int height, float u, float v, int channel)
        {
            float x = Math.Max(0f, Math.Min(width - 1f, u * width - 0.5f));
            float y = Math.Max(0f, Math.Min(height - 1f, v * height - 0.5f));
            int left = (int)x;
            int bottom = (int)y;
            int right = Math.Min(width - 1, left + 1);
            int top = Math.Min(height - 1, bottom + 1);
            float horizontal = x - left;
            float vertical = y - bottom;
            float a = pixels[(bottom * width + left) * 4 + channel];
            float b = pixels[(bottom * width + right) * 4 + channel];
            float c = pixels[(top * width + left) * 4 + channel];
            float d = pixels[(top * width + right) * 4 + channel];
            return (byte)Math.Round((a + (b - a) * horizontal) * (1f - vertical)
                + (c + (d - c) * horizontal) * vertical);
        }
    }
}
