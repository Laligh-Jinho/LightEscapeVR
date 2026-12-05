using UnityEngine;

[DisallowMultipleComponent]
public sealed class FlashlightShaderBridge : MonoBehaviour
{
    [SerializeField] private FlashlightController flashlight;

    private static readonly int PositionId =
        Shader.PropertyToID("_PuzzleLightPosition");

    private static readonly int DirectionId =
        Shader.PropertyToID("_PuzzleLightDirection");

    private static readonly int ColorId =
        Shader.PropertyToID("_PuzzleLightColor");

    private static readonly int SettingsId =
        Shader.PropertyToID("_PuzzleLightSettings");

    private void Awake()
    {
        if (flashlight == null)
            flashlight = GetComponent<FlashlightController>();
    }

    private void LateUpdate()
    {
        if (flashlight == null)
        {
            ClearLight();
            return;
        }

        Vector3 position = flashlight.LightPosition;
        Vector3 direction = flashlight.LightDirection;

        Shader.SetGlobalVector(PositionId,
            new Vector4(position.x, position.y, position.z, 1f));

        Shader.SetGlobalVector(DirectionId,
            new Vector4(direction.x, direction.y, direction.z, 0f));

        Color color = flashlight.LightColor;

        if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            color = color.linear;

        Shader.SetGlobalColor(ColorId, color);

        // x: intensity, y: range
        // z: cos(inner half angle), w: cos(outer half angle)
        Shader.SetGlobalVector(SettingsId, new Vector4(
            flashlight.IsOn ? flashlight.LightIntensity : 0f,
            flashlight.LightRange,
            flashlight.CosInnerHalfAngle,
            flashlight.CosOuterHalfAngle
        ));
    }

    private void OnDisable()
    {
        ClearLight();
    }

    private void ClearLight()
    {
        Shader.SetGlobalVector(SettingsId, Vector4.zero);
    }
}