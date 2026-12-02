using StatuaNagrod.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StatuaNagrod.Demo
{
    // Najprostszy gracz do sceny demo (3D): WASD albo strzałki prowadzą postać po podłodze (oś X i Z),
    // postać obraca się w stronę ruchu, a nogi kołyszą się podczas chodu. Gdy okno statuy jest otwarte, gracz stoi w miejscu.
    // To tylko demo: w swojej grze użyj własnego sterowania i wskaż je w polu Player przy StatueInteractable.
    public sealed class DemoPlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 5f;
        [SerializeField, Min(0f)] private float turnSpeed = 720f;

        [Header("Chód (opcjonalne)")]
        [Tooltip("Nogi postaci. Puste = postać chodzi bez kołysania nóg.")]
        [SerializeField] private Transform legLeft;
        [SerializeField] private Transform legRight;
        [SerializeField, Min(0f)] private float swingAngle = 35f;
        [SerializeField, Min(0f)] private float swingSpeed = 10f;

        private float walkPhase;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Vector3 direction = Vector3.zero;

            if (!StatueWindow.AnyOpen && keyboard != null)
            {
                float x = 0f;
                float z = 0f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) z -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) z += 1f;

                direction = new Vector3(x, 0f, z);
                if (direction.sqrMagnitude > 1f)
                    direction.Normalize();
            }

            bool moving = direction.sqrMagnitude > 0.0001f;
            if (moving)
            {
                transform.position += direction * (speed * Time.deltaTime);
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
                walkPhase += Time.deltaTime * swingSpeed;
            }

            AnimateLegs(moving);
        }

        private void AnimateLegs(bool moving)
        {
            float angle = moving ? Mathf.Sin(walkPhase) * swingAngle : 0f;
            if (legLeft != null)
                legLeft.localRotation = Quaternion.Slerp(legLeft.localRotation, Quaternion.Euler(angle, 0f, 0f), 0.4f);
            if (legRight != null)
                legRight.localRotation = Quaternion.Slerp(legRight.localRotation, Quaternion.Euler(-angle, 0f, 0f), 0.4f);
        }
    }
}
