using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class DoorController : MonoBehaviour
{
    public Animator doorAnimator;
    public TextMeshProUGUI promptText;

    private bool isNearDoor = false;
    private bool isOpen = false;

    void Start()
    {
        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (isNearDoor && Keyboard.current.eKey.wasPressedThisFrame)
        {
            isOpen = !isOpen;
            doorAnimator.SetBool("isOpen", isOpen);

            if (isOpen)
            {
                promptText.text = "Press E to close";
            }
            else
            {
                promptText.text = "Press E to open";
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isNearDoor = true;

            if (promptText != null)
            {
                promptText.gameObject.SetActive(true);
                promptText.text = isOpen ? "Press E to close" : "Press E to open";
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isNearDoor = false;

            if (promptText != null)
            {
                promptText.gameObject.SetActive(false);
            }
        }
    }
}