using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering; // Required to control Shadows

public class CameraManager : MonoBehaviour
{
    [Header("Cameras")]
    public GameObject firstPersonCamera;
    public GameObject thirdPersonCamera;

    [Header("Character Parts")]
    public Transform headBone;
    public SkinnedMeshRenderer playerMesh; // The 3D model that casts the shadow

    private bool isFirstPerson = true;
    private Vector3 originalHeadScale;

    void Start()
    {
        firstPersonCamera.SetActive(true);
        thirdPersonCamera.SetActive(false);

        if (headBone != null)
        {
            originalHeadScale = headBone.localScale;
            headBone.localScale = Vector3.zero; // Hide head
        }

        if (playerMesh != null)
        {
            // Disable the creepy headless shadow at start
            playerMesh.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    void Update()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            isFirstPerson = !isFirstPerson;

            firstPersonCamera.SetActive(isFirstPerson);
            thirdPersonCamera.SetActive(!isFirstPerson);

            // Toggle Head Visibility
            if (headBone != null)
            {
                headBone.localScale = isFirstPerson ? Vector3.zero : originalHeadScale;
            }

            // Toggle Shadow Visibility
            if (playerMesh != null)
            {
                // Off in First Person, On in Third Person
                playerMesh.shadowCastingMode = isFirstPerson ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
        }
    }
}