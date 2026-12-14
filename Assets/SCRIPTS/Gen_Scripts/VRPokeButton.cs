using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider))]
public class VRPokeButton : MonoBehaviour
{
    public Button targetButton;
    public VRParchmentMenu menuParent;
    private static float _globalPokeCooldown;

    void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(100f, 40f, 15f); // Adjust to match your UI button RectTransform
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time - _globalPokeCooldown < 0.25f) return;

        if (other.CompareTag("IndexFinger"))
        {
            _globalPokeCooldown = Time.time;
            if (targetButton != null) targetButton.onClick.Invoke();
            if (menuParent != null) menuParent.PlayClickSound();
        }
    }
}
