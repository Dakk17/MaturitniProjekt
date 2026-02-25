using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using System.Runtime.CompilerServices;
using System;

public class VoxelTiles : MonoBehaviour
{
    #region Variables
    [Header("Voxel Size Settings")]
    [SerializeField] public int _width;
    [SerializeField] public int _height;
    [SerializeField] public int _depth;
    [Header("Perlin Noise Settings")] 
    [Range(0f, 1f)]
    [SerializeField] public float _perlinX = 0.05f;
    [Range(0f, 1f)]
    [SerializeField] public float _perlinZ = 0.05f;
    // [SerializeField] public int _perinScale= 1;
    [SerializeField] public int _perlinSeed; 
    [SerializeField] public int _islandSeed; 
    [Header("World Generation Type Settings")]
    [SerializeField] public bool _generateUniversalPlatform;
    [SerializeField] public GridType _gridType = GridType.Flat;
    [SerializeField] public HeightMapType _heightMapType = HeightMapType.None;
    [SerializeField] public Material _blockMaterial;

    [Header("Vegetation Settings")]
    [Range(0f, 0.25f)]
    [SerializeField] public float _treeDensity = 0.05f;
    [SerializeField] public int _minTreeHeight = 6;
    [SerializeField] public int _maxTreeHeight = 9;
    
    public VoxelStats[,,] _voxelGrid;
    public List<Vector3> _vertices;
    public List<int> _triangles;
    public VoxelMaps _voxelMap;
    public List<Color> _voxelColors;
    // private Dictionary<Faces, bool[,,]> _faceMaps;

    #endregion

    #region Enums
    public enum Faces
    {
        Front,
        Back,
        Left,
        Right,
        Top,
        Bottom,
        BottomCW
    }
    public enum HeightMapType
    {
        None,           // žádná heightmap (rovina)
        RandomHills,    // random kopečky
        CentralHill     // velký středový kopec
    }
    public enum GridType
    {
        Flat, // rovný terén (kvádr)
        Island // ostrov (random díry)
    }
    #endregion
    public void GenerateWorld()
    {
        if (_vertices != null) _vertices.Clear();
        if (_triangles != null) _triangles.Clear();

        _width  = math.min(_width, 100);
        _height = math.min(_height, 100);
        _depth = math.min(_depth, 100);
        _voxelGrid = new VoxelStats[_width, _height, _depth];
        FillVoxels();
        GenerateVegetation();
        UpdateVisibleFaces(_voxelGrid);


        int voxelCount = _width * _height * _depth;
        int estimatedVisibleQuads = voxelCount / 10; // odhad 10% voxelů bude viditelných

        _vertices = new List<Vector3>(estimatedVisibleQuads * 4);
        _triangles = new List<int>(estimatedVisibleQuads * 6);
        _voxelColors = new List<Color>(estimatedVisibleQuads * 4);

        _voxelMap = GenVoxelMap();
        #region GreedyMesh Invoke
        GreedyMesh(map: _voxelMap.frontMap, mapName: Faces.Front);
        GreedyMesh(map: _voxelMap.backMap, mapName: Faces.Back);
        GreedyMesh(map: _voxelMap.topMap, mapName: Faces.Top);
        GreedyMesh(map: _voxelMap.botMap, mapName: Faces.Bottom);
        GreedyMesh(map: _voxelMap.rightMap, mapName: Faces.Right);
        GreedyMesh(map: _voxelMap.leftMap, mapName: Faces.Left);
        #endregion
        GenVoxelsMesh();
    }

