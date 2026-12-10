using UnityEngine;

public class FacePlayer : MonoBehaviour
{
    [SerializeField] protected Transform parentTransform;
    [SerializeField] protected Transform playerTransform;

    private void Update()
    {
        Vector3 toPlayer = playerTransform.position - parentTransform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude <= Mathf.Epsilon) return;

        Quaternion targetYaw = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        Quaternion targetRot = Quaternion.Euler(0f, targetYaw.eulerAngles.y, 0f);

        parentTransform.rotation = targetRot;
    }
}