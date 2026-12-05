using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public sealed class P2PuzzleManager : MonoBehaviour
{
    [Serializable]
    public sealed class ShadowTarget
    {
        public Transform objectRoot;
        public Transform targetLight;

        [Tooltip("Center of the outline area on the wall: Y, Z")]
        public Vector2 wallCenterYZ;

        [NonSerialized] public bool solved;
        [NonSerialized] public float heldTime;
        [NonSerialized] public Material material;
        [NonSerialized] public Texture2D texture;
        [NonSerialized] public GameObject outlineObject;
        [NonSerialized] public List<Vector3> outlinePoints;
        [NonSerialized] public Vector3 goalPosition;
        [NonSerialized] public Vector3 goalDirection;
    }

    [Header("References")]
    [SerializeField] private FlashlightController flashlight;
    [SerializeField] private Material outlineMaterial;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private ShadowTarget[] targets = new ShadowTarget[3];

    [Header("Wall")]
    [SerializeField] private float wallX = 7.4f;
    [SerializeField] private float areaSize = 2.6f;

    [Header("Matching")]
    [SerializeField] private float positionTolerance = 0.12f;
    [SerializeField] private float directionTolerance = 8f;
    [SerializeField] private float holdDuration = 0.7f;

    [Header("Events")]
    [SerializeField] private UnityEvent onSolved = new UnityEvent();

    public bool IsSolved { get; private set; }

    private bool ready;
    private const int Resolution = 256;

    private void Start()
    {
        if (flashlight == null || outlineMaterial == null ||
            targets == null || targets.Length != 3)
        {
            FailSetup("Assign the flashlight, outline material and 3 targets.");
            return;
        }

        foreach (ShadowTarget target in targets)
        {
            if (target == null || target.objectRoot == null ||
                target.targetLight == null)
            {
                FailSetup("Each target needs Object Root and Target Light.");
                return;
            }
        }

        Physics.SyncTransforms();

        foreach (ShadowTarget target in targets)
        {
            target.goalPosition = target.targetLight.position;
            target.goalDirection = target.targetLight.forward;

            if (!BuildOutline(target))
            {
                FailSetup("Outline is empty or clipped. Check wall, object and light positions.");
                return;
            }
        }

        ready = true;
        ResetPuzzle();
    }

    private void FailSetup(string message)
    {
        Debug.LogError("P2: " + message, this);

        if (feedbackText != null)
            feedbackText.text = "P2 setup error. Check Console.";

        enabled = false;
    }

    private Vector3 WallPoint(ShadowTarget target, int x, int y)
    {
        float u = (x + 0.5f) / Resolution;
        float v = (y + 0.5f) / Resolution;

        // Quad rotated Y=90: screen horizontal axis points toward -Z.
        return new Vector3(
            wallX,
            target.wallCenterYZ.x + (v - 0.5f) * areaSize,
            target.wallCenterYZ.y - (u - 0.5f) * areaSize
        );
    }

    private bool BuildOutline(ShadowTarget target)
    {
        Collider[] colliders =
            target.objectRoot.GetComponentsInChildren<Collider>();

        bool[] shadow = new bool[Resolution * Resolution];
        bool clipped = false;
        int filledCount = 0;

        for (int y = 0; y < Resolution; y++)
        {
            for (int x = 0; x < Resolution; x++)
            {
                Vector3 point = WallPoint(target, x, y);
                Vector3 delta = point - target.goalPosition;
                float distance = delta.magnitude;
                Ray ray = new Ray(target.goalPosition, delta.normalized);

                foreach (Collider col in colliders)
                {
                    if (!col.enabled || col.isTrigger)
                        continue;

                    if (col.Raycast(ray, out _, distance))
                    {
                        shadow[y * Resolution + x] = true;
                        filledCount++;

                        if (x == 0 || y == 0 ||
                            x == Resolution - 1 || y == Resolution - 1)
                            clipped = true;

                        break;
                    }
                }
            }
        }

        if (filledCount == 0 || clipped)
            return false;

        Color32[] pixels = new Color32[shadow.Length];
        target.outlinePoints = new List<Vector3>();

        // Draw the inside boundary of the combined silhouette.
        for (int y = 1; y < Resolution - 1; y++)
        {
            for (int x = 1; x < Resolution - 1; x++)
            {
                int index = y * Resolution + x;

                if (!shadow[index])
                    continue;

                bool edge =
                    !shadow[index - 1] ||
                    !shadow[index + 1] ||
                    !shadow[index - Resolution] ||
                    !shadow[index + Resolution];

                if (!edge)
                    continue;

                target.outlinePoints.Add(WallPoint(target, x, y));

                // Slightly thicken the visible outline.
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        pixels[(y + dy) * Resolution + x + dx] =
                            new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        target.texture = new Texture2D(
            Resolution, Resolution, TextureFormat.RGBA32, false
        );

        target.texture.wrapMode = TextureWrapMode.Clamp;
        target.texture.filterMode = FilterMode.Bilinear;
        target.texture.SetPixels32(pixels);
        target.texture.Apply();

        target.material = new Material(outlineMaterial);
        target.material.SetTexture("_BaseMap", target.texture);

        target.outlineObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        target.outlineObject.name = "Outline_" + target.objectRoot.name;
        target.outlineObject.transform.SetParent(transform, false);

        target.outlineObject.transform.SetPositionAndRotation(
            new Vector3(
                wallX - 0.015f,
                target.wallCenterYZ.x,
                target.wallCenterYZ.y
            ),
            Quaternion.Euler(0f, 90f, 0f)
        );

        target.outlineObject.transform.localScale =
            new Vector3(areaSize, areaSize, 1f);

        Collider quadCollider = target.outlineObject.GetComponent<Collider>();
        quadCollider.enabled = false;
        Destroy(quadCollider);

        Renderer renderer = target.outlineObject.GetComponent<Renderer>();
        renderer.sharedMaterial = target.material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return target.outlinePoints.Count > 0;
    }

    private void Update()
    {
        if (!ready || IsSolved)
            return;

        foreach (ShadowTarget target in targets)
        {
            if (target.solved)
                continue;

            bool matches = Matches(target);

            target.heldTime = matches
                ? target.heldTime + Time.deltaTime
                : 0f;

            if (target.heldTime >= holdDuration)
            {
                target.solved = true;
                target.material.SetColor("_BaseColor", Color.green);
            }
        }

        int completed = 0;

        foreach (ShadowTarget target in targets)
        {
            if (target.solved)
                completed++;
        }

        if (completed == targets.Length)
        {
            IsSolved = true;
            UpdateFeedback();
            onSolved.Invoke();
            return;
        }

        UpdateFeedback();
    }

    private bool Matches(ShadowTarget target)
    {
        if (!flashlight.IsOn || flashlight.LightIntensity <= 0f)
            return false;

        Vector3 position = flashlight.LightPosition;
        Vector3 direction = flashlight.LightDirection.normalized;

        if (Vector3.Distance(position, target.goalPosition) >
            positionTolerance)
            return false;

        // Ignore flashlight roll: a circular spotlight is roll-symmetric.
        if (Vector3.Angle(direction, target.goalDirection) >
            directionTolerance)
            return false;

        // The whole outline must also lie inside the spotlight and range.
        foreach (Vector3 point in target.outlinePoints)
        {
            Vector3 delta = point - position;
            float distance = delta.magnitude;

            if (distance >= flashlight.LightRange || distance < 0.001f)
                return false;

            float cosine = Vector3.Dot(direction, delta / distance);

            if (cosine < flashlight.CosOuterHalfAngle + 0.01f)
                return false;
        }

        return true;
    }

    private void UpdateFeedback()
    {
        if (feedbackText == null)
            return;

        if (IsSolved)
        {
            feedbackText.color = Color.green;
            feedbackText.text =
                "Correct! P2 complete.\n<size=180%>3</size>";
            return;
        }

        feedbackText.color = Color.white;
        feedbackText.text = "P2. Match each shadow to its outline.";

        for (int i = 0; i < targets.Length; i++)
        {
            ShadowTarget target = targets[i];

            string state = target.solved
                ? "DONE"
                : target.heldTime > 0f
                    ? "Hold..."
                    : "Not complete";

            feedbackText.text += $"\n{i + 1}: {state}";
        }
    }

    [ContextMenu("Reset Puzzle")]
    public void ResetPuzzle()
    {
        if (!ready)
            return;

        IsSolved = false;

        foreach (ShadowTarget target in targets)
        {
            target.solved = false;
            target.heldTime = 0f;
            target.material.SetColor("_BaseColor", Color.yellow);
        }

        UpdateFeedback();
    }

    private void OnDisable()
    {
        if (targets == null)
            return;

        foreach (ShadowTarget target in targets)
        {
            if (target != null)
                target.heldTime = 0f;
        }
    }

    private void OnDestroy()
    {
        if (targets == null)
            return;

        foreach (ShadowTarget target in targets)
        {
            if (target == null)
                continue;

            if (target.outlineObject != null)
                Destroy(target.outlineObject);

            if (target.material != null)
                Destroy(target.material);

            if (target.texture != null)
                Destroy(target.texture);
        }
    }
}