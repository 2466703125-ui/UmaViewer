// The caller shades the secondary hit, so the pipeline needs no recursion.
struct CourseHit
{
    float travel;
    float3 normal;
    float3 albedo;
};
