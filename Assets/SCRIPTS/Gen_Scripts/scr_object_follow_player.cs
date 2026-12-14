using UnityEngine;

public class scr_object_follow_player : MonoBehaviour
{
    [Tooltip("Drag your VR Main Camera here")]
    public Transform targetCamera;

    void LateUpdate()
    {
        if (targetCamera != null)
        {
            // Moves horizontally with the player without rotating, keeping the clouds at a constant distance
            transform.position = new Vector3(targetCamera.position.x, 0f, targetCamera.position.z);
        }
    }
}
