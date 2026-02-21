using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using System.Linq;

public class GameInput : MonoBehaviour
{
    public static string GetTopLayout(string layoutOriginal)
    {
        string layout = layoutOriginal;
        while (true)
        {
            if (layout is "Keyboard" or "Mouse" or "Gamepad") return layout;

            var baseLayout = InputSystem.LoadLayout(layout)?.baseLayouts?.FirstOrDefault();

            if (baseLayout == null) return layoutOriginal;

            layout = baseLayout;
        }
    }

    public InputActions.UIActions UI => inputActions.UI;
    public InputActions.BattleActions Battle => inputActions.Battle;

    [SerializeField] InputSystemUIInputModule inputSystemUIInputModule;

    InputActions inputActions;

    void Awake()
    {
        inputActions = new();
        inputActions.Enable();
    }

    public InputAction FindAction(string nameOrId)
    {
        return inputActions.FindAction(nameOrId);
    }

    public InputActionMap FindActionMap(string nameOrId)
    {
        return inputActions.asset.FindActionMap(nameOrId);
    }

    public void EnableUIInputModule(bool enable)
    {
        inputSystemUIInputModule.enabled = enable;
    }

    void OnDestroy()
    {
        inputActions.Disable();
        inputActions.Dispose();
    }
}
