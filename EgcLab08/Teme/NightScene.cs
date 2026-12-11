// Varianta A: scena de noapte (o piațetă cu case, o fântână, felinare, lună și lanternă)
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema, varianta A: o piațetă noaptea, cu trei feluri de lumină (shaderul Shaders/night.frag):
///   - LUNA: lumină direcțională, slabă și albăstruie (uMoonDir, fără atenuare);
///   - 4 FELINARE: lumini punctiforme cu atenuare; pozițiile și intensitățile ajung în shader ca
///     tablouri de uniforme (uLampPos[4], uLampIntensity[4]); se aprind și se sting lin, pe rând,
///     cu tasta E (câte un Tween pe intensitatea fiecărui felinar), și pâlpâie ușor, fiecare în alt ritm;
///   - LANTERNA: lumină spot legată de cameră (din Camera.Position spre Camera.Target), cu marginea
///     netedă (smoothstep), pornită / oprită cu tasta Q (Tween pe uniforma uTorchOn).
/// Becurile felinarelor și ferestrele caselor sunt desenate fără lumină (shaderul de bază); luminozitatea
/// unui bec urmează intensitatea felinarului lui. Casele sunt cuburi scalate NEUNIFORM, deci matricea
/// normalelor (uNormalMatrix) este folosită corect. Toate animațiile folosesc timpul de joc.
/// </summary>
public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinarele: se aprind / se sting pe rând";
    private const string ToggleTorch = "lanterna: pornită / oprită";

    private const int LampCount = 4;
    private const float LampFadeSeconds = 1.2f;    // cât durează aprinderea unui felinar
    private const float LampDelaySeconds = 0.6f;   // pauza dintre un felinar și următorul

    // Pozițiile becurilor (în world space); stâlpii stau sub ele.
    private static readonly Vector3[] LampPositions =
    {
        new(-4.2f, 2.5f, 2.6f), new(4.2f, 2.5f, 2.6f),
        new(-4.2f, 2.5f, -2.4f), new(4.2f, 2.5f, -2.4f),
    };

    // Casele: poziția, dimensiunile (scalare NEUNIFORMĂ) și culoarea.
    private static readonly (Vector3 Position, Vector3 Size, Color4 Tint)[] Houses =
    {
        (new Vector3(-4.8f, 1.25f, -6.5f), new Vector3(3.2f, 2.5f, 2.4f), new Color4(0.75f, 0.6f, 0.5f, 1.0f)),
        (new Vector3(0.2f, 1.7f, -7.0f), new Vector3(2.4f, 3.4f, 2.4f), new Color4(0.55f, 0.6f, 0.75f, 1.0f)),
        (new Vector3(4.8f, 1.0f, -6.5f), new Vector3(2.8f, 2.0f, 2.2f), new Color4(0.7f, 0.7f, 0.55f, 1.0f)),
    };

    private Material _lit = null!;

    // Felinarele: câte o animație (Tween) pe intensitate, cu întârziere ca să se aprindă pe rând.
    private readonly Tween[] _lampTween = new Tween[LampCount];
    private readonly float[] _lampDelay = new float[LampCount];   // < 0 = nicio schimbare în așteptare
    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private bool _lampsOn = true;   // la început, felinarele sunt aprinse (E le stinge)

    // Lanterna: o animație pe uniforma uTorchOn (0 = oprită, 1 = pornită).
    private Tween _torchTween = null!;
    private bool _torchOn = true;

    private float _time;   // timpul de joc, pentru pâlpâire

    public override string Name => "noapte";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleTorch };

    public override string Status =>
        $"felinare {(_lampsOn ? "aprinse" : "stinse")} | lanternă {(_torchOn ? "pornită" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 4.5f, 11.0f);
        CameraTarget = new Vector3(0.0f, 1.2f, 0.0f);

        input.Bind(ToggleLamps, Keys.E);
        input.Bind(ToggleTorch, Keys.Q);

        // --- Materialul: Phong / Blinn-Phong în fragment shader; parametrii se reglează cu săgețile ---
        _lit = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uKa", 0.0f, 1.0f, 0.08f)
            .Param("uKd", 0.0f, 1.5f, 0.9f)
            .Param("uKs", 0.0f, 1.5f, 0.5f)
            .Param("uShininess", 1.0f, 256.0f, 48.0f)
            .Param("uMoon", 0.0f, 2.0f, 0.35f)
            .Param("uTorchStrength", 0.0f, 3.0f, 1.2f);
        _lit.Uniforms.Set("uMoonDir", Vector3.Normalize(new Vector3(-0.5f, -0.8f, -0.4f)));

        // --- Formele ---------------------------------------------------------------------------
        Mesh floor = AddMesh(Shapes.Quad(30.0f, 20.0f));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh post = AddMesh(Shapes.Cylinder(0.07f, 2.4f, 12));
        Mesh bulb = AddMesh(Shapes.Sphere(0.14f, 16, 8));
        Mesh basin = AddMesh(Shapes.Torus(0.9f, 0.25f, 40, 16));
        Mesh column = AddMesh(Shapes.Cylinder(0.25f, 1.2f, 20));
        Mesh statue = AddMesh(Shapes.Sphere(0.3f, 24, 12));

        // --- Obiectele -------------------------------------------------------------------------
        SceneObject ground = AddObject("podea", floor, _lit);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);   // din planul XY în planul XZ, cu fața în sus
        ground.Tint = new Color4(0.45f, 0.5f, 0.5f, 1.0f);
        ground.ShowNormals = false;

        for (int i = 0; i < Houses.Length; i++)
        {
            var (position, size, tint) = Houses[i];
            SceneObject house = AddObject($"casa {i + 1}", cube, _lit);
            house.Transform.Position = position;
            house.Transform.Scale = size;                      // scalare NEUNIFORMĂ
            house.Tint = tint;

            // Două ferestre luminate pe fața casei: desenate fără lumină (shaderul de bază).
            float frontZ = position.Z + size.Z / 2.0f;
            for (int w = -1; w <= 1; w += 2)
            {
                SceneObject window = AddObject($"fereastra {i + 1}{(w < 0 ? "a" : "b")}", cube);
                window.Transform.Position = new Vector3(position.X + w * size.X * 0.25f, position.Y + size.Y * 0.1f, frontZ);
                window.Transform.Scale = new Vector3(0.55f, 0.55f, 0.04f);
                window.Tint = new Color4(1.0f, 0.85f, 0.4f, 1.0f);
                window.ShowNormals = false;
            }
        }

        // Fântâna din mijloc: bazinul (tor), coloana (cilindru) și o sferă care se rotește.
        SceneObject fountain = AddObject("bazin", basin, _lit);
        fountain.Transform.Position = new Vector3(0.0f, 0.25f, 0.0f);
        fountain.Tint = new Color4(0.6f, 0.6f, 0.65f, 1.0f);
        SceneObject pillar = AddObject("coloană", column, _lit);
        pillar.Transform.Position = new Vector3(0.0f, 0.6f, 0.0f);
        pillar.Tint = new Color4(0.6f, 0.6f, 0.65f, 1.0f);
        SceneObject top = AddObject("sferă", statue, _lit);
        top.Transform.Position = new Vector3(0.0f, 1.5f, 0.0f);
        top.Spin = new Vector3(0, 40, 0);
        top.Tint = new Color4(0.8f, 0.7f, 0.3f, 1.0f);

        // Felinarele: stâlpul (luminat) și becul (desenat fără lumină, luminozitatea urmează intensitatea).
        for (int i = 0; i < LampCount; i++)
        {
            SceneObject pole = AddObject($"stâlp {i + 1}", post, _lit);
            pole.Transform.Position = new Vector3(LampPositions[i].X, 1.2f, LampPositions[i].Z);
            pole.Tint = new Color4(0.3f, 0.3f, 0.35f, 1.0f);

            _bulbs[i] = AddObject($"bec {i + 1}", bulb);
            _bulbs[i].Transform.Position = LampPositions[i];
            _bulbs[i].ShowNormals = false;

            _lampTween[i] = Tween.Float(1.0f, 1.0f, 1.0f, Smooth);   // la început, felinarele sunt aprinse
            _lampDelay[i] = -1.0f;
            _lit.Uniforms.Set($"uLampPos[{i}]", LampPositions[i]);
        }

        _torchTween = Tween.Float(1.0f, 1.0f, 1.0f, Smooth);         // lanterna pornește aprinsă

        SendLightUniforms();
    }

    /// <summary>Easing: pornire și oprire line (smoothstep).</summary>
    private static float Smooth(float t) => t * t * (3.0f - 2.0f * t);

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _time += dt;

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            for (int i = 0; i < LampCount; i++)
            {
                _lampDelay[i] = i * LampDelaySeconds;   // pe rând: fiecare felinar așteaptă după cel dinaintea lui
            }
            ConsolePanel.PrintMessage($"felinarele: {(_lampsOn ? "se aprind" : "se sting")}");
        }

        if (input.WasPressed(ToggleTorch))
        {
            _torchOn = !_torchOn;
            _torchTween.GoTo(_torchOn ? 1.0f : 0.0f, 0.5f);
            ConsolePanel.PrintMessage($"lanterna: {(_torchOn ? "pornită" : "oprită")}");
        }

        for (int i = 0; i < LampCount; i++)
        {
            if (_lampDelay[i] >= 0.0f)
            {
                _lampDelay[i] -= dt;
                if (_lampDelay[i] < 0.0f)
                {
                    _lampTween[i].GoTo(_lampsOn ? 1.0f : 0.0f, LampFadeSeconds);
                }
            }
            _lampTween[i].Update(dt);
        }
        _torchTween.Update(dt);

        SendLightUniforms();
    }

    /// <summary>Trimite shaderului intensitățile felinarelor și starea lanternei; luminează becurile.</summary>
    private void SendLightUniforms()
    {
        for (int i = 0; i < LampCount; i++)
        {
            // Pâlpâire ușoară, în alt ritm pentru fiecare felinar (două sinusoide); un felinar stins nu pâlpâie.
            float flicker = 1.0f + 0.04f * MathF.Sin(_time * (6.0f + 2.3f * i))
                                 + 0.03f * MathF.Sin(_time * (11.0f + 3.1f * i) + i);
            float intensity = _lampTween[i].Scalar * flicker;
            _lit.Uniforms.Set($"uLampIntensity[{i}]", intensity);

            // Becul: aproape negru când felinarul e stins, galben-portocaliu strălucitor când e aprins.
            float glow = 0.12f + 0.88f * intensity;
            _bulbs[i].Tint = new Color4(glow, 0.8f * glow, 0.45f * glow, 1.0f);
        }

        _lit.Uniforms.Set("uTorchOn", _torchTween.Scalar);
        _lit.Uniforms.Set("uTorchDir", (Camera.Target - Camera.Position).Normalized());
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : lumină direcțională, intensitate {_lit.Uniforms.Get<float>("uMoon"):0.##}";
        for (int i = 0; i < LampCount; i++)
        {
            Vector3 p = LampPositions[i];
            yield return $"Felinar {i + 1}     : poziția ({p.X:0.0}, {p.Y:0.0}, {p.Z:0.0}), intensitatea {_lampTween[i].Scalar:0.00}";
        }
        yield return $"Lanterna       : {(_torchOn ? "pornită" : "oprită")}, intensitate {_lit.Uniforms.Get<float>("uTorchStrength"):0.##}";
    }
}