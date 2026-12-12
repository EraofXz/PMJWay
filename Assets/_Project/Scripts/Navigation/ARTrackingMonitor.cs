using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Monitors ARCore session state and tracking quality, displaying a helpful
/// guidance message when ARCore is initializing or loses tracking (e.g. dark corridor).
/// </summary>
public class ARTrackingMonitor : MonoBehaviour
{
    [Header("UI Feedback (Optional)")]
    [Tooltip("Optional TextMeshPro text or banner to show AR tracking warnings.")]
    public TMP_Text trackingStatusText;

    [Tooltip("Optional GameObject banner/panel shown only when AR tracking is not ready.")]
    public GameObject trackingWarningBanner;

    private NotTrackingReason lastReason = NotTrackingReason.None;
    private ARSessionState lastState = ARSessionState.None;

    private void OnEnable()
    {
        ARSession.stateChanged += OnARSessionStateChanged;
    }

    private void OnDisable()
    {
        ARSession.stateChanged -= OnARSessionStateChanged;
    }

    private void Start()
    {
        UpdateTrackingFeedback(ARSession.state, ARSession.notTrackingReason);
    }

    private void Update()
    {
        if (ARSession.state != lastState || ARSession.notTrackingReason != lastReason)
        {
            UpdateTrackingFeedback(ARSession.state, ARSession.notTrackingReason);
        }
    }

    private void OnARSessionStateChanged(ARSessionStateChangedEventArgs args)
    {
        UpdateTrackingFeedback(args.state, ARSession.notTrackingReason);
    }

    private void UpdateTrackingFeedback(ARSessionState state, NotTrackingReason reason)
    {
        lastState = state;
        lastReason = reason;

        bool isTrackingGood = state == ARSessionState.SessionTracking && reason == NotTrackingReason.None;

        if (trackingWarningBanner != null)
        {
            trackingWarningBanner.SetActive(!isTrackingGood);
        }

        if (trackingStatusText == null) return;

        if (isTrackingGood)
        {
            trackingStatusText.text = string.Empty;
            return;
        }

        if (state == ARSessionState.SessionInitializing || reason == NotTrackingReason.Initializing)
        {
            trackingStatusText.text = "Halakan kamera ke lantai bercorak untuk kunci AR...";
            return;
        }

        switch (reason)
        {
            case NotTrackingReason.InsufficientLight:
                trackingStatusText.text = "Kawasan terlalu gelap—bergerak ke tempat lebih cerah.";
                break;
            case NotTrackingReason.InsufficientFeatures:
                trackingStatusText.text = "Halakan kamera ke lantai atau permukaan bercorak.";
                break;
            case NotTrackingReason.ExcessiveMotion:
                trackingStatusText.text = "Gerakkan telefon dengan lebih perlahan.";
                break;
            case NotTrackingReason.Unsupported:
                trackingStatusText.text = "Peranti ini tidak menyokong ARCore.";
                break;
            default:
                trackingStatusText.text = "Menyelaraskan penjejakan AR...";
                break;
        }
    }
}
