using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;



//patricio malvasio maddalena
//6/4/2025 21:57
//este script sirve como el corazon de la logica basica del jugador
//este script se va a encargar de actualizar cosas, pasar inputs y funcionar =>
// => como un pseudo state machine.

public class Player_Base : Visceral_Script
{

    public InputStruct _MovementInput { get; private set; }
    public InputStruct _CameraInput { get; private set; }
    [SerializeField] private Player_Movement _Player_Movement;
    [SerializeField] private Player_CameraController _Player_CameraController;
    [SerializeField] private Player_DashTest _DashTest;
    [SerializeField] private Player_MeleeAttack _MeleeAttack;
    [SerializeField] private Visceral_SkillManager _SkillManager;
    [SerializeField] private bool IsAlive = true, OnDialogue;
    [SerializeField] private bool Player_MeleeCombo_IsAttacking;
    public PlayerContext _PlayerContext;
    public Health_Component _PlayerHealth { get; private set; }

    // necesito ref para guardar el input de el frame
    public InputMovement CurrentMovementInput { get; private set; }


    //PlayerInputActions es el mappeo de las acciones de Input del jugador
    //similar al Unreal con su Input Map

    //WHAT A FUCKING HACK, HAY QUE REWORKEAR TODO ESTO!!!
    public PlayerInputActions _Player_InputActions { get; private set; }

    public Action OnPlayerSkillUse;

    [SerializeField] private RectTransform _uiElementToMove;
    [SerializeField] private float moveAmount;
    [SerializeField] private float moveSpeed = 5f;
    private bool _isTabPressed;
    [SerializeField] private float moveAmountRight;

    [SerializeField] private RectTransform uiElementToMoveRight1;
    [SerializeField] private RectTransform uiElementToMoveRight2;

    [Header("UI Positions")]
    [SerializeField] private Vector2 leftClosedPosition;
    [SerializeField] private Vector2 leftOpenPosition;

    [SerializeField] private Vector2 right1ClosedPosition;
    [SerializeField] private Vector2 right1OpenPosition;

    [SerializeField] private Vector2 right2ClosedPosition;
    [SerializeField] private Vector2 right2OpenPosition;

    private bool previousTabState = false;
    [SerializeField] SoundData _uiTabSound;
    // bool para el control de las habilidades
    public bool IsSkillActive { get; private set; } = false;

    [SerializeField] private bool IsPlayerActive = true;

    [SerializeField] SoundData _walkSound;
    private SoundEmitter currentWalkSound;


    void Start()
    {
        _PlayerContext = GetComponent<PlayerContext>();
        _PlayerContext.KCCMotor = _Player_Movement.KKCMotor;
        _PlayerContext.VS_Initialize();
        _Player_Movement.VS_Initialize();
        _Player_CameraController.VS_InitializeWithParameters(_Player_Movement.GetCameraTarget());
        _MeleeAttack.VS_Initialize();

        //_DashTest.VS_InitializeWithParameters(_Player_Movement);

        _SkillManager = GetComponent<Visceral_SkillManager>();


        _SkillManager.VS_Initialize();
        IsAlive = true;
        _PlayerHealth = GetComponentInChildren<Health_Component>();
        _PlayerHealth.OnDeath += DeathEventFlag;
        PlayerEvents.OnStartAttacking += PlayerEvents_StartAttacking;
        PlayerEvents.OnEndAttacking += PlayerEvents_StopAttacking;

        //creo e inicio Inputs
        _Player_InputActions = new PlayerInputActions();
        _Player_InputActions.Enable();

        Cursor.lockState = CursorLockMode.Locked;
        DialogueManager.instance.OnDialogueStart += DialogueStart;
        DialogueManager.instance.OnDialogueEnd += DialogueEnd;

       

        DungeonGenerator Generator = FindObjectOfType<DungeonGenerator>();
        if (Generator != null)
        {
            SetPlayerInactive();
            Generator.OnSuccessfulGeneration += SetPlayerActive;
        }
        else
        {
            IsPlayerActive = true;
        }


    }

