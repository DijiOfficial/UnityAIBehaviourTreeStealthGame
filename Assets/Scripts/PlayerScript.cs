using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using Climbing;
using UnityEngine.UI;

public class PlayerScript : MonoBehaviour, IDamageable
{
    private static readonly int Throw = Animator.StringToHash("Throw");
    private static readonly int StabAttack = Animator.StringToHash("StabAttack");
    private static readonly int Crouching = Animator.StringToHash("Crouching");
    private static readonly int Death = Animator.StringToHash("Death");

    // "RightHandGrip"
    [Header("Lock-on settings")]
    [Tooltip("Radius around the player to search for enemies.")]
    [SerializeField] private float lockOnRange = 15f;

    [Header("Throwing settings")]
    [SerializeField] private Rigidbody kunaiPrefab;
    [SerializeField] private Transform handTransform;
    [SerializeField] private int kunaiLaunchForce = 500;
    [SerializeField] private TextMeshProUGUI ammoCounterText;
    
    [Header("Stab Settings")]
    [SerializeField] private HandleStabRange handleStabRangeScript;
    [SerializeField] private GameObject bladePrefab;
    private Transform _stabTarget;
    private GameObject _currentWeapon;
    
    [Header("Health settings")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private GameObject gameOverPanel;
    
    private GuardScript _currentGuardSubscribed;
    private GameObject _currentLockTarget;
    private Animator _animator;
    private Transform _playerTransform;
    private Climbing.ThirdPersonController _thirdPersonController;
    private const string EnemyLayerName = "Enemy";
    private int _enemyLayerMask;
    private Rigidbody _currentKunai;
    private bool _isThrowing;
    private int _ammoCount = 4;
    private bool _isMovingToStabTarget;
    private bool _isDetected;
    private bool _isCrouching;
    private int _health = 4;
    private bool _paused;

    private void Awake()
    {
        if (_playerTransform == null)
            _playerTransform = transform;

        int layer = LayerMask.NameToLayer(EnemyLayerName);
        if (layer == -1)
            Debug.LogError($"LockOnFinder: Layer '{EnemyLayerName}' does not exist. Falling back to default layer mask (everything).");
        else
            _enemyLayerMask = 1 << layer;

        _thirdPersonController = GetComponent<Climbing.ThirdPersonController>();
        _animator = GetComponent<Animator>();
        ammoCounterText.text = _ammoCount.ToString();
        
        GuardScript.OnPlayerDetectedEvent += HandleEnemyDetected;
        GuardScript.OnPlayerLostEvent += HandleEnemyLost;
    }

    private void OnDestroy()
    {
        if (_currentGuardSubscribed != null)
            _currentGuardSubscribed.OnDeathEvent -= HandleEnemyDeath;
        
        GuardScript.OnPlayerDetectedEvent -= HandleEnemyDetected;
    }

    private void Update()
    {
        if (_paused) return;
        if (Input.GetKeyDown(KeyCode.Tab))
            TryLockOnTarget();
        
        if (Input.GetKeyDown(KeyCode.C))
            CrouchAction();

        if (Input.GetMouseButtonDown((int)MouseButton.Left) && !_isThrowing)
        {
            if (!_isDetected)
            {
                if (handleStabRangeScript.GetTotalEnemiesInRange() > 0)
                {
                    StabEntity();
                    return;
                }
                
                if (_ammoCount <= 0) return;
                --_ammoCount;
                ammoCounterText.text = _ammoCount.ToString();
                _thirdPersonController.SetAttacking();

                _animator.SetTrigger(Throw);
                _isThrowing = true;
                
                return;
            }
            
            // Handle Combat
        }
        
        if (_isThrowing && _stabTarget)
        {
            _playerTransform.LookAt(new Vector3(_stabTarget.position.x, _playerTransform.position.y, _stabTarget.position.z));
            if (!_isMovingToStabTarget)
                StartCoroutine(MoveToStabTarget(_stabTarget, 1f, 14f / 60f)); // 14 frames at 60fps
        }
        
        if (_currentLockTarget)
            ValidateLockOnTarget();
    }
    
    private IEnumerator MoveToStabTarget(Transform target, float stopDistance, float duration)
    {
        if (_paused) yield break;
        if (!target) yield break;

        Vector3 startPos = _playerTransform.position;
        Vector3 dirFromTarget = (startPos - target.position);
        if (dirFromTarget.sqrMagnitude <= Mathf.Epsilon) yield break;

        Vector3 desiredPos = target.position + dirFromTarget.normalized * stopDistance;
        float totalDistance = Vector3.Distance(startPos, desiredPos);
        if (totalDistance <= 0.001f) yield break;

        _isMovingToStabTarget = true;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!target) break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            _playerTransform.position = Vector3.Lerp(startPos, desiredPos, t);

            // keep looking at target at player's current Y
            _playerTransform.LookAt(new Vector3(target.position.x, _playerTransform.position.y, target.position.z));

            yield return null;
        }

        // ensure final position
        _playerTransform.position = desiredPos;
        _playerTransform.LookAt(new Vector3(target.position.x, _playerTransform.position.y, target.position.z));

