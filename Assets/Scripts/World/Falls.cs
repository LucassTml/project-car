using System;
using UnityEngine;

/// Cachoeira do Véu: falling water that follows the rock face, a pool to wade in, wet and mossy stones, ferns, mist, a faint rainbow and the sound.
public static class Falls
{
    /// Centre of the pool, y = water level.
    public static readonly Vector3 Pool = new Vector3(-589, 53.78f, 93); public const float Rx = 8.5f, Rz = 7.6f; const float Lip = 85.3f;
    static readonly Vector2 land = new Vector2(-594.6f, 93); // where the water comes down

    /// The rock face at this height, looking from the pool.
    static float Face(float y, float z) { for (float x = -586; x > -612; x -= .2f) if (Land.Y(x, z) > y) return x; return -612; }
    static float Out(float y, float z, float t) { return Mathf.Max(-601.4f + 6.2f * Mathf.Sqrt(t), Face(y, z) + .4f); }

    /// One sheet of falling water. half = half width at the top and at the foot.
    static void Sheet(MB b, float zc, float top, Vector2 half, byte kind, float off, int nu, int nv, float seed)
    {
        int k0 = b.v.Count; for (int j = 0; j <= nv; j++)
        {
            float t = j / (float)nv, y = Mathf.Lerp(top, Pool.y - .05f, t), h = Mathf.Lerp(half.x, half.y, Mathf.Pow(t, .7f)); float mid = Out(y, zc, (Lip - y) / (Lip - Pool.y)); for (int i = 0; i <= nu; i++)
            {
                float u = i / (float)nu * 2 - 1, z = zc + u * h + Mathf.Sin(t * 5 + seed) * .22f * t, x = Mathf.Min(-594.4f, Mathf.Max(mid, Face(y, z) + .3f)) + off + .35f * (1 - u * u) + .16f * Mathf.Sin(u * 6 + seed) * t; if (j == 0) x = Mathf.Min(x, mid - .5f);
                b.v.Add(new Vector3(x, y, z)); b.n.Add(Vector3.right); b.uv.Add(new Vector2(u * h + seed * 3, Mathf.Sqrt(t) * 7)); b.c.Add(new Color32(kind, (byte)(255 * (1 - Mathf.Pow(Mathf.Abs(u), 2.2f))), (byte)(255 * t), 255));
            }
        }
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = k0 + j * (nu + 1) + i; b.t.AddRange(new[] { k, k + nu + 1, k + nu + 2, k, k + nu + 2, k + 1 }); }
    }
    static void Basin(MB b)
    {
        const int R = 9, S = 40; int k0 = b.v.Count; for (int j = 0; j <= R; j++) for (int i = 0; i <= S; i++)
        {
            float q = j / (float)R * 1.25f, a = i * Mathf.PI * 2 / S; var p = new Vector3(Pool.x + Mathf.Cos(a) * q * Rx, Pool.y, Pool.z + Mathf.Sin(a) * q * Rz); float d = Pool.y - Land.Y(p.x, p.z) + .04f;
            b.v.Add(p); b.n.Add(Vector3.up); b.uv.Add(new Vector2(p.x - land.x, p.z - land.y)); b.c.Add(new Color32(191, (byte)(255 * Mathf.Clamp01(d / 1.2f)), 0, 255));
        }
        for (int j = 0; j < R; j++) for (int i = 0; i < S; i++) { int k = k0 + j * (S + 1) + i; b.t.AddRange(new[] { k, k + S + 2, k + S + 1, k, k + 1, k + S + 2 }); }
    }

    public static void Make(Region.Area a)
    {
        var st = a.st; var wet = Kit.Pbr("park_dirt", 2.2f, Kit.Hex("8f8270") * 1.05f, 1.7f, 1.7f, .35f); var moss = Kit.Pbr("leafy_grass", 1.5f, Kit.Hex("7d9c3c"), .5f, 1.2f, .9f);
        a.Do(() =>
        {
            var b = new MB(); Sheet(b, 93, Lip, new Vector2(2.3f, 3.5f), 0, 0, 10, 16, 1); Sheet(b, 92.7f, Lip, new Vector2(1.9f, 3.1f), 64, .45f, 8, 14, 4); Sheet(b, 98.1f, 76, new Vector2(.25f, .7f), 128, .1f, 3, 12, 2.5f); Sheet(b, 87.6f, 71, new Vector2(.2f, .6f), 128, .1f, 3, 11, 6); Basin(b);
            { int k = b.v.Count; Vector3 o = new Vector3(-590.6f, Pool.y - .4f, 91); foreach (var q in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 1) }) { b.v.Add(o + new Vector3(0, q.y * 7.5f, q.x * 7.5f)); b.n.Add(Vector3.right); b.uv.Add(q); b.c.Add(new Color32(255, 0, 0, 255)); } b.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
            var g = Kit.MeshObj(a.dyn, b.Mesh(), new Material(Kit.Sh("Falls")), Vector3.zero, null, null, "veu"); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
        });
        // ledges in the face beside the water, one that splits it
        a.Do(() => { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float size = Town.R(4.5f, 7.5f), y = 57 + i * 4.9f + Town.R(-1, 1), z = 93 + s * (3.2f + size * .33f + (i % 2 == 0 ? 1.6f : 0)); Stone(st, new Vector3(Face(y, z) - size * .27f, y, z), size, wet, i % 2 == 0 ? moss : null, Town.R(.7f, 1.25f), false); } Stone(st, new Vector3(Face(66, 94.4f) - .1f, 66, 94.4f), 3.4f, wet, null, .6f, false); });
        // stones round the pool, open where the stream leaves and where people walk in
        a.Do(() =>
        {
            for (int i = 0; i < 30; i++)
            {
                float t = i * .2094f + Town.R(-.07f, .07f), e = i % 3 == 2 ? 1.32f : Town.R(.98f, 1.12f); float x = Pool.x + Mathf.Cos(t) * Rx * e, z = Pool.z + Mathf.Sin(t) * Rz * e; if (Mathf.Cos(t) > .72f || t > 1 && t < 1.65f || Land.RoadDist(x, z) < 5 || Land.Slope(x, z) > 1.6f) continue; float size = Town.R(.9f, 2.5f); bool by = x < -590; float low = Mathf.Min(Mathf.Min(Land.Y(x - size * .3f, z), Land.Y(x + size * .3f, z)), Mathf.Min(Land.Y(x, z - size * .3f), Land.Y(x, z + size * .3f))); Stone(st, new Vector3(x, low + size * .16f, z), size, by || i % 2 == 0 ? wet : Bits.RockMat, i % 3 == 0 ? moss : null, .8f, i % 2 == 0);
            }
            foreach (var q in new[] { new Vector3(-592.4f, 89.6f, 2.3f), new Vector3(-586.4f, 98.2f, 2.0f), new Vector3(-583.9f, 88.9f, 1.9f), new Vector3(-592.3f, 96.9f, 2.4f) }) Stone(st, new Vector3(q.x, Mathf.Min(Pool.y - q.z * .06f, Land.Y(q.x, q.y) + q.z * .32f), q.y), q.z, wet, null, 1, false);
        });
        a.Do(() =>
        {
            for (int i = 0; i < 22; i++) { float t = Town.R(0, 6.28f), e = Town.R(1.12f, 1.75f); float x = Pool.x + Mathf.Cos(t) * Rx * e, z = Pool.z + Mathf.Sin(t) * Rz * e; if (Land.RoadDist(x, z) < 6.5f || Land.StreamDist(x, z) < 3.5f && x > -580 || Land.Slope(x, z) > 1.1f || Land.Y(x, z) < Pool.y + .1f) continue; Deco.Put(i % 5 == 4 ? "bush" : "fern", st, Land.P(x, z, -.05f), i * 50, Town.R(1, 1.8f)); }
            Bits.Post(a, Land.P(-581.5f, 124), -120); Town.Bench(st, Land.P(-589, 119), 200); Deco.Prop("wooden_crate_02", st, Land.P(-590.5f, 123), 30); Buildings.Sign(Kit.Node(st, Land.P(-588.5f, 126.4f), "s", new Vector3(0, 20, 0)).transform, -1.75f, 1.75f, 1, 1.9f, 0, "CACHOEIRA DO VÉU", "2f6f66", "f4f0dc", "não alimente os micos (eles cobram)"); var sg = st.GetChild(st.childCount - 1); foreach (float x in new[] { -1.4f, 1.4f }) Kit.Box(sg, new Vector3(x, .65f, .06f), new Vector3(.1f, 2.4f, .1f), M("6b4a2c"), true);
        });
        a.Do(() =>
        {
            // a few large soft puffs instead of many small ones: the same mist for a third of the drawn pixels
            var soft = new Material(Kit.Sh("Particle")) { mainTexture = Kit.Tex("bruma", 64, 64, (x, y) => { float q = Mathf.Clamp01(1 - new Vector2(x - .5f, y - .5f).magnitude * 2); return new Color(1, 1, 1, q * q * (.75f + .5f * Kit.Noise(x * 6, y * 6))); }, false) };
            var ps = Puff(a, "nevoa", new Vector3(-593.6f, 54.7f, 93), new Vector3(2.5f, .6f, 6), 3.4f, new Vector2(2.6f, 5), .17f, 8, 28, soft); var m = ps.main; m.startSpeed = .7f; m.gravityModifier = -.015f; var v = ps.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(.55f); v.y = new ParticleSystem.MinMaxCurve(.25f); v.z = new ParticleSystem.MinMaxCurve(0f); var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) }); col.color = gr;
            if (Gfx.Quality > 0) { var dr = Puff(a, "gotas", new Vector3(-594.4f, 53.9f, 93), new Vector3(1, .2f, 5.6f), .75f, new Vector2(.05f, .13f), .55f, 60, 48, soft); var dm = dr.main; dm.startSpeed = 3.2f; dm.gravityModifier = 1; }
            var deep = Sfx.Loop("hiss", ps.transform, Vector3.zero, .55f, 62); deep.pitch = .36f; var bright = Sfx.Loop("hiss", ps.transform, Vector3.up, .22f, 24); bright.pitch = .72f; // rumble from afar, splashing when you are close
        });
    }
    static Material M(string h) { return Buildings.M(h, .15f, 0); }
    static void Stone(Transform st, Vector3 at, float size, Material m, Material moss, float flat, bool solid)
    {
        int n = st.childCount; Bits.Rock(st, at - Vector3.up * size * (.12f - .3f * Mathf.Min(1, Land.Slope(at.x, at.z))), size, solid); var g = st.GetChild(n).gameObject; var s = g.transform.localScale; s.y *= flat; g.transform.localScale = s; g.GetComponent<MeshRenderer>().sharedMaterial = m; if (moss == null) return;
        var c = Kit.MeshObj(st, g.GetComponent<MeshFilter>().sharedMesh, moss, g.transform.localPosition + Vector3.up * size * .045f * flat, g.transform.localEulerAngles, new Vector3(s.x * .95f, s.y * .97f, s.z * .95f), "musgo"); c.transform.SetSiblingIndex(n + 1); // only the cap of this one looks out
    }
    static ParticleSystem Puff(Region.Area a, string n, Vector3 at, Vector3 box, float life, Vector2 size, float alpha, float rate, int most, Material mat)
    {
        var ps = new GameObject(n).AddComponent<ParticleSystem>(); ps.transform.SetParent(a.dyn, false); ps.transform.position = at; ps.transform.eulerAngles = new Vector3(-90, 0, 0); var m = ps.main; m.startLifetime = life; m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.startColor = new Color(.93f, .98f, 1, alpha); m.maxParticles = most; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var em = ps.emission; em.rateOverTime = rate; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(box.x, box.z, box.y); var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return ps;
    }
}
