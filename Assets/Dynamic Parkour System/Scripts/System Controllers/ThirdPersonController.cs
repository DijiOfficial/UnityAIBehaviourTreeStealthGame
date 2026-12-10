/*
MIT License

Copyright (c) 2023 Èric Canela
Contact: knela96@gmail.com or @knela96 twitter

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (Dynamic Parkour System), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Climbing
{
    [RequireComponent(typeof(InputCharacterController))]
    [RequireComponent(typeof(MovementCharacterController))]
    [RequireComponent(typeof(AnimationCharacterController))]
    [RequireComponent(typeof(DetectionCharacterController))]
    [RequireComponent(typeof(CameraController))]
    [RequireComponent(typeof(VaultingController))]

    public class ThirdPersonController : MonoBehaviour
    {
        private static readonly int Released = Animator.StringToHash("Released");
        private static readonly int HorMovement = Animator.StringToHash("HorMovement");
        private static readonly int VertMovement = Animator.StringToHash("VertMovement");
        [HideInInspector] public InputCharacterController characterInput;
        [HideInInspector] public MovementCharacterController characterMovement;
        [HideInInspector] public AnimationCharacterController characterAnimation;
        [HideInInspector] public DetectionCharacterController characterDetection;
        [HideInInspector] public VaultingController vaultingController;
        [HideInInspector] public bool isGrounded = false;
        [HideInInspector] public bool allowMovement = true;
        [HideInInspector] public bool onAir = false;
        [HideInInspector] public bool isJumping = false;
        [HideInInspector] public bool inSlope = false;
        [HideInInspector] public bool isVaulting = false;
        [HideInInspector] public bool dummy = false;

        [Header("Cameras")]
        public CameraController cameraController;
        public Transform mainCamera;
        public Transform freeCamera;

        [Header("Step Settings")]
        [Range(0, 10.0f)] public float stepHeight = 0.8f;
        public float stepVelocity = 0.2f;

        [Header("Colliders")]
        public CapsuleCollider normalCapsuleCollider;
        public CapsuleCollider slidingCapsuleCollider;
        
        [Header("Lock-On")]
        public Transform lockOnTarget;                      
        [Range(0f, 0.5f)]
        public float lockOnTurnSmoothTime = 0.08f;        
        
        private float turnSmoothTime = 0.1f;
        private float turnSmoothVelocity;
        
        private float _animHor;
        private float _animVert;
        private float _animSmoothTime = 0.1f;
        private float _animHorVelocity;
        private float _animVertVelocity;
        public bool isAttacking;

        private void Awake()
        {
            characterInput = GetComponent<InputCharacterController>();
            characterMovement = GetComponent<MovementCharacterController>();
            characterAnimation = GetComponent<AnimationCharacterController>();
            characterDetection = GetComponent<DetectionCharacterController>();
            vaultingController = GetComponent<VaultingController>();

            if (cameraController == null)
                Debug.LogError("Attach the Camera Controller located in the Free Look Camera");
        }

        private void Start()
        {
            characterMovement.OnLanded += characterAnimation.Land;
            characterMovement.OnFall += characterAnimation.Fall;
        }

        public void SetAttacking()
        {
            isAttacking = true;
            characterMovement.SetVelocity(Vector3.zero);
        }

        void Update()
        {
            //Detect if Player is on Ground
            isGrounded = OnGround();

            //Get Input if controller and movement are not disabled
            if (!dummy && allowMovement && !isAttacking)
            {
                AddMovementInput(characterInput.movement);
                UpdateAnimationMovement(characterInput.movement);

                //Detects if Joystick is being pushed hard
                if (characterInput.run && characterInput.movement.magnitude > 0.5f)
                {
                    ToggleRun();
                }
                else if (!characterInput.run)
                {
                    ToggleWalk();
                }
            }
        }

        private void UpdateAnimationMovement(Vector2 input)
        {
            Vector3 move;

            if (lockOnTarget)
            {
                move = transform.forward * input.y + transform.right * input.x;
            }
            else
            {
                Vector3 forward = Vector3.ProjectOnPlane(mainCamera.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(mainCamera.right, Vector3.up).normalized;
                move = forward * input.y + right * input.x;
            }

            Vector3 localMove = transform.InverseTransformDirection(move);

            // Smooth interpolation
            _animHor = Mathf.SmoothDamp(_animHor, Mathf.Clamp(localMove.x, -1f, 1f), ref _animHorVelocity, _animSmoothTime);
            _animVert = Mathf.SmoothDamp(_animVert, Mathf.Clamp(localMove.z, -1f, 1f), ref _animVertVelocity, _animSmoothTime);

            characterAnimation.animator.SetFloat(HorMovement, _animHor);
            characterAnimation.animator.SetFloat(VertMovement, _animVert);
        }


        private bool OnGround()
        {
            return characterDetection.IsGrounded(stepHeight);
        }

        public void AddMovementInput(Vector2 direction)
        {
            Vector3 translation = Vector3.zero;

            translation = GroundMovement(direction);

            characterMovement.SetVelocity(Vector3.ClampMagnitude(translation, 1.0f));
        }
        
        // Vector3 GroundMovement(Vector2 input)
        // {
        //     Vector3 direction = new Vector3(input.x, 0f, input.y).normalized;
        //
        //     //Gets direction of movement relative to the camera rotation
        //     freeCamera.eulerAngles = new Vector3(0, mainCamera.eulerAngles.y, 0);
        //     Vector3 translation = freeCamera.transform.forward * input.y + freeCamera.transform.right * input.x;
        //     translation.y = 0;
        //
        //     //Detects if player is moving to any direction
        //     if (translation.magnitude > 0)
        //     {
        //         RotatePlayer(direction);
        //         characterAnimation.animator.SetBool("Released", false);
        //     }
        //     else
        //     {
        //         ToggleWalk();
        //         characterAnimation.animator.SetBool("Released", true);
        //     }
        //
        //     return translation;
        // }
        
        Vector3 GroundMovement(Vector2 input)
        {
            Vector3 direction = new Vector3(input.x, 0f, input.y).normalized;

            // Choose reference depending on lock state:
            Vector3 forward;
            Vector3 right;

            if (lockOnTarget)
            {
                // While locked: movement is relative to the player's forward (player will face target)
                forward = transform.forward;
                right = transform.right;
            }
            else
            {
                // Normal behaviour: movement is camera-relative
                // forward = Vector3.ProjectOnPlane(freeCamera.forward, Vector3.up).normalized;
                // right = Vector3.ProjectOnPlane(freeCamera.right, Vector3.up).normalized;
                freeCamera.eulerAngles = new Vector3(0, mainCamera.eulerAngles.y, 0);
                forward = freeCamera.transform.forward;
                right = freeCamera.transform.right;
            }

            Vector3 translation = forward * input.y + right * input.x;
            translation.y = 0;

            // Detects if player is moving to any direction
            if (translation.magnitude > 0)
            {
                // When locked: rotate to face the target, otherwise rotate based on camera direction
                if (lockOnTarget)
                    RotatePlayerToLockOnTarget();
                else
                    RotatePlayer(direction);

                characterAnimation.animator.SetBool(Released, false);
            }
            else
            {
                ToggleWalk();
                characterAnimation.animator.SetBool(Released, true);
            }

            return translation;
        }

        // public void RotatePlayer(Vector3 direction)
        // {
        //     //Get direction with camera rotation
        //     float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + mainCamera.eulerAngles.y;
        //
        //     //Rotate Mesh to Movement
        //     float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
        //     transform.rotation = Quaternion.Euler(0f, angle, 0f);
        // }
        
        public float rotationSpeedDegreesPerSecond = 720f; // tweak this: higher = faster turn

        public void RotatePlayer(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0005f) return;

            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + mainCamera.eulerAngles.y;
            float current = transform.eulerAngles.y;

            float maxDelta = rotationSpeedDegreesPerSecond * Time.deltaTime;
            float angle = Mathf.MoveTowardsAngle(current, targetAngle, maxDelta);

            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        }


        
        public void RotatePlayerToLockOnTarget()
        {
            if (!lockOnTarget) return;

            Vector3 dir = lockOnTarget.position - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude < Mathf.Epsilon) return;

            float targetAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, lockOnTurnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        }

        public Quaternion RotateToCameraDirection(Vector3 direction)
        {
            //Get direction with camera rotation
            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + mainCamera.eulerAngles.y;

            //Rotate Mesh to Movement
            return Quaternion.Euler(0f, targetAngle, 0f);
        }

        public void ResetMovement()
        {
            characterMovement.ResetSpeed();
        }

        public void ToggleRun()
        {
            if (characterMovement.GetState() != MovementState.Running)
            {
                characterMovement.SetCurrentState(MovementState.Running);
                characterMovement.curSpeed = characterMovement.RunSpeed;
                characterAnimation.animator.SetBool("Run", true);
            }
        }
        public void ToggleWalk()
        {
            if (characterMovement.GetState() != MovementState.Walking)
            {
                characterMovement.SetCurrentState(MovementState.Walking);
                characterMovement.curSpeed = characterMovement.walkSpeed;
                characterAnimation.animator.SetBool("Run", false);
            }
        }


        public float GetCurrentVelocity()
        {
            return characterMovement.GetVelocity().magnitude;
        }

        public void DisableController()
        {
            characterMovement.SetKinematic(true);
            characterMovement.enableFeetIK = false;
            dummy = true;
            allowMovement = false;
        }
        public void EnableController()
        {
            characterMovement.SetKinematic(false);
            characterMovement.EnableFeetIK();
            characterMovement.ApplyGravity();
            characterMovement.stopMotion = false;
            dummy = false; 
            allowMovement = true;
        }
    }
}