using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Serialization;
using Action = Unity.Behavior.Action;

namespace Behaviors.CustomBehaviors
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Search For Player", story: "[Agents] searches for [Player]", category: "Action", id: "fcaf5732e4da3d8dcdbce63acccd4e60")]
    public class SearchForPlayerAction : Action
    {
        [FormerlySerializedAs("Agents")] [SerializeReference] public BlackboardVariable<GameObject> agents;
        [FormerlySerializedAs("Player")] [SerializeReference] public BlackboardVariable<GameObject> player;
        [FormerlySerializedAs("AgentEyeLocation")] [SerializeReference] public BlackboardVariable<GameObject> agentEyeLocation;
        [FormerlySerializedAs("PlayerLookAtLocation")] [SerializeReference] public BlackboardVariable<GameObject> playerLookAtLocation;
        [FormerlySerializedAs("_halfConeFOV")] [SerializeReference] public BlackboardVariable<float> halfConeFOV = new(3f);
        [FormerlySerializedAs("_visionDistanceSquare")] [SerializeReference] public BlackboardVariable<float> visionDistanceSquare = new(5.0f);
        [SerializeReference] public BlackboardVariable<bool> detectingPlayer;
        [SerializeReference] public BlackboardVariable<bool> shouldPatrol;
        [SerializeReference] public BlackboardVariable<bool> playerIsVisible;
        
        private static int _nextID;
        private int _instanceID;

        private const float CheckFrequencySec = 0.05f;
        private float _checkTimer;
        private static bool _initialized;

        protected override Status OnStart()
        {
            if (_initialized) return Status.Running;

            _initialized = true;
            _instanceID = _nextID++;
            _checkTimer = (_instanceID % 1000) * (2/60.0f); // every other frame at 60fps
    
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            _checkTimer -= Time.deltaTime;
            if (!(_checkTimer < 0f)) return Status.Running;
            
            _checkTimer += CheckFrequencySec;
            
            Status status = CheckForPlayer();
            if (status == Status.Running && playerIsVisible.Value)
            {
                playerIsVisible.Value = false;
                status = Status.Success;
            }

            return status;
        }

        protected override void OnEnd()
        {
        }
        
        private Status CheckForPlayer()
        {
            if (agents.Value == null || player.Value == null ||
                agentEyeLocation.Value == null || playerLookAtLocation.Value == null)
            {
                Debug.LogError("SearchForPlayerAction: One or more required GameObjects are not assigned.");
                return Status.Failure;
            }
            
            Transform enemyT = agents.Value.transform;
            Transform playerT = player.Value.transform;

            Vector3 enemyPos = enemyT.position;
            Vector3 playerPos = playerT.position;

            float dx = playerPos.x - enemyPos.x;
            float dz = playerPos.z - enemyPos.z;
            float distanceSqr = dx * dx + dz * dz;
            if (distanceSqr > visionDistanceSquare.Value) // too far
                return Status.Running;

            Vector3 forward = enemyT.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 toPlayer = new Vector3(dx, 0f, dz).normalized;
            float dot = Vector3.Dot(forward, toPlayer);
            float cosHalfFOV = Mathf.Cos(halfConeFOV.Value * Mathf.Deg2Rad);
            if (dot < cosHalfFOV) // not in FOV
                return Status.Running;

            Vector3 origin = agentEyeLocation.Value.transform.position;
            Vector3 targetCenter = playerLookAtLocation.Value.transform.position;
            Vector3 rayDir = targetCenter - origin;
            float rayDist = rayDir.magnitude;
            rayDir /= rayDist;

            if (!Physics.Raycast(origin, rayDir, out RaycastHit hit, rayDist)) return HandlePlayerSeen(); // nothing hit, player is visible
            
            return hit.transform != playerT ? Status.Running : HandlePlayerSeen(); // did it hit player?
        }

        private Status HandlePlayerSeen()
        {
            detectingPlayer.Value = true;
            shouldPatrol.Value = false;
            playerIsVisible.Value = true;
            
            return Status.Success;
        }
    }
}