    #region Voxel Generation
    // void GenVoxel() // RYCHLEJŠÍ ALE NEMÁ TO PŘIZPŮSOBIVOST
    // {
    //     VoxelStats voxel = _voxelGrid[0, 0, 0];

    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Front, isGreedyMesh: false, normalSpacing: 1);
    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Back, isGreedyMesh: false, normalSpacing: 1);
    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Top, isGreedyMesh: false, normalSpacing: 1);   
    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Bottom, isGreedyMesh: false, normalSpacing: 1);
    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Right, isGreedyMesh: false, normalSpacing: 1);      
    //         AddFace(_vertices, _triangles, 0, 0, 0, faceName: Faces.Left, isGreedyMesh: false, normalSpacing: 1);              
    // }

    // void GenVoxels()
    // {
    //     for (int x = 0; x < _width; x++)
    //     {
    //         for (int y = 0; y < _height; y++)
    //         {
    //             for (int z = 0; z < _depth; z++)
    //             {
    //                 VoxelStats voxel = _voxelGrid[x, y, z];

    //                 if (!voxel.Generated)
    //                 {
    //                     if (_generateUniversalPlatform)
    //                     {                            
    //                         if (y > 0)
    //                         {
    //                             if (!_voxelGrid[x, y - 1, z].TopFaceVisible)
    //                             {
    //                                 AddFace(_vertices, _triangles, x, y, z, faceName: Faces.BottomCW, isGreedyMesh: false, normalSpacing: 1);
    //                             }
    //                         }
    //                         else if (y == 0)
    //                         {
    //                              AddFace(_vertices, _triangles, x, y, z, faceName: Faces.BottomCW, isGreedyMesh: false, normalSpacing: 1);
    //                         }
    //                     }
    //                     continue;
    //                 }

    //                 if (voxel.FrontFaceVisible)
    //                     {
    //                         AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Front, isGreedyMesh: false, normalSpacing: 1);
    //                         Debug.Log("trueF");
    //                     }

    //                 if (voxel.LeftFaceVisible)
    //                 {
    //                     AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Left, isGreedyMesh: false, normalSpacing: 1);
    //                     Debug.Log("trueL");
    //                 }

    //                 if (voxel.RightFaceVisible)
    //                 {
    //                     AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Right, isGreedyMesh: false, normalSpacing: 1);
    //                     Debug.Log("trueR");
    //                 }
                    
    //                 if (voxel.BottomFaceVisible)
    //                 {
    //                     AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Bottom, isGreedyMesh: false, normalSpacing: 1);
    //                     Debug.Log("trueBo");
    //                 }

    //                 if (voxel.TopFaceVisible)
    //                 {
    //                     AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Top, isGreedyMesh: false, normalSpacing: 1);
    //                     Debug.Log("trueT");
    //                 }

    //                 if (voxel.BackFaceVisible)
    //                 {
    //                     AddFace(_vertices, _triangles, x, y, z, faceName: Faces.Back, isGreedyMesh: false, normalSpacing: 1);
    //                     Debug.Log("trueBA");
    //                 }
                    
    //             }
    //         }
    //     }
    // }

    void GenVoxelsMesh()
    {
        Mesh mesh = new Mesh();
        // Unity mesh indexy jsou 16-bit (max 65000 vertexů). 
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; // Přepnutí na 32-bit pro více vertexů

        mesh.SetVertices(_vertices);
        mesh.SetTriangles(_triangles, 0);
        mesh.SetColors(_voxelColors);
        
        mesh.RecalculateNormals(); 

        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
        
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

        mf.mesh = mesh;

        // MATERIÁL Z INSPEKTORU
        if (_blockMaterial != null)
        {
            mr.material = _blockMaterial;
        }
        else
        {
            // Fallback jen pro jistotu
            Debug.LogWarning("Chybí Material! Vytvářím provizorní.");
            Material tempMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            tempMat.color = Color.green;
            tempMat.SetFloat("_Smoothness", 0f); // Vypne lesk
            mr.material = tempMat;
        }
    }
    void FillVoxels()
    {
        int skyBuffer = Math.Min(20, Mathf.RoundToInt(_height * 0.3f)); // 30% výšky jako "nebe"
        int voxelIndex = 0;
        
        int terrainMaxHeight = _height - skyBuffer;
        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                for (int z = 0; z < _depth; z++)
                {
                    bool generated = true;

                    switch (_gridType)
                    {
                        case GridType.Island:
                            generated = IslandGen(x: x, y: y, z: z, seed: _islandSeed);
                            break;
                    }

                    if (generated)
                    {
                        switch (_heightMapType)
                        {
                            case HeightMapType.None:
                                generated = y < 2; // Flat bude vždy vysoký 2 bloky
                                break;
                            case HeightMapType.RandomHills:
                                generated = generated && RandomHillGen(x: x, y: y, z: z, seed: _perlinSeed, maxHeight: terrainMaxHeight, perlinX: _perlinX, perlinZ: _perlinZ);
                                break;
                            case HeightMapType.CentralHill:
                                generated = generated && CentralHillGen(x: x, y: y, z: z, perlinSeed: _perlinSeed, maxHeight: terrainMaxHeight, perlinX: _perlinX, perlinZ: _perlinZ);
                                break;
                        }
                    }

                    VoxelStats newVoxel = new VoxelStats(index: voxelIndex, generated: generated);
                    if (generated)
                    {
                       newVoxel.Type = BlockType.Grass; 
                    }
                    _voxelGrid[x, y, z] = newVoxel;
                    voxelIndex++;
                }
            }
        }
    }

    void UpdateVisibleFaces(VoxelStats[,,] grid)
    {
        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                for (int z = 0; z < _depth; z++)
                {
                    VoxelStats voxel = grid[x, y, z];

                    // -------- TESTOVACÍ MEZERY --------
                    // grid[3, 3, 0].Generated = false;
                    // grid[5, 4, 3].Generated = false;
                    // grid[5, 3, 3].Generated = false;                    
                    // grid[2, 4, 3].Generated = false;
                    // grid[3, 4, 2].Generated = false;
                    if (!voxel.Generated) continue;

                    voxel.LeftFaceVisible   = (x == 0)           || !grid[x - 1, y, z].Generated;
                    voxel.RightFaceVisible  = (x == _width - 1)  || !grid[x + 1, y, z].Generated;
                    voxel.BottomFaceVisible = (y == 0)           || !grid[x, y - 1, z].Generated;
                    voxel.TopFaceVisible    = (y == _height - 1) || !grid[x, y + 1, z].Generated;
                    voxel.FrontFaceVisible  = (z == 0)           || !grid[x, y, z - 1].Generated;
                    voxel.BackFaceVisible   = (z == _depth - 1)  || !grid[x, y, z + 1].Generated;

                    if (!voxel.LeftFaceVisible &&
                        !voxel.RightFaceVisible &&
                        !voxel.BottomFaceVisible &&
                        !voxel.TopFaceVisible &&
                        !voxel.FrontFaceVisible &&
                        !voxel.BackFaceVisible)
                    {
                        voxel.Boxed = true; 
                    }

                    if (!voxel.TopFaceVisible && !voxel.Boxed)
                        {
                            voxel.Occupied = true;
                        }
                    
                    // Velmi důležitá aktualizace kopie voxelu zpět do gridu
                    // Tohle by nemuselo být nutné, pokud by VoxelStats byla class místo struct, jenže teď je to struct a ta dělá kopie, takže potřebujeme vložit novou kopii zpět do gridu
                    // Bez tohoto by nefungoval face culling, neboli nic by tato funkce nedělala 
                    grid[x, y, z] = voxel; // VELMI DŮLEŽITÝ BOD
                }
            }
        }
    }

    BlockType GetBlockType(int i, int j, int k, Faces faces)
    {
        int x,y,z;
        x = y = z = 0;
        switch (faces)
        {
            case Faces.Left:
            case Faces.Right:
                x = i; y = j; z = k;
                break;
            case Faces.Front:
            case Faces.Back:
                z = i; x = j; y = k;
                break;
            case Faces.Top:
            case Faces.Bottom:
                y = i; x = j; z = k;
                break;
        } 
        return _voxelGrid[x, y, z].Type;
    }

    void GreedyMesh(bool[,,] map, Faces mapName)
    {
        int dim0 = map.GetLength(0);
        int dim1 = map.GetLength(1);
        int dim2 = map.GetLength(2);    

        for (int i = 0; i < dim0; i++)
        {
            for (int j = 0; j < dim1; j++)
            {
                for (int k = 0; k < dim2; k++)
                {
                    Vector3 cords = new Vector3(i, j, k);
                    // i, j, k != x, y, z --> je to random, ale dim0 je vždy pohyb po té ose
                    // Možnost udělat j, k kontrolu na x, y, z --> buď přidat parametr, který to určuje, nebo staticky nastavit konkrétní hodnoty pro leftMap, frontMap,... 

                    if (map[i, j, k] == false) continue; // False na zastavení/hranici true hodnot --> Změnit continue na něco jiného, teď to jen ignoruje false hodnoty
                    if (map[i, j, k] == true)
                    {
                        BlockType type = GetBlockType(i, j, k, mapName);

                        int width = 1;
                        int height = 1;

                        while (k + width < dim2 &&
                         map[i, j, k + width] == true &&
                         GetBlockType(i, j, k + width, mapName) == type)
                        {
                            width++;
                        }

                        bool canExpand = true;
                        while (j + height < dim1 && canExpand)
                        {
                            for (int x = 0; x < width; x++)
                            {
                                if (!map[i, j + height, k + x] ||
                                    GetBlockType(i, j + height, k + x, mapName) != type)
                                {
                                    canExpand = false;
                                    break;
                                }
                            }
                            if (canExpand)
                            {
                                height++;
                            }
                        }
                        // Převod mapových souřadnic na souřadnice gridu
                        int sizeX = 1, sizeY = 1, sizeZ = 1;
                        switch (mapName)
                        {
                            case Faces.Left:
                            case Faces.Right:
                                // cords jsou default X, Y, Z
                                cords = new Vector3(i, j, k);
                                sizeX = 1;
                                sizeY = height;
                                sizeZ = width;
                                break;

                            case Faces.Front:
                            case Faces.Back:
                                // cords jsou Z, X, Y                       
                                cords = new Vector3(j, k, i);
                                sizeX = height;  
                                sizeY = width;   
                                sizeZ = 1;
                                break;

                            case Faces.Top:
                            case Faces.Bottom:
                                // cords jsou Y, X, Z                       
                                cords = new Vector3(j, i, k);
                                sizeX = height;  
                                sizeY = 1;   
                                sizeZ = width;
                                break;
                        }


                        AddFace(vertices: _vertices, triangles: _triangles, x: (int)cords.x, y: (int)cords.y, z: (int)cords.z, faceName: mapName, isGreedyMesh: true, normalSpacing: 1, blockType: type, width: sizeX, height: sizeY, depth: sizeZ);

                        for (int dy = 0; dy < height; dy++)
                        {
                            for (int dx = 0; dx < width; dx++)
                            {
                                map[i, j + dy, k + dx] = false;
                            }
                        }
                    }
                }
            }
        }
    }

    VoxelMaps GenVoxelMap()
    {
        _voxelMap = new VoxelMaps(_width, _height, _depth);

        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                for (int z = 0; z < _depth; z++)
                {
                    VoxelStats voxel = _voxelGrid[x, y, z];

                    if (!voxel.Boxed)
                    {
                        _voxelMap.topMap[y, x, z] = voxel.TopFaceVisible && voxel.Generated;
                        _voxelMap.botMap[y, x, z] = voxel.BottomFaceVisible && voxel.Generated;
                        _voxelMap.leftMap[x, y, z] = voxel.LeftFaceVisible && voxel.Generated;
                        _voxelMap.rightMap[x, y, z] = voxel.RightFaceVisible && voxel.Generated;
                        _voxelMap.frontMap[z, x, y] = voxel.FrontFaceVisible && voxel.Generated;
                        _voxelMap.backMap[z, x, y] = voxel.BackFaceVisible && voxel.Generated;
                    }
                }
            }
        }        
        return _voxelMap; 
    }

    #endregion

    #region Terrain Generation
    bool IslandGen(int x, int y, int z, int seed)
    {
        // Seed hash pro konzistenci
        int h = (seed * 73856093) ^ (seed * 19349663);
        float seedOffsetX = h * 0.0001f;
        float seedOffsetZ = h * 0.0002f;

        // Normalizovaná pozice
        float nx = x / (float)_width;
        float nz = z / (float)_depth;

        // Vícevrstvá Perlin noise pro tvar ostrova
        float shape1 = Mathf.PerlinNoise(nx * 3f + seedOffsetX, nz * 3f + seedOffsetZ);
        float shape2 = Mathf.PerlinNoise(nx * 7f + seedOffsetX, nz * 7f + seedOffsetZ);
        float shape3 = Mathf.PerlinNoise(nx * 15f + seedOffsetX, nz * 15f + seedOffsetZ);

        float combinedShape = shape1 * 0.6f + shape2 * 0.3f + shape3 * 0.1f;

        // Seed-dependent asymetrie
        float asymmetry = Mathf.PerlinNoise(nx * 5f + seedOffsetZ, nz * 5f + seedOffsetX) * 0.5f + 0.5f;
        combinedShape *= asymmetry;

        // Distance falloff – hlavní ostrov
        float centerX = _width / 2f;
        float centerZ = _depth / 2f;
        float factorX = 1f - Mathf.Pow(Mathf.Abs(x - centerX) / centerX, 1.5f); // upravit pro tvar
        float factorZ = 1f - Mathf.Pow(Mathf.Abs(z - centerZ) / centerZ, 1.5f);
        float falloff = factorX * factorZ;

        // Kombinace falloff + shape
        combinedShape *= 0.7f + 0.3f * falloff; // 0.7 = minimum pro malé souostroví

        // Threshold – rozhoduje land vs water
        float threshold = 0.4f;

        bool generated = combinedShape > threshold;
        return generated;
    }

    bool CentralHillGen(int x, int y, int z, int perlinSeed, int maxHeight, float perlinX = 0.1f, float perlinZ = 0.1f)
    {
        // Seed mix pro větší rozptyl
        int hashedSeed = (perlinSeed * 73856093) ^ (perlinSeed * 19349663);
        float seedOffset = hashedSeed * 0.0001f; 

        // Hlavní Perlin noise 
        float noise = Mathf.PerlinNoise((x + seedOffset) * perlinX, (z + seedOffset) * perlinZ);

        // Vzdálenost od středu (nepřesně)
        float centerX = _width / 2f;
        float centerZ = _depth / 2f;
        float factorX = 1f - Mathf.Pow(Mathf.Abs(x - centerX) / centerX, 1.2f); // 1.2 pro nerovnoměrné snížení
        float factorZ = 1f - Mathf.Pow(Mathf.Abs(z - centerZ) / centerZ, 1.2f);

        // Přídavný šum pro nepravidelnost
        float noise2 = Mathf.PerlinNoise((x + seedOffset) * perlinX * 0.5f, (z + seedOffset) * perlinZ * 0.5f);
        float randomOffset = (noise2 - 0.5f) * 0.3f; // -0.15 .. +0.15

        // Kombinace perlinů
        float combined = Mathf.Clamp01(noise * (factorX * factorZ + randomOffset));

        int hillHeight = Mathf.RoundToInt(combined * maxHeight);
        if (hillHeight >= maxHeight) hillHeight = maxHeight - 1;
        bool generated = y <= hillHeight;

        return generated;
    }

    bool RandomHillGen(int x, int y, int z, int seed, int maxHeight, float perlinX = 0.1f, float perlinZ = 0.1f)
    {
        // Seed mix pro větší rozptyl 
        int hashedSeed = (seed * 73856093) ^ (seed * 19349663);
        float seedOffset = hashedSeed * 0.0001f; 

        // Hlavní perlin 
        float noise = Mathf.PerlinNoise((x + seedOffset) * perlinX, (z + seedOffset) * perlinZ);

        // Druhý perlin
        float noise2 = Mathf.PerlinNoise((x + seedOffset) * perlinX * 0.5f, (z + seedOffset) * perlinZ * 0.5f);
        float randomOffset = (noise2 - 0.5f) * 0.3f; // -0.15 .. +0.15

        // Kombinace
        float combined = Mathf.Clamp01(noise + randomOffset);

        int hillHeight = Mathf.RoundToInt(combined * maxHeight);
        if (hillHeight >= maxHeight) hillHeight = maxHeight - 1;
        bool generated = y <= hillHeight;

        return generated;
    }

    #endregion

    #region FaceGen

    void AddFace(List<Vector3> vertices, List<int> triangles, int x, int y, int z, Faces faceName,bool isGreedyMesh, int normalSpacing, BlockType blockType, int width = -1, int height = -1, int depth = -1)
    {
        int startIndex = vertices.Count;

        if (!isGreedyMesh || width < 0 || height < 0 || depth < 0)
        {
            width = normalSpacing;
            height = normalSpacing;
            depth = normalSpacing;
        }

        Color color = GetColor(blockType);
        _voxelColors.Add(color);
        _voxelColors.Add(color);
        _voxelColors.Add(color);
        _voxelColors.Add(color);

        switch (faceName)
        {
            case Faces.Left:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z));
                vertices.Add(new Vector3(x, y + height, z));
                vertices.Add(new Vector3(x, y, z + depth));
                vertices.Add(new Vector3(x, y + height, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);

                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 3);
                triangles.Add(startIndex + 1);
                break;

            case Faces.Right:
                // 4 vrcholy
                vertices.Add(new Vector3(x + width, y, z));
                vertices.Add(new Vector3(x + width, y + height, z));
                vertices.Add(new Vector3(x + width, y, z + depth));
                vertices.Add(new Vector3(x + width, y + height, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 2);

                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 3);
                break;

            case Faces.Back:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z + depth));
                vertices.Add(new Vector3(x + width, y, z + depth));
                vertices.Add(new Vector3(x, y + height, z + depth));
                vertices.Add(new Vector3(x + width, y + height, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 2);

                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 3);
                triangles.Add(startIndex + 2);
                break;

            case Faces.Front:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z));
                vertices.Add(new Vector3(x + width, y, z));
                vertices.Add(new Vector3(x, y + height, z));
                vertices.Add(new Vector3(x + width, y + height, z));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);

                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 3);
                triangles.Add(startIndex + 1);
                break;

            case Faces.Top:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y + height, z));
                vertices.Add(new Vector3(x + width, y + height, z));
                vertices.Add(new Vector3(x, y + height, z + depth));
                vertices.Add(new Vector3(x + width, y + height, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);

                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 3);
                break;

            case Faces.Bottom:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z));
                vertices.Add(new Vector3(x + width, y, z));
                vertices.Add(new Vector3(x, y, z + depth));
                vertices.Add(new Vector3(x + width, y, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 3);

                triangles.Add(startIndex + 3);
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 1);
                break;

            case Faces.BottomCW:
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z));
                vertices.Add(new Vector3(x + width, y, z));
                vertices.Add(new Vector3(x, y, z + depth));
                vertices.Add(new Vector3(x + width, y, z + depth));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);

                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 3);
                break;

            default:
                Debug.Log($"Chybně zadané jméno: {faceName}!!!!, přidávání front face!!!!");
                // 4 vrcholy
                vertices.Add(new Vector3(x, y, z));
                vertices.Add(new Vector3(x + width, y, z));
                vertices.Add(new Vector3(x, y + height, z));
                vertices.Add(new Vector3(x + width, y + height, z));

                // 2 triangly
                triangles.Add(startIndex + 0);
                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 1);

                triangles.Add(startIndex + 2);
                triangles.Add(startIndex + 3);
                triangles.Add(startIndex + 1);
                break;
        }
    }    
    #endregion

    #region VegetationGeneration
    int GetTerrainHeight(int x, int z)
    {
        for (int y = _height - 1; y >= 0; y--)
        {
            if (_voxelGrid[x, y, z].Generated)
            {
                return y;
            }
        }
        return -1; // Není terén 
    }

    private void SpawnTree(int x, int y, int z)
    {
        int treeHeight = UnityEngine.Random.Range(_minTreeHeight, _maxTreeHeight);

        for (int i = 1; i <= treeHeight; i++)
        {
            if (y + i < _height)
            {
                VoxelStats voxel = _voxelGrid[x, y + i, z];
                voxel.Generated = true; // Kmen stromu
                voxel.Type = BlockType.Wood;
                _voxelGrid[x, y + i, z] = voxel;
            }
        }

        BlockType treeLeafColor;
        float random = UnityEngine.Random.value;

        if (random < 0.2f) treeLeafColor = BlockType.LeavesGreen;
        else if (random < 0.55f) treeLeafColor = BlockType.LeavesYellow;
        else if (random < 0.7f) treeLeafColor = BlockType.LeavesPink;
        else if (random < 0.85f) treeLeafColor = BlockType.LeavesRed;
        else treeLeafColor = BlockType.LeavesOrange;

        int leafStart = y + treeHeight - 2;
        int leafEnd = y + treeHeight + 1;

        for (int ly = leafStart; ly <= leafEnd; ly++)
        {
            if (ly < 0 || ly >= _height) continue;

            int radius = (ly == leafStart || ly == leafEnd) ? 1 : 2;

            for (int lx = x - radius; lx <= x + radius; lx++)
            {
                for (int lz = z - radius; lz <= z + radius; lz++)
                {
                    if (lx >= 0 && lx < _width && lz >= 0 && lz < _depth)
                    {
                        if (Mathf.Abs(lx - x) + Mathf.Abs(lz - z) <= radius) // Diamond shape
                        {
                            if (UnityEngine.Random.value > 0.8f) continue; // Náhodné vynechání listů pro lepší vzhled
                            VoxelStats leafVoxel = _voxelGrid[lx, ly, lz];
                            leafVoxel.Generated = true;
                            leafVoxel.Type = treeLeafColor;
                            _voxelGrid[lx, ly, lz] = leafVoxel;
                        }
                    }
                }
            }
        }
    }

    private void GenerateVegetation()
    {
        //Náhodný generátor 
        System.Random prng = new System.Random(_islandSeed); // Stejný seed jako má ostrov

        // Dočasný list
        int estimatedTreeCount = (int)(_width * _depth * _treeDensity); // Odhad pro kapacitu
        List<Vector3Int> treePositions = new List<Vector3Int>(estimatedTreeCount);

        //POUZE ČTENÍ TERÉNU
        for (int x = 0; x < _width; x++)
        {
            for (int z = 0; z < _depth; z++)
            {
                int y = GetTerrainHeight(x, z);

                if (y == -1 ) continue; // Žádný terén 

                if (x < 2 || x > _width - 3 || z < 2 || z > _depth - 3) continue; // Okraje

                // prng.NextDouble() dá číslo 0 až 1
                if (prng.NextDouble() < _treeDensity)
                {
                   treePositions.Add(new Vector3Int(x, y, z)); // POUZE ULOŽENÍ POZICE
                }
            }
        }

        // ZAPISOVÁNÍ STROMŮ
        foreach (var pos in treePositions)
        {
            SpawnTree(pos.x, pos.y, pos.z);
        }
    }
    #endregion

    Color GetColor(BlockType type)
    {
        switch (type)
        {
            case BlockType.Grass:
                return new Color(0.1f, 0.7f, 0.1f); // Zelená
            case BlockType.Wood:
                return new Color(0.29f, 0.17f, 0.09f); // Hnědá
            case BlockType.LeavesGreen:
                return new Color(0.2f, 0.51f, 0.2f); // Lesní zelená
            case BlockType.LeavesYellow:
                return new Color(0.71f, 0.66f, 0.11f); // Žlutá
            case BlockType.LeavesPink:
                return new Color(0.9f, 0.5f, 0.6f); // Světle růžová
            case BlockType.LeavesRed:
                return new Color(0.93f, 0.02f, 0.0f);
            case BlockType.LeavesOrange:
                return new Color(0.94f, 0.4f, 0.04f); // Oranžová
            default:
                return Color.clear; // Air nebo neznámý typ
        }
    }
}

