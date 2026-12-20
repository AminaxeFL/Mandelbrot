using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class FractalWorld : MonoBehaviour
{
    public Transform player;
    public Transform enemy;
    public float enemyDistance = 4f;
    public Material material;
    public float chunkSize = 18f;
    public int viewRadius = 2;
    public int chunksPerFrame = 6;
    public int mengerDepth = 2;
    public int maxFaces = 6000;
    public bool useColliders = true;
    public bool addFloor = true;
    public float spawnClearRadius = 15f;

    static readonly int[] DirX = { 1, -1, 0, 0, 0, 0 };
    static readonly int[] DirY = { 0, 0, 1, -1, 0, 0 };
    static readonly int[] DirZ = { 0, 0, 0, 0, 1, -1 };

    static readonly Vector3[] FaceNormal =
    {
        Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
    };

    static readonly Vector3[] FaceU =
    {
        Vector3.up, Vector3.forward, Vector3.forward, Vector3.right, Vector3.right, Vector3.up
    };

    static readonly Vector3[] FaceV =
    {
        Vector3.forward, Vector3.up, Vector3.right, Vector3.forward, Vector3.up, Vector3.right
    };

    readonly Dictionary<Vector3Int, GameObject> chunks = new Dictionary<Vector3Int, GameObject>();
    readonly List<Vector3Int> removeList = new List<Vector3Int>();
    readonly Collider[] overlaps = new Collider[32];
    readonly RaycastHit[] rayHits = new RaycastHit[32];

    float floorLevel;
    Transform floor;

    void Start()
    {
        floorLevel = transform.position.y - chunkSize / 6f;

        if (addFloor)
        {
            GameObject floorObject = new GameObject("FractalFloor");
            floorObject.transform.SetParent(transform, false);
            BoxCollider floorCollider = floorObject.AddComponent<BoxCollider>();
            floorCollider.size = new Vector3(2000f, 1f, 2000f);
            floor = floorObject.transform;
        }

        if (useColliders) SpawnOnWorld();
    }

    void SpawnOnWorld()
    {
        CharacterController controller = player.GetComponent<CharacterController>();
        float playerHalfHeight = controller.height * 0.5f - controller.center.y;
        float playerRadius = controller.radius;
        Vector3 playerPosition = SnapToSurface(player.position, playerHalfHeight, playerRadius, Vector3.zero, 0f);
        player.position = playerPosition;

        Vector3 direction = enemy.position - player.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) direction = player.forward;
        direction.Normalize();

        SphereCollider enemyCollider = enemy.GetComponent<SphereCollider>();
        float enemyHalfHeight = enemyCollider.radius;
        float enemyRadius = enemyCollider.radius;
        Vector3 desired = playerPosition + direction * enemyDistance;
        enemy.position = SnapToSurface(desired, enemyHalfHeight, enemyRadius, playerPosition, 2.5f);
    }

    Vector3 SnapToSurface(Vector3 position, float halfHeight, float radius, Vector3 avoidPosition, float avoidDistance)
    {
        Vector3 best = Vector3.zero;
        float bestScore = float.NegativeInfinity;
        bool found = false;

        for (int searchRadius = 0; searchRadius <= 4; searchRadius++)
        {
            for (int x = -searchRadius; x <= searchRadius; x++)
            {
                for (int z = -searchRadius; z <= searchRadius; z++)
                {
                    if (Mathf.Abs(x) != searchRadius && Mathf.Abs(z) != searchRadius) continue;

                    Vector3 sample = new Vector3(position.x + x * 2f, position.y, position.z + z * 2f);
                    if (!TryFindSurface(sample, out float surfaceY)) continue;

                    Vector3 candidate = new Vector3(sample.x, surfaceY + halfHeight, sample.z);
                    if (!HasClearance(candidate, surfaceY, halfHeight, radius)) continue;
                    if (avoidDistance > 0f && Vector3.Distance(candidate, avoidPosition) < avoidDistance) continue;

                    float score = OpenScore(candidate) - Vector2.Distance(new Vector2(sample.x, sample.z), new Vector2(position.x, position.z)) * 0.05f;
                    if (found && score <= bestScore) continue;

                    best = candidate;
                    bestScore = score;
                    found = true;
                }
            }
        }

        if (found) return best;
        return new Vector3(position.x, floorLevel + halfHeight, position.z);
    }

    float OpenScore(Vector3 position)
    {
        float side = RayDistance(position, Vector3.right, 6f);
        side = Mathf.Min(side, RayDistance(position, Vector3.left, 6f));
        side = Mathf.Min(side, RayDistance(position, Vector3.forward, 12f));
        side = Mathf.Min(side, RayDistance(position, Vector3.back, 12f));
        float up = RayDistance(position, Vector3.up, 8f);
        return side + up * 0.25f;
    }

    float RayDistance(Vector3 origin, Vector3 direction, float maxDistance)
    {
        int count = Physics.RaycastNonAlloc(new Ray(origin, direction), rayHits, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = maxDistance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = rayHits[i];
            if (!hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.distance < nearest) nearest = hit.distance;
        }
        return nearest;
    }

    bool HasClearance(Vector3 position, float surfaceY, float halfHeight, float radius)
    {
        float segment = Mathf.Max(halfHeight - radius - 0.08f, 0f);
        Vector3 bottom = position - Vector3.up * segment;
        Vector3 top = position + Vector3.up * segment;

        int overlapCount = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlapCount; i++)
        {
            if (overlaps[i].transform.IsChildOf(transform)) return false;
        }

        Ray ray = new Ray(new Vector3(position.x, surfaceY + 0.05f, position.z), Vector3.up);
        int hitCount = Physics.RaycastNonAlloc(ray, rayHits, halfHeight * 2f + 0.5f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            if (rayHits[i].collider.transform.IsChildOf(transform)) return false;
        }

        return true;
    }

    bool TryFindSurface(Vector3 position, out float surfaceY)
    {
        Vector3Int cell = Cell(position);
        GetOrCreateChunk(cell);
        GetOrCreateChunk(cell + Vector3Int.down);
        Physics.SyncTransforms();

        surfaceY = 0f;
        bool found = false;
        Ray ray = new Ray(position + Vector3.up * 2f, Vector3.down);
        int count = Physics.RaycastNonAlloc(ray, rayHits, chunkSize * 2f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = rayHits[i];
            if (!(hit.collider is MeshCollider) || !hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.normal.y < 0.5f) continue;
            if (found && hit.point.y <= surfaceY) continue;

            surfaceY = hit.point.y;
            found = true;
        }

        return found;
    }

    GameObject GetOrCreateChunk(Vector3Int cell)
    {
        if (chunks.TryGetValue(cell, out GameObject chunk)) return chunk;
        chunk = CreateChunk(cell, useColliders);
        chunks.Add(cell, chunk);
        return chunk;
    }

    void Update()
    {
        Vector3Int center = Cell(player.position);

        if (addFloor)
            floor.position = new Vector3(player.position.x, floorLevel - 0.5f, player.position.z);

        RemoveFarChunks(center);
        CreateNearChunks(center);
    }

    void RemoveFarChunks(Vector3Int center)
    {
        removeList.Clear();
        foreach (Vector3Int key in chunks.Keys)
        {
            Vector3Int delta = key - center;
            if (Mathf.Abs(delta.x) > viewRadius || Mathf.Abs(delta.y) > viewRadius || Mathf.Abs(delta.z) > viewRadius)
                removeList.Add(key);
        }

        for (int i = 0; i < removeList.Count; i++)
        {
            Destroy(chunks[removeList[i]]);
            chunks.Remove(removeList[i]);
        }
    }

    void CreateNearChunks(Vector3Int center)
    {
        int made = 0;
        for (int x = -viewRadius; x <= viewRadius; x++)
        {
            for (int y = -viewRadius; y <= viewRadius; y++)
            {
                for (int z = -viewRadius; z <= viewRadius; z++)
                {
                    if (made >= chunksPerFrame) return;

                    Vector3Int cell = center + new Vector3Int(x, y, z);
                    if (chunks.ContainsKey(cell)) continue;

                    chunks.Add(cell, CreateChunk(cell, useColliders));
                    made++;
                }
            }
        }
    }

    Vector3Int Cell(Vector3 position)
    {
        return new Vector3Int(
            Mathf.RoundToInt((position.x - transform.position.x) / chunkSize),
            Mathf.RoundToInt((position.y - transform.position.y) / chunkSize),
            Mathf.RoundToInt((position.z - transform.position.z) / chunkSize));
    }

    GameObject CreateChunk(Vector3Int cell, bool collide)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<int> tris = new List<int>();
        float half = chunkSize * 0.5f;
        Vector3 chunkCenter = transform.TransformPoint(new Vector3(cell.x * chunkSize, cell.y * chunkSize, cell.z * chunkSize));
        BuildMenger(verts, normals, tris, half, chunkCenter);

        Mesh mesh = new Mesh();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        GameObject chunk = new GameObject("FractalChunk");
        chunk.transform.SetParent(transform, false);
        chunk.transform.localPosition = new Vector3(cell.x * chunkSize, cell.y * chunkSize, cell.z * chunkSize);

        chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
        chunk.AddComponent<MeshRenderer>().sharedMaterial = material;

        if (collide && verts.Count > 0)
            chunk.AddComponent<MeshCollider>().sharedMesh = mesh;

        return chunk;
    }

    void BuildMenger(List<Vector3> verts, List<Vector3> normals, List<int> tris, float half, Vector3 chunkCenter)
    {
        int n = 1;
        for (int i = 0; i < mengerDepth; i++) n *= 3;

        float cell = chunkSize / n;
        float origin = -half;
        bool[] solid = new bool[n * n * n];

        for (int x = 0; x < n; x++)
        {
            for (int y = 0; y < n; y++)
            {
                for (int z = 0; z < n; z++)
                {
                    bool isSolid = MengerSolid(x, y, z);
                    if (spawnClearRadius > 0f)
                    {
                        Vector3 worldCenter = chunkCenter + new Vector3(
                            origin + (x + 0.5f) * cell,
                            origin + (y + 0.5f) * cell,
                            origin + (z + 0.5f) * cell);
                        float dx = worldCenter.x - transform.position.x;
                        float dz = worldCenter.z - transform.position.z;
                        if (dx * dx + dz * dz <= spawnClearRadius * spawnClearRadius)
                        {
                            if (worldCenter.y > floorLevel) isSolid = false;
                            else if (worldCenter.y > floorLevel - cell) isSolid = true;
                        }
                    }
                    solid[(x * n + y) * n + z] = isSolid;
                }
            }
        }

        int faces = 0;
        for (int x = 0; x < n; x++)
        {
            for (int y = 0; y < n; y++)
            {
                for (int z = 0; z < n; z++)
                {
                    if (!solid[(x * n + y) * n + z]) continue;

                    Vector3 center = new Vector3(
                        origin + (x + 0.5f) * cell,
                        origin + (y + 0.5f) * cell,
                        origin + (z + 0.5f) * cell);

                    for (int d = 0; d < 6; d++)
                    {
                        if (faces >= maxFaces) return;

                        int nx = x + DirX[d];
                        int ny = y + DirY[d];
                        int nz = z + DirZ[d];
                        bool open = nx < 0 || ny < 0 || nz < 0 || nx >= n || ny >= n || nz >= n
                            || !solid[(nx * n + ny) * n + nz];
                        if (!open) continue;

                        AddFace(center, cell * 0.5f, d, verts, normals, tris);
                        faces++;
                    }
                }
            }
        }
    }

    bool MengerSolid(int x, int y, int z)
    {
        for (int i = 0; i < mengerDepth; i++)
        {
            int middle = (x % 3 == 1 ? 1 : 0) + (y % 3 == 1 ? 1 : 0) + (z % 3 == 1 ? 1 : 0);
            if (middle >= 2) return false;
            x /= 3;
            y /= 3;
            z /= 3;
        }
        return true;
    }

    void AddFace(Vector3 center, float half, int dir, List<Vector3> verts, List<Vector3> normals, List<int> tris)
    {
        Vector3 normal = FaceNormal[dir];
        Vector3 u = FaceU[dir];
        Vector3 v = FaceV[dir];
        Vector3 point = center + normal * half;
        int start = verts.Count;

        verts.Add(point - u * half - v * half);
        verts.Add(point + u * half - v * half);
        verts.Add(point + u * half + v * half);
        verts.Add(point - u * half + v * half);

        for (int i = 0; i < 4; i++) normals.Add(normal);

        tris.Add(start);
        tris.Add(start + 1);
        tris.Add(start + 2);
        tris.Add(start);
        tris.Add(start + 2);
        tris.Add(start + 3);
    }
}
