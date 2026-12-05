// IronFront/VertexLit - a deliberately tiny surface shader for the whole game.
//
// WHY THIS EXISTS
//   Unity's built-in "Standard" shader expands to 10,000+ shader variants.
//   Every variant is compiled for every target graphics API during an Android
//   build, which on a 2-core CI runner takes hours. Building this game against
//   Standard (or pinning it in Always-Included Shaders) hung two CI builds
//   (4h timeout, then a 2.5h cancel).
//
//   This shader has ONE pass, NO keywords and NO multi_compile directives, so
//   it produces a single variant. Build cost: effectively zero.
//
//   It is a surface shader, which generates Built-in Render Pipeline code -
//   exactly what this project needs.
//
// Keep this file minimal on purpose. Every extra directive can fail to
// compile on an older GLES3 driver and take the whole build down with it.

Shader "IronFront/VertexLit"
{
    Properties
    {
        // Mats.SetColor writes _Color for every material, so this is the only
        // property the whole game actually needs.
        _Color ("Main Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        CGPROGRAM
        // Lambert = diffuse from the directional light. noforwardadd keeps it
        // to one pass (no extra light passes). Unity applies fog and ambient
        // automatically for surface shaders.
        #pragma surface surf Lambert noforwardadd
        #pragma target 2.0

        fixed4 _Color;

        struct Input
        {
            // Unused members are fine; a surface shader needs at least one
            // Input field, and worldPos is the cheapest.
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutput o)
        {
            o.Albedo = _Color.rgb;
            o.Alpha = 1.0;
        }
        ENDCG
    }

    // Never render magenta: fall back to a flat colour if the surface shader
    // cannot compile on some exotic driver.
    FallBack "Unlit/Color"
}
