using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public Transform player;
    public int minEnemies = 20;
    public float spawnInterval = 1f;
    public float minSpawnDistance = 5f;
    public float maxSpawnDistance = 8f;
    public float spawnHeight = 4f;

    readonly List<GameObject> enemies = new List<GameObject>();
    readonly RaycastHit[] rayHits = new RaycastHit[16];
    float halfHeight = 1f;
    float radius = 0.5f;
    float spawnTimer;

    void Start()
    {
        SphereCollider sphere = enemyPrefab.GetComponentInChildren<SphereCollider>();
        halfHeight = sphere.radius;
        radius = sphere.radius;
    }

    void Update()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (!enemies[i]) enemies.RemoveAt(i);
        }

        if (enemies.Count >= minEnemies) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        spawnTimer = SpawnEnemy() ? spawnInterval : 0.2f;
    }

    bool SpawnEnemy()
    {
        float up = Mathf.Max(spawnHeight * 0.5f, 0.5f);

        for (int attempt = 0; attempt < 40; attempt++)
        {
            bool far = attempt < 20;
            float minDistance = far ? minSpawnDistance : 2f;
            float maxDistance = far ? maxSpawnDistance : minSpawnDistance;
            float angle = Random.value * Mathf.PI * 2f;
            float distance = Random.Range(minDistance, maxDistance);
            float height = Random.Range(0f, up);
            Vector3 position = player.position + new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

            if (far && HasWallBetween(player.position, position)) continue;
            if (!HasSpace(position)) continue;

            GameObject spawned = Instantiate(enemyPrefab, position, Quaternion.identity);
            spawned.GetComponent<Enemy>().target = player;
            enemies.Add(spawned);
            return true;
        }

        return false;
    }

    bool HasWallBetween(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;
        if (distance < 0.01f) return false;

        int count = Physics.RaycastNonAlloc(from, direction / distance, rayHits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (rayHits[i].collider is MeshCollider) return true;
        }

        return false;
    }

    bool HasSpace(Vector3 position)
    {
        float segment = Mathf.Max(halfHeight - radius - 0.08f, 0f);
        Vector3 bottom = position - Vector3.up * segment;
        Vector3 top = position + Vector3.up * segment;
        return !Physics.CheckCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
    }
}
