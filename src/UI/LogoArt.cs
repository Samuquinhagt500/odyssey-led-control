using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace OdysseyLed.UI
{
// Desenho do simbolo hexagonal do Odyssey (usado no app, no instalador e no icone).
static class LogoArt
{
    // Vertices normalizados do hexagono externo (0..1).
    private static readonly float[,] HexNorm = new float[,]
    {
        { 0.000f, 0.719f },
        { 0.296f, 0.005f },
        { 0.722f, 0.005f },
        { 0.994f, 0.220f },
        { 0.708f, 0.951f },
        { 0.291f, 0.992f }
    };

    // Barra diagonal interna (normalizada).
    private const float BarX0 = 0.638f, BarY0 = 0.035f;
    private const float BarX1 = 0.332f, BarY1 = 0.930f;

    public static PointF[] GetPoints(RectangleF rect, float strokeWidth)
    {
        RectangleF r = rect;
        float inset = strokeWidth * 0.5f;
        r.Inflate(-inset, -inset);
        PointF[] pts = new PointF[6];
        for (int i = 0; i < 6; i++)
        {
            pts[i] = new PointF(
                r.X + HexNorm[i, 0] * r.Width,
                r.Y + HexNorm[i, 1] * r.Height);
        }
        return pts;
    }

    public static void GetBar(RectangleF rect, float strokeWidth, out PointF a, out PointF b)
    {
        RectangleF r = rect;
        float inset = strokeWidth * 0.5f;
        r.Inflate(-inset, -inset);
        a = new PointF(r.X + BarX0 * r.Width, r.Y + BarY0 * r.Height);
        b = new PointF(r.X + BarX1 * r.Width, r.Y + BarY1 * r.Height);
    }

    public static void Draw(Graphics g, RectangleF rect, bool on, bool hover, float glowPulse)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float w = rect.Width * 0.086f;

        if (on)
        {
            // Halo vermelho (varias camadas translucidas)
            float pulse = 0.55f + 0.45f * glowPulse;
            for (int i = 9; i >= 1; i--)
            {
                int alpha = (int)(2.0f + i * 1.6f * pulse);
                if (alpha > 26) alpha = 26;
                using (Pen glow = MakePen(Color.FromArgb(alpha, 255, 36, 30), w + i * 6f))
                    StrokeShape(g, glow, rect, w);
            }
        }

        // Sombra suave
        using (Pen shadow = MakePen(Color.FromArgb(90, 0, 0, 0), w + 5f))
        {
            RectangleF sr = rect;
            sr.Offset(0, 4f);
            StrokeShape(g, shadow, sr, w);
        }

        Color c1, c2, c3;
        if (on)
        {
            c1 = Color.FromArgb(244, 166, 166);
            c2 = Color.FromArgb(224, 52, 44);
            c3 = Color.FromArgb(106, 4, 4);
            if (hover) { c1 = Brighten(c1, 12); c2 = Brighten(c2, 10); }
        }
        else
        {
            c1 = Color.FromArgb(96, 100, 110);
            c2 = Color.FromArgb(58, 62, 70);
            c3 = Color.FromArgb(26, 28, 33);
            if (hover) { c1 = Brighten(c1, 22); c2 = Brighten(c2, 18); }
        }

        using (LinearGradientBrush brush = new LinearGradientBrush(rect, c1, c3, 45f))
        {
            ColorBlend blend = new ColorBlend();
            blend.Colors = new Color[] { c1, c2, c3 };
            blend.Positions = new float[] { 0f, 0.52f, 1f };
            brush.InterpolationColors = blend;

            using (Pen pen = MakePen(brush, w))
                StrokeShape(g, pen, rect, w);
        }
    }

    private static Pen MakePen(Color color, float width)
    {
        Pen p = new Pen(color, width);
        p.LineJoin = LineJoin.Round;
        p.StartCap = LineCap.Round;
        p.EndCap = LineCap.Round;
        return p;
    }

    private static Pen MakePen(Brush brush, float width)
    {
        Pen p = new Pen(brush, width);
        p.LineJoin = LineJoin.Round;
        p.StartCap = LineCap.Round;
        p.EndCap = LineCap.Round;
        return p;
    }

    private static void StrokeShape(Graphics g, Pen pen, RectangleF rect, float w)
    {
        PointF[] pts = GetPoints(rect, w);
        PointF a, b;
        GetBar(rect, w, out a, out b);
        g.DrawPolygon(pen, pts);
        g.DrawLine(pen, a, b);
    }

    private static Color Brighten(Color c, int delta)
    {
        return Color.FromArgb(
            Math.Min(255, c.R + delta),
            Math.Min(255, c.G + delta),
            Math.Min(255, c.B + delta));
    }
}
}
