#version 330 core

// Tema B: bara de viata cu colturi rotunjite, segmente, urma si puls sub 25%.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform float uHealth;     // viata afisata, in [0, 1]
uniform float uTrail;      // urma: valoarea de dinainte de lovitura, in [0, 1]
uniform float uFlash;      // 1 la lovitura, apoi scade spre 0
uniform vec2 uSize;        // dimensiunea panoului, in unitati de lume
uniform int uSegments;     // numarul de segmente
uniform float uCorner;     // raza colturilor, in unitati de lume
uniform float uBorder;     // grosimea ramei, in unitati de lume
uniform float uGap;        // jumatate din spatiul dintre segmente, ca fractiune din segment
uniform float uLow;        // sub aceasta valoare bara pulseaza

out vec4 FragColor;

// Distanta cu semn pana la un dreptunghi rotunjit (negativa in interior).
float roundBox(vec2 p, vec2 hs, float r)
{
    vec2 q = abs(p) - hs + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = (vUV - 0.5) * uSize;
    float r = min(uCorner, 0.5 * min(uSize.x, uSize.y));
    float d = roundBox(p, 0.5 * uSize, r);
    float px = max(fwidth(d), 1e-5);
    float outer = 1.0 - smoothstep(-px, px, d);
    float inner = 1.0 - smoothstep(-px, px, d + uBorder);

    // pozitia pe bara (0..1), fara rama
    float f = clamp((vUV.x * uSize.x - uBorder) / (uSize.x - 2.0 * uBorder), 0.0, 1.0);
    float df = max(fwidth(f), 1e-5);

    // segmente
    float s = f * float(max(uSegments, 1));
    float cell = fract(s);
    float edge = min(cell, 1.0 - cell);
    float ds = max(fwidth(s), 1e-5);
    float seg = smoothstep(uGap - ds, uGap + ds, edge);

    float filled = (1.0 - smoothstep(uHealth - df, uHealth + df, f)) * smoothstep(0.0, 0.01, uHealth);
    float ghost = (1.0 - smoothstep(uTrail - df, uTrail + df, f)) * (1.0 - filled);

    // culoarea depinde de valoare: rosu -> galben -> verde
    vec3 red = vec3(0.90, 0.15, 0.12);
    vec3 yellow = vec3(0.98, 0.80, 0.15);
    vec3 green = vec3(0.20, 0.80, 0.30);
    vec3 col = mix(red, yellow, smoothstep(0.20, 0.45, uHealth));
    col = mix(col, green, smoothstep(0.50, 0.75, uHealth));

    // puls sub prag (intra lin, ca sa nu sara culoarea)
    float low = 1.0 - smoothstep(uLow - 0.03, uLow, uHealth);
    col *= 1.0 + low * 0.35 * sin(uTime * 10.0);

    vec3 ghostCol = mix(col, vec3(1.0), 0.6);

    vec3 back = vec3(0.07, 0.08, 0.10);
    vec3 frame = vec3(0.55, 0.58, 0.65);
    vec3 bar = back;
    bar = mix(bar, ghostCol, ghost * seg);
    bar = mix(bar, col, filled * seg);

    vec3 color = mix(frame, bar, inner);
    color = mix(color, vec3(1.0), uFlash);

    FragColor = vec4(color * vColor, outer);
}
