using System.Collections;
using UnityEngine;

public class HandleStabRange : MonoBehaviour
{
    [SerializeField] private GameObject stabIconDisplay;
    
    private int _totalEnemiesInRange;
    private float _radius;
    private Coroutine _validateCoroutine;
    private int _enemyLayerMask;

    public int GetTotalEnemiesInRange()
    {
        return _totalEnemiesInRange;
    }
    
    private void Awake()
    {
        stabIconDisplay.SetActive(false);
        _radius = GetComponent<SphereCollider>().radius;
        _enemyLayerMask = LayerMask.GetMask("Enemy");
    }

    private void Start()
    {
        _validateCoroutine = StartCoroutine(ValidateEnemiesEverySecond());
    }

    private void OnDisable()
    {
        if (_validateCoroutine != null)
            StopCoroutine(_validateCoroutine);
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Enemy")) return;
        
        ++_totalEnemiesInRange;
        stabIconDisplay.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Enemy")) return;
        
        --_totalEnemiesInRange;
        if (_totalEnemiesInRange <= 0)
            stabIconDisplay.SetActive(false);
    }
    
    private IEnumerator ValidateEnemiesEverySecond()
    {
        var wait = new WaitForSeconds(1f);
        while (true)
        {
            yield return wait;
            Collider[] colliders = Physics.OverlapSphere(transform.position, _radius, _enemyLayerMask);
            int actualCount = colliders.Length;
            if (actualCount != _totalEnemiesInRange)
            {
                _totalEnemiesInRange = actualCount;
                stabIconDisplay.SetActive(actualCount > 0);
            }
        }
    }
    
    public Transform StopEntityInRange()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, _radius, _enemyLayerMask);
        foreach (Collider col in colliders)
        {
            GuardScript guard = col.GetComponent<GuardScript>();
            if (!guard) continue;
            
            guard.Pause();
            return col.transform;
        }
        return null;
    }
    
    public void KillEntityInRange()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, _radius, _enemyLayerMask);
        foreach (Collider col in colliders)
        {
            IDamageable damageable = col.GetComponent<IDamageable>();
            if (damageable == null) continue;
            
            damageable.TakeDamage();
            --_totalEnemiesInRange;
            break;
        }

        if (_totalEnemiesInRange <= 0)
            stabIconDisplay.SetActive(false);
    }
}