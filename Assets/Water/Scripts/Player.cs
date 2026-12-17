using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour {
    public Transform cam;
    public float speed = 5f, sprintSpeed = 9f, jumpForce = 6f, mouseSens = 2f;
    public Vector3 firstPos = new Vector3(0, 0.8f, 0);
    public Vector3 thirdPos = new Vector3(0, 2f, -5f);

    Rigidbody rb;
    Collider col;
    Camera c;
    float pitch;
    bool firstPerson = true;

    void Start() {
        rb = GetComponent<Rigidbody>();
        col = GetComponentInChildren<Collider>();
        c = cam.GetComponent<Camera>();
        rb.freezeRotation = true;
        Cursor.lockState = CursorLockMode.Locked;
        cam.localPosition = firstPos;
    }

    void Update() {
        transform.Rotate(0, Input.GetAxis("Mouse X") * mouseSens, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSens, -80f, 80f);
        cam.localRotation = Quaternion.Euler(pitch, 0, 0);

        if (Input.GetKeyDown(KeyCode.V)) {
            firstPerson = !firstPerson;
            cam.localPosition = firstPerson ? firstPos : thirdPos;
        }

        bool grounded = Physics.Raycast(col.bounds.center, Vector3.down, col.bounds.extents.y + 0.1f);
        if (Input.GetKeyDown(KeyCode.Space) && grounded)
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        float targetFov = Input.GetKey(KeyCode.LeftShift) ? 75f : 60f;
        c.fieldOfView = Mathf.Lerp(c.fieldOfView, targetFov, Time.deltaTime * 8f);
    }

    void FixedUpdate() {
        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : speed;
        Vector3 dir = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        Vector3 move = dir.normalized * currentSpeed;
        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);
    }
}
