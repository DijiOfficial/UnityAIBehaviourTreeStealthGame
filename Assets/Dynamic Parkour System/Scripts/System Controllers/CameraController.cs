/*
MIT License

Copyright (c) 2023 Èric Canela
Contact: knela96@gmail.com or @knela96 twitter
*/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

namespace Climbing
{
    public class CameraController : MonoBehaviour
    {
        // private CinemachineTransposer cameraOffset;

        public Vector3 _offset;
        public Vector3 _default;
        private Vector3 _target;

        public float maxTime = 2.0f;
        private float curTime = 0.0f;
        private bool anim = false;

        void Start()
        {
            // var vcam = GetComponent<CinemachineVirtualCamera>();
            // if (vcam)
            //     cameraOffset = vcam.GetCinemachineComponent<CinemachineTransposer>();
        }

        void Update()
        {
            // Lerps Camera Position to the new offset
            // if (anim)
            // {
            //     curTime += Time.deltaTime / maxTime;
            //     cameraOffset.m_FollowOffset = Vector3.Lerp(cameraOffset.m_FollowOffset, _target, curTime);
            // }
            //
            // if (curTime >= 1.0f)
            //     anim = false;
        }

        /// <summary>
        /// Adds Offset to the camera while being on Climbing or inGround
        /// </summary>
        public void newOffset(bool offset)
        {
            _target = offset ? _offset : _default;
            anim = true;
            curTime = 0;
        }
    }
}