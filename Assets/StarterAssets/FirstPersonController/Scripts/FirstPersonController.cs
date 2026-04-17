using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 4.0f;
        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 6.0f;
        [Tooltip("Burst speed of the character when sliding")]
        public float SlideSpeed = 10.0f;
        [Tooltip("Rotation speed of the character")]
        public float RotationSpeed = 1.0f;
        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        [Space(10)]
        [Tooltip("How tall the character's hitbox is when sliding")]
        public float SlideHeight = 1.0f;
        [Tooltip("Where the camera drops to when sliding")]
        public float SlideCameraHeight = 0.5f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;
        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.1f;
        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        // --- NEW: SOUND EFFECTS ---
        [Header("Sound Effects")]
        public AudioClip JumpAudioClip;
        public AudioClip SlideAudioClip;
        public AudioClip RunAudioClip; // Added slot for your run sound
        [Range(0, 1)] public float AudioVolume = 0.5f;

        // We use two sources so the looping run sound doesn't cut off your jumps/slides
        private AudioSource _sfxAudioSource;
        private AudioSource _runAudioSource;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;
        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;
        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.5f;
        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;
        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 90.0f;
        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -90.0f;

        [Header("Visual Effects")]
        public GameObject jumpParticlesPrefab;

        // cinemachine
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;

        // --- ANIMATION & SLIDE VARIABLES ---
        private Animator _animator;
        private int _animIDSpeed;
        private int _animIDJump;
        private int _animIDSlide;
        private bool _isSliding = false;

        // NEW: Timer and Momentum variables for the one-tap slide
        private float _slideDuration = 1.25f;
        private Vector3 _slideDirection;

        private float _originalHeight;
        private Vector3 _originalCenter;
        private float _originalCameraHeight;

        private const float _threshold = 0.01f;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
            }
        }

        private void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            // --- ANIMATION SETUP ---
            _animator = GetComponentInChildren<Animator>();
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDSlide = Animator.StringToHash("Slide");

            // --- AUDIO SETUP ---
            AudioSource[] sources = GetComponents<AudioSource>();
            if (sources.Length == 0)
            {
                _sfxAudioSource = gameObject.AddComponent<AudioSource>();
                _runAudioSource = gameObject.AddComponent<AudioSource>();
            }
            else if (sources.Length == 1)
            {
                _sfxAudioSource = sources[0];
                _runAudioSource = gameObject.AddComponent<AudioSource>();
            }
            else
            {
                _sfxAudioSource = sources[0];
                _runAudioSource = sources[1];
            }

            // Prep the run audio source for continuous looping
            _runAudioSource.loop = true;
            _runAudioSource.clip = RunAudioClip;

            // Memorize normal hitbox settings
            _originalHeight = _controller.height;
            _originalCenter = _controller.center;

            if (CinemachineCameraTarget != null)
            {
                _originalCameraHeight = CinemachineCameraTarget.transform.localPosition.y;
            }

            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        void SpawnJumpParticles(Vector3 position)
        {
            if (jumpParticlesPrefab != null)
            {
                GameObject tmpParticles = Instantiate(jumpParticlesPrefab, position, Quaternion.identity);
                Destroy(tmpParticles, 3f);
            }
        }

        private void Update()
        {
            JumpAndGravity();
            GroundedCheck();
            SlideCheck();
            Move();
            RunSoundCheck(); // Added Run Sound Check here!

            if (_animator != null)
            {
                _animator.SetBool(_animIDJump, !Grounded);
            }
        }

        private void LateUpdate()
        {
            CameraRotation();
        }

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
        }

        private void CameraRotation()
        {
            if (_input.look.sqrMagnitude >= _threshold)
            {
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

                _cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
                _rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

                _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

                CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);
                transform.Rotate(Vector3.up * _rotationVelocity);
            }
        }

        private void Move()
        {
            float targetSpeed = _isSliding ? SlideSpeed : (_input.sprint ? SprintSpeed : MoveSpeed);

            // UPDATED: Only stop the player if there's no input AND they aren't currently sliding
            if (_input.move == Vector2.zero && !_isSliding) targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            Vector3 inputDirection;

            // UPDATED: If sliding, force them to move in the slide direction. Otherwise, use WASD input.
            if (_isSliding)
            {
                inputDirection = _slideDirection;
            }
            else if (_input.move != Vector2.zero)
            {
                inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
            }
            else
            {
                inputDirection = Vector3.zero;
            }

            _controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

            if (_animator != null)
            {
                _animator.SetFloat(_animIDSpeed, _speed);
            }
        }

        // --- CONTINUOUS RUN AUDIO LOGIC ---
        private void RunSoundCheck()
        {
            if (RunAudioClip == null || _runAudioSource == null) return;

            // Keep the volume synced with the inspector slider
            _sfxAudioSource.volume = AudioVolume;
            _runAudioSource.volume = AudioVolume;

            // Check if we are actively running (moving, on the ground, and NOT sliding)
            bool isRunning = _speed > 0.1f && Grounded && !_isSliding;

            if (isRunning)
            {
                if (!_runAudioSource.isPlaying)
                {
                    _runAudioSource.Play();
                }
            }
            else
            {
                if (_runAudioSource.isPlaying)
                {
                    _runAudioSource.Pause(); // Pause preserves where the audio loop is currently at
                }
            }
        }

        // --- FIRE & FORGET SLIDE LOGIC ---
        private void SlideCheck()
        {
            // Trigger exactly once when 'C' is pressed, if we have speed, are grounded, and not already sliding
            if (Keyboard.current.cKey.wasPressedThisFrame && _speed > 0.1f && Grounded && !_isSliding)
            {
                StartCoroutine(SlideRoutine());
            }

            if (_animator != null)
            {
                _animator.SetBool(_animIDSlide, _isSliding);
            }
        }

        // NEW: Coroutine acts as a timer for the slide duration
        private System.Collections.IEnumerator SlideRoutine()
        {
            _isSliding = true;

            // --- PLAY SLIDE SOUND ---
            if (SlideAudioClip != null)
            {
                _sfxAudioSource.PlayOneShot(SlideAudioClip, AudioVolume);
            }

            // Capture the direction they are currently moving so they glide naturally
            _slideDirection = transform.forward;
            if (_input.move != Vector2.zero)
            {
                _slideDirection = (transform.right * _input.move.x + transform.forward * _input.move.y).normalized;
            }

            // Shrink hitbox and lower camera
            _controller.height = SlideHeight;
            _controller.center = new Vector3(_originalCenter.x, SlideHeight / 2f, _originalCenter.z);

            if (CinemachineCameraTarget != null)
            {
                CinemachineCameraTarget.transform.localPosition = new Vector3(
                    CinemachineCameraTarget.transform.localPosition.x,
                    SlideCameraHeight,
                    CinemachineCameraTarget.transform.localPosition.z
                );
            }

            // Wait for exactly 1.25 seconds (the length of the animation)
            yield return new WaitForSeconds(_slideDuration);

            // Pop hitbox and camera back up
            _controller.height = _originalHeight;
            _controller.center = _originalCenter;

            if (CinemachineCameraTarget != null)
            {
                CinemachineCameraTarget.transform.localPosition = new Vector3(
                    CinemachineCameraTarget.transform.localPosition.x,
                    _originalCameraHeight,
                    CinemachineCameraTarget.transform.localPosition.z
                );
            }

            _isSliding = false; // This instantly triggers the Animator to check Speed and go to Idle/Run
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;

                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    // --- PLAY JUMP SOUND ---
                    if (JumpAudioClip != null)
                    {
                        _sfxAudioSource.PlayOneShot(JumpAudioClip, AudioVolume);
                    }

                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                    SpawnJumpParticles(transform.position);
                }

                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;

                }
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;

                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }

                _input.jump = false;
            }

            if (_verticalVelocity < _terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
        }
    }
}