using UnityEngine;
using Unity.Behavior;

[RequireComponent(typeof(BehaviorGraphAgent))]
public class RegisterAgentToCanvas : MonoBehaviour
{
    [SerializeField] private ScreenSpaceUIIndicatorManager uiManager;
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 2f, 0f);

    private BehaviorGraphAgent _agent;

    private void Awake()
    {
        _agent = GetComponent<BehaviorGraphAgent>();

        if (uiManager != null)
            uiManager.Register(_agent, transform, worldOffset);
        else
            Debug.LogWarning($"{name}: No UI Manager assigned for detection indicator.");
    }

    private void OnDestroy()
    {
        if (uiManager != null)
            uiManager.Unregister(_agent);
    }
}
