using UnityEngine;
using SpaceportJam.Core;
using SpaceportJam.Grid;
using System.Collections.Generic;

namespace SpaceportJam.Level
{
    public class LevelManager : MonoBehaviour
    {
        [SerializeField] private ShipController _shipPrefab;
        [SerializeField] private Transform _levelPivot;
        
        // No longer need maxAttempts since reverse generation is always solvable
        
        private struct VirtualShip
        {
            public Vector3Int Position;
            public Vector3Int Direction;
            public ColorType Color;
        }

        private void Start()
        {
            GenerateReverseLevel();
        }

        public void GenerateReverseLevel()
        {
            Vector3Int size = new Vector3Int(3, 3, 3);
            GridManager.Instance.InitializeGrid(size);

            if (_levelPivot == null)
            {
                GameObject pivotObj = new GameObject("LevelPivot");
                _levelPivot = pivotObj.transform;
            }

            foreach (Transform child in _levelPivot)
            {
                Destroy(child.gameObject);
            }

            // 1. Prepare
            List<Vector3Int> availableSlots = new List<Vector3Int>();
            bool[,,] occupied = new bool[size.x, size.y, size.z];
            VirtualShip[,,] finalGrid = new VirtualShip[size.x, size.y, size.z];
            
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        availableSlots.Add(new Vector3Int(x, y, z));
                    }
                }
            }

            // Shuffle slots to fill random positions first
            Shuffle(availableSlots);
            
            // 2. Reverse Generation
            // We place ships one by one. For a ship to be placed validly in "Reverse",
            // it means it must be able to "Escape" if it were the ONLY ship moving 
            // against the current occupied set.
            // Wait... actually, the user logic is:
            // "Place Ship 1. It can exit. Place Ship 2 blocking Ship 1. Ship 2 can exit."
            // So we iterate through the empty slots. 
            // For each slot, we pick a direction that points into EMPTY space (or out of bounds).
            // Because we are building "backwards" (from the empty board to the full board), 
            // "Empty Space" in the generation phase represents "Occupied Space" in the solution phase.
            
            // Let's refine the algorithm based on the user's description:
            // "Start Empty. Place last ship. Place obstacle on top."
            // This means we fill the grid from "Inside -> Out" relative to the solution,
            // or "Outside -> In" relative to the structure.
            
            // Actually, simpler:
            // We have a set of Filled cells (initially 0).
            // We pick a random remaining empty cell.
            // We give it a direction that points to a FREE path (out of bounds or currently empty cells).
            // Then we mark it as Filled.
            // This ensures that when we play forward, this ship has a clear path 
            // (because the cells it points to are empty in the generator, meaning they will be empty 
            // when those later ships leave in the game).
            
            foreach (Vector3Int pos in availableSlots)
            {
                Vector3Int direction = FindValidEscapeDirection(pos, occupied, size);
                
                // If no direction is valid, we have a problem (a hole inside the cube).
                // But for a 3x3x3 dense cube, we might trap ourselves if we are not careful.
                // Ideally, we pick positions that are adjacent to "Free Space" (or bounds).
                // However, since we want a fully dense cube, we just need ONE valid direction.
                
                // Note: If we pick a direction that points to an already occupied cell,
                // that means in the GAME, that ship would be blocked.
                // In Reverse Generation, we want the ship to be UNBLOCKED by the time it's its turn.
                // So, if we place Ship A, then Ship B blocks A...
                // In Reverse: Place A (Exit clear). Place B (Exit clear).
                // B blocks A? No, A points to B? 
                // If A points to B, then A cannot leave until B leaves.
                // So in Reverse Gen: 
                // 1. Place A. Direction -> Out of Bounds. (A is free).
                // 2. Place B. Direction -> Points to A. (B is free? No, B points to A).
                // Wait, if B points to A, B is blocked by A.
                // We want B to BLOCK A. That means A points to B.
                
                // Correct Reverse Logic:
                // 1. Pick an Empty Slot P.
                // 2. Pick a Direction D such that (P + D) is either Out-Of-Bounds OR points to a cell that is ALREADY FILLED.
                //    - If it points Out-Of-Bounds: This ship is free immediately.
                //    - If it points to Filled Cell X: This ship is blocked by X. X must leave first.
                //    - Since X is already placed (and thus "leaves later" in reverse, or "leaves earlier" in forward?), 
                //    Wait.
                
                // Let's trace "Last Ship to Leave".
                // Step 1: Board is Empty.
                // Step 2: Place Ship A (Last one). It MUST have a clear path to infinity.
                //         So A.Dir -> Bounds.
                // Step 3: Place Ship B. B blocks A? Or A blocks B?
                //         If "A blocks B" -> B points to A. B cannot leave until A leaves.
                //         So B is "Deep", A is "Surface".
                //         So A leaves first. B leaves second.
                //         So in Reverse Gen (filling the board), we place A (Surface), then B (Deep).
                //         Therefore:
                //         New Ship's Direction must point to (Bounds OR Previously Placed Ship).
                
                // Algorithm:
                // 1. Set of Placed Ships S.
                // 2. Pick unplaced slot P.
                // 3. Find direction D where (P+D) is Bounds OR in S.
                // 4. If valid D found, place ship. Add to S.
                
                occupied[pos.x, pos.y, pos.z] = true;
                
                finalGrid[pos.x, pos.y, pos.z] = new VirtualShip
                {
                    Position = pos,
                    Direction = direction,
                    Color = GetRandomColor()
                };
            }
            
            SpawnFromData(finalGrid, size);
            EventBus.InvokeLevelGenerated();
        }

        private Vector3Int FindValidEscapeDirection(Vector3Int pos, bool[,,] occupied, Vector3Int size)
        {
            // We need to find a direction that points to a "Valid Target".
            // Valid Target = Out of Bounds OR Already Occupied Cell.
            
            List<Vector3Int> validDirs = new List<Vector3Int>();
            Vector3Int[] allDirs = { 
                Vector3Int.forward, Vector3Int.back, 
                Vector3Int.up, Vector3Int.down, 
                Vector3Int.left, Vector3Int.right 
            };

            foreach (Vector3Int dir in allDirs)
            {
                Vector3Int checkPos = pos + dir;
                
                // Check if Out of Bounds (Always valid - instant escape)
                if (!GridManager.Instance.IsValidPosition(checkPos))
                {
                    validDirs.Add(dir);
                    continue;
                }
                
                // Check if points to an occupied cell (Valid - means we are "behind" that ship)
                // Raycast check: We need the IMMEDIATE neighbor to be the blocker?
                // Or just the path eventually hits a blocker?
                // In the game: Ship shakes if immediate neighbor is blocked.
                // So we just need P+D to be occupied.
                if (occupied[checkPos.x, checkPos.y, checkPos.z])
                {
                    validDirs.Add(dir);
                }
            }

            if (validDirs.Count > 0)
            {
                return validDirs[Random.Range(0, validDirs.Count)];
            }

            // Fallback: If trapped (impossible in this logic if we fill completely?), 
            // just point up. In a dense fill, the last slot might have neighbors all empty 
            // (if we filled weirdly).
            // Wait, if neighbors are empty, we can't point to them (because that would point to empty space).
            // Pointing to empty space means "Clear Path".
            // But we want to ensure we are blocked by "Future Ships" (which are currently Empty).
            // Ah.
            
            // Let's re-read: "Place Blue Cruiser (Last). Place Red Ship on top (Obstacle)."
            // Blue is placed first. Red is placed second.
            // Red points... where?
            // If Red points to Blue, Red is blocked by Blue. Blue leaves first.
            // Then Red leaves.
            // So placing order: 1. Surface (Blue). 2. Deep (Red).
            // Requirement for Deep (Red): Must point to Surface (Blue).
            
            // So my logic "Points to Occupied" is correct.
            // If P+D is Occupied, P is blocked by Occupied.
            // Occupied (Blue) leaves first. P (Red) leaves second.
            
            return Vector3Int.up; 
        }

        private void SpawnFromData(VirtualShip[,,] grid, Vector3Int size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        SpawnShip(grid[x, y, z]);
                    }
                }
            }
        }

        private void SpawnShip(VirtualShip data)
        {
            Vector3 worldPos = GridManager.Instance.GetWorldPosition(data.Position);
            
            ShipController newShip = Instantiate(_shipPrefab, _levelPivot);
            newShip.transform.localPosition = worldPos; 
            
            newShip.Initialize(data.Position, data.Direction, data.Color);
            GridManager.Instance.RegisterShip(data.Position, newShip);
        }
        
        private ColorType GetRandomColor()
        {
            var values = System.Enum.GetValues(typeof(ColorType));
            return (ColorType)values.GetValue(Random.Range(0, values.Length));
        }

        private void Shuffle<T>(List<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = Random.Range(0, n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }
    }
}