#region  Classes

public enum BlockType : byte // ve VoxelStats máme 2B pro padding. Normálně je enum int (4B), proto převedeme na byte a zbyde nám 1B padding
{
    Air,
    Grass,
    Wood,
    LeavesGreen,
    LeavesYellow,
    LeavesPink,
    LeavesRed,
    LeavesOrange,
}

public struct VoxelStats
{
    // OPTIMALIZACE BOOL HODNOT
    // Normálně tady byla class místo structu, ale class zabírá 8 bytů pro hlavičku a 8 bytů jako pointer na data
    // Struct zabírá pouze velikost dat + dorovnávací padding.
    // VoxelStats má dohromady 10 bool hodnot z toho jeden bool má 1 byte, takže celkem 10 bytů + 6 bytů jako padding = 16 bytů + 8 bytů hlavička + 8 bytů pointer = 32 bytů
    // class je reference type, takže adresa má 8 bytů + 32 našich bytů dat je celkem 40 bytů
    // struct by obsahoval pouze 10 bytů + menší padding na 16 bytů což je o 2,5x méně
    // Pro ještě větší optimalizaci používám takzvaný "bitmaping", kde můžu zapsat do jednoho bytu 8 bool hodnot (1 bit = true/false)
    // Takže místo 10 bool hodnot použiju ushort (16 bitů, neboli 2 byty) a každou bool hodnotu uložím jako jeden bit v ushortu
    // Finální velikost structu je tedy 2 byty + 6 bytů padding a to je 8 bytů (pokud počítáme s int Index, tak dostaneme 2 + 4 byty + 2 padding). Takže rychlost je momentálně 5x lepší jak u class
    // PŘÍKLAD PRO LEPŠÍ PŘEDSTAVU:
    // Mám velikost tohoto světa 100x30x100 = 300000 voxelů
    // Pokud bych použil class, tak by to zabralo 300000 * 40 bytů = 12 000 000 bytů = cca 11.4 MB
    // Pokud použiju struct, tak dostaneme 300000 * 8 bytů = 2 400 000 bytů = cca 2.3 MB. To je cca 5x menší hodnota. Při větším světě bych například ze 1GB RAM využíval pouze 200MB RAM
    
