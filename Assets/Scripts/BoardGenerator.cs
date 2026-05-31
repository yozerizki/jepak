using System.Collections.Generic;
using UnityEngine;


public class BoardGenerator : MonoBehaviour
{
    public GameObject tilePrefab;
    public GameObject playerPrefab;
    public GameTurnManager turnManager;
    public float tileSpacingMultiplier = 1.1f; // 1.0 = touching, >1.0 = gaps
    public float playerSizeRatio = 0.6f; // Relative to tile size

    [Header("Hero Sprites")]
    [SerializeField] private Sprite hero1Sprite;
    [SerializeField] private Sprite hero2Sprite;
    [SerializeField] private Sprite hero3Sprite;
    [SerializeField] private Sprite hero4Sprite;

    [Header("Player Offsets")]
    [SerializeField] private float playerStackOffset = 0.06f;

    [Header("Tile Sprites (GameGrid)")]
    [Tooltip("Assign manual dari Inspector. Nama sprite harus angka 1..25.")]
    [SerializeField] private Sprite[] gameGridSprites;

    private List<GameObject> tiles = new List<GameObject>();
    private readonly Dictionary<int, Sprite> gameGridSpriteMap = new Dictionary<int, Sprite>();

    void Start()
    {
        PlayerMovement.ResetFinishOrder();
        BuildGameGridSpriteMap();
        GenerateBoard();
    }

    void GenerateBoard()
    {
        Camera mainCamera = Camera.main;

        int tileNumber = 1;

        float tileWorldSize = GetTileWorldSize();
        float tileSpacing = tileWorldSize * tileSpacingMultiplier;

        float boardWidth = 5 * tileSpacing; // 6 columns (0-5), so width is 5 * spacing
        float boardHeight = 4 * tileSpacing; // 5 rows (0-4), so height is 4 * spacing

        if (mainCamera != null)
        {
            float screenHeight = GetScreenHeight(mainCamera);
            float effectiveBoardHeight = boardHeight + tileWorldSize;
            float scaleFactor = (screenHeight * 0.85f) / effectiveBoardHeight;
            transform.localScale = Vector3.one * scaleFactor;
            transform.position = new Vector3(mainCamera.transform.position.x, mainCamera.transform.position.y, transform.position.z);
        }

        float boardCenterX = boardWidth / 2f;
        float boardCenterY = boardHeight / 2f;

        for (int row = 0; row < 4; row++)
        {
            bool leftToRight = row % 2 == 0;

            for (int col = 0; col < 6; col++)
            {
                int actualCol = leftToRight ? col : 5 - col;

                Vector3 position = new Vector3(
                    (actualCol * tileSpacing) - boardCenterX,
                    (row * tileSpacing) - boardCenterY + 1f,
                    0
                );

                GameObject tile = Instantiate(tilePrefab, position, Quaternion.Euler(90, 180, 0), transform);
                tile.name = "Tile " + tileNumber;

                ApplyTileSprite(tile, tileNumber);
                
                // Add tags berdasarkan tile number
                AssignTileTag(tile, tileNumber);

                tileNumber++;
                tiles.Add(tile);
            }
        }

        // Tile 25 (puncak tengah)
        Vector3 topPosition = new Vector3(
            (2.5f * tileSpacing) - boardCenterX,
            (4 * tileSpacing) - boardCenterY + 1f,
            0
        );
        GameObject topTile = Instantiate(tilePrefab, topPosition, Quaternion.Euler(90, 180, 0), transform);
        topTile.name = "Tile 25";
        ApplyTileSprite(topTile, 25);
        AssignTileTag(topTile, 25);
        tiles.Add(topTile);

        SpawnPlayers(tileWorldSize);
    }

