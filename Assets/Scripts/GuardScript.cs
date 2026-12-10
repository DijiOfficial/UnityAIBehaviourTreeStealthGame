using System;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.Serialization;

public class GuardScript : MonoBehaviour, ILockable, IDamageable
{
    public event Action<GuardScript> OnDeathEvent;
    public static event Action<GuardScript> OnPlayerDetectedEvent;
    public static event Action<GuardScript> OnPlayerLostEvent;
    public bool isTarget;

    [FormerlySerializedAs("_lockOnTarget")] [SerializeField]
    private Transform lockOnTarget;
    
    [SerializeField] private GameObject lockOnTargetObject;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] deathSounds;
    [SerializeField] private AudioClip alertSound;
    [SerializeField] private AudioClip lostSound;

    private static readonly int Death = Animator.StringToHash("Death");
    private void Awake()
    {
        if (!lockOnTarget)
            lockOnTarget = GetComponentInChildren<Transform>().Find("LockOnTarget");

        // Find the Player root (by name, fallback to tag)
        GameObject playerRoot = GameObject.Find("Player") ?? GameObject.FindWithTag("Player");
        if (playerRoot == null) return;

        // Find PlayerModel under the player (recursive). If not found, use the root as player model.
        Transform playerModel = FindDeepChild(playerRoot.transform, "PlayerModel") ?? playerRoot.transform;

        // Find Focus under the player model
        Transform focus = FindDeepChild(playerModel, "Focus");
        if (focus == null) return;

        var agent = GetComponent<BehaviorGraphAgent>();
        if (agent != null)
        {
            agent.SetVariableValue("Player", playerModel.gameObject);
            agent.SetVariableValue("PlayerTargetLookingSpot", focus.gameObject);
        }
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            var found = FindDeepChild(child, name);
            if (found != null) return found;
        }
        return null;
    }


    public Transform LockOn()
    {
        lockOnTargetObject.SetActive(true);
        return lockOnTarget;
    }

    public void LockOff()
    {
        lockOnTargetObject.SetActive(false);
    }

    public void TakeDamage()
    {
        OnDeathEvent?.Invoke(this);
    
        Animator animator = GetComponent<Animator>();
        animator.SetTrigger(Death);
        animator.applyRootMotion = true;

        if (audioSource != null && deathSounds.Length > 0)
            audioSource.PlayOneShot(deathSounds[UnityEngine.Random.Range(0, deathSounds.Length)]);

        Destroy(GetComponent<RegisterAgentToCanvas>());
        Destroy(GetComponent<BehaviorDetectionUI>());
        Destroy(GetComponent<BehaviorGraphAgent>());

        foreach (Collider col in GetComponentsInChildren<Collider>())
            if (col) 
                col.enabled = false;
    }


    public void Pause()
    {
        GetComponent<BehaviorGraphAgent>().enabled = false;
    }
    
    public void NotifyPlayerDetected()
    {
        OnPlayerDetectedEvent?.Invoke(this);
        if (audioSource != null && alertSound != null)
            audioSource.PlayOneShot(alertSound);
    }

    public void NotifyPlayerLost()
    {
        OnPlayerLostEvent?.Invoke(this);
        if (audioSource != null && lostSound != null)
            audioSource.PlayOneShot(lostSound);
    }
}
