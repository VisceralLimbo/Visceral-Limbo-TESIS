using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class Player_MeleeComboComponent : Player_MeleeAttack
{
    [Header("References")]
    [SerializeField] AnimatorHandler _AnimHandler;
    [SerializeField] Visceral_WeaponBase _Weapon;
    [SerializeField] private PlayerContext _PlayerContext;
    public event Action OnMeleeAttackCompleted;

    private Animator _Anim;

    [Header("Attack Animations (Combo)")]
    public Player_AttackComboLoadoutSO Combo;

    [Header("Variables")]
    public float ComboResetTime = 1.2f;
    private float _lastAttackTime;
    [SerializeField] private int _ComboCounter;
    private bool _HasFinishedAttack = true;
    private bool _IsComboActive = false;

    [Header("Stats")]
    [SerializeField] private StatIdentifier _baseDamageStat;
    [SerializeField] private StatIdentifier _attackSpeedStat;

    public override void VS_Initialize()
    {
        if (DialogueManager.instance != null)
        {
            DialogueManager.instance.OnDialogueStart += sheateWeapon;
            DialogueManager.instance.OnDialogueEnd += UnsheateWeapon;
        }
        _AnimHandler.TryGetAnimator("PlayerWeapon", out Animator _Anima);
        _Anim = _Anima;

    }

    public override void VS_Runlogic(params object[] a)
    {
        if (a == null || a.Length == 0) return;
        RunData((InputMovement)a[0]);
    }

    public void RunData(InputMovement PlayerInputs)
    {
        if (_HasFinishedAttack && _IsComboActive && Time.time - _lastAttackTime > ComboResetTime)
        {
            _IsComboActive = false;
            _ComboCounter = 0;
            _AnimHandler.SetParameter("PlayerWeapon", "IsAttacking", AnimatorControllerParameterType.Bool, false);
        }

        if (PlayerInputs.SustainedLeftMouseClick && _HasFinishedAttack)
        {
            _HasFinishedAttack = false;
            _IsComboActive= true;

            _lastAttackTime = Time.time;
            StartCoroutine(AttackHandle());
        }
    }

    private IEnumerator AttackHandle()
    {


        float currentDamageMultiplier = _PlayerContext?.Stats?.GetFloatStatValue(_baseDamageStat) ?? 1f;
        float attackSpeedMod = _PlayerContext?.Stats?.GetFloatStatValue(_attackSpeedStat) ?? 1f;

        float effectiveSpeed = Mathf.Max(0.01f, attackSpeedMod * TimeDilationManager.GlobalTimeScale);

        if (_ComboCounter >= Combo.ComboSequence.Length) _ComboCounter = 0;

        var currentAttack = Combo.ComboSequence[_ComboCounter];
 
        _Weapon.Damage = currentAttack.Damage + currentDamageMultiplier;
        _Weapon.KnockBack = currentAttack.KnockBack;

        // inicio de golpe
        _AnimHandler.SetParameter("PlayerWeapon", "AttackID", AnimatorControllerParameterType.Int, currentAttack.HashedID);
        _AnimHandler.SetParameter("PlayerWeapon", "IsAttacking", AnimatorControllerParameterType.Bool, true); ;
        _AnimHandler.SetParameter("PlayerWeapon", "Param_AttackAnimationSpeed", AnimatorControllerParameterType.Float, attackSpeedMod);

        float startTime = (float)currentAttack.StartDealingDamageFrame / currentAttack.AnimFrameRate;
        float damageDuration = ((float)currentAttack.EndDealingDamageFrame - currentAttack.StartDealingDamageFrame) / currentAttack.AnimFrameRate;
        float remainingTime = ((float)currentAttack.AnimationLenght - currentAttack.EndDealingDamageFrame) / currentAttack.AnimFrameRate;

        yield return new WaitForSeconds(startTime / effectiveSpeed);

        // Disparamos el evento para que las visuales (trails, sonidos) reaccionen
        PlayerEvents.StartAttacking();
        _Weapon.Attacking();

        yield return new WaitForSeconds(damageDuration / effectiveSpeed);

        _Weapon.StopAttacking();
        PlayerEvents.EndAttacking();
        OnMeleeAttackCompleted?.Invoke();

        yield return new WaitForSeconds(remainingTime / effectiveSpeed);
        // fin de golpe
        _AnimHandler.SetParameter("PlayerWeapon", "AttackID", AnimatorControllerParameterType.Int, 0);
        _lastAttackTime = Time.time;
        _ComboCounter++;
        _HasFinishedAttack = true;
    }

    void sheateWeapon() => _Weapon.gameObject.SetActive(false);
    void UnsheateWeapon() => _Weapon.gameObject.SetActive(true);



}
