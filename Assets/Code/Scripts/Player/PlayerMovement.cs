using System;
using Classes.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scripts.Player
{
    public class PlayerMovement : MonoBehaviour
    {
        // 
        [Header("References")]
        [Tooltip("Camera holder")]
        [SerializeField] private Transform cameraHolder;
        [Tooltip("Layers considered solid for wall/ledge detection. Exclude the Player layer.")]
        [SerializeField] private LayerMask environmentMask = ~0;
        
        // Player movement values
        [Header("Walking Movement")] 
        [SerializeField] private MovementProfile walkingMovement = new MovementProfile {};
        
        [Header("Sprinting Movement")] 
        [SerializeField] private MovementProfile sprintingMovement = new MovementProfile {};
        
        [Header("Air Movement")]
        [SerializeField] private float airAcceleration = 90f;
        [SerializeField] private float airWishSpeedCap = 0.9f;
        [SerializeField] private float gravity = 9.81f;
        
        // Other public values
        public MoveState State { get; private set; } = MoveState.Walking;
        
        public bool IsGrounded => grounded;
        
        public Vector3 Velocity => velocity;
        public float HorizontalSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        
        public Vector2 LocalMoveInput { get; private set; }
        
        // In case something triggers on landing
        public event Action Landed;
        
        // Private stuff
        private CharacterController controller;
        //private MovementProfile currentMovementProfile;
        private MovementInput movementInput = new MovementInput();
        private Vector3 velocity = new Vector3(0f, 0f, 0f);
        private bool grounded;
        private float lastGroundedTime = float.NegativeInfinity;
        private float standHeight;
        private Vector3 standCenter;
        private float standEyeLocalY;
        
        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            standHeight = controller.height;
            standCenter = controller.center;
            standEyeLocalY = cameraHolder.localPosition.y;
        }

        public void Move(InputAction.CallbackContext context)
        {
            UpdateMoveInput(context.ReadValue<Vector2>());
        }

        private void UpdateMoveInput(Vector2 input)
        {
            float x = input.x; float z = input.y;
            LocalMoveInput = new Vector2(x, z);
            
            Vector3 wish = transform.right * x + FlatForward() * z;
            movementInput.magnitude = Mathf.Clamp01(wish.magnitude);
            movementInput.wishDir = wish.sqrMagnitude > 0.0001f ? wish.normalized : Vector3.zero;
        }

        private void Update()
        {
            UpdateGroundedStatus();
            UpdateLocomotion();
            ApplyGravityAndMove();
            //UpdateCameraHeight();
        }
        
        private void UpdateGroundedStatus()
        {
            bool wasGrounded = grounded;
            grounded = controller.isGrounded;

            if (grounded)
            {
                lastGroundedTime = Time.time;
                if (!wasGrounded)
                    Landed?.Invoke();
            }
        }
        
        private void UpdateLocomotion()
        {
            // --- Quake ground/air movement using the active stance profile ---
            MovementProfile profile = State == MoveState.Sprinting ? sprintingMovement : walkingMovement;
            Vector3 horizontal = HorizontalVelocity();

            if (grounded)
            {
                horizontal = ApplyFriction(horizontal, profile.friction, profile.stopSpeed);
                horizontal = Accelerate(horizontal, movementInput.wishDir,
                    profile.speed * movementInput.magnitude, profile.acceleration);
            }
            else
            {
                // Quake air strafing: wishspeed is capped very low, so speed is
                // gained by turning the view into the strafe direction.
                float wishSpeed = Mathf.Min(profile.speed * movementInput.magnitude, airWishSpeedCap);
                horizontal = Accelerate(horizontal, movementInput.wishDir, wishSpeed, airAcceleration);
            }

            SetHorizontalVelocity(horizontal);
        }
        
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Let the CharacterController handle walkable ground natively — the
            // grounded snap (velocity.y = -2) relies on downward velocity being
            // preserved against floors. Only clip against walls, ceilings, and
            // slopes steeper than the controller's slope limit.
            float walkableNormalY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            if (hit.normal.y >= walkableNormalY) return;

            float into = Vector3.Dot(velocity, hit.normal);
            if (into >= 0f) return; // already moving away from this surface

            velocity -= hit.normal * into;
        }
        
        private void ApplyGravityAndMove()
        {
            if (grounded && velocity.y < 0f)
                velocity.y = -2f; // keep the controller snapped to the ground
            
            velocity.y -= gravity * Time.deltaTime;

            CollisionFlags flags = controller.Move(velocity * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f)
                velocity.y = 0f; // bonked a ceiling
        }
        
        private Vector3 Accelerate(Vector3 currentHorizontal, Vector3 wishDir,
            float wishSpeed, float acceleration)
        {
            if (wishDir.sqrMagnitude < 0.0001f || wishSpeed <= 0f)
                return currentHorizontal;

            float currentSpeed = Vector3.Dot(currentHorizontal, wishDir);
            float addSpeed = wishSpeed - currentSpeed;
            if (addSpeed <= 0f) return currentHorizontal;

            float accelSpeed = acceleration * wishSpeed * Time.deltaTime;
            if (accelSpeed > addSpeed) accelSpeed = addSpeed;

            return currentHorizontal + wishDir * accelSpeed;
        }

        private Vector3 ApplyFriction(Vector3 horizontal, float friction, float stopSpeed)
        {
            float speed = horizontal.magnitude;
            if (speed < 0.01f) return Vector3.zero;

            float control = Mathf.Max(speed, stopSpeed);
            float drop = control * friction * Time.deltaTime;
            float newSpeed = Mathf.Max(speed - drop, 0f);

            return horizontal * (newSpeed / speed);
        }
        
        // ---- Helpers ----
        private Vector3 FlatForward()
        {
            Vector3 f = transform.forward;
            f.y = 0f;
            return f.normalized;
        }

        private Vector3 FeetPosition() =>
            transform.position + controller.center - Vector3.up * (controller.height * 0.5f);

        private Vector3 HorizontalVelocity() => new Vector3(velocity.x, 0f, velocity.z);

        private void SetHorizontalVelocity(Vector3 horizontal)
        {
            velocity.x = horizontal.x;
            velocity.z = horizontal.z;
        }
    }
}