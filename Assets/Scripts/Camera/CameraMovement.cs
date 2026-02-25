using UnityEngine;
using UnityEngine.InputSystem;
using InputIA;

public class CameraMovement : MonoBehaviour
{
    [Header("Camera Movement Settings")]
    // OPRAVA: Odstraněno 'const', aby fungoval SerializeField a mohli jste měnit rychlost v Editoru
    [SerializeField] private float _cameraSpeed = 10f; 
    [SerializeField] private float _speedMultiplier = 2f;

    [Header("Camera Mouse Settings")]
    [SerializeField] private float _mouseSensitivity = 10f; // Zvýšil jsem default, 1f je často málo
    public float MouseSensitivity { get  => _mouseSensitivity;  set => _mouseSensitivity = value;  }
    [SerializeField] private float _fovMax = 90f;

    private float rotationX = 0f;
    private Vector3 _moveDirection;

    MovementIA input;
    Vector2 moveInput;
    Vector2 mouseInput;
    float verticalInput;
    bool sprint;

    void Awake()
    {
        input = new MovementIA();

        input.movement.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        input.movement.Move.canceled += _ => moveInput = Vector2.zero;

        input.movement.Mouse.performed += ctx => mouseInput = ctx.ReadValue<Vector2>();
        input.movement.Mouse.canceled += _ => mouseInput = Vector2.zero; 

        input.movement.Vertical.performed += ctx => verticalInput = ctx.ReadValue<float>();
        input.movement.Vertical.canceled += _ => verticalInput = 0f;

        input.movement.Sprint.performed += _ => sprint = true;
        input.movement.Sprint.canceled += _ => sprint = false;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // Inicializace rotace podle aktuálního natočení, aby kamera neškubla při startu
        rotationX = transform.localEulerAngles.x;
    }

    void OnEnable() => input.Enable();
    void OnDisable() => input.Disable();

    void Update()
    {
        Movement();
        MouseLook();
    }

    void Movement()
    {
        float currentSpeed = sprint ? _speedMultiplier * _cameraSpeed : _cameraSpeed;

        // OPRAVA LOGIKY POHYBU:
        // Místo transform.parent (Rigu) bereme směr přímo z kamery (transform).
        // Díky tomu poletíte přesně tam, kam se díváte.
        Vector3 forwardMove = transform.forward * moveInput.y;
        Vector3 rightMove = transform.right * moveInput.x;
        Vector3 upMove = Vector3.up * verticalInput;

        _moveDirection = forwardMove + rightMove + upMove;

        // Hýbeme rodičem (Rigem), ale na základě směru kamery
        transform.parent.position += _moveDirection * currentSpeed * Time.deltaTime;
    }

    void MouseLook()
    {
        // Rotace nahoru/dolů (Kamera)
        rotationX -= mouseInput.y * _mouseSensitivity * Time.deltaTime;
        rotationX = Mathf.Clamp(rotationX, -_fovMax, _fovMax);
        transform.localRotation = Quaternion.Euler(rotationX, 0f, 0f);

        // Rotace doleva/doprava (Celý Rig/Rodič)
        // Používáme Vector3.up, aby se rig točil kolem světové osy Y (nechceme naklánět rig do stran)
        transform.parent.Rotate(Vector3.up * mouseInput.x * _mouseSensitivity * Time.deltaTime, Space.World);
    }
}