using System.Collections.Generic;
using UnityEngine;

public class TileGen : MonoBehaviour
{
    [SerializeField] private GameObject _tile;
    [SerializeField] private int _columns;
    [SerializeField] private int _rows;
    private float _tileSize;

    void Start()
    {
        _tileSize = _tile.GetComponent<Renderer>().bounds.size.x;
        GenerateTiles(_columns, _rows);
        CombineTiles(); // spojíme všechny do jednoho meshe
    }

    void GenerateTiles(int columns, int rows)
    {
        for (int c = 0; c < columns; c++)
        {
            for (int r = 0; r < rows; r++)
            {
                Vector3 position = new Vector3(_tileSize * r, 0, _tileSize * c);
                GameObject go = Instantiate(_tile, position, Quaternion.identity, transform);
                go.SetActive(true); // aby mesh existoval
            }
        }
    }

    void CombineTiles()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        List<CombineInstance> combineList = new List<CombineInstance>();

        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null) continue;

            CombineInstance ci = new CombineInstance();
            ci.mesh = mf.sharedMesh;
            ci.transform = mf.transform.localToWorldMatrix;
            combineList.Add(ci);

            mf.gameObject.SetActive(false); // skryj původní
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.CombineMeshes(combineList.ToArray(), true, true);

        MeshFilter mainMeshFilter = GetComponent<MeshFilter>();
        if (!mainMeshFilter) mainMeshFilter = gameObject.AddComponent<MeshFilter>();
        mainMeshFilter.mesh = combinedMesh;

        MeshRenderer mainRenderer = GetComponent<MeshRenderer>();
        if (!mainRenderer) mainRenderer = gameObject.AddComponent<MeshRenderer>();
        mainRenderer.material = _tile.GetComponent<MeshRenderer>().sharedMaterial;
    }
}
