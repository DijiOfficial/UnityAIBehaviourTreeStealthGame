using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using Action = Unity.Behavior.Action;

namespace Behaviors.CustomBehaviors
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "UpdateDetection", story: "[Agent] is [detecting] [Player]", category: "Action", id: "db10f0f7e94b0ee8829d58147933f6e8")]
    public class UpdateDetectionAction : Action
    {
        private static readonly int Released = Animator.StringToHash("Released");
        private static readonly int Velocity = Animator.StringToHash("Velocity");
        [FormerlySerializedAs("Agent")] [SerializeReference] public BlackboardVariable<GameObject> agent;
        [FormerlySerializedAs("Detecting")] [SerializeReference] public BlackboardVariable<float> detecting;
        [FormerlySerializedAs("Player")] [SerializeReference] public BlackboardVariable<GameObject> player;
        [FormerlySerializedAs("DetectionIncreaseRate")] [SerializeReference] public BlackboardVariable<float> detectionIncreaseRate = new(0.1f);
        [FormerlySerializedAs("DetectionDecreaseRate")] [SerializeReference] public BlackboardVariable<float> detectionDecreaseRate = new(0.2f);
        [SerializeReference] public BlackboardVariable<bool> detectingPlayer;
        [SerializeReference] public BlackboardVariable<bool> shouldPatrol;
        [SerializeReference] public BlackboardVariable<bool> playerIsVisible;
        [SerializeReference] public BlackboardVariable<bool> playerFound;

        private NavMeshAgent _navMeshAgent;
        private bool _shouldSeekLastPlayerPosition;
        private bool _isChasingPlayer;
        private Vector3 _currentTarget;
        
        protected override Status OnStart()
        {
            agent.Value.GetComponent<Animator>().SetBool(Released, false);
            agent.Value.GetComponent<Animator>().SetFloat(Velocity, 0.0f);
            
            _navMeshAgent = agent.Value.GetComponent<NavMeshAgent>();
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (playerIsVisible.Value)
            {
                detecting.Value += detectionIncreaseRate.Value * Time.deltaTime;
                if (detecting.Value >= 0.5f)
                {
                    _shouldSeekLastPlayerPosition = true;
                    _currentTarget = player.Value.transform.position;
                }
                
                // update look at player?
                Vector3 direction = (player.Value.transform.position - agent.Value.transform.position).normalized;
                direction.y = 0f;
                if (direction != Vector3.zero)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(direction);
                    const float rotationSpeed = 25f;
                    agent.Value.transform.rotation = Quaternion.Slerp(agent.Value.transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
                }
                
                if (!(detecting.Value > 1f)) return Status.Running;
                
                GuardScript guard = agent.Value.GetComponent<GuardScript>();
                guard?.NotifyPlayerDetected();
                
                detecting.Value = 0.0f;
                playerFound.Value = true;
                return Status.Success;
            }

            if (_isChasingPlayer)
            {
                if (_navMeshAgent.remainingDistance <= 0.05f)
                {
                    _isChasingPlayer = false;
                    agent.Value.GetComponent<Animator>().SetBool(Released, true);
                    agent.Value.GetComponent<Animator>().SetFloat(Velocity, 0.0f);
                }
            }
            
            if (_shouldSeekLastPlayerPosition)
            {
                agent.Value.GetComponent<Animator>().SetBool(Released, false);
                agent.Value.GetComponent<Animator>().SetFloat(Velocity, 3.0f);
                
                _navMeshAgent.SetDestination(_currentTarget);
                _shouldSeekLastPlayerPosition = false;
                _isChasingPlayer = true;
            }
            
            detecting.Value -= detectionDecreaseRate.Value * Time.deltaTime;
            if (!(detecting.Value < 0f)) return Status.Running;
            
            agent.Value.GetComponent<Animator>().SetBool(Released, true);
            agent.Value.GetComponent<Animator>().SetFloat(Velocity, 0.0f);
            
            shouldPatrol.Value = true;
            detectingPlayer.Value = false;
            detecting.Value = 0f;
            
            return Status.Success;
        }

        protected override void OnEnd()
        {
        }
    }
}

