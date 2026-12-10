using UnityEngine;

public class BulletScript : MonoBehaviour
{
    private void Start()
    {
        Destroy(gameObject, 2.0f);
    }
    
    // private void OnTriggerEnter(Collider other)
    // {
    //     Debug.Log(other.gameObject.name);
    //
    //     IDamageable damageInterface = other.gameObject.GetComponent<IDamageable>();
    //     if (damageInterface == null) return;
    //     
    //     damageInterface.TakeDamage();
    //     Destroy(gameObject);
    // }
    
    private void OnCollisionEnter(Collision other)
    {
        IDamageable damageInterface = other.gameObject.GetComponent<IDamageable>();
        damageInterface?.TakeDamage();
        Destroy(gameObject);
    }
}
