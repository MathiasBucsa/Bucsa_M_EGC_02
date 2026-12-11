#version 330 core

// Scena de noapte (tema, varianta A): iluminare Phong / Blinn-Phong pe FRAGMENT, in WORLD SPACE,
// cu trei feluri de lumina:
//   - luna: lumina DIRECTIONALA (o singura directie, aceeasi peste tot, fara atenuare);
//   - felinarele: 4 lumini PUNCTIFORME cu atenuare (pozitii si intensitati in tablouri de uniforme);
//   - lanterna: lumina SPOT legata de camera, doar in interiorul unui con, cu marginea neteda.
// Vertex shaderul este phong.vert (trimite vWorldPos, vNormal, vBase).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uViewPos;          // uniforma cadrului: pozitia camerei (si a lanternei)
uniform bool uBlinn;            // uniforma cadrului: tasta B

uniform vec3 uMoonDir;          // directia in care MERG razele lunii (spre sol)
uniform vec3 uLampPos[4];       // pozitiile felinarelor
uniform float uLampIntensity[4];// intensitatile felinarelor (0 = stins, 1 = aprins)
uniform vec3 uTorchDir;         // directia lanternei: din camera spre tinta
uniform float uTorchOn;         // lanterna pornita / oprita (0..1, tranzitie)

// Materialul (parametri reglabili cu sagetile)
uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;
uniform float uMoon;            // intensitatea lunii
uniform float uTorchStrength;   // intensitatea lanternei

out vec4 FragColor;

// Difuza + speculara pentru O SINGURA lumina: L = directia spre lumina, light = culoarea ei
// (inmultita cu intensitatea). Speculara are culoarea luminii, nu a obiectului.
vec3 shade(vec3 N, vec3 V, vec3 L, vec3 light, vec3 base)
{
    float diffuse = max(dot(N, L), 0.0);
    vec3 color = uKd * diffuse * base * light;
    if (diffuse > 0.0)
    {
        float s;
        if (uBlinn)
        {
            vec3 H = normalize(L + V);
            s = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
        }
        else
        {
            vec3 R = reflect(-L, N);
            s = pow(max(dot(R, V), 0.0), uShininess);
        }
        color += uKs * s * light;
    }
    return color;
}

void main()
{
    vec3 N = normalize(vNormal);                 // normala interpolata se normalizeaza din nou
    vec3 V = normalize(uViewPos - vWorldPos);

    vec3 moonColor = vec3(0.45, 0.55, 0.9);      // alb-albastrui, slab
    vec3 lampColor = vec3(1.0, 0.75, 0.45) * 2.0;// galben-portocaliu, cald
    vec3 torchColor = vec3(1.0, 0.98, 0.9);

    // ambientala: nu se atenueaza; are culoarea cerului de noapte
    vec3 color = uKa * vBase * moonColor;

    // 1. luna: directionala, L este aceeasi peste tot, fara atenuare
    vec3 Lm = normalize(-uMoonDir);
    color += shade(N, V, Lm, moonColor * uMoon, vBase);

    // 2. felinarele: punctiforme, cu atenuare 1 / (kc + kl * d + kq * d^2)
    for (int i = 0; i < 4; i++)
    {
        vec3 toLamp = uLampPos[i] - vWorldPos;
        float d = length(toLamp);
        float attenuation = 1.0 / (1.0 + 0.09 * d + 0.032 * d * d);
        color += attenuation * shade(N, V, toLamp / d, lampColor * uLampIntensity[i], vBase);
    }

    // 3. lanterna: spot, pleaca din pozitia camerei, doar in interiorul conului
    vec3 toTorch = uViewPos - vWorldPos;
    float dt = length(toTorch);
    vec3 Lt = toTorch / dt;
    float cosOuter = cos(radians(24.0));         // marginea conului
    float cosInner = cos(radians(14.0));         // inauntru lumina este plina
    float spot = smoothstep(cosOuter, cosInner, dot(-Lt, normalize(uTorchDir)));
    float attenuationTorch = 1.0 / (1.0 + 0.02 * dt + 0.003 * dt * dt);
    color += uTorchOn * uTorchStrength * spot * attenuationTorch * shade(N, V, Lt, torchColor, vBase);

    FragColor = vec4(color, 1.0);
}