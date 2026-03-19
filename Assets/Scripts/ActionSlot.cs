using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class EnumerableExtension
{
    public static IEnumerable<T> FindDuplication<T>(this IEnumerable<T> enumrable)
    {
        return enumrable.GroupBy(name => name).Where(name => name.Count() > 1).Select(group => group.Key);
    }
}

public class ActionSlot : MonoBehaviour
{
    [field: SerializeField] public InputActionReference InputActionReference { get; private set; }

    [SerializeField] Transform bindingSlotsHolder;
    [SerializeField] GameObject bindingSlotPrefab;

    [SerializeField] Button buttonRevert;
    [SerializeField] Button buttonAdd;

    event Action onButtonRevertClicked;
    event Action onButtonAddClicked;
    Action<BindingSlot> startRebinding;
    Action onChangeKeyConfig;
    InputAction action;
    public List<BindingSlot> bindingSlots = new();
    ActionSerializedBinding defaultKeyConfig;
    bool initialized = false;
    KeyboardLocaleSupporter keyboardLocaleSupporter;

    void Awake()
    {
        buttonRevert.onClick.AddListener(() => onButtonRevertClicked());
        buttonAdd.onClick.AddListener(() => onButtonAddClicked());
    }

    public void Init(InputAction action, Action<BindingSlot> startRebinding, Action onChangeKeyConfig, KeyboardLocaleSupporter keyboardLocaleSupporter)
    {
        if (initialized) return;
        initialized = true;

        this.action = action;
        this.startRebinding = startRebinding;
        this.onChangeKeyConfig = onChangeKeyConfig;
        this.keyboardLocaleSupporter = keyboardLocaleSupporter;

        defaultKeyConfig = action.ReadBindings();

        onButtonRevertClicked += () =>
        {
            Revert();
        };

        onButtonAddClicked += () =>
        {
            action.actionMap.Disable();
            action.Disable();
            AddBindingSlot(action.AddBinding("<None>").binding);
            action.Enable();
            action.actionMap.Enable();
        };

        RefreshUI();
    }

    public void Revert()
    {
        action.WriteBindings(defaultKeyConfig);
        onChangeKeyConfig();
        RefreshUI();
    }

    public ActionSerializedBinding ReadBindings()
    {
        List<OrSerializedBinding> orBindings = new();

        for (int i = 0; i < bindingSlots.Count; i++)
        {
            var bindingSlot = bindingSlots[i];
            var binding = bindingSlot.Binding;
            if (!binding.isComposite)
            {
                orBindings.Add(new(i, binding.name, new AndSerializedBinding(new SerializedBinding(binding.path, binding.groups))));
            }
            else
            {
                AndSerializedBinding andBinding = new(new List<SerializedBinding>());

                for (int j = action.GetBindingIndex(binding) + 1; j < action.bindings.Count; j++)
                {
                    var child = action.bindings[j];
                    if (!child.isPartOfComposite) break;

                    andBinding.BindingPairs.Add(new SerializedBinding(child.path, child.groups, child.name));
                }

                orBindings.Add(new(i, binding.GetNameOfComposite(), andBinding));
            }
        }

        return new ActionSerializedBinding(action.name, action.actionMap.name, orBindings);
    }

    public void WriteBindings(ActionSerializedBinding bindings)
    {
        action.WriteBindings(bindings);
        RefreshUI();
    }

    public void RemoveDuplicates()
    {
        foreach (var path in action.bindings.Select(b => b.path).FindDuplication())
        {
            var slots = bindingSlots.Where(b => b.Binding.path == path).Where((b, i) => i != 0).ToArray();
            foreach (var bindingSlot in slots)
            {
                RemoveBindingSlot(bindingSlot);
            }
        }
    }

    void AddBindingSlot(InputBinding binding)
    {
        void UnsubscribeAndRemoveBindingSlot(BindingSlot bindingSlot)
        {
            bindingSlot.OnButtonRegistClicked -= OnButtonRegistClicked;
            bindingSlot.OnButtonRemoveClicked -= OnButtonRemoveClicked;

            RemoveBindingSlot(bindingSlot);
        }

        var bindingSlot = Instantiate(bindingSlotPrefab, bindingSlotsHolder).GetComponent<BindingSlot>();
        bindingSlot.Init(keyboardLocaleSupporter);
        bindingSlot.SetBinding(action, binding);
        bindingSlots.Add(bindingSlot);

        void OnButtonRegistClicked() => startRebinding(bindingSlot);
        void OnButtonRemoveClicked() => UnsubscribeAndRemoveBindingSlot(bindingSlot);

        bindingSlot.OnButtonRegistClicked += OnButtonRegistClicked;
        bindingSlot.OnButtonRemoveClicked += OnButtonRemoveClicked;
    }

    void RemoveBindingSlot(BindingSlot bindingSlot)
    {
        bindingSlot.UnsubscribeFromLocaleChangeEvent(keyboardLocaleSupporter);

        action.actionMap.Disable();
        action.Disable();
        var syntax = action.ChangeBinding(bindingSlot.Binding);
        if (syntax.valid) syntax.Erase();
        action.Enable();
        action.actionMap.Enable();
        bindingSlots.Remove(bindingSlot);
        Destroy(bindingSlot.gameObject);

        onChangeKeyConfig();
    }

    void RefreshUI()
    {
        int i = 0;
        foreach (var binding in action.bindings)
        {
            if (binding.isPartOfComposite) continue;

            if (i < bindingSlots.Count)
            {
                bindingSlots[i].SetBinding(action, binding);
            }
            else
            {
                AddBindingSlot(binding);
            }
            i++;
        }
        while (bindingSlots.Count > i)
        {
            RemoveBindingSlot(bindingSlots[i]);
        }
    }
}
