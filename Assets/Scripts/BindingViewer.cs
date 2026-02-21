using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;

public enum ControlSchemeType
{
    KeyboardAndMouse, GamepadAndMouse, Gamepad, Undecided
}

public static class ControlSchemeTypeExtensions
{
    public static string ToControlSchemeName(this ControlSchemeType controlSchemeType) =>
        controlSchemeType switch
        {
            ControlSchemeType.KeyboardAndMouse => "Keyboard&Mouse",
            ControlSchemeType.GamepadAndMouse => "Gamepad&Mouse",
            ControlSchemeType.Gamepad => "Gamepad",
            _ => "",
        };
}

public class BindingViewer : MonoBehaviour
{
    [SerializeField] GameInput gameInput;
    [SerializeField] KeyConfigManager keyConfigManager;
    [SerializeField] KeyboardLocaleSupporter keyboardLocaleSupporter;
    [SerializeField] TMP_Dropdown controlSchemeDropdown;
    [SerializeField] TMP_Text viewerText;
    [SerializeField] List<InputActionReference> inputActionReferences;

    ControlSchemeType controlScheme;
    StringBuilder sb = new();

    void Awake()
    {
        controlSchemeDropdown.onValueChanged.AddListener(OnDropdownChanged);

        InputUser.listenForUnpairedDeviceActivity = 1;
        InputUser.onUnpairedDeviceUsed += OnUnpairedDeviceUsed;

        keyConfigManager.OnKeyConfigChanged += () => UpdateBindingView(controlScheme);
        keyboardLocaleSupporter.OnKeyboardLocaleChanged += () => UpdateBindingView(controlScheme);
    }

    void Start()
    {
        UpdateBindingView(ControlSchemeType.KeyboardAndMouse);
    }

    void OnUnpairedDeviceUsed(InputControl control, InputEventPtr eventPtr)
    {
        if (controlSchemeDropdown.value != 3) return;

        ControlSchemeType schemeType = control.device switch
        {
            Keyboard => ControlSchemeType.KeyboardAndMouse,
            Mouse => controlScheme == ControlSchemeType.KeyboardAndMouse ? ControlSchemeType.KeyboardAndMouse : ControlSchemeType.GamepadAndMouse,
            Gamepad => controlScheme == ControlSchemeType.GamepadAndMouse ? ControlSchemeType.GamepadAndMouse : ControlSchemeType.Gamepad,
            _ => ControlSchemeType.KeyboardAndMouse,
        };

        if (schemeType == controlScheme) return;

        controlScheme = schemeType;

        UpdateBindingView(schemeType);
        controlSchemeDropdown.captionText.text = $"Auto ({schemeType.ToControlSchemeName()})";
    }

    void OnDropdownChanged(int value)
    {
        ControlSchemeType schemeType = (ControlSchemeType)value;

        if (schemeType == controlScheme) return;

        controlScheme = schemeType;

        UpdateBindingView(schemeType);
    }

    void UpdateBindingView(ControlSchemeType schemeType)
    {
        if (schemeType == ControlSchemeType.Undecided) return;

        InputBinding bindingMask = InputBinding.MaskByGroup(schemeType.ToControlSchemeName());

        sb.Clear();
        foreach (var inputActionReference in inputActionReferences)
        {
            InputAction action = gameInput.FindAction(inputActionReference.action.id.ToString());

            if (action == null) continue;

            sb.Append($"{action.name}=");

            List<List<string>> iconPaths = new();
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];

                if (!binding.isComposite)
                {
                    if (!bindingMask.Matches(binding)) continue;

                    iconPaths.Add(new List<string> { { GetIconPath(binding) } });
                }
                else
                {
                    int k = 0;
                    bool matches = false;
                    List<string> list = new();
                    for (int j = action.GetBindingIndex(binding) + 1; j < action.bindings.Count; j++)
                    {
                        var child = action.bindings[j];
                        if (!child.isPartOfComposite) break;
                        if (bindingMask.Matches(child)) matches = true;
                        list.Add(GetIconPath(child));
                        k++;
                    }
                    if (matches) iconPaths.Add(list);
                    i += k;
                }

                string GetIconPath(InputBinding binding)
                {
                    action.GetBindingDisplayString(action.GetBindingIndex(binding), out string layout, out string content);
                    string iconPath = layout != "None" ? $"<sprite name=\"{GameInput.GetTopLayout(layout)}.{content}\">" : "Empty Binding";
                    iconPath = keyboardLocaleSupporter.ConvertIconPathForCurrentLocale(iconPath);
                    return iconPath;
                }
            }

            sb.Append(string.Join('|', iconPaths.Select(p => string.Join('&', p))));
            sb.AppendLine();
        }
        viewerText.SetText(sb.ToString());
    }

    void OnDestroy()
    {
        InputUser.onUnpairedDeviceUsed -= OnUnpairedDeviceUsed;
    }
}
