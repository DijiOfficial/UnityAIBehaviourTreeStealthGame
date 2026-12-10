using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using Action = Unity.Behavior.Action;

namespace Behaviors.CustomBehaviors
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "CustomPatrol", story: "[Agent] patrols [Waypoints]", category: "Action", id: "f8f4ccbcdcf9fdcc7488cc2114bfe469")]

    public class CustomPatrolAction : Action
    {
        private static readonly int Released = Animator.StringToHash("Released");
        [FormerlySerializedAs("Agent")] [SerializeReference] public BlackboardVariable<GameObject> agent;
        [FormerlySerializedAs("Waypoints")] [SerializeReference] public BlackboardVariable<List<GameObject>> waypoints;
        [FormerlySerializedAs("Speed")] [SerializeReference] public BlackboardVariable<float> speed = new(3f);
        [FormerlySerializedAs("WaypointWaitTime")] [SerializeReference] public BlackboardVariable<float> waypointWaitTime = new(1.0f);
        [FormerlySerializedAs("DistanceThreshold")] [SerializeReference] public BlackboardVariable<float> distanceThreshold = new(0.2f);
        [FormerlySerializedAs("AnimatorSpeedParam")] [SerializeReference] public BlackboardVariable<string> animatorSpeedParam = new("SpeedMagnitude");
        [FormerlySerializedAs("PreserveLatestPatrolPoint")]
        [Tooltip("Should patrol restart from the latest point?")]
        [SerializeReference] public BlackboardVariable<bool> preserveLatestPatrolPoint = new(false);

        private NavMeshAgent _navMeshAgent;
        private Animator _animator;
        [CreateProperty] private Vector3 _currentTarget;
        [CreateProperty] private float _originalStoppingDistance = -1f;
        [CreateProperty] private float _originalSpeed = -1f;
        [CreateProperty] private float _waypointWaitTimer;
        [CreateProperty] private int _currentPatrolPoint;
        [CreateProperty] private bool _isWaiting;

        protected override Status OnStart()
        {
            if (agent.Value == null)
            {
                LogFailure("No agent assigned.");
                return Status.Failure;
            }

            if (waypoints.Value == null || waypoints.Value.Count == 0)
            {
                LogFailure("No waypoints to patrol assigned.");
                return Status.Failure;
            }

            Initialize();

            _isWaiting = false;
            _waypointWaitTimer = 0.0f;

            MoveToNextWaypoint();
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (agent.Value == null || waypoints.Value == null)
            {
                return Status.Failure;
            }

            if (_isWaiting)
            {
                if (_waypointWaitTimer > 0.0f)
                {
                    _waypointWaitTimer -= Time.deltaTime;
                }
                else
                {
                    _animator.SetBool(Released, false);
                    _waypointWaitTimer = 0f;
                    _isWaiting = false;
                    MoveToNextWaypoint();
                }
            }
            else
            {
                float distance = GetDistanceToWaypoint();
                bool destinationReached = distance <= distanceThreshold;

                // Check if we've reached the waypoint (ensuring NavMeshAgent has completed path calculation if available)
                if (destinationReached && (_navMeshAgent == null || !_navMeshAgent.pathPending))
                {
                    _waypointWaitTimer = waypointWaitTime.Value;
                    _isWaiting = true;
                    _animator.SetBool(Released, true);

                    return Status.Running;
                }
            }

            UpdateAnimatorSpeed();

            return Status.Running;
        }

        protected override void OnEnd()
        {
            UpdateAnimatorSpeed();

            if (_navMeshAgent.isOnNavMesh)
            {
                _navMeshAgent.ResetPath();
            }
            _navMeshAgent.speed = _originalSpeed;
            _navMeshAgent.stoppingDistance = _originalStoppingDistance;
        }

        protected override void OnDeserialize()
        {
            // If using a navigation mesh, we need to reset default value before Initialize.
            _navMeshAgent = agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (_originalSpeed >= 0f)
                _navMeshAgent.speed = _originalSpeed;
            if (_originalStoppingDistance >= 0f)
                _navMeshAgent.stoppingDistance = _originalStoppingDistance;

            _navMeshAgent.Warp(agent.Value.transform.position);

            int patrolPoint = _currentPatrolPoint - 1;
            Initialize();
            // During deserialization, bypass PreserveLatestPatrolPoint.
            _currentPatrolPoint = patrolPoint;
        }

        private void Initialize()
        {
            _animator = agent.Value.GetComponentInChildren<Animator>();
            _navMeshAgent = agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (_navMeshAgent == null)
                LogFailure("No NavMeshAgent Assigned.");

            if (_navMeshAgent.isOnNavMesh)
            {
                _navMeshAgent.ResetPath();
            }
            
            _animator.SetBool(Released, false);

            _originalSpeed = _navMeshAgent.speed;
            _navMeshAgent.speed = speed.Value;
            _originalStoppingDistance = _navMeshAgent.stoppingDistance;
            _navMeshAgent.stoppingDistance = distanceThreshold;

            _currentPatrolPoint = preserveLatestPatrolPoint.Value ? _currentPatrolPoint - 1 : -1;

            UpdateAnimatorSpeed();
        }

        private float GetDistanceToWaypoint()
        {
            return _navMeshAgent.remainingDistance;
        }

        private void MoveToNextWaypoint()
        {
            _currentPatrolPoint = (_currentPatrolPoint + 1) % waypoints.Value.Count;
            _currentTarget = waypoints.Value[_currentPatrolPoint].transform.position;
            _navMeshAgent.SetDestination(_currentTarget);
        }

        private void UpdateAnimatorSpeed()
        {
            float speedValue = _navMeshAgent.velocity.magnitude;

            if (speedValue <= 0.1f)
                speedValue = 0;

            _animator.SetFloat(animatorSpeedParam, speedValue);
        }
    }
}

