using UnityEngine;
using SpaceportJam.Core;
using DG.Tweening;

namespace SpaceportJam.Grid
{
    public class ShipController : MonoBehaviour
    {
        [SerializeField] private Transform _visualModel;
        
        public Vector3Int GridPosition { get; private set; }
        public Vector3 FlyDirection { get; private set; }
        public ColorType ShipColor { get; private set; }

        private bool _isLaunching = false;

        public void Initialize(Vector3Int gridPos, Vector3 direction, ColorType color)
        {
            GridPosition = gridPos;
            FlyDirection = direction;
            ShipColor = color;
            
            // Rotate visual to match direction
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // In a real game we would set materials/colors here based on ColorType
            ApplyColor(color);
        }

        private void ApplyColor(ColorType color)
        {
            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                Color materialColor = Color.white;
                switch (color)
                {
                    case ColorType.Red: materialColor = Color.red; break;
                    case ColorType.Blue: materialColor = Color.blue; break;
                    case ColorType.Green: materialColor = Color.green; break;
                    case ColorType.Yellow: materialColor = Color.yellow; break;
                    case ColorType.Purple: materialColor = new Color(0.5f, 0, 0.5f); break;
                }
                renderer.material.color = materialColor;
            }
        }

        public void TryLaunch()
        {
            if (_isLaunching) return;

            if (CanMoveForward())
            {
                Launch();
            }
            else
            {
                Shake();
            }
        }

        private bool CanMoveForward()
        {
            Vector3Int targetPos = GridPosition + Vector3Int.RoundToInt(FlyDirection);

            // Check until we leave the grid or hit something
            while (GridManager.Instance.IsValidPosition(targetPos))
            {
                if (GridManager.Instance.IsOccupied(targetPos))
                {
                    return false; // Blocked by another ship
                }
                targetPos += Vector3Int.RoundToInt(FlyDirection);
            }

            // If we exited the loop, it means we either hit the bounds (Success) or path is clear
            return true;
        }

        private void Launch()
        {
            _isLaunching = true;
            GridManager.Instance.RemoveShip(GridPosition); // Remove from grid logic immediately
            EventBus.InvokeShipLaunched(this);

            // Fly away animation
            // Important: Since we rotate the entire LevelPivot, the ship's local FlyDirection
            // is correct relative to the grid, but we need to move in WORLD space.
            // However, since the Ship is a child of LevelPivot, transform.DOMove(localDirection)
            // might be confusing if we use World Space addition.
            
            // Option A: Move in Local Space (Best if parenting is maintained)
            // transform.DOLocalMove(transform.localPosition + FlyDirection * 20f, 1f)
            
            // Option B: Move in World Space (Best if we unparent)
            // transform.SetParent(null);
            // transform.DOMove(transform.position + transform.forward * 20f, 1f)
            
            // Let's go with Option B: Unparent so it flies "true" to its current world rotation
            transform.SetParent(null);
            
            // FlyDirection is stored as a Grid Vector (e.g. 0,0,1), but the visual model is rotated to face that way.
            // So transform.forward should point in the correct world direction.
            transform.DOMove(transform.position + transform.forward * 20f, 1f)
                .SetEase(Ease.InQuad)
                .OnComplete(() => {
                    Destroy(gameObject);
                });
        }

        private void Shake()
        {
            // Feedback for blocked path
            transform.DOShakePosition(0.3f, 0.2f, 10, 90, false, true);
        }
    }
}