        _isMovingToStabTarget = false;
    }

    private void ValidateLockOnTarget()
    {
        float sqrDist = (_playerTransform.position - _currentLockTarget.transform.position).sqrMagnitude;
        float sqrRange = lockOnRange * lockOnRange;

        if (sqrDist > sqrRange)
        {
            ClearLock();
            return;
        }
        
        Vector3 direction = _currentLockTarget.transform.position - _playerTransform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > Mathf.Epsilon)
            _playerTransform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }
    
    private void TryLockOnTarget()
    {
        if (_currentLockTarget)
        {
            ClearLock();
            return;
        }

        _currentLockTarget = null;

        // Get all colliders in sphere, filtering by layer
        Collider[] results = Physics.OverlapSphere(_playerTransform.position, lockOnRange, _enemyLayerMask);
        if (results.Length == 0)
            return;

        float bestAngle = float.MaxValue;
        Collider bestCollider = null;

        foreach (Collider col in results)
        {
            Vector3 dirToTarget = (col.transform.position - _playerTransform.position);
            if (dirToTarget.sqrMagnitude < Mathf.Epsilon) continue;

            float angle = Vector3.Angle(_playerTransform.forward, dirToTarget.normalized);
            if (!(angle < bestAngle)) continue;
            
            bestAngle = angle;
            bestCollider = col;
        }

        if (!bestCollider)
            return;

        // Try to get ILockable from the hit GameObject
        ILockable lockable = bestCollider.gameObject.GetComponent<ILockable>();
        _currentLockTarget = bestCollider.gameObject;

        Transform target = lockable?.LockOn();
        if (!target) return;
        
        _thirdPersonController.lockOnTarget = target;
        
        // Subscribe to death event
        if (_currentGuardSubscribed)
            _currentGuardSubscribed.OnDeathEvent -= HandleEnemyDeath;

        GuardScript guard = bestCollider.gameObject.GetComponent<GuardScript>();
        if (!guard) return;
        
        guard.OnDeathEvent += HandleEnemyDeath;
        _currentGuardSubscribed = guard;
    }
    
    private void ClearLock()
    {
        if (!_currentLockTarget) return;
        _currentLockTarget.gameObject.GetComponent<ILockable>().LockOff();

        _currentLockTarget = null;
        _thirdPersonController.lockOnTarget = null;

        if (!_currentGuardSubscribed) return;
        _currentGuardSubscribed.OnDeathEvent -= HandleEnemyDeath;
        _currentGuardSubscribed = null;
    }
    
    private void CreateKunai()
    {
        if (kunaiPrefab == null || handTransform == null) return;
        if (_currentKunai) return;

        _currentKunai = Instantiate(kunaiPrefab, handTransform.position, handTransform.rotation, handTransform);
        Physics.IgnoreCollision(_currentKunai.GetComponent<Collider>(), GetComponent<Collider>());

        _currentKunai.transform.localPosition = Vector3.zero;
        _currentKunai.transform.localRotation = Quaternion.identity;
    }

    private void ReleaseKunai()
    {
        if (_currentKunai == null) return;

        _currentKunai.transform.SetParent(null);
        Vector3 direction = _currentLockTarget ? (_currentLockTarget.transform.position + new Vector3(0, 1f, 0) - handTransform.position).normalized : _playerTransform.forward;
        _currentKunai.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        _currentKunai.AddForce(direction * kunaiLaunchForce, ForceMode.Impulse);
        _currentKunai.GetComponent<KunaiScript>().SetTarget(_currentLockTarget?.GetComponent<NavMeshAgent>());
        _currentKunai = null;
    }

    private void OnThrowAnimationEvent()
    {
        _isThrowing = false;
        _thirdPersonController.isAttacking = false;
        if (_currentWeapon)
        {
            Destroy(_currentWeapon);
            _currentWeapon = null;
        }
    }
    
    private void HandleEnemyDeath(GuardScript deadGuard)
    {
        if (deadGuard != null && _currentLockTarget == deadGuard.gameObject)
            ClearLock();
    }

    private void StabEntity()
    {
        _stabTarget = handleStabRangeScript.StopEntityInRange();
        
        _animator.SetTrigger(StabAttack);
        _isThrowing = true;
        _thirdPersonController.SetAttacking();
        
        _currentWeapon = Instantiate(bladePrefab, handTransform, false);
    }

    private void KillEntity()
    {
        handleStabRangeScript.KillEntityInRange();
        _stabTarget = null;
    }

    private void HandleEnemyDetected(GuardScript guard)
    {
        // todo: use a counter
        _isDetected = true;
    }
    
    private void HandleEnemyLost(GuardScript guard)
    {
        _isDetected = false;
    }

    private void CrouchAction()
    {
        _isCrouching = !_isCrouching;
        _animator.SetBool(Crouching, _isCrouching);
    }

    public void TakeDamage()
    {
        if (_paused) return;
        --_health;
        healthSlider.value = _health / 4.0f;
        if (_health <= 0)
        {
            // Handle Player Death
            GameOver();
            Debug.Log("Player Dead");
        }
    }

    private void GameOver()
    {
        // Remove the ThirdPersonController component if present
        if (_thirdPersonController != null)
        {
            _thirdPersonController.enabled = false;
        }
        GetComponent<AnimationCharacterController>().enabled = false;

        Animator animator = GetComponent<Animator>();
        animator.SetTrigger(Death);
        animator.applyRootMotion = true;
        
        gameOverPanel.SetActive(true);

        // Set pause flag and stop time
        _paused = true;
    }

    public void OnGameFinished()
    {
        if (_thirdPersonController != null)
        {
            _thirdPersonController.enabled = false;
        }
        GetComponent<AnimationCharacterController>().enabled = false;

        // Set pause flag and stop time
        _paused = true;
    }
}



