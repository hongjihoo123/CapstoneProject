using UnityEngine;

namespace HJH.EditorTools
{
    public static class CrystalSprites
    {
        public static readonly Color Cry = new(0.373f, 0.718f, 1f, 1f);
        public static readonly Color Cry2 = new(0.624f, 0.878f, 1f, 1f);
        public static readonly Color Navy = new(0.04f, 0.08f, 0.16f, 1f);

        public readonly struct Corner
        {
            public readonly bool Scoop;
            public readonly float Size;
            public Corner(bool scoop, float size) { Scoop = scoop; Size = size; }
        }

        public static Corner R(float s) => new(false, s);
        public static Corner K(float s) => new(true, s);

        // y 는 위쪽이 큰 값 (텍스처 좌표)
        public static float ShapeSdf(float x, float y, float w, float h, Corner tl, Corner tr, Corner br, Corner bl)
        {
            float cx = x - w * 0.5f, cy = y - h * 0.5f;
            Corner c = cx < 0f ? (cy > 0f ? tl : bl) : (cy > 0f ? tr : br);
            float r = c.Scoop ? 0f : c.Size;
            float qx = Mathf.Abs(cx) - w * 0.5f + r, qy = Mathf.Abs(cy) - h * 0.5f + r;
            float d = Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - r;
            foreach (var (corner, px, py) in new[] { (tl, 0f, h), (tr, w, h), (br, w, 0f), (bl, 0f, 0f) })
                if (corner.Scoop)
                    d = Mathf.Max(d, corner.Size - Vector2.Distance(new Vector2(x, y), new Vector2(px, py)));
            return d;
        }

        public static Color Over(Color under, Color over)
        {
            float a = over.a + under.a * (1f - over.a);
            if (a <= 0f)
                return Color.clear;
            Color c = (over * over.a + under * under.a * (1f - over.a)) / a;
            c.a = a;
            return c;
        }

        private static float Cov(float d) => Mathf.Clamp01(0.5f - d);

        public static Color Panel(int xi, int yi, int w, int h, Corner tl, Corner tr, Corner br, Corner bl)
        {
            float x = xi + 0.5f, y = yi + 0.5f;
            float d = ShapeSdf(x, y, w, h, tl, tr, br, bl);
            if (d > 0.5f)
                return Color.clear;

            float diag = Mathf.Clamp01((x / w) * 0.5f + (1f - y / h) * 0.5f);
            Color fill = Color.Lerp(new Color(0.08f, 0.17f, 0.32f, 0.86f), new Color(0.02f, 0.04f, 0.09f, 0.82f), Mathf.Clamp01(diag * 1.3f));
            float glow = Mathf.Exp(Mathf.Min(d, 0f) / 5f);
            fill.a = Mathf.Min(1f, fill.a + 0.10f * glow);
            Color c = new(Cry.r, Cry.g, Cry.b, fill.a);
            c = Color.Lerp(new Color(fill.r, fill.g, fill.b, fill.a), new Color(0.2f, 0.45f, 0.8f, fill.a), glow * 0.6f);
            c.a = fill.a;

            float edge = -d;
            float bright = 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(diag * Mathf.PI * 1.0f));
            Color line = Color.Lerp(new Color(Cry.r, Cry.g, Cry.b, 0.55f), new Color(Cry2.r, Cry2.g, Cry2.b, 0.95f), bright);
            float strokeA = Mathf.Clamp01(1.8f - edge) * Mathf.Clamp01(edge + 0.5f);
            c = Over(c, new Color(line.r, line.g, line.b, line.a * strokeA));
            float inner = Mathf.Clamp01(1f - Mathf.Abs(edge - 5f) / 1.2f) * 0.18f;
            c = Over(c, new Color(Cry.r, Cry.g, Cry.b, inner));
            c.a *= Cov(d);
            return c;
        }

        // 사선으로 눕힌 둥근 막대 (체력바)
        private static float BarSdf(float x, float y, float w, float h, float shear, float inset)
        {
            float sx = x - shear * (y - h * 0.5f);
            float cx = sx - w * 0.5f - shear * 0f, cy = y - h * 0.5f;
            float hw = w * 0.5f - inset - Mathf.Abs(shear) * h * 0.5f, hh = h * 0.5f - inset;
            float r = hh * 0.9f;
            float qx = Mathf.Abs(cx) - hw + r, qy = Mathf.Abs(cy) - hh + r;
            return Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - r;
        }

