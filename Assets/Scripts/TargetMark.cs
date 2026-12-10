using System;
using TMPro;
using UnityEngine;

public class TargetMark : FacePlayer
{
    [SerializeField] private TextMeshProUGUI text;

    public void SetParentTransform(Transform parent)
    {
        parentTransform = parent;
    }
    
    private void Awake()
    {
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            Debug.LogError("Could not find GameObject named 'Player' in the scene.");
            return;
        }

        Transform model = playerObj.transform.Find("PlayerModel");
        if (model == null)
        {
            Debug.LogError("Found Player, but no child named 'PlayerModel' exists.");
            return;
        }

        playerTransform = model;
    }


    private void LateUpdate()
    {
        Vector3 toPlayer = playerTransform.position - parentTransform.position;
        toPlayer.y = 0f;
        int distance = (int)toPlayer.magnitude;

        text.SetText("{0} m", distance);

        if (distance <= Mathf.Epsilon) return;

        Quaternion targetYaw = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        Quaternion targetRot = Quaternion.Euler(0f, targetYaw.eulerAngles.y, 0f);

        parentTransform.rotation = targetRot;
    }

}
