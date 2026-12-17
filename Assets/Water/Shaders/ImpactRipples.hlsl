//UNITY_SHADER_NO_UPGRADE
#ifndef WATER_IMPACT_RIPPLES_INCLUDED
#define WATER_IMPACT_RIPPLES_INCLUDED

#define IMPACT_COUNT 32   // same as WaterImpacts.Capacity
float4 _WaterImpacts[IMPACT_COUNT];

void ImpactRipples_float(float3 PositionWS, float WaterTime, float4 Shape, float FoamWidth, out float Foam, out float3 NormalTS) {
    float2 slope = float2(0, 0);   // sum of slopes from all impacts
    Foam = 0;
    for (int i = 0; i < IMPACT_COUNT; i++) {
        float4 impact = _WaterImpacts[i];
        float age = WaterTime - impact.z;
        if (impact.w == 0 || age < 0 || age >= Shape.y) continue;
        float strength = abs(impact.w) * (1 - age / Shape.y);   // strength fades over time
        float2 offset = PositionWS.xz - impact.xy;
        float r = length(offset);
        float delta = r - Shape.x * age;                     // distance from the ripple front
        float foam = impact.w > 0 ? step(abs(delta), FoamWidth * strength) : 0;
        Foam = max(Foam, foam);

        if (abs(delta) < Shape.z) {
            float dhdr = -strength * Shape.w * sin(3.14159265 * delta / Shape.z);   // slope along the radius
            slope += dhdr * offset / max(r, 0.0001);                             // distribute to x, z
        }
    }

    NormalTS = normalize(float3(-slope.x, -slope.y, 1));
}

#endif // WATER_IMPACT_RIPPLES_INCLUDED
