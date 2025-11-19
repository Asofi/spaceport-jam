using UnityEngine;
using SpaceportJam.Core;

namespace SpaceportJam.Passenger
{
    public class PassengerController : MonoBehaviour
    {
        public ColorType DesiredColor { get; private set; }

        public void Initialize(ColorType color)
        {
            DesiredColor = color;
        }

        // Stub for passenger logic
        // e.g., MoveToDock(), BoardShip(), etc.
    }
}

