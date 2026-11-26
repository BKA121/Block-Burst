// Năng lượng truyền trên bề mặt block, dùng chung cho thân block và lớp bọc.
// Include sau khi đã khai báo _EnergyColor, _EnergyOrigin, _EnergyRadius, _EnergyAmount.
#ifndef BLOCKBURST_ENERGY_INCLUDED
#define BLOCKBURST_ENERGY_INCLUDED

float Hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

// Năng lượng lan trên bề mặt như dòng điện: mép sóng lởm chởm và các tia mảnh phía sau.
half3 Energy(half3 color, float2 position)
{
    float t = _Time.y;
    float coarse = Noise(position * 2.6 + float2(t * 7.0, -t * 4.0));
    float fine = Noise(position * 5.2 - float2(t * 5.0, t * 8.0));
    float d = distance(position, _EnergyOrigin.xy) + (coarse - 0.5) * 0.5;
    half front = 1.0 - smoothstep(0.0, 0.3, abs(d - _EnergyRadius));
    half inside = 1.0 - smoothstep(_EnergyRadius - 0.15, _EnergyRadius + 0.05, d);
    half veins = pow(saturate(1.0 - abs(coarse + fine - 1.0) * 4.0), 3.0);

    half energy = (front + inside * (0.22 + veins * 1.1)) * _EnergyAmount;
    color = lerp(color, _EnergyColor.rgb, saturate(energy));
    // Lõi trắng ở mép sóng và trên các tia.
    color += saturate((front * 0.9 + inside * veins) * _EnergyAmount - 0.35) * 0.75;
    return color;
}

#endif
