Shader "Hidden/Sapporo/Visibility"
{
    SubShader
    {
        Pass
        {
            Name "SapporoVisibility"
            Tags { "LightMode" = "SapporoVisibility" }
            HLSLPROGRAM
            #pragma raytracing SapporoVisibility
            #include "UnityRayTracingMeshUtils.cginc"
            #include "CourseHit.hlsl"
            struct Attributes { float2 barycentrics; };
            [shader("closesthit")]
            void HitSurface(inout CourseHit payload, Attributes attr)
            {
                payload.travel=RayTCurrent();
                uint3 tri=UnityRayTracingFetchTriangleIndices(PrimitiveIndex());
                float3 a=UnityRayTracingFetchVertexAttribute3(tri.x,kVertexAttributePosition);
                float3 b=UnityRayTracingFetchVertexAttribute3(tri.y,kVertexAttributePosition);
                float3 c=UnityRayTracingFetchVertexAttribute3(tri.z,kVertexAttributePosition);
                float3 n=mul(cross(b-a,c-a),(float3x3)WorldToObject3x4());
                n*=rsqrt(max(1e-24,dot(n,n)));
                payload.normal=dot(n,WorldRayDirection())>0 ? -n : n;
                uint id=InstanceID();
                float3 tint;
                if(id==1)
                {
                    // Ground uses the per-triangle surface ID from TrackSurface.
                    float k=UnityRayTracingFetchVertexAttribute2(tri.x,kVertexAttributeTexCoord0).x;
                    tint=k==1 || k==3 ? float3(.35,.52,.19) :
                         k==2 ? float3(.68,.53,.38) : float3(.51,.46,.39);
                }
                else if(id==2) tint=float3(.24,.41,.50);
                else
                {
                    float3 weights=float3(1-attr.barycentrics.x-attr.barycentrics.y,attr.barycentrics);
                    tint=weights.x*UnityRayTracingFetchVertexAttribute3(tri.x,kVertexAttributeColor)
                        +weights.y*UnityRayTracingFetchVertexAttribute3(tri.y,kVertexAttributeColor)
                        +weights.z*UnityRayTracingFetchVertexAttribute3(tri.z,kVertexAttributeColor);
                    tint*=float3(id>>16,(id>>8)&255,id&255)/255.0;
                }
                payload.albedo=clamp(tint*tint,.012,.84);
            }
            ENDHLSL
        }
    }
}
