using UnityEngine;

public class AlwaysFaceCamera : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    private void LateUpdate()
    {
        transform.LookAt(transform.position + cameraTransform.forward);
    }
}
