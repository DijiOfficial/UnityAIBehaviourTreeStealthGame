using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;
using Unity.Behavior;

// todo: Un/Registering should be done via events
public class ScreenSpaceUIIndicatorManager : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private RectTransform hudParent;
    [SerializeField] private GameObject indicatorPrefab;
    [SerializeField] private GameObject markerPrefab;
    [SerializeField] private Camera uiCamera;

    [Header("Visual Settings")]
    [SerializeField] private float screenEdgePadding = 40f;

    private readonly Dictionary<BehaviorGraphAgent, IndicatorEntry> _indicators = new();
    private readonly Dictionary<BehaviorGraphAgent, MarkerEntry> _markers = new();

    private void Awake()
    {
        if (hudParent == null)
            hudParent = GetComponent<RectTransform>();

        if (uiCamera == null)
            uiCamera = Camera.main;
    }

    private void Update()
    {
        if (_indicators.Count == 0 && _markers.Count == 0)
            return;

        float canvasWidth = hudParent.rect.width;
        float canvasHeight = hudParent.rect.height;
        
        // todo: This should only tick when the Behavior Graph updates the "DetectionPercent" variable to avoid unnecessary calculations
        foreach ((BehaviorGraphAgent agent, IndicatorEntry entry) in _indicators)
        {
            // if (!agent || !entry.Target)
            // {
            //     if (entry.Instance)
            //         Destroy(entry.Instance);
            //     continue;
            // }

            float detection = entry.CachedDetection;
            if (agent.GetVariable<float>("DetectionPercent", out var percent))
            {
                detection = percent;
                entry.CachedDetection = percent;
            }

            if (detection <= 0.001f)
            {
                if (entry.Instance.activeSelf)
                    entry.Instance.SetActive(false);
                continue;
            }

            Vector3 worldPos = entry.Target.position + entry.WorldOffset;
            Vector3 screenPoint = uiCamera.WorldToScreenPoint(worldPos);

            bool inFront = screenPoint.z > 0f;
            bool onScreen = inFront && screenPoint.x >= 0 && screenPoint.x <= canvasWidth && screenPoint.y >= 0 && screenPoint.y <= canvasHeight;

            if (onScreen)
            {
                if (entry.Instance.activeSelf)
                    entry.Instance.SetActive(false);
                continue;
            }
            
            if (!entry.Instance.activeSelf)
                entry.Instance.SetActive(true);

            if (entry.FillImage)
                entry.FillImage.fillAmount = Mathf.Lerp(entry.FillImage.fillAmount, detection, 0.2f);
            
            // compute position relative to canvas center
            Vector2 canvasCenter = new(canvasWidth * 0.5f, canvasHeight * 0.5f);
            Vector2 dir = new Vector2(screenPoint.x, screenPoint.y) - canvasCenter;

            if (!inFront)
                dir = -dir;

            float scaleX = (canvasWidth * 0.5f - screenEdgePadding) / Mathf.Abs(dir.x);
            float scaleY = (canvasHeight * 0.5f - screenEdgePadding) / Mathf.Abs(dir.y);
            float scale = Mathf.Min(scaleX, scaleY);

            Vector2 clamped = dir * scale;

            entry.Rect.anchoredPosition = clamped;
        }

        if (_markers.Count > 0)
        {
            float halfW = canvasWidth * 0.5f;
            float halfH = canvasHeight * 0.5f;
            Vector2 canvasCenter = new(halfW, halfH);

            // We use a shallow copy of keys to be safe in case any marker unregisters during iteration.
            var markerPairs = _markers.ToArray();
            foreach ((BehaviorGraphAgent agent, MarkerEntry mEntry) in markerPairs)
            {
                // cleanup if destroyed
                if (agent == null || mEntry.Target == null)
                {
                    if (mEntry.Instance != null)
                        Destroy(mEntry.Instance);
                    _markers.Remove(agent);
                    continue;
                }

                Vector3 worldPos = mEntry.Target.position + mEntry.WorldOffset;
                Vector3 screenPoint = uiCamera.WorldToScreenPoint(worldPos);

                bool inFront = screenPoint.z > 0f;

                Vector2 screenPos = new(screenPoint.x, screenPoint.y);

                // position relative to canvas center
                Vector2 dir = screenPos - canvasCenter;

                // If behind, flip direction so marker points to the "behind" position
                if (!inFront)
                    dir = -dir;

                // Avoid divide by zero by clamping tiny values
                float absX = Mathf.Abs(dir.x) < 0.0001f ? 0.0001f : Mathf.Abs(dir.x);
                float absY = Mathf.Abs(dir.y) < 0.0001f ? 0.0001f : Mathf.Abs(dir.y);

                float scaleX = (halfW - screenEdgePadding) / absX;
                float scaleY = (halfH - screenEdgePadding) / absY;
                float scale = Mathf.Min(scaleX, scaleY);

                // If the target is within the padded screen rect, scale might be > 1; we still want to allow it
                // to be positioned at the true on-screen location, but never outside the padding bounds.
                Vector2 clamped = dir * scale;

                // If target is actually on-screen (in front and within canvas), prefer exact position (but clamped into padding)
                bool actuallyOnScreen = inFront && screenPoint.x >= screenEdgePadding && screenPoint.x <= canvasWidth - screenEdgePadding
                                        && screenPoint.y >= screenEdgePadding && screenPoint.y <= canvasHeight - screenEdgePadding;

                if (actuallyOnScreen)
                {
                    // compute anchored position so marker sits at target's exact screen location (but clamped inside padding)
                    Vector2 anchored = screenPos - canvasCenter;

                    // clamp anchored to bounds (in case target is too close to edges)
                    anchored.x = Mathf.Clamp(anchored.x, -halfW + screenEdgePadding, halfW - screenEdgePadding);
                    anchored.y = Mathf.Clamp(anchored.y, -halfH + screenEdgePadding, halfH - screenEdgePadding);

                    mEntry.Rect.anchoredPosition = anchored;
                }
                else
                {
                    // place at clamped edge position
                    mEntry.Rect.anchoredPosition = clamped;
                }

                // always active
                if (!mEntry.Instance.activeSelf)
                    mEntry.Instance.SetActive(true);

                // optional rotation: point toward center if requested
                // rotation: always upright if on-screen, rotate only when clamped to edge
                if (mEntry.RotateToCenter)
                {
                    if (actuallyOnScreen)
                    {
                        // no rotation on-screen
                        mEntry.Rect.localEulerAngles = Vector3.zero;
                    }
                    else
                    {
                        // rotate toward center when clamped to edge
                        Vector2 markerPos = mEntry.Rect.anchoredPosition;
                        Vector2 toCenter = -markerPos; // simple & correct
                        float angle = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg;
                        mEntry.Rect.localEulerAngles = new Vector3(0f, 0f, angle - 90f);
                    }
                }
                else
                {
                    mEntry.Rect.localEulerAngles = Vector3.zero;
                }
            }
        }
    }
    
    public void Register(BehaviorGraphAgent agent, Transform target, Vector3 worldOffset)
    {
        if (agent == null || target == null || indicatorPrefab == null || hudParent == null)
        {  
            Debug.LogError("ScreenSpaceUIIndicatorManager: Cannot register indicator due to missing references.");
            return;
        }

        if (_indicators.ContainsKey(agent))
            return;

        GameObject instance = Instantiate(indicatorPrefab, hudParent);
        RectTransform rect = instance.GetComponent<RectTransform>();
        Image fillImage = instance.GetComponentsInChildren<Image>(true).FirstOrDefault(img => img.name == "Fill");
        
        instance.SetActive(false);
        
        _indicators.Add(agent, new IndicatorEntry
        {
            Target = target,
            Instance = instance,
            Rect = rect,
            FillImage = fillImage,
            WorldOffset = worldOffset,
            CachedDetection = 0f
        });
    }

    public void Unregister(BehaviorGraphAgent agent)
    {
        if (!_indicators.TryGetValue(agent, out IndicatorEntry entry))
            return;

        if (entry.Instance != null)
            Destroy(entry.Instance);

        _indicators.Remove(agent);
    }
    
    public void RegisterMarker(BehaviorGraphAgent agent, Transform target, Vector3 worldOffset, bool rotateToCenter = true)
    {
        if (agent == null || target == null || markerPrefab == null || hudParent == null)
        {
            Debug.LogError("ScreenSpaceUIIndicatorManager: Cannot register marker due to missing references.");
            return;
        }

        if (_markers.ContainsKey(agent))
            return;

        GameObject instance = Instantiate(markerPrefab, hudParent);
        RectTransform rect = instance.GetComponent<RectTransform>();
        instance.GetComponent<TargetMark>().SetParentTransform(target);

        // markers should always be active and visible
        instance.SetActive(true);

        _markers.Add(agent, new MarkerEntry
        {
            Target = target,
            Instance = instance,
            Rect = rect,
            WorldOffset = worldOffset,
            RotateToCenter = rotateToCenter
        });
    }

    public void UnregisterMarker(BehaviorGraphAgent agent)
    {
        if (!_markers.TryGetValue(agent, out MarkerEntry entry))
            return;

        if (entry.Instance != null)
            Destroy(entry.Instance);

        _markers.Remove(agent);
    }

    private class IndicatorEntry
    {
        public Transform Target;
        public GameObject Instance;
        public RectTransform Rect;
        public Image FillImage;
        public Vector3 WorldOffset;
        public float CachedDetection;
    }
    
    private class MarkerEntry
    {
        public Transform Target;
        public GameObject Instance;
        public RectTransform Rect;
        public Vector3 WorldOffset;
        public bool RotateToCenter;
    }
}
