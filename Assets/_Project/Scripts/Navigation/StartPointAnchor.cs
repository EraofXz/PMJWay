using UnityEngine;

/// <summary>
/// Represents a manual starting point (anchor) in PMJWay,
/// such as a block entrance, staircase, or corridor landmark.
/// Attach this script to an empty GameObject placed at the real-world entry point.
/// </summary>
public class StartPointAnchor : MonoBehaviour
{
    [Header("Location Metadata")]
    [Tooltip("Readable name shown in the Start Point dropdown (e.g., Pintu Masuk Utama).")]
    public string anchorName = "Pintu Masuk Utama";

    [Tooltip("Building or block name (e.g., Blok A, Blok B).")]
    public string blockName = "Blok A";

    [Tooltip("Floor level (e.g., Tingkat G, Tingkat 1, Tingkat 2).")]
    public string floorLevel = "Tingkat 1";

    [Header("Position & Orientation")]
    [Tooltip("Optional custom Transform. If left empty, this GameObject's own Transform is used.")]
    [SerializeField] private Transform anchorTransform;

    /// <summary>
    /// Public property to safely get the Transform of this anchor.
    /// </summary>
    public Transform AnchorTransform => anchorTransform != null ? anchorTransform : transform;

    private void Awake()
    {
        // If no separate Transform was assigned in the Inspector, default to this GameObject's Transform.
        if (anchorTransform == null)
        {
            anchorTransform = transform;
        }
    }

    /// <summary>
    /// Returns a clean landmark/room-first label for UI dropdowns (e.g., "Pintu Masuk Utama (Aras Bawah)").
    /// </summary>
    public string GetDisplayLabel()
    {
        string primary = !string.IsNullOrWhiteSpace(anchorName)
            ? anchorName.Trim()
            : (!string.IsNullOrWhiteSpace(blockName) ? blockName.Trim() : gameObject.name);

        if (!string.IsNullOrWhiteSpace(floorLevel))
        {
            return $"{primary} ({floorLevel.Trim()})";
        }

        return primary;
    }

    /// <summary>
    /// Draws a visual marker in the Unity Scene view (editor only) so you can easily
    /// see where this start anchor sits and which direction (blue forward arrow) it faces.
    /// </summary>
    private void OnDrawGizmos()
    {
        Transform t = anchorTransform != null ? anchorTransform : transform;

        // Cyan sphere marks the anchor position (matches PMJWay theme)
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(t.position, 0.35f);

        // Yellow line shows the forward direction the user faces when standing here
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(t.position, t.forward * 1.5f);
    }
}