    // Mesh index (4 byty)
    // POŘADÁ JE DŮLEŽITÉ JINAK BY VZNIKL PADDING. NAPŘÍKLAD KDYBYCH MĚL _flags -> Index -> Type, tak by vznikl padding 2 byty mezi _flags a Index, protože chce začínat na 4B
    // Výsledek u špatného uspořádání by byl 2B (_flags) + 2B (padding) + 4B (Index) + 1B (Type) + 3B (padding) = 12B celkem
    public int Index;
    private ushort _flags;

    public BlockType Type; // 1 byte, zbývá 1 padding byte

    // Definice masek pro jednotlivé bool hodnoty
    private const ushort MASK_GENERATED = 1; // 0000 0000 0000 0001
    private const ushort MASK_OCCUPIED  = 2; // 0000 000 0000 0010
    private const ushort MASK_VISIBLE   = 4; // 0000 0000 0000 0100
    private const ushort MASK_BOXED     = 8; // 0000 0000 0000 1000

    // Masky pro faces
    private const ushort MASK_RIGHT  = 16;  // 0000 0000 0001 0000
    private const ushort MASK_LEFT   = 32;  // 0000 0000 0010 0000
    private const ushort MASK_TOP    = 64;  // 0000 0000 0100 0000
    private const ushort MASK_BOTTOM = 128; // 0000 0000 1000 0000
    private const ushort MASK_FRONT  = 256; // 0000 0001 0000 0000
    private const ushort MASK_BACK   = 512; // 0000 0010 0000 0000


