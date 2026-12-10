using UnityEngine;

public class GunScript : MonoBehaviour, IAttack
{
    [SerializeField] private Rigidbody bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float initialVelocity = 40f;

    public void Attack(Vector3 direction)
    {
        Rigidbody bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation) as Rigidbody;
        
        bullet.AddForce(direction * initialVelocity, ForceMode.Impulse);
    }
}
