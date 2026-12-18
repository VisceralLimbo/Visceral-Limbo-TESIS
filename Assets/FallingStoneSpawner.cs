
using System.Collections;
using UnityEngine;

public class FallingStoneSpawner : MonoBehaviour
{
    [Header("Piedra")]
    [SerializeField] private FallingStoneTrap stonePrefab;
    [SerializeField] private Transform spawnPoint;

    [Header("Respawn aleatorio")]
    [SerializeField] private float minRespawnDelay = 2f;
    [SerializeField] private float maxRespawnDelay = 4f;

    [Header("Particulas")]
    [SerializeField] private GameObject spawnParticles;

    private FallingStoneTrap currentStone;

    private void Start()
    {
        if (stonePrefab == null)
        {
            enabled = false;
            return;
        }

        if (spawnPoint == null)
            spawnPoint = transform;

        StartCoroutine(SpawnCycle());
    }

    private IEnumerator SpawnCycle()
    {
        while (true)
        {
            // spawneo aleatorio mente la peidra en el spawn
            float randomDelay = Random.Range(
                minRespawnDelay,
                maxRespawnDelay
            );

            yield return new WaitForSeconds(randomDelay);

            // instancio
            currentStone = Instantiate(
                stonePrefab,
                spawnPoint.position,
                spawnPoint.rotation
            );

            // particulas
            if (spawnParticles != null)
            {
                GameObject particles = Instantiate(
                    spawnParticles,
                    spawnPoint.position,
                    Quaternion.identity
                );

                Destroy(particles, 5f);
            }

            // se rompe
            while (currentStone != null)
            {
                yield return null;
            }
        }
    }
}
