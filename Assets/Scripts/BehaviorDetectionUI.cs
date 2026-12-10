using System;
using Unity.Behavior;
using UnityEngine;

[RequireComponent(typeof(BehaviorGraphAgent))]
public class BehaviorDetectionUI : MonoBehaviour
{
    [Header("UI prefab (World Space Canvas)")]
    [SerializeField]
    private DetectionUIFill detectionUIFill;
    private BehaviorGraphAgent _behaviorAgent;

    private void Awake()
    {
        _behaviorAgent = GetComponent<BehaviorGraphAgent>();
    }

    private void Update()
    {
        _behaviorAgent.GetVariable("DetectionPercent", out BlackboardVariable<float> detection);
        if (detection.Value <= 0.0f)
        {
            detectionUIFill.SetFill(0.0f);
            return;
        }
        
        detectionUIFill.SetFill(detection.Value);
    }

    private void OnDestroy()
    {
        detectionUIFill.SetFill(0);
    }
}