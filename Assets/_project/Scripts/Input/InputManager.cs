using UnityEngine;
using UnityEngine.InputSystem;
using SpaceportJam.Core;
using SpaceportJam.Grid;

namespace SpaceportJam.Input
{
    public class InputManager : MonoBehaviour
    {
        [SerializeField] private float _rotationSpeed = 0.5f;
        [SerializeField] private Transform _levelPivot;
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private InputActionAsset _inputActionAsset;

        private InputAction _lookAction;
        private InputAction _attackAction;
        
        private Vector2 _dragDelta;
        private bool _isDragging;
        private Vector2 _pointerDownPosition;
        private float _pointerDownTime;
        
        private const float TAP_THRESHOLD_DISTANCE = 10f; // Pixel distance
        private const float TAP_THRESHOLD_TIME = 0.3f;   // Seconds

        private void Awake()
        {
            if (_inputActionAsset != null)
            {
                var playerMap = _inputActionAsset.FindActionMap("Player");
                if (playerMap != null)
                {
                    _lookAction = playerMap.FindAction("Look");
                    _attackAction = playerMap.FindAction("Attack");
                }
                else
                {
                    Debug.LogError("InputManager: 'Player' action map not found in Input Action Asset.");
                }
            }
            else
            {
                Debug.LogError("InputManager: Input Action Asset is not assigned!");
            }
            
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_levelPivot == null) 
            {
                // Try to find it if not assigned
                var pivotObj = GameObject.Find("LevelPivot");
                if (pivotObj != null) _levelPivot = pivotObj.transform;
            }
        }

        private void OnEnable()
        {
            if (_inputActionAsset != null) _inputActionAsset.Enable();
            
            if (_attackAction != null)
            {
                _attackAction.started += OnPointerDown;
                _attackAction.canceled += OnPointerUp;
            }
            
            EventBus.OnLevelGenerated += HandleLevelGenerated;
        }

        private void OnDisable()
        {
            if (_attackAction != null)
            {
                _attackAction.started -= OnPointerDown;
                _attackAction.canceled -= OnPointerUp;
            }
            
            if (_inputActionAsset != null) _inputActionAsset.Disable();
            
            EventBus.OnLevelGenerated -= HandleLevelGenerated;
        }

        private void HandleLevelGenerated()
        {
            if (_levelPivot == null)
            {
                var pivotObj = GameObject.Find("LevelPivot");
                if (pivotObj != null) _levelPivot = pivotObj.transform;
            }
        }

        private void Update()
        {
            if (_levelPivot == null) return;

            // Handle Rotation
            if (_isDragging && _lookAction != null)
            {
                Vector2 delta = _lookAction.ReadValue<Vector2>();
                
                // Invert X for natural feel, Y for pitch
                // Rotating AROUND Up axis (Y) for horizontal mouse movement
                // Rotating AROUND Right axis (X) for vertical mouse movement
                
                _levelPivot.Rotate(Vector3.up, -delta.x * _rotationSpeed, Space.World);
                _levelPivot.Rotate(Vector3.right, delta.y * _rotationSpeed, Space.World);
            }
        }

        private void OnPointerDown(InputAction.CallbackContext context)
        {
            _isDragging = true;
            if (UnityEngine.InputSystem.Pointer.current != null)
            {
                _pointerDownPosition = UnityEngine.InputSystem.Pointer.current.position.ReadValue();
                _pointerDownTime = Time.time;
            }
        }

        private void OnPointerUp(InputAction.CallbackContext context)
        {
            _isDragging = false;
            
            if (UnityEngine.InputSystem.Pointer.current == null) return;

            // Check for Tap
            float timeDelta = Time.time - _pointerDownTime;
            Vector2 currentPos = UnityEngine.InputSystem.Pointer.current.position.ReadValue();
            float distDelta = Vector2.Distance(currentPos, _pointerDownPosition);

            if (timeDelta < TAP_THRESHOLD_TIME && distDelta < TAP_THRESHOLD_DISTANCE)
            {
                HandleTap(currentPos);
            }
        }

        private void HandleTap(Vector2 screenPos)
        {
            Ray ray = _mainCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                ShipController ship = hit.collider.GetComponentInParent<ShipController>();
                if (ship != null)
                {
                    ship.TryLaunch();
                }
            }
        }
    }
}
