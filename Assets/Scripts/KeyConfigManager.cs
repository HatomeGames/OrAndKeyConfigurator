using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class KeyConfigManager : MonoBehaviour
{
    public event Action OnKeyConfigChanged;

    [SerializeField] GameInput gameInput;
    [SerializeField] KeyboardLocaleSupporter keyboardLocaleSupporter;
    [SerializeField] Transform ScrollContent;
    [SerializeField] UIBlocker uiBlocker;

    Dictionary<InputAction, ActionSlot> actionSlots = new();
    AndRebindOperation rebindOperation;
    string keyConfigFilePath => Path.Combine(Application.dataPath, "KeyConfig.json");

    public void Save()
    {
        RemoveDuplicates();
        List<ActionSerializedBinding> bindings = new();
        foreach (var actionSlot in actionSlots.Values)
        {
            bindings.Add(actionSlot.ReadBindings());
        }
        KeyConfig keyConfig = new(bindings);

        string json = JsonUtility.ToJson(keyConfig, true);
        File.WriteAllText(keyConfigFilePath, json);
        print("Saved!");
    }

    public void Load()
    {
        if (!File.Exists(keyConfigFilePath))
        {
            Save();
            return;
        }

        string json = File.ReadAllText(keyConfigFilePath);

        try
        {
            var keyConfig = JsonUtility.FromJson<KeyConfig>(json);

            foreach (var actionSerializedBinding in keyConfig.ActionSerializedBindings)
            {
                InputAction action = gameInput.FindActionMap(actionSerializedBinding.ActionMapName).FindAction(actionSerializedBinding.ActionName);
                actionSlots[action].WriteBindings(actionSerializedBinding);
            }
            OnKeyConfigChanged?.Invoke();
            print("Loaded!");
        }
        catch (Exception)
        {
            print("Invalid key config data detected. Reverting to default config.");
            RevertAll();
        }
    }

    public void RevertAll()
    {
        foreach (var actionSlot in actionSlots.Values)
        {
            actionSlot.Revert();
        }
        OnKeyConfigChanged?.Invoke();
        print("Reverted!");
    }

    public void RemoveDuplicates()
    {
        foreach (var actionSlot in actionSlots.Values)
        {
            actionSlot.RemoveDuplicates();
        }
    }

    void Start()
    {
        foreach (var actionSlot in ScrollContent.GetComponentsInChildren<ActionSlot>())
        {
            InputAction action = gameInput.FindAction(actionSlot.InputActionReference.action.id.ToString());

            if (action == null) continue;

            actionSlot.Init(action, StartRebinding, OnChangeKeyConfig, keyboardLocaleSupporter);
            actionSlots.Add(action, actionSlot);
        }
    }

    void StartRebinding(BindingSlot bindingSlot)
    {
        InputAction action = bindingSlot.Action;

        if (action == null) return;

        bindingSlot.ShowWaitingDisplayText();
        rebindOperation?.Cancel();

        uiBlocker.SetTopText("Press any key to regist").SetBottomText("<sprite name=Keyboard.Escape> to cancel").Show(true);
        gameInput.EnableUIInputModule(false);
        action.actionMap.Disable();
        action.Disable();

        rebindOperation = new AndRebindOperation(action, bindingSlot.Binding, keyboardLocaleSupporter.IgnoredKeys)
            .WithEscapeAction(EscapeAction.cancel)
            .OnUpdate(paths =>
            {
                string iconPath = string.Join('&', paths.Select(p => $"<sprite name=\"{p.Replace("<", "").Replace(">/", ".")}\">"));
                iconPath = keyboardLocaleSupporter.ConvertIconPathForCurrentLocale(iconPath);
                uiBlocker.SetMiddleText(iconPath);
            })
            .OnComplete(newBinding =>
            {
                bindingSlot.SetBinding(action, newBinding);
                OnEndOperation();
            })
            .OnCancel(OnEndOperation)
            .Start();

        void OnEndOperation()
        {
            action.Enable();
            action.actionMap.Enable();
            gameInput.EnableUIInputModule(true);
            uiBlocker.Show(false);

            bindingSlot.RefreshDisplayText();

            CleanUpRebindOperation();

            OnChangeKeyConfig();
        }
    }

    void OnChangeKeyConfig()
    {
        OnKeyConfigChanged?.Invoke();
    }

    void CleanUpRebindOperation()
    {
        rebindOperation?.Dispose();
        rebindOperation = null;
    }

    void OnDestroy()
    {
        CleanUpRebindOperation();
    }
}
