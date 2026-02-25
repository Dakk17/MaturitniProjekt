using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TileMeshBlend : MonoBehaviour
{
    [SerializeField] private float _cubeSize;
    private Vector3[] _vertices;
    private int[] _indexes;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GenerateCubes(_cubeSize);
    }

    // Update is called once per frame
    void Update()
    {

    }

    void GenerateCubes(float cubeSize)
    {
        Mesh cubeMesh = new Mesh();
        cubeMesh.name = "Tile";

        _vertices = new Vector3[]
        {
            new Vector3(0, 0, 0), // levý dolní
            new Vector3(1, 0, 0), // pravý dolní
            new Vector3(0, 1, 0), // levý horní
            new Vector3(1, 1, 0), // pravý horní
        };

        
    }
}
