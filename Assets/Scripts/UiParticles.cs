using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Simple particles for the UI, which regular particle systems can't be drawn on. All of them are one mesh.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiParticles : MaskableGraphic
{
    [SerializeField] private Sprite sprite;
    [SerializeField] private float gravity = 1400;

    private struct Particle
    {
        public Vector2 Position, Velocity;
        public float Rotation, Spin, Size, Age, Lifetime;
        public Color Color;
    }

    private const int MaxCount = 600;

    private readonly List<Particle> _particles = new List<Particle>();

    public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

    // Position is in the local space of this object.
    public void Emit(Vector2 position, Color particleColor, int count, float speed, float size)
    {
        for (var i = 0; i < count && _particles.Count < MaxCount; i++)
        {
            _particles.Add(new Particle
            {
                Position = position + Random.insideUnitCircle * size,
                Velocity = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f) + Vector2.up * speed * 0.4f,
                Rotation = Random.Range(0, 360f),
                Spin = Random.Range(-500f, 500f),
                Size = size * Random.Range(0.5f, 1.1f),
                Lifetime = Random.Range(0.4f, 0.75f),
                Color = Color.Lerp(particleColor, Color.white, Random.Range(0, 0.35f))
            });
        }
    }

    private void Update()
    {
        if (_particles.Count == 0) return;

        var deltaTime = Time.deltaTime;

        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            particle.Age += deltaTime;

            if (particle.Age >= particle.Lifetime)
            {
                _particles[i] = _particles[_particles.Count - 1];
                _particles.RemoveAt(_particles.Count - 1);
                continue;
            }

            particle.Velocity += Vector2.down * (gravity * deltaTime);
            particle.Position += particle.Velocity * deltaTime;
            particle.Rotation += particle.Spin * deltaTime;
            _particles[i] = particle;
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();

        foreach (var particle in _particles)
        {
            var left = 1 - particle.Age / particle.Lifetime;
            var radius = particle.Size * 0.5f * Mathf.Sqrt(left);
            var angle = particle.Rotation * Mathf.Deg2Rad;
            var x = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            var y = new Vector2(-x.y, x.x);
            var vertexColor = particle.Color;
            var first = helper.currentVertCount;

            vertexColor.a = Mathf.Clamp01(left * 3);

            helper.AddVert(particle.Position - x - y, vertexColor, new Vector2(0, 0));
            helper.AddVert(particle.Position - x + y, vertexColor, new Vector2(0, 1));
            helper.AddVert(particle.Position + x + y, vertexColor, new Vector2(1, 1));
            helper.AddVert(particle.Position + x - y, vertexColor, new Vector2(1, 0));
            helper.AddTriangle(first, first + 1, first + 2);
            helper.AddTriangle(first + 2, first + 3, first);
        }
    }
}
