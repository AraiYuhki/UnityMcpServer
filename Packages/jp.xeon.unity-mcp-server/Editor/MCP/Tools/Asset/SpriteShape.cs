using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// 単純な図形の符号付き距離（内側が負、ピクセル単位）。
    /// </summary>
    public sealed class SpriteShape
    {
        private readonly string kind;
        private readonly Vector2 half;
        private readonly float radius;
        private readonly List<Vector2> polygon;

        private SpriteShape(string kind, Vector2 half, float radius, List<Vector2> polygon)
        {
            this.kind = kind;
            this.half = half;
            this.radius = radius;
            this.polygon = polygon;
        }

        /// <summary>
        /// points は 0..1 の正規化座標（左下原点）
        /// </summary>
        public static SpriteShape Create(string kind, int width, int height, float cornerRadius, int sides, IList<Vector2> points)
        {
            var half = new Vector2(width, height) / 2f;
            switch (kind)
            {
                case "rectangle":
                case "ellipse":
                    return new SpriteShape(kind, half, Mathf.Min(cornerRadius, Mathf.Min(half.x, half.y)), null);
                case "polygon":
                    return new SpriteShape(kind, half, 0f, Scale(points ?? RegularPolygon(sides, 1f), half));
                case "star":
                    return new SpriteShape("polygon", half, 0f, Scale(Star(Math.Max(sides, 3)), half));
                default:
                    throw new InvalidOperationException($"Unknown shape '{kind}'. Use rectangle, ellipse, polygon or star.");
            }
        }

        /// <summary>ピクセル中心 (x, y) の距離。左下原点。</summary>
        public float Distance(float x, float y)
        {
            var p = new Vector2(x, y) - half;
            switch (kind)
            {
                case "rectangle":
                    return RoundedBox(p);
                case "ellipse":
                    return Ellipse(p);
                default:
                    return Polygon(p);
            }
        }

        private float RoundedBox(Vector2 p)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + Vector2.one * radius;
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        // 楕円の距離の近似。円では正確
        private float Ellipse(Vector2 p)
        {
            var scaled = new Vector2(p.x / half.x, p.y / half.y);
            return (scaled.magnitude - 1f) * Mathf.Min(half.x, half.y);
        }

        private float Polygon(Vector2 p)
        {
            var distance = float.MaxValue;
            var inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                var a = polygon[j];
                var b = polygon[i];
                distance = Mathf.Min(distance, SegmentDistance(p, a, b));
                if ((b.y > p.y) != (a.y > p.y) && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x)
                {
                    inside = !inside;
                }
            }

            return inside ? -distance : distance;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        private static List<Vector2> RegularPolygon(int sides, float scale)
        {
            if (sides < 3)
            {
                throw new InvalidOperationException("polygon needs sides >= 3 or points.");
            }

            var result = new List<Vector2>();
            for (var i = 0; i < sides; i++)
            {
                // 頂点を真上に置く
                var angle = Mathf.PI / 2f + i * 2f * Mathf.PI / sides;
                result.Add(new Vector2(0.5f + Mathf.Cos(angle) * 0.5f * scale, 0.5f + Mathf.Sin(angle) * 0.5f * scale));
            }

            return result;
        }

        private static List<Vector2> Star(int points)
        {
            var outer = RegularPolygon(points, 1f);
            var result = new List<Vector2>();
            for (var i = 0; i < points; i++)
            {
                var angle = Mathf.PI / 2f + (i + 0.5f) * 2f * Mathf.PI / points;
                result.Add(outer[i]);
                result.Add(new Vector2(0.5f + Mathf.Cos(angle) * 0.2f, 0.5f + Mathf.Sin(angle) * 0.2f));
            }

            return result;
        }

        private static List<Vector2> Scale(IList<Vector2> normalized, Vector2 half)
        {
            var result = new List<Vector2>();
            foreach (var point in normalized)
            {
                result.Add(new Vector2((point.x - 0.5f) * 2f * half.x, (point.y - 0.5f) * 2f * half.y));
            }

            return result;
        }
    }
}
