using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BindingSlot : MonoBehaviour
{
    public event Action OnButtonRegistClicked;
    public event Action OnButtonRemoveClicked;

    public InputAction Action { get; private set; }
    public InputBinding Binding { get; private set; }

    [SerializeField] TMP_Text bindingText;
    [SerializeField] TMP_Text deviceText;
    [SerializeField] Button buttonRegist;
    [SerializeField] Button buttonRemove;

    KeyboardLocaleSupporter keyboardLocaleSupporter;

    void Awake()
    {
        buttonRegist.onClick.AddListener(() => OnButtonRegistClicked());
        buttonRemove.onClick.AddListener(() => OnButtonRemoveClicked());
    }

    public void Init(KeyboardLocaleSupporter keyboardLocaleSupporter)
    {
        this.keyboardLocaleSupporter = keyboardLocaleSupporter;

        keyboardLocaleSupporter.OnKeyboardLocaleChanged += RefreshDisplayText;
    }

    public void UnsubscribeFromLocaleChangeEvent(KeyboardLocaleSupporter keyboardLocaleSupporter)
    {
        keyboardLocaleSupporter.OnKeyboardLocaleChanged -= RefreshDisplayText;
    }

    public void SetBinding(InputAction action, InputBinding binding)
    {
        Action = action;
        Binding = binding;
        RefreshDisplayText();
    }

    public void ShowWaitingDisplayText()
    {
        bindingText.SetText("Waiting for input ...");
        deviceText.SetText("");
    }

    public void RefreshDisplayText()
    {
        bindingText.SetText(string.Join('&', GetIconPaths()));
        deviceText.SetText(string.Join("", GetDevicePaths()));
    }

    List<string> GetIconPaths()
    {
        if (!Binding.isComposite)
        {
            return new List<string> { GetIconPath(Binding) };
        }
        else
        {
            List<string> list = new();
            for (int i = Action.GetBindingIndex(Binding) + 1; i < Action.bindings.Count; i++)
            {
                var binding = Action.bindings[i];
                if (!binding.isPartOfComposite) break;
                list.Add(GetIconPath(binding));
            }
            return list;
        }
    }

    string GetIconPath(InputBinding binding)
    {
        Action.GetBindingDisplayString(Action.GetBindingIndex(binding), out string layout, out string content);
        layout = GameInput.GetTopLayout(layout);
        string iconPath = layout != "None" ? $"<sprite name=\"{layout}.{content}\">" : "Empty Binding";
        iconPath = keyboardLocaleSupporter.ConvertIconPathForCurrentLocale(iconPath);
        return iconPath;
    }

    List<string> GetDevicePaths()
    {
        if (!Binding.isComposite)
        {
            return new List<string> { GetDevicePath(Binding) };
        }
        else
        {
            List<string> list = new();
            for (int i = Action.GetBindingIndex(Binding) + 1; i < Action.bindings.Count; i++)
            {
                var binding = Action.bindings[i];
                if (!binding.isPartOfComposite) break;
                list.Add(GetDevicePath(binding));
            }
            return list.Distinct().ToList();
        }
    }

    string GetDevicePath(InputBinding binding)
    {
        Action.GetBindingDisplayString(Action.GetBindingIndex(binding), out string layout, out _);
        layout = GameInput.GetTopLayout(layout);
        return layout != "None" ? $"<sprite name=\"{layout}\">" : "";
    }
}
