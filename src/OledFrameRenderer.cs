using System.Globalization;

namespace OledStats;

public static class OledFrameRenderer
{
    private const int Width = 128;
    private const int Height = 64;
    private static readonly IReadOnlyDictionary<char, string[]> Glyphs = CreateGlyphs();

    public static byte[] Render(SystemStats stats, ClockStatus? clockStatus, string clockName, int rotation)
    {
        if (rotation is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(nameof(rotation), "Rotation must be 1 or 2.");
        }

        var pixels = new bool[Width * Height];

        DrawWifi(pixels, 1, 0);
        DrawCpu(pixels, 1, 16);
        DrawTemperature(pixels, 111, 16);
        DrawClockStatus(pixels, 1, 48, clockStatus?.IsRunning);

        DrawText(pixels, 22, 1, stats.IpAddress);
        DrawText(pixels, 22, 17, FormattableString.Invariant($"{stats.CpuPercent:F0}%"));
        DrawTextRight(pixels, 107, 17,
            FormattableString.Invariant($"{stats.TemperatureCelsius:F1}°C"));
        var stopReason = FormatStopReason(clockStatus);
        if (stopReason is not null)
        {
            DrawText(pixels, 1, 33, FitReasonToRow(stopReason));
        }

        DrawText(pixels, 22, 49, clockStatus?.Time ?? "--:--");
        DrawTextRight(pixels, 127, 49, FormatClockName(clockName));

        var frame = new byte[Width * Height / 8];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var sourceX = rotation == 2 ? Width - 1 - x : x;
                var sourceY = rotation == 2 ? Height - 1 - y : y;
                if (pixels[sourceY * Width + sourceX])
                {
                    frame[(y / 8) * Width + x] |= (byte)(1 << (y % 8));
                }
            }
        }

        return frame;
    }

    private static void DrawText(bool[] pixels, int x, int y, string text)
    {
        foreach (var character in text)
        {
            var glyph = GetGlyph(character);
            for (var row = 0; row < glyph.Length; row++)
            {
                for (var column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] == '1')
                    {
                        var pixelY = y + row * 2;
                        SetPixel(pixels, x + column, pixelY);
                        SetPixel(pixels, x + column, pixelY + 1);
                    }
                }
            }

            x += 6;
        }
    }

    private static void DrawTextRight(bool[] pixels, int right, int y, string text) =>
        DrawText(pixels, right - Math.Max(0, text.Length * 6 - 1), y, text);

    private static string FormatClockName(string clockName) =>
        clockName.Length <= 10 ? clockName : $"{clockName[..7]}...";

    private static string? FormatStopReason(ClockStatus? clockStatus)
    {
        if (clockStatus is not { IsRunning: false } ||
            string.IsNullOrWhiteSpace(clockStatus.StoppingReason) ||
            string.Equals(clockStatus.StoppingReason, "SelectStopReason", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return clockStatus.StoppingReason switch
        {
            "CoffeBreak" => "Coffee Break",
            "LocoNetError" => "LocoNet Error",
            _ => SplitPascalCase(clockStatus.StoppingReason)
        };
    }

    private static string FitReasonToRow(string reason) =>
        reason.Length <= 21 ? reason : $"{reason[..18]}...";

    private static string SplitPascalCase(string value)
    {
        var result = new System.Text.StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            if (index > 0 && char.IsUpper(value[index]) && !char.IsUpper(value[index - 1]))
            {
                result.Append(' ');
            }

            result.Append(value[index]);
        }

        return result.ToString();
    }

    private static void DrawWifi(bool[] pixels, int x, int y)
    {
        DrawLine(pixels, x + 1, y + 6, x + 7, y + 1);
        DrawLine(pixels, x + 7, y + 1, x + 13, y + 6);
        DrawLine(pixels, x + 4, y + 9, x + 7, y + 6);
        DrawLine(pixels, x + 7, y + 6, x + 10, y + 9);
        SetPixel(pixels, x + 7, y + 13);
    }

    private static void DrawCpu(bool[] pixels, int x, int y)
    {
        DrawRectangle(pixels, x + 4, y + 4, 9, 9);
        for (var offset = 0; offset < 3; offset++)
        {
            var pin = x + 5 + offset * 3;
            DrawLine(pixels, pin, y + 1, pin, y + 3);
            DrawLine(pixels, pin, y + 13, pin, y + 15);
            DrawLine(pixels, x + 1, y + 5 + offset * 3, x + 3, y + 5 + offset * 3);
            DrawLine(pixels, x + 13, y + 5 + offset * 3, x + 15, y + 5 + offset * 3);
        }

        DrawRectangle(pixels, x + 7, y + 7, 3, 3);
    }

    private static void DrawTemperature(bool[] pixels, int x, int y)
    {
        DrawRectangle(pixels, x + 6, y + 1, 5, 11);
        DrawLine(pixels, x + 7, y + 3, x + 7, y + 10);
        DrawCircle(pixels, x + 8, y + 12, 3);
        SetPixel(pixels, x + 8, y + 8);
    }

    private static void DrawClockStatus(bool[] pixels, int x, int y, bool? isRunning)
    {
        if (isRunning == true)
        {
            for (var row = 0; row < 13; row++)
            {
                var halfWidth = row <= 6 ? row : 12 - row;
                for (var column = 0; column <= halfWidth; column++)
                {
                    SetPixel(pixels, x + 2 + column, y + 1 + row);
                }
            }

            return;
        }

        if (isRunning == false)
        {
            for (var row = 0; row < 10; row++)
            {
                for (var column = 0; column < 10; column++)
                {
                    SetPixel(pixels, x + 3 + column, y + 3 + row);
                }
            }

            return;
        }

        DrawCircle(pixels, x + 8, y + 8, 7);
        DrawText(pixels, x + 5, y + 1, "?");
    }

    private static void DrawRectangle(bool[] pixels, int x, int y, int width, int height)
    {
        DrawLine(pixels, x, y, x + width - 1, y);
        DrawLine(pixels, x, y, x, y + height - 1);
        DrawLine(pixels, x + width - 1, y, x + width - 1, y + height - 1);
        DrawLine(pixels, x, y + height - 1, x + width - 1, y + height - 1);
    }

    private static void DrawCircle(bool[] pixels, int centerX, int centerY, int radius)
    {
        var x = radius;
        var y = 0;
        var error = 1 - radius;
        while (x >= y)
        {
            SetPixel(pixels, centerX + x, centerY + y);
            SetPixel(pixels, centerX + y, centerY + x);
            SetPixel(pixels, centerX - y, centerY + x);
            SetPixel(pixels, centerX - x, centerY + y);
            SetPixel(pixels, centerX - x, centerY - y);
            SetPixel(pixels, centerX - y, centerY - x);
            SetPixel(pixels, centerX + y, centerY - x);
            SetPixel(pixels, centerX + x, centerY - y);
            y++;
            if (error < 0)
            {
                error += 2 * y + 1;
            }
            else
            {
                x--;
                error += 2 * (y - x) + 1;
            }
        }
    }

    private static void DrawLine(bool[] pixels, int x0, int y0, int x1, int y1)
    {
        var deltaX = Math.Abs(x1 - x0);
        var stepX = x0 < x1 ? 1 : -1;
        var deltaY = -Math.Abs(y1 - y0);
        var stepY = y0 < y1 ? 1 : -1;
        var error = deltaX + deltaY;

        while (true)
        {
            SetPixel(pixels, x0, y0);
            if (x0 == x1 && y0 == y1)
            {
                return;
            }

            var twiceError = 2 * error;
            if (twiceError >= deltaY)
            {
                error += deltaY;
                x0 += stepX;
            }

            if (twiceError <= deltaX)
            {
                error += deltaX;
                y0 += stepY;
            }
        }
    }

    private static void SetPixel(bool[] pixels, int x, int y)
    {
        if ((uint)x < Width && (uint)y < Height)
        {
            pixels[y * Width + x] = true;
        }
    }

    private static string[] GetGlyph(char character)
    {
        if (Glyphs.TryGetValue(character, out var glyph))
        {
            return glyph;
        }

        if (Glyphs.TryGetValue(char.ToUpperInvariant(character), out glyph))
        {
            return glyph;
        }

        return Glyphs['?'];
    }

    private static IReadOnlyDictionary<char, string[]> CreateGlyphs()
    {
        var glyphs = new Dictionary<char, string[]>();
        Add(glyphs, '0', "01110", "10001", "10011", "10101", "11001", "10001", "01110");
        Add(glyphs, '1', "00100", "01100", "00100", "00100", "00100", "00100", "01110");
        Add(glyphs, '2', "01110", "10001", "00001", "00010", "00100", "01000", "11111");
        Add(glyphs, '3', "11110", "00001", "00001", "01110", "00001", "00001", "11110");
        Add(glyphs, '4', "00010", "00110", "01010", "10010", "11111", "00010", "00010");
        Add(glyphs, '5', "11111", "10000", "10000", "11110", "00001", "00001", "11110");
        Add(glyphs, '6', "01110", "10000", "10000", "11110", "10001", "10001", "01110");
        Add(glyphs, '7', "11111", "00001", "00010", "00100", "01000", "01000", "01000");
        Add(glyphs, '8', "01110", "10001", "10001", "01110", "10001", "10001", "01110");
        Add(glyphs, '9', "01110", "10001", "10001", "01111", "00001", "00001", "01110");
        Add(glyphs, '.', "00000", "00000", "00000", "00000", "00000", "00110", "00110");
        Add(glyphs, '%', "11001", "11010", "00100", "01000", "10110", "00110", "00000");
        Add(glyphs, '/', "00001", "00010", "00010", "00100", "01000", "01000", "10000");
        Add(glyphs, ':', "00000", "00110", "00110", "00000", "00110", "00110", "00000");
        Add(glyphs, '°', "00110", "01001", "01001", "00110", "00000", "00000", "00000");
        Add(glyphs, 'A', "01110", "10001", "10001", "11111", "10001", "10001", "10001");
        Add(glyphs, 'B', "11110", "10001", "10001", "11110", "10001", "10001", "11110");
        Add(glyphs, 'C', "01110", "10001", "10000", "10000", "10000", "10001", "01110");
        Add(glyphs, 'D', "11110", "10001", "10001", "10001", "10001", "10001", "11110");
        Add(glyphs, 'E', "11111", "10000", "10000", "11110", "10000", "10000", "11111");
        Add(glyphs, 'F', "11111", "10000", "10000", "11110", "10000", "10000", "10000");
        Add(glyphs, 'G', "01110", "10001", "10000", "10111", "10001", "10001", "01110");
        Add(glyphs, 'H', "10001", "10001", "10001", "11111", "10001", "10001", "10001");
        Add(glyphs, 'I', "01110", "00100", "00100", "00100", "00100", "00100", "01110");
        Add(glyphs, 'J', "00111", "00010", "00010", "00010", "10010", "10010", "01100");
        Add(glyphs, 'K', "10001", "10010", "10100", "11000", "10100", "10010", "10001");
        Add(glyphs, 'L', "10000", "10000", "10000", "10000", "10000", "10000", "11111");
        Add(glyphs, 'M', "10001", "11011", "10101", "10101", "10001", "10001", "10001");
        Add(glyphs, 'N', "10001", "11001", "10101", "10011", "10001", "10001", "10001");
        Add(glyphs, 'O', "01110", "10001", "10001", "10001", "10001", "10001", "01110");
        Add(glyphs, 'P', "11110", "10001", "10001", "11110", "10000", "10000", "10000");
        Add(glyphs, 'Q', "01110", "10001", "10001", "10001", "10101", "10010", "01101");
        Add(glyphs, 'R', "11110", "10001", "10001", "11110", "10100", "10010", "10001");
        Add(glyphs, 'S', "01111", "10000", "10000", "01110", "00001", "00001", "11110");
        Add(glyphs, 'T', "11111", "00100", "00100", "00100", "00100", "00100", "00100");
        Add(glyphs, 'U', "10001", "10001", "10001", "10001", "10001", "10001", "01110");
        Add(glyphs, 'V', "10001", "10001", "10001", "10001", "10001", "01010", "00100");
        Add(glyphs, 'W', "10001", "10001", "10001", "10101", "10101", "10101", "01010");
        Add(glyphs, 'X', "10001", "10001", "01010", "00100", "01010", "10001", "10001");
        Add(glyphs, 'Y', "10001", "10001", "01010", "00100", "00100", "00100", "00100");
        Add(glyphs, 'Z', "11111", "00001", "00010", "00100", "01000", "10000", "11111");
        Add(glyphs, '-', "00000", "00000", "00000", "11111", "00000", "00000", "00000");
        Add(glyphs, '_', "00000", "00000", "00000", "00000", "00000", "00000", "11111");
        Add(glyphs, ' ', "00000", "00000", "00000", "00000", "00000", "00000", "00000");
        Add(glyphs, '?', "01110", "10001", "00001", "00010", "00100", "00000", "00100");
        return glyphs;
    }

    private static void Add(Dictionary<char, string[]> glyphs, char character, params string[] rows) =>
        glyphs.Add(character, rows);
}
