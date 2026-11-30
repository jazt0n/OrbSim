using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal static class DrawPrimitives
{
    public static void DrawLine(SpriteBatch spriteBatch, Texture2D pixel, Vector2 a, Vector2 b, Color color, float thickness)
    {
        Vector2 delta = b - a;
        float length = delta.Length();
        if (length < 1e-4f)
            return;

        float angle = MathF.Atan2(delta.Y, delta.X);
        spriteBatch.Draw(
            pixel,
            a,
            null,
            color,
            angle,
            new Vector2(0f, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0f);
    }

    public static void DrawFilledCircle(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Vector2 center,
        float radius,
        Color color)
    {
        if (radius < 1f)
            return;

        int rInt = (int)MathF.Ceiling(radius);
        float rSq = radius * radius;
        for (int dy = -rInt; dy <= rInt; dy++)
        {
            float dxSq = rSq - dy * dy;
            if (dxSq <= 0f)
                continue;

            int halfW = (int)MathF.Floor(MathF.Sqrt(dxSq));
            if (halfW <= 0)
                continue;

            spriteBatch.Draw(
                pixel,
                new Rectangle((int)center.X - halfW, (int)center.Y + dy, halfW * 2, 1),
                color);
        }
    }

    public static void DrawCircleOutline(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Vector2 center,
        float radius,
        int segments,
        Color color,
        float thickness)
    {
        if (radius < 1f)
            return;

        float step = MathF.PI * 2f / segments;
        Vector2 prev = center + new Vector2(radius, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * step;
            Vector2 next = center + new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
            DrawLine(spriteBatch, pixel, prev, next, color, thickness);
            prev = next;
        }
    }

    public static void DrawArrow(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Vector2 from,
        Vector2 to,
        Color color,
        float thickness,
        float headSize)
    {
        Vector2 delta = to - from;
        float len = delta.Length();
        if (len < 1e-3f)
            return;

        Vector2 dir = delta / len;
        Vector2 perp = new(-dir.Y, dir.X);
        DrawLine(spriteBatch, pixel, from, to, color, thickness);
        DrawLine(spriteBatch, pixel, to, to - dir * headSize + perp * (headSize * 0.55f), color, thickness);
        DrawLine(spriteBatch, pixel, to, to - dir * headSize - perp * (headSize * 0.55f), color, thickness);
    }

    public static void DrawRectOutline(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle rect,
        Color color,
        float thickness)
    {
        Vector2 tl = new(rect.Left, rect.Top);
        Vector2 tr = new(rect.Right, rect.Top);
        Vector2 br = new(rect.Right, rect.Bottom);
        Vector2 bl = new(rect.Left, rect.Bottom);
        DrawLine(spriteBatch, pixel, tl, tr, color, thickness);
        DrawLine(spriteBatch, pixel, tr, br, color, thickness);
        DrawLine(spriteBatch, pixel, br, bl, color, thickness);
        DrawLine(spriteBatch, pixel, bl, tl, color, thickness);
    }
}
