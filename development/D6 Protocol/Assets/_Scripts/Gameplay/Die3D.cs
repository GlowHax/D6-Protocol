using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class Die3D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeshRenderer dieRenderer;
    [SerializeField] private GameObject selectionLightRing; // Decal / Quad underneath on table
    [SerializeField] private Material inactiveMaterial;
    [SerializeField] private Material selectedMaterial; // High emissive neon material

    [Header("Zero-G Roll Settings")]
    [SerializeField] private float floatHeight = 0.35f;      // How high to hover above table
    [SerializeField] private float floatDuration = 1.2f;    // Hover time before dropping
    [SerializeField] private float spinSpeed = 720f;        // Spin speed in degrees/sec
    [SerializeField] private float dropForce = 5f;          // Downward slam force
    [SerializeField] private float settleTimeout = 4f;      // Max physics wait time

    public int DieIndex { get; private set; }
    public int OwnerPlayerIndex { get; private set; } // 0 = Player1, 1 = Player2
    public bool IsSelected { get; private set; }
    public bool IsRolling { get; private set; }
    public DieFaceType CurrentFaceType { get; private set; }

    private Rigidbody rb;
    private Vector3 initialTablePosition;
    private Quaternion initialRotation;

    // Upward vectors for die faces (local to 6-sided die mesh)
    private static readonly Vector3[] FaceNormals = new Vector3[]
    {
        Vector3.up,      // Face 0 (e.g. Strike)
        Vector3.down,    // Face 1 (e.g. Pulse)
        Vector3.left,    // Face 2 (e.g. Brace)
        Vector3.right,   // Face 3 (e.g. Deflect)
        Vector3.forward, // Face 4 (e.g. Siphon)
        Vector3.back     // Face 5 (e.g. Favor Gold)
    };

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        initialTablePosition = transform.position;
        initialRotation = transform.rotation;

        if (selectionLightRing != null)
            selectionLightRing.SetActive(false);
    }

    public void Setup(int dieIndex, int playerIndex)
    {
        DieIndex = dieIndex;
        OwnerPlayerIndex = playerIndex;
        SetSelected(false);
    }

    // -------------------------------------------------------------------------
    // ZERO-G ROLL SEQUENCE
    // -------------------------------------------------------------------------

    public void Roll(int targetFaceIndex, Action<int> onRollComplete)
    {
        if (IsRolling) return;
        StartCoroutine(ZeroGRollRoutine(targetFaceIndex, onRollComplete));
    }

    private IEnumerator ZeroGRollRoutine(int targetFaceIndex, Action<int> onRollComplete)
    {
        IsRolling = true;
        rb.isKinematic = true;

        Vector3 startPos = transform.position;
        Vector3 targetHoverPos = startPos + Vector3.up * floatHeight;

        // 1. Float up slowly
        float elapsed = 0f;
        while (elapsed < floatDuration * 0.3f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / (floatDuration * 0.3f));
            transform.position = Vector3.Lerp(startPos, targetHoverPos, t);
            transform.Rotate(Vector3.up * (spinSpeed * 0.5f) * Time.deltaTime, Space.World);
            yield return null;
        }

        // 2. Smooth Zero-G Spin while floating
        elapsed = 0f;
        Vector3 randomAxis = UnityEngine.Random.onUnitSphere;
        while (elapsed < floatDuration * 0.7f)
        {
            elapsed += Time.deltaTime;
            transform.Rotate(randomAxis * spinSpeed * Time.deltaTime, Space.World);
            yield return null;
        }

        // Pre-rotate so the physics drop naturally lands on targetFaceIndex
        Quaternion dropOrientation = CalculateRotationForFace(targetFaceIndex);
        transform.rotation = dropOrientation;

        // 3. Drop down with force
        rb.isKinematic = false;
        rb.AddForce(Vector3.down * dropForce, ForceMode.Impulse);
        rb.AddTorque(UnityEngine.Random.insideUnitSphere * 2f, ForceMode.Impulse);

        // 4. Wait for physics to settle on the table
        float timeout = 0f;
        while (!rb.IsSleeping() && rb.linearVelocity.magnitude > 0.05f && timeout < settleTimeout)
        {
            timeout += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        // Verify resting face
        int rolledFace = DetermineUpwardFace();
        IsRolling = false;

        onRollComplete?.Invoke(rolledFace);
    }

    private Quaternion CalculateRotationForFace(int faceIndex)
    {
        Vector3 targetUpLocal = FaceNormals[Mathf.Clamp(faceIndex, 0, 5)];
        return Quaternion.FromToRotation(targetUpLocal, Vector3.up);
    }

    private int DetermineUpwardFace()
    {
        float maxDot = -1f;
        int bestFace = 0;

        for (int i = 0; i < FaceNormals.Length; i++)
        {
            Vector3 worldNormal = transform.TransformDirection(FaceNormals[i]);
            float dot = Vector3.Dot(worldNormal, Vector3.up);
            if (dot > maxDot)
            {
                maxDot = dot;
                bestFace = i;
            }
        }
        return bestFace;
    }

    // -------------------------------------------------------------------------
    // SELECTION & INTERACTION (Diegetic Highlight)
    // -------------------------------------------------------------------------

    public void SetSelected(bool selected)
    {
        IsSelected = selected;

        // Update material & light ring
        if (dieRenderer != null)
        {
            dieRenderer.material = selected ? selectedMaterial : inactiveMaterial;
        }

        if (selectionLightRing != null)
        {
            selectionLightRing.SetActive(selected);
        }
    }

    private void OnMouseEnter()
    {
        if (IsRolling || !NetworkGameBridge.Instance.IsMyTurn) return;
        if (OwnerPlayerIndex != NetworkGameBridge.Instance.LocalPlayerIndex) return;

        // Subtle hover lift or glow
        transform.position += Vector3.up * 0.02f;
    }

    private void OnMouseExit()
    {
        if (IsRolling || !NetworkGameBridge.Instance.IsMyTurn) return;
        if (OwnerPlayerIndex != NetworkGameBridge.Instance.LocalPlayerIndex) return;

        // Lower back down
        transform.position = new Vector3(transform.position.x, initialTablePosition.y, transform.position.z);
    }

    private void OnMouseDown()
    {
        if (IsRolling || !NetworkGameBridge.Instance.IsMyTurn) return;
        if (OwnerPlayerIndex != NetworkGameBridge.Instance.LocalPlayerIndex) return;

        bool nextState = !IsSelected;
        SetSelected(nextState);

        // Sync state across the network
        NetworkGameBridge.Instance.RequestSetDieSelection(DieIndex, nextState);
    }
}