    public VoxelStats(int index, bool generated = true)
    {
        Index = index;
        _flags = 0; // vynulovat každou hodnotu
        Type = BlockType.Air;

        // Default hodnoty
        if (generated) _flags |= MASK_GENERATED;
        _flags |= MASK_VISIBLE; 

        // Deafault faces
        _flags |= MASK_RIGHT;
        _flags |= MASK_LEFT;
        _flags |= MASK_TOP;
        _flags |= MASK_BOTTOM;
        _flags |= MASK_FRONT;
        _flags |= MASK_BACK;
    }

    // Properties, fungují jako bool, ale zapisují do bitů
    public bool Generated
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] //inlining pro větší rychlost (Shlukuje více skoků do jednoho - místo 2 instrukcí je to jedna)
        get => (_flags & MASK_GENERATED) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_GENERATED) : (ushort)(_flags & ~MASK_GENERATED); 
    }
    public bool Occupied
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_OCCUPIED) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_OCCUPIED) : (ushort)(_flags & ~MASK_OCCUPIED);
    }
    public bool Visible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_VISIBLE) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_VISIBLE) : (ushort)(_flags & ~MASK_VISIBLE);
    }
    public bool Boxed
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_BOXED) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_BOXED) : (ushort)(_flags & ~MASK_BOXED);
    }

    //Faces
    public bool RightFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_RIGHT) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_RIGHT) : (ushort)(_flags & ~MASK_RIGHT);
    }
    public bool LeftFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_LEFT) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_LEFT) : (ushort)(_flags & ~MASK_LEFT);
    }
    public bool TopFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_TOP) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_TOP) : (ushort)(_flags & ~MASK_TOP);
    }
    public bool BottomFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_BOTTOM) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_BOTTOM) : (ushort)(_flags & ~MASK_BOTTOM);
    }
    public bool FrontFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_FRONT) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_FRONT) : (ushort)(_flags & ~MASK_FRONT);
    }
    public bool BackFaceVisible
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (_flags & MASK_BACK) != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _flags = value ? (ushort)(_flags | MASK_BACK) : (ushort)(_flags & ~MASK_BACK);
    }
}

// VoxelStats se upravila na struct pro lepší výkon
// Nicméně VoxelMaps zůstává class, protože obsahuje arraye (pole) a ty musí být reference type (což class je a struct ne)
// Naopak kdybych implementoval VoxelMaps jako struct, tak by se při každém předání do funkce kopírovaly všechny pole a to je velmi neefektivní
public class VoxelMaps
{
    public bool[,,] leftMap; // Y a Z
    public bool[,,] rightMap; // Y a Z
    public bool[,,] frontMap; // X a Y
    public bool[,,] backMap; // X a Y
    public bool[,,] topMap; // X a Z
    public bool[,,] botMap; // X a Z

    public VoxelMaps(int width, int height, int depth)
    {
        leftMap  = new bool[width, height, depth];
        rightMap = new bool[width, height, depth];
        frontMap = new bool[depth, width, height];
        backMap  = new bool[depth, width, height];
        topMap   = new bool[height, width, depth];
        botMap   = new bool[height, width, depth];
    }
}

#endregion