        public static Color HpBack(int xi, int yi, int w, int h)
        {
            float d = BarSdf(xi + 0.5f, yi + 0.5f, w, h, 0.22f, 1f);
            return new Color(0.03f, 0.06f, 0.11f, 0.82f * Cov(d));
        }

        public static Color HpFrame(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f, y = yi + 0.5f;
            float d = BarSdf(x, y, w, h, 0.22f, 1f);
            float edge = -d;
            float t = x / w;
            Color line = Color.Lerp(new Color(0.8f, 0.95f, 1f, 0.95f), new Color(Cry2.r, Cry2.g, Cry2.b, 0.95f), t);
            float a = Mathf.Clamp01(2.2f - edge) * Mathf.Clamp01(edge + 0.5f);
            Color c = new(line.r, line.g, line.b, line.a * a);
            float glow = Mathf.Exp(-Mathf.Abs(d) / 3f) * 0.18f * (d > 0f ? 1f : 0f);
            return Over(new Color(Cry.r, Cry.g, Cry.b, glow), c);
        }

        public static Color HpFill(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f, y = yi + 0.5f;
            float d = BarSdf(x, y, w, h, 0.22f, 3f);
            if (d > 0.5f)
                return Color.clear;
            const float sz = 20f;
            float fx = (x + y * 0.5f) / sz, fy = y / (sz * 0.9f);
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            int tri = (fx - ix) + (fy - iy) > 1f ? 1 : 0;
            float rnd = Hash(ix * 3 + tri, iy);
            float tone = 0.74f + 0.26f * rnd;
            tone *= Mathf.Lerp(0.78f, 1f, x / w);
            if (y > h - 7f)
                tone = Mathf.Min(1.15f, tone + 0.22f);
            else if (y < 5f)
                tone *= 0.82f;
            float tick = Mathf.Abs(Mathf.Repeat(x - 0.22f * (y - h * 0.5f) + 22f, 44f) - 22f);
            if (tick < 1f)
                tone *= 0.55f;
            return new Color(Mathf.Min(1f, tone), Mathf.Min(1f, tone), Mathf.Min(1f, tone), Cov(d));
        }