    void SpawnPlayers(float tileWorldSize)
    {
        if (playerPrefab == null || tiles.Count == 0)
        {
            if (playerPrefab == null)
            {
                Debug.LogWarning("Player prefab is not assigned on BoardGenerator.");
            }
            if (tiles.Count == 0)
            {
                Debug.LogWarning("No tiles available to place the player.");
            }
            return;
        }

        int playerCount = Mathf.Max(1, PlayerPrefs.GetInt("PlayerCount", 1));
        Transform[] tileTransforms = new Transform[tiles.Count];
        for (int i = 0; i < tiles.Count; i++)
        {
            tileTransforms[i] = tiles[i].transform;
        }

        List<PlayerMovement> spawnedPlayers = new List<PlayerMovement>();

        for (int i = 0; i < playerCount; i++)
        {
            GameObject player = Instantiate(
                playerPrefab,
                tileTransforms[0].position,
                Quaternion.identity,
                transform
            );
            player.SetActive(true);
            player.name = "Player " + (i + 1);

            ScalePlayerToTile(player, tileWorldSize);
            
            // Apply hero sprite instead of random color
            ApplyHeroSpriteToPlayer(player, i);

            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            if (movement != null)
            {
                movement.SetPlayerNumber(i + 1);
                movement.SetStackOffset(playerStackOffset);
                movement.Initialize(tileTransforms, 0);
                spawnedPlayers.Add(movement);
            }

            System.Type highlightType = typeof(PlayerMovement).Assembly.GetType("PlayerTurnHighlight");
            if (highlightType != null && player.GetComponent(highlightType) == null)
            {
                player.AddComponent(highlightType);
            }

            // Add PlayerScore component
            if (player.GetComponent<PlayerScore>() == null)
            {
                player.AddComponent<PlayerScore>();
            }
        }

        if (turnManager != null)
        {
            turnManager.RegisterPlayers(spawnedPlayers);
        }
        else
        {
            Debug.LogWarning("GameTurnManager is not assigned on BoardGenerator.");
        }
    }

    void AssignRandomColorToPlayer(GameObject player)
    {
        if (player == null)
        {
            return;
        }

        // Generate random color
        Color randomColor = new Color(
            Random.Range(0f, 1f),
            Random.Range(0f, 1f),
            Random.Range(0f, 1f),
            1f
        );

        Renderer renderer = player.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return;
        }

        renderer.material.color = randomColor;

