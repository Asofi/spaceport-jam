using UnityEngine;
using SpaceportJam.Core;
using SpaceportJam.Grid;
using System.Collections.Generic;

namespace SpaceportJam.Dock
{
    public class DockManager : MonoBehaviour
    {
        public static DockManager Instance { get; private set; }
        
        [SerializeField] private int _capacity = 5;
        private List<ShipController> _dockedShips = new List<ShipController>();

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.OnShipLaunched += HandleShipLaunched;
        }

        private void OnDisable()
        {
            EventBus.OnShipLaunched -= HandleShipLaunched;
        }

        private void HandleShipLaunched(ShipController ship)
        {
            // In Phase 1, we just log or destroy. 
            // In Phase 2, we will move the ship to a dock slot.
            // For now, let's simulate the ship arriving at dock.
            
            if (_dockedShips.Count < _capacity)
            {
                _dockedShips.Add(ship);
                Debug.Log($"Ship docked! Count: {_dockedShips.Count}/{_capacity}");
                
                // Logic to check passengers would go here
            }
            else
            {
                Debug.Log("Dock is full! Game Over condition would trigger here.");
            }
        }

        public void RemoveShip(ShipController ship)
        {
            if (_dockedShips.Contains(ship))
            {
                _dockedShips.Remove(ship);
            }
        }
    }
}

