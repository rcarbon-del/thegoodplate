using UnityEngine;

public class PlayerPickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    public KeyCode pickupKey = KeyCode.E;
    public KeyCode dropKey = KeyCode.Q;
    public float maxPickupDistance = 3.5f;

    [Header("Hold Position")]
    public Transform holdPosition;

    [Header("Throw & Charge Settings")]
    public float minThrowForce = 5f;
    public float maxThrowForce = 25f;
    public float maxChargeTime = 1.5f; // Reaches max power after 1.5 seconds of holding Q
    public AudioClip throwSound;

    private AudioSource audioSource;
    private GameObject currentHeldItem = null;
    private Camera playerCamera;
    private GameObject currentTarget = null;

    // Charge variables
    private bool isCharging = false;
    private float currentChargeTime = 0f;

    void Awake()
    {
        playerCamera = Camera.main;
        if (playerCamera == null)
            Debug.LogError("No MainCamera found! Tag your camera as MainCamera.");

        // Automatically add an audio source if one is missing
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Update()
    {
        if (playerCamera == null) return;

        RaycastForFood();

        // 1. Pickup (Only if not currently holding something)
        if (currentTarget != null && currentHeldItem == null && Input.GetKeyDown(pickupKey))
        {
            PickUpItem(currentTarget);
        }

        // 2. Charge and Throw Logic
        if (currentHeldItem != null)
        {
            // Start charging when Q is pressed
            if (Input.GetKeyDown(dropKey))
            {
                isCharging = true;
                currentChargeTime = 0f;
            }

            // Increase charge while Q is held down
            if (Input.GetKey(dropKey) && isCharging)
            {
                currentChargeTime += Time.deltaTime;
                // Cap the charge time so it doesn't go infinitely high
                currentChargeTime = Mathf.Clamp(currentChargeTime, 0f, maxChargeTime);
            }

            // Execute throw when Q is released
            if (Input.GetKeyUp(dropKey) && isCharging)
            {
                ThrowItem();
                isCharging = false;
            }
        }
    }

    private void RaycastForFood()
    {
        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
        RaycastHit hit;

        currentTarget = null;

        if (Physics.Raycast(ray, out hit, maxPickupDistance))
        {
            if (hit.collider != null && hit.collider.CompareTag("Food"))
            {
                currentTarget = hit.collider.gameObject;
            }
        }
    }

    private void PickUpItem(GameObject item)
    {
        currentHeldItem = item;

        item.transform.SetParent(holdPosition);
        item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;

        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Collider col = item.GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    private void ThrowItem()
    {
        if (currentHeldItem == null) return;

        // Play the throw sound
        if (throwSound != null)
        {
            audioSource.PlayOneShot(throwSound);
        }

        // Calculate how hard to throw based on how long Q was held
        float chargePercent = currentChargeTime / maxChargeTime;
        float throwForce = Mathf.Lerp(minThrowForce, maxThrowForce, chargePercent);

        // Prep the item for physics
        GameObject itemToThrow = currentHeldItem;
        currentHeldItem = null;

        itemToThrow.transform.SetParent(null);

        // Position it slightly in front of the camera so it doesn't clip into the player
        Vector3 dropPos = holdPosition.position + playerCamera.transform.forward * 0.6f + Vector3.up * 0.1f;
        itemToThrow.transform.position = dropPos;
        itemToThrow.transform.rotation = holdPosition.rotation;

        Collider col = itemToThrow.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        Rigidbody rb = itemToThrow.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            // Launch the object!
            rb.linearVelocity = playerCamera.transform.forward * throwForce + Vector3.up * (throwForce * 0.15f);
        }

        currentChargeTime = 0f; // Reset timer
    }
}