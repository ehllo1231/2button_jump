using UnityEngine;
using UnityEngine.Rendering;

public static class SpriteRendererPerformance
{
    public static void ApplyStatic2DSettings(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.shadowCastingMode = ShadowCastingMode.Off;
        spriteRenderer.receiveShadows = false;
        spriteRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        spriteRenderer.lightProbeUsage = LightProbeUsage.Off;
        spriteRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        spriteRenderer.allowOcclusionWhenDynamic = false;
    }
}
