using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelGenerator : MonoBehaviour {

    [SerializeField]
    private int width, height, border;
    [SerializeField]
    [Range(0.001f, 100)]
    private float scale;
    [SerializeField]
    [Range(1, 7)]
    private int octaves;
    [SerializeField]
    [Range(0f, 1f)]
    private float persistance;
    [SerializeField]
    private float lacunarity;
    [SerializeField]
    private int offsetX, offsetY;
    [SerializeField]
    TileBase wallTile, floorTile;
    [SerializeField]
    private Tilemap wallTilemap, floorTilemap;
    [SerializeField]
    [Range(0f, 1f)]
    private float wallThreshold;

    [SerializeField]
    private bool randomSeed = true;
    [SerializeField]
    private int seed;

    [Header("Spawning")]
    [SerializeField]
    private GameObject cat;
    [SerializeField]
    private GameObject npcPrefab;
    [SerializeField]
    private Sprite[] npcSprites;
    [SerializeField]
    private int npcCount = 3;
    [SerializeField]
    private string[] dialogueFiles;

    private readonly List<Vector3Int> floorCells = new List<Vector3Int>();
    private readonly List<Vector3Int> openCells = new List<Vector3Int>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        Generate();
        Spawn();
    }

    public void Generate() {
        int usedSeed = randomSeed ? Random.Range(int.MinValue, int.MaxValue) : seed;
        Random.InitState(usedSeed);
        float[,] noise = NoiseGenerator.generate(width, height, scale, octaves, persistance, lacunarity, new Vector2(offsetX, offsetY), usedSeed);
        
        for (int j = 0; j < height; j++) {
            for (int i = 0; i < width; i++) {
                if(i < border || j < border || i >= width - border || j >= height - border) {
                    noise[i,j] = 1;
                }
            }
        }

        floorCells.Clear();
        openCells.Clear();
        Vector3Int[] wallPositions = new Vector3Int[width * height];
        TileBase[] wallTiles = new TileBase[width * height];
        Vector3Int[] floorPositions = new Vector3Int[width * height];
        TileBase[] floorTiles = new TileBase[width * height];
        for (int j = 0; j < height; j++) {
            for (int i = 0; i < width; i++) {
                if(noise[i, j] > wallThreshold) {
                    wallPositions[j * width + i] = new Vector3Int(i, j);
                    wallTiles[j * width + i] = wallTile;
                } else {
                    floorPositions[j * width + i] = new Vector3Int(i, j);
                    floorTiles[j * width + i] = floorTile;
                    floorCells.Add(new Vector3Int(i, j));
                }
            }
        }
        for (int j = 1; j < height - 1; j++) {
            for (int i = 1; i < width - 1; i++) {
                if(IsFloor(noise, i, j) && IsFloor(noise, i - 1, j - 1) && IsFloor(noise, i, j - 1) && IsFloor(noise, i + 1, j - 1)
                   && IsFloor(noise, i - 1, j) && IsFloor(noise, i + 1, j)
                   && IsFloor(noise, i - 1, j + 1) && IsFloor(noise, i, j + 1) && IsFloor(noise, i + 1, j + 1)) {
                    openCells.Add(new Vector3Int(i, j));
                }
            }
        }
        wallTilemap.ClearAllTiles();
        floorTilemap.ClearAllTiles();
        wallTilemap.SetTiles(wallPositions, wallTiles);
        floorTilemap.SetTiles(floorPositions, floorTiles);
    }

    private bool IsFloor(float[,] noise, int i, int j) {
        return i > 0 && j > 0 && i < width - 1 && j < height - 1 && noise[i, j] <= wallThreshold;
    }

    private void Spawn() {
        if(cat != null) {
            cat.transform.position = RandomFloorPosition();
        }
        if(npcPrefab == null) {
            return;
        }
        for(int i = 0; i < npcCount; i++) {
            GameObject npc = Instantiate(npcPrefab, RandomFloorPosition(), Quaternion.identity);
            npc.GetComponent<SpriteRenderer>().sprite = npcSprites[Random.Range(0, npcSprites.Length)];
            NPCDialogue npcDialogue = npc.GetComponent<NPCDialogue>();
            if(npcDialogue == null) {
                continue;
            }
            if(dialogueFiles != null && dialogueFiles.Length > 0) {
                npcDialogue.SetDialogueFile(dialogueFiles[Random.Range(0, dialogueFiles.Length)]);
            }
        }
    }

    private Vector3 RandomFloorPosition() {
        List<Vector3Int> cells = openCells.Count > 0 ? openCells : floorCells;
        if(cells.Count == 0) {
            return wallTilemap.transform.position;
        }
        Vector3Int cell = cells[Random.Range(0, cells.Count)];
        return wallTilemap.GetCellCenterWorld(cell);
    }

    void OnValidate() {
        if(width < 1) width = 1;
        if(height < 1) height = 1;
        if(border < 0) border = 1;
        if(border > (int) width/2) border = (int) width/2;
        if(lacunarity < 1) lacunarity = 1f;
        if(octaves < 1) octaves = 1;
    }
}
