#version 330 core

// Iluminarea PHONG: aceeasi formula ca in lit.vert, calculata pentru fiecare FRAGMENT,
// cu normala interpolata (sectiunea 5.2).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;   // P6*: (kc, kl, kq); (1, 0, 0) = fara atenuare (tasta G)
uniform bool uBlinn;         // P6*: Blinn-Phong in loc de Phong (tasta B)

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    // TODO 8.4: modelul Phong pe fragment (ambientala + difuza + speculara)
    vec3 N = normalize(vNormal);                    // interpolarea scurteaza vectorul: renormalizam
    vec3 toLight = uLightPos - vWorldPos;
    float d = length(toLight);                      // distanta pana la lumina (pentru atenuare)
    vec3 L = toLight / d;
    vec3 V = normalize(uViewPos - vWorldPos);

    // TODO 8.6* (b): atenuarea 1 / (kc + kl * d + kq * d^2); (1, 0, 0) => 1 (fara atenuare)
    float attenuation = 1.0 / (uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d);

    float diffuse = max(dot(N, L), 0.0);
    vec3 ambient = uKa * vBase;                     // ambientala: NU se atenueaza
    vec3 diff = uKd * diffuse * vBase * uLightColor;

    vec3 spec = vec3(0.0);
    if (diffuse > 0.0)
    {
        float s;
        if (uBlinn)
        {
            // TODO 8.6* (a): Blinn-Phong, cu vectorul de la jumatatea drumului H
            vec3 H = normalize(L + V);
            s = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
        }
        else
        {
            vec3 R = reflect(-L, N);
            s = pow(max(dot(R, V), 0.0), uShininess);
        }
        spec = uKs * s * uLightColor;
    }

    vec3 color = ambient + attenuation * (diff + spec);

    FragColor = vec4(color, 1.0);
}