using System.Numerics;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

namespace ConstructorBots.VisualizeIntegration;

/// <summary>Deterministic indexed tube geometry for recognizable open-lattice worksite structures.</summary>
/// <remarks>
/// This is presentation geometry only. The authored WorksiteSceneLayout objects remain the
/// semantic/world identities and Physics continues to consume its separate static AABB proxies.
/// </remarks>
internal static class WorksiteTrussGeometry
{
    internal sealed record Mesh(VisualizerGeometry Geometry, int IndexCount);

    public static Mesh CreateTowerCraneMast(ulong revision)
    {
        var beams = new List<Beam>();
        const float half = 0.48f;
        const float height = 30f;
        const float chordRadius = 0.055f;
        const float webRadius = 0.027f;

        // Four open corner chords; the empty center makes the mast read as a lattice tower.
        foreach (var x in new[] { -half, half })
        foreach (var z in new[] { -half, half })
            beams.Add(new(new(x, 0, z), new(x, height, z), chordRadius));

        // Horizontal ties and alternating diagonal bracing on all four faces.
        for (var y = 0f; y < height; y += 5f)
        {
            var top = Math.Min(height, y + 5f);
            foreach (var z in new[] { -half, half })
            {
                beams.Add(new(new(-half, y, z), new(half, y, z), webRadius));
                beams.Add(new(new(-half, y, z), new(half, top, z), webRadius));
                beams.Add(new(new(half, y, z), new(-half, top, z), webRadius));
            }
            foreach (var x in new[] { -half, half })
            {
                beams.Add(new(new(x, y, -half), new(x, y, half), webRadius));
                beams.Add(new(new(x, y, -half), new(x, top, half), webRadius));
                beams.Add(new(new(x, y, half), new(x, top, -half), webRadius));
            }
        }

        return Build(revision, beams);
    }

    public static Mesh CreateTowerCraneBoom(ulong revision)
    {
        var beams = new List<Beam>();
        const float length = 25f;
        const float halfHeight = 0.34f;
        const float halfDepth = 0.34f;

        // Four continuous chords with triangular web members along the jib.
        foreach (var y in new[] { -halfHeight, halfHeight })
        foreach (var z in new[] { -halfDepth, halfDepth })
            beams.Add(new(new(0, y, z), new(length, y, z), 0.045f));

        for (var x = 0f; x < length; x += 2.5f)
        {
            var next = Math.Min(length, x + 2.5f);
            foreach (var z in new[] { -halfDepth, halfDepth })
            {
                beams.Add(new(new(x, -halfHeight, z), new(next, halfHeight, z), 0.022f));
                beams.Add(new(new(x, halfHeight, z), new(next, -halfHeight, z), 0.022f));
            }
            foreach (var y in new[] { -halfHeight, halfHeight })
            {
                beams.Add(new(new(x, y, -halfDepth), new(next, y, halfDepth), 0.022f));
                beams.Add(new(new(x, y, halfDepth), new(next, y, -halfDepth), 0.022f));
            }
        }

        // Cross-section ties keep the four chord faces visibly connected.
        for (var x = 0f; x <= length; x += 2.5f)
        {
            beams.Add(new(new(x, -halfHeight, -halfDepth), new(x, halfHeight, -halfDepth), 0.022f));
            beams.Add(new(new(x, -halfHeight, halfDepth), new(x, halfHeight, halfDepth), 0.022f));
            beams.Add(new(new(x, -halfHeight, -halfDepth), new(x, -halfHeight, halfDepth), 0.022f));
            beams.Add(new(new(x, halfHeight, -halfDepth), new(x, halfHeight, halfDepth), 0.022f));
        }

        return Build(revision, beams);
    }