        public static Color FacetTile(int xi, int yi, int size, int cell)
        {
            int n = size / cell;
            float x = xi + 0.5f, y = yi + 0.5f;
            int ci = Mathf.FloorToInt(x / cell), cj = Mathf.FloorToInt(y / cell);
            Vector2 P(int i, int j) => new(i * cell + (Hash(Mod(i, n), Mod(j, n)) - 0.5f) * cell * 0.7f,
                j * cell + (Hash(Mod(i, n) + 41, Mod(j, n) + 17) - 0.5f) * cell * 0.7f);
            Color[] tones =
            {
                new(0.18f, 0.50f, 0.82f), new(0.37f, 0.72f, 1f), new(0.62f, 0.88f, 1f),
                new(0.07f, 0.23f, 0.45f), new(0.04f, 0.16f, 0.31f)
            };
            Vector2 p = new(x, y);
            for (int j = cj - 1; j <= cj + 1; j++)
            for (int i = ci - 1; i <= ci + 1; i++)
            {
                Vector2 a = P(i, j), b = P(i + 1, j), c = P(i, j + 1), d = P(i + 1, j + 1);
                for (int k = 0; k < 2; k++)
                {
                    Vector2 t0 = k == 0 ? a : b, t1 = k == 0 ? b : d, t2 = k == 0 ? c : c;
                    if (k == 1) { t0 = b; t1 = d; t2 = c; }
                    float area = (t1.x - t0.x) * (t2.y - t0.y) - (t2.x - t0.x) * (t1.y - t0.y);
                    float w0 = ((t1.x - p.x) * (t2.y - p.y) - (t2.x - p.x) * (t1.y - p.y)) / area;
                    float w1 = ((t2.x - p.x) * (t0.y - p.y) - (t0.x - p.x) * (t2.y - p.y)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f)
                        continue;
                    int id = Mod(i, n) * 7 + Mod(j, n) * 131 + k * 977;
                    float tone = Hash(id, 5), shade = Hash(id, 9);
                    Color col = tones[Mathf.Min(4, (int)(tone * 5f))];
                    float alpha = 0.03f + shade * 0.09f;
                    float e0 = w0 * Mathf.Abs(area) / Vector2.Distance(t1, t2);
                    float e1 = w1 * Mathf.Abs(area) / Vector2.Distance(t2, t0);
                    float e2 = w2 * Mathf.Abs(area) / Vector2.Distance(t0, t1);
                    float edge = Mathf.Min(e0, Mathf.Min(e1, e2));
                    Color res = new(col.r, col.g, col.b, alpha);
                    float line = Mathf.Clamp01(1f - edge) * 0.08f;
                    return Over(res, new Color(Cry2.r, Cry2.g, Cry2.b, line));
                }
            }
            return Color.clear;
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;

        private static float Hash(int a, int b)
        {
            unchecked
            {
                int h = a * 374761393 + b * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        public static Color HpStars(int xi, int yi, int w, int h)
        {
            Vector2 p = new(xi + 0.5f, h - 1 - yi + 0.5f);
            Vector2[] pts = { new(40, 6), new(96, 14), new(150, 7), new(214, 15), new(280, 4), new(340, 12), new(410, 6) };
            float best = 99f;
            for (int i = 0; i < pts.Length - 1; i++)
                best = Mathf.Min(best, SegDist(p, pts[i], pts[i + 1]));
            Color c = new(Cry2.r, Cry2.g, Cry2.b, 0.34f * Mathf.Clamp01(1.2f - best));
            for (int i = 0; i < pts.Length; i++)
            {
                float r = i % 3 == 0 ? 2.6f : 1.7f;
                c = Over(c, new Color(0.85f, 0.95f, 1f, 0.95f * Mathf.Clamp01(r - Vector2.Distance(p, pts[i]) + 0.5f)));
            }
            return c;
        }

        private static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float s1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float s2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float s3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            bool neg = s1 < 0 || s2 < 0 || s3 < 0, pos = s1 > 0 || s2 > 0 || s3 > 0;
            return !(neg && pos);
        }

        private static Color Facets(Vector2 p, (Vector2, Vector2, Vector2, Color)[] tris)
        {
            foreach (var (a, b, c, col) in tris)
                if (InTri(p, a, b, c))
                    return col;
            return Color.clear;
        }

        private static Color Hx(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        // 체력 크리스탈 뱃지 (64x64)
        public static Color HpBadge(int xi, int yi, int w, int h)
        {
            Vector2 p = new(xi + 0.5f, h - 1 - yi + 0.5f);
            Vector2 mid = new(w / 2f, h / 2f);
            float d = Vector2.Distance(p, mid);
            Color c = new Color(0.03f, 0.06f, 0.11f, 0.92f * Mathf.Clamp01(w / 2f - 2f - d + 0.5f));
            c = Over(c, new Color(Cry2.r, Cry2.g, Cry2.b, 0.95f * Mathf.Clamp01(1.5f - Mathf.Abs(d - (w / 2f - 2.5f)))));
            float dash = Mathf.Repeat(Mathf.Atan2(p.y - mid.y, p.x - mid.x) * 8f, 1f) < 0.55f ? 1f : 0f;
            c = Over(c, new Color(0.37f, 0.72f, 1f, 0.55f * dash * Mathf.Clamp01(1.2f - Mathf.Abs(d - (w / 2f - 7f)))));
            float s = w / 60f;
            Vector2 T = new Vector2(30, 12) * s, Rr = new Vector2(44, 26) * s, B = new Vector2(30, 49) * s, L = new Vector2(16, 26) * s, M = new Vector2(30, 30) * s;
            Color g = Facets(p, new[]
            {
                (T, Rr, M, Hx("#d6f0ff")), (M, Rr, B, Hx("#1f5a9c")), (T, L, M, Hx("#8cd0ff")), (M, L, B, Hx("#2f7ccc")),
            });
            return Over(c, g);
        }

        public static Color MinimapRing(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f - w / 2f, y = yi + 0.5f - h / 2f;
            float rr = Mathf.Sqrt(x * x + y * y);
            float R = w / 2f;
            Color c = Color.clear;
            c = Over(c, new Color(0.03f, 0.06f, 0.11f, 0.9f * Mathf.Clamp01(R - 10f - rr + 0.5f)));
            foreach (float k in new[] { 0.33f, 0.66f })
                c = Over(c, new Color(Cry.r, Cry.g, Cry.b, 0.2f * Mathf.Clamp01(1.2f - Mathf.Abs(rr - R * k))));
            c = Over(c, new Color(Cry.r, Cry.g, Cry.b, 0.17f * Mathf.Clamp01(1.2f - Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)))) * (rr < R - 14f ? 1f : 0f));
            float diam = Mathf.Abs(x) + Mathf.Abs(y);
            c = Over(c, new Color(Cry.r, Cry.g, Cry.b, 0.7f * Mathf.Clamp01(1.6f - Mathf.Abs(diam - (R - 12f))) * (rr < R + 2f ? 1f : 0f)));
            float ang = Mathf.Atan2(y, x);
            bool dash = Mathf.Repeat(ang * 26f, 1f) < 0.35f;
            c = Over(c, new Color(Cry2.r, Cry2.g, Cry2.b, (dash ? 0.6f : 0.12f) * Mathf.Clamp01(1.4f - Mathf.Abs(rr - (R - 3f)))));
            c = Over(c, new Color(Cry2.r, Cry2.g, Cry2.b, 0.5f * Mathf.Clamp01(1.3f - Mathf.Abs(rr - (R - 1f)) * 0.8f)));
            // 위쪽 북쪽 표시
            if (InTri(new Vector2(x, y), new Vector2(0, R - 1), new Vector2(-6, R - 13), new Vector2(6, R - 13)))
                c = Over(c, new Color(Cry2.r, Cry2.g, Cry2.b, 1f));
            return c;
        }

        // 스킬 슬롯/콤보 칸 링: 흰색 위주, 면마다 밝기 달라서 크리스탈 느낌 (색은 코드에서 곱함)
        public static Color FacetRing(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f - w / 2f, y = yi + 0.5f - h / 2f;
            float rr = Mathf.Sqrt(x * x + y * y), R = w / 2f;
            float outer = Mathf.Clamp01(R - rr + 0.5f), inner = Mathf.Clamp01(rr - (R - 5.5f) + 0.5f);
            float ang = Mathf.Atan2(y, x);
            float sector = Mathf.Floor((ang + Mathf.PI) / (Mathf.PI / 4f));
            float tone = 0.62f + 0.38f * Hash((int)sector, 7);
            float ridge = Mathf.Abs(Mathf.Repeat((ang + Mathf.PI) / (Mathf.PI / 4f), 1f) - 0.5f) * 2f;
            tone = Mathf.Min(1f, tone + (ridge > 0.92f ? 0.25f : 0f));
            Color c = new(tone, tone, tone, outer * inner);
            float glow = Mathf.Clamp01(1f - Mathf.Abs(rr - (R - 11f)) / 1.2f) * 0.25f;
            c = Over(new Color(1f, 1f, 1f, glow * 0.6f), c);
            float shade = Mathf.Clamp01(R - 8f - rr + 0.5f) * 0f;
            return c;
        }


        private static float HexSdf(float x, float y, float r)
        {
            // 꼭짓점이 위아래로 뾰족한 육각형
            float px = Mathf.Abs(y), py = Mathf.Abs(x);
            var k = new Vector2(-0.866025404f, 0.5f);
            float dot = k.x * px + k.y * py;
            float m = 2f * Mathf.Min(dot, 0f);
            px -= m * k.x;
            py -= m * k.y;
            px -= Mathf.Clamp(px, -0.577350269f * r, 0.577350269f * r);
            py -= r;
            return new Vector2(px, py).magnitude * Mathf.Sign(py);
        }

        public static Color HexBack(int xi, int yi, int w, int h)
        {
            float d = HexSdf(xi + 0.5f - w / 2f, yi + 0.5f - h / 2f, w / 2f - 4f);
            float glow = Mathf.Exp(Mathf.Min(d, 0f) / 8f);
            return new Color(0.03f + 0.04f * glow, 0.07f + 0.08f * glow, 0.14f + 0.14f * glow, 0.9f * Cov(d));
        }

        public static Color HexRing(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f - w / 2f, y = yi + 0.5f - h / 2f;
            float d = HexSdf(x, y, w / 2f - 3f);
            float band = Mathf.Clamp01(3.2f - Mathf.Abs(d + 1.6f) * 1.6f);
            float ang = Mathf.Atan2(y, x);
            int sector = Mathf.FloorToInt((ang + Mathf.PI) / (Mathf.PI / 3f));
            float tone = 0.58f + 0.42f * Hash(sector, 3);
            Color c = new(tone, tone, tone, band);
            float outer = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / 5f) * (d > 0f ? 0.2f : 0f);
            c = Over(new Color(1f, 1f, 1f, outer), c);
            float inner = Mathf.Clamp01(1f - Mathf.Abs(d + 7f) / 1.1f) * 0.22f;
            return Over(new Color(1f, 1f, 1f, inner), c);
        }


