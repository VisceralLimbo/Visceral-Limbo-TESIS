using UnityEngine;

public class RoomDiscovery : MonoBehaviour
{
    [Header("solo visual del minimapa (padre)")]
    [SerializeField] private GameObject minimapVisual;

    private bool isDiscovered = false;
    private DungeonPart dungeonPart;

    private void Awake()
    {
        // empieza todo apagado
        if (minimapVisual != null)
        {
            minimapVisual.SetActive(false);
        }

        dungeonPart = GetComponentInParent<DungeonPart>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDiscovered || !other.CompareTag("Player")) return;

        isDiscovered = true;

        // se prende y queda visible
        if (minimapVisual != null)
        {
            minimapVisual.SetActive(true);
        }

        // revelo las puertas de la sala
        RevealRoomDoors();

        Destroy(this);
    }

    private void RevealRoomDoors()
    {
        if (dungeonPart == null)
        {
            return;
        }

        DoorScript[] allDoors = FindObjectsOfType<DoorScript>(true);

        int revealedCount = 0;
        // reveal para  las peurtas 
        foreach (DoorScript door in allDoors)
        {
            if (door == null)
                continue;

            DungeonEntryPoint entryPoint = door.GetEntryPointReference();

            if (entryPoint == null)
                continue;

            if (entryPoint.GetOwner() == dungeonPart || entryPoint.GetConnectedTo() == dungeonPart)
            {
                door.RevealOnMinimap();
                revealedCount++;
            }
        }
    }
}