    public static Mesh CreateIndustrialFrameColumn(ulong revision)
    {
        var beams = new List<Beam>();
        const float half = 0.35f;
        const float height = 12f;
        const float chordRadius = 0.045f;
        const float webRadius = 0.022f;

        foreach (var x in new[] { -half, half })
        foreach (var z in new[] { -half, half })
            beams.Add(new(new(x, 0, z), new(x, height, z), chordRadius));

        for (var y = 0f; y < height; y += 2f)
        {
            var top = Math.Min(height, y + 2f);
            foreach (var z in new[] { -half, half })
            {
                beams.Add(new(new(-half, y, z), new(half, y, z), webRadius));
                beams.Add(new(new(-half, y, z), new(half, top, z), webRadius));
                beams.Add(new(new(half, y, z), new(-half, top, z), webRadius));
            }
            foreach (var x in new[] { -half, half })
            {
                beams.Add(new(new(x, y, -half), new(x, y, half), webRadius));
                beams.Add(new(new(x, y, -half), new(x, top, half), webRadius));
                beams.Add(new(new(x, y, half), new(x, top, -half), webRadius));
            }
        }

        return Build(revision, beams);
    }

    public static Mesh CreateIndustrialRoofTruss(ulong revision)
    {
        var beams = new List<Beam>();
        const float span = 21f;
        const float halfDepth = 0.55f;
        const float rise = 1.25f;
        const float chordRadius = 0.055f;
        const float webRadius = 0.026f;

        foreach (var z in new[] { -halfDepth, halfDepth })
        {
            beams.Add(new(new(0, 0, z), new(span, 0, z), chordRadius));
            beams.Add(new(new(0, rise, z), new(span, rise, z), chordRadius));
        }

        for (var x = 0f; x < span; x += 2.1f)
        {
            var next = Math.Min(span, x + 2.1f);
            foreach (var z in new[] { -halfDepth, halfDepth })
            {
                beams.Add(new(new(x, 0, z), new(next, rise, z), webRadius));
                beams.Add(new(new(x, rise, z), new(next, 0, z), webRadius));
            }

            beams.Add(new(new(x, 0, -halfDepth), new(x, 0, halfDepth), webRadius));
            beams.Add(new(new(x, rise, -halfDepth), new(x, rise, halfDepth), webRadius));
            beams.Add(new(new(x, 0, -halfDepth), new(x, rise, halfDepth), webRadius));
            beams.Add(new(new(x, rise, -halfDepth), new(x, 0, halfDepth), webRadius));
        }

        beams.Add(new(new(span, 0, -halfDepth), new(span, 0, halfDepth), webRadius));
        beams.Add(new(new(span, rise, -halfDepth), new(span, rise, halfDepth), webRadius));
        return Build(revision, beams);
    }

    public static Mesh CreateAssemblyHallGableTruss(ulong revision)
    {
        var beams = new List<Beam>();
        const float span = 18f;
        const float halfDepth = 0.18f;
        const float eave = 0f;
        const float ridge = 1.7f;
        const float chordRadius = 0.055f;
        const float webRadius = 0.026f;

        // Two roof slopes meet at a ridge; the truss remains open to the sky.
        foreach (var z in new[] { -halfDepth, halfDepth })
        {
            beams.Add(new(new(0, eave, z), new(span / 2f, ridge, z), chordRadius));
            beams.Add(new(new(span / 2f, ridge, z), new(span, eave, z), chordRadius));
            beams.Add(new(new(0, eave, z), new(span, eave, z), chordRadius));
        }

        for (var x = 0f; x < span / 2f; x += 2f)
        {
            var next = Math.Min(span / 2f, x + 2f);
            var y0 = ridge * (x / (span / 2f));
            var y1 = ridge * (next / (span / 2f));
            foreach (var z in new[] { -halfDepth, halfDepth })
            {
                beams.Add(new(new(x, y0, z), new(next, eave, z), webRadius));
                beams.Add(new(new(x, eave, z), new(next, y1, z), webRadius));
            }
        }
        for (var x = span / 2f; x < span; x += 2f)
        {
            var next = Math.Min(span, x + 2f);
            var y0 = ridge * ((span - x) / (span / 2f));
            var y1 = ridge * ((span - next) / (span / 2f));
            foreach (var z in new[] { -halfDepth, halfDepth })
            {
                beams.Add(new(new(x, y0, z), new(next, eave, z), webRadius));
                beams.Add(new(new(x, eave, z), new(next, y1, z), webRadius));
            }
        }
        for (var x = 0f; x <= span; x += 2f)
        {
            var y = x <= span / 2f ? ridge * (x / (span / 2f)) : ridge * ((span - x) / (span / 2f));
            beams.Add(new(new(x, y, -halfDepth), new(x, y, halfDepth), webRadius));
            if (x < span)
                beams.Add(new(new(x, 0, -halfDepth), new(x, y, halfDepth), webRadius));
        }
        return Build(revision, beams);
    }

