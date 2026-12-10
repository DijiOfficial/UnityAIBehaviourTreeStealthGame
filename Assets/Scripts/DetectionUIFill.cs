using System;
using UnityEngine;
using UnityEngine.UI;

public class DetectionUIFill : MonoBehaviour
{
    [SerializeField] private Image fillImage;

    private void Awake()
    {
        transform.parent.gameObject.SetActive(false);
    }

    public void SetFill(float amount)
    {
        fillImage.fillAmount = Mathf.Clamp01(amount);
        
        transform.parent.gameObject.SetActive(amount > 0.0f);
    }
}
