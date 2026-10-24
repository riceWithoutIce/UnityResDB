namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlAnimationContext
{
    Other, DocumentRoot, AnimationClip, Family, Descriptor, Curve,
    Keyframes, Keyframe, Components
}

// Container identity, not a rendered path/prefix. Generic validation runs first;
// these guards add opt-in shape rejection without buffering or replaying nodes.
internal static class UnityYamlAnimationSemantics
{
    public static UnityYamlAnimationContext Child(UnityYamlAnimationContext parent,
        string? key, bool documentRoot, long classId, bool mapping)
    {
        if (documentRoot) return UnityYamlAnimationContext.DocumentRoot;
        switch (parent)
        {
            case UnityYamlAnimationContext.DocumentRoot:
                return classId == 74 && key == "AnimationClip" && mapping
                    ? UnityYamlAnimationContext.AnimationClip : UnityYamlAnimationContext.Other;
            case UnityYamlAnimationContext.AnimationClip:
                return key is "m_RotationCurves" or "m_EulerCurves" or "m_PositionCurves" or "m_ScaleCurves" && !mapping
                    ? UnityYamlAnimationContext.Family : UnityYamlAnimationContext.Other;
            case UnityYamlAnimationContext.Family:
                return mapping ? UnityYamlAnimationContext.Descriptor : UnityYamlAnimationContext.Other;
            case UnityYamlAnimationContext.Descriptor:
                return key == "curve" && mapping ? UnityYamlAnimationContext.Curve : UnityYamlAnimationContext.Other;
            case UnityYamlAnimationContext.Curve when key == "m_Curve":
                if (mapping) Reject();
                return UnityYamlAnimationContext.Keyframes;
            case UnityYamlAnimationContext.Keyframes:
                if (!mapping) Reject();
                return UnityYamlAnimationContext.Keyframe;
            case UnityYamlAnimationContext.Keyframe:
                if (!mapping || !Field(key)) Reject();
                return UnityYamlAnimationContext.Components;
            case UnityYamlAnimationContext.Components:
                Reject();
                break;
        }
        return UnityYamlAnimationContext.Other;
    }

    public static void Scalar(UnityYamlAnimationContext context, bool isKey,
        string? pendingKey, string value)
    {
        if (context == UnityYamlAnimationContext.Curve && !isKey && pendingKey == "m_Curve" ||
            context == UnityYamlAnimationContext.Keyframes ||
            context == UnityYamlAnimationContext.Keyframe && isKey && !Field(value) ||
            context == UnityYamlAnimationContext.Components && isKey && value is not ("x" or "y" or "z" or "w"))
            Reject();
    }

    public static bool IsPayload(UnityYamlAnimationContext context) =>
        context is UnityYamlAnimationContext.Keyframes or UnityYamlAnimationContext.Keyframe or UnityYamlAnimationContext.Components;

    private static bool Field(string? key) => key is "serializedVersion" or "time" or "value" or
        "inSlope" or "outSlope" or "tangentMode" or "weightedMode" or "inWeight" or "outWeight";

    private static void Reject() => throw new UnityYamlParseException(
        "animation_candidate_shape", "AnimationClip numeric keyframe payload has an unsupported shape.");
}
