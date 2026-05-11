using UnityEngine;
using UnityEngine.InputSystem;

namespace FleetCommand.Core
{
    /// <summary>
    /// Controls main camera panning and zooming for map navigation.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        /// <summary>
        /// The panning speed applied when moving the camera.
        /// </summary>
        public float panSpeed = 10f;

        /// <summary>
        /// The zoom speed applied from mouse scroll input.
        /// </summary>
        public float zoomSpeed = 10f;

        /// <summary>
        /// The minimum camera height allowed during zoom.
        /// </summary>
        public float minZoom = 5f;

        /// <summary>
        /// The maximum camera height allowed during zoom.
        /// </summary>
        public float maxZoom = 50f;

        private Camera mainCamera;

        private void Awake()
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("CameraController requires a camera tagged MainCamera.", this);
                enabled = false;
                return;
            }

            if (minZoom > maxZoom)
            {
                float temp = minZoom;
                minZoom = maxZoom;
                maxZoom = temp;
            }
        }

        private void Update()
        {
            HandlePan();
            HandleZoom();

            if (Keyboard.current == null)
            {
                return;
            }

            // Camera panning with WASD or Arrow keys
            float horizontal = 0f;
            float vertical = 0f;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            {
                vertical = 1f;
            }

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            {
                vertical = -1f;
            }

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                horizontal = -1f;
            }

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                horizontal = 1f;
            }

            if (horizontal != 0f || vertical != 0f)
            {
                Vector3 right = mainCamera.transform.right;
                right.y = 0f;
                right.Normalize();

                Vector3 forward = mainCamera.transform.forward;
                forward.y = 0f;
                forward.Normalize();

                Vector3 moveDirection = -((right * horizontal) + (forward * vertical));
                mainCamera.transform.position += moveDirection * panSpeed * Time.deltaTime;
            }
        }

        private void HandlePan()
        {
            if (Mouse.current == null)
            {
                return;
            }

            if (!Mouse.current.middleButton.isPressed)
            {
                return;
            }

            float deltaX = Mouse.current.delta.x.ReadValue();
            float deltaY = Mouse.current.delta.y.ReadValue();

            Vector3 movement = new Vector3(-deltaX, 0f, -deltaY) * panSpeed * Time.deltaTime;
            mainCamera.transform.position += movement;
        }

        private void HandleZoom()
        {
            if (Mouse.current == null)
            {
                return;
            }

            float scroll = Mouse.current.scroll.y.ReadValue();
            if (Mathf.Approximately(scroll, 0f))
            {
                return;
            }

            Vector3 position = mainCamera.transform.position;
            position.y = Mathf.Clamp(position.y - (scroll * zoomSpeed), minZoom, maxZoom);
            mainCamera.transform.position = position;
        }
    }
}
