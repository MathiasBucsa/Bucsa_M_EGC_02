// Varianta B: bara de viata si scutul
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 7, varianta B: o bara de viata desenata de un singur fragment shader (healthbar.frag) pe un Quad,
/// si un scut (sfera transparenta, shield.frag) in jurul unui personaj (cub).
/// Tastele: X = lovitura, V = vindecare, Space = scut pornit / oprit.
/// </summary>
public sealed class VariantaB : Scene
{
    private const string Hit = "bara: lovitura";
    private const string Heal = "bara: vindecare";
    private const string ShieldToggle = "scut: pornit / oprit";

    private const float MaxHealth = 100.0f;
    private const float HitDamage = 20.0f;
    private const float ShieldedDamage = 6.0f;
    private const float HealAmount = 25.0f;
    private const float FlashDecay = 6.0f;      // flash *= exp(-k * dt)
    private const float TrailDelay = 0.7f;      // cat ramane vizibila "urma"

    private Material _bar = null!, _shield = null!;
    private SceneObject _hero = null!, _shieldBall = null!;

    private float _health = MaxHealth;          // valoarea reala, in puncte
    private Tween _healthTween = null!;         // valoarea afisata a barii, in [0, 1]
    private Tween _trailTween = null!;          // urma deschisa la culoare
    private float _trailTimer;
    private Tween _shieldTween = null!;         // 0 = oprit, 1 = pornit
    private bool _shieldOn;
    private float _barFlash, _shieldFlash;

    public override string Name => "tema B";

    public override IEnumerable<string> ActionNames => new[] { Hit, Heal, ShieldToggle };

    public override string Status => $"viata: {_health:0}/{MaxHealth:0}  scut: {(_shieldOn ? "pornit" : "oprit")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 2.2f, 7.5f);
        CameraTarget = new Vector3(0.0f, 1.7f, 0.0f);

        input.Bind(Hit, Keys.X);
        input.Bind(Heal, Keys.V);
        input.Bind(ShieldToggle, Keys.Space);

        Mesh grid = AddMesh(Shapes.Grid(10, 1.0f, new Color4(0.30f, 0.33f, 0.38f, 1.0f)));
        Mesh quad = AddMesh(Shapes.Quad(5.0f, 0.55f));
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.0f, 48, 24));
        Mesh cube = AddMesh(Shapes.ShadedCube());

        AddObject("podea", grid);

        // Bara de viata.
        _bar = AddMaterial("bara", "procedural.vert", "healthbar.frag")
            .Param("uSegments", 1, 20, 10)
            .Param("uCorner", 0.0f, 0.27f, 0.16f);
        _bar.Transparent = true;
        _bar.Uniforms.Set("uSize", new Vector2(5.0f, 0.55f));
        _bar.Uniforms.Set("uBorder", 0.04f);
        _bar.Uniforms.Set("uGap", 0.05f);
        _bar.Uniforms.Set("uLow", 0.25f);
        _bar.Uniforms.Set("uHealth", 1.0f);
        _bar.Uniforms.Set("uTrail", 1.0f);
        _bar.Uniforms.Set("uFlash", 0.0f);

        // Scutul.
        _shield = AddMaterial("scut", "procedural.vert", "shield.frag")
            .Param("uBands", 1.0f, 20.0f, 8.0f)
            .Param("uSpeed", 0.0f, 4.0f, 0.8f);
        _shield.Transparent = true;
        _shield.Uniforms.Set("uColor", new Vector3(0.25f, 0.65f, 1.0f));
        _shield.Uniforms.Set("uShield", 0.0f);
        _shield.Uniforms.Set("uFlash", 0.0f);

        _healthTween = Tween.Float(1.0f, 1.0f, 0.4f, Easing.EaseOut);
        _trailTween = Tween.Float(1.0f, 1.0f, 0.5f, Easing.EaseInOut);
        _shieldTween = Tween.Float(0.0f, 0.0f, 0.5f, Easing.EaseInOut);

        AddObject("bara", quad, _bar).Transform.Position = new Vector3(0.0f, 3.0f, 0.0f);

        _hero = AddObject("personaj", cube);
        _hero.Transform.Position = new Vector3(0.0f, 1.0f, 0.0f);
        _hero.Transform.Rotation = new Vector3(20, 30, 0);
        _hero.Spin = new Vector3(0, 25, 0);

        _shieldBall = AddObject("scut", sphere, _shield);
        _shieldBall.Transform.Position = new Vector3(0.0f, 1.0f, 0.0f);
        _shieldBall.Transform.Scale = new Vector3(1.35f);
        _shieldBall.Visible = false;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(ShieldToggle))
        {
            _shieldOn = !_shieldOn;
            _shieldTween.GoTo(_shieldOn ? 1.0f : 0.0f, 0.5f);
        }

        if (input.WasPressed(Hit) && _health > 0.0f)
        {
            float damage = _shieldOn ? ShieldedDamage : HitDamage;
            _health = MathF.Max(0.0f, _health - damage);
            _healthTween.GoTo(_health / MaxHealth, 0.35f);

            // urma ramane pe loc, apoi aluneca spre noua valoare
            _trailTween.GoTo(_trailTween.Scalar, 0.001f);
            _trailTimer = TrailDelay;

            _barFlash = 1.0f;
            if (_shieldOn) _shieldFlash = 1.0f;
        }

        if (input.WasPressed(Heal) && _health < MaxHealth)
        {
            _health = MathF.Min(MaxHealth, _health + HealAmount);
            _healthTween.GoTo(_health / MaxHealth, 0.4f);
            _trailTween.GoTo(_health / MaxHealth, 0.4f);
            _trailTimer = 0.0f;
        }

        if (_trailTimer > 0.0f)
        {
            _trailTimer -= dt;
            if (_trailTimer <= 0.0f) _trailTween.GoTo(_health / MaxHealth, 0.5f);
        }

        // flash-ul scade exponential: acelasi rezultat la orice numar de cadre pe secunda
        float decay = MathF.Exp(-FlashDecay * dt);
        _barFlash *= decay;
        _shieldFlash *= decay;

        _healthTween.Update(dt);
        _trailTween.Update(dt);
        _shieldTween.Update(dt);

        _bar.Uniforms.Set("uHealth", _healthTween.Scalar);
        _bar.Uniforms.Set("uTrail", MathF.Max(_trailTween.Scalar, _healthTween.Scalar));
        _bar.Uniforms.Set("uFlash", _barFlash);

        _shield.Uniforms.Set("uShield", _shieldTween.Scalar);
        _shield.Uniforms.Set("uFlash", _shieldFlash);
        _shieldBall.Visible = _shieldTween.Scalar > 0.001f;

        // personajul se inroseste scurt la lovitura
        _hero.Tint = new Color4(1.0f, 1.0f - 0.6f * _barFlash, 1.0f - 0.6f * _barFlash, 1.0f);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Viata          : {_health:0} / {MaxHealth:0}";
        yield return $"Scut           : {(_shieldOn ? "pornit" : "oprit")}";
    }
}
