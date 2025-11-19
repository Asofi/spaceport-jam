using System;
using SpaceportJam.Grid;
using UnityEngine;

namespace SpaceportJam.Core
{
    public static class EventBus
    {
        // Ship Events
        public static event Action<ShipController> OnShipClicked;
        public static event Action<ShipController> OnShipLaunched;
        
        // Grid/Game Events
        public static event Action OnLevelGenerated;

        public static void InvokeShipClicked(ShipController ship) => OnShipClicked?.Invoke(ship);
        public static void InvokeShipLaunched(ShipController ship) => OnShipLaunched?.Invoke(ship);
        public static void InvokeLevelGenerated() => OnLevelGenerated?.Invoke();
    }
}