    public static Mesh CreateAssemblyHallPurlin(ulong revision)
    {
        var beams = new List<Beam>();
        const float length = 24f;
        const float half = 0.12f;
        const float chordRadius = 0.032f;
        const float webRadius = 0.018f;

        // Four longitudinal chords form a light open lattice purlin; transverse
        // ties and alternating diagonals keep the roof run visually legible.
        foreach (var y in new[] { -half, half })
        foreach (var z in new[] { -half, half })
            beams.Add(new(new(0, y, z), new(length, y, z), chordRadius));

        for (var x = 0f; x < length; x += 2f)
        {
            var next = Math.Min(length, x + 2f);
            foreach (var z in new[] { -half, half })
            {
                beams.Add(new(new(x, -half, z), new(next, half, z), webRadius));
                beams.Add(new(new(x, half, z), new(next, -half, z), webRadius));
            }
            foreach (var y in new[] { -half, half })
            {
                beams.Add(new(new(x, y, -half), new(x, y, half), webRadius));
                beams.Add(new(new(x, y, -half), new(next, y, half), webRadius));
            }
        }

        beams.Add(new(new(length, -half, -half), new(length, half, half), webRadius));
        beams.Add(new(new(length, half, -half), new(length, -half, half), webRadius));
        return Build(revision, beams);
    }

    private static Mesh Build(ulong revision, IReadOnlyList<Beam> beams)
    {
        const int radialSegments = 8;
        var vertices = new List<VisualizerVertex>(beams.Count * (radialSegments + 1) * 2);
        var indices = new List<uint>(beams.Count * radialSegments * 6);

        foreach (var beam in beams)
        {
            var direction = beam.End - beam.Start;
            var length = direction.Length();
            if (!float.IsFinite(length) || length <= 1e-5f)
                throw new InvalidOperationException("A truss member must have finite, non-zero length.");

            var axis = direction / length;
            var helper = MathF.Abs(Vector3.Dot(axis, Vector3.UnitY)) > 0.92f
                ? Vector3.UnitX
                : Vector3.UnitY;
            var u = Vector3.Normalize(Vector3.Cross(axis, helper));
            var v = Vector3.Normalize(Vector3.Cross(axis, u));
            var first = checked((uint)vertices.Count);

            for (var i = 0; i <= radialSegments; i++)
            {
                var angle = 2f * MathF.PI * i / radialSegments;
                var normal = Vector3.Normalize((MathF.Cos(angle) * u) + (MathF.Sin(angle) * v));
                var offset = normal * beam.Radius;
                vertices.Add(Vertex(beam.Start + offset, normal));
                vertices.Add(Vertex(beam.End + offset, normal));
            }

            for (var i = 0; i < radialSegments; i++)
            {
                var a = first + checked((uint)(i * 2));
                var b = a + 1;
                var c = a + 2;
                var d = a + 3;
                indices.Add(a); indices.Add(c); indices.Add(d);
                indices.Add(a); indices.Add(d); indices.Add(b);
            }
        }

        return new(new VisualizerGeometry(revision, vertices.ToArray(), indices.ToArray()), indices.Count);
    }

    private static VisualizerVertex Vertex(Vector3 position, Vector3 normal) =>
        new(position, normal, Vector2.Zero, Vector4.One);

    private readonly record struct Beam(Vector3 Start, Vector3 End, float Radius);
}
