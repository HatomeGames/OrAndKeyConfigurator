using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InputIndicator : MonoBehaviour
{
    [SerializeField] GameInput gameInput;
    [SerializeField] Image indicatorSubmit;
    [SerializeField] Image indicatorCancel;
    [SerializeField] Image indicatorAttack;

    void Start()
    {
        gameInput.UI.Submit.performed += UpdateSubmit;
        gameInput.UI.Submit.canceled += UpdateSubmit;
        gameInput.UI.Cancel.performed += UpdateCancel;
        gameInput.UI.Cancel.canceled += UpdateCancel;
        gameInput.UI.SuperCancel.performed += UpdateCancel;
        gameInput.UI.SuperCancel.canceled += UpdateCancel;
        gameInput.Battle.Attack.performed += UpdateAttack;
        gameInput.Battle.Attack.canceled += UpdateAttack;
    }

    void UpdateSubmit(InputAction.CallbackContext context)
    {
        indicatorSubmit.color = context.ReadValueAsButton() ? Color.red : Color.white;
    }

    void UpdateCancel(InputAction.CallbackContext context)
    {
        indicatorCancel.color = context.ReadValueAsButton() ? Color.red : Color.white;
    }

    void UpdateAttack(InputAction.CallbackContext context)
    {
        indicatorAttack.color = context.ReadValueAsButton() ? Color.red : Color.white;
    }

    void OnDestroy()
    {
        gameInput.UI.Submit.performed -= UpdateSubmit;
        gameInput.UI.Submit.canceled -= UpdateSubmit;
        gameInput.UI.Cancel.performed -= UpdateCancel;
        gameInput.UI.Cancel.canceled -= UpdateCancel;
        gameInput.UI.SuperCancel.performed -= UpdateCancel;
        gameInput.UI.SuperCancel.canceled -= UpdateCancel;
        gameInput.Battle.Attack.performed -= UpdateAttack;
        gameInput.Battle.Attack.canceled -= UpdateAttack;
    }
}
