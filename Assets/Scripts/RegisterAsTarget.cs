using Unity.Behavior;
using UnityEngine;

public class RegisterAsTarget : MonoBehaviour
{
    [SerializeField] private ScreenSpaceUIIndicatorManager uiManager;
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 2f, 0f);

    private BehaviorGraphAgent _agent;

    private void Awake()
    {
        _agent = GetComponent<BehaviorGraphAgent>();

        if (uiManager != null)
            uiManager.RegisterMarker(_agent, transform, worldOffset);
        else
            Debug.LogWarning($"{name}: No UI Manager assigned for detection indicator.");
    }

    private void OnDestroy()
    {
        if (uiManager != null)
            uiManager.UnregisterMarker(_agent);
    }
}
