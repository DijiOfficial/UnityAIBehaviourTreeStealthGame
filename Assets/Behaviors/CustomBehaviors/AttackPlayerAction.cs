using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using Action = Unity.Behavior.Action;
using Random = UnityEngine.Random;

namespace Behaviors.CustomBehaviors
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "AttackPlayer", story: "[Agent] attacks [Player]", category: "Action", id: "39319ee4067e7d21faea1c24abd9b8ae")]
    public class AttackPlayerAction : Action
    {
        private static readonly int Released = Animator.StringToHash("Released");
        private static readonly int Velocity = Animator.StringToHash("Velocity");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int StopAttack = Animator.StringToHash("StopAttack");
        private static readonly int Run = Animator.StringToHash("Run");
        [FormerlySerializedAs("Agent")] [SerializeReference] public BlackboardVariable<GameObject> agent;
        [FormerlySerializedAs("Player")] [SerializeReference] public BlackboardVariable<GameObject> player;
        [SerializeReference] public BlackboardVariable<Transform> playerLookAtLocation;

        [SerializeReference] public BlackboardVariable<bool> shouldPatrol;
        [SerializeReference] public BlackboardVariable<bool> playerIsVisible;
        [SerializeReference] public BlackboardVariable<bool> playerFound;
        [SerializeReference] public BlackboardVariable<GameObject> weaponPrefab;
        [SerializeReference] public BlackboardVariable<float> meleeRange = new(9.0f);
        [FormerlySerializedAs("AimBiasRadius")] [SerializeReference] public BlackboardVariable<float> aimBiasRadius = new(5f);    // radius in world units
        
        private NavMeshAgent _navMeshAgent;
        private GameObject _weaponInstance;
        private Transform _fireTransform;
        private const float FireRate = 1.2f;
        private const float MaxSearchTime = 20.0f;
        private float _fireRateCooldown;
        private static bool _initialized;
        private bool _isChasingPlayer;
        private bool _isSearchingForPlayer;
        private bool _playerLost;
        private float _searchTimer;
        
        
        private Quaternion _searchStartRotation;
        private float _searchAngle;
        private int _searchDir = 1;

        private const float SearchSweepAngle = 60f;
        private const float SearchSweepSpeed = 45f;
        private const float SearchSlerpSpeed = 5f;

        protected override Status OnStart()
        {
            if (_initialized) return Status.Running;
            _initialized = true;
            
            _navMeshAgent = agent.Value.GetComponent<NavMeshAgent>();

            _fireRateCooldown = FireRate;

            if (agent?.Value == null)
            {
                Debug.LogWarning("AttackPlayerAction: agent is null");
                return Status.Running;
            }

            if (weaponPrefab == null)
            {
                Debug.LogWarning("AttackPlayerAction: weaponPrefab is not assigned");
                return Status.Running;
            }

            // find the hand mount point
            Transform hand = agent.Value.transform.Find("Bip001 R Hand/jntRifle1");
            if (hand == null)
            {
                foreach (Transform t in agent.Value.transform.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "jntRifle1") continue;
                    
                    hand = t;
                    break;
                }
            }

            if (hand != null)
            {
                // Instantiate and parent to the mount
                _weaponInstance = UnityEngine.Object.Instantiate(weaponPrefab.Value, hand, false);
                _weaponInstance.transform.localPosition = weaponPrefab.Value.transform.position;
                _weaponInstance.transform.localRotation = weaponPrefab.Value.transform.rotation;
            }
            else
            {
                Debug.LogWarning($"AttackPlayerAction: mount 'jntRifle1' not found on agent '{agent.Value.name}'");
            }
            
            foreach (Transform transform in _weaponInstance.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name != "FireSocket") continue;
                
                _fireTransform = transform;
                break;
            }
            
            agent.Value.GetComponent<Animator>().SetTrigger(Attack);
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (!playerIsVisible.Value)
                return HandlePlayerLost();
            
            if (_playerLost)
                ResetPlayerSearchValues();

            Vector3 agentPos = agent.Value.transform.position;
            Vector3 targetPos = playerLookAtLocation.Value.position;
            float sqrDist = (targetPos - agentPos).sqrMagnitude;

            // Face the player
            Vector3 direction = (targetPos - agentPos).normalized;
            Vector3 directionZeroed = direction;
            directionZeroed.y = 0f;
            if (directionZeroed != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(directionZeroed);
                const float rotationSpeed = 10f;
                agent.Value.transform.rotation = Quaternion.Slerp(agent.Value.transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
            }
            

            if (sqrDist <= meleeRange)
            {

                // // Trigger melee attack animation if animator exists
                // var anim = agent.Value.GetComponent<Animator>();
                // if (anim != null)
                //     anim.SetTrigger(Attack);
                RangeAttack();

                return Status.Running;
            }

            RangeAttack();

            return Status.Running;
        }

        protected override void OnEnd()
        {
        }

        private void RangeAttack()
        {
            Vector3 targetPos = playerLookAtLocation.Value.position;
            Vector3 origin = _fireTransform.position;

            _fireRateCooldown -= Time.deltaTime;
            if (_fireRateCooldown > 0f) return;
            _fireRateCooldown = FireRate;

            Vector3 biasedTarget = targetPos;
            biasedTarget += Random.insideUnitSphere * aimBiasRadius;
            Vector3 biasedDirection = (biasedTarget - origin).normalized;

            _weaponInstance.GetComponent<IAttack>().Attack(biasedDirection);
        }
        
        private Status HandlePlayerLost()
        {
            _playerLost = true;
            
            if (!_isChasingPlayer)
                GoToLastKnownPlayerPosition();
            else
                SearchForPlayer();

            return TickSearchTimer();
        }
        
        private void SearchForPlayer()
        {
            if (!(_navMeshAgent.remainingDistance <= 0.05f) && !_isSearchingForPlayer) return;

            if (!_isSearchingForPlayer)
            {
                _isSearchingForPlayer = true;
                _searchStartRotation = agent.Value.transform.rotation;
                _searchAngle = 0f;
                _searchDir = 1;
                
                agent.Value.GetComponent<Animator>().SetBool(Run, false);
                agent.Value.GetComponent<Animator>().SetFloat(Velocity, 0.0f);
            }
            
            // look around for the player
            _searchAngle += _searchDir * SearchSweepSpeed * Time.deltaTime;

            if (_searchAngle >= SearchSweepAngle)
            {
                _searchAngle = SearchSweepAngle;
                _searchDir = -1;
            }
            else if (_searchAngle <= -SearchSweepAngle)
            {
                _searchAngle = -SearchSweepAngle;
                _searchDir = 1;
            }

            Quaternion targetRotation = _searchStartRotation * Quaternion.Euler(0f, _searchAngle, 0f);
            agent.Value.transform.rotation = Quaternion.Slerp(agent.Value.transform.rotation, targetRotation, SearchSlerpSpeed * Time.deltaTime);
        }
        
        private void GoToLastKnownPlayerPosition()
        {
            agent.Value.GetComponent<Animator>().SetBool(Run, true);
            agent.Value.GetComponent<Animator>().SetFloat(Velocity, 5.5f);
                    
            agent.Value.GetComponent<NavMeshAgent>().SetDestination(player.Value.transform.position);
            _isChasingPlayer = true;
            _searchTimer = MaxSearchTime + Time.deltaTime;
        }
        
        private Status TickSearchTimer()
        {
            _searchTimer -= Time.deltaTime;
            if (_searchTimer > 0f)
                return Status.Running;
            
            Uninitialize();
            
            return Status.Success;
        }
        
        private void Uninitialize()
        {
            _initialized = false;
            shouldPatrol.Value = true;
            playerFound.Value = false;

            if (_weaponInstance != null)
            {
                UnityEngine.Object.Destroy(_weaponInstance);
                _weaponInstance = null;
            }

            _fireTransform = null;
            _fireRateCooldown = FireRate;
            _isChasingPlayer = false;
            _isSearchingForPlayer = false;
            _searchAngle = 0f;
            _searchDir = 1;
            Animator anim = agent?.Value?.GetComponent<Animator>();
            if (anim != null)
            {
                anim.SetBool(Run, false);
                anim.SetTrigger(StopAttack);
                anim.SetBool(Released, false);
                anim.SetFloat(Velocity, 0f);
            }
            _navMeshAgent.ResetPath();
            
            GuardScript guard = agent?.Value?.GetComponent<GuardScript>();
            guard?.NotifyPlayerLost();
        }

        private void ResetPlayerSearchValues()
        {
            _playerLost = false;
            _isSearchingForPlayer = false;
            _isChasingPlayer = false;

            _searchTimer = MaxSearchTime;
            _searchAngle = 0f;
            _searchDir = 1;

            _fireRateCooldown = FireRate;

            Animator anim = agent?.Value?.GetComponent<Animator>();
            if (anim != null)
            {
                anim.SetBool(Released, true);
                anim.SetFloat(Velocity, 0f);
                anim.SetBool(Run, false);
            }

            _navMeshAgent.ResetPath();
        }
    }
}

