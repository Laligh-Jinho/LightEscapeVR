using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Unity 6 / XR Interaction Toolkit 3.x
// Attach to the Flashlight root, alongside Rigidbody and XR Grab Interactable.
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public sealed class FlashlightController : MonoBehaviour
{
    [Header("Light reference")]
    [SerializeField] private Light spotLight;
    [SerializeField] private bool startOn = true;

    [Header("Recovery")]
    [SerializeField] private float resetBelowY = -3f;

    private XRGrabInteractable grab;
    private Rigidbody body;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool requestedOn;

    // Read the real Light, so puzzles can share the same source of truth.
    // These properties expose data; shader integration is a later step.
    public bool IsOn => isActiveAndEnabled && spotLight != null
                        && spotLight.isActiveAndEnabled;
    public Vector3 LightPosition => spotLight != null
        ? spotLight.transform.position : transform.position;
    public Vector3 LightDirection => spotLight != null
        ? spotLight.transform.forward : transform.forward;
    public Color LightColor => spotLight != null ? spotLight.color : Color.black;
    public float LightIntensity => IsOn ? spotLight.intensity : 0f;
    public float LightRange => spotLight != null ? spotLight.range : 0f;
    public float CosInnerHalfAngle => spotLight != null
        ? Mathf.Cos(spotLight.innerSpotAngle * 0.5f * Mathf.Deg2Rad) : 1f;
    public float CosOuterHalfAngle => spotLight != null
        ? Mathf.Cos(spotLight.spotAngle * 0.5f * Mathf.Deg2Rad) : 1f;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        startPosition = transform.position;
        startRotation = transform.rotation;
        requestedOn = startOn;

        if (spotLight == null || spotLight.type != LightType.Spot)
        {
            Debug.LogError("FlashlightController: Assign a Spot Light in the Inspector.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (grab == null || spotLight == null || spotLight.type != LightType.Spot)
            return;

        grab.activated.AddListener(OnActivated);
        spotLight.enabled = requestedOn;
    }

    private void OnDisable()
    {
        if (grab != null)
            grab.activated.RemoveListener(OnActivated);
        if (spotLight != null)
            spotLight.enabled = false;
    }

    private void OnActivated(ActivateEventArgs args)
    {
        if (grab.isSelected)
            ToggleLight();
    }

    public void ToggleLight()
    {
        SetLight(!requestedOn);
    }

    public void SetLight(bool on)
    {
        requestedOn = on;
        if (spotLight != null)
            spotLight.enabled = on && isActiveAndEnabled;
    }

    private void Update()
    {
        if (!grab.isSelected && transform.position.y < resetBelowY)
            ResetToStart();
    }

    [ContextMenu("Reset To Start (Play Mode)")]
    public void ResetToStart()
    {
        if (!Application.isPlaying || body == null || grab == null || grab.isSelected)
            return;

        // Unity 6 calls the velocity property linearVelocity.
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.position = startPosition;
        body.rotation = startRotation;
        transform.SetPositionAndRotation(startPosition, startRotation);
    }
}