        Debug.Log($"Player color: {randomColor}");
    }

    void ApplyHeroSpriteToPlayer(GameObject player, int playerIndex)
    {
        if (player == null)
        {
            return;
        }

        // Get the hero selection for this player
        int heroIndex = PlayerPrefs.GetInt($"Player{playerIndex}_Hero", -1);
        
        if (heroIndex < 0)
        {
            Debug.LogWarning($"Player {playerIndex + 1} has no hero selection. Using default color.");
            AssignRandomColorToPlayer(player);
            return;
        }

        // Get the hero sprite
        Sprite heroSprite = GetHeroSprite(heroIndex);
        
        if (heroSprite == null)
        {
            Debug.LogWarning($"Hero sprite not found for index {heroIndex}. Using default color.");
            AssignRandomColorToPlayer(player);
            return;
        }

        // Try to find a SpriteRenderer on the player
        SpriteRenderer spriteRenderer = player.GetComponentInChildren<SpriteRenderer>();
        
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = heroSprite;
            Debug.Log($"Player {playerIndex + 1} assigned Hero {heroIndex + 1} sprite");
        }
        else
        {
            // If no SpriteRenderer exists, add one
            spriteRenderer = player.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = heroSprite;
            Debug.Log($"Player {playerIndex + 1} created SpriteRenderer and assigned Hero {heroIndex + 1} sprite");
        }
    }

    Sprite GetHeroSprite(int heroIndex)
    {
        switch (heroIndex)
        {
            case 0: return hero1Sprite;
            case 1: return hero2Sprite;
            case 2: return hero3Sprite;
            case 3: return hero4Sprite;
            default: return null;
        }
    }

    void ScalePlayerToTile(GameObject player, float tileWorldSize)
    {
        if (player == null)
        {
            return;
        }

        Renderer renderer = player.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return;
        }

        float desiredSize = tileWorldSize * playerSizeRatio;
        Vector3 localSize = renderer.localBounds.size;
        float currentSize = Mathf.Max(localSize.x, localSize.y, localSize.z);
        if (currentSize <= 0f)
        {
            return;
        }

        float scaleFactor = desiredSize / currentSize;
        player.transform.localScale = player.transform.localScale * scaleFactor;
    }

    float GetScreenHeight(Camera camera)
    {
        if (camera.orthographic)
        {
            return camera.orthographicSize * 2f;
        }

        float distance = Mathf.Abs(camera.transform.position.z - transform.position.z);
        float vFOV = camera.fieldOfView * Mathf.Deg2Rad;
        return 2f * distance * Mathf.Tan(vFOV / 2f);
    }

    float GetTileWorldSize()
    {
        if (tilePrefab == null)
        {
            return 0.18f;
        }

        Renderer renderer = tilePrefab.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return 0.18f;
        }

        Vector3 size = renderer.bounds.size;
        float maxSize = Mathf.Max(size.x, size.y, size.z);
        return maxSize > 0f ? maxSize : 0.18f;
    }

    void AssignTileTag(GameObject tile, int tileNumber)
    {
        if (tile == null)
        {
            Debug.LogWarning("AssignTileTag: tile is null");
            return;
        }

        // Kartu NKRI: tile 2, 7, 8, 12, 15, 16, 18
        int[] nkriTiles = { 2, 7, 8, 12, 15, 16, 18 };
        
        // Kartu Soal: tile 3, 9, 10, 17, 19, 21, 22
        int[] soalTiles = { 3, 9, 10, 17, 19, 21, 22 };
        
        // Pancasila: tile 5, 6, 13, 20, 23
        int[] pancasilaTiles = { 5, 6, 13, 20, 23 };

        foreach (int nkri in nkriTiles)
        {
            if (tileNumber == nkri)
            {
                tile.tag = "kartu_nkri";
                Debug.Log($"Tile {tileNumber} tagged as kartu_nkri");
                return;
            }
        }

        foreach (int soal in soalTiles)
        {
            if (tileNumber == soal)
            {
                tile.tag = "kartu_soal";
                Debug.Log($"Tile {tileNumber} tagged as kartu_soal");
                return;
            }
        }

        foreach (int pancasila in pancasilaTiles)
        {
            if (tileNumber == pancasila)
            {
                tile.tag = "pancasila";
                Debug.Log($"Tile {tileNumber} tagged as pancasila");
                return;
            }
        }

        Debug.Log($"Tile {tileNumber} has no tag assigned");
    }

    void ApplyTileSprite(GameObject tile, int tileNumber)
    {
        if (tile == null)
        {
            return;
        }

        Sprite tileSprite = GetSpriteForTileNumber(tileNumber);
        if (tileSprite == null)
        {
            return;
        }

        SpriteRenderer spriteRenderer = tile.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = tileSprite;
            return;
        }

        Renderer renderer = tile.GetComponentInChildren<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            Material material = renderer.material;
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", tileSprite.texture);
            }
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", tileSprite.texture);
            }
            else
            {
                material.mainTexture = tileSprite.texture;
            }
        }
    }

    Sprite GetSpriteForTileNumber(int tileNumber)
    {
        if (gameGridSpriteMap.TryGetValue(tileNumber, out Sprite tileSprite))
        {
            return tileSprite;
        }

        Debug.LogWarning($"Sprite untuk tile {tileNumber} tidak ditemukan di gameGridSprites.");
        return null;
    }

    void BuildGameGridSpriteMap()
    {
        gameGridSpriteMap.Clear();

        if (gameGridSprites == null || gameGridSprites.Length == 0)
        {
            Debug.LogWarning("gameGridSprites belum di-assign di Inspector.");
            return;
        }

        for (int i = 0; i < gameGridSprites.Length; i++)
        {
            Sprite sprite = gameGridSprites[i];
            if (sprite == null)
            {
                continue;
            }

            if (!int.TryParse(sprite.name, out int spriteNumber))
            {
                continue;
            }

            if (spriteNumber < 1 || spriteNumber > 25)
            {
                continue;
            }

            gameGridSpriteMap[spriteNumber] = sprite;
        }

        if (gameGridSpriteMap.Count == 0)
        {
            Debug.LogWarning("Sprite gamegrid valid (nama angka 1..25) tidak ditemukan. Pastikan nama sprite adalah 1..25.");
        }
    }
}