        private static float RoundHex(float x, float y, float r, float c) => HexSdf(x, y, r - c) - c;

        public static Color SlotHexFrame(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f - w / 2f, y = yi + 0.5f - h / 2f;
            float d = RoundHex(x, y, w / 2f - 2f, 14f);
            float band = Mathf.Clamp01(3.4f - Mathf.Abs(d + 2.2f) * 1.5f);
            float ang = Mathf.Atan2(y, x);
            int sector = Mathf.FloorToInt((ang + Mathf.PI) / (Mathf.PI / 3f));
            float tone = 0.62f + 0.38f * Hash(sector, 11);
            Color c = new(tone, tone, tone, band);
            float outer = d > 0f ? Mathf.Clamp01(1f - d / 6f) * 0.22f : 0f;
            return Over(new Color(1f, 1f, 1f, outer), c);
        }

        public static Color SlotHexBack(int xi, int yi, int w, int h)
        {
            float d = RoundHex(xi + 0.5f - w / 2f, yi + 0.5f - h / 2f, w / 2f - 4f, 14f);
            return new Color(0.03f, 0.07f, 0.14f, 0.92f * Cov(d));
        }

        public static Color SlotHexWhite(int xi, int yi, int w, int h)
        {
            float d = RoundHex(xi + 0.5f - w / 2f, yi + 0.5f - h / 2f, w / 2f - 4f, 14f);
            return new Color(1f, 1f, 1f, Cov(d));
        }

