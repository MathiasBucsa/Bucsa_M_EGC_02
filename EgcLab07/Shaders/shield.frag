#version 330 core

// Tema B: scutul, o sfera transparenta cu benzi de energie care se misca.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform float uShield;    // 0 = oprit, 1 = pornit (tranzitie lina)
uniform float uFlash;     // 1 cand scutul primeste o lovitura, apoi scade spre 0
uniform float uBands;     // numarul de benzi de la un pol la altul
uniform float uSpeed;     // viteza benzilor
uniform vec3 uColor;

out vec4 FragColor;

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    float band = pow(0.5 + 0.5 * sin(6.2831853 * (vUV.y * uBands - uTime * uSpeed)), 4.0);
    float ripple = 0.5 + 0.5 * sin(6.2831853 * (vUV.x * 6.0 + uTime * uSpeed * 0.3));
    float energy = band * (0.6 + 0.4 * ripple);

    vec3 color = mix(uColor, vec3(1.0), 0.8 * uFlash + 0.35 * energy);
    float alpha = uShield * (0.10 + 0.55 * energy + 0.6 * uFlash);
    FragColor = vec4(color * vColor, clamp(alpha, 0.0, 1.0));
}