    private void Update()
    {
        if (!IsAlive || !IsPlayerActive) return;

        // 1. OBTENER LOS DATOS DEL HANDLER (Usando tu Singleton)
        var movementInput = Player_InputHandler.instance.CurrentMovementInput;
        var cameraInput = Player_InputHandler.instance._CameraInput;

        // 2. LOGICA DE INTERFAZ (Tab)
        // Nota: Deberíamos agregar el 'Inventory' al struct de InputMovement en el futuro!
        _isTabPressed = Player_InputHandler.instance._Player_InputActions.Gameplay.Inventory.IsPressed();

        if (_isTabPressed && !previousTabState)
        {
            SoundManager.Instance.CreateSound().WithSoundData(_uiTabSound).play();
        }
        previousTabState = _isTabPressed;

        // 3. PASAR DATOS A LOS COMPONENTES
        _Player_CameraController.UpdatePosition(_Player_Movement.GetCameraTarget());
        _Player_CameraController.UpdateRotation(cameraInput);


        if (_isTabPressed && !previousTabState)
        {
            SoundManager.Instance.CreateSound().WithSoundData(_uiTabSound).play();
        }
        // Actualizar estado
        previousTabState = _isTabPressed;

        bool isMoving = movementInput.Movement.sqrMagnitude > 0.1f;

        if (isMoving)
        {
            if (currentWalkSound == null || !currentWalkSound.gameObject.activeInHierarchy)
            {
                SoundManager.Instance.CreateSound()
                    .WithSoundData(_walkSound)
                    .play(out currentWalkSound);
            }
        }
        else
        {
            if (currentWalkSound != null && currentWalkSound.gameObject.activeInHierarchy)
            {
                currentWalkSound.Stop();
                currentWalkSound = null;
            }
        }

        // guardo el input para llamar en speedlogic
        CurrentMovementInput = movementInput;
        _Player_Movement.UpdateBodyPositions(Time.deltaTime);
        _Player_Movement.UpdateInput(movementInput);
        //_DashTest.PerformDash(movementInput);


        if (!OnDialogue)
        {
            //_MeleeAttack.RunData(movementInput);
            //_ChargedMeleeCombat.VS_Runlogic(movementInput);

            if (!IsSkillActive)
            {
                // si no tengo una hablidad activa puedo hacer el melee 
                _MeleeAttack.VS_Runlogic(movementInput);

                // lo q ya teniamos
                if (!movementInput.SustainedLeftMouseClick && !movementInput.LeftMouseClick && !Player_MeleeCombo_IsAttacking)
                {
                    //x2
                    ActivateSkills(movementInput);
                }
            }

            if (!movementInput.SustainedLeftMouseClick && !movementInput.LeftMouseClick && !Player_MeleeCombo_IsAttacking)
            {
                ActivateSkills(movementInput);
            }
        }

        if (_uiElementToMove != null)
        {
            Vector2 targetPosition = _isTabPressed
                ? leftOpenPosition
                : leftClosedPosition;

            _uiElementToMove.anchoredPosition = Vector2.Lerp(
                _uiElementToMove.anchoredPosition,
                targetPosition,
                Time.deltaTime * moveSpeed
            );
        }

        if (uiElementToMoveRight1 != null)
        {
            Vector2 targetPos1 = _isTabPressed
                ? right1OpenPosition
                : right1ClosedPosition;

            uiElementToMoveRight1.anchoredPosition = Vector2.Lerp(
                uiElementToMoveRight1.anchoredPosition,
                targetPos1,
                Time.deltaTime * moveSpeed
            );
        }

        if (uiElementToMoveRight2 != null)
        {
            Vector2 targetPos2 = _isTabPressed
                ? right2OpenPosition
                : right2ClosedPosition;

            uiElementToMoveRight2.anchoredPosition = Vector2.Lerp(
                uiElementToMoveRight2.anchoredPosition,
                targetPos2,
                Time.deltaTime * moveSpeed
            );
        }

    }



    private void ActivateSkills(InputMovement Inputs)
    {
        // si estoy usando una habilidad return / si no sigue la cadena de ifs
        if (IsSkillActive)
        {
            return;
        }

        if (Inputs.Ability_1)
        {
            _SkillManager.TryUseSkill("Skill1");
            OnPlayerSkillUse?.Invoke();
            PlayerEvents.PlayerUsedSkill1();
        }
        if (Inputs.Ability_2)
        {
            _SkillManager.TryUseSkill("Skill2");
            OnPlayerSkillUse?.Invoke();
            PlayerEvents.PlayerUsedSkill2();
        }
        if (Inputs.Ultimate)
        {
            _SkillManager.TryUseSkill("Ult");
            OnPlayerSkillUse?.Invoke();
        }
        if (Inputs.Kick)
        {
            _SkillManager.TryUseSkill("Kick");
            OnPlayerSkillUse?.Invoke();
        }
        if (Inputs.Ability_Support)
        {
            _SkillManager.TryUseSkill("Support");
            OnPlayerSkillUse?.Invoke();
            PlayerEvents.PlayerUsedUtilSkill();
        }

        _SkillManager.VS_RunLogic();
    }


    private void OnDestroy()
    {
        _Player_InputActions?.Dispose(); // me deshago de inputs porque si no siguen de fondo
    }
    private void DeathEventFlag()
    {
        IsAlive = false;
        _PlayerHealth.OnDeath -= DeathEventFlag;
    }


    private void DialogueStart()
    {
        OnDialogue = true;
    }

    private void DialogueEnd()
    {
        OnDialogue = false;
    }

    // para q cambien el estado las habilidaeds
    public void SetSkillActiveState(bool state)
    {
        IsSkillActive = state;
    }

    public void StopWalkSound()
    {
        if (currentWalkSound != null && currentWalkSound.gameObject.activeInHierarchy)
        {
            currentWalkSound.Stop();
            currentWalkSound = null;
        }
    }

    private void PlayerEvents_StopAttacking()
    {
        Player_MeleeCombo_IsAttacking = false;
    }

    private void PlayerEvents_StartAttacking()
    {
        Player_MeleeCombo_IsAttacking = true;
    }
    public void SetPlayerActive() => IsPlayerActive = true;
    public void SetPlayerInactive() => IsPlayerActive = false;
}