        // 작은 라벨 칩: 모서리를 깎은 사각형
        public static Color Chip(int xi, int yi, int w, int h)
        {
            float x = xi + 0.5f, y = yi + 0.5f;
            float cut = 5f;
            float dx = Mathf.Min(x, w - x), dy = Mathf.Min(y, h - y);
            float edge = Mathf.Min(Mathf.Min(dx, dy), (dx + dy - cut) / 1.41421f);
            if (edge < 0f)
                return Color.clear;
            Color c = new(0.03f, 0.07f, 0.14f, 0.92f);
            return edge < 1.2f ? Over(c, new Color(Cry2.r, Cry2.g, Cry2.b, 0.95f)) : c;
        }

        public static Color Diamond(int xi, int yi, int w, int h, bool on)
        {
            Vector2 p = new(xi + 0.5f, h - 1 - yi + 0.5f);
            float c = w / 2f;
            float m = Mathf.Abs(p.x - c) + Mathf.Abs(p.y - c);
            float outer = c - 3f;
            Color body = new(0.03f, 0.07f, 0.14f, 0.88f * Mathf.Clamp01(outer - m + 0.5f));
            Color edge = on ? Cry2 : new Color(0.44f, 0.55f, 0.68f, 0.9f);
            body = Over(body, new Color(edge.r, edge.g, edge.b, edge.a * Mathf.Clamp01(1.8f - Mathf.Abs(m - outer + 1f)) * Mathf.Clamp01(outer - m + 2f)));
            if (on)
            {
                float k = outer - 9f - m;
                if (k > 0f)
                {
                    bool up = p.y < c, left = p.x < c;
                    float tone = up ? (left ? 1f : 0.82f) : (left ? 0.55f : 0.4f);
                    body = Over(body, new Color(Cry2.r * tone, Cry2.g * tone, Cry2.b * tone + 0.1f * (1f - tone), Mathf.Clamp01(k + 0.5f)));
                }
            }
            return body;
        }

        // 보석 (재화): 위쪽은 밝게, 오른쪽 아래는 어둡게
        public static Color Gem(int xi, int yi, int w, int h, Color lit, Color mid, Color dark)
        {
            Vector2 p = new(xi + 0.5f, h - 1 - yi + 0.5f);
            Vector2 T = new(w / 2f, 1), Rr = new(w - 1, h * 0.38f), B = new(w / 2f, h - 1), L = new(1, h * 0.38f), M = new(w / 2f, h * 0.45f);
            Color g = Facets(p, new[] { (T, Rr, M, lit), (M, Rr, B, dark), (T, L, M, mid), (M, L, B, Color.Lerp(mid, dark, 0.5f)) });
            return g;
        }

        public static Color GoldGem(int x, int y, int w, int h) => Gem(x, y, w, h, Hx("#fff3c0"), Hx("#e3c07a"), Hx("#8a6a14"));
        public static Color BlueGem(int x, int y, int w, int h) => Gem(x, y, w, h, Hx("#d6f0ff"), Hx("#6fc4ff"), Hx("#1f5a9c"));
    }
}
