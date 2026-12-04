// Paints the "where has something walked" texture. Run by GrassSystem.cs with Graphics.Blit.
// R,G = push direction on XZ.  B = how flattened (0..1), fades back to 0 over time.
Shader "Hidden/SwayingGrass/GrassTrail"
{
    Properties { _MainTex ("Previous", 2D) = "black" {} }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            #define MAX_STAMPS 32

            sampler2D _MainTex;
            float4 _Area;              // x,y = centre XZ, z = size in metres
            float4 _ScrollOffset;      // how far the area moved, in UV units
            float _Decay;
            int _StampCount;
            float4 _Stamps[MAX_STAMPS]; // x = world x, y = strength, z = world z, w = radius

            float4 frag(v2f_img i) : SV_Target
            {
                float2 prevUV = i.uv + _ScrollOffset.xy;
                float4 data = 0;
                if (all(prevUV > 0.0) && all(prevUV < 1.0))
                    data = tex2D(_MainTex, prevUV);
                data.b = max(0.0, data.b - _Decay);

                float2 world = _Area.xy + (i.uv - 0.5) * _Area.z;
                for (int s = 0; s < _StampCount; s++)
                {
                    float2 delta = world - _Stamps[s].xz;
                    float dist = length(delta);
                    float radius = _Stamps[s].w;
                    float amount = (1.0 - smoothstep(radius * 0.4, radius, dist)) * _Stamps[s].y;
                    if (amount > data.b)
                    {
                        data.rg = delta / max(dist, 1e-4);
                        data.b = amount;
                    }
                }
                return data;
            }
            ENDCG
        }
    }
}
