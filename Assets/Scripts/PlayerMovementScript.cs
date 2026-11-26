using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovementScript : MonoBehaviour
{
    public CharacterController characterController;
    public float playerSpeed = 5f;

    void Start()
    {
        playerSpeed *= RunStats.moveSpeedMultiplier;   // from speed upgrades
    }

    void Update()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.dKey.isPressed) horizontal = 1f;
        if (Keyboard.current.aKey.isPressed) horizontal = -1f;
        if (Keyboard.current.wKey.isPressed) vertical = 1f;
        if (Keyboard.current.sKey.isPressed) vertical = -1f;
        
        Vector3 direction = new Vector3(horizontal, vertical, 0f);

        if (direction.magnitude > 1f)
        {
            direction = direction.normalized;
        }

        Vector3 movement = direction * playerSpeed * Time.deltaTime;
        
        characterController.Move(movement);
    }
}
