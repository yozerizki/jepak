using UnityEngine;

public class AnchorToScreenCorner : MonoBehaviour
{
    [Header("Screen Anchor")]
    [SerializeField] private Vector2 anchorPosition = new Vector2(0.9f, 0.1f); // 0-1 range (0,0 = bottom-left, 1,1 = top-right)
    [SerializeField] private Vector2 offset = Vector2.zero; // Additional offset in viewport units
    [SerializeField] private float zDistance = 5f; // Distance from camera
    [SerializeField] private bool updateEveryFrame = false;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;
        UpdatePosition();
    }

    void Update()
    {
        if (updateEveryFrame)
        {
            UpdatePosition();
        }
    }

    void UpdatePosition()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }
        }

        Vector3 viewportPos = new Vector3(
            anchorPosition.x + offset.x,
            anchorPosition.y + offset.y,
            zDistance
        );

        transform.position = mainCamera.ViewportToWorldPoint(viewportPos);
    }
